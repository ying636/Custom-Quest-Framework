using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Window_DesignatorPalette<T> : Window where T : class
    {
        public Window_DesignatorPalette(Designator designator, IEnumerable<T> allItems, IReadOnlyList<T> recentItems,
            Func<T, string> getLabel, Action<T, Rect> drawIcon, Action<T> selectItem, Func<T, bool> isSelected,
            Func<T, string>? getTip = null)
            : this(designator, allItems, recentItems, getLabel, drawIcon, selectItem, isSelected, getTip, null)
        {
        }

        public Window_DesignatorPalette(Designator designator, IEnumerable<T> allItems, IReadOnlyList<T> recentItems,
            Func<T, string> getLabel, Action<T, Rect> drawIcon, Action<T> selectItem, Func<T, bool> isSelected,
            Func<T, string>? getTip, Dictionary<string, Func<T, bool>>? categoryFilters)
        {
            this.designator = designator;
            this.allItems = allItems.ToList();
            this.modFilter = typeof(T) == typeof(DesignatorThingSelection)
                ? new CQFModFilter<T>(this.allItems, item =>
                {
                    var mod = ((DesignatorThingSelection)(object)item).Thing.modContentPack;
                    return (mod?.PackageIdPlayerFacing, mod?.Name);
                })
                : new CQFModFilter<T>(this.allItems);
            this.recentItems = recentItems;
            this.getLabel = getLabel;
            this.drawIcon = drawIcon;
            this.selectItem = selectItem;
            this.isSelected = isSelected;
            this.getTip = getTip;
            this.categoryFilters = categoryFilters;
            this.layer = WindowLayer.GameUI;
            this.onlyOneOfTypeAllowed = false;
            this.closeOnAccept = false;
            this.closeOnCancel = false;
            this.doCloseX = false;
            this.draggable = true;
            this.resizeable = true;
            this.preventCameraMotion = false;
            this.absorbInputAroundWindow = false;
        }

        public override Vector2 InitialSize => new Vector2(200f, 150f);

        protected override float Margin => 6f;

        public override void PreOpen()
        {
            base.PreOpen();
            this.RefreshFilteredItems();
        }

        public override void WindowUpdate()
        {
            base.WindowUpdate();
            this.windowRect.width = Mathf.Clamp(this.windowRect.width, Mathf.Min(200f, UI.screenWidth), UI.screenWidth);
            this.windowRect.height = Mathf.Clamp(this.windowRect.height, Mathf.Min(150f, UI.screenHeight), UI.screenHeight);
            this.windowRect.x = Mathf.Clamp(this.windowRect.x, 0f, UI.screenWidth - this.windowRect.width);
            this.windowRect.y = Mathf.Clamp(this.windowRect.y, 0f, UI.screenHeight - this.windowRect.height);
        }

        public override void ExtraOnGUI()
        {
            base.ExtraOnGUI();
            if (!WorldRendererUtility.DrawingMap || Find.DesignatorManager.SelectedDesignator != this.designator)
            {
                return;
            }
            MainTabWindow mainTab = Find.WindowStack.WindowOfType<MainTabWindow>();
            if (mainTab is MainTabWindow_Architect
                || mainTab is MainTabWindow_Inspect inspect && (inspect.AnythingSelected || this.designator.AlwaysDoGuiControls))
            {
                return;
            }
            foreach (Window window in Find.WindowStack.Windows)
            {
                if (window is Window_DesignatorPalette<T> palette && palette.designator == this.designator)
                {
                    if (palette != this) return;
                    break;
                }
            }
            this.designator.DoExtraGuiControls(0f, UI.screenHeight - 35f);
        }

        public override void DoWindowContents(Rect inRect)
        {
            using CQFUIScope cqfUIScope = new CQFUIScope(inRect.width, inRect.height);
            string searchControlName = "CQF_PaletteSearch_" + this.ID;
            if (UnityEngine.Event.current.type == EventType.MouseDown && !Mouse.IsOver(inRect)
                && GUI.GetNameOfFocusedControl() == searchControlName)
            {
                GUI.FocusControl(null);
            }
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            try
            {
                this.DrawPaletteContents(inRect);
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
            }
        }

        private void DrawPaletteContents(Rect inRect)
        {
            float contentWidth = inRect.width - ToolbarWidth;
            float y = 0f;
            Rect recentRect = new Rect(0f, y, contentWidth, RecentSectionHeight);
            CQFUIStyle.DrawMenuSection(recentRect);
            this.DrawRecentItems(recentRect.ContractedBy(SectionPadding));
            Rect closeRect = new Rect(contentWidth + ToolbarGap, 1f, ToolbarButtonSize, ToolbarButtonSize);
            if (CQFUIStyle.ButtonImage(closeRect, TexButton.CloseXSmall, true, "CloseButton".Translate()))
            {
                this.Close();
            }
            Rect pinRect = new Rect(contentWidth + ToolbarGap, 1f + ToolbarButtonSize + ToolbarGap, ToolbarButtonSize, ToolbarButtonSize);
            if (this.windowPinned)
            {
                CQFUIStyle.DrawHighlightSelected(pinRect);
            }
            string pinTip = (this.windowPinned ? "CQF_UnpinWindow" : "CQF_PinWindow").Translate();
            Texture2D pinIcon = this.windowPinned ? TexCommand.ForbidOff : TexCommand.ForbidOn;
            if (CQFUIStyle.ButtonImage(pinRect, pinIcon, true, pinTip))
            {
                this.windowPinned = !this.windowPinned;
                this.draggable = !this.windowPinned;
            }
            y = recentRect.yMax + SectionGap;

            GUI.DrawTexture(new Rect(0f, y + 1f, SearchIconSize, SearchIconSize), TexButton.Search);
            GUI.SetNextControlName("CQF_PaletteSearch_" + this.ID);
            string newSearchTerms = Widgets.TextField(new Rect(SearchIconSize + SearchGap, y, contentWidth - SearchIconSize - SearchGap, SearchHeight), this.searchTerms);
            if (newSearchTerms != this.searchTerms)
            {
                this.searchTerms = newSearchTerms;
                this.RefreshFilteredItems();
            }
            y += SearchHeight + SectionGap;

            bool hasCategories = this.categoryFilters != null && this.categoryFilters.Count > 0;
            Rect categoryRect = this.modFilter.Draw(new Rect(0f, y, contentWidth, CategoryHeight), hasCategories, this.RefreshFilteredItems);
            if (hasCategories)
            {
                using CQFUIScope categoryScope = new CQFUIScope(contentWidth);
                string categoryLabel = "CQF_DialogSelectType".Translate(
                    this.selectedCategory ?? "CQF_DialogSelectAllTypes".Translate().ToString());
                if (CQFUIStyle.ButtonText(categoryRect, categoryLabel.Truncate(categoryRect.width - 12f)))
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>
                    {
                        new FloatMenuOption("CQF_DialogSelectAllTypes".Translate(), () =>
                        {
                            this.selectedCategory = null;
                            this.RefreshFilteredItems();
                        })
                    };
                    foreach (string category in this.categoryFilters!.Keys)
                    {
                        options.Add(new FloatMenuOption(category, () =>
                        {
                            this.selectedCategory = category;
                            this.RefreshFilteredItems();
                        }));
                    }
                    Find.WindowStack.Add(new FloatMenu(options));
                }
                TooltipHandler.TipRegion(categoryRect, categoryLabel);
            }
            if (hasCategories || this.modFilter.Visible)
            {
                y += CategoryHeight + SectionGap;
            }

            Rect selectionRect = new Rect(0f, y, contentWidth, inRect.height - y - SectionGap);
            CQFUIStyle.DrawMenuSection(selectionRect);
            this.DrawAllItems(selectionRect.ContractedBy(SectionPadding));
        }

        private void DrawRecentItems(Rect rect)
        {
            IReadOnlyList<T> recentItems = this.recentItems;
            if (recentItems.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(rect, "CQF_NoRecentSelections".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            int columnCount = Math.Min(RecentColumnCount, recentItems.Count);
            float rowWidth = columnCount * RecentItemSize + (columnCount - 1) * RecentItemGap;
            float startX = rect.x + Math.Max(0f, (rect.width - rowWidth) / 2f);
            for (int index = 0; index < recentItems.Count; index++)
            {
                int column = index % RecentColumnCount;
                int row = index / RecentColumnCount;
                Rect itemRect = new Rect(
                    startX + column * (RecentItemSize + RecentItemGap),
                    rect.y + row * (RecentItemSize + RecentItemGap),
                    RecentItemSize,
                    RecentItemSize);
                this.DrawItem(recentItems[index], itemRect, false);
            }
        }

        private void DrawAllItems(Rect outRect)
        {
            int columnCount = Math.Max(1, Mathf.FloorToInt((outRect.width - ScrollbarWidth + ItemGap) / (ItemWidth + ItemGap)));
            int rowCount = Mathf.CeilToInt((float)this.filteredItems.Count / columnCount);
            float contentHeight = Math.Max(outRect.height, rowCount * (ItemHeight + ItemGap));
            Rect viewRect = new Rect(0f, 0f, outRect.width - ScrollbarWidth, contentHeight);
            Widgets.BeginScrollView(outRect, ref this.scrollPosition, viewRect);
            using CQFUIScope cqfContentScope1 = new CQFUIScope(viewRect.width);
            float rowStride = ItemHeight + ItemGap;
            int firstVisibleRow = Math.Max(0, Mathf.FloorToInt(this.scrollPosition.y / rowStride) - 1);
            int lastVisibleRow = Math.Min(rowCount - 1, Mathf.CeilToInt((this.scrollPosition.y + outRect.height) / rowStride) + 1);
            int firstVisibleIndex = firstVisibleRow * columnCount;
            int lastVisibleIndex = Math.Min(this.filteredItems.Count, (lastVisibleRow + 1) * columnCount);
            for (int index = firstVisibleIndex; index < lastVisibleIndex; index++)
            {
                int column = index % columnCount;
                int row = index / columnCount;
                Rect itemRect = new Rect(column * (ItemWidth + ItemGap), row * (ItemHeight + ItemGap), ItemWidth, ItemHeight);
                this.DrawItem(this.filteredItems[index], itemRect, false);
            }
            Widgets.EndScrollView();
        }

        private void DrawItem(T item, Rect rect, bool drawLabel)
        {
            if (this.isSelected(item))
            {
                CQFUIStyle.DrawHighlightSelected(rect);
            }
            Widgets.DrawHighlightIfMouseover(rect);
            Rect iconRect = drawLabel
                ? new Rect(rect.x + (rect.width - IconSize) / 2f, rect.y + IconPadding, IconSize, IconSize)
                : rect.ContractedBy(RecentIconPadding);
            this.drawIcon(item, iconRect);
            if (drawLabel)
            {
                Text.Anchor = TextAnchor.UpperCenter;
                Widgets.LabelFit(new Rect(rect.x + LabelPadding, iconRect.yMax + LabelGap, rect.width - LabelPadding * 2f, LabelHeight), this.GetCachedLabel(item));
                Text.Anchor = TextAnchor.UpperLeft;
            }
            if (Widgets.ButtonInvisible(rect))
            {
                GUI.FocusControl(null);
                this.selectItem(item);
            }
            if (Mouse.IsOver(rect))
            {
                TooltipHandler.TipRegion(rect, this.GetCachedTip(item));
            }
        }

        private void RefreshFilteredItems()
        {
            IEnumerable<T> items = this.modFilter.Visible ? this.allItems.Where(this.modFilter.Matches) : this.allItems;
            if (this.selectedCategory != null && this.categoryFilters != null
                && this.categoryFilters.TryGetValue(this.selectedCategory, out Func<T, bool>? filter))
            {
                items = items.Where(filter);
            }
            if (!this.searchTerms.NullOrEmpty())
            {
                items = items.Where(item => this.GetCachedLabel(item).IndexOf(this.searchTerms, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            this.filteredItems = items.ToList();
            this.scrollPosition = Vector2.zero;
        }

        private string GetCachedLabel(T item)
        {
            if (!this.labelCache.TryGetValue(item, out string label))
            {
                label = this.getLabel(item) ?? "";
                this.labelCache[item] = label;
            }
            return label;
        }

        private string GetCachedTip(T item)
        {
            if (!this.tipCache.TryGetValue(item, out string tip))
            {
                tip = this.getTip?.Invoke(item) ?? this.GetCachedLabel(item);
                this.tipCache[item] = tip;
            }
            return tip;
        }

        private const float CategoryHeight = 24f;
        private const float ToolbarButtonSize = 18f;
        private const float IconPadding = 2f;
        private const float IconSize = 28f;
        private const float ItemGap = 3f;
        private const float ItemHeight = 30f;
        private const float ItemWidth = 30f;
        private const float LabelGap = 1f;
        private const float LabelHeight = 20f;
        private const float LabelPadding = 2f;
        private const int RecentColumnCount = 5;
        private const float RecentIconPadding = 2f;
        private const float RecentItemGap = 3f;
        private const float RecentItemSize = 28f;
        private const float RecentSectionHeight = 34f;
        private const float ScrollbarWidth = 16f;
        private const float SearchGap = 3f;
        private const float SearchHeight = 20f;
        private const float SearchIconSize = 18f;
        private const float SectionGap = 3f;
        private const float SectionPadding = 2f;
        private const float ToolbarGap = 2f;
        private const float ToolbarWidth = 20f;

        private readonly Designator designator;
        private readonly CQFModFilter<T> modFilter;
        private readonly List<T> allItems;
        private readonly IReadOnlyList<T> recentItems;
        private readonly Func<T, string> getLabel;
        private readonly Action<T, Rect> drawIcon;
        private readonly Action<T> selectItem;
        private readonly Func<T, bool> isSelected;
        private readonly Func<T, string>? getTip;
        private readonly Dictionary<string, Func<T, bool>>? categoryFilters;
        private string? selectedCategory;
        private List<T> filteredItems = new List<T>();
        private readonly Dictionary<T, string> labelCache = new Dictionary<T, string>();
        private readonly Dictionary<T, string> tipCache = new Dictionary<T, string>();
        private bool windowPinned;
        private Vector2 scrollPosition = Vector2.zero;
        private string searchTerms = "";
    }
}
