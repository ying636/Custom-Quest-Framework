#if RIMWORLD_1_7
using HarmonyLib;
using RimWorld;
using Verse;

namespace QuestEditor_Library;

[HarmonyPatch(typeof(Map), nameof(Map.Biomes), MethodType.Getter)]
public static class Patch_CQFEcologyBiomes
{
    public static bool Prefix(Map __instance, ref IEnumerable<BiomeDef> __result)
    {
        if (__instance.GetComponent<MapComponent_CQFEcology>()?.Biomes is not { } biomes) return true;
        __result = biomes;
        return false;
    }
}
#endif
