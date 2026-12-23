using RimWorld;
using System.Xml.Linq;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class DialogCondition_FromDef : DialogCondition
{
    public override XElement SaveToXElement(string nodeName)
    {
        XElement node = base.SaveToXElement(nodeName);
        if (conditionDef != null) node.Add(new XElement("conditionDef", conditionDef.defName));
        return node;
    }

    public override void Draw(ref float y, Rect inRect, float x)
    {
        using CQFUIScope scope = new(inRect.width);
        string source = failReason.CanTranslate() ? failReason.Translate().ToString() : failReason ?? string.Empty;
        Widgets.Label(new Rect(x, y, 100f, 28f), "CQFFailReason".Translate());
        string edited = Widgets.TextField(new Rect(x + 104f, y, inRect.width - x - 104f, 26f), source);
        if (edited != source) failReason = edited;
        y += 32f;
        Rect button = new(x, y, inRect.width - x, 28f);
        if (CQFUIStyle.ButtonText(button, conditionDef?.defName ?? "CQF_ConditionSelect".Translate().ToString()))
        {
            List<ConditionDataDef> defs = DefDatabase<ConditionDataDef>.AllDefsListForReading;
            if (defs.Count == 0) Messages.Message("CQF_ConditionNone".Translate(), MessageTypeDefOf.RejectInput);
            else CQFEditorTools.DrawFloatMenu(defs, d => conditionDef = d, d => d.defName);
        }
        y += 34f;
        if (conditionDef?.conditions == null) return;
        foreach (DialogCondition child in conditionDef.conditions)
        {
            Widgets.LabelEllipses(new Rect(x + 8f, y, button.width - 8f, 25f), CQFEditorEntrySummary.Describe(child).Colorize(CQFUIStyle.Muted));
            y += 26f;
        }
    }

    public override bool Satisfied(Dictionary<string, TargetInfo> targets, out string reason, Quest quest)
    {
        if (conditionDef == null)
        {
            reason = "CQF_ConditionSelect".Translate();
            return false;
        }
        if (conditionDef.Satisfied(targets, out reason, quest)) return true;
        if (!failReason.NullOrEmpty()) reason = failReason.CanTranslate() ? failReason.Translate().ToString() : failReason;
        return false;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref conditionDef, "conditionDef");
    }

    public ConditionDataDef? conditionDef;
}
