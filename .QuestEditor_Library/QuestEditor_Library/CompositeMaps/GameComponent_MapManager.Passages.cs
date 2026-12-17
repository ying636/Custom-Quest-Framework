using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed partial class GameComponent_MapManager
{
    internal void TravelPassage(Pawn pawn, CQFAction_MapPassage passage)
    {
        if (disposed || crossMap.HasPawnOrder(pawn)) return;
        Map source = pawn.Map;
        TargetInfo origin = new(pawn.Position, source);
        Dictionary<string, TargetInfo> targets = new()
        {
            ["Trigger"] = pawn, ["Position"] = origin, ["Map"] = origin, ["Source"] = origin
        };
        Quest quest = GameTools.GetQuestFromMap(source);
        foreach (DialogCondition condition in passage.conditions)
        {
            if (condition.Satisfied(targets, out string reason, quest)) continue;
            if (!reason.NullOrEmpty()) Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        (Map? target, IntVec3 preferred) = passage.ResolveDestination(pawn);
        if (target == null || target == source || !IsRegisteredGameMap(target))
        {
            Messages.Message("CQF_Composite_DestinationUnavailable".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }

        Activate(target);
        IntVec3 cell;
        if (!string.IsNullOrWhiteSpace(passage.arrivalRegion))
        {
            var region = MapComponent_CustomMapData.GetComp(target).Regions.Select(passage.arrivalRegion, Array.Empty<string>()).Single();
            cell = region.cells.FirstOrDefault(c => ValidArrival(target, c) && c.GetFirstPawn(target) == null, IntVec3.Invalid);
        }
        else if (!preferred.InBounds(target) || !TryCrossMapArrival(target, pawn, preferred, out cell))
            cell = IntVec3.Invalid;
        if (!cell.IsValid)
        {
            Messages.Message("CQF_Composite_ArrivalBlocked".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }

        pawn.jobs.StopAll();
        TransferCompositePawn(pawn, target, cell, pawn.Rotation);
        if (cell.Fogged(target)) FloodFillerFog.FloodUnfog(cell, target);
        if (passage.focus && game.CurrentMap == source)
        {
            game.CurrentMap = target;
            Find.CameraDriver.JumpToCurrentMapLoc(cell);
        }
        passage.OnArrived(pawn, source);
        targets["Map"] = targets["Position"] = new TargetInfo(cell, target);
        foreach (CQFAction action in passage.actions) action.Work(targets, quest);
    }
}
