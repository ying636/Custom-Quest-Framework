using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFSeamlessEdge
{
    internal CQFSeamlessEdge(Map source, Map target, CQFCompositeMapEdge side, int start, int targetStart,
        int length, int inset)
    {
        Source = source;
        Target = target;
        Side = side;
        this.start = start;
        end = start + length;
        horizontal = side is CQFCompositeMapEdge.East or CQFCompositeMapEdge.West;
        int depth = horizontal ? target.Size.x : target.Size.z;
        this.inset = Math.Min(inset, depth - 2);
        facing = side switch
        {
            CQFCompositeMapEdge.East => Rot4.East,
            CQFCompositeMapEdge.West => Rot4.West,
            CQFCompositeMapEdge.North => Rot4.North,
            _ => Rot4.South
        };
        step = facing.FacingCell;
        IntVec3 first = CQFCompositeMapDef.EdgeCell(source.Size, side, start);
        boundary = horizontal ? first.x : first.z;
        var opposite = (CQFCompositeMapEdge)(((int)side + 2) % 4);
        Offset = first + step - CQFCompositeMapDef.EdgeCell(target.Size, opposite, targetStart);
    }

    public Map Source { get; }
    public Map Target { get; }
    public CQFCompositeMapEdge Side { get; }
    public IntVec3 Offset { get; }
    internal Rot4 Facing => facing;

    public bool TryResolve(IntVec3 click, out IntVec3 edge, out IntVec3 destination)
    {
        int along = horizontal ? click.z : click.x;
        edge = CQFCompositeMapDef.EdgeCell(Source.Size, Side, along);
        destination = click == edge ? Destination(edge) : click - Offset;
        return along >= start && along < end && destination.InBounds(Target);
    }

    public void DrawColonists(Rect view)
    {
        if (!DebugViewSettings.drawThingsDynamic || Source != Find.CurrentMap || Target.Disposed ||
            view.xMax < Offset.x || view.xMin > Offset.x + Target.Size.x ||
            view.yMax < Offset.z || view.yMin > Offset.z + Target.Size.z ||
            GameComponent_MapManager.Instance?.IsHibernating(Target) != false) return;
        foreach (Pawn pawn in Target.mapPawns.FreeColonistsSpawned)
        {
            IntVec3 cell = pawn.Position + Offset;
            if (cell.x < view.xMin - 2 || cell.x > view.xMax + 2 || cell.z < view.yMin - 2 || cell.z > view.yMax + 2) continue;
            DrawColonist(pawn, pawn.DrawPos, view);
        }
    }

    public void DrawColonist(Pawn pawn, Vector3 position, Rect view)
    {
        position.x += Offset.x;
        position.z += Offset.z;
        if (position.x < view.xMin || position.x >= view.xMax || position.z < view.yMin || position.z >= view.yMax ||
            !DebugViewSettings.drawThingsDynamic || pawn.Map != Target || Source != Find.CurrentMap ||
            pawn.Dead || pawn.Position.Fogged(Target) || pawn.IsHiddenFromPlayer()) return;
        pawn.Drawer.renderer.RenderPawnAt(position);
    }

    internal bool Contains(IntVec3 cell)
    {
        int along = horizontal ? cell.z : cell.x;
        return (horizontal ? cell.x : cell.z) == boundary && along >= start && along < end;
    }

    internal IntVec3 Entry(IntVec3 edge) => edge + step - Offset;

    internal IntVec3 Destination(IntVec3 edge) => Entry(edge) + step * inset;

    private readonly bool horizontal;
    private readonly int boundary;
    private readonly int start;
    private readonly int end;
    private readonly int inset;
    private readonly IntVec3 step;
    private readonly Rot4 facing;
}
