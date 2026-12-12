using RimWorld;
using Verse;

namespace QuestEditor_Library;

public sealed class MapComponent_CQFEcology : MapComponent
{
    public MapComponent_CQFEcology(Map map) : base(map)
    {
    }

    public BiomeDef? Biome { get => biome; set => biome = value; }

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

    public override void ExposeData()
    {
        base.ExposeData(); Scribe_Defs.Look(ref biome, "CQF_EcologyBiome");
    }

    private BiomeDef? biome;
#if RIMWORLD_1_7
    private System.Collections.ObjectModel.ReadOnlyCollection<BiomeDef>? biomes;
#endif
}
