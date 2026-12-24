using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFCinematicStep_Explosion : CQFCinematicStep
{
    public CQFCinematicStep_Explosion()
    {
        clock = CQFCinematicClock.GameTime;
    }

    public override bool PreviewSafe => false;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (string.IsNullOrWhiteSpace(targetKey)) yield return "CQFCinematicStep_Explosion requires a target key.";
        if (damageDef == null) yield return "CQFCinematicStep_Explosion requires a damage definition.";
        if (float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f || radius > 50f)
            yield return "CQFCinematicStep_Explosion requires a radius between 0 and 50.";
        if (damageAmount < 0) yield return "CQFCinematicStep_Explosion requires a nonnegative damage amount.";
        if (float.IsNaN(armorPenetration) || float.IsInfinity(armorPenetration) || armorPenetration < 0f)
            yield return "CQFCinematicStep_Explosion requires a nonnegative armor penetration.";
        if (float.IsNaN(chanceToStartFire) || float.IsInfinity(chanceToStartFire) || chanceToStartFire < 0f || chanceToStartFire > 1f)
            yield return "CQFCinematicStep_Explosion requires a fire chance between 0 and 1.";
        if (float.IsNaN(screenShakeFactor) || float.IsInfinity(screenShakeFactor) || screenShakeFactor < 0f || screenShakeFactor > 3f)
            yield return "CQFCinematicStep_Explosion requires a screen shake factor between 0 and 3.";
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref targetKey, "targetKey", "Position");
        Scribe_Values.Look(ref instigatorKey, "instigatorKey", "");
        Scribe_Defs.Look(ref damageDef, "damageDef");
        Scribe_Defs.Look(ref explosionSound, "explosionSound");
        Scribe_Values.Look(ref radius, "radius", 3f);
        Scribe_Values.Look(ref damageAmount, "damageAmount", 40);
        Scribe_Values.Look(ref armorPenetration, "armorPenetration", 0f);
        Scribe_Values.Look(ref screenShakeFactor, "screenShakeFactor", 1f);
        Scribe_Values.Look(ref damageFalloff, "damageFalloff");
        Scribe_Values.Look(ref chanceToStartFire, "chanceToStartFire");
    }

    protected override void OnEnter(CQFCinematicContext context, CQFCinematicStepState state)
    {
        TargetInfo target = context.ResolveTarget(targetKey);
        if (!target.IsValid || target.Map != context.Map || !target.Cell.InBounds(context.Map))
            throw new InvalidOperationException("CQF cinematic explosion target is missing or on another map: " + targetKey);
        Thing? instigator = null;
        if (!string.IsNullOrWhiteSpace(instigatorKey))
        {
            instigator = context.ResolveTarget(instigatorKey).Thing;
            if (instigator == null || instigator.Destroyed)
                throw new InvalidOperationException("CQF cinematic explosion instigator is missing: " + instigatorKey);
        }
        GenExplosion.DoExplosion(target.Cell, context.Map, radius, damageDef, instigator, damageAmount,
            armorPenetration, explosionSound, chanceToStartFire: chanceToStartFire,
            damageFalloff: damageFalloff, screenShakeFactor: screenShakeFactor);
    }

    protected override bool OnUpdate(CQFCinematicContext context, CQFCinematicStepState state, float realSeconds, int gameTicks)
        => state.elapsed >= duration;

    public string targetKey = "Position";
    public string instigatorKey = "";
    public DamageDef damageDef = DamageDefOf.Bomb;
    public SoundDef? explosionSound;
    public float radius = 3f;
    public int damageAmount = 40;
    public float armorPenetration;
    public float screenShakeFactor = 1f;
    public bool damageFalloff;
    public float chanceToStartFire;
}
