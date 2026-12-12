using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFCompositeSite : MapParent
{
    public CQFCompositeMapDef Definition => definition;
    public override string Label => definition?.label ?? base.Label;
    public override MapGeneratorDef MapGeneratorDef => EntryTemplate.generator ?? def.mapGenerator;
    public override AcceptanceReport CanBeSettled => false;
    public override Material Material => siteIconPath.NullOrEmpty() ? base.Material :
        material ??= MaterialPool.MatFrom(siteIconPath, ShaderDatabase.WorldOverlayTransparent);
    public override Texture2D ExpandingIcon => expandingIconPath.NullOrEmpty() ? base.ExpandingIcon :
        expandingIcon ??= ContentFinder<Texture2D>.Get(expandingIconPath) ?? base.ExpandingIcon;
    internal CustomMapDataDef EntryTemplate => definition.regions.First(region => region.id == definition.entry).map;
    internal Quest? Quest => quest;
    internal bool GenerationCompleted { get; set; }
    protected override bool UseGenericEnterMapFloatMenuOption => false;

    public override string GetDescription() => definition?.description.NullOrEmpty() == false
        ? definition.description : base.GetDescription();

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan)
    {
        foreach (FloatMenuOption option in base.GetFloatMenuOptions(caravan)) yield return option;
        foreach (FloatMenuOption option in CaravanArrivalAction_VisitCompositeSite.GetFloatMenuOptions(caravan, this))
            yield return option;
    }

    public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
    {
        alsoRemoveWorldObject = !reenterable;
        return Map is { } entry && Find.TickManager.TicksGame - entry.generationTick > 5 &&
            !entry.AnyBuildingBlockingMapRemoval && !TransporterUtility.IncomingTransporterPreventingMapRemoval(entry) &&
            RemovalBlock(entry) == null;
    }

    public override void Notify_MyMapAboutToBeRemoved()
    {
        if (Map is { } entry) GameComponent_MapManager.Instance?.RemoveCompositeSiteRegions(entry);
        base.Notify_MyMapAboutToBeRemoved();
    }

    public override void Destroy()
    {
        if (Map is { } entry)
        {
            if (RemovalBlock(entry) is { } blocked)
                throw new InvalidOperationException(blocked.Translate().ToString());
            Current.Game.DeinitAndRemoveMap(entry, notifyPlayer: false);
            if (Destroyed) return;
        }
        base.Destroy();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref definition, "definition");
        Scribe_References.Look(ref quest, "quest");
        Scribe_Values.Look(ref reenterable, "reenterable", true);
        Scribe_Values.Look(ref siteIconPath, "siteIconPath");
        Scribe_Values.Look(ref expandingIconPath, "expandingIconPath");
    }

    internal void Configure(CQFCompositeMapDef composite, Quest? sourceQuest, bool allowReentry,
        string? icon, string? expandedIcon)
    {
        definition = composite;
        quest = sourceQuest;
        reenterable = allowReentry;
        siteIconPath = icon;
        expandingIconPath = expandedIcon;
    }

    private static string? RemovalBlock(Map entry) =>
        GameComponent_MapManager.Instance is { } manager ? manager.CompositeSiteRemovalBlock(entry) :
        entry.mapPawns.AnyPawnBlockingMapRemoval ? "CQF_Composite_BranchOccupied" : null;

    private CQFCompositeMapDef definition = null!;
    private Quest? quest;
    private bool reenterable = true;
    private string? siteIconPath;
    private string? expandingIconPath;
    private Material? material;
    private Texture2D? expandingIcon;
}
