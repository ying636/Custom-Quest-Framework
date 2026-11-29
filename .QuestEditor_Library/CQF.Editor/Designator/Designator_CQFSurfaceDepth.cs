using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Designator_CQFSurfaceDepth : Designator_CQFCells
    {
        public Designator_CQFSurfaceDepth()
        {
            this.icon = ContentFinder<Texture2D>.Get("UI/Designators/SnowClearAreaOn");
            this.defaultDesc = "CQF_SurfaceDepthDesc".Translate();
            this.useMouseIcon = true;
        }

        public override string Label => (this.sand ? "CQF_SandDepth" : "CQF_SnowDepth").Translate(this.percent);
        public override bool Visible => DebugSettings.godMode;
        public override bool DragDrawMeasurements => true;
        public override DrawStyleCategoryDef DrawStyleCategory => QEDefOf.CQF_Areas;
        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("CQF_SelectSnowDepth".Translate(), () => this.SelectDepth(false));
                yield return Find.CurrentMap?.sandGrid != null
                    ? new FloatMenuOption("CQF_SelectSandDepth".Translate(), () => this.SelectDepth(true))
                    : new FloatMenuOption("CQF_SandGridUnavailable".Translate(), null);
                yield return new FloatMenuOption("CQF_ClearSurfaceDepth".Translate(), () => this.SetDepth(this.sand, 0));
            }
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            if (Find.CurrentMap is not Map map || !loc.InBounds(map))
                return "OutOfBounds".Translate();
            if (this.sand && map.sandGrid == null)
                return "CQF_SandGridUnavailable".Translate();
            if (this.percent > 0)
            {
                TerrainDef terrain = map.terrainGrid.TerrainAt(loc);
                if (!terrain.holdSnowOrSand ||
                    (this.sand && (terrain == TerrainDefOf.Sand || terrain == TerrainDefOf.SoftSand)))
                    return "CQF_SurfaceDepthTerrainBlocked".Translate();
                if (loc.GetEdifice(map) is Building building &&
                    !(this.sand ? SandGrid.CanCoexistWithSand(building.def) : SnowGrid.CanCoexistWithSnow(building.def)))
                    return "CQF_SurfaceDepthBuildingBlocked".Translate();
            }
            return true;
        }

        protected override void ApplyCell(IntVec3 loc)
        {
            float depth = this.percent / 100f;
            if (this.sand)
                this.Map.sandGrid.SetDepth(loc, depth);
            else
                this.Map.snowGrid.SetDepth(loc, depth);
        }

        private void SelectDepth(bool sand)
        {
            string key = sand ? "CQF_SandDepth" : "CQF_SnowDepth";
            Find.WindowStack.Add(new Dialog_Slider(value => key.Translate(value), 0, 100,
                value => this.SetDepth(sand, value), this.percent));
        }

        private void SetDepth(bool sand, int value)
        {
            this.sand = sand;
            this.percent = value;
            Find.DesignatorManager.Select(this);
        }

        private bool sand;
        private int percent = 100;
    }
}
