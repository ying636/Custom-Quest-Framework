using System.Collections;
using System.Reflection;
using System.Text.Json;
using QuestEditor_Library;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace CQF.CompositeSiteRuntime;

[StaticConstructorOnStartup]
public sealed class CompositeSiteChecks : MonoBehaviour
{
    static CompositeSiteChecks()
    {
        if (!GenCommandLine.CommandLineArgPassed("cqfcompositesitechecks")) return;
        File.WriteAllText(Path.Combine(Output, "Process.json"), JsonSerializer.Serialize(new
        {
            PID = Environment.ProcessId, ExecutablePath = Environment.ProcessPath,
            CommandLine = Environment.GetCommandLineArgs(), SaveData = GenFilePaths.SaveDataFolderPath,
            SteamAppId = Environment.GetEnvironmentVariable("SteamAppId"),
            SteamGameId = Environment.GetEnvironmentVariable("SteamGameId"),
            SteamOverlayGameId = Environment.GetEnvironmentVariable("SteamOverlayGameId"),
            Version = VersionControl.CurrentVersionStringWithRev
        }));
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            Prefs.EdgeScreenScroll = false;
            Prefs.VolumeMaster = 0f;
            GameObject owner = new("CQF_CompositeSiteChecks");
            DontDestroyOnLoad(owner);
            owner.AddComponent<CompositeSiteChecks>();
        });
    }

    private static string Output => GenCommandLine.TryGetCommandLineArg("cqfprojectionoutput", out string value)
        ? value : throw new InvalidOperationException("cqfprojectionoutput");
    private static string SaveName => "CQF_CompositeSite_" + Path.GetFileName(Output);

    private void Update()
    {
        if (finished) return;
        try
        {
            if (Time.realtimeSinceStartup > 220f) throw new TimeoutException("Stage " + stage);
            if (LongEventHandler.AnyEventNowOrWaiting || Current.ProgramState != ProgramState.Playing ||
                Current.Game == null || Find.AnyPlayerHomeMap == null || Time.realtimeSinceStartup < nextStageAt) return;
            Find.TickManager.Pause();
            switch (stage)
            {
                case 0: Prepare(); break;
                case 1: Arrive(); break;
                case 2: CheckArrival(); break;
                case 3: CrossRegion(); break;
                case 4: Save(); break;
                case 5: Load(); break;
                case 6: Reenter(); break;
                case 7: VerifyMapCleanup(); break;
                case 8: VerifyRegeneration(); break;
                case 9: CheckTexturePicker(); break;
                case 10: CapturePicker(); break;
                case 11: Complete(); break;
            }
        }
        catch (Exception error)
        {
            File.AppendAllText(Path.Combine(Output, "Checks.txt"), "FAIL " + error + Environment.NewLine);
            Log.Error(error.ToString());
            finished = true;
            Application.Quit(1);
        }
    }

    private void Prepare()
    {
        Map home = Find.AnyPlayerHomeMap;
        Check(TileFinder.TryFindNewSiteTile(out tile, home.Tile, allowCaravans: false), "test site tile found");
        Slate slate = new();
        slate.Set("targetTile", tile);
        QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamed("CQF_TestCompositeSiteQuest");
        Check(script.root is QuestNode_GenerateCompositeSite, "quest loads the new node from XML");
        QuestUtility.GenerateQuestAndMakeAvailable(script, slate);
        Next();
    }

    private void Arrive()
    {
        if (Find.WorldObjects.WorldObjectAt(tile, CQFCompositeMapDefs.CQF_CompositeSite) is not CQFCompositeSite site) return;
        siteId = site.ID;
        Check(site.Spawned && !site.HasMap && Find.WorldObjects.AllWorldObjects.Count(obj => obj.Tile == tile) == 1,
            "quest spawns one world site with deferred map generation");
        Check(site.ExpandingIcon == ContentFinder<Texture2D>.Get("Spawner") && site.Material != null,
            "both site icon paths resolve to real game assets");
        DepartToSite(site);
        Next();
    }

    private void CheckArrival()
    {
        CQFCompositeSite site = GetSite();
        if (site.Map == null || !caravan!.Destroyed) return;
        GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
        CQFCompositeMapInstance instance = manager.GetCompositeMap(site.Map)!;
        Map entry = site.Map;
        Map east = instance.GetMap("East")!;
        Check(instance.Maps.Count() == 2 && instance.Source == entry && instance.EntryMap == entry &&
            entry.Parent == site && !entry.IsPocketMap && east.IsPocketMap, "entry is the site map and east is a CQF pocket map");
        Pawn pawn = entry.mapPawns.FreeColonistsSpawned.Single();
        pawnId = pawn.thingIDNumber;
        entryId = entry.uniqueID;
        Check(pawn.Position == site.Definition.entryCell && entry == Find.CurrentMap, "caravan lands on entryCell and opens the entry area");
        Check(entry.listerThings.ThingsOfDef(CQFCompositeMapDefs.CQF_CompositeEntrance).Count == 1 &&
            east.listerThings.ThingsOfDef(CQFCompositeMapDefs.CQF_CompositeExit).Count == 1,
            "only the configured interior passage is created");
        Check(manager.GetReachableCQFMaps(entry).Contains(east) && manager.GetCQFMapAbove(entry, true) == null,
            "cross-map routes include east and the world entrance has no upstream map");
        Check(Find.ColonistBar.Entries.Any(line => line.map == entry) &&
            Find.ColonistBar.Entries.All(line => line.map != east), "the top colonist bar registers only the site's entry");
        ScreenCapture.CaptureScreenshot(Path.Combine(Output, "01-Entry.png"));
        Next();
    }

    private void CrossRegion()
    {
        Map entry = GetSite().Map;
        Pawn pawn = entry.mapPawns.FreeColonistsSpawned.Single();
        var portal = (CustomMapEntrance_Composite)entry.listerThings.ThingsOfDef(CQFCompositeMapDefs.CQF_CompositeEntrance).Single();
        portal.TryEnter(pawn);
        Next();
    }

    private void Save()
    {
        CQFCompositeSite site = GetSite();
        Map east = GameComponent_MapManager.Instance!.GetCompositeMap(site.Map)!.GetMap("East")!;
        if (!east.mapPawns.FreeColonistsSpawned.Any(pawn => pawn.thingIDNumber == pawnId)) return;
        for (int i = 0; i < 8; i++) Find.TickManager.DoSingleTick();
        Check(!site.ShouldRemoveMapNow(out _), "colonist in east protects the empty entry and entire site");
        eastId = east.uniqueID;
        GameDataSaveLoader.SaveGame(SaveName);
        Next();
    }

    private void Load()
    {
        previousGame = Current.Game;
        GameDataSaveLoader.LoadGame(SaveName);
        Next();
    }

    private void Reenter()
    {
        if (ReferenceEquals(previousGame, Current.Game)) return;
        CQFCompositeSite site = GetSite();
        GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
        CQFCompositeMapInstance instance = manager.GetCompositeMap(site.Map)!;
        Map east = instance.GetMap("East")!;
        Check(instance.EntryMap == site.Map && site.Map.uniqueID == entryId && east.uniqueID == eastId &&
            east.mapPawns.FreeColonistsSpawned.Any(pawn => pawn.thingIDNumber == pawnId), "save reload restores site, regions and colonist");
        DepartToSite(site);
        Check(caravan!.Destroyed && site.Map == instance.EntryMap && site.Map.uniqueID == entryId &&
            site.Map.mapPawns.FreeColonistsSpawned.Any(pawn => pawn.Position == site.Definition.entryCell),
            "a second caravan enters the same live entry map");
        Next();
    }

    private void VerifyMapCleanup()
    {
        CQFCompositeSite site = GetSite();
        GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
        Map entry = site.Map;
        Map east = manager.GetCompositeMap(entry)!.GetMap("East")!;
        var colonists = new[] { entry, east }.SelectMany(map => map.mapPawns.FreeColonistsSpawned).ToList();
        foreach (Pawn pawn in colonists) pawn.DeSpawn();
        Pawn animal = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), Faction.OfPlayer);
        GenSpawn.Spawn(animal, new IntVec3(6, 0, 6), east);
        CameraJumper.TryJump(entry.Center, entry, CameraJumper.MovementMode.Cut);
        Check(animal.carryTracker.innerContainer.TryAdd(colonists[0]), "carrier takes the unspawned colonist");
        manager.Hibernate(east);
        manager.GameComponentUpdate();
        Check(!manager.IsHibernating(east), "a carried colonist keeps the region active");
        Check(animal.carryTracker.innerContainer.Remove(colonists[0]), "carrier releases the colonist");
        Check(!site.ShouldRemoveMapNow(out _), "a caravan animal also protects the entire site");
        manager.Hibernate(east);
        manager.GameComponentUpdate();
        Check(manager.IsHibernating(east) && !site.ShouldRemoveMapNow(out _) && manager.IsHibernating(east),
            "a caravan animal protects its sleeping region without waking it");
        manager.Activate(east);
        animal.DeSpawn();
        colonists.Add(animal);
        Caravan departing = CaravanMaker.MakeCaravan(colonists, Faction.OfPlayer, site.Tile, true);
        CQFCompositeMapInstance external = manager.GenerateCompositeMap(site.Definition, entry, new IntVec3(10, 0, 10));
        Check(!site.ShouldRemoveMapNow(out _), "an external return path keeps the empty site loaded");
        manager.DestroyCompositeMap(external);
        manager.Hibernate(east);
        manager.GameComponentUpdate();
        Check(manager.IsHibernating(east) && east.Parent.Map == null, "empty east region sleeps outside the active map list");
        Check(site.ShouldRemoveMapNow(out bool removeSite) && !removeSite, "empty reenterable site can reclaim both maps");
        site.CheckRemoveMapNow();
        Check(site.Spawned && !site.HasMap && entry.Disposed && east.Disposed && manager.CompositeMaps.All(group => group.Source != entry) &&
            Find.World.pocketMaps.All(parent => parent.sourceMap != entry), "native site removal disposes the entire group and retains the world site");
        new CaravanArrivalAction_VisitCompositeSite(site).Arrived(departing);
        caravan = departing;
        Next();
    }

    private void VerifyRegeneration()
    {
        CQFCompositeSite site = GetSite();
        if (!site.HasMap || !caravan!.Destroyed) return;
        Check(site.Map.uniqueID != entryId && GameComponent_MapManager.Instance!.GetCompositeMap(site.Map)!.Maps.Count() == 2,
            "revisiting the retained world site regenerates a complete group");
        GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
        Map home = Find.AnyPlayerHomeMap;
        IntVec3 cell = home.AllCells.First(candidate => candidate.Standable(home) && candidate.GetFirstBuilding(home) == null);
        CQFCompositeMapInstance buildingInstance = manager.GenerateCompositeMap(site.Definition, home, cell);
        Check(buildingInstance.Source == home && buildingInstance.EntryMap != home &&
            cell.GetThingList(home).Any(thing => thing.def == CQFCompositeMapDefs.CQF_CompositeEntrance),
            "the original building entrance still generates a separate composite instance");
        manager.DestroyCompositeMap(buildingInstance);
        Check(manager.GetCompositeMap(site.Map)?.Maps.Count() == 2 && !home.Disposed,
            "removing a building instance leaves the native world site and source map intact");
        Next();
    }

    private void CheckTexturePicker()
    {
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        Type type = typeof(Dialog_SelectDialogImage);
        Dialog_SelectDialogImage picker = (Dialog_SelectDialogImage)type.GetConstructors(privateInstance).Single()
            .Invoke(new object[] { (Action<string>)(_ => { }), "Spawner", "SiteIconPath".Translate().ToString(), true });
        type.GetField("searchTerm", privateInstance)!.SetValue(picker, "Spawner");
        type.GetMethod("UpdateFilteredImages", privateInstance)!.Invoke(picker, null);
        var rows = (ICollection)type.GetField("filteredImages", privateInstance)!.GetValue(picker)!;
        Check(rows.Count > 0, "site icon picker finds textures outside the dialog image directory");
        Find.WindowStack.Add(picker);
        Next();
    }

    private void CapturePicker()
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(Output, "02-SiteIconPicker.png"));
        Next();
    }

    private void Complete()
    {
        finished = true;
        File.Delete(Path.Combine(GenFilePaths.SaveDataFolderPath, "Saves", SaveName + ".rws"));
        File.AppendAllText(Path.Combine(Output, "Checks.txt"), "COMPLETE" + Environment.NewLine);
        Application.Quit();
    }

    private void DepartToSite(CQFCompositeSite site)
    {
        Pawn pawn = Find.AnyPlayerHomeMap.mapPawns.FreeColonistsSpawned.First();
        pawn.DeSpawn();
        caravan = CaravanMaker.MakeCaravan(new[] { pawn }, Faction.OfPlayer, site.Tile, true);
        var action = new CaravanArrivalAction_VisitCompositeSite(site);
        Check(action.StillValid(caravan, site.Tile) && site.GetFloatMenuOptions(caravan).Count(option => option.Label == action.Label) == 1,
            "world site offers one valid caravan arrival");
        action.Arrived(caravan);
    }

    private CQFCompositeSite GetSite() => Find.WorldObjects.AllWorldObjects.OfType<CQFCompositeSite>().Single(site => site.ID == siteId);

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
        File.AppendAllText(Path.Combine(Output, "Checks.txt"), "PASS " + name + Environment.NewLine);
    }

    private void Next()
    {
        stage++;
        nextStageAt = Time.realtimeSinceStartup + 0.4f;
    }

    private int stage;
    private int siteId;
    private int pawnId;
    private int entryId;
    private int eastId;
    private float nextStageAt;
    private bool finished;
    private PlanetTile tile;
    private Caravan? caravan;
    private Game? previousGame;
}
