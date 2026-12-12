using RimWorld;
using RimWorld.Planet;
using Verse;

namespace QuestEditor_Library;

public sealed class CaravanArrivalAction_VisitCompositeSite : CaravanArrivalAction
{
    public CaravanArrivalAction_VisitCompositeSite() { }

    public CaravanArrivalAction_VisitCompositeSite(CQFCompositeSite site) => this.site = site;

    public override string Label => "EnterMap".Translate(site.Label);
    public override string ReportString => "CaravanEntering".Translate(site.Label);

    public override FloatMenuAcceptanceReport StillValid(Caravan caravan, PlanetTile destinationTile) =>
        site?.Tile == destinationTile ? CanVisit(site) : false;

    public override void Arrived(Caravan caravan)
    {
        if (!site.HasMap)
            LongEventHandler.QueueLongEvent(() => Enter(caravan), "GeneratingMapForNewEncounter", false, null);
        else
            Enter(caravan);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref site, "site");
    }

    internal static IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan, CQFCompositeSite site) =>
        CaravanArrivalActionUtility.GetFloatMenuOptions(() => CanVisit(site),
            () => new CaravanArrivalAction_VisitCompositeSite(site), "EnterMap".Translate(site.Label), caravan, site.Tile, site);

    private static FloatMenuAcceptanceReport CanVisit(CQFCompositeSite? site)
    {
        if (site == null || !site.Spawned || site.Definition == null) return false;
        if (site.EnterCooldownBlocksEntering())
            return FloatMenuAcceptanceReport.WithFailMessage("MessageEnterCooldownBlocksEntering".Translate(site.EnterCooldownTicksLeft().ToStringTicksToPeriod()));
        return true;
    }

    private void Enter(Caravan caravan)
    {
        if (caravan.Destroyed || caravan.Tile != site.Tile || !CanVisit(site)) return;
        GameComponent_MapManager manager = GameComponent_MapManager.Instance!;
        bool generated = !site.HasMap;
        CQFCompositeMapInstance instance = manager.GenerateCompositeSiteMap(site);
        Map entry = instance.EntryMap!;
        IntVec3 cell = site.Definition.entryCell;
        if (!GameComponent_MapManager.ValidArrival(entry, cell))
        {
            Messages.Message("EntranceIsBlocked".Translate(), site, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }

        if (generated) Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
        LookTargets targets = new(caravan.PawnsListForReading);
        string caravanLabel = caravan.Label;
        CaravanEnterMapUtility.Enter(caravan, entry, _ => cell.GetFirstPawn(entry) == null
            ? cell : CellFinder.RandomSpawnCellForPawnNear(cell, entry), CaravanDropInventoryMode.DoNotDrop,
            site.Faction?.HostileTo(Faction.OfPlayer) == true);
        Find.LetterStack.ReceiveLetter("LetterLabelCaravanEnteredMap".Translate(site),
            "LetterCaravanEnteredMap".Translate(caravanLabel, site).CapitalizeFirst(), LetterDefOf.NeutralEvent, targets);
        manager.ViewCompositeRegion(entry);
    }

    private CQFCompositeSite site = null!;
}
