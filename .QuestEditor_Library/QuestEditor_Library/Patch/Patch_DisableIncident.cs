using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using HarmonyLib;
using UnityEngine;
using Verse.AI;

namespace QuestEditor_Library
{
    [HarmonyPatch(typeof(IncidentWorker), "CanFireNow")]
    public class Patch_DisableIncident
    {
        [HarmonyPrefix]
        public static bool prefix(IncidentWorker __instance, ref bool __result, IncidentParms parms)
        {
            if (parms.target is not Map map) return true;
            if (GameComponent_MapManager.Instance is { } manager &&
                (manager.IsHibernating(map) || manager.IsHibernateRequested(map)))
            {
                __result = false;
                return false;
            }
            if (map.Parent is not MapParent_Custom parent) return true;
            if (__instance.def.tags is { } tags)
            {
                foreach (string tag in tags)
                    if (parent.tags.Contains(tag) || parent.mapDataDef is { } def && def.tags.Contains(tag))
                        return true;
            }
            __result = false;
            return false;
        }
    }
}
