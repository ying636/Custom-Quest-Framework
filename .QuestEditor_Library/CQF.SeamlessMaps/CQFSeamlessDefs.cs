using RimWorld;
using Verse;

namespace QuestEditor_Library;

[DefOf]
public static class CQFSeamlessDefs
{
    static CQFSeamlessDefs() => DefOfHelper.EnsureInitializedInCtor(typeof(CQFSeamlessDefs));

    public static JobDef CQF_SeamlessCross = null!;
}
