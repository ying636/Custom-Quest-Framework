#if RIMWORLD_1_7
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace QuestEditor_Library;

[HarmonyPatch]
internal static class Patch_CQFArchitectCategory
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(MainTabWindow_Architect), "CacheDesPanels");
        yield return AccessTools.Method(typeof(MainTabWindow_Architect), nameof(MainTabWindow_Architect.PreOpen));
    }

    private static void Postfix(MainTabWindow_Architect __instance, List<ArchitectCategoryTab> ___desPanelsCached,
        QuickSearchWidget ___quickSearchWidget)
    {
        int index = ___desPanelsCached.FindIndex(tab => tab.def.defName == CategoryName);
        if (!Prefs.DevMode)
        {
            if (__instance.selectedDesPanel?.def.defName == CategoryName)
                __instance.selectedDesPanel = null;
            if (index >= 0)
                ___desPanelsCached.RemoveAt(index);
            return;
        }

        if (index >= 0) return;
        DesignationCategoryDef category = DefDatabase<DesignationCategoryDef>.GetNamedSilentFail(CategoryName);
        if (category == null) return;
        int insertAt = ___desPanelsCached.FindIndex(tab => tab.def.order < category.order);
        ___desPanelsCached.Insert(insertAt < 0 ? ___desPanelsCached.Count : insertAt,
            new ArchitectCategoryTab(category, ___quickSearchWidget.filter));
    }

    private const string CategoryName = "CQF_MapEditing";
}
#endif
