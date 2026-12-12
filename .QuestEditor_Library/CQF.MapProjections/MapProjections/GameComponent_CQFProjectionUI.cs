#if RIMWORLD_1_7
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class GameComponent_CQFProjectionUI : GameComponent, IDisposable
{
    public GameComponent_CQFProjectionUI(Game game) { }

    public static GameComponent_CQFProjectionUI? Instance => Current.Game?.GetComponent<GameComponent_CQFProjectionUI>();
    public CQFMapProjectionEditSession? Session { get; private set; }
    public bool IsDisposed => disposed;
    public bool ShowControls { get => showControls; set => showControls = value; }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref showControls, "showProjectionControls", false);
    }

    public void OpenManager(Map host)
    {
        CQFMapProjectionContext.ReturnToHost();
        if (Session != null) return;
        Dialog_CQFMapProjections? existing = Find.WindowStack.WindowOfType<Dialog_CQFMapProjections>();
        if (existing != null) Find.WindowStack.Notify_ManuallySetFocus(existing);
        else Find.WindowStack.Add(new Dialog_CQFMapProjections(host));
    }

    public void BeginEdit(Map host, CQFMapProjection? original = null, Map? source = null)
    {
        Session?.Cancel();
        CQFMapProjectionContext.ReturnToHost();
        Session = new CQFMapProjectionEditSession(this, host, original, source);
    }

    public void EndSession(CQFMapProjectionEditSession session)
    {
        if (ReferenceEquals(Session, session)) Session = null;
    }

    public bool IsSourceHeld(Map map) => sourceUsers.ContainsKey(map);

    public void AcquireSource(Map source)
    {
        if (sourceUsers.TryGetValue(source, out int count)) sourceUsers[source] = count + 1;
        else
        {
            sourceWasSleeping[source] = GameComponent_MapManager.Instance!.IsHibernating(source);
            sourceUsers[source] = 1;
        }
        try { GameComponent_MapManager.Instance!.Activate(source); }
        catch { ReleaseSource(source); throw; }
    }

    public void ReleaseSource(Map source)
    {
        if (!sourceUsers.TryGetValue(source, out int count)) return;
        if (count > 1) { sourceUsers[source] = count - 1; return; }
        bool restore = sourceWasSleeping[source];
        sourceUsers.Remove(source);
        sourceWasSleeping.Remove(source);
        if (!disposed && restore && !source.Disposed && source != CQFMapProjectionContext.HostMap
            && !MapComponent_CQFMapProjections.KeepsActive(source)) GameComponent_MapManager.Instance?.Hibernate(source);
    }

    public override void GameComponentUpdate()
    {
        if (disposed || Session is not { } session || Current.ProgramState != ProgramState.Playing) return;
        if (CQFMapProjectionContext.HostMap != session.Host || session.Host.Disposed || session.Draft.sourceMap?.Disposed == true) session.Cancel();
        else Find.TickManager.Pause();
    }

    public override void GameComponentOnGUI()
    {
        if (disposed || (Session == null && !CQFMapProjectionsModule.InteractionInstalled) || Current.ProgramState != ProgramState.Playing) return;
        bool repaint = Event.current.type == EventType.Repaint;
        if (!repaint && Session == null && (!ShowControls || CQFMapProjectionContext.Focused == null)) return;
        if (!WorldRendererUtility.DrawingMap
            || CQFMapProjectionContext.HostMap is not { } host || Find.ScreenshotModeHandler.Active) return;
        if (Session is { } session)
        {
            using CQFUIScope scope = new(UI.screenWidth, UI.screenHeight);
            session.OnGUI();
            return;
        }
        if (Find.WindowStack.AnyWindowAbsorbingAllInput) return;
        if (repaint) DrawViewportFrames(host);
        if (ShowControls && CQFMapProjectionContext.Focused is { } focused)
        {
            using CQFUIScope scope = new(UI.screenWidth, UI.screenHeight);
            if (repaint)
            {
                Rect status = new(UI.screenWidth - 342f, 94f, 330f, 28f);
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(status, "CQF_MP_Playing".Translate(focused.DisplayName));
                TooltipHandler.TipRegion(status, (focused.CanZoom ? "CQF_MP_NavigateTip" : "CQF_MP_NavigateLockedTip").Translate());
                Text.Anchor = TextAnchor.UpperLeft;
            }
            if (CQFUIStyle.ButtonText(new Rect(UI.screenWidth - 162f, 126f, 150f, 32f), "CQF_MP_ReturnHost".Translate()))
                CQFMapProjectionContext.ReturnToHost();
            if (CQFUIStyle.ButtonText(new Rect(UI.screenWidth - 320f, 126f, 150f, 32f), "CQF_MP_ResetView".Translate()))
            {
                if (focused.CanZoom) focused.ResetView();
                else focused.CenterView(focused.SourceBounds.CenterCell);
            }
        }
    }

    public void DrawSession(Map host)
    {
        if (Session?.Host == host) Session.DrawMap();
    }

    public void NotifyMapRemoved(Map map)
    {
        if (Session?.Host == map || Session?.Draft.sourceMap == map) Session.Cancel();
    }

    public void PrepareForSave()
    {
        Session?.Cancel();
        CloseWindows();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Session?.Cancel();
        CloseWindows();
        sourceUsers.Clear();
        sourceWasSleeping.Clear();
        CQFMapProjectionContext.ReturnToHost();
    }

    internal void CollectHeldSources(HashSet<Map> sources)
    {
        foreach (Map source in this.sourceUsers.Keys) sources.Add(source);
    }

    private void DrawViewportFrames(Map host)
    {
        IReadOnlyList<CQFMapProjection> projections = host.GetComponent<MapComponent_CQFMapProjections>().Projections;
        Camera? camera = null;
        for (int index = 0; index < projections.Count; index++)
        {
            CQFMapProjection projection = projections[index];
            if (!projection.CanControl) continue;
            camera ??= CQFMapProjectionContext.Current?.HostCamera ?? Current.Camera;
            Rect rect = projection.ScreenRect(camera);
            bool hovered = Mouse.IsOver(rect);
            if (CQFMapProjectionContext.Focused != projection && !hovered) continue;
            Color previous = GUI.color;
            try
            {
                GUI.color = CQFUIStyle.Accent;
                Widgets.DrawBox(rect, 1);
            }
            finally { GUI.color = previous; }
            if (hovered || DebugViewSettings.drawTooltipEdges)
                TooltipHandler.TipRegion(rect, (projection.CanZoom ? "CQF_MP_NavigateTip" : "CQF_MP_NavigateLockedTip").Translate());
        }
    }

    private void CloseWindows()
    {
        Find.WindowStack.WindowOfType<Dialog_CQFMapProjections>()?.Close(false);
        Find.WindowStack.WindowOfType<Dialog_CQFProjectionSourcePicker>()?.Close(false);
    }

    private readonly Dictionary<Map, int> sourceUsers = new();
    private readonly Dictionary<Map, bool> sourceWasSleeping = new();
    private bool disposed;
    private bool showControls;
}
#endif
