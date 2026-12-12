using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed class MapComponent_CQFEcology : MapComponent
{
    public MapComponent_CQFEcology(Map map) : base(map)
    {
    }

    public BiomeDef? Biome
    {
        get => biome;
        set
        {
            biome = value;
            if (value != null) overridesUsed = true;
        }
    }

#if RIMWORLD_1_7
    internal System.Collections.ObjectModel.ReadOnlyCollection<BiomeDef>? Biomes
    {
        get
        {
            if (biome is not { } active) return null;
            if (biomes == null || biomes[0] != active) biomes = Array.AsReadOnly(new[] { active });
            return biomes;
        }
    }
#endif

    internal static MapComponent_CQFEcology? GetComp(Map map)
    {
        if (!overridesUsed) return null;
        List<MapComponent> components = map.components;
        int index = lastIndex;
        if ((uint)index < (uint)components.Count && components[index] is MapComponent_CQFEcology cached)
            return cached;
        for (int i = 0; i < components.Count; i++)
        {
            if (components[i] is not MapComponent_CQFEcology ecology) continue;
            lastIndex = i;
            return ecology;
        }
        return null;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref biome, "CQF_EcologyBiome");
        if (biome != null && Scribe.mode == LoadSaveMode.LoadingVars) overridesUsed = true;
    }

    private static volatile bool overridesUsed;
    private static int lastIndex;
    private BiomeDef? biome;
#if RIMWORLD_1_7
    private System.Collections.ObjectModel.ReadOnlyCollection<BiomeDef>? biomes;
#endif
}
