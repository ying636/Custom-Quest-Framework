using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Designator_CQFTemporaryTerrain : Designator_CQFCells
    {
        public Designator_CQFTemporaryTerrain()
        {
            this.icon = TerrainDefOf.Bridge.uiIcon;
            this.defaultDesc = "CQF_TemporaryTerrainDesc".Translate();
            this.useMouseIcon = true;
        }

        public override string Label => "CQF_TemporaryTerrain".Translate(
            this.terrain?.LabelCap.ToString() ?? "CQF_ClearTemporaryTerrain".Translate().ToString());
        public override Color IconDrawColor => this.terrain?.DrawColor ?? base.IconDrawColor;
        public override bool Visible => DebugSettings.godMode;
        public override bool DragDrawMeasurements => true;
        public override DrawStyleCategoryDef DrawStyleCategory => QEDefOf.CQF_Areas;
        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("CQF_ClearTemporaryTerrain".Translate(), () => this.SelectTerrain(null));
                foreach (TerrainDef def in DefDatabase<TerrainDef>.AllDefsListForReading
                    .Where(def => def.temporary).OrderBy(def => def.label))
                {
                    yield return new FloatMenuOption(def.LabelCap, () => this.SelectTerrain(def));
                }
            }
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            if (Find.CurrentMap is not Map map || !loc.InBounds(map))
                return "OutOfBounds".Translate();
            if (map.terrainGrid.TempTerrainAt(loc) == this.terrain)
                return (this.terrain == null ? "CQF_NoTemporaryTerrain" : "CQF_TemporaryTerrainAlreadySet").Translate();
            return true;
        }

        protected override void ApplyCell(IntVec3 loc)
        {
            TerrainGrid grid = this.Map.terrainGrid;
            if (grid.TempTerrainAt(loc) != null)
                grid.RemoveTempTerrain(loc, doLeavings: false, preventDestroyEffects: true);
            if (this.terrain != null)
                grid.SetTempTerrain(loc, this.terrain);
        }

        private void SelectTerrain(TerrainDef? def)
        {
            this.terrain = def;
            this.icon = def?.uiIcon ?? TerrainDefOf.Bridge.uiIcon;
            Find.DesignatorManager.Select(this);
        }

        private TerrainDef? terrain;
    }
}
