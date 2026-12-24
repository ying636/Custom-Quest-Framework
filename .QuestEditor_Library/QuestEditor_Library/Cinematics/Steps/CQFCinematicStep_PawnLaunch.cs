using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFCinematicStep_PawnLaunch : CQFCinematicStep
{
    public CQFCinematicStep_PawnLaunch()
    {
        clock = CQFCinematicClock.GameTime;
    }

    public override bool PreviewSafe => false;
    public override IEnumerable<string> Channels => new[] { "Pawn:" + pawnKey };

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (string.IsNullOrWhiteSpace(pawnKey) || string.IsNullOrWhiteSpace(targetKey))
            yield return "CQFCinematicStep_PawnLaunch requires pawn and destination target keys.";
        if (!IsFlyer(flyingDef))
            yield return "CQFCinematicStep_PawnLaunch requires a pawn flyer definition.";
        if (float.IsNaN(timeout) || float.IsInfinity(timeout) || timeout <= 0f)
            yield return "CQFCinematicStep_PawnLaunch requires a positive finite timeout.";
    }

    public static bool IsFlyer(ThingDef? def) => def?.pawnFlyer != null && def.thingClass != null
        && def.pawnFlyer.flightSpeed > 0f && !float.IsInfinity(def.pawnFlyer.flightSpeed)
        && def.pawnFlyer.flightDurationMin >= 0f && !float.IsInfinity(def.pawnFlyer.flightDurationMin)
        && !def.thingClass.IsAbstract && typeof(PawnFlyer).IsAssignableFrom(def.thingClass);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref pawnKey, "pawnKey", "Trigger");
        Scribe_Values.Look(ref targetKey, "targetKey", "Position");
        Scribe_Defs.Look(ref flyingDef, "flyingDef");
        Scribe_Defs.Look(ref flightEffecterDef, "flightEffecterDef");
        Scribe_Defs.Look(ref landingSound, "landingSound");
        Scribe_Values.Look(ref flyWithCarriedThing, "flyWithCarriedThing");
        Scribe_Values.Look(ref timeout, "timeout", 60f);
    }

    protected override void OnEnter(CQFCinematicContext context, CQFCinematicStepState state)
    {
        if (!IsFlyer(flyingDef)) throw new InvalidOperationException("CQF cinematic launch requires a valid pawn flyer.");
        state.pawn = context.ResolveTarget(pawnKey).Thing as Pawn;
        Pawn pawn = state.pawn ?? throw new InvalidOperationException("CQF cinematic launch pawn is missing: " + pawnKey);
        TargetInfo destination = context.ResolveTarget(targetKey);
        if (!pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map != context.Map
            || destination.Map != context.Map || !destination.Cell.InBounds(context.Map))
            throw new InvalidOperationException("CQF cinematic pawn cannot be launched to the requested destination: " + pawnKey);
        if (!JumpUtility.ValidJumpTarget(pawn, context.Map, destination.Cell))
            throw new InvalidOperationException("CQF cinematic launch destination is not a valid landing cell: " + targetKey);
        IntVec3 launchCell = pawn.Position;
        state.vector = destination.Cell.ToVector3();
        PawnFlyer flyer = PawnFlyer.MakeFlyer(flyingDef, pawn, destination.Cell, flightEffecterDef, landingSound, flyWithCarriedThing);
        GenSpawn.Spawn(flyer, launchCell, context.Map);
        state.intValue = flyer.thingIDNumber;
    }

    protected override bool OnUpdate(CQFCinematicContext context, CQFCinematicStepState state, float realSeconds, int gameTicks)
    {
        Pawn pawn = state.pawn ?? throw new InvalidOperationException("CQF cinematic launched pawn was lost: " + pawnKey);
        if (pawn.Dead) throw new InvalidOperationException("CQF cinematic launched pawn died before landing: " + pawnKey);
        if (pawn.Spawned)
        {
            if (pawn.Map != context.Map) throw new InvalidOperationException("CQF cinematic launched pawn landed on another map: " + pawnKey);
            if (pawn.Position.DistanceToSquared(state.vector.ToIntVec3()) > 16)
                throw new InvalidOperationException("CQF cinematic launched pawn landed outside the destination area: " + pawnKey);
            return true;
        }
        if (pawn.ParentHolder is not PawnFlyer flyer || flyer.thingIDNumber != state.intValue
            || flyer.FlyingPawn != pawn || !flyer.Spawned || flyer.Map != context.Map)
            throw new InvalidOperationException("CQF cinematic pawn flight was interrupted: " + pawnKey);
        if (state.elapsed >= timeout) throw new TimeoutException("CQF cinematic pawn launch timed out: " + pawnKey);
        return false;
    }

    public string pawnKey = "Trigger";
    public string targetKey = "Position";
    public ThingDef flyingDef = ThingDefOf.PawnFlyer_Stun;
    public EffecterDef? flightEffecterDef;
    public SoundDef? landingSound;
    public bool flyWithCarriedThing;
    public float timeout = 60f;
}
