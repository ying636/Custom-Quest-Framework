using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Designator_CQFPaint : Designator_CQFCells
    {
        public Designator_CQFPaint()
        {
            this.icon = ContentFinder<Texture2D>.Get("UI/Designators/Paint_Bottom");
            this.defaultDesc = "CQF_PaintDesc".Translate();
            this.useMouseIcon = true;
            this.color = DefDatabase<ColorDef>.AllDefsListForReading
                .Where(def => def.colorType == ColorType.Structure)
                .OrderBy(def => def.displayOrder)
                .FirstOrDefault();
        }

        public override string Label => "CQF_Paint".Translate().ToString() + " · " +
            (this.color == null ? this.RemovePaintLabel : this.PaintLabel.Translate() + " · " + this.color.LabelCap);
        public override Color IconDrawColor => this.color?.color ?? base.IconDrawColor;
        public override bool Visible => DebugSettings.godMode;
        public override bool DragDrawMeasurements => true;
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.Areas;
        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption(
                    (this.paintFloor ? "DesignatorPaintBuilding" : "DesignatorPaintFloor").Translate(), () =>
                    {
                        this.paintFloor = !this.paintFloor;
                        Find.DesignatorManager.Select(this);
                    });
                yield return new FloatMenuOption(this.RemovePaintLabel, () =>
                {
                    this.color = null;
                    Find.DesignatorManager.Select(this);
                });
                foreach (ColorDef def in DefDatabase<ColorDef>.AllDefsListForReading
                    .Where(def => def.colorType == ColorType.Structure).OrderBy(def => def.displayOrder))
                {
                    yield return new FloatMenuOption(def.LabelCap, () =>
                    {
                        this.color = def;
                        Find.DesignatorManager.Select(this);
                    });
                }
            }
        }

        private string PaintLabel => this.paintFloor ? "DesignatorPaintFloor" : "DesignatorPaintBuilding";
        private string RemovePaintLabel =>
            (this.paintFloor ? "DesignatorRemoveFloorPaint" : "DesignatorRemovePaint").Translate();

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            Map map = Find.CurrentMap;
            if (map == null || !loc.InBounds(map))
                return "OutOfBounds".Translate();

            if (this.paintFloor)
            {
                Building edifice = loc.GetEdifice(map);
                if ((edifice == null || edifice.def.Fillage != FillCategory.Full ||
                    edifice.def.passability != Traversability.Impassable) &&
                    (this.color == null || map.terrainGrid.TerrainAt(loc).isPaintable) &&
                    map.terrainGrid.ColorAt(loc) != this.color)
                    return true;
            }
            else if (loc.GetThingList(map).Exists(this.CanPaintBuilding))
            {
                return true;
            }

            if (this.color == null)
                return "MessageMustDesignatePainted".Translate();
            return (this.paintFloor ? "MessageMustDesignatePaintableFloors" : "MessageMustDesignatePaintableBuildings")
                .Translate(this.color);
        }

        protected override void ApplyCell(IntVec3 loc)
        {
            Map map = this.Map;
            if (this.paintFloor)
            {
                map.designationManager.TryRemoveDesignation(loc, DesignationDefOf.PaintFloor);
                map.designationManager.TryRemoveDesignation(loc, DesignationDefOf.RemovePaintFloor);
                map.terrainGrid.SetTerrainColor(loc, this.color);
                return;
            }

            foreach (Thing thing in loc.GetThingList(map))
            {
                if (thing is Building building && this.CanPaintBuilding(building) && this.Visit(building))
                {
                    map.designationManager.TryRemoveDesignationOn(building, DesignationDefOf.PaintBuilding);
                    map.designationManager.TryRemoveDesignationOn(building, DesignationDefOf.RemovePaintBuilding);
                    building.ChangePaint(this.color);
                }
            }
        }

        private bool CanPaintBuilding(Thing thing) =>
            thing is Building building && (this.color == null || building.def.building?.paintable == true) &&
            building.PaintColorDef != this.color;

        private bool paintFloor;
        private ColorDef? color;
    }
}
