using RimWorld;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class Dialog_SaveConditionDef : Window
{
    public Dialog_SaveConditionDef(List<DialogCondition> conditions)
    {
        this.conditions = conditions;
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = true;
    }

    public override Vector2 InitialSize => new(560f, 410f);

    public override void DoWindowContents(Rect inRect)
    {
        using CQFUIScope scope = new(inRect.width);
        float width = inRect.width;
        Text.Font = GameFont.Medium;
        Widgets.Label(inRect.TopPartPixels(38f), "CQF_ConditionSave".Translate());
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(0f, 48f, 98f, 30f), "CQF_ConditionName".Translate());
        name = Widgets.TextField(new Rect(100f, 44f, width - 100f, 30f), name);
        Widgets.Label(new Rect(0f, 88f, width, 28f), "CQF_ConditionAll".Translate(conditions.Count).Colorize(CQFUIStyle.Accent));
        Rect area = new(0f, 120f, width, inRect.height - 210f);
        Rect view = new(0f, 0f, width - 18f, conditions.Count * 34f);
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < conditions.Count; i++)
        {
            Rect row = new(0f, i * 34f, view.width, 32f);
            Widgets.DrawHighlight(row);
            string label = (i + 1) + ". " + CQFEditorEntrySummary.Describe(conditions[i]);
            Widgets.LabelEllipses(row.ContractedBy(5f), label);
            TooltipHandler.TipRegion(row, label);
        }
        Widgets.EndScrollView();
        Widgets.LabelEllipses(new Rect(0f, inRect.height - 78f, width, 26f), ("Quests/Data/" + name + ".xml").Colorize(CQFUIStyle.Muted));
        if (CQFUIStyle.ButtonText(new Rect(0f, inRect.height - 38f, width * .48f, 36f), "CQF_ConditionSaveOnly".Translate())) Save(false);
        if (CQFUIStyle.ButtonText(new Rect(width * .52f, inRect.height - 38f, width * .48f, 36f), "CQF_ConditionReplace".Translate())) Save(true);
    }

    private void Save(bool replace)
    {
        try
        {
            if (!Regex.IsMatch(name, @"^[A-Za-z][A-Za-z0-9]*_[A-Za-z0-9_]+$"))
            {
                Messages.Message("CQF_ConditionInvalid".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }
            string path = Path.Combine(CQFContentPaths.Quests, "Data", name + ".xml");
            if (DefDatabase<ConditionDataDef>.GetNamedSilentFail(name) != null || File.Exists(path)
                || File.Exists(Path.Combine(CQFContentPaths.Quests, "Data", name + "_Text.xml"))
                || File.Exists(Path.Combine(CQFContentPaths.Quests, "Data", name + "_DefInjected.xml")))
            {
                Messages.Message("CQF_ConditionDuplicate".Translate(name), MessageTypeDefOf.RejectInput);
                return;
            }
            if (conditions.Count == 0) throw new InvalidOperationException("CQF_ConditionEmpty".Translate());
            XElement xml = new(typeof(ConditionDataDef).FullName!, new XElement("defName", name), CQFSerialization.SaveList_Saveable(conditions, "conditions"));
            if (xml.Descendants().Any(n => (string?)n.Attribute("Class") == typeof(DialogCondition_FromDef).FullName && n.Element("conditionDef") == null))
            {
                Messages.Message("CQF_ConditionSelect".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }
            ConditionDataDef def = new() { defName = name, conditions = conditions.ConvertAll(c => c.Copy()) };
            new CQFContentTextExport(name).Save(xml, typeof(ConditionDataDef), path);
            DefDatabase<ConditionDataDef>.Add(def);
            if (replace)
            {
                conditions.Clear();
                conditions.Add(new DialogCondition_FromDef { conditionDef = def });
            }
            Close();
            Messages.Message("SaveSucceed".Translate("Quests/Data/" + name + ".xml"), MessageTypeDefOf.PositiveEvent);
        }
        catch (Exception e)
        {
            Log.Error("ConditionDataDef " + name + " " + e);
            Messages.Message("CQF_DialogGraph_Error".Translate(e.Message), MessageTypeDefOf.RejectInput);
        }
    }

    private readonly List<DialogCondition> conditions;
    private string name = "CQF_";
    private Vector2 scroll;
}
