using System.Collections.Generic;
using System.Linq;
using EVP;
using PlanetFaster.Patches;
using PlanetFaster.Tweaks;
using SpaceCraft;
using Unity.Netcode;
using Unity.Netcode.Components;

namespace PlanetFaster;

internal static class Features
{
    // Hashes are printed by tests/run.py. Before updating one, check that the changed method still behaves as the patch assumes.
    /// <summary>Same results as vanilla. Always patched; the settings switch them on and off while the game runs.</summary>
    public static readonly Feature[] Performance =
    {
        new Feature { Name = "RangeSearch", Patches = new[] { typeof(RangeSearchPatches) }, ReliesOn = new[] {
            (typeof(MachineGetInRange), "GetGroupsInRange", "e7291d5bbc0ee9bf"),
            (typeof(WorldObject), "SetGameObject", "6bbfa06b65042497"),
            (typeof(WorldObject), "GetPlanetHash", "d4e1d220aaa6f076"),
            (typeof(WorldObject), "GetIsPlaced", "c11e03fe91b70237"),
            (typeof(WorldObject), "SetPositionAndRotation", "03e07c47ace3df90"),
            (typeof(WorldObject), "SetPlanetHash", "bd0b1f381d403976"),
            (typeof(WorldObject), "ResetPositionAndRotation", "7d54fcadc788bf4b"),
            (typeof(WorldObjectsHandler), "StoreNewWorldObject", "225761bbfdfddf41"),
            (typeof(WorldObjectsHandler), "SetAllWorldObjects", "44d7accc8fc8a111"),
            (typeof(WorldObjectsHandler), "DestroyWorldObject(WorldObject)", "43f50d62f68ec06e"),
        } },
        new Feature { Name = "ItemDestruction", Patches = new[] { typeof(ItemDestructionPatches) }, ReliesOn = new[] {
            (typeof(InventoriesHandler), "RemoveFromInventoryWhenDeleted", "22427dd2f125d2ad"),
            (typeof(InventoriesHandler), "DestroyInventory", "8d07b3006772ec50"),
            (typeof(InventoriesHandler), "SetAllWorldInventories", "48d8d5697b93e798"),
            (typeof(Inventory), ".ctor", "1bf04582c2d74779"),
            (typeof(Inventory), "ClearContent", "142974a0397d3890"),
            (typeof(Inventory), "AddItemInInventory", "7103176d45d88cf3"),
            (typeof(Inventory), "RemoveItem", "d3b3472da6972717"),
            (typeof(Inventory), "RemoveItems(ReadOnlyCollection)", "50d391a72703ac07"),
            (typeof(Inventory), "RemoveItems(List)", "bd7b7913594d31a7"),
            (typeof(Inventory), "DestroyAllItemsInside", "1f06a6b8488e9d8f"),
            (typeof(Inventory), "DropObjectsIfNotEnoughSpace", "891e8d8ca89646e9"),
            (typeof(Inventory), "AutoSort", "42e48cb0d98aa660"),
        } },
        new Feature { Name = "DroneStations", Patches = new[] { typeof(DroneStationPatches) }, ReliesOn = new[] {
            (typeof(MachineDroneStation), "ReturnDroneToStation", "0220c378438c76b3"),
            (typeof(Drone), "SetClosestAvailableDroneStation", "95c66c0b48bd462a"),
        } },
        new Feature { Name = "SoloNetworkSync", Patches = new[] { typeof(SoloSyncPatches) }, ReliesOn = new[] {
            (typeof(NetworkTransform.NetworkTransformTickRegistration), "TickUpdate", "df143e9dbeafccb5"),
            (typeof(NetworkTransform), "OnNetworkTick", "7006fe0ab7fb4e50"),
            (typeof(NetworkTransform), "TryCommitTransform", "86f1853568745a07"),
            (typeof(NetworkConnectionManager), "AddClient", "73a7846c6655ec38"),
            (typeof(NetworkConnectionManager), "HandleConnectionApproval", "fed9228f17a2d3be"),
        } },
        new Feature { Name = "Logistics", Patches = new[] { typeof(LogisticsPatches) }, ReliesOn = new[] {
            (typeof(LogisticManager), "SetLogisticTasks", "ab3c7cbc9f2dfe57"),
            (typeof(LogisticManager), "SetInventoryStatusInLogistics", "6d455ab068c589ae"),
            (typeof(LogisticManager), "RemoveInventoryFromLogistics", "b0f0084de29569ee"),
            (typeof(LogisticEntity), "SetSupplyGroups", "8c95a77107d934b3"),
            (typeof(LogisticEntity), "AddSupplyGroup", "88b05375175398bf"),
            (typeof(LogisticEntity), "RemoveSupplyGroup", "3107834bae06edb7"),
            (typeof(LogisticEntity), "ClearSupplyGroups", "521e43dd408340dd"),
            (typeof(LogisticEntity), "SetDemandGroups", "cd2dc8daf389423b"),
            (typeof(LogisticEntity), "AddDemandGroup", "5a9be3807bc30e67"),
        } },
        new Feature { Name = "ObjectHiding", Patches = new[] { typeof(ObjectHidingPatches) }, ReliesOn = new[] {
            (typeof(MeshOccluderHandler), "ProcessSomeRenderers", "51c29b73fa2e531d"),
            (typeof(MeshOccluder), "TryToOcclude", "71e27834f55b1937"),
            (typeof(MeshOccluder), "SetRenderersStatus", "3f68dbeac72f3faf"),
        } },
        new Feature { Name = "VehicleWake", Patches = new[] { typeof(VehicleWakePatches) }, ReliesOn = new[] {
            (typeof(VehicleController), "OnEnable", "e01a2325f1b685ce"),
        } },
        new Feature { Name = "AutoCrafters", Patches = new[] { typeof(AutoCrafterPatches) }, ReliesOn = new[] {
            (typeof(MachineAutoCrafter), "TryToCraft", "94cbe3cfaeee8d9e"),
            (typeof(MachineAutoCrafter), "SetItemsInRange", "e0c12b9a6a394f43"),
            (typeof(MachineAutoCrafter), "GetInRange", "a339385481706e15"),
            (typeof(MachineAutoCrafter), "CraftIfPossible", "6550dac376581465"),
            (typeof(MachineAutoCrafter), "GetGroupsInRangeForListing", "1a1619cb2ba91695"),
            (typeof(MachineGetInRange), "GetGroupsInRange", "e7291d5bbc0ee9bf"),
            (typeof(InventoryAssociatedProxy), "GetRequestedInventoryData", "6a56cd86a3668392"),
            (typeof(InventoryAssociatedProxy), "GetSecondaryInventoryIndex", "01b6030db04feda1"),
            (typeof(Inventory), "GetInsideWorldObjects", "920f29cc504863bd"),
            (typeof(WorldObject), "GetIsPlaced", "c11e03fe91b70237"),
        } },
        new Feature { Name = "EnergyUpdates", Patches = new[] { typeof(EnergyUpdatePatches) }, ReliesOn = new[] {
            (typeof(RequireEnergyHandler), "UpdateAllEnergyRequesterDelayed", "fbb4fb8121c507ab"),
            (typeof(RequireEnergyHandler), "WaitAndUpdatedAllEnergyRequesters", "6ab89aeaa23a8860"),
            (typeof(RequireEnergyHandler), "CheckAndUpdateAllRequester", "0feffa057f28eceb"),
            (typeof(RequireEnergyHandler), "UpdateAllEnergyRequester", "9cef878f95838bad"),
            (typeof(RequireEnergyHandler), "Start", "31e89ac5ec198db6"),
        } },
        new Feature { Name = "OptimizerUpdates", Patches = new[] { typeof(OptimizerSearchPatches), typeof(MachineTimerPatches) }, LateUpdate = () => { FrameCache.Clear(); MachineTimerPatches.LateUpdate(); }, ReliesOn = new[] {
            (typeof(MachineOptimizer), "ChangeMultiplierDependingOnFuses", "7a8e33f473760d08"),
            (typeof(MachineOptimizer), "ChangeMultiplierDependingOnFuses callback", "57eb2810cd890626"),
            (typeof(MachineOptimizer), "GetWorldObjectsOfMachines", "a1e922ba23c292da"),
            (typeof(MachineOptimizer), "ApplyMultiplierToMachines", "f8ed6cc8f59e3566"),
            (typeof(MachineOptimizer), "ApplyMultiplierToWorldObjects", "ee23004cbd7e7df0"),
            (typeof(MachineGetInRange), "GetGroupsInRange", "e7291d5bbc0ee9bf"),
            (typeof(MachineGenerator), "AddToGenerationSpeedMultiplier", "af3ece97747cc9ee"),
            (typeof(MachineGenerator), "GetGenerationSpeed", "5f95969ff2307a96"),
            (typeof(MachineGenerator), "TryToGenerate", "1e3a246671b15ee7"),
            (typeof(MachineGenerator), "OnDestroy", "4ffb370328912011"),
            (typeof(MachineRocketBackAndForth), "AddToRocketBackAndForthSpeedMultiplier", "f3e76050f1a64382"),
            (typeof(MachineRocketBackAndForth), "StartGrowth", "a6bbe13c96ff05e9"),
            (typeof(MachineRocketBackAndForth), "UpdateGrowth", "454e094e90fa6577"),
            (typeof(MachineRocketBackAndForth), "OnDestroy", "72ea0d3e072eca6c"),
        } },
    };

