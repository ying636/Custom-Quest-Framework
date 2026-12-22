using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public sealed class CQFModFilter<T>
    {
        public CQFModFilter(IEnumerable<T> items, Func<T, (string? Id, string? Name)>? source = null)
        {
            this.source = source ?? Resolve;
            foreach (T item in items)
            {
                var mod = this.source(item);
                if (!string.IsNullOrEmpty(mod.Id))
                {
                    this.names[mod.Id] = mod.Name ?? mod.Id;
                }
            }
        }

        public bool Visible => this.names.Count > 1;

        public bool Matches(T item)
        {
            return this.selected.Length == 0 || this.names.Comparer.Equals(this.selected, this.source(item).Id);
        }

        public Rect Draw(Rect row, bool split, Action changed)
        {
            if (!this.Visible)
            {
                return row;
            }

            Rect button = row;
            if (split)
            {
                row.width = (row.width - 6f) / 2f;
                button.xMin = row.xMax + 6f;
            }
            string name = this.selected.Length == 0 ? "DialogImage_All".Translate().ToString() : this.names[this.selected];
            string label = "DialogImage_Mod".Translate() + "  " + name;
            if (CQFUIStyle.ButtonText(button, label.Truncate(Mathf.Max(1f, button.width - 12f))))
            {
                this.Open(changed);
            }
            TooltipHandler.TipRegion(button, this.selected.Length == 0 ? label : label + "\n" + this.selected);
            return row;
        }

        public void Open(Action changed)
        {
            List<string> ids = this.names.Keys.OrderBy(id => this.names[id]).ThenBy(id => id).ToList();
            ids.Insert(0, string.Empty);
            var duplicates = new HashSet<string>(this.names.Values.GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key));
            Find.WindowStack.Add(new Dialog_Select<string>(new TextSelectDrawer<string>(ids,
                id => id.Length == 0 ? "DialogImage_All".Translate().ToString() :
                    duplicates.Contains(this.names[id]) ? this.names[id] + " (" + id + ")" : this.names[id],
                id =>
                {
                    this.selected = id;
                    changed();
                }, getTip: id => id, getRawText: id => id), "DialogImage_Mod".Translate()));
        }

        private static (string? Id, string? Name) Resolve(T item)
        {
            ModContentPack? mod = item switch
            {
                Def def => def.modContentPack,
                KeyValuePair<TraitDef, TraitDegreeData> trait => trait.Key?.modContentPack,
                KeyValuePair<ThoughtDef, ThoughtStage> thought => thought.Key?.modContentPack,
                QuestBookTextureEntry texture => texture.SourceMod,
                ValueTuple<string, Texture2D, ModContentPack> image => image.Item3,
                _ => null
            };
            Type? type = item is CQFAction action ? action.GetType() : item as Type;
            if (type != null)
            {
                if (type.Assembly == typeof(Def).Assembly)
                {
                    return ("Ludeon.RimWorld", "CQF_DutyThinkNodeCategory_Vanilla".Translate().ToString());
                }
                if (!ModTypeUtility.TryGetModContentPack(type, out mod))
                {
                    string assembly = type.Assembly.GetName().Name ?? type.Name;
                    return (assembly, assembly);
                }
            }
            return (mod?.PackageIdPlayerFacing, mod?.Name);
        }

        private readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<T, (string? Id, string? Name)> source;
        private string selected = string.Empty;
    }
}
