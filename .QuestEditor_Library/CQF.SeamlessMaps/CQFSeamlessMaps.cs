using Verse;

namespace QuestEditor_Library;

public static class CQFSeamlessMaps
{
    public static IReadOnlyList<CQFSeamlessEdge> GetSeamlessEdges(this GameComponent_MapManager manager, Map map) =>
        manager.Seamless is CQFSeamlessRuntime runtime ? runtime.GetSeamlessEdges(map) : Array.Empty<CQFSeamlessEdge>();

    public static bool TryOrderSeamlessCrossing(this GameComponent_MapManager manager, Pawn pawn, IntVec3 click) =>
        manager.Seamless is CQFSeamlessRuntime runtime && runtime.TryOrderSeamlessCrossing(pawn, click);
}
