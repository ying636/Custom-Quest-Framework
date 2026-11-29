using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Designator_CQFPaint : Designator_CQFCells
    {
        public Designator_CQFPaint()
        {
            this.buildingIcon = ContentFinder<Texture2D>.Get("UI/Designators/Paint_Bottom");
            this.buildingIconTop = ContentFinder<Texture2D>.Get("UI/Designators/Paint_Top");
            this.floorIcon = ContentFinder<Texture2D>.Get("UI/Designators/PaintFloor_Bottom");
            this.floorIconTop = ContentFinder<Texture2D>.Get("UI/Designators/PaintFloor_Top");
            this.icon = this.buildingIcon;
            this.defaultDesc = "CQF_PaintDesc".Translate();
            this.useMouseIcon = true;
            this.color = DefDatabase<ColorDef>.AllDefsListForReading
                .Where(def => def.colorType == ColorType.Structure)
                .OrderBy(def => def.displayOrder)
                .FirstOrDefault();
        }

        public override string Label => "CQF_Paint".Translate();
        public override Color IconDrawColor => this.color?.color ?? base.IconDrawColor;
        public override bool Visible => DebugSettings.godMode;
        public override bool DragDrawMeasurements => true;
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.Areas;

        private string RemovePaintLabel =>
            (this.paintFloor ? "DesignatorRemoveFloorPaint" : "DesignatorRemovePaint").Translate();
        private Texture2D IconTop => this.paintFloor ? this.floorIconTop : this.buildingIconTop;

        public override void ProcessInput(Event ev)
        {
            if (this.CheckCanInteract() && Find.CurrentMap is Map map)
                Find.WindowStack.Add(new Dialog_CQFPaint(this.paintFloor, this.color, (floor, selectedColor) =>
                {
                    if (!DebugSettings.godMode || Find.CurrentMap != map) return;
                    this.paintFloor = floor;
                    this.color = selectedColor;
                    this.icon = floor ? this.floorIcon : this.buildingIcon;
                    Find.DesignatorManager.Select(this);
                }));
        }

        public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms)
        {
            base.DrawIcon(rect, buttonMat, parms);
            Widgets.DrawTextureFitted(rect, this.IconTop, this.iconDrawScale * 0.85f,
                this.iconProportions, this.iconTexCoords, this.iconAngle, buttonMat);
        }

        public override void DrawMouseAttachments()
        {
            if (this.useMouseIcon)
                GenUI.DrawMouseAttachment(this.hideMouseIcon ? null : this.icon,
                    this.color?.LabelCap.ToString() ?? this.RemovePaintLabel,
                    this.iconAngle, this.iconOffset, iconColor: this.IconDrawColor,
                    postDrawAction: rect => GUI.DrawTexture(rect, this.IconTop));
        }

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

        private readonly Texture2D buildingIcon;
        private readonly Texture2D buildingIconTop;
        private readonly Texture2D floorIcon;
        private readonly Texture2D floorIconTop;
        private bool paintFloor;
        private ColorDef? color;
    }
}
