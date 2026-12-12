using HarmonyLib;
using QuestEditor_Library;
using RimWorld;
using UnityEngine;
using Verse;

namespace CQF.MapProjectionChecks;

public sealed partial class ProjectionChecksDriver
{
    private IEnumerable<object?> CheckProjectionConfiguration()
    {
        guiAction = () =>
        {
            control!.allowZoom = false;
            float zoom = control.ViewZoom;
            float camera = MainCameraZoomTarget;
            FirePlaying(actor!.DrawPos, EventType.ScrollWheel, delta: new Vector2(0f, -4f));
            control.ZoomView(0.5f, actor.DrawPos);
            Check(control.ViewZoom == zoom && MainCameraZoomTarget < camera, "disabled source zoom preserves public API lock while allowing main camera wheel zoom");
            Vector2 start = control.ScreenRect(Current.Camera).center;
            Rect before = control.ViewRect;
            FirePlayingScreen(start, EventType.MouseDown, 2);
            Vector3 cameraPosition = Current.Camera.transform.position;
            FirePlayingScreen(start + new Vector2(12f, 6f), EventType.MouseDrag, 2, new Vector2(12f, 6f));
            FirePlayingScreen(start + new Vector2(12f, 6f), EventType.MouseUp, 2);
            Check(control.ViewRect == before && Current.Camera.transform.position != cameraPosition, "zoom-disabled projections allow main camera panning without changing the source view");
            Find.CameraDriver.SetRootPosAndSize(new Vector3(44f, 0f, 34f), 32f);
            Find.CameraDriver.Update();
            control.allowZoom = true;
            control.ResetView();
            CellRect oldDestination = control.destination;
            control.destination = new CellRect(oldDestination.minX, oldDestination.minZ, 4, 4);
            control.matchCellSize = true;
            ClickPlaying(actor.DrawPos);
            camera = MainCameraZoomTarget;
            FirePlaying(actor.DrawPos, EventType.ScrollWheel, delta: new Vector2(0f, -4f));
            Check(Find.Selector.IsSelected(actor) && control.ViewZoom == 1f && control.DestinationBounds == oldDestination && MainCameraZoomTarget < camera,
                "one-to-one gameplay preserves source selection and cell scale while the main camera zooms");
            Find.CameraDriver.SetRootPosAndSize(new Vector3(44f, 0f, 34f), 32f);
            Find.CameraDriver.Update();
            control.matchCellSize = false;
            control.destination = oldDestination;
            savedViewportZoom = control.ViewZoom;
            savedViewportRect = control.ViewRect;
            List<System.Reflection.MethodBase> methods = Harmony.GetAllPatchedMethods().Where(method =>
            {
                Patches? patches = Harmony.GetPatchInfo(method);
                return patches != null && patches.Prefixes.Concat(patches.Postfixes).Concat(patches.Finalizers)
                    .Any(patch => patch.PatchMethod.DeclaringType?.Name.StartsWith("Patch_CQFProjection", StringComparison.Ordinal) == true);
            }).ToList();
            int expected = AccessTools.TypeByName("CameraPlus.EdgeUIInsets") == null ? 14 : 15;
            Check(methods.Count == expected && !methods.Any(method => method.DeclaringType == typeof(UI) && method.Name == "UIToMapPosition")
                && methods.Contains(AccessTools.Method(typeof(UI), nameof(UI.MapToUIPosition))),
                "projection keeps direct label conversion and native screen-to-map input");
            SetPointer(new Vector2(20f, UI.screenHeight - 20f), EventType.Repaint);
            using (new CQFMapProjectionContext(control, Current.Camera))
                Check(UI.MouseCell() == IntVec3.Invalid && !UI.MouseMapPosition().InBounds(source!), "native camera conversion preserves both distinct mouse boundary guards");
            Bootstrap.MousePosition = null;
            using CQFMapProjection probe = control.Copy();
            probe.destination = new CellRect(35, 20, 19, 27);
            probe.ZoomView(0.5f, probe.SourceBounds.CenterCell.ToVector3Shifted());
            Camera nativeCamera = Current.Camera;
            using CQFMapProjectionContext outer = new(probe, nativeCamera);
            Camera inputCamera = outer.InputCamera!;
            Vector3 beforePan = inputCamera.transform.position;
            using (new CQFMapProjectionContext(probe, nativeCamera)) probe.PanView(new Vector2(2f, 0f));
            Check(ReferenceEquals(Find.Camera, inputCamera) && inputCamera.transform.position != beforePan
                && (inputCamera.transform.position - probe.ToSource(nativeCamera.transform.position)).sqrMagnitude < 0.001f,
                "a nested view change refreshes the camera already read in the outer projection scope");
            foreach (IntVec3 cell in new[] { probe.VisibleCells.Min, probe.VisibleCells.CenterCell, probe.VisibleCells.Max })
            {
                Vector3 label = cell.ToVector3Shifted();
                Vector3 screen = nativeCamera.WorldToScreenPoint(probe.ToHost(label)) / Prefs.UIScale;
                Vector2 expectedPoint = new(screen.x, UI.screenHeight - screen.y);
                Vector2 actual = label.MapToUIPosition();
                Check((actual - expectedPoint).sqrMagnitude < 0.01f,
                    $"projected label aligns after nonuniform scaling, cropping and panning at {cell}: {actual} vs {expectedPoint}");
            }
        };
        runInput = true;
        while (runInput) yield return null;
        if (inputError != null) throw inputError;
        MapComponent_CQFMapProjections component = host!.GetComponent<MapComponent_CQFMapProjections>();
        CQFMapProjection cells = new() { id = "CQF_CellSizing", sourceMap = source, sourceRect = new CellRect(20, 12, 20, 10),
            destination = new CellRect(46, 22, 4, 4), matchCellSize = true, allowZoom = true };
        cells.Validate(host);
        Check(cells.DestinationBounds == new CellRect(46, 22, 20, 10) && !cells.CanZoom, "one-to-one configuration derives host dimensions from the source and overrides zoom permission");
        Vector3 origin = cells.ToHost(new Vector3(22.5f, 0f, 14.5f));
        Check(cells.ToHost(new Vector3(23.5f, 0f, 14.5f)) - origin == Vector3.right
            && cells.ToHost(new Vector3(22.5f, 0f, 15.5f)) - origin == Vector3.forward, "one source cell occupies exactly one host cell on both axes");
        cells.ZoomView(0.4f, new Vector3(25f, 0f, 15f));
        Check(cells.ViewZoom == 1f && cells.Copy().matchCellSize && cells.Copy().allowZoom, "one-to-one views resist programmatic zoom and copy both authoring settings");
        CQFAction_SetMapProjection action = new() { id = "CQF_CellSizingAction", sourceKey = "CQF_Source", sourceRect = cells.sourceRect,
            destination = cells.destination, allowZoom = false, matchCellSize = true, autoResolution = false };
        CQFAction_SetMapProjection copy = (CQFAction_SetMapProjection)action.Copy();
        Check(!copy.allowZoom && copy.matchCellSize && !copy.autoResolution, "submod action XML round trip preserves zoom, cell sizing and manual resolution");
        Dictionary<string, TargetInfo> targets = new() { ["Position"] = new TargetInfo(host.Center, host), ["CQF_Source"] = new TargetInfo(source!.Center, source) };
        copy.Work(targets, null!);
        CQFMapProjection saved = component.Projections.Single(projection => projection.id == action.id);
        Check(saved.DestinationBounds == cells.DestinationBounds && !saved.CanZoom && !saved.autoResolution,
            "submod action applies one-to-one sizing and resolution through the shared map component API");
        copy.destination = new CellRect(host.Size.x - 1, host.Size.z - 1, 1, 1);
        bool rejected = false;
        try { copy.Work(targets, null!); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected && component.Projections.Contains(saved), "out-of-bounds one-to-one actions preserve the existing projection");
        component.Remove(saved.id);
        GameComponent_CQFProjectionUI ui = GameComponent_CQFProjectionUI.Instance!;
        ui.BeginEdit(host, source: source);
        CQFMapProjectionEditSession session = ui.Session!;
        session.SetSourceArea(new CellRect(20, 12, 20, 10));
        foreach (object? wait in Frames(3)) yield return wait;
        guiAction = () =>
        {
            session.SetMatchCellSize(true);
            Check(session.Draft.matchCellSize && !session.Draft.CanZoom, "editor changes one-to-one sizing through the shared public authoring configuration");
            session.Placement.BeginPlace(new IntVec3(46, 0, 22));
            session.Placement.UpdatePointer(new IntVec3(50, 0, 26));
            session.Placement.EndGesture();
            Check(session.Draft.DestinationBounds == new CellRect(50, 26, 20, 10), "one-to-one placement moves its fixed cell footprint without stretching");
            session.Placement.BeginResize(0, session.Draft.DestinationBounds.Min);
            Check(!session.Placement.IsDragging, "one-to-one window corners cannot resize the source cell scale");
            session.SetSourceArea(new CellRect(20, 12, 12, 6));
            Check(session.Draft.DestinationBounds.Width == 12 && session.Draft.DestinationBounds.Height == 6, "changing a one-to-one source selection updates its host footprint");
        };
        runInput = true;
        while (runInput) yield return null;
        if (inputError != null) throw inputError;
        string directory = Path.Combine(Bootstrap.Output, "Configuration");
        Directory.CreateDirectory(directory);
        foreach (object? wait in Frames(4)) yield return wait;
        ScreenCapture.CaptureScreenshot(Path.Combine(directory, "CellSettings.png"));
        foreach (object? wait in Frames(3)) yield return wait;
        session.Cancel();
        cells.Dispose();
    }
}
