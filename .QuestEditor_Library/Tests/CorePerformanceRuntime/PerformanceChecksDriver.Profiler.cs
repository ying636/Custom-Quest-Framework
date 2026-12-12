using System.Text.Json;
using HarmonyLib;
using QuestEditor_Library;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;
using Verse.ProfilerUI;
using Waylith.Profiling;
using Waylith.Profiling.Instrumentation;

namespace CQF.CorePerformanceChecks;

public sealed partial class PerformanceChecksDriver
{
    private static IEnumerable<object?> Profile(MapComponent_CustomMapData data, CustomTrap[] traps, Action<CustomTrap> tickTrap,
        Map map, Map submap)
    {
        Func<WildAnimalSpawner, bool> ecosystemFull = AccessTools.PropertyGetter(typeof(WildAnimalSpawner), nameof(WildAnimalSpawner.AnimalEcosystemFull))
            .CreateDelegate<Func<WildAnimalSpawner, bool>>();
        Func<MixedBiomeMapComponent, IntVec3, BiomeDef> biomeAt = AccessTools.Method(typeof(MixedBiomeMapComponent), nameof(MixedBiomeMapComponent.GetBiomeAt))
            .CreateDelegate<Func<MixedBiomeMapComponent, IntVec3, BiomeDef>>();
        MixedBiomeMapComponent submapBiomes = submap.MixedBiomeComp;
        IntVec3 submapCenter = submap.Center;
        Func<Map, IEnumerable<BiomeDef>> mapBiomes = AccessTools.PropertyGetter(typeof(Map), nameof(Map.Biomes))
            .CreateDelegate<Func<Map, IEnumerable<BiomeDef>>>();
        MapComponent_CQFEcology ecology = submap.GetComponent<MapComponent_CQFEcology>();
        BiomeDef? originalOverride = ecology.Biome;
        ProfilerPrefsData prefs = ProfilerPrefs.Current;
        List<string> oldTargets = prefs.instrumentationTargets;
        bool oldInstrumentation = prefs.instrumentation, oldAlloc = prefs.allocTracking, oldMute = prefs.autoMuteTrivial, oldMain = prefs.mainThreadOnly;
        int oldHistory = prefs.historyCapacity;
        prefs.instrumentationTargets = new()
        {
            "QuestEditor_Library!QuestEditor_Library.CustomTrap::Tick",
            "QuestEditor_Library!QuestEditor_Library.MapComponent_CustomMapData::MapComponentTick"
        };
        prefs.instrumentation = true;
        prefs.allocTracking = true;
        prefs.autoMuteTrivial = false;
        prefs.mainThreadOnly = true;
        prefs.historyCapacity = 2000;
        FrameProfiler.SetEnabled(true);
        ProfilerPrefs.Apply();
        FrameProfiler.ClearMutedLabels();
        ProfilerSession session = new();
        List<object> results = new();
        try
        {
            Check(ProfilerInstrumentation.IsSupported && ProfilerInstrumentation.IsEnabled && FrameProfiler.AllocationTrackingSupported,
                "native profiler and allocation tracking are available");
            CQFCompositeSite? site = null;
            Quest? siteQuest = null;
            var status = AccessTools.Method(typeof(GameComponent_MapManager), "GetCompositeMapStatus")
                .CreateDelegate<Func<Map, (bool HasColonists, bool KeptAwake)>>(GameComponent_MapManager.Instance!);
            foreach (string scenario in new[] { "MapEmpty", "Map100Schedules", "100IdleTraps", "100PollingTraps", "100TriggeredTraps", "MainMapAnimals", "SubmapAnimals", "NonMixedCellBiome", "OverriddenBiomeList",
                "CompositeSiteEmpty", "CompositeStatus", "CompositeSiteDense", "CompositeStatusDense", "CompositeSiteOccupied",
                "MapFirstTickDense", "MapSpawnUntagged", "MapSpawnTagged" })
            {
                if (scenario == "CompositeSiteEmpty")
                {
                    Check(TileFinder.TryFindNewSiteTile(out PlanetTile tile, map.Tile, allowCaravans: false), "site benchmark tile found");
                    Slate slate = new();
                    slate.Set("targetTile", tile);
                    siteQuest = QuestUtility.GenerateQuestAndMakeAvailable(DefDatabase<QuestScriptDef>.GetNamed("CQF_TestCompositeSiteQuest"), slate);
                    yield return null;
                    site = (CQFCompositeSite)Find.WorldObjects.WorldObjectAt(tile, CQFCompositeMapDefs.CQF_CompositeSite);
                    var instance = (CQFCompositeMapInstance)AccessTools.Method(typeof(GameComponent_MapManager), "GenerateCompositeSiteMap")
                        .Invoke(GameComponent_MapManager.Instance, new object[] { site })!;
                    Map east = instance.GetMap("East")!;
                    CameraJumper.TryJump(east.Center, east, CameraJumper.MovementMode.Cut);
                    site.Map.generationTick = Find.TickManager.TicksGame - 10;
                    Check(site.ShouldRemoveMapNow(out _), "empty composite site can be removed before sampling");
                }
                if (scenario == "CompositeSiteOccupied")
                {
                    GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
                    Map east = manager.Activate(manager.GetCompositeMap(site!.Map)!.GetMap("East")!);
                    Pawn pawn = map.mapPawns.FreeColonistsSpawned.First();
                    pawn.DeSpawn();
                    GenSpawn.Spawn(pawn, new IntVec3(6, 0, 6), east);
                }
                if (scenario == "CompositeSiteDense")
                {
                    Map entry = site!.Map;
                    int count = 0;
                    foreach (IntVec3 cell in entry.AllCells)
                    {
                        if (cell.GetThingList(entry).Count != 0) continue;
                        GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Steel), cell, entry);
                        if (++count == 400) break;
                    }
                    Check(count == 400, "dense composite entry has 400 additional steel stacks");
                }
                Map? statusMap = scenario is "CompositeStatus" or "CompositeStatusDense" ? site!.Map : null;
                int removable = 0, idle = 0;
                WildAnimalSpawner? spawner = scenario switch
                {
                    "MainMapAnimals" => map.wildAnimalSpawner,
                    "SubmapAnimals" => submap.wildAnimalSpawner,
                    _ => null
                };
                bool profileBiome = scenario == "NonMixedCellBiome";
                bool profileBiomeList = scenario == "OverriddenBiomeList";
                if (profileBiomeList) ecology.Biome = BiomeDefOf.TemperateForest;
                BiomeDef expectedBiome = profileBiome || profileBiomeList ? submap.Biome : null!;
                int fullEcosystems = 0, matchingBiomes = 0;
                bool expectedFull = spawner != null && ecosystemFull(spawner);
                data.pawnSpawnDatas_Tick.Clear();
                var firstTick = scenario == "MapFirstTickDense" ? site!.Map.GetComponent<MapComponent_CustomMapData>() : null;
                PerformanceSpawnData? spawn = null;
                string oldTag = data.questTag;
                if (scenario is "MapSpawnUntagged" or "MapSpawnTagged")
                {
                    data.questTag = scenario == "MapSpawnTagged" ? "Quest" + siteQuest!.id : "";
                    spawn = new PerformanceSpawnData { timeToSpawn = 0, count = new IntRange(1, 1) };
                    data.pawnSpawnDatas_Tick.Add(new PawnDataWithPosAndTime { data = spawn, position = map.Center });
                }
                if (scenario == "Map100Schedules")
                    for (int i = 0; i < 100; i++) data.pawnSpawnDatas_Tick.Add(new PawnDataWithPosAndTime
                    { data = new PawnSpawnData { timeToSpawn = int.MaxValue }, position = new IntVec3(16, 0, 16) });
                foreach (CustomTrap trap in traps)
                {
                    trap.TrapComps.Clear();
                    if (scenario is "100PollingTraps" or "100TriggeredTraps") trap.TrapComps.Add(new TrapComp
                    {
                        mode = ActionTriggerMode.Tick, tick = scenario == "100TriggeredTraps" ? 1 : int.MaxValue,
                        actions = scenario == "100TriggeredTraps" ? new() { new PerformanceAction { ExpectedTrap = trap } } : new()
                    });
                }
                session.SetPaused(false);
                string label = "CQF_CoreWorkload_" + scenario;
                long allocated = 0, observedCalls = 0;
                for (int frame = 0; frame < 150; frame++)
                {
                    if (frame == 30) session.ClearFrames();
                    if (site != null && GameComponent_MapManager.Instance!.IsHibernating(
                        GameComponent_MapManager.Instance.GetCompositeMap(site.Map)!.GetMap("East")))
                        throw new InvalidOperationException("The viewed region must remain active during the benchmark.");
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    using (FrameProfiler.Scope(label))
                    {
                        if (firstTick != null)
                        {
                            for (int i = 0; i < 1000; i++)
                            {
                                firstTick.init = false;
                                firstTick.Submaps.Clear();
                                firstTick.MapComponentTick();
                            }
                        }
                        else if (spawn != null)
                        {
                            for (int i = 0; i < 1000; i++) data.MapComponentTick();
                        }
                        else if (statusMap != null)
                        {
                            for (int i = 0; i < 1000; i++)
                                if (status(statusMap) == (false, false)) idle++;
                        }
                        else if (site != null)
                        {
                            for (int i = 0; i < 1000; i++)
                                if (site.ShouldRemoveMapNow(out _)) removable++;
                        }
                        else if (spawner != null)
                        {
                            for (int i = 0; i < 1000; i++)
                                if (ecosystemFull(spawner)) fullEcosystems++;
                        }
                        else if (profileBiome)
                        {
                            for (int i = 0; i < 1000; i++)
                                if (biomeAt(submapBiomes, submapCenter) == expectedBiome) matchingBiomes++;
                        }
                        else if (profileBiomeList)
                        {
                            for (int i = 0; i < 1000; i++)
                                if (mapBiomes(submap).Single() == expectedBiome) matchingBiomes++;
                        }
                        else if (scenario.StartsWith("Map", StringComparison.Ordinal))
                            for (int i = 0; i < 1000; i++) data.MapComponentTick();
                        else
                            for (int repeat = 0; repeat < 10; repeat++)
                                foreach (CustomTrap trap in traps) tickTrap(trap);
                    }
                    if (frame >= 30) { allocated += GC.GetAllocatedBytesForCurrentThread() - before; observedCalls += 1000; }
                    yield return null;
                }
                session.SetPaused(true);
                data.questTag = oldTag;
                if (firstTick != null)
                    Check(firstTick.init && firstTick.Submaps.Single() == GameComponent_MapManager.Instance!.GetCompositeMap(site!.Map)!.GetMap("East")!.Parent,
                        "first tick registers exactly the east submap among 400 steel stacks");
                else if (spawn != null)
                {
                    Check(spawn.Calls == 150000 && spawn.LastQuest == (scenario == "MapSpawnTagged" ? siteQuest : null),
                        "scheduled spawn resolves the expected quest: " + scenario);
                    if (scenario == "MapSpawnTagged")
                    {
                        foreach (string tag in new[] { "Quest0" + siteQuest!.id, "Quest" + siteQuest.id + " ", "quest" + siteQuest.id })
                        {
                            data.questTag = tag;
                            data.MapComponentTick();
                            Check(spawn.LastQuest == null, "noncanonical tag stays unmatched: " + tag);
                        }
                        data.questTag = oldTag;
                    }
                }
                else if (statusMap != null)
                    Check(idle == 150000, "empty region stays idle: " + scenario);
                else if (site != null)
                    Check(removable == (scenario == "CompositeSiteOccupied" ? 0 : 150000), "site removal stays consistent: " + scenario);
                if (spawner != null)
                    Check(fullEcosystems == (expectedFull ? 150000 : 0), "animal capacity stays consistent across samples: " + scenario);
                if (profileBiome || profileBiomeList)
                    Check(matchingBiomes == 150000, "the biome stays consistent across samples: " + scenario);
                if (scenario == "Map100Schedules")
                    Check(data.pawnSpawnDatas_Tick.All(schedule => schedule.time == 150000), "all scheduled spawn timers advance once per measured call");
                if (scenario == "100TriggeredTraps")
                    Check(traps.All(trap => trap.TrapComps[0].actions[0] is PerformanceAction { Calls: 1500, IsolatedTargets: true, CorrectTarget: true }),
                        "all trap actions execute the fixed workload with valid independent targets");
                for (int i = 0; i < 12; i++) yield return null;
                session.JumpToNewest();
                session.Poll();
                List<FrameProfiler.FrameSnapshot> frames = new();
                session.CollectFrames(120, frames);
                Check(frames.Count == 120 && frames.All(frame => frame.overflowedScopes == 0 && frame.unbalancedEnds == 0 && frame.droppedEvents == 0),
                    "native profiler exports 120 complete frames: " + scenario);
                Dictionary<int, (double Total, long Calls, long Alloc)> totals = new();
                foreach (FrameProfiler.FrameSnapshot frame in frames)
                    for (int i = 0; i < frame.pathEntryCount; i++)
                    {
                        var entry = frame.pathEntries[i];
                        totals.TryGetValue(entry.pathId, out var previous);
                        totals[entry.pathId] = (previous.Total + entry.totalMicroseconds, previous.Calls + entry.calls, previous.Alloc + entry.allocBytes);
                    }
                var scopes = totals.Select(pair => new { Path = ProfilerPath(pair.Key), TotalUs = pair.Value.Total, pair.Value.Calls, AllocBytes = pair.Value.Alloc }).ToArray();
                Check(scopes.Any(scope => scope.Path.EndsWith("CQF_CoreWorkload_" + scenario, StringComparison.Ordinal) && scope.Calls > 0),
                    "native profiler captures the measured outer workload: " + scenario);
                Check(observedCalls == 120000, "fixed workload call count matches between runs: " + scenario);
                results.Add(new { Scenario = scenario, Frames = 120, ObservedCalls = observedCalls, DirectAllocatedBytes = allocated,
                    AnimalEcosystemFull = spawner == null ? (bool?)null : expectedFull,
                    ProfilerInstrumentation.InstrumentedMethodCount, Scopes = scopes,
                    NativeFrames = frames.Select(frame => new { frame.frameIndex, frame.totalMs, frame.tickDelta }).ToArray() });
            }
            File.WriteAllText(Path.Combine(Bootstrap.Output, "ProfilerResults.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            Find.WindowStack.Add(new Window_FrameProfiler());
            for (int i = 0; i < 4; i++) yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(Bootstrap.Output, "01-NativeProfiler.png"));
            for (int i = 0; i < 4; i++) yield return null;
            Find.WindowStack.WindowOfType<Window_FrameProfiler>()!.Close();
        }
        finally
        {
            ecology.Biome = originalOverride;
            FrameProfiler.SetEnabled(false);
            prefs.instrumentationTargets = oldTargets;
            prefs.instrumentation = oldInstrumentation;
            prefs.allocTracking = oldAlloc;
            prefs.autoMuteTrivial = oldMute;
            prefs.mainThreadOnly = oldMain;
            prefs.historyCapacity = oldHistory;
            ProfilerPrefs.Apply();
        }
    }

    private static string ProfilerPath(int id)
    {
        List<string> labels = new();
        var entries = ProfilerPathTable.Entries;
        while (id > ProfilerPathTable.VirtualRoot)
        {
            labels.Add(FrameProfiler.GetLabel(entries[id].labelId));
            id = entries[id].parentPathId;
        }
        labels.Reverse();
        return string.Join(" / ", labels);
    }
}
