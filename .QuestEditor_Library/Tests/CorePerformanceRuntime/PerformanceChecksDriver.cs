using System.Security.Cryptography;
using System.Text.Json;
using HarmonyLib;
using QuestEditor_Library;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.ProfilerUI;
using Waylith.Profiling;
using Waylith.Profiling.Instrumentation;

namespace CQF.CorePerformanceChecks;

public sealed partial class PerformanceChecksDriver : MonoBehaviour
{
    private void Update()
    {
        if (finished || LongEventHandler.AnyEventNowOrWaiting || Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null) return;
        try
        {
            routine ??= Run().GetEnumerator();
            if (routine.MoveNext()) return;
            routine.Dispose();
            routine = null;
            finished = true;
            File.AppendAllText(Path.Combine(Bootstrap.Output, "Checks.txt"), "COMPLETE\n");
            Application.Quit(0);
        }
        catch (Exception error)
        {
            File.AppendAllText(Path.Combine(Bootstrap.Output, "Checks.txt"), "FAIL " + error + "\n");
            Log.Error("[CQF.CorePerformanceChecks] " + error);
            finished = true;
            routine?.Dispose();
            Application.Quit(1);
        }
    }

    private IEnumerable<object?> Run()
    {
        Find.TickManager.Pause();
        string save = Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", "CQF_CorePerformance.rws");
        if (!File.Exists(save)) GameDataSaveLoader.SaveGame("CQF_CorePerformance");
        yield return null;
        string sceneHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(save)));
        Game previous = Current.Game;
        GameDataSaveLoader.LoadGame("CQF_CorePerformance");
        yield return null;
        Check(Current.Game != previous, "native fixed scene reload completes");
        Find.TickManager.Pause();
        Map map = Find.CurrentMap;
        MapComponent_CustomMapData data = map.GetComponent<MapComponent_CustomMapData>();
        data.MapComponentTick();
        data.pawnSpawnDatas_Tick.Clear();
        CustomTrap[] traps = new CustomTrap[100];
        ThingDef trapDefinition = DefDatabase<ThingDef>.GetNamed("QE_StonePressurePlate");
        for (int i = 0; i < traps.Length; i++)
        {
            traps[i] = (CustomTrap)ThingMaker.MakeThing(trapDefinition, GenStuff.DefaultStuffFor(trapDefinition));
            GenSpawn.Spawn(traps[i], new IntVec3(10 + i % 20, 0, 10 + i / 20), map);
            traps[i].TrapComps.Clear();
        }
        Action<CustomTrap> tickTrap = AccessTools.Method(typeof(CustomTrap), "Tick").CreateDelegate<Action<CustomTrap>>();
        Check(!CQFModuleLoader.IsLoaded("MapProjections") && !CQFModuleLoader.DomainLoaded, "main library workloads require no optional module");
        CheckBehavior(data, traps[0], tickTrap, map);
        CheckDamage(data, traps[0], traps[1]);
        Map submap = GenerateAnimalCheckMap(map);
        Check(submap.Parent is MapParent_Custom && submap.wildAnimalSpawner.AnimalEcosystemFull,
            "CQF submaps report a full animal ecosystem");
        CheckCellBiome(submap);
        File.WriteAllText(Path.Combine(Bootstrap.Output, "Scene.json"), JsonSerializer.Serialize(new
        {
            Save = save, SHA256 = sceneHash, Map = map.uniqueID, MapSize = map.Size.ToString(), Traps = traps.Length,
            MainMapPawns = map.mapPawns.AllPawnsSpawned.Count, SubmapPawns = submap.mapPawns.AllPawnsSpawned.Count,
            SubmapBiome = submap.Biome.defName, ModsConfig.OdysseyActive,
            CoreHarmonyTargets = new Harmony("QF_Patch").GetPatchedMethods().Count(),
            CellBiomePatched = Harmony.GetPatchInfo(AccessTools.Method(typeof(MixedBiomeMapComponent), nameof(MixedBiomeMapComponent.GetBiomeAt)))
                ?.Owners.Contains("QF_Patch") == true,
            CoreSHA256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(CustomTrap).Assembly.Location))),
            FixedWorkload = "1000 direct calls per sample frame, 30 warmup frames, 120 sampled frames; game simulation paused"
        }, new JsonSerializerOptions { WriteIndented = true }));
        foreach (object? wait in Profile(data, traps, tickTrap, map, submap)) yield return wait;
        foreach (CustomTrap trap in traps) trap.Destroy();
        data.pawnSpawnDatas_Tick.Clear();
    }

    private static Map GenerateAnimalCheckMap(Map source)
    {
        MapParent_Custom parent = (MapParent_Custom)WorldObjectMaker.MakeWorldObject(QEDefOf.QE_CustomMap_SubMap);
        parent.Tile = new PlanetTile(0, source.Tile.Layer);
        while (Current.Game.Maps.Any(map => map.Tile == parent.Tile))
            parent.Tile = new PlanetTile(parent.Tile.tileId + 1, source.Tile.Layer);
        parent.permanent = true;
        parent.SetFaction(Faction.OfPlayer);
        return GameTools.GenerateSubMap(new IntVec3(40, 1, 40), parent, parent.def.mapGenerator,
            Enumerable.Empty<GenStepWithParams>(), source);
    }

    private static void CheckCellBiome(Map map)
    {
        var getter = AccessTools.PropertyGetter(typeof(Map), nameof(Map.Biome));
        Check(Harmony.GetPatchInfo(getter)?.Postfixes.Count(p => p.owner == "QF_Patch") == 1, "biome getter is patched before the first override");
        MixedBiomeMapComponent mixed = map.MixedBiomeComp;
        MapComponent_CQFEcology ecology = map.GetComponent<MapComponent_CQFEcology>();
        BiomeDef originalBiome = map.Biome;
        BiomeDef overrideBiome = BiomeDefOf.TemperateForest;
        Check(originalBiome != overrideBiome && !mixed.IsMixedBiome && mixed.GetBiomeAt(map.Center) == originalBiome,
            "non-mixed submap initially resolves its native biome");
        ecology.Biome = overrideBiome;
        Check(map.Biome == overrideBiome, "first override updates the map biome immediately");
        IEnumerable<BiomeDef> firstBiomeList = map.Biomes;
        Check(firstBiomeList.Single() == overrideBiome, "the overridden map reports one biome");
        ecology.Biome = originalBiome;
        Check(map.Biomes.Single() == originalBiome && firstBiomeList.Single() == overrideBiome,
            "changing a biome override updates future queries while preserving earlier results");
        ecology.Biome = overrideBiome;
        Check(mixed.GetBiomeAt(map.Center) == overrideBiome && mixed.GetBiomeAt(IntVec3.Invalid) == overrideBiome,
            "non-mixed biome queries preserve the overridden map biome and original out-of-bounds behavior");
        mixed.biomeGrid = new bool[map.Area];
        mixed.biomeGrid[map.cellIndices.CellToIndex(map.Center)] = true;
        mixed.secondaryBiome = originalBiome;
        try
        {
            Check(mixed.GetBiomeAt(map.Center) == overrideBiome && mixed.GetBiomeAt(IntVec3.Zero) == overrideBiome,
                "ecology override applies to both biome zones");
            Check(mixed.GetBiomeAt(IntVec3.Invalid) == (ModsConfig.OdysseyActive ? null : overrideBiome),
                "mixed biome out-of-bounds query follows the active DLC rules");
            ecology.Biome = null;
            Check(Harmony.GetPatchInfo(getter)?.Postfixes.Count(p => p.owner == "QF_Patch") == 1, "repeated overrides do not stack patches");
            Check(mixed.GetBiomeAt(map.Center) == originalBiome && map.Biomes.SequenceEqual(map.TileInfo.Biomes),
                "removing the override restores the native biome queries");
        }
        finally
        {
            ecology.Biome = null;
            mixed.biomeGrid = null;
            mixed.secondaryBiome = null;
        }
    }

    private static void CheckDamage(MapComponent_CustomMapData data, Thing first, Thing second)
    {
        CQFAction_AddThingActionTrigger add = new() { key = "CQF_Test_Damage", actions = new() { new PerformanceAction() } };
        var targets = new Dictionary<string, TargetInfo> { ["CustomThing"] = first };
        add.RealWork(targets, null!);
        var triggers = (List<ThingActionTrigger>)AccessTools.Field(typeof(MapComponent_CustomMapData), "triggers").GetValue(data)!;
        var entry = triggers.Single(t => t.key == add.key);
        var probe = (PerformanceAction)entry.actions.Single();
        probe.ExpectedTrap = first;
        data.Notify_ThingDamaged(first, default);
        data.Notify_ThingDamaged(second, default);
        Check(probe.Calls == 1 && probe.CorrectTarget, "damage dispatch registers the first target and excludes unrelated things");
        targets["CustomThing"] = second;
        add.RealWork(targets, null!);
        add.RealWork(targets, null!);
        probe.ExpectedTrap = second;
        data.Notify_ThingDamaged(second, default);
        Check(probe.Calls == 2 && probe.CorrectTarget && entry.things.Count == 2, "later registration invalidates the damage index without duplicates");
        List<ThingActionTrigger> mutable = data.Triggers;
        PerformanceAction last = new() { ExpectedTrap = first };
        ThingActionTrigger next = new() { key = "CQF_Test_Nested", mode = ActionTriggerMode.Damaged, things = new() { first }, actions = new() { last } };
        mutable.Add(next);
        probe.Callback = () => mutable.Remove(next);
        data.Notify_ThingDamaged(first, default);
        data.Notify_ThingDamaged(first, default);
        Check(probe.Calls == 4 && last.Calls == 1 && last.CorrectTarget, "mutating trigger membership during damage preserves the current snapshot");
        mutable.Remove(entry);
    }

    private static void CheckBehavior(MapComponent_CustomMapData data, CustomTrap trap, Action<CustomTrap> tickTrap, Map map)
    {
        PerformanceSpawnData recipe = new() { timeToSpawn = 3, count = new IntRange(2, 2) };
        PawnDataWithPosAndTime schedule = new() { data = recipe, position = new IntVec3(16, 0, 16), time = 2 };
        data.pawnSpawnDatas_Tick.Add(schedule);
        data.MapComponentTick();
        Check(schedule.time == 3 && recipe.Calls == 0, "spawn scheduling preserves the strict greater-than threshold");
        data.MapComponentTick();
        Check(schedule.time == 0 && recipe.Calls == 2 && recipe.LastMap == map && recipe.LastPosition == schedule.position,
            "due spawn dispatch preserves count, reset and source coordinates");
        recipe.Callback = () => data.pawnSpawnDatas_Tick.Clear();
        schedule.time = 3;
        bool rejected = false;
        try { data.MapComponentTick(); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "spawn callback mutation remains a visible collection error");
        data.pawnSpawnDatas_Tick.Clear();
        data.pawnSpawnDatas_Tick = null!;
        data.MapComponentTick();
        data.pawnSpawnDatas_Tick = new();
        Check(true, "missing optional spawn schedule remains supported");
        PerformanceAction first = new() { ExpectedTrap = trap }, second = new() { ExpectedTrap = trap };
        TrapComp periodic = new() { mode = ActionTriggerMode.Tick, tick = 1, actions = new() { first, second } };
        trap.TrapComps.Add(periodic);
        tickTrap(trap);
        Check(first.Calls == 1 && second.Calls == 1 && first.IsolatedTargets && second.IsolatedTargets && first.CorrectTarget && second.CorrectTarget,
            "periodic trap actions preserve execution count and separate target dictionaries");
        periodic.tick = 0;
        tickTrap(trap);
        periodic.mode = ActionTriggerMode.Signal;
        periodic.tick = 1;
        tickTrap(trap);
        Check(first.Calls == 1 && second.Calls == 1, "zero interval and non-tick trap modes remain inactive during tick polling");
        periodic.mode = ActionTriggerMode.Tick;
        periodic.actions = new() { first };
        first.Callback = () => trap.TrapComps.Add(new TrapComp());
        rejected = false;
        try { tickTrap(trap); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "trap component mutation remains a visible collection error");
        trap.TrapComps.Clear();
        periodic.actions = new() { first };
        first.Callback = () => periodic.actions.Add(second);
        trap.TrapComps.Add(periodic);
        rejected = false;
        try { tickTrap(trap); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "trap action mutation remains a visible collection error");
        trap.TrapComps.Clear();
    }

    private static void Check(bool value, string text)
    {
        if (!value) throw new InvalidOperationException(text);
        File.AppendAllText(Path.Combine(Bootstrap.Output, "Checks.txt"), "PASS " + text + "\n");
    }

    private IEnumerator<object?>? routine;
    private bool finished;
}
