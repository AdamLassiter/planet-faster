using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using Unity.Netcode.Components;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class SoloSyncPatches
{
    static bool _behind;

    [HarmonyPrefix, HarmonyPatch(typeof(NetworkTransform.NetworkTransformTickRegistration), "TickUpdate")]
    static bool Tick(NetworkTransform.NetworkTransformTickRegistration __instance)
    {
        var net = __instance.m_NetworkManager;
        if (!Settings.SoloNetworkSync || net == null || net.ShutdownInProgress || !net.IsListening || !net.IsHost || OthersConnected(net))
        {
            _behind = false; // vanilla is about to bring every transform up to date
            return true;
        }
        _behind = true;
        return false;
    }

    static bool OthersConnected(NetworkManager net)
    {
        var clients = net.ConnectionManager.ConnectedClientsList;
        for (int i = 0; i < clients.Count; i++)
            if (clients[i].ClientId != net.LocalClientId) return true;
        return false;
    }

    // Runs before the player is counted as connected and before any object is sent to them.
    [HarmonyPrefix, HarmonyPatch(typeof(NetworkConnectionManager), "AddClient")]
    static void Joining(NetworkConnectionManager __instance, ulong clientId)
    {
        var net = __instance.NetworkManager;
        if (!_behind || net == null || !net.IsServer || clientId == net.LocalClientId) return;
        _behind = false;
        if (!NetworkTransform.s_NetworkTickRegistration.TryGetValue(net, out var registration)) return;
        int n = 0;
        foreach (var t in new List<NetworkTransform>(registration.NetworkTransforms))
            if (t != null && t.IsSpawned) { t.OnNetworkTick(); n++; }
        Settings.Log?.LogInfo($"Player joining: brought {n} synced positions up to date.");
    }
}
