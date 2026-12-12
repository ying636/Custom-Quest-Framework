#if RIMWORLD_1_7
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFMapProjectionContext : IDisposable
{
    public CQFMapProjectionContext(CQFMapProjection projection, Camera hostCamera, Camera? renderCamera = null)
    {
        if (renderCamera == null) CQFMapProjectionsModule.EnsureInteraction();
        else CQFMapProjectionsModule.EnsureRendering();
        Enter(projection, hostCamera, renderCamera);
    }

    public CQFMapProjection Projection { get; private set; } = null!;
    public Camera HostCamera { get; private set; } = null!;
    public Camera? RenderCamera { get; private set; }
    public Camera? InputCamera => RenderCamera == null ? inputCamera ??= Projection.GetInputCamera(HostCamera) : null;
    public bool AllowsOutsidePointer { get; private set; }
    public CellRect VisibleCells
    {
        get
        {
            if (RenderCamera == null) return Projection.VisibleCells;
            Vector3 center = RenderCamera.transform.position;
            float halfHeight = RenderCamera.orthographicSize, halfWidth = halfHeight * RenderCamera.aspect;
            return CellRect.FromLimits(Mathf.FloorToInt(center.x - halfWidth), Mathf.FloorToInt(center.z - halfHeight),
                Mathf.CeilToInt(center.x + halfWidth) - 1, Mathf.CeilToInt(center.z + halfHeight) - 1);
        }
    }
    public bool PointerInside
    {
        get
        {
            Vector2 position = UI.MousePositionOnUI * Prefs.UIScale;
            if (pointerKnown && position.Equals(pointerPosition)) return pointerInside;
            Ray ray = HostCamera.ScreenPointToRay(position);
            bool inside = Projection.Contains(new Vector3(ray.origin.x, 0f, ray.origin.z));
            if (guiScope)
            {
                pointerPosition = position;
                pointerInside = inside;
                pointerKnown = true;
            }
            return inside;
        }
    }
    public static CQFMapProjectionContext? Current { get; private set; }
    public static CQFMapProjection? Focused { get; private set; }
    public static bool IsRendering => Current?.RenderCamera != null;
    public static Map? HostMap => Verse.Current.Game is { currentMapIndex: >= 0 } game ? game.Maps[game.currentMapIndex] : null;

    public void Dispose()
    {
        if (ReferenceEquals(Current, this))
        {
            Current = previous;
            invalidateCameraPlus?.Invoke();
        }
    }

    public static void Focus(Map host, CQFMapProjection? projection)
    {
        if (projection != null)
        {
            projection.Validate(host);
            if (!projection.CanControl) throw new InvalidOperationException("[CQF] Cannot control a display-only or disabled map projection.");
            CQFMapProjectionsModule.EnsureInteraction();
            GameComponent_MapManager.Instance!.Activate(projection.sourceMap!);
        }
        if (ReferenceEquals(Focused, projection) && focusedHost == host) return;
        if (Focused != null || projection != null)
        {
            Find.Selector.ClearSelection();
            Find.Selector.dragBox.active = false;
            Find.Selector.gotoController.Deactivate();
            Find.Targeter.StopTargeting();
            Find.DesignatorManager.Deselect();
        }
        Focused = projection;
        focusedHost = projection == null ? null : host;
    }

    public static CQFMapProjectionContext? BeginGUI()
    {
        bool canPick = Event.current is { type: EventType.MouseDown, button: <= 1 };
        if (!canPick && Focused == null) return null;
        if (GameComponent_CQFProjectionUI.Instance?.Session != null) return null;
        Map? host = HostMap;
        if (host == null || !WorldRendererUtility.DrawingMap || focusedHost != null && focusedHost != host
            || Focused != null && (!Focused.CanControl || !Find.CameraDriver.CurrentViewRect.Overlaps(Focused.DestinationBounds)))
        {
            ReleaseFocus();
            return null;
        }
        if (canPick)
        {
            IReadOnlyList<CQFMapProjection> projections = host.GetComponent<MapComponent_CQFMapProjections>().Projections;
            if (Focused == null && projections.Count == 0) return null;
            if (Find.WindowStack.GetWindowAt(UI.MousePositionOnUIInverted) == null)
            {
                Vector3 mouse = UI.UIToMapPosition(UI.MousePositionOnUI);
                CQFMapProjection? hit = null;
                for (int i = projections.Count - 1; i >= 0; i--)
                {
                    CQFMapProjection projection = projections[i];
                    if (!projection.enabled || !projection.Contains(mouse)) continue;
                    hit = projection;
                    break;
                }
                if (hit != null && hit.CanControl) Focus(host, hit);
                else if (Focused != null && !Find.Selector.dragBox.active) Focus(host, null);
            }
        }
        return Focused == null ? null : OpenGUI(Focused, Find.Camera);
    }

    internal static CQFMapProjectionContext OpenGUI(CQFMapProjection projection, Camera camera)
    {
        CQFMapProjectionContext? context = spare;
        spare = null;
        if (context == null) context = new CQFMapProjectionContext(projection, camera);
        else context.Enter(projection, camera, null);
        context.guiScope = true;
        return context;
    }

    internal static CQFMapProjectionContext OpenRender(CQFMapProjection projection, Camera host, Camera camera)
    {
        CQFMapProjectionContext? context = renderSpare;
        if (context == null) return new CQFMapProjectionContext(projection, host, camera);
        renderSpare = null;
        context.Enter(projection, host, camera);
        return context;
    }

    internal void EndScope()
    {
        Dispose();
        if (Current != previous || Projection == null) return;
        previous = null;
        Projection = null!;
        HostCamera = null!;
        RenderCamera = null;
        inputCamera = null;
        pointerKnown = false;
        if (guiScope) spare ??= this;
        else renderSpare ??= this;
        guiScope = false;
    }

    public static void Release(CQFMapProjection projection)
    {
        while (Current is { } context && ReferenceEquals(context.Projection, projection)) context.Dispose();
        if (ReferenceEquals(Focused, projection)) ReleaseFocus();
    }

    public static void ReleaseHost(Map host)
    {
        if (focusedHost == host || Focused?.sourceMap == host) ReleaseFocus();
    }

    public static void ReturnToHost()
    {
        while (Current is { } context) context.Dispose();
        ReleaseFocus();
    }

    public static void NotifyViewChanged(CQFMapProjection projection)
    {
        CQFMapProjectionContext? input = null;
        for (var scope = Current; scope != null; scope = scope.previous)
        {
            if (scope.Projection != projection) continue;
            scope.pointerKnown = false;
            if (scope.inputCamera != null) input ??= scope;
        }
        if (input != null) input.inputCamera = projection.GetInputCamera(input.HostCamera);
        if (Current is not { } context || context.Projection != projection) return;
        invalidateCameraPlus?.Invoke();
    }

    private void Enter(CQFMapProjection projection, Camera hostCamera, Camera? renderCamera)
    {
        previous = Current;
        Projection = projection;
        HostCamera = hostCamera;
        RenderCamera = renderCamera;
        AllowsOutsidePointer = Find.Selector.dragBox.active || Find.DesignatorManager.Dragger.Dragging;
        Current = this;
        try { invalidateCameraPlus?.Invoke(); }
        catch
        {
            Current = previous;
            throw;
        }
    }

    private static Action? CreateCameraPlusInvalidator()
    {
        Type? fastUI = AccessTools.TypeByName("CameraPlus.FastUI");
        if (fastUI == null) return null;
        try
        {
            List<AccessTools.FieldRef<int>> frames = new();
            foreach (string name in new[] { "lastUpdateFrameForCurUICellSize", "lastUpdateFrameForMouseMapPosition", "lastUpdateFrameForMousePositionOnUIInverted" })
            {
                FieldInfo? field = AccessTools.Field(fastUI, name);
                if (field == null || !field.IsStatic || field.FieldType != typeof(int)) throw new MissingFieldException(fastUI.FullName, name);
                frames.Add(AccessTools.StaticFieldRefAccess<int>(field));
            }
            Type cache = AccessTools.TypeByName("CameraPlus.MarkerDecisionCache") ?? throw new TypeLoadException("CameraPlus.MarkerDecisionCache");
            MethodInfo clear = AccessTools.Method(cache, "Clear", Type.EmptyTypes) ?? throw new MissingMethodException(cache.FullName, "Clear");
            Action clearDecisions = clear.CreateDelegate<Action>();
            return () =>
            {
                foreach (AccessTools.FieldRef<int> frame in frames) frame() = -1;
                clearDecisions();
            };
        }
        catch (Exception error)
        {
            Log.Error("[CQF] Camera+ projection cache isolation could not be initialized: " + error);
            return null;
        }
    }

    private static void ReleaseFocus()
    {
        if (Focused == null) return;
        Focused = null;
        focusedHost = null;
        if (Verse.Current.ProgramState == ProgramState.Playing && Find.MapUI != null)
        {
            Find.Selector.ClearSelection();
            Find.Targeter.StopTargeting();
            Find.DesignatorManager.Deselect();
            Find.Selector.dragBox.active = false;
            Find.Selector.gotoController.Deactivate();
        }
    }

    private static CQFMapProjectionContext? spare;
    private static CQFMapProjectionContext? renderSpare;
    private CQFMapProjectionContext? previous;
    private bool guiScope;
    private bool pointerKnown;
    private bool pointerInside;
    private Vector2 pointerPosition;
    private Camera? inputCamera;
    private static readonly Action? invalidateCameraPlus = CreateCameraPlusInvalidator();
    private static Map? focusedHost;
}
#endif
