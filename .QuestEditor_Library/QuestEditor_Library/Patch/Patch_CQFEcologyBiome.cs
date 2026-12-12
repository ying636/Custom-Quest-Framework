using HarmonyLib;
using RimWorld;
using Verse;

namespace QuestEditor_Library;

[HarmonyPatch(typeof(Map), nameof(Map.Biome), MethodType.Getter)]
public static class Patch_CQFEcologyBiome
{
    public static void Postfix(Map __instance, ref BiomeDef __result)
    {
        if (MapComponent_CQFEcology.GetComp(__instance)?.Biome is BiomeDef biome) __result = biome;
    }
}
