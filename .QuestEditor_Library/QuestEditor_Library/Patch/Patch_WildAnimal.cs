using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using HarmonyLib;

namespace QuestEditor_Library
{
    [HarmonyPatch(typeof(WildAnimalSpawner), "AnimalEcosystemFull", MethodType.Getter)]
    public class Patch_WildAnimal
    {
        [HarmonyPrefix]
        public static bool Prefix(ref bool __result, Map ___map)
        {
            if (___map.Parent is not MapParent_Custom) return true;
            __result = true;
            return false;
        }
    }
}
