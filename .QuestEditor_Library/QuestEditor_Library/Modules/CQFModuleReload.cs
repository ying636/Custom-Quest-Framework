using System.Reflection;
using HarmonyLib;
using Verse;

namespace QuestEditor_Library;

[HarmonyPatch(typeof(LoadedModManager), nameof(LoadedModManager.CreateModClasses))]
internal static class CQFModuleReload
{
    internal static void Load(ModContentPack content, CustomQuestFramework_ModSetting settings)
    {
        var active = LoadedModManager.RunningModsListForReading;
        var original = active.Select(pack => (Pack: pack, Folders: pack.foldersToLoadDescendingOrder.ToArray(),
            Assemblies: pack.assemblies.loadedAssemblies.ToArray())).ToArray();
        CQFConditionalLoadFolders folders = new(content, settings);
        CQFModuleLoader.Load(content, active, settings.alwaysLoadedModules);
        CQFEditorLoader.Load(content, folders.GetFolders(nameof(CustomQuestFramework_ModSetting.enableEditor)));
        if (!CQFEditorBridge.IsLoaded) folders.Exclude(nameof(CustomQuestFramework_ModSetting.enableEditor));

        changes.Clear();
        foreach (var item in original)
        {
            var excluded = item.Folders.Except(item.Pack.foldersToLoadDescendingOrder, StringComparer.OrdinalIgnoreCase).ToArray();
            var added = item.Pack.assemblies.loadedAssemblies.Except(item.Assemblies).ToArray();
            if (excluded.Length != 0 || added.Length != 0)
                changes.Add(item.Pack.RootDir, (excluded, added));
        }
    }

    private static void Prefix()
    {
        bool changed = false;
        foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
        {
            if (!changes.TryGetValue(pack.RootDir, out var change)) continue;
            pack.foldersToLoadDescendingOrder.RemoveAll(path => change.Excluded.Contains(path, StringComparer.OrdinalIgnoreCase));
            foreach (Assembly assembly in change.Added)
            {
                if (pack.assemblies.loadedAssemblies.Contains(assembly)) continue;
                pack.assemblies.loadedAssemblies.Add(assembly);
                changed = true;
            }
        }
        if (changed) GenTypes.ClearCache();
    }

    private static readonly Dictionary<string, (string[] Excluded, Assembly[] Added)> changes = new(StringComparer.OrdinalIgnoreCase);
}
