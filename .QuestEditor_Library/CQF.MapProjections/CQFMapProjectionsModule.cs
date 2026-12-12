using HarmonyLib;
using Verse;

namespace QuestEditor_Library;

public sealed class CQFMapProjectionsModule : ICQFModule, ICQFMapLifetimeCollector
{
    internal static bool InteractionInstalled => interactionInstalled;

    public void Initialize()
    {
        try
        {
            harmony.CreateClassProcessor(typeof(Patch_CQFProjectionSave)).Patch();
            harmony.CreateClassProcessor(typeof(Patch_CQFProjectionCurrentMap)).Patch();
            harmony.CreateClassProcessor(typeof(Patch_CQFProjectionCamera)).Patch();
            CQFModuleLoader.RegisterMapLifetimeModule(this);
        }
        catch
        {
            harmony.UnpatchAll(harmony.Id);
            throw;
        }
    }

    public bool KeepsMapActive(Game game, Map map) => MapComponent_CQFMapProjections.KeepsActive(game, map);

    public void CollectActiveMaps(Game game, HashSet<Map> maps) => MapComponent_CQFMapProjections.CollectActiveSources(game, maps);

    public void BeforeMapsDisposed(Game game)
    {
        if (game.components != null) game.GetComponent<GameComponent_CQFProjectionUI>()?.Dispose();
    }

    internal static void EnsureRendering()
    {
        if (!renderingInstalled) Install(Rendering, ref renderingInstalled);
    }

    internal static void EnsureInteraction()
    {
        if (interactionInstalled) return;
        EnsureRendering();
        Install(Interaction, ref interactionInstalled);
    }

    private static void Install(string category, ref bool installed)
    {
        lock (installLock)
        {
            if (installed) return;
            var assembly = typeof(CQFMapProjectionsModule).Assembly;
            try
            {
                harmony.PatchCategory(assembly, category);
                installed = true;
            }
            catch
            {
                harmony.UnpatchCategory(assembly, category);
                throw;
            }
        }
    }

    internal const string Rendering = "CQF.ProjectionRendering";
    internal const string Interaction = "CQF.ProjectionInteraction";
    private static readonly Harmony harmony = new("CQF.MapProjections");
    private static readonly object installLock = new();
    private static bool renderingInstalled;
    private static bool interactionInstalled;
}
