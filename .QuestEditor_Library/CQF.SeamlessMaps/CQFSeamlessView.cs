using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

internal static class CQFSeamlessView
{
    internal static void Install()
    {
        if (installed) return;
        var cull = AccessTools.DeclaredMethod(typeof(DynamicDrawManager), "ComputeCulledThings")
            ?? throw new MissingMethodException(typeof(DynamicDrawManager).FullName, "ComputeCulledThings");
        var updatePlay = AccessTools.DeclaredMethod(typeof(Game), nameof(Game.UpdatePlay))
            ?? throw new MissingMethodException(typeof(Game).FullName, nameof(Game.UpdatePlay));
        Harmony harmony = new("CQF.SeamlessEdges");
        try
        {
            harmony.Patch(cull, prefix: new HarmonyMethod(typeof(CQFSeamlessView), nameof(BeforeCull)),
                finalizer: new HarmonyMethod(typeof(CQFSeamlessView), nameof(AfterCull)));
            harmony.Patch(updatePlay, prefix: new HarmonyMethod(typeof(CQFSeamlessRuntime), nameof(CQFSeamlessRuntime.BeforeMapUpdate)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Selector), "HandleMapClicks"),
                prefix: new HarmonyMethod(typeof(CQFSeamlessView), nameof(HandleMapClicks)));
            installed = true;
        }
        catch
        {
            harmony.UnpatchAll(harmony.Id);
            throw;
        }
    }

    internal static void Forget(Map map)
    {
        for (int i = arrivals.Count - 1; i >= 0; i--)
            if (arrivals[i].Map == map) arrivals.RemoveAt(i);
    }

    internal static void Arrive(Pawn pawn, Vector3 draw, bool follow, Vector3 root, float zoom)
    {
        tweenedPosition(pawn.Drawer.tweener) = draw;
        if (!draw.ToIntVec3().InBounds(pawn.Map)) arrivals.Add((pawn, pawn.Map));
        if (!follow) return;
        Map target = pawn.Map;
        target.rememberedCameraPos.rootPos = root;
        target.rememberedCameraPos.rootSize = zoom;
        viewFrame.SetValue(null, -1);
        Current.Game.CurrentMap = target;
        viewFrame.SetValue(null, -1);
        Vector3 settle = root;
        settle.x = Mathf.Clamp(root.x, 2f, Mathf.Max(2f, target.Size.x - 2f));
        settle.z = Mathf.Clamp(root.z, 2f, Mathf.Max(2f, target.Size.z - 2f));
        float duration = .3f * CameraDriver.FullDurationPanDistance / Mathf.Max(1f, (settle - root).magnitude);
        Find.CameraDriver.PanToMapLocAndSize(settle, zoom, duration);
        Find.Selector.Select(pawn, playSound: false);
    }

    private static bool HandleMapClicks(Selector __instance)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.button != 1 ||
            Find.CurrentMap is not { } map || GameComponent_MapManager.Instance is not { } manager) return true;
        var edges = manager.GetSeamlessEdges(map);
        if (edges.Count == 0) return true;
        IntVec3 click = UI.MouseCell();
        for (int i = 0; i < edges.Count; i++)
        {
            if (!edges[i].TryResolve(click, out _, out _)) continue;
            bool handled = false;
            foreach (Pawn pawn in __instance.SelectedPawns)
            {
                if (!pawn.Drafted || !pawn.IsColonistPlayerControlled || pawn.Map != map ||
                    !(bool)FloatMenuMakerMap.ShouldGenerateFloatMenuForPawn(pawn)) continue;
                handled = true;
                if (!manager.TryOrderSeamlessCrossing(pawn, click))
                    Messages.Message("CannotGoNoPath".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
            }
            if (handled) Event.current.Use();
            return !handled;
        }
        return true;
    }

    private static void BeforeCull(DynamicDrawManager __instance)
    {
        if (arrivals.Count == 0) return;
        for (int i = arrivals.Count - 1; i >= 0; i--)
        {
            var (pawn, map) = arrivals[i];
            if (pawn.Map != map || map.Disposed || map.dynamicDrawManager != __instance)
            {
                arrivals.RemoveAt(i);
                continue;
            }
            Vector3 draw = pawn.DrawPos;
            if (draw.ToIntVec3().InBounds(map))
            {
                arrivals.RemoveAt(i);
                continue;
            }
            PawnTweener tweener = pawn.Drawer.tweener;
            Vector3 position = tweener.TweenedPos;
            restore.Add((tweener, position));
            position.x += Mathf.Clamp(draw.x, .01f, map.Size.x - .01f) - draw.x;
            position.z += Mathf.Clamp(draw.z, .01f, map.Size.z - .01f) - draw.z;
            tweenedPosition(tweener) = position;
        }
    }

    private static void AfterCull()
    {
        if (restore.Count == 0) return;
        for (int i = restore.Count - 1; i >= 0; i--)
            tweenedPosition(restore[i].Tweener) = restore[i].Position;
        restore.Clear();
    }

    private static readonly List<(Pawn Pawn, Map Map)> arrivals = new();
    private static readonly List<(PawnTweener Tweener, Vector3 Position)> restore = new();
    private static readonly AccessTools.FieldRef<PawnTweener, Vector3> tweenedPosition =
        AccessTools.FieldRefAccess<PawnTweener, Vector3>("tweenedPos");
    private static readonly System.Reflection.FieldInfo viewFrame =
        AccessTools.DeclaredField(typeof(CameraDriver), "lastViewRectGetFrame") ?? throw new MissingFieldException("CameraDriver.lastViewRectGetFrame");
    private static bool installed;
}
