using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace QuestEditor_Library;

internal sealed class CQFSeamlessRuntime : ICQFSeamlessMaps
{
    internal CQFSeamlessRuntime(GameComponent_MapManager manager)
    {
        this.manager = manager;
        CQFSeamlessView.Install();
    }

    public IReadOnlyList<CQFSeamlessEdge> GetSeamlessEdges(Map map) =>
        seamlessEdges.TryGetValue(map, out var edges) ? edges : Array.Empty<CQFSeamlessEdge>();

    public bool TryOrderSeamlessCrossing(Pawn pawn, IntVec3 click)
    {
        if (pawn.Map is not { } map || !pawn.Drafted || !pawn.IsColonistPlayerControlled ||
            !seamlessEdges.TryGetValue(map, out var edges)) return false;
        foreach (var seam in edges)
        {
            if (!seam.TryResolve(click, out var edge, out var destination)) continue;
            Map target = seam.Target;
            if (target.Disposed || !(bool)FloatMenuOptionProvider_DraftedMove.PawnCanGoto(pawn, edge) ||
                (!manager.IsHibernating(target) && (!seam.Entry(edge).Standable(target) || !destination.Standable(target)))) return false;
            Job job = JobMaker.MakeJob(CQFSeamlessDefs.CQF_SeamlessCross, edge, destination);
            if (!pawn.jobs.TryTakeOrderedJob(job)) return false;
            FleckMaker.Static(edge, map, FleckDefOf.FeedbackGoto);
            return true;
        }
        return false;
    }

    internal void QueueSeamlessCrossing(Pawn pawn, Job? job, IntVec3 edge, IntVec3 destination)
    {
        scheduled = this;
        pendingSeams ??= new();
        pendingSeams[pawn] = (pawn.Map, job, edge, destination);
    }

    internal static void BeforeMapUpdate(Game __instance)
    {
        if (scheduled == null || scheduled.manager.Game != __instance) return;
        var runtime = scheduled;
        scheduled = null;
        runtime.ProcessSeamlessCrossings();
    }

    public bool TryQueue(Pawn pawn, Map map, IntVec3 cell)
    {
        if (!TryGetSeam(map, cell, out var seam)) return false;
        if (pawn.CurJobDef != CQFSeamlessDefs.CQF_SeamlessCross)
            QueueSeamlessCrossing(pawn, null, cell, seam.Destination(cell));
        return true;
    }

    public void Forget(Map map)
    {
        seamlessEdges.Remove(map);
        CQFSeamlessView.Forget(map);
    }

    public void Dispose()
    {
        if (scheduled == this) scheduled = null;
        pendingSeams?.Clear();
        foreach (Map map in seamlessEdges.Keys) CQFSeamlessView.Forget(map);
        seamlessEdges.Clear();
    }

    public void Register(CQFCompositeMapInstance group, CQFCompositeMapConnection link)
    {
        if (group.GetMap(link.from) is not { } from || group.GetMap(link.to) is not { } to)
            throw new InvalidOperationException("[CQF] Missing seamless edge endpoint: " + link.from + " / " + link.to);
        Add(from, to, link.fromEdge, link.fromStart, link.toStart);
        if (link.twoWay) Add(to, from, link.toEdge, link.toStart, link.fromStart);

        void Add(Map source, Map target, CQFCompositeMapEdge side, int start, int targetStart)
        {
            if (!seamlessEdges.TryGetValue(source, out var edges)) seamlessEdges.Add(source, edges = new());
            edges.Add(new CQFSeamlessEdge(source, target, side, start, targetStart, link.length, link.seamlessInset));
        }
    }

    private bool TryGetSeam(Map map, IntVec3 cell, out CQFSeamlessEdge seam)
    {
        if (seamlessEdges.TryGetValue(map, out var edges))
            foreach (var edge in edges)
                if (edge.Contains(cell))
                {
                    seam = edge;
                    return true;
                }
        seam = null!;
        return false;
    }

    private void ProcessSeamlessCrossings()
    {
        foreach (var (pawn, (source, job, edge, destination)) in pendingSeams!)
        {
            if (pawn.Map != source || (job != null && pawn.CurJob != job)) continue;
            try
            {
                if (pawn.Position == edge && TryGetSeam(source, edge, out var seam) && !seam.Target.Disposed &&
                    !pawn.Downed && pawn.IsColonistPlayerControlled && CrossSeam(pawn, seam, edge, destination)) continue;
                Messages.Message("CannotGoNoPath".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
            }
            catch (Exception error)
            {
                Log.Error($"[CQF] Seamless crossing failed for {pawn}: {error}");
            }
            if (job != null && pawn.Map == source && pawn.CurJob == job)
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
        }
        pendingSeams.Clear();
    }

    private bool CrossSeam(Pawn pawn, CQFSeamlessEdge seam, IntVec3 edge, IntVec3 destination)
    {
        Map target = manager.Activate(seam.Target);
        IntVec3 entry = seam.Entry(edge);
        if (!entry.Standable(target) || !destination.InBounds(target) || !destination.Standable(target)) return false;
        bool follow = manager.Game.CurrentMap == seam.Source && (Find.Selector.IsSelected(pawn) ||
            seam.Source.mapPawns.FreeColonistsSpawnedCount == 1);
        Vector3 translation = new(-seam.Offset.x, 0f, -seam.Offset.z);
        Vector3 root = follow ? Find.Camera.transform.position + translation : default;
        float zoom = follow ? Find.CameraDriver.RootSize : 0f;
        PawnTweener tweener = pawn.Drawer.tweener;
        tweener.PreDrawPosCalculation();
        Vector3 logical = edge.ToVector3Shifted();
        Vector3 draw = logical + Vector3.ClampMagnitude(tweener.TweenedPos - logical, 2f) + translation;
        manager.TransferCompositePawn(pawn, target, entry, seam.Facing);
        CQFSeamlessView.Arrive(pawn, draw, follow, root, zoom);
        if (entry != destination && !pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, destination)))
            Messages.Message("CannotGoNoPath".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
        return true;
    }

    private static CQFSeamlessRuntime? scheduled;
    private readonly GameComponent_MapManager manager;
    private readonly Dictionary<Map, List<CQFSeamlessEdge>> seamlessEdges = new();
    private Dictionary<Pawn, (Map Source, Job? Job, IntVec3 Edge, IntVec3 Destination)>? pendingSeams;
}
