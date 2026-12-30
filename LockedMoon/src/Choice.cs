using System;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>Things that have happened for good. They are kept as messages that no list shows: the game already stores messages in the save and shares them with every player.</summary>
static class Flags
{
    public const DataConfig.MessageType Hidden = (DataConfig.MessageType)99;

    public static bool Has(string id)
    {
        var messages = MessagesHandler.Instance;
        if (messages == null || !messages.IsSpawned) return false;
        int hash = Messages.Find(id).GetMessageHashCode();
        for (int i = 0; i < messages.GetReceivedMessageCount(); i++) if (messages.GetReceivedMessage(i).hashCode == hash) return true;
        return false;
    }

    public static void Set(string id, bool popup = false) => MessagesHandler.Instance.AddNewReceivedMessage(Messages.Find(id), popup);

    public static Outcome Chosen()
    {
        foreach (var (outcome, _, _) in Ending.Texts) if (Has(Ending.Flag(outcome))) return outcome;
        return Outcome.None;
    }
}

/// <summary>The host's part in the endings: it watches the containers and starts what has been chosen.</summary>
class Choice : MonoBehaviour
{
    public static Choice Instance;
    /// <summary>How long the sleeper thinks about it once nothing is left to do, in seconds.</summary>
    const float Thinking = 240;
    float _next, _readySince = -1;
    bool _failed;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        if (Time.time < _next) return;
        _next = Time.time + 2;
        try { Check(); }
        catch (Exception e)
        {
            if (!_failed) Plugin.Log.LogError($"The endings failed. {e}");
            _failed = true;
        }
    }

    void Check()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || Life.Instance == null || !Life.Instance.OreIsOut || InventoriesHandler.Instance == null) return;
        LayBridges();
        if (Flags.Chosen() != Outcome.None) return;
        double index = Sleeper.Index;
        foreach (var slot in Ending.Slots)
        {
            if (index < slot.From || Flags.Has(Ending.Flag(slot.Number))) continue;
            var inventory = InventoriesHandler.Instance.GetInventoryById(Ending.ContainerId(slot.Number)); // null until somebody opens it
            if (inventory == null) continue;
            inventory.SetAuthorizedGroups(Accepted(slot)); // after loading, it has forgotten
            if (!Ending.Complete(slot, item => Count(inventory, item))) continue;
            var used = new List<WorldObject>();
            foreach (var (item, count) in slot.Needs)
            {
                int left = count;
                foreach (var inside in inventory.GetInsideWorldObjects()) if (left > 0 && inside.GetGroup().GetId() == item) { used.Add(inside); left--; }
            }
            Flags.Set(Ending.Flag(slot.Number)); // first, so that nothing is lost for nothing
            foreach (var each in used) InventoriesHandler.Instance.RemoveItemFromInventory(each, inventory, destroy: true);
        }
        if (!Ending.Ready(Outcome.Waking, index, Flags.Has)) _readySince = -1;
        else if (_readySince < 0) _readySince = Time.time;
        else if (Time.time > _readySince + Thinking) Begin(Outcome.Waking);
    }

    /// <summary>A path across a chasm that has been warmed. It waits for as long as a building is in its way.</summary>
    static void LayBridges()
    {
        foreach (var bridge in Bridges.All)
        {
            if (!Flags.Has(Ending.Flag(bridge.Slot)) || Flags.Has(Bridges.Flag(bridge))) continue;
            int planet = Moon.Data.GetPlanetHash();
            bool blocked = false;
            foreach (var wo in WorldObjectsHandler.Instance.GetConstructedWorldObjects())
            {
                if (blocked || wo.GetPlanetHash() != planet || !wo.GetIsPlaced()) continue;
                Vector3 p = wo.GetPosition();
                blocked = Bridges.Blocks(bridge, p.x, p.y, p.z);
            }
            if (!blocked) Flags.Set(Bridges.Flag(bridge));
        }
    }

    public static HashSet<Group> Accepted(Ending.Slot slot)
    {
        var groups = new HashSet<Group>();
        foreach (var (item, _) in slot.Needs) { var group = GroupsHandler.GetGroupViaId(item); if (group != null) groups.Add(group); }
        return groups;
    }

    static int Count(Inventory inventory, string item)
    {
        int n = 0;
        foreach (var inside in inventory.GetInsideWorldObjects()) if (inside.GetGroup().GetId() == item) n++;
        return n;
    }

    public void Begin(Outcome outcome)
    {
        if (Flags.Chosen() != Outcome.None) return;
        if (outcome == Outcome.Breaker) LetChunksFall();
        Flags.Set(Ending.Flag(outcome), popup: true);
        Plugin.Log.LogInfo($"Ending: {outcome}.");
    }

    /// <summary>Those with something built on them stay up.</summary>
    static void LetChunksFall()
    {
        int planet = Moon.Data.GetPlanetHash();
        foreach (var chunk in Chunks.All)
        {
            bool used = false;
            foreach (var wo in WorldObjectsHandler.Instance.GetConstructedWorldObjects())
            {
                if (wo.GetPlanetHash() != planet || !wo.GetIsPlaced()) continue;
                Vector3 p = wo.GetPosition();
                double dx = p.x - chunk.X, dz = p.z - chunk.Z, reach = chunk.Radius * 1.2 + 8;
                used |= dx * dx + dz * dz < reach * reach && p.y > chunk.Top - chunk.Radius - 15;
            }
            foreach (var player in Managers.GetManager<PlayersManager>().playersControllers)
                if (player != null) used |= Vector3.Distance(player.transform.position, new Vector3((float)chunk.X, (float)chunk.Top, (float)chunk.Z)) < chunk.Radius + 15;
            if (!used) Flags.Set(Ending.FallenFlag(chunk.Number));
        }
    }
}

/// <summary>A button of the mod's own.</summary>
class Press : Actionnable
{
    public Outcome Starts;
    readonly Ending.Beat _beat = new Ending.Beat();
    float _asked = -100;

    public override void OnHover()
    {
        _hudHandler.DisplayCursorText(Starts == Outcome.None ? Moon.TapHint : Starts == Outcome.Turning ? Moon.FireHint : Moon.LaunchHint, 0f);
        base.OnHover();
    }

    public override void OnHoverOut()
    {
        Clean();
        base.OnHoverOut();
    }

    void OnDestroy() => Clean();

    void Clean()
    {
        if (_hudHandler != null) _hudHandler.CleanCursorTextIfCode(Starts == Outcome.None ? Moon.TapHint : Starts == Outcome.Turning ? Moon.FireHint : Moon.LaunchHint);
    }

    public override void OnAction()
    {
        if (Starts == Outcome.None)
        {
            Sleeper.Instance?.Thump(transform.position);
            if (Flags.Chosen() != Outcome.None || Flags.Has(Ending.Beaten) || Sleeper.Index < Stages.Eye || !_beat.Tap(Time.unscaledTimeAsDouble)) return;
            Flags.Set(Ending.Beaten);
            _hudHandler.DisplayCursorText(Moon.Answer, 8);
            return;
        }
        string answer = null;
        if (Flags.Chosen() != Outcome.None) answer = Moon.TooLate;
        else if (!Ending.Ready(Starts, Sleeper.Index, Flags.Has)) answer = Moon.NotReady;
        else if (!NetworkManager.Singleton.IsServer) answer = Moon.HostOnly;
        else if (Time.unscaledTime > _asked + 12) { _asked = Time.unscaledTime; answer = Moon.Sure; }
        if (answer != null) _hudHandler.DisplayCursorText(answer, 6);
        else Choice.Instance?.Begin(Starts);
    }
}
