using Verse;

namespace QuestEditor_Library;

public sealed class CQFCinematicStep_TimeControl : CQFCinematicStep
{
    public CQFCinematicStep_TimeControl()
    {
        clock = CQFCinematicClock.RealTime;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (clock != CQFCinematicClock.RealTime) yield return "CQFCinematicStep_TimeControl must use the real-time clock.";
        if (!Enum.IsDefined(typeof(TimeSpeed), speed)) yield return "CQFCinematicStep_TimeControl requires a valid time speed.";
        if (duration <= 0f) yield return "CQFCinematicStep_TimeControl requires a positive duration.";
    }

    public override IEnumerable<string> Channels => new[] { "Time" };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref speed, "speed", TimeSpeed.Normal);
    }

    public override void Restore(CQFCinematicContext context, CQFCinematicStepState state)
    {
        if (!context.IsPreview && state.entered && !state.completed && state.flag) ApplySpeed();
    }

    protected override void OnEnter(CQFCinematicContext context, CQFCinematicStepState state)
    {
        if (context.IsPreview) return;
        state.intValue = (int)Find.TickManager.CurTimeSpeed;
        state.flag = true;
        ApplySpeed();
    }

    protected override bool OnUpdate(CQFCinematicContext context, CQFCinematicStepState state, float realSeconds, int gameTicks)
    {
        if (state.flag) ApplySpeed();
        return state.elapsed >= duration;
    }

    protected override void OnExit(CQFCinematicContext context, CQFCinematicStepState state, bool cancelled)
    {
        if (!context.Instance.IsCurrentGame || !state.flag) return;
        if (Find.TickManager.CurTimeSpeed == speed) Find.TickManager.CurTimeSpeed = (TimeSpeed)state.intValue;
        state.flag = false;
    }

    private void ApplySpeed()
    {
        if (Current.Game != null && Find.TickManager.CurTimeSpeed != speed) Find.TickManager.CurTimeSpeed = speed;
    }

    public TimeSpeed speed = TimeSpeed.Normal;
}
