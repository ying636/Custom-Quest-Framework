using Verse;
using Verse.AI;

namespace QuestEditor_Library;

public sealed class JobDriver_CQFSeamlessCross : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
        Toil cross = ToilMaker.MakeToil();
        cross.defaultCompleteMode = ToilCompleteMode.Never;
        cross.tickAction = () =>
        {
            if (GameComponent_MapManager.Instance?.Seamless is CQFSeamlessRuntime runtime)
                runtime.QueueSeamlessCrossing(pawn, job, job.targetA.Cell, job.targetB.Cell);
            else
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        yield return cross;
    }
}
