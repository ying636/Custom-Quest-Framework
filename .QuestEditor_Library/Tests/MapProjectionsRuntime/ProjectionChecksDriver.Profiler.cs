using System.Text.Json;
using QuestEditor_Library;
using RimWorld;
using UnityEngine;
using UnityStubs.Rendering;
using Verse;
using Verse.ProfilerUI;
using Waylith.Profiling;
using Waylith.Profiling.Instrumentation;

namespace CQF.MapProjectionChecks;

public sealed partial class ProjectionChecksDriver
{
    private IEnumerable<object?> CheckProjectionProfiler()
    {
        Find.TickManager.Pause();
        CQFMapProjectionContext.ReturnToHost();
        Find.MainTabsRoot.SetCurrentTab(null, playSound: false);
        Find.CameraDriver.SetRootPosAndSize(new Vector3(44f, 0f, 34f), 32f);
        GameComponent_CQFProjectionUI.Instance!.AcquireSource(source!);
        MapComponent_CQFMapProjections component = host!.GetComponent<MapComponent_CQFMapProjections>();
        CQFMapProjection[] original = component.Projections.ToArray();
        foreach (CQFMapProjection projection in original) projection.enabled = false;
        List<CQFMapProjection> probes = new();
        for (int i = 0; i < 4; i++) probes.Add(component.Add(new CQFMapProjection
        {
            id = "CQF_Profiler_" + i, sourceMap = source, destination = new CellRect(10 + i * 18, 22, 16, 12), enabled = false
        }));
        ProfilerPrefsData prefs = ProfilerPrefs.Current;
        List<string> oldTargets = prefs.instrumentationTargets;
        bool oldInstrumentation = prefs.instrumentation, oldAlloc = prefs.allocTracking, oldMute = prefs.autoMuteTrivial, oldMain = prefs.mainThreadOnly;
        int oldHistory = prefs.historyCapacity;
        prefs.instrumentationTargets = new()
        {
            "CQF.MapProjections!QuestEditor_Library.MapComponent_CQFMapProjections::MapComponentDraw",
            "CQF.MapProjections!QuestEditor_Library.GameComponent_CQFProjectionUI::GameComponentOnGUI",
            "CQF.MapProjections!QuestEditor_Library.GameComponent_CQFProjectionUI::GameComponentUpdate",
            "CQF.MapProjections!QuestEditor_Library.CQFMapProjectionContext::BeginGUI",
            "CQF.MapProjections!QuestEditor_Library.CQFMapProjectionRenderer::GetInputCamera"
        };
        prefs.instrumentation = true;
        prefs.allocTracking = true;
        prefs.autoMuteTrivial = false;
        prefs.mainThreadOnly = true;
        prefs.historyCapacity = 2000;
        string directory = Path.Combine(Bootstrap.Output, "Profiler");
        Directory.CreateDirectory(directory);
        try
        {
            CheckFrequentCalls(directory);
            FrameProfiler.SetEnabled(true);
            ProfilerPrefs.Apply();
            FrameProfiler.ClearMutedLabels();
            Check(ProfilerInstrumentation.IsSupported && ProfilerInstrumentation.IsEnabled, "native frame profiler instrumentation is supported and enabled for projections");
            ProfilerSession session = new();
            for (int population = 0; population < 2; population++)
            {
                if (population == 1)
                    for (int i = 0; i < 48; i++)
                    {
                        Pawn pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                        int z = 14 + i / 12 * 2;
                        GenSpawn.Spawn(pawn, new IntVec3(22 + i % 12 * 2, 0, z == 20 ? 22 : z), source!);
                    }
                foreach ((string name, int count, int refresh, bool play) in new[]
                {
                    ("None", 0, 1, false), ("OneDisplay", 1, 1, false), ("OneDisplayEvery6", 1, 6, false),
                    ("OnePlayable", 1, 1, true), ("FourIndependent", 4, 1, false), ("FourDisplays", 4, 1, false),
                    ("FourDisplaysRepeat", 4, 1, false), ("FourIndependentRepeat", 4, 1, false), ("FourCrops", 4, 1, false)
                })
                {
                    CQFMapProjectionContext.ReturnToHost();
                    for (int i = 0; i < probes.Count; i++)
                    {
                        probes[i].enabled = i < count;
                        probes[i].AllowFrameSharing = !name.StartsWith("FourIndependent", StringComparison.Ordinal);
                        probes[i].sourceRect = name == "FourCrops" ? new CellRect(i * 10, 0, 50, 40) : CellRect.Empty;
                        probes[i].refreshFrames = refresh;
                        probes[i].mode = play && i == 0 ? CQFMapProjectionMode.Control : CQFMapProjectionMode.Display;
                    }
                    if (play) CQFMapProjectionContext.Focus(host, probes[0]);
                    session.SetPaused(false);
                    foreach (object? wait in Frames(35)) yield return wait;
                    session.ClearFrames();
                    Bootstrap.ProfilerRenderCalls = 0;
                    Bootstrap.ProfilerSampling = true;
                    foreach (object? wait in Frames(120)) yield return wait;
                    session.SetPaused(true);
                    Bootstrap.ProfilerSampling = false;
                    int observedRenders = Bootstrap.ProfilerRenderCalls;
                    foreach (object? wait in Frames(12)) yield return wait;
                    session.JumpToNewest();
                    session.Poll();
                    List<FrameProfiler.FrameSnapshot> frames = new();
                    session.CollectFrames(120, frames);
                    string scenario = population + "-" + name;
                    Check(frames.Count == 120 && frames.All(frame => frame.overflowedScopes == 0 && frame.unbalancedEnds == 0 && frame.droppedEvents == 0),
                        "native profiler exports 120 complete frames without dropped events: " + scenario);
                    Dictionary<int, (double Total, double Self, long Calls, long Alloc, long SelfAlloc)> totals = new();
                    foreach (FrameProfiler.FrameSnapshot frame in frames)
                        for (int i = 0; i < frame.pathEntryCount; i++)
                        {
                            var entry = frame.pathEntries[i];
                            totals.TryGetValue(entry.pathId, out var previous);
                            totals[entry.pathId] = (previous.Total + entry.totalMicroseconds, previous.Self + entry.selfMicroseconds,
                                previous.Calls + entry.calls, previous.Alloc + entry.allocBytes, previous.SelfAlloc + entry.selfAllocBytes);
                        }
                    var scopes = totals.Select(pair => new { Path = ProjectionProfilerPath(pair.Key), TotalUs = pair.Value.Total, SelfUs = pair.Value.Self,
                        pair.Value.Calls, AllocBytes = pair.Value.Alloc, SelfAllocBytes = pair.Value.SelfAlloc }).ToArray();
                    File.WriteAllText(Path.Combine(directory, scenario + ".json"), JsonSerializer.Serialize(new
                    {
                        Scenario = scenario, Frames = frames.Count, SourceMapSize = source!.Size.ToString(), SourcePawns = source.mapPawns.AllPawnsSpawned.Count,
                        Projections = count, RefreshFrames = refresh, Playable = play, Resolution = 1024, SourceRegion = name == "FourCrops" ? "four distinct crops" : "whole map", PausedGame = true,
                        ObservedRenders = observedRenders, ProfilerInstrumentation.InstrumentedMethodCount, FrameProfiler.AllocationTrackingSupported,
                        HostView = Find.CameraDriver.CurrentViewRect.ToString(), HostCamera = Current.Camera.transform.position.ToString(),
                        FrameProfiler.AllocationTracking, Scopes = scopes, NativeFrames = frames.Select(frame => new { frame.frameIndex, frame.totalMs, frame.tickDelta }),
                        Method = "Actual renderer in a native FrameProfiler outer scope; method instrumentation on map draw and UI; 35 warmup and 120 sampled frames; source map remains active; CPU timings include profiling overhead"
                    }, new JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
                    Check(count == 0 ? observedRenders == 0 : observedRenders > 0 && scopes.Any(scope => scope.Path.Contains("CQF_ProjectionRender") && scope.Calls > 0),
                        "native profiler and independent counters observe expected projection rendering: " + scenario);
                    if (count == 4)
                    {
                        bool shared = name.StartsWith("FourDisplays", StringComparison.Ordinal);
                        Check(observedRenders == (shared ? 120 : 480) && probes.All(p => p.Texture != null)
                            && probes.Select(p => p.Texture).Distinct().Count() == (shared ? 1 : 4),
                            $"distinct capture count and live textures agree: {scenario} captures={observedRenders}");
                        if (name == "FourDisplays") ScreenCapture.CaptureScreenshot(Path.Combine(directory, scenario + ".png"));
                    }
                }
            }
            foreach (object? wait in CheckSharedFrames(probes)) yield return wait;
            Find.WindowStack.Add(new Window_FrameProfiler());
            foreach (object? wait in Frames(4)) yield return wait;
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, "NativeProfiler.png"));
            foreach (object? wait in Frames(3)) yield return wait;
            Find.WindowStack.WindowOfType<Window_FrameProfiler>()!.Close();
        }
        finally
        {
            Bootstrap.ProfilerSampling = false;
            FrameProfiler.SetEnabled(false);
            prefs.instrumentationTargets = oldTargets;
            prefs.instrumentation = oldInstrumentation;
            prefs.allocTracking = oldAlloc;
            prefs.autoMuteTrivial = oldMute;
            prefs.mainThreadOnly = oldMain;
            prefs.historyCapacity = oldHistory;
            ProfilerPrefs.Apply();
            CQFMapProjectionContext.ReturnToHost();
            foreach (CQFMapProjection projection in probes) component.Remove(projection.id);
            foreach (CQFMapProjection projection in original) projection.enabled = true;
            GameComponent_CQFProjectionUI.Instance!.ReleaseSource(source!);
        }
    }

