#if RIMWORLD_1_7
using Verse;

namespace QuestEditor_Library;

public sealed class MapComponent_CQFMapProjections : MapComponent, IDisposable
{
    public MapComponent_CQFMapProjections(Map map) : base(map) { }

    public IReadOnlyList<CQFMapProjection> Projections => projections;
    internal Dictionary<(Map, UnityEngine.Rect, int, int, bool), CQFProjectionSurface> Surfaces => surfaces ??= new();

    public CQFMapProjection Add(CQFMapProjection projection)
    {
        projection.Validate(map);
        if (projections.Any(other => other.id == projection.id))
            throw new InvalidOperationException("[CQF] Duplicate map projection ID: " + projection.id);
        if (projection.enabled) GameComponent_MapManager.Instance!.Activate(projection.sourceMap!);
        if (projection.CanControl) CQFMapProjectionsModule.EnsureInteraction();
        projections.Add(projection);
        return projection;
    }

    public bool Remove(string id)
    {
        CQFMapProjection? projection = projections.Find(candidate => candidate.id == id);
        if (projection == null) return false;
        projection.Dispose();
        return projections.Remove(projection);
    }

    public void Set(CQFMapProjection projection)
    {
        projection.Validate(map);
        if (projection.enabled) GameComponent_MapManager.Instance!.Activate(projection.sourceMap!);
        if (projection.CanControl) CQFMapProjectionsModule.EnsureInteraction();
        int index = projections.FindIndex(candidate => candidate.id == projection.id);
        if (index < 0) projections.Add(projection);
        else
        {
            projections[index].Dispose();
            projections[index] = projection;
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref projections, "CQF_mapProjections", LookMode.Deep);
        projections ??= new();
    }

    public override void MapComponentUpdate()
    {
        if (disposed || projections.Count == 0 || Scribe.mode != LoadSaveMode.Inactive || LongEventHandler.AnyEventNowOrWaiting) return;
        foreach (CQFMapProjection projection in projections)
        {
            if (!projection.enabled) { projection.Dispose(); continue; }
            try
            {
                projection.Validate(map);
                if (projection.CanControl) CQFMapProjectionsModule.EnsureInteraction();
                GameComponent_MapManager.Instance!.Activate(projection.sourceMap!);
            }
            catch (Exception error) { Fail(projection, error); }
        }
    }

    public override void MapComponentDraw()
    {
        if (disposed || CQFMapProjectionContext.IsRendering) return;
        var ui = GameComponent_CQFProjectionUI.Instance;
        var batch = projections.Count > 1 ? this : null;
        try
        {
            foreach (CQFMapProjection projection in projections)
            {
                if (ui?.Session?.Original == projection) continue;
                try { projection.DrawInBatch(map, batch); }
                catch (Exception error) { Fail(projection, error); }
            }
        }
        finally { surfaces?.Clear(); }
        ui?.DrawSession(map);
    }

    public override void MapRemoved() => Dispose();

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        foreach (CQFMapProjection projection in projections) projection.Dispose();
        CQFMapProjectionContext.ReleaseHost(map);
        GameComponent_CQFProjectionUI.Instance?.NotifyMapRemoved(map);
    }

    public static bool KeepsActive(Map source) => KeepsActive(Current.Game, source);

    public static bool KeepsActive(Game? game, Map source)
    {
        if (game == null) return false;
        if (game.components != null && game.GetComponent<GameComponent_CQFProjectionUI>()?.IsSourceHeld(source) == true) return true;
        foreach (Map host in game.Maps)
        {
            MapComponent_CQFMapProjections? component = host.GetComponent<MapComponent_CQFMapProjections>();
            if (component is not { disposed: false }) continue;
            List<CQFMapProjection> hostProjections = component.projections;
            for (int i = 0; i < hostProjections.Count; i++)
            {
                CQFMapProjection projection = hostProjections[i];
                if (projection.enabled && projection.sourceMap == source) return true;
            }
        }
        return false;
    }

    internal static void CollectActiveSources(Game game, HashSet<Map> sources)
    {
        if (game.components != null) game.GetComponent<GameComponent_CQFProjectionUI>()?.CollectHeldSources(sources);
        Map? previousSource = null;
        foreach (Map host in game.Maps)
        {
            MapComponent_CQFMapProjections? component = host.GetComponent<MapComponent_CQFMapProjections>();
            if (component is not { disposed: false }) continue;
            foreach (CQFMapProjection projection in component.projections)
            {
                if (!projection.enabled || projection.sourceMap is not { } source || source == previousSource) continue;
                sources.Add(source);
                previousSource = source;
            }
        }
    }

    private void Fail(CQFMapProjection projection, Exception error)
    {
        projection.enabled = false;
        projection.Dispose();
        Log.Error("[CQF] Disabled map projection " + projection.id + " on " + map.GetUniqueLoadID() + ": " + error);
    }

    private List<CQFMapProjection> projections = new();
    private Dictionary<(Map, UnityEngine.Rect, int, int, bool), CQFProjectionSurface>? surfaces;
    private bool disposed;
}
#endif
