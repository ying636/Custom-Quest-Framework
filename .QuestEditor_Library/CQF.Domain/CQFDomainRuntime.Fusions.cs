using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed partial class CQFDomainRuntime
{
    public bool CanBeginOpening(Pawn pawn) => CanBeginOpening(pawn, 12f);

    public bool CanBeginOpening(Pawn pawn, float openingRadius)
        => CanBeginOpening(pawn, openingRadius, out _);

    public bool CanBeginOpening(Pawn pawn, float openingRadius, out string reasonKey)
    {
        reasonKey = string.Empty;
        if (transition == null) return true;
        DomainOpening? owner = transition.OpeningOwner;
        if (owner is DomainOpening_Fusion || owner?.Fusion != null) reasonKey = "CQF_DomainTransitionInProgress";
        else if (transition.IsReturning) reasonKey = "CQF_DomainReturnInProgress";
        else if (owner?.SupportsFusion != true || !owner.Active) reasonKey = "CQF_DomainTransitionInProgress";
        else if (owner.Caster == pawn) reasonKey = "CQF_DomainAlreadyOpening";
        else if (owner.Map != pawn.Map) reasonKey = "CQF_DomainTransitionOtherMap";
        else if (pawn.Map.GetComponent<MapComponent_Domain>().HasActiveDomain) reasonKey = "CQF_DomainTransitionInProgress";
        if (reasonKey.Length != 0) return false;
        float radius = owner!.Radius + openingRadius;
        if (owner.Position.DistanceToSquared(pawn.Position) <= radius * radius) return true;
        reasonKey = "CQF_DomainOpeningOutOfRange";
        return false;
    }

    public bool IsOpeningCaster(Pawn pawn)
        => activeOpenings.Any(opening => opening.Active && opening.Caster == pawn)
            || pawn.stances.curStance is Stance_Warmup
                && pawn.CurJob?.ability?.def.comps?.Any(properties => properties is AbilityCompProperties_DomainProtection) == true;

    internal int? FindOpeningStunEnd(Pawn pawn, DomainOpening except)
    {
        int? original = null;
        foreach (DomainOpening opening in activeOpenings)
            if (opening != except && opening.OriginalStunEnd(pawn) is int value)
                original = original == null ? value : Math.Min(original.Value, value);
        return original;
    }

    internal bool HasPendingCounter(DomainOpening owner)
    {
        if (owner.Fusion?.Active != true && owner.SupportsFusion && !owner.Map.GetComponent<MapComponent_Domain>().HasActiveDomain)
            foreach (DomainOpening other in activeOpenings)
            {
                if (other == owner || !other.Active || !other.SupportsFusion || other.Map != owner.Map || other.Caster == owner.Caster || other.Fusion != null) continue;
                float contactRadius = owner.Radius + other.Radius;
                if (other.Position.DistanceToSquared(owner.Position) <= contactRadius * contactRadius) return true;
            }
        foreach (Pawn pawn in owner.Map.mapPawns.AllPawnsSpawned)
        {
            if (pawn == owner.Caster || pawn.Dead || activeOpenings.Any(opening => opening.Active && opening.Caster == pawn)) continue;
            AbilityDef? ability = pawn.CurJob?.ability?.def;
            if (ability == null || pawn.stances.curStance is not Stance_Warmup) continue;
            DomainDef? definition = DefDatabase<DomainDef>.AllDefsListForReading.FirstOrDefault(domain => domain.openingAbility == ability);
            if (definition == null) continue;
            float radius = owner.Radius + definition.OpeningRadius;
            if (pawn.Position.DistanceToSquared(owner.Position) <= radius * radius) return true;
        }
        return false;
    }

    internal void RegisterOpening(DomainOpening opening)
    {
        activeOpenings.Add(opening);
        fusionCheckRequested = true;
    }

    internal void UnregisterOpening(DomainOpening opening)
    {
        activeOpenings.Remove(opening);
        openings.Remove(opening);
        fusionCheckRequested = true;
    }

    internal bool HasPreparedFusion(DomainOpening_Fusion fusion)
        => HasTerrainTemplate(fusion.FirstDefinition) && fusion.Members.All(opening => HasTerrainTemplate(opening.Definition))
            && (fusion.ExistingAnchor?.Domain is { } existing
                ? HasAvailableBattlefield(existing.Battlefield, fusion.Second.Definition, fusion.Second.Caster!)
                : HasSizedBattlefield(FusionBattlefieldSize(fusion)));

    internal void PrepareFusion(DomainOpening_Fusion fusion)
    {
        if (!fusion.Active) return;
        GetTerrainTemplate(fusion.FirstDefinition, fusion.Map);
        foreach (DomainOpening opening in fusion.Members) GetTerrainTemplate(opening.Definition, fusion.Map);
        if (fusion.ExistingAnchor?.Domain is { } existing)
            PrepareBattlefield(existing.Battlefield, fusion.Second.Definition, fusion.Second.Caster!);
        else PrepareSizedBattlefield(FusionBattlefieldSize(fusion), fusion.FirstDefinition, fusion.Map);
    }

    internal void EnterFusion(DomainOpening_Fusion fusion)
    {
        if (fusion.ExistingAnchor != null)
        {
            DomainOpening opening = fusion.Second;
            opening.ReleaseForFusion();
            MapComponent_Domain existing = fusion.ExistingAnchor.Domain
                ?? throw new InvalidOperationException("[CQF] The challenged domain no longer exists.");
            MapComponent_Domain side = EnterBattlefield(existing, opening.Definition, opening.Caster!, opening.CaptureEntrants(), true);
            transition?.BindContest(side.Battlefield, side);
            return;
        }
        DomainOpening[] members = fusion.Members.ToArray();
        if (members.Any(opening => !opening.Active || opening.Caster?.Spawned != true))
            throw new InvalidOperationException("[CQF] Fused domain casters could not be released on the source map.");
        Map source = fusion.Map;
        HashSet<Pawn> casters = members.Select(opening => opening.Caster!).ToHashSet();
        Dictionary<Pawn, DomainOpening> targets = new();
        foreach (DomainOpening opening in members)
        {
            opening.ReleaseForFusion();
            foreach (Pawn pawn in opening.CaptureEntrants())
                if (!casters.Contains(pawn) && (!targets.TryGetValue(pawn, out DomainOpening? previous)
                    || pawn.Position.DistanceToSquared(opening.Position) < pawn.Position.DistanceToSquared(previous.Position)))
                    targets[pawn] = opening;
        }
        MapComponent_Domain? primary = null;
        try
        {
            primary = AcquireBattlefield(FusionBattlefieldSize(fusion), fusion.FirstDefinition, source).GetComponent<MapComponent_Domain>();
            GetTerrainTemplate(fusion.FirstDefinition, source).Restore(primary.map);
            primary.Enter(fusion.First.Caster!, targets.Where(pair => pair.Value == fusion.First).Select(pair => pair.Key));
            foreach (DomainOpening opening in members.Skip(1))
                primary.EnterChallenger(opening.Definition, opening.Caster!, targets.Where(pair => pair.Value == opening).Select(pair => pair.Key),
                    GetMapTemplate(opening.Definition, source), true);
            transition?.Bind(primary);
        }
        catch
        {
            if (primary != null)
                foreach (MapComponent_Domain side in primary.Instances.Where(side => side.Active))
                    side.RequestReturn("fused domain entry failed");
            throw;
        }
    }

    private IntVec3 FusionBattlefieldSize(DomainOpening_Fusion fusion)
    {
        if (!fusion.IsMultilateral) return BattlefieldSize(fusion.FirstDefinition, fusion.Second.Definition);
        DomainOpening[] members = fusion.Members.ToArray();
        IntVec3 origin = fusion.First.Caster!.Position;
        return BattlefieldSize(members.Select(opening => opening.Definition).ToArray(), new IntVec3(
            members.Max(opening => 2 * Math.Abs(opening.Caster!.Position.x - origin.x) + opening.Definition.size.x),
            1,
            members.Max(opening => 2 * Math.Abs(opening.Caster!.Position.z - origin.z) + opening.Definition.size.z)));
    }

    private void ProcessOpeningFusions()
    {
        if (!fusionCheckRequested) return;
#if RIMWORLD_1_7
        if (transition != null && transition.OpeningOwner?.SupportsFusion != true) return;
        fusionCheckRequested = false;
        RemoveMissingDomainMaps();
        DomainOpening[] candidates = activeOpenings.Where(opening => opening != null && opening.Spawned && opening.Map != null
            && opening.SupportsFusion && opening.Active && opening.Fusion == null
            && !opening.Map.GetComponent<MapComponent_Domain>().HasActiveDomain).ToArray();
        if (transition == null)
            foreach (DomainOpening_Fusion fusion in activeOpenings.OfType<DomainOpening_Fusion>().Where(fusion => fusion.Active
                && fusion.ExistingAnchor == null))
                AddOverlappingOpenings(fusion, candidates);
        for (int firstIndex = 0; firstIndex < candidates.Length; firstIndex++)
            for (int secondIndex = firstIndex + 1; secondIndex < candidates.Length; secondIndex++)
            {
                DomainOpening first = candidates[firstIndex];
                DomainOpening second = candidates[secondIndex];
                if (first.Fusion != null || second.Fusion != null || !OpeningsOverlap(first, second)) continue;
                if (transition != null)
                {
                    if (transition.OpeningOwner != first && transition.OpeningOwner != second) continue;
                    transition.DetachOpening();
                    SetTransition(null);
                }
                openings.Remove(first);
                openings.Remove(second);
                AddOverlappingOpenings(DomainOpening_Fusion.Create(first, second), candidates);
                return;
            }
        foreach (DomainOpening opening in candidates.Where(opening => opening.Fusion == null))
            foreach (Map realm in game.Maps)
            {
                if (realm.Disposed || !domainMaps.Contains(realm)) continue;
                MapComponent_Domain? existing = realm.GetComponent<MapComponent_Domain>();
                if (existing == null)
                {
                    Log.Error("[CQF] " + nameof(ProcessOpeningFusions) + ": " + nameof(MapComponent_Domain) + "=null, map=" + realm.uniqueID);
                    continue;
                }
                if (!existing.CanAcceptChallenger) continue;
                Building_Domain? anchor = existing.Instances.Where(side => side.Active).Select(side => side.Anchor)
                    .FirstOrDefault(candidate => candidate?.Spawned == true && candidate.Map == opening.Map && candidate.OpeningFusion == null
                        && candidate.Position.DistanceToSquared(opening.Position) <= (opening.Radius + candidate.Domain!.Definition.OpeningRadius)
                            * (opening.Radius + candidate.Domain.Definition.OpeningRadius));
                if (anchor == null) continue;
                if (transition != null)
                {
                    if (transition.OpeningOwner != opening) continue;
                    transition.DetachOpening();
                    SetTransition(null);
                }
                openings.Remove(opening);
                DomainOpening_Fusion.Create(anchor, opening);
                return;
            }
#else
        fusionCheckRequested = false;
#endif
    }

    private void AddOverlappingOpenings(DomainOpening_Fusion fusion, IReadOnlyList<DomainOpening> candidates)
    {
        int count = fusion.Members.Count();
        while (count < MapComponent_Domain.MaximumDomains)
        {
            DomainOpening? opening = candidates.FirstOrDefault(candidate => candidate.Fusion == null
                && fusion.Members.All(member => member.Caster != candidate.Caster)
                && fusion.Members.Any(member => OpeningsOverlap(member, candidate)));
            if (opening == null) return;
            openings.Remove(opening);
            openings.Remove(fusion);
            fusion.AddOpening(opening);
            count++;
        }
    }

    private static bool OpeningsOverlap(DomainOpening first, DomainOpening second)
    {
        if (first.Map != second.Map || first.Caster == second.Caster) return false;
        float radius = first.Radius + second.Radius;
        return first.Position.DistanceToSquared(second.Position) <= radius * radius;
    }

    private readonly HashSet<DomainOpening> activeOpenings = new();
    private bool fusionCheckRequested;
}
