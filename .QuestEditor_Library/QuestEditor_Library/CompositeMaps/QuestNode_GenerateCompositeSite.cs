using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class QuestNode_GenerateCompositeSite : QuestNode, IDrawable
{
    public void Draw(ref float y, Rect inRect, float x)
    {
        using CQFUIScope scope = new(inRect.width);
        float left = x + 7f;
        float width = inRect.width - left - 12f;
        y += 10f;
        CQFEditorTools.DrawLabelAndText_SlateRef_Line(y, "tile".Translate(), ref tile, left, 110f);
        y += 30f;
        if (CQFUIStyle.ButtonText(new Rect(left, y, width, 26f),
            compositeMap?.LabelCap.ToString() ?? "CQF_CompositeMap".Translate().ToString(), false))
            CQFEditorTools.DrawFloatMenu(DefDatabase<CQFCompositeMapDef>.AllDefsListForReading,
                value => compositeMap = value, value => value.LabelCap.ToString());
        y += 30f;
        Dialog_SelectDialogImage.DrawPathField(new Rect(left, y, width, 26f),
            "SiteIconPath".Translate(), siteIconPath, path => siteIconPath = path);
        y += 30f;
        Dialog_SelectDialogImage.DrawPathField(new Rect(left, y, width, 26f),
            "ExpandingIconPath".Translate(), expandingIconPath, path => expandingIconPath = path);
        y += 30f;
        Widgets.CheckboxLabeled(new Rect(left, y, width, 26f), "Reenterable".Translate(), ref reenterable);
        y += 30f;
        CQFEditorTools.DrawLabelAndText_SlateRef_Line(y, "storeAs".Translate(), ref storeAs, left, 110f);
    }

    protected override void RunInt()
    {
        Slate slate = QuestGen.slate;
        Quest quest = QuestGen.quest;
        if (compositeMap == null)
            throw new InvalidOperationException("[CQF] " + nameof(QuestNode_GenerateCompositeSite) + " requires compositeMap.");
        string[] errors = compositeMap.Validate().ToArray();
        if (errors.Length > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));

        if (!tile.TryGetValue(slate, out PlanetTile destination) &&
            !TileFinder.TryFindNewSiteTile(out destination, minDist: distance.min, maxDist: distance.max,
                validator: candidate => !Find.WorldObjects.AnyWorldObjectAt(candidate)))
        {
            quest.End(QuestEndOutcome.Fail);
            return;
        }
        if (!destination.Valid || Find.WorldObjects.AnyWorldObjectAt(destination))
            throw new InvalidOperationException("[CQF] Invalid or occupied tile for composite site: " + destination);

        var site = (CQFCompositeSite)WorldObjectMaker.MakeWorldObject(CQFCompositeMapDefs.CQF_CompositeSite);
        site.Tile = destination;
        site.SetFaction(faction.GetValue(slate));
        site.Configure(compositeMap, quest, reenterable, siteIconPath, expandingIconPath);
        quest.SpawnWorldObject(site, null, null);
        if (storeAs.GetValue(slate) is { Length: > 0 } key) slate.Set(key, site);
    }

    protected override bool TestRunInt(Slate slate) => compositeMap != null && !compositeMap.Validate().Any();

    public CQFCompositeMapDef? compositeMap;
    public SlateRef<PlanetTile> tile;
    public SlateRef<Faction> faction;
    public IntRange distance = new(10, 20);
    public SlateRef<string> storeAs;
    public bool reenterable = true;
    public string? siteIconPath;
    public string? expandingIconPath;
}
