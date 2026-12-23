using Verse;

namespace QuestEditor_Library;

public sealed class ConditionDataDef : Def
{
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (conditions.NullOrEmpty()) yield return "CQF_ConditionEmpty".Translate();
        else if (conditions.Exists(c => c == null)) yield return "CQF_ConditionMissing".Translate();
    }

    public bool Satisfied(Dictionary<string, TargetInfo> targets, out string reason, RimWorld.Quest quest)
    {
        active ??= new HashSet<ConditionDataDef>();
        if (!active.Add(this))
        {
            reason = evaluationError = "CQF_ConditionCycle".Translate(defName);
            Log.ErrorOnce(reason, GetHashCode());
            return false;
        }

        try
        {
            if (conditions.NullOrEmpty())
            {
                reason = evaluationError = "CQF_ConditionEmpty".Translate();
                return false;
            }

            foreach (DialogCondition condition in conditions)
            {
                if (condition == null)
                {
                    reason = evaluationError = "CQF_ConditionMissing".Translate();
                    return false;
                }
                bool passed = condition.Satisfied(targets, out reason, quest);
                if (evaluationError != null)
                {
                    reason = evaluationError;
                    return false;
                }
                if (!passed) return false;
            }

            reason = null!;
            return true;
        }
        finally
        {
            active.Remove(this);
            if (active.Count == 0) evaluationError = null;
        }
    }

    public List<DialogCondition> conditions = new();

    [ThreadStatic] private static HashSet<ConditionDataDef>? active;
    [ThreadStatic] private static string? evaluationError;
}
