using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Dialog_Select<T> : Window
    {
        public Dialog_Select(SelectDrawer<T> drawer, string title)
        {
            this.drawer = drawer;
            this.modFilter = new CQFModFilter<T>(drawer.SourceItems);
            this.title = title;
            this.forceCatchAcceptAndCancelEventEvenIfUnfocused = true;
            this.closeOnAccept = false;
            this.closeOnCancel = false;
            this.forcePause = true;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = false;
            this.doCloseX = true;
        }

        protected override float Margin => DialogMargin;

        public void UpdateTs()
        {
            string selectedType = this.selectedType?.type;
            this.drawer.UpdateTypes(this.MatchesSearch);
            this.selectedType = selectedType == null ? null : this.drawer.types.FirstOrDefault(type => type.type == selectedType);
            this.pos = Vector2.zero;
            this.height = 0f;
        }

        public override void DoWindowContents(Rect inRect)
        {
            using CQFUIScope cqfUIScope = new CQFUIScope(inRect.width, inRect.height);
            if (this.drawer.ts == null)
            {
                this.UpdateTs();
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, Mathf.Max(0f, inRect.width - 30f), TitleHeight), this.title);
            Text.Font = GameFont.Small;

            float y = this.Margin + 17f;
            float selectWidth = Mathf.Min(SearchAndTypeWidth, inRect.width);
            y = this.DrawTypeFilter(y, inRect.width, selectWidth);
            y = this.DrawSearchField(y, inRect.width, selectWidth);

            Rect outRect = new Rect(0f, y, inRect.width, inRect.height - y);
            Rect viewRect = new Rect(0f, 0f, inRect.width - ScrollbarWidth, Mathf.Max(this.height, outRect.height));
            Widgets.BeginScrollView(outRect, ref this.pos, viewRect);
            using CQFUIScope contentScope = new CQFUIScope(viewRect.width);
            float contentHeight = 0f;
            contentHeight = this.DrawItems(viewRect, contentHeight, outRect.height);
            contentHeight = this.DrawExtraOptions(contentHeight, viewRect);
            Widgets.EndScrollView();
            this.height = contentHeight;
        }

        private float DrawTypeFilter(float y, float width, float selectWidth)
        {
            Rect rect = new Rect(this.GetCenteredX(selectWidth, width), y, selectWidth, TypeFilterHeight);
            rect = this.modFilter.Draw(rect, !this.drawer.types.NullOrEmpty(), this.UpdateTs);
            if (this.drawer.types.NullOrEmpty())
            {
                return this.modFilter.Visible ? y + TypeFilterSpacing : y;
            }

            string selectedTypeText = this.selectedType?.type ?? "CQF_DialogSelectAllTypes".Translate().ToString();
            Text.Font = this.modFilter.Visible ? GameFont.Small : GameFont.Medium;
            if (CQFUIStyle.ButtonText(rect, "CQF_DialogSelectType".Translate(selectedTypeText).ToString().Truncate(rect.width - 12f),
                    false,true,true,TextAnchor.MiddleCenter))
            {
                Find.WindowStack.Add(new FloatMenu(this.GetTypeFilterOptions()));
            }
            Text.Font = GameFont.Small;
            string tip = this.selectedType?.tip;
            if (!tip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tip);
            }
            return y + TypeFilterSpacing;
        }

        private float DrawSearchField(float y, float width, float selectWidth)
        {
            string text = Widgets.TextField(new Rect(this.GetCenteredX(selectWidth, width), y, selectWidth, RowHeight), this.terms);
            if (text != this.terms)
            {
                this.terms = text;
                this.UpdateTs();
            }
            return y + RowSpacing;
        }

        private float DrawItems(Rect viewRect, float contentHeight, float visibleHeight)
        {
            this.drawer.VisibleRect = new Rect(0f, this.pos.y, viewRect.width, visibleHeight);
            return this.drawer.DrawItems(viewRect, contentHeight, () => this.Close(), this.selectedType?.ts ?? this.drawer.ts);
        }

        private float DrawExtraOptions(float y, Rect viewRect)
        {
            if (this.drawer.extraOptions == null)
            {
                return y;
            }

            foreach (var option in this.drawer.extraOptions)
            {
                float rowWidth = Mathf.Min(TextRowWidth, viewRect.width);
                Rect rect = new Rect(this.GetCenteredX(rowWidth, viewRect.width), y, rowWidth, RowHeight);
                if (CQFUIStyle.ButtonText(rect, option.text, false, true, option.color))
                {
                    option.action();
                    this.Close();
                }
                y += RowSpacing;
                TooltipHandler.TipRegion(rect, this.GetTip(option));
            }
            return y;
        }

        private float GetCenteredX(float width, float parentWidth)
        {
            return Mathf.Max(0f, (parentWidth - width) / 2f);
        }

        private List<FloatMenuOption> GetTypeFilterOptions()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("CQF_DialogSelectAllTypes".Translate(), delegate
                {
                    this.selectedType = null;
                    this.UpdateTs();
                })
            };
            foreach (SelectType<T> type in this.drawer.types)
            {
                SelectType<T> capturedType = type;
                options.Add(new FloatMenuOption(capturedType.type, delegate
                {
                    this.selectedType = capturedType;
                    this.UpdateTs();
                }));
            }
            return options;
        }

        private bool MatchesSearch(T t)
        {
            if (!this.modFilter.Matches(t))
            {
                return false;
            }
            if (this.terms == "")
            {
                return true;
            }

            SelectItem<T> item = this.drawer.ItemFor(t);
            string text = item.text;
            if (!string.IsNullOrEmpty(text) && text.IndexOf(this.terms, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            string raw = item.rawText;
            return !string.IsNullOrEmpty(raw) && raw.IndexOf(this.terms, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string GetTip(ExtraOption option)
        {
            StringBuilder tip = new StringBuilder();
            tip.AppendLine(option.text);
            if (option.tip != null)
            {
                tip.AppendLine(option.tip);
            }
            return tip.ToString().Trim();
        }

        public string title;
        public string terms = "";
        public SelectDrawer<T> drawer;
        public SelectType<T> selectedType;
        public Vector2 pos = Vector2.zero;
        public float height;

        private readonly CQFModFilter<T> modFilter;
        private const float DialogMargin = 10f;
        private const float RowHeight = 25f;
        private const float RowSpacing = 30f;
        private const float SearchAndTypeWidth = 480f;
        private const float ScrollbarWidth = 16f;
        private const float TextRowWidth = 500f;
        private const float TypeFilterHeight = 35f;
        private const float TypeFilterSpacing = 40f;
        private const float TitleHeight = 35f;
    }

    public abstract class SelectDrawer<T>
    {
        protected SelectDrawer(List<T> ts, Func<T, string> getText, Action<T> acceptAction, Func<T, Color> getColor = null,
            Func<T, string> getTip = null, Func<T, int> getPriority = null, Func<T, string> getRawText = null,
            List<ExtraOption> extraOptions = null, Dictionary<string, Func<T, bool>> typeFilters = null,
            Dictionary<string, string> typeTips = null)
        {
            this.sourceTs = ts?.Where(t => t is not null).ToList() ?? new List<T>();
            this.getText = getText;
            this.acceptAction = acceptAction;
            this.getColor = getColor;
            this.getTip = getTip;
            this.getPriority = getPriority;
            this.getRawText = getRawText;
            this.extraOptions = extraOptions;
            this.rawTypeFilters = typeFilters;
            this.typeTips = typeTips;
        }

        internal IEnumerable<T> SourceItems => this.sourceTs;
        public Rect? VisibleRect { get; set; }
        protected List<Rect> ItemRects => this.itemRects;
        protected float LayoutHeight { get; set; }

        public abstract float DrawItems(Rect viewRect, float contentHeight, Action closeAction, List<T> ts);

        public void UpdateTypes(Func<T, bool> canShowItem)
        {
            this.ts = this.FilterAndSort(this.sourceTs, canShowItem);
            this.types.Clear();
            if (this.rawTypeFilters == null)
            {
                return;
            }
            foreach (KeyValuePair<string, Func<T, bool>> filter in this.rawTypeFilters)
            {
                string type = filter.Key;
                Func<T, bool> canUse = filter.Value;
                this.types.Add(new SelectType<T>
                {
                    type = type,
                    tip = this.typeTips != null && this.typeTips.TryGetValue(type, out string tip) ? tip : null,
                    ts = canUse == null ? new List<T>() : this.FilterAndSort(this.sourceTs.Where(canUse), canShowItem)
                });
            }
        }

        public string GetText(T t)
        {
            return this.ItemFor(t).text;
        }

        public string GetRawText(T t)
        {
            return this.ItemFor(t).rawText;
        }

        public void Sort(List<T> ts)
        {
            if (this.getPriority != null)
            {
                ts.SortBy(t => this.ItemFor(t).priority);
            }
        }

        public SelectItem<T> ItemFor(T t)
        {
            if (!this.cachedItems.TryGetValue(t, out SelectItem<T> item))
            {
                item = this.CacheItem(t);
                this.cachedItems[t] = item;
            }
            return item;
        }

        protected virtual SelectItem<T> CacheItem(T t)
        {
            string text = this.getText?.Invoke(t) ?? "";
            string extraTip = this.getTip?.Invoke(t);
            StringBuilder tip = new StringBuilder();
            tip.AppendLine(text);
            if (extraTip != null)
            {
                tip.AppendLine(extraTip);
            }
            return new SelectItem<T>
            {
                value = t,
                text = text,
                rawText = this.getRawText?.Invoke(t),
                tip = tip.ToString().Trim(),
                color = this.getColor?.Invoke(t),
                priority = this.getPriority?.Invoke(t) ?? 0
            };
        }

        protected void BuildCache()
        {
            this.cachedItems.Clear();
            foreach (T t in this.sourceTs)
            {
                this.cachedItems[t] = this.CacheItem(t);
            }
            this.UpdateTypes(t => true);
        }

        protected float GetCenteredX(float width, float parentWidth)
        {
            return Mathf.Max(0f, (parentWidth - width) / 2f);
        }

        protected void AcceptAndClose(T t, Action closeAction)
        {
            this.acceptAction(t);
            closeAction();
        }

        protected bool NeedsLayout(Rect viewRect, float contentHeight, List<T> items)
        {
            if (ReferenceEquals(this.layoutItems, items) && this.layoutCount == items.Count
                && this.layoutWidth == viewRect.width && this.layoutStart == contentHeight
                && this.layoutFont == Text.Font && this.layoutWrap == Text.WordWrap) return false;
            this.layoutItems = items;
            this.layoutCount = items.Count;
            this.layoutWidth = viewRect.width;
            this.layoutStart = contentHeight;
            this.layoutFont = Text.Font;
            this.layoutWrap = Text.WordWrap;
            this.itemRects.Clear();
            this.layoutBottoms.Clear();
            return true;
        }

        protected void AddItemRect(Rect rect)
        {
            this.itemRects.Add(rect);
            float previous = this.layoutBottoms.Count == 0 ? float.NegativeInfinity : this.layoutBottoms[this.layoutBottoms.Count - 1];
            this.layoutBottoms.Add(Mathf.Max(previous, rect.yMax));
        }

        protected int FirstVisibleItem()
        {
            if (!this.VisibleRect.HasValue) return 0;
            float top = this.VisibleRect.Value.yMin;
            int low = 0, high = this.layoutBottoms.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (this.layoutBottoms[middle] < top) low = middle + 1;
                else high = middle;
            }
            return low;
        }

        private List<T> FilterAndSort(IEnumerable<T> source, Func<T, bool> canShowItem)
        {
            List<T> result = source.Where(canShowItem).ToList();
            this.Sort(result);
            return result;
        }

        private readonly Func<T, string> getText;
        private readonly Action<T> acceptAction;
        private readonly Func<T, Color> getColor;
        private readonly Func<T, string> getTip;
        private readonly Func<T, int> getPriority;
        private readonly Func<T, string> getRawText;
        private readonly Dictionary<string, Func<T, bool>> rawTypeFilters;
        private readonly Dictionary<string, string> typeTips;
        private readonly List<T> sourceTs;

        public List<ExtraOption> extraOptions;
        public List<SelectType<T>> types = new List<SelectType<T>>();
        public List<T> ts;
        private readonly Dictionary<T, SelectItem<T>> cachedItems = new Dictionary<T, SelectItem<T>>();
        private readonly List<Rect> itemRects = new List<Rect>();
        private readonly List<float> layoutBottoms = new List<float>();
        private List<T>? layoutItems;
        private int layoutCount;
        private float layoutWidth;
        private float layoutStart;
        private GameFont layoutFont;
        private bool layoutWrap;
    }

    public class SelectType<T>
    {
        public string type;
        public string tip;
        public List<T> ts;
    }

    public class SelectItem<T>
    {
        public T value;
        public string text;
        public string rawText;
        public string tip;
        public Color? color;
        public int priority;
        public Texture2D texture;
    }

    public class TextSelectDrawer<T> : SelectDrawer<T>
    {
        public TextSelectDrawer(List<T> ts, Func<T, string> getText, Action<T> acceptAction, Func<T, Color> getColor = null,
            Func<T, string> getTip = null, Func<T, int> getPriority = null, Func<T, string> getRawText = null,
            List<ExtraOption> extraOptions = null, Dictionary<string, Func<T, bool>> typeFilters = null,
            Dictionary<string, string> typeTips = null)
            : base(ts, getText, acceptAction, getColor, getTip, getPriority, getRawText, extraOptions, typeFilters, typeTips)
        {
            this.BuildCache();
        }

        public override float DrawItems(Rect viewRect, float contentHeight, Action closeAction, List<T> ts)
        {
            if (this.NeedsLayout(viewRect, contentHeight, ts))
            {
                float y = contentHeight;
                float rowWidth = Mathf.Min(TextRowWidth, viewRect.width);
                foreach (T t in ts)
                {
                    Rect rect = new Rect(this.GetCenteredX(rowWidth, viewRect.width), y, rowWidth, RowHeight);
                    rect.height = Text.CalcHeight(this.ItemFor(t).text, rect.width);
                    this.AddItemRect(rect);
                    y += rect.height + TextRowSpacing;
                }
                this.LayoutHeight = y;
            }
            for (int index = this.FirstVisibleItem(); index < ts.Count; index++)
            {
                Rect rect = this.ItemRects[index];
                if (this.VisibleRect.HasValue && rect.yMin > this.VisibleRect.Value.yMax) break;
                SelectItem<T> item = this.ItemFor(ts[index]);
                Color color = item.color ?? Widgets.NormalOptionColor;
                if (CQFUIStyle.ButtonText(rect, item.text, false, true, color))
                {
                    this.AcceptAndClose(item.value, closeAction);
                }
                TooltipHandler.TipRegion(rect, item.tip);
            }
            return this.LayoutHeight;
        }

        private const float RowHeight = 25f;
        private const float TextRowSpacing = 5f;
        private const float TextRowWidth = 500f;
    }

    public class TextureSelectDrawer<T> : SelectDrawer<T>
    {
        public TextureSelectDrawer(List<T> ts, Func<T, Texture2D> getTexture, Func<T, string> getText, Action<T> acceptAction,
            Func<T, Color> getColor = null, Action<T, Rect> drawAction = null, Func<T, string> getTip = null,
            Func<T, int> getPriority = null, Func<T, string> getRawText = null, List<ExtraOption> extraOptions = null,
            Dictionary<string, Func<T, bool>> typeFilters = null, Dictionary<string, string> typeTips = null)
            : base(ts, getText, acceptAction, getColor, getTip, getPriority, getRawText, extraOptions, typeFilters, typeTips)
        {
            this.getTexture = getTexture;
            this.drawAction = drawAction;
            this.BuildCache();
        }

        protected virtual float ItemHeight => IconSize;

        protected virtual float ItemSpacingX => IconSpacing;

        protected virtual float ItemWidth => IconSize;

        protected virtual float RowSpacing => IconRowSpacing;
        protected virtual float RowGap => this.RowSpacing - this.ItemHeight;

        public override float DrawItems(Rect viewRect, float contentHeight, Action closeAction, List<T> ts)
        {
            if (this.NeedsLayout(viewRect, contentHeight, ts))
            {
                float firstX = this.GetFirstX(viewRect.width);
                float x = firstX, y = contentHeight, rowHeight = 0f;
                foreach (T t in ts)
                {
                    float height = this.GetItemHeight(this.ItemFor(t));
                    this.AddItemRect(new Rect(x, y, this.ItemWidth, height));
                    rowHeight = Mathf.Max(rowHeight, height);
                    x += this.ItemSpacingX;
                    if (x + this.ItemWidth > viewRect.width)
                    {
                        x = firstX;
                        y += rowHeight + this.RowGap;
                        rowHeight = 0f;
                    }
                }
                this.LayoutHeight = y + (rowHeight > 0f ? rowHeight + this.RowGap : 0f);
            }
            for (int index = this.FirstVisibleItem(); index < ts.Count; index++)
            {
                Rect rect = this.ItemRects[index];
                if (this.VisibleRect.HasValue && rect.yMin > this.VisibleRect.Value.yMax) break;
                SelectItem<T> item = this.ItemFor(ts[index]);
                this.DrawItem(item, rect, closeAction);
                TooltipHandler.TipRegion(rect, item.tip);
            }
            return this.LayoutHeight;
        }

        protected virtual float GetItemHeight(SelectItem<T> item) => this.ItemHeight;

        protected virtual Rect GetImageRect(Rect rect)
        {
            return rect;
        }

        protected override SelectItem<T> CacheItem(T t)
        {
            SelectItem<T> item = base.CacheItem(t);
            item.texture = this.getTexture?.Invoke(t);
            return item;
        }

        protected virtual float DrawItem(SelectItem<T> item, Rect rect, Action closeAction)
        {
            Color color = item.color ?? Color.white;
            Color oldColor = GUI.color;
            GUI.color = color;
            Rect imageRect = this.GetImageRect(rect);
            if (this.drawAction != null)
            {
                this.drawAction(item.value, imageRect);
            }
            else if (item.texture is Texture2D tex)
            {
                Widgets.DrawTextureFitted(imageRect, tex, 1f);
            }
            GUI.color = oldColor;
            if (Widgets.ButtonInvisible(rect))
            {
                this.AcceptAndClose(item.value, closeAction);
            }
            return rect.height;
        }

        protected float GetFirstX(float width)
        {
            return this.GetCenteredX(this.GetRowWidth(width), width);
        }

        private float GetRowWidth(float width)
        {
            int columnCount = Mathf.Max(1, Mathf.FloorToInt((width + this.ItemSpacingX - this.ItemWidth) / this.ItemSpacingX));
            return (columnCount - 1) * this.ItemSpacingX + this.ItemWidth;
        }

        private readonly Func<T, Texture2D> getTexture;
        private readonly Action<T, Rect> drawAction;

        private const float IconSize = 30f;
        private const float IconSpacing = 35f;
        private const float IconRowSpacing = 30f;
    }

    public class LabeledTextureSelectDrawer<T> : TextureSelectDrawer<T>
    {
        public LabeledTextureSelectDrawer(List<T> ts, Func<T, Texture2D> getTexture, Func<T, string> getText, Action<T> acceptAction,
            Func<T, Color> getColor = null, Action<T, Rect> drawAction = null, Func<T, string> getTip = null,
            Func<T, int> getPriority = null, Func<T, string> getRawText = null, List<ExtraOption> extraOptions = null,
            Dictionary<string, Func<T, bool>> typeFilters = null, Dictionary<string, string> typeTips = null)
            : base(ts, getTexture, getText, acceptAction, getColor, drawAction, getTip, getPriority, getRawText, extraOptions, typeFilters, typeTips)
        {
        }

        protected override float ItemHeight => LabeledItemHeight;

        protected override float ItemSpacingX => LabeledItemSpacingX;

        protected override float ItemWidth => LabeledItemWidth;

        protected override float RowSpacing => LabeledRowSpacing;

        protected override float RowGap => this.RowSpacing;

        protected override float GetItemHeight(SelectItem<T> item)
            => IconSize + LabelGap + Mathf.Max(1f, Text.CalcHeight(item.text, ItemWidth));

        protected override Rect GetImageRect(Rect rect)
        {
            return new Rect(rect.x + (rect.width - IconSize) / 2f, rect.y, IconSize, IconSize);
        }

        protected override float DrawItem(SelectItem<T> item, Rect rect, Action closeAction)
        {
            float itemHeight = rect.height;
            rect.height = itemHeight;
            base.DrawItem(item, rect, closeAction);
            TextAnchor oldAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.Label(new Rect(rect.x, rect.y + IconSize + LabelGap, rect.width, rect.height - IconSize - LabelGap), item.text);
            Text.Anchor = oldAnchor;
            return itemHeight;
        }

        private const float IconSize = 30f;
        private const float LabelGap = 3f;
        private const float LabeledItemHeight = 68f;
        private const float LabeledItemSpacingX = 90f;
        private const float LabeledItemWidth = 80f;
        private const float LabeledRowSpacing = 20f;
    }

    public class ExtraOption
    {
        public ExtraOption(string text, string tip , Action action, Texture2D icon = null
            ,Color? color = null)
        {
            this.text = text;
            this.tip = tip;
            if (icon != null)
            {
                this.color = color.Value;
            }
            this.icon = icon;
            this.action = action;
        }
        public string text;
        public string tip;
        public Color color = Color.white;
        public Texture2D icon;
        public Action action;
    }
}
