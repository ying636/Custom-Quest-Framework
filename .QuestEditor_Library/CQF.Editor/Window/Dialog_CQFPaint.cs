using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Dialog_CQFPaint : Window
    {
        public Dialog_CQFPaint(bool paintFloor, ColorDef? selectedColor, Action<bool, ColorDef?> onApply)
        {
            this.paintFloor = paintFloor;
            this.colors = DefDatabase<ColorDef>.AllDefsListForReading
                .Where(def => def.colorType == ColorType.Structure)
                .OrderBy(def => def.displayOrder)
                .ToList();
            this.selectedColor = selectedColor ?? this.colors.FirstOrDefault();
            this.onApply = onApply;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = true;
            this.doCloseX = true;
        }

        public override Vector2 InitialSize => new Vector2(440f, 332f);

        public override void DoWindowContents(Rect inRect)
        {
            using CQFUIScope scope = new CQFUIScope(inRect.width, inRect.height);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 32f, 32f), "CQF_Paint".Translate());
            Text.Font = GameFont.Small;
            Text.WordWrap = false;

            float halfWidth = (inRect.width - 8f) / 2f;
            if (Widgets.RadioButtonLabeled(new Rect(inRect.x, inRect.y + 40f, halfWidth, 26f),
                "DesignatorPaintBuilding".Translate().ToString().TrimEnd('.'), !this.paintFloor))
                this.paintFloor = false;
            if (Widgets.RadioButtonLabeled(new Rect(inRect.xMax - halfWidth, inRect.y + 40f, halfWidth, 26f),
                "DesignatorPaintFloor".Translate().ToString().TrimEnd('.'), this.paintFloor))
                this.paintFloor = true;

            this.DrawPalette(new Rect(inRect.x, inRect.y + 76f, inRect.width, inRect.height - 158f));
            if (this.selectedColor != null)
            {
                Rect preview = new Rect(inRect.x + 1f, inRect.yMax - 71f, 22f, 22f);
                Widgets.DrawBoxSolid(preview, this.selectedColor.color);
                CQFUIStyle.DrawBox(preview);
                Widgets.Label(new Rect(preview.xMax + 8f, preview.y, inRect.width - 32f, 24f), this.selectedColor.LabelCap);
            }

            Rect clear = new Rect(inRect.x, inRect.yMax - 32f, halfWidth, 32f);
            Rect confirm = new Rect(inRect.xMax - halfWidth, clear.y, halfWidth, 32f);
            string clearKey = this.paintFloor ? "DesignatorRemoveFloorPaint" : "DesignatorRemovePaint";
            if (CQFUIStyle.ButtonText(clear, clearKey.Translate()))
                this.Apply(null);
            if (CQFUIStyle.ButtonText(confirm, "OK".Translate(), active: this.selectedColor != null))
                this.Apply(this.selectedColor);
        }

        private void DrawPalette(Rect rect)
        {
            const float stride = 36f;
            const float swatchSize = 30f;
            float contentWidth = rect.width - 16f;
            int columns = Mathf.Max(1, Mathf.FloorToInt(contentWidth / stride));
            int rows = (this.colors.Count + columns - 1) / columns;
            Widgets.BeginScrollView(rect, ref this.scrollPosition,
                new Rect(0f, 0f, contentWidth, rows * stride));
            for (int index = 0; index < this.colors.Count; index++)
            {
                ColorDef color = this.colors[index];
                Rect swatch = new Rect(index % columns * stride + 2f, index / columns * stride + 2f, swatchSize, swatchSize);
                Widgets.DrawBoxSolid(swatch, color.color);
                CQFUIStyle.DrawBox(swatch);
                if (color == this.selectedColor)
                    Widgets.DrawBoxSolid(swatch.ExpandedBy(2f).TopPartPixels(2f), CQFUIStyle.Accent);
                TooltipHandler.TipRegion(swatch, color.LabelCap);
                if (Widgets.ButtonInvisible(swatch))
                    this.selectedColor = color;
            }
            Widgets.EndScrollView();
        }

        private void Apply(ColorDef? color)
        {
            this.Close();
            this.onApply(this.paintFloor, color);
        }

        private readonly List<ColorDef> colors;
        private readonly Action<bool, ColorDef?> onApply;
        private bool paintFloor;
        private ColorDef? selectedColor;
        private Vector2 scrollPosition;
    }
}