    private IEnumerable<object?> CheckSharedFrames(List<CQFMapProjection> probes)
    {
        foreach (var p in probes) p.sourceRect = CellRect.Empty;
        probes[3].AllowFrameSharing = false;
        foreach (object? wait in Frames(8)) yield return wait;
        RenderTexture first = probes[0].Texture!;
        Check(first != null && first == probes[1].Texture && first == probes[2].Texture && first != probes[3].Texture
            && CameraTextureRenderer.Current.TryReadPixels(first, out byte[] shared)
            && CameraTextureRenderer.Current.TryReadPixels(probes[3].Texture!, out byte[] separate)
            && shared.Length > 1000 && shared.AsSpan().SequenceEqual(separate), "shared projection pixels equal a simultaneous independent capture");
        probes[0].enabled = false;
        foreach (object? wait in Frames(8)) yield return wait;
        Check(probes[0].Texture == null && probes[1].Texture == first && probes[2].Texture == first
            && CameraTextureRenderer.Current.TryReadPixels(first!, out _), "removing the first display preserves the remaining texture past retirement");
        probes[2].sourceRect = new CellRect(10, 10, 40, 30);
        foreach (object? wait in Frames(4)) yield return wait;
        Check(probes[1].Texture == first && probes[2].Texture != first && probes[2].TextureBounds.width == 40f,
            "changing one source rectangle separates the captures");
        probes[2].sourceRect = CellRect.Empty;
        probes[2].RefreshFramesForView = (_, _, _) => 1;
        foreach (object? wait in Frames(4)) yield return wait;
        Check(probes[1].Texture != probes[2].Texture, "custom view refresh keeps an independent texture");
        probes[2].RefreshFramesForView = null;
        probes[2].mode = CQFMapProjectionMode.Control;
        foreach (object? wait in Frames(4)) yield return wait;
        Check(probes[1].Texture != probes[2].Texture, "control and display projections stay independent");
        probes[2].mode = CQFMapProjectionMode.Display;
        foreach (object? wait in Frames(4)) yield return wait;
        Check(probes[1].Texture == probes[2].Texture, "matching displays resume sharing");
    }

