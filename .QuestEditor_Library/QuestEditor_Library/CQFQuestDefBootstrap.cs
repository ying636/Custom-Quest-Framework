using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using RimWorld;
using RimWorld.QuestGen;
using Verse;
using Verse.AI;

namespace QuestEditor_Library
{
    [StaticConstructorOnStartup]
    public static class CQFQuestDefBootstrap
    {
        static CQFQuestDefBootstrap()
        {
            try
            {
                LoadAll();
            }
            catch (System.Exception e)
            {
                Log.Error("CQF quest bootstrap load error: " + e);
            }
        }

        public static void HotLoadDialogTreeDef(DialogTreeDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadDefinition(Def definition)
        {
            System.Type type = definition.GetType();
            if (type.Assembly != typeof(DialogTreeDef).Assembly && type != typeof(DutyDef) && type != typeof(QuestScriptDef))
                throw new System.InvalidOperationException("CQF_AI_UnknownType: " + type.FullName);
            if (definition.modContentPack == null)
                definition.modContentPack = LoadedModManager.RunningModsListForReading.FirstOrDefault(content => content.assemblies.loadedAssemblies.Contains(typeof(DialogTreeDef).Assembly));
            typeof(CQFQuestDefBootstrap).GetMethod(nameof(ReplaceDef), BindingFlags.Static | BindingFlags.NonPublic)
                .MakeGenericMethod(type).Invoke(null, new object[] { definition, definition });
            if (definition is QuestBookDef book) GameComponent_QuestBook.Instance?.RefreshDefinition(book);
        }

        public static void HotLoadDialogManagerDef(DialogManagerDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadMainMapDef(MainMapDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadComplexPawnDef(ComplexPawnDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadDutyMapDef(DutyMapDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadDutyDef(DutyDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
        }

        public static void HotLoadQuestBookDef(QuestBookDef currentDef)
        {
            ReplaceDef(currentDef, currentDef);
            GameComponent_QuestBook.Instance?.RefreshDefinition(currentDef);
        }

        private static void LoadAll()
        {
            string questPath = CQFContentPaths.Quests;
            if (questPath.NullOrEmpty())
            {
                return;
            }
            LoadDefs(Path.Combine(questPath, "Data"), "//QuestEditor_Library.ConditionDataDef", DefDatabase<ConditionDataDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<ConditionDataDef>(node, false), def => DefDatabase<ConditionDataDef>.Add(def));
            LoadDefs(questPath, "//QuestScriptDef", DefDatabase<QuestScriptDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<QuestScriptDef>(node, false), def => DefDatabase<QuestScriptDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Group"), "//QuestEditor_Library.GroupDataDef", DefDatabase<GroupDataDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<GroupDataDef>(node, false), def => DefDatabase<GroupDataDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Organization"), "//QuestEditor_Library.MetaLordEventDef", DefDatabase<MetaLordEventDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<MetaLordEventDef>(node, false), def => DefDatabase<MetaLordEventDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Map"), "//QuestEditor_Library.CustomMapDataDef", DefDatabase<CustomMapDataDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<CustomMapDataDef>(node, false), def => DefDatabase<CustomMapDataDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Map"), "//QuestEditor_Library.MainMapDef", DefDatabase<MainMapDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<MainMapDef>(node, false), def => DefDatabase<MainMapDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "DialogTree"), "//QuestEditor_Library.DialogTreeDef", DefDatabase<DialogTreeDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<DialogTreeDef>(node, false), def => DefDatabase<DialogTreeDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "DialogTree"), "//QuestEditor_Library.DialogManagerDef", DefDatabase<DialogManagerDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<DialogManagerDef>(node, false), def => DefDatabase<DialogManagerDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Pawn"), "//QuestEditor_Library.ComplexPawnDef", DefDatabase<ComplexPawnDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<ComplexPawnDef>(node, false), def => DefDatabase<ComplexPawnDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Duty"), "//DutyDef", DefDatabase<DutyDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<DutyDef>(node, false), def => DefDatabase<DutyDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Duty"), "//QuestEditor_Library.DutyMapDef", DefDatabase<DutyMapDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<DutyMapDef>(node, false), def => DefDatabase<DutyMapDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "QuestBook"), "//QuestEditor_Library.QuestBookDef", DefDatabase<QuestBookDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<QuestBookDef>(node, false), def => DefDatabase<QuestBookDef>.Add(def));
            LoadDefs(Path.Combine(questPath, "Cinematics"), "//QuestEditor_Library.CQFCinematicDef", DefDatabase<CQFCinematicDef>.AllDefsListForReading, node => DirectXmlToObject.ObjectFromXml<CQFCinematicDef>(node, false), def => DefDatabase<CQFCinematicDef>.Add(def));
            foreach (System.Type type in typeof(DialogTreeDef).Assembly.GetTypes().Where(type => !type.IsAbstract && typeof(Def).IsAssignableFrom(type)))
                typeof(CQFQuestDefBootstrap).GetMethod(nameof(LoadAdditionalDefs), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(type).Invoke(null, null);
            try
            {
                DirectXmlCrossRefLoader.ResolveAllWantedCrossReferences(FailMode.LogErrors);
            }
            catch (System.Exception exception)
            {
                Log.Error($"CQF_QuestCrossReferenceLoadError: path={questPath}, exception={exception}");
            }
            foreach (LoadedDefInfo loadedDef in CQFQuestDefBootstrap.loadedDefs)
            {
                ValidateDef(loadedDef);
            }
        }

        private static void LoadAdditionalDefs<T>() where T : Def
        {
            LoadDefs(Path.Combine(CQFContentPaths.Quests, "AI"), "//" + typeof(T).FullName, DefDatabase<T>.AllDefsListForReading,
                node => DirectXmlToObject.ObjectFromXml<T>(node, false), def => DefDatabase<T>.Add(def));
        }

        private static void LoadDefs<T>(string path, string xpath, List<T> loadedDefs, System.Func<XmlNode, T> loadAction, System.Action<T> addAction) where T : Def
        {
            if (!Directory.Exists(path))
            {
                return;
            }
            FileInfo[] files;
            try
            {
                files = new DirectoryInfo(path).GetFiles("*.xml");
            }
            catch (System.Exception exception)
            {
                Log.Error($"CQF_QuestDirectoryLoadError: path={path}, type={typeof(T).Name}, exception={exception}");
                return;
            }
            foreach (FileInfo file in files)
            {
                if (string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(file.Name)))
                {
                    Log.Warning($"CQF_QuestUnnamedFileSkipped: path={file.FullName}, type={typeof(T).Name}");
                    continue;
                }
                XmlDocument xml = new XmlDocument();
                try
                {
                    xml.Load(file.FullName);
                }
                catch (System.Exception exception)
                {
                    Log.Error($"CQF_QuestFileLoadError: path={file.FullName}, type={typeof(T).Name}, exception={exception}");
                    continue;
                }
                foreach (XmlNode xmlNode in xml.SelectNodes(xpath))
                {
                    try
                    {
                        if (typeof(T) == typeof(ConditionDataDef))
                        {
                            string textPath = Path.Combine(file.DirectoryName, Path.GetFileNameWithoutExtension(file.Name) + "_Text.xml");
                            if (File.Exists(textPath))
                            {
                                XmlDocument translations = new XmlDocument();
                                translations.Load(textPath);
                                foreach (XmlNode reason in xmlNode.SelectNodes(".//failReason"))
                                {
                                    string key = reason.InnerText;
                                    if (key.StartsWith("CQF_ConditionDataDef_", System.StringComparison.Ordinal) && !key.CanTranslate()
                                        && translations.DocumentElement?[key] is XmlElement entry)
                                        reason.InnerText = entry.InnerText;
                                }
                            }
                        }
                        T def = loadAction(xmlNode);
                        if (def == null || string.IsNullOrWhiteSpace(def.defName))
                        {
                            Log.Error($"CQF_QuestDefLoadError: path={file.FullName}, type={typeof(T).Name}, node={xmlNode.OuterXml}");
                            continue;
                        }
                        if (loadedDefs.Any(d => d.defName == def.defName))
                        {
                            continue;
                        }
                        addAction(def);
                        CQFQuestDefBootstrap.loadedDefs.Add(new LoadedDefInfo(def, file.FullName));
                    }
                    catch (System.Exception exception)
                    {
                        Log.Error($"CQF_QuestDefLoadError: path={file.FullName}, type={typeof(T).Name}, defName={xmlNode["defName"]?.InnerText}, exception={exception}");
                    }
                }
            }
        }

        private static void ReplaceDef<T>(T def, T currentDef) where T : Def
        {
            if (currentDef != null && DefDatabase<T>.AllDefsListForReading.Contains(currentDef))
            {
                RemoveDef(currentDef);
            }
            T existingDef = DefDatabase<T>.GetNamedSilentFail(def.defName);
            if (existingDef != null)
            {
                RemoveDef(existingDef);
            }
            DefDatabase<T>.Add(def);
            ValidateDef(new LoadedDefInfo(def, "hot load"));
        }

        private static void RemoveDef<T>(T def) where T : Def
        {
            CQFQuestDefBootstrap.removeMethodCache.TryGetValue(typeof(T), out MethodInfo removeMethod);
            if (removeMethod == null)
            {
                removeMethod = typeof(DefDatabase<>).MakeGenericType(typeof(T)).GetMethod("Remove", BindingFlags.NonPublic | BindingFlags.Static);
                CQFQuestDefBootstrap.removeMethodCache[typeof(T)] = removeMethod;
            }
            removeMethod?.Invoke(null, [def]);
        }

        private static void ValidateDef(LoadedDefInfo loadedDef)
        {
            try
            {
                foreach (string error in loadedDef.def.ConfigErrors())
                {
                    Log.Error($"CQF loaded def config error in {loadedDef.source}: {loadedDef.def.GetType().Name} '{loadedDef.def.defName}': {error}");
                }
            }
            catch (System.Exception exception)
            {
                Log.Error($"CQF_QuestDefValidationError: path={loadedDef.source}, type={loadedDef.def.GetType().Name}, defName={loadedDef.def.defName}, exception={exception}");
            }
        }

        private readonly struct LoadedDefInfo
        {
            public LoadedDefInfo(Def def, string source)
            {
                this.def = def;
                this.source = source;
            }

            public readonly Def def;
            public readonly string source;
        }

        private static readonly List<LoadedDefInfo> loadedDefs = new List<LoadedDefInfo>();
        private static readonly Dictionary<System.Type, MethodInfo> removeMethodCache = new Dictionary<System.Type, MethodInfo>();
    }
}
