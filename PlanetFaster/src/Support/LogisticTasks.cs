using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Mathematics;
using UnityEngine;

namespace PlanetFaster;

/// <summary>
/// LogisticManager.SetLogisticTasks with one change: suppliers of an item come from SupplyIndex instead of a walk
/// over every supplier. Everything else, including when it yields, follows the original so tasks are created in the
/// same order and at the same pace.
/// </summary>
internal static class LogisticTasks
{
    const int LoopFrameLimit = 400;

    static int Next(List<Inventory> supplies, Group group, int k)
    {
        int next = SupplyIndex.Next(supplies, group, k);
        if (Settings.Check)
        {
            int expected = SupplyIndex.NextVanilla(supplies, group, k);
            Checks.Report("supplier lookup", expected == next, $"position {next}, vanilla {expected}");
            return expected;
        }
        return next;
    }

    static bool Loaded => Managers.GetManager<PlanetLoader>().GetIsLoaded();

    public static IEnumerator Run(LogisticManager m)
    {
        m._updatingLogisticTasks = true;
        HashSet<WorldObject> pickables = WorldObjectsHandler.Instance.GetPickablesByDronesWorldObjects();
        int num = 0;
        m.CompleteDroneTransformUpdateJob();
        foreach (var p in m._taskPriorities) p.Value.Clear();

        for (int j = 0; j < m._demandInventories.Count; j++)
        {
            Inventory demand = m._demandInventories[j];
            LogisticEntity demandEntity = demand.GetLogisticEntity();
            int slots = math.max(0, demand.GetSize() - demand.GetInsideWorldObjects().Count - demandEntity.waitingDemandSlots);
            if (demand.IsFull() || slots == 0 || demandEntity.GetWorldObject() == null || !m._taskPriorities.ContainsKey(demandEntity.GetPlanetHash()))
                continue;

            m._currentDemandGroups.Clear();
            foreach (Group g in demandEntity.GetDemandGroups()) m._currentDemandGroups.Add(g);

            foreach (Group group in m._currentDemandGroups)
            {
                if (m._taskPriorities[demandEntity.GetPlanetHash()].TryGetValue(group.stableHashCode, out int priority) && demandEntity.GetPriority() < priority)
                    continue;

                for (int k = Next(m._supplyInventories, group, 0); k >= 0; k = Next(m._supplyInventories, group, k + 1))
                {
                    Inventory supply = m._supplyInventories[k];
                    LogisticEntity supplyEntity = supply.GetLogisticEntity();
                    if (supply == demand || supplyEntity.GetWorldObject() == null || supplyEntity.GetPlanetHash() != demandEntity.GetPlanetHash())
                        continue;
                    var items = supply.GetInsideWorldObjects();
                    for (int l = 0; l < items.Count; l++)
                    {
                        WorldObject item = items[l];
                        if (item.GetGroup() == group && m.CreateNewTaskForWorldObject(supply, demand, item) != null && --slots == 0) break;
                    }
                    if (slots == 0) break;
                    if (++num == LoopFrameLimit)
                    {
                        yield return null;
                        num = 0;
                        if (!Loaded) { m._updatingLogisticTasks = false; yield break; }
                        m.CompleteDroneTransformUpdateJob();
                    }
                }
                if (slots == 0) continue;

                foreach (WorldObject item in pickables)
                {
                    if (item.GetGroup() == group && !(item.GetGameObject() == null) && !(item.GetPosition() == Vector3.zero)
                        && !(item.GetGameObject().GetComponentInChildren<ActionGrabable>() == null)
                        && item.GetGameObject().GetComponentInChildren<ActionGrabable>().GetCanGrab()
                        && item.GetPlanetHash() == demandEntity.GetPlanetHash()
                        && m.CreateNewTaskForWorldObjectForSpawnedObject(demand, item) != null && --slots == 0)
                        break;
                }
            }

            if (slots > 0)
            {
                foreach (Group g in m._currentDemandGroups)
                {
                    var priorities = m._taskPriorities[demandEntity.GetPlanetHash()];
                    if (!priorities.TryGetValue(g.stableHashCode, out int current) || current < demandEntity.GetPriority())
                        priorities[g.stableHashCode] = demandEntity.GetPriority();
                }
            }
            if (++num == LoopFrameLimit)
            {
                yield return null;
                num = 0;
                if (!Loaded) { m._updatingLogisticTasks = false; yield break; }
                m.CompleteDroneTransformUpdateJob();
            }
        }

        m._keysToDestroyBuffer.Clear();
        foreach (var t in m._allLogisticTasks)
        {
            if (t.Value.GetDemandInventory().IsFull())
            {
                t.Value.SetTaskState(LogisticData.TaskState.Done);
                m._keysToDestroyBuffer.Add(t.Key);
            }
            else if (t.Value.GetTaskState() == LogisticData.TaskState.Done) m._keysToDestroyBuffer.Add(t.Key);
        }
        foreach (int key in m._keysToDestroyBuffer) m._allLogisticTasks.Remove(key);

        yield return null;
        if (!Loaded) { m._updatingLogisticTasks = false; yield break; }
        m.CompleteDroneTransformUpdateJob();
        num = 0;

        if (m._accessArray.isCreated)
        {
            for (int j = 0; j < m._accessArray.length; j++)
            {
                if (m._accessArray[j] != null)
                {
                    Drone drone = m._accessArrayCorrespondingDrones[j];
                    LogisticTask task = m.GetANonAttributedTask(drone.GetDronePlanetHash());
                    if (task == null) break;
                    if (drone.GetLogisticTask() == null) drone.SetLogisticTask(task, m._allDroneStations);
                }
                if (++num == LoopFrameLimit)
                {
                    yield return null;
                    num = 0;
                    if (!Loaded) { m._updatingLogisticTasks = false; yield break; }
                    m.CompleteDroneTransformUpdateJob();
                }
            }
            yield return null;
            if (!Loaded) { m._updatingLogisticTasks = false; yield break; }
            m.CompleteDroneTransformUpdateJob();
        }

        if (m.GetANonAttributedTask() != null)
        {
            foreach (var t in m._allLogisticTasks)
            {
                LogisticTask task = t.Value;
                if (task.GetTaskState() != LogisticData.TaskState.NotAttributed) continue;
                if (!task.GetIsSpawnedObject() && task.GetSupplyInventoryWorldObject() == null) continue;
                m._stationsDistancesBuffer.Clear();
                foreach (MachineDroneStation station in m._allDroneStations)
                {
                    if (task.GetPlanetHash() != station.GetPlanetHash()) continue;
                    Vector3 from = task.GetIsSpawnedObject() ? task.GetWorldObjectToMove().GetPosition() : task.GetSupplyInventoryWorldObject().GetPosition();
                    int distance = Mathf.RoundToInt(Vector3.Distance(station.gameObject.transform.position, from));
                    m._stationsDistancesBuffer.Add(new LogisticStationDistanceToTask(station, distance));
                }
                m._stationsDistancesBuffer.Sort();
                foreach (LogisticStationDistanceToTask s in m._stationsDistancesBuffer)
                {
                    GameObject released = s.GetMachineDroneStation().TryToReleaseOneDrone();
                    if (released != null)
                    {
                        Drone drone = released.GetComponentInChildren<Drone>();
                        drone.AddDroneToFleet();
                        drone.SetLogisticTask(task, m._allDroneStations);
                        break;
                    }
                }
            }
        }
        m._updatingLogisticTasks = false;
    }
}
