using RimWorld;
using Verse;

namespace QuestEditor_Library;

internal sealed class CQFMapPassageIndex : IExposable
{
    public void Register(Map map, CQFAction_MapPassage passage)
    {
        if (string.IsNullOrWhiteSpace(passage.regionKey))
            throw new ArgumentException("[CQF] A passage requires a source region.");
        bool hasRegion = !string.IsNullOrWhiteSpace(passage.arrivalRegion);
        if (passage.GetType() == typeof(CQFAction_MapPassage) &&
            (string.IsNullOrWhiteSpace(passage.destination) || passage.arrival.IsValid == hasRegion))
            throw new ArgumentException("[CQF] Expected one destination and one landing point or region for " + passage.regionKey);
        Index(map, passage);
        entries.Add(passage);
    }

    public void Spawned(Pawn pawn)
    {
        if (pawn.Faction == Faction.OfPlayer) positions[pawn] = pawn.Position;
    }

    public void Despawned(Pawn pawn) => positions.Remove(pawn);

    public void Tick(Map map)
    {
        var pawns = map.mapPawns.FreeColonistsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            IntVec3 cell = pawn.Position;
            bool tracked = positions.TryGetValue(pawn, out IntVec3 previous);
            if (tracked && previous == cell) continue;
            if (!cells.TryGetValue(cell, out var passage))
            {
                positions[pawn] = cell;
                continue;
            }
            if (passage.requireUnfogged && cell.Fogged(map)) continue;
            positions[pawn] = cell;
            if ((tracked && cells.GetValueOrDefault(previous) == passage) || !Eligible(pawn) || !pending.Add(pawn)) continue;
            Queue(map, pawn, passage);
        }
    }

    public void ExposeData() => Scribe_Collections.Look(ref entries, "passages", LookMode.Deep);

    internal void Restore(Map map)
    {
        cells.Clear();
        foreach (var passage in entries) Index(map, passage);
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned) Spawned(pawn);
    }

    private void Index(Map map, CQFAction_MapPassage passage)
    {
        var region = MapComponent_CustomMapData.GetComp(map).Regions.Select(passage.regionKey, Array.Empty<string>()).Single();
        region.Validate(map);
        foreach (IntVec3 cell in region.cells)
            if (cells.ContainsKey(cell)) throw new InvalidOperationException("[CQF] Overlapping passage " + passage.regionKey + " at " + cell);
        foreach (IntVec3 cell in region.cells) cells[cell] = passage;
    }

    private void Queue(Map map, Pawn pawn, CQFAction_MapPassage passage)
    {
        LongEventHandler.QueueLongEvent(() =>
        {
            try
            {
                if (map.Disposed || !Eligible(pawn) || pawn.Map != map || cells.GetValueOrDefault(pawn.Position) != passage ||
                    passage.requireUnfogged && pawn.Position.Fogged(map) || !passage.CanEnter(pawn)) return;
                GameComponent_MapManager.Instance!.TravelPassage(pawn, passage);
            }
            finally { pending.Remove(pawn); }
        }, "GeneratingMap", false, error => Log.Error("[CQF] Passage " + passage.regionKey + " failed: " + error));
    }

    private static bool Eligible(Pawn pawn) => pawn.Spawned && !pawn.Dead && !pawn.Downed && pawn.IsColonistPlayerControlled;

    private List<CQFAction_MapPassage> entries = new();
    private readonly Dictionary<IntVec3, CQFAction_MapPassage> cells = new();
    private readonly Dictionary<Pawn, IntVec3> positions = new();
    private readonly HashSet<Pawn> pending = new();
}