    /// <summary>Changes to the game itself. All off by default, and only patched when switched on.</summary>
    public static readonly Feature[] Tweaks =
    {
        new Feature { Name = "RecyclerFuses", Enabled = () => Settings.RecyclerFuses, Update = RecyclerFuses.Update, Patches = new[] { typeof(RecyclerFuses), typeof(RecyclerFuseSearchPatch) }, ReliesOn = new[] {
            (typeof(MachineOptimizer), "ChangeMultiplierDependingOnFuses", "7a8e33f473760d08"),
            (typeof(MachineOptimizer), "ChangeMultiplierDependingOnFuses callback", "57eb2810cd890626"),
            (typeof(MachineOptimizer), "ApplyMultiplierToMachines", "f8ed6cc8f59e3566"),
            (typeof(MachineOptimizer), "RemovePreviouslySetWorldObjects", "f02b01e47d5a7ea0"),
            (typeof(MachineDisintegrator), "SetDisintegratorInventory", "5d0fe3b40041ff4b"),
            (typeof(MachineDisintegrator), "TryToDesintegrate", "b99ad10e410f05f0"),
            (typeof(MachineDisintegrator), "GetBreakEvery", "37c6cb7e85adc3bb"),
            (typeof(MachineDisintegrator), "OnDestroy", "c2aad1b244889229"),
        } },
        new Feature { Name = "DroneCargoIcons", Enabled = () => Settings.DroneCargoIcons, Update = DroneCargoIcons.Update, Patches = new[] { typeof(DroneCargoIcons) }, ReliesOn = new[] {
            (typeof(UiWindowMap), "OnOpen", "9cdc44052dba3529"),
            (typeof(UiWindowMap), "OnClose", "36c8e4f78946c42c"),
            (typeof(LogisticManager), "SetDronesMapVisibility", "aa067e30e61155b3"),
            (typeof(Drone), "SetMapMarkerVisibility", "a8392bf6eff607c4"),
        } },
        new Feature { Name = "DeconstructDroneStations", Enabled = () => Settings.DeconstructDroneStations, Patches = new[] { typeof(DeconstructDroneStations) }, ReliesOn = new[] {
            (typeof(ActionDeconstructible), "CheckDeconstructOnServer", "8144ed7fd413e562"),
            (typeof(GroupNetworkBase), "DeconstructServerRpc", "0b6d7116dcc8f4ec"),
            (typeof(GroupNetworkBase), "FinalDeconstructServer", "2474f10f68b02c2b"),
            (typeof(MachineDroneStation), "TryToReleaseOneDrone", "9f563fda0dc8e009"),
            (typeof(MachineDroneStation), "ReturnDroneToStation", "0220c378438c76b3"),
            (typeof(MachineDroneStation), "GetNumberOfDronesInStation", "264e318938544d76"),
            (typeof(Drone), "AddDroneToFleet", "5a568cca5e4ea1d3"),
            (typeof(Drone), "SetLogisticTask", "851d4c233823b2d3"),
            (typeof(Drone), "GoToStation", "91010105b47ddb2e"),
            (typeof(LogisticManager), "RemoveDroneStation", "0cca00ea6b6be954"),
        } },
    };

    public static IEnumerable<Feature> All => Performance.Concat(Tweaks);
}