    private void CheckFrequentCalls(string directory)
    {
        GameComponent_LevelSchedule schedule = GameComponent_LevelSchedule.GetComp;
        List<LevelSchedule> original = schedule.schedules_CD;
        var timers = Enumerable.Range(0, 100).Select(_ => new LevelSchedule { CD = 200000 }).ToList();
        IncidentWorker worker = IncidentDefOf.Eclipse.Worker;
        IncidentParms parms = new() { target = host };
        GameComponent_CQFProjectionUI ui = GameComponent_CQFProjectionUI.Instance!;
        BiomeDef expected = host!.Biome;
        var samples = new List<object>();
        try
        {
            schedule.schedules_CD = timers;
            Measure("Cooldown100", schedule.GameComponentTick);
            Check(timers.Count == 100 && timers.All(timer => timer.CD == 50000), "each active cooldown advances once per tick");
            timers[0].CD = timers[2].CD = 1;
            LevelSchedule survivor = timers[1];
            schedule.GameComponentTick();
            Check(timers.Count == 98 && timers[0] == survivor && survivor.CD == 49999, "expired cooldowns leave remaining timers in order");
            Measure("Incident", () =>
            {
                bool result = true;
                if (!Patch_DisableIncident.prefix(worker, ref result, parms) || !result) throw new InvalidOperationException("Unexpected incident veto");
            });
            Measure("Biome", () =>
            {
                if (host.Biome != expected) throw new InvalidOperationException("Unexpected biome change");
            });
            Check(ui.IsSourceHeld(source!) && ui.Session == null, "held-source sample runs without an editor session");
            for (int round = 0; round < 7; round++)
                Measure(round == 0 ? "HeldSource" : "HeldSource" + round, ui.GameComponentUpdate);
            Pawn pawn = source!.mapPawns.AllPawnsSpawned.First();
            MapComponent_CustomMapData data = source.GetComponent<MapComponent_CustomMapData>();
            Check(data.Triggers.Count == 0, "damage baseline has no registered triggers");
            Measure("DamageEmpty", () => Patch_PawnDamaged.PostFix(pawn, default));
            var attach = HarmonyLib.AccessTools.Method(typeof(CQFAction).Assembly.GetType("QuestEditor_Library.CQFCinematicJobBinding"), "AttachDriver")
                .CreateDelegate<Action<Verse.AI.Job, Verse.AI.JobDriver>>();
            Verse.AI.Job job = JobMaker.MakeJob(JobDefOf.Goto, pawn.Position);
            Verse.AI.JobDriver driver = job.MakeDriver(pawn);
            Measure("NoCinematicJob", () => attach(job, driver));
            File.WriteAllText(Path.Combine(directory, "FrequentCalls.json"), JsonSerializer.Serialize(samples));
        }
        finally { schedule.schedules_CD = original; }

        void Measure(string name, Action action)
        {
            for (int i = 0; i < 30000; i++) action();
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < 120000; i++) action();
            double totalUs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            samples.Add(new { Name = name, Calls = 120000, TotalUs = totalUs, Bytes = bytes });
        }
    }

    private static string ProjectionProfilerPath(int id)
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
