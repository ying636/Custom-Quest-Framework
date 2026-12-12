#if RIMWORLD_1_7
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

[HarmonyPatchCategory(CQFMapProjectionsModule.Rendering)]
[HarmonyPatch(typeof(UI), nameof(UI.MapToUIPosition))]
public static class Patch_CQFProjectionLabels
{
    public static bool Prefix(Vector3 v, ref Vector2 __result)
    {
        if (CQFMapProjectionContext.Current is not { } context) return true;
        Vector3 point = context.HostCamera.WorldToScreenPoint(context.Projection.ToHost(v)) / Prefs.UIScale;
        __result = new Vector2(point.x, UI.screenHeight - point.y);
        return false;
    }
}
#endif
