using System;
using System.Collections.Generic;
using RimWorld.Planet;
using RimWorld;
using Verse;
using Verse.AI.Group;
using System.Linq;

namespace QuestEditor_Library
{
    public class GenStep_CustomMap : GenStep
    {
        public override int SeedPart => 1114561;
        public override void Generate(Map map, GenStepParams parms)
        {
            if (map.Parent is MapParent_Custom parent)
            {
                List<Thing> spawned = GenStep_CustomMap.SpawnCustomMap(map, parms, parent.mapDataDef, parent.quest,
                    false, null, false, true, false, parent.mapDataDef.destroyAllThing);
#if RIMWORLD_1_7
                if (parent is CQFCompositeMapParent composite) composite.GenerationCompleted = spawned != null;
#endif
            }
#if RIMWORLD_1_7
            else if (map.Parent is CQFCompositeSite compositeSite)
            {
                CustomMapDataDef template = compositeSite.EntryTemplate;
                compositeSite.GenerationCompleted = GenStep_CustomMap.SpawnCustomMap(map, parms, template, compositeSite.Quest,
                    false, null, false, true, false, template.destroyAllThing) != null;
            }
#endif
            else if (map.Parent is EditorMapObject editor && editor.mapDef != null)
            {
                GenStep_CustomMap.SpawnCustomMap(map, parms, editor.mapDef, null,
                    true, null, false, false, false, editor.mapDef.destroyAllThing);
            }
            else if (map.Parent is CustomSite site)
            {
                GenStep_CustomMap.SpawnCustomMap(map, parms, site.mapDef, site.quest,
                    site.dev, null,
                    false, false,
                    false, site.mapDef.destroyAllThing, site.replaceMapGeneration);
            }
        }

        public static List<Thing> SpawnCustomMap(Map map, GenStepParams parms,
            CustomMapDataDef def, Quest quest, bool load = false, IntVec3? centerP = null, bool isGenerateByCore = false
            , bool isSubMap = false, bool debug = false, bool destroyThings = false, bool replaceMap = false, Func<Thing, bool> validator = null,bool ignoreDisgenerate = false)
        {
            try
            {
                List<Thing> result = new List<Thing>();
                if (CQFLayoutExecution.Current != null) CQFLayoutExecution.ValidateTemplate(def);
                if (!map.GetComponent<MapComponent_CQFTargets>().CanRegisterDefinition(def))
                {
                    if (CQFLayoutExecution.Current != null) throw new CQFLayoutException("CQF_TargetKeyConflict: " + def.defName);
                    return result;
                }
                if (!isGenerateByCore)
                {
                    GameTools.isGeneratingMap = true;
                    GameTools.ResetTemporaryTargets();
                    def.mapPartGenerationLimit.ForEach(l => generatedLimit_Key.SetOrAdd(l.key, l.limit));
                    faction = GameTools.GetFaction(def.faction, map); 
                }
                CustomMapGenerationContext context = new CustomMapGenerationContext(quest);
                def.preCustomSteps.ForEach(s => s.Generate(map, def, context));
                quest = context.Quest;
                string questId = quest == null ? "0" : quest?.id.ToString();
                List<IntVec3> disgenerate2 = new List<IntVec3>();
                CustomMapDataDef origin = def.Origin;
                generatedCount.SetOrAdd(origin, generatedCount.ContainsKey(origin) ? generatedCount[origin] + 1 : 1);
                IntVec3 center = centerP == null ? map.Center : centerP.Value;
                if (def.size.IsValid && center != IntVec3.Zero)
                {
                    center -= new IntVec3(def.size.x / 2, 0, def.size.z / 2);
                }
                if (replaceMap || isSubMap || (load && !debug))
                {
                    center = centerP == null ? IntVec3.Zero : centerP.Value;
                }
                CQFLayoutExecution.Current?.Validate(map, def, center);
                if (def.regions.Count > 0)
                {
                    CQFMapRegionCollection regions = MapComponent_CustomMapData.GetComp(map).Regions;
                    context.RegionScope = isGenerateByCore ? regions.NextScope(def.Origin.defName) : "";
                    foreach (CQFMapRegion region in def.regions) regions.Add(region.Copy(c => c + center), context.RegionScope, map);
                }
                if (def != null && !def.disgenerate.NullOrEmpty())
                {
                    def.disgenerate.ForEach(d => disgenerate2.Add(d + center));
                }
                if (!load)
                {
                    GenStep_CustomMap.Pretreat(map, def, center, isGenerateByCore, disgenerate2, destroyThings, validator);
                }
                GenStep_CustomMap.SetRoofAndTerrain(map, def, center, ignoreDisgenerate);
                disgenerate.AddRange(disgenerate2);
                result.AddRange(GenStep_CustomMap.SpawnThings(map, parms, def, center, load));
                result.AddRange(GenStep_CustomMap.SpawnCustomThing(map, def, quest, parms, center, load));
                SetSurfaceDepths(map, def, center);
                if (!load)
                {
                    def.generationActions.ForEach(a =>
                    {
                        IntVec3 pos = a.pos + center;
                        if (pos.InBounds(map))
                        {
                            a.actions?.ForEach(acion => acion.Work(new Dictionary<string, TargetInfo>()
                            { ["Position"] = new TargetInfo(pos, map) }, quest));
                        }
                    });
                    def.lordDatas.ForEach(l =>
                    {
                        if (l.groupTemplate != null && (l.name.NullOrEmpty() || lordsWithName.ContainsKey(l.name)))
                            throw new InvalidOperationException("[CQF] Invalid or duplicate linked group name: " + l.name);
                        LordData config = l.groupTemplate == null ? l : l.ResolveGroupTemplate();
                        LordJob job = config.Data.CreateJobForGroup(map, quest, center, out Faction lordFaction);
                        Lord lord = LordMaker.MakeNewLord(lordFaction, job, map);
                        map.GetComponent<MapComponent_CustomMapData>().Lords.Add(new LordWithName() { name = l.name, lord = lord, data = l.Copy() });
                        var questLords = GameComponent_Editor.Instance.GetQuestData(quest)?.Lords;
                        if (l.groupTemplate == null || questLords?.ContainsKey(l.name) == false)
                            questLords?.SetOrAdd(l.name, lord);
                        if (!lordsWithName.ContainsKey(l.name))
                        {
                            lordsWithName.Add(l.name, lord);
                        }
                        lordsWithData.Add(lord, config);
                        lordsWithTarget.Add(lord, new Dictionary<string, TargetInfo>());
                    });
                    result.AddRange(GenStep_CustomMap.SpawnZone(map, def, quest, parms, center, load));
                    result.AddRange(GenStep_CustomMap.SpawnPawns(map, def, center, questId, quest));
                }
                else
                {
                    def.generationActions.ForEach(a =>
                   {
                       IntVec3 pos = a.pos + center; 
                       GenerationActionWorker worker = (GenerationActionWorker)GenSpawn.Spawn(QEDefOf.QE_GenerationActionWorker, pos, map);
                       a.actions.ForEach(a2 => worker.actions.Add(a2.Copy()));
                   });
                    result.AddRange(GenStep_CustomMap.SpawnZone(map, def, quest, parms, center, load));
                    GenStep_CustomMap.SpawnSpawners(map, def, center);
                }
                GenStep_CustomMap.AddPawnDataToLord(map, def, center);
                map.GetComponent<MapComponent_CustomMapData>().questTag = "Quest" + questId;
                context.Quest = quest;
#if RIMWORLD_1_7
                context.Origin = center;
#endif
                def.customSteps.ForEach(s => s.Generate(map, def, context));
                if (!isGenerateByCore)
                {
                    if (!load && def.reserveThing is ThingData data && !CQFMapGenerationState.DisgenerateByCore)
                    {
                        map.AllCells.ToList().ForEach(c =>
                        {
                            if (!disgenerate.Contains(c) && c.GetFirstBuilding(map) == null)
                            {
                                result.Add(data.Spawn(map, c, (t, b) => GetDef(t, def, b)));
                            }
                        });
                    }
                    PostGenerateMap(quest);
                    if (CQFMapGenerationState.ClearGenerationData)
                    {
                        GameTools.isGeneratingMap = false;
                        GameTools.ClearTemporaryTargets();
                        faction = null;
                        replaceData?.Clear();
                        replaceData = null;
                        disgenerate.Clear();
                        generatedCount.Clear();
                        generatedCount_Key.Clear();
                        generatedLimit_Key.Clear();
                        lordsWithName.Clear();
                        lordsWithData.Clear();
                        lordsWithTarget.Clear();

                    }
                    foreach (var item in requests)
                    {
                        item.Execute();
                    }
                    requests.Clear();
                    if (!load)
                    {
                        GenStep_CustomMap.Fog(map, def, center, isGenerateByCore, isSubMap);
                    }
                }
                
                return result;
            }
            catch(Exception e) 
            {
                bool compositeMap = false;
#if RIMWORLD_1_7
                compositeMap = map.Parent is CQFCompositeMapParent;
#endif
                if (!isGenerateByCore && def != null && (compositeMap || def.regions.Count > 0 || def.customSteps.OfType<CustomMapStep_Layout>().Any() || def.preCustomSteps.OfType<CustomMapStep_Layout>().Any()))
                {
                    GameTools.ClearTemporaryTargets(); GameTools.isGeneratingMap = false;
                    faction = null!; replaceData?.Clear(); replaceData = null!;
                    disgenerate.Clear(); generatedCount.Clear(); generatedCount_Key.Clear(); generatedLimit_Key.Clear();
                    lordsWithName.Clear(); lordsWithData.Clear(); lordsWithTarget.Clear(); requests.Clear();
                }
                if (e is CQFLayoutException) throw;
                Log.Error("Generate Custom map error:" + def?.defName + "," + e);
                if (CQFLayoutExecution.Current != null) throw;
            }

            return null;
        }

        public static List<Thing> SpawnCustomThing(Map map, CustomMapDataDef def, Quest quest
            , GenStepParams parms,IntVec3 centre,bool load = false)
        {
            List<Thing> result = new List<Thing>();
            MapComponent_CQFTargets targets = map.GetComponent<MapComponent_CQFTargets>();
            List<Action> previous = targets.BeginTargetRegistration();
            bool completed = false;
            try
            {
                foreach (CustomThingData data in def.customThings)
                {
                    if (data as CustomThingData_ZoneCore == null)
                    {
                        IntVec3 pos = data.position + centre;
                        if (!pos.InBounds(map))
                        {
                            continue;
                        }
                        Thing t = data.SpawnThing(map, quest, out List<Thing> ts, centre, load, def, (d, s) =>
                        {
                            return load ? d : GenStep_CustomMap.GetDef(d, def, s);
                        });
                        result.Add(t);
                        result.AddRange(ts);
                        if (t != null && t.def.CanHaveFaction && t.Faction == null && faction != null)
                        {
                            t.SetFaction(faction);
                        }
                    }
                }
                completed = true;
            }
            finally
            {
                targets.FinishTargetRegistration(previous, completed);
            }
            return result;
        }
        public static List<Thing> SpawnZone(Map map, CustomMapDataDef def, Quest quest, GenStepParams parms, IntVec3 centre, bool load = false) 
        {
            List<Thing> results = new List<Thing>();
            foreach (CustomThingData data in def.zoneCores)
            {
                IntVec3 pos = data.position + centre;
                if (!pos.InBounds(map))
                {
                    continue;
                }
                Thing t = data.SpawnThing(map, quest, out List<Thing> ts, centre, load, def, (d, s) =>
                {
                    return load ? d : GenStep_CustomMap.GetDef(d, def, s);
                });
                results.Add(t);
                results.AddRange(ts);
                if (t != null && t.def.CanHaveFaction && t.Faction == null && faction != null)
                {
                    t.SetFaction(faction);
                }
            }
            return results;
        }
        private static void AddPawnDataToLord(Map map, CustomMapDataDef def, IntVec3 center)
        {
            foreach (KeyValuePair<IntVec3, List<PawnSpawnData>> content in def.specialSpawnPawns)
            {
                IntVec3 intVec3 = center + content.Key;
                MapComponent_CustomMapData component = map.GetComponent<MapComponent_CustomMapData>();
                List<PawnSpawnData> specialDatas = new List<PawnSpawnData>();
                if (content.Value.Any())
                {
                    foreach (PawnSpawnData data in content.Value)
                    {
                        if (data is PawnSpawnData pawnData && pawnData.spawnType == SpawnType.BuildingTick)
                        {
                            component.pawnSpawnDatas_Tick.Add(new PawnDataWithPosAndTime() { data = pawnData, position = intVec3 });
                        }
                        else
                        {
                            specialDatas.Add(data);
                        }
                    }
                }
                if (specialDatas.Any() && intVec3.GetFirstBuilding(map) is Building building)
                {
                    component.PawnSpawnDatas_Building.Add(building, specialDatas);
                }
            }
        }
        private static void SpawnSpawners(Map map, CustomMapDataDef def, IntVec3 center) 
        {
            foreach (KeyValuePair<IntVec3, List<PawnSpawnData>> content in def.pawns)
            {
                ((Spawner)GenSpawn.Spawn(QEDefOf.QE_Spawner_Editor,center + content.Key,map)).pawns = content.Value;
            }
        }
        private static List<Pawn> SpawnPawns(Map map, CustomMapDataDef def, IntVec3 center,string questId,Quest quest, bool ignoreDisgenerate = false)
        {
            List<Pawn> result= new List<Pawn>();
            Dictionary<Faction, Lord> lords = new Dictionary<Faction, Lord>();
            foreach (KeyValuePair<IntVec3, List<PawnSpawnData>> content in def.pawns)
            {
                Faction faction = null;
                foreach (PawnSpawnData data in content.Value)
                {
                    Lord lord = null;
                    List<Pawn> pawns = new List<Pawn>();
                    IntVec3 pos = center + content.Key;
                    if (!pos.InBounds(map))
                    {
                        continue;
                    }
                    PawnSpawnData pawnData = data as PawnSpawnData;
                    if (pawnData != null && pawnData.lordDataName != null && lordsWithName.ContainsKey(pawnData.lordDataName))
                    {
                        lord = lordsWithName[pawnData.lordDataName];
                    }
                    else if (pawnData != null && pawnData.lordDataName.NullOrEmpty() && pawnData is not PawnSpawnData_Group)
                    {
                        if (faction == null && pawnData.faction != null && GameTools.GetFaction(pawnData.faction, map) != null)
                        {
                            faction = GameTools.GetFaction(pawnData.faction,map);
                        }
                        if (faction != null && pawnData.enableLord)
                        {
                            if (lords.ContainsKey(faction))
                            {
                                lord = lords[faction];
                            }
                            else
                            {
                                lord = LordMaker.MakeNewLord(faction, new LordJob_Custom(), map);
                                QuestUtility.AddQuestTag(ref lord.questTags, "Quest" + questId);
                                lords.Add(faction, lord);
                            }
                        }
                    }
                    List<Pawn> ps = new List<Pawn>();
                    if (lord != null)
                    {
                        Dictionary<string, TargetInfo> ts = data.Spawn(pos, map, "Quest" + questId, quest, lord);
                        ts.ToList().ForEach(p => ps.Add(p.Value.Thing as Pawn));
                        if (lordsWithTarget.TryGetValue(lord, out Dictionary<string, TargetInfo> ts2))
                        {
                            ts.ToList().ForEach(t => 
                            {
                                if (!ts2.ContainsKey(t.Key)) 
                                {
                                    ts2.SetOrAdd(t.Key,t.Value);
                                }
                            });
                        }
                        else 
                        {
                            lordsWithTarget.SetOrAdd(lord,ts);
                        }
                        result.AddRange(ps);
                        pawns.AddRange(ps);
                    }
                    else
                    {
                        data.Spawn(pos, map, "Quest" + questId, quest).ToList().ForEach(p =>
                        ps.Add(p.Value.Thing as Pawn));
                        result.AddRange(ps);
                        pawns.AddRange(ps);
                    }

                    if (pawnData != null && lord != null && lord.LordJob is LordJob_Custom lordJob)
                    {
                        if (pawnData.Duty == QEDefOf.QE_Duty_Guard)
                        {
                            if (def.routes.TryGetValue(pawnData.routeName, out List<IntVec3> route))
                            {
                                List<IntVec3> route2 = new List<IntVec3>();
                                route.ForEach((x) => route2.Add(x + center));
                                pawns.ForEach((x) =>
                                {
                                    lordJob.pawnRouteDatas.SetOrAdd(x,new RouteData(route2));
                                });
                            }
                            else
                            {
                                Log.Error("null route");
                            }
                        }
                        if (pawnData.Duty == QEDefOf.QE_Duty_Waiter || pawnData.Duty == DutyDefOf.Defend)
                        {
                            pawns.ForEach((x) =>
                            {
                                lordJob.pawnRouteDatas.SetOrAdd(x,new RouteData(new List<IntVec3>() { pos }));
                            });
                        }
                        pawns.ForEach((x) =>
                        {
                            lordJob.pawnDutyDatas.SetOrAdd(x, pawnData.Duty);
                        });
                    }
                }
            }
            return result;
        }

        public static void PostGenerateMap(Quest quest) 
        {
            lordsWithName.ToList().ForEach(l => lordsWithData[l.Value].actions?.ForEach(a => a.WorkForLord(lordsWithTarget[l.Value], quest, l.Value)));
        }

        public static List<Thing> SpawnThings(Map map, GenStepParams parms, CustomMapDataDef def, IntVec3 center, bool load = false, bool ignoreDisgenerate = false)
        {
            List<Thing> result = new List<Thing>();
            foreach (ThingData content in def.thingDatas)
            {
                List<IntVec3> poss = new List<IntVec3>();
                bool enablePosition = !content.allPositions.Any() && !content.allRect.Any();
                if (content.allPositions.Any())
                {
                    content.allPositions.ForEach(pos => poss.Add(pos));
                }
                if (content.allRect.Any())
                {
                    content.allRect.ForEach(rect => poss.AddRange(rect.Cells));
                }
                if(enablePosition)
                {
                    poss.Add(content.position);
                }
                poss.ForEach(p =>
                {
                    IntVec3 intVec3 = center + p;
                    if (intVec3.InBounds(map))
                    {
                       Thing t = content.Spawn(map, intVec3, (d,s) =>
      {
          return load ? d : GenStep_CustomMap.GetDef(d,def,s);
      }
      );
                        result.Add(t);
                        if (t != null && t.def.CanHaveFaction && t.Faction == null && faction != null)
                        {
                            t.SetFaction(faction);
                        }
                    }
                });
            }
            return result;
        }
        private static ThingDef GetDef(ThingDef def,CustomMapDataDef map,bool isStuff)
        {
            if (def == null || map ==null) 
            {
                return def;
            }
            if (replaceData == null && map.replaces != null && map.replaces.Any()) 
            {
                replaceData = map.replaces.RandomElement();
                replaceData.Init();
            }
            if (replaceData != null) 
            {
                return isStuff ? replaceData.ReplaceStuff(def) : replaceData.ReplaceThing(def);
            }
            return def;
        }
        private static TerrainDef GetTerrainDef(TerrainDef def, CustomMapDataDef map)
        {
            if (def == null || map == null)
            {
                return def;
            }
            if (replaceData == null && map.replaces != null && map.replaces.Any())
            {
                replaceData = map.replaces.RandomElement();
                replaceData.Init();
            }
            if (replaceData != null)
            {
                return replaceData.ReplaceTerrain(def);
            }
            return def;
        }
        private static void SetTerrainSafely(Map map, IntVec3 cell, TerrainDef terrain)
        {
            if (terrain == null || !cell.InBounds(map))
            {
                return;
            }
            if (terrain.isFoundation && map.terrainGrid.UnderTerrainAt(cell) != null)
            {
                map.terrainGrid.RemoveTopLayer(cell, false);
            }
            map.terrainGrid.SetTerrain(cell, terrain);
        }
        public static void SetRoofAndTerrain(Map map, CustomMapDataDef def, IntVec3 center,bool ignoreDisgenerate = false)
        {
            foreach (KeyValuePair<string, List<IntVec3>> content in def.terrains)
            {
                TerrainDef terrain = GetTerrainDef(TerrainDef.Named(content.Key), def);
                foreach (IntVec3 cell in content.Value) SetTerrainSafely(map, cell + center, terrain);
            }
            foreach (KeyValuePair<string, List<CellRect>> content in def.terrainsRect)
            {
                TerrainDef terrain = GetTerrainDef(TerrainDef.Named(content.Key), def);
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 cell in rect.Cells)
                        SetTerrainSafely(map, cell + center, terrain);
            }
            foreach (var content in def.temporaryTerrainRects)
            {
                TerrainDef terrain = TerrainDef.Named(content.Key);
                if (terrain == null || !terrain.temporary)
                {
                    Log.Error($"[CQF] Invalid temporary terrain in {def.defName}: {content.Key}");
                    continue;
                }
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 position in rect.Cells)
                    {
                        IntVec3 cell = position + center;
                        if (!cell.InBounds(map) || map.terrainGrid.TempTerrainAt(cell) == terrain) continue;
                        if (map.terrainGrid.TempTerrainAt(cell) != null)
                            map.terrainGrid.RemoveTempTerrain(cell, doLeavings: false, preventDestroyEffects: true);
                        map.terrainGrid.SetTempTerrain(cell, terrain);
                    }
            }
            foreach (var content in def.terrainsColorRect)
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 position in rect.Cells)
                    {
                        IntVec3 cell = position + center;
                        if (cell.InBounds(map)) map.terrainGrid.SetTerrainColor(cell, content.Key);
                    }
            foreach (KeyValuePair<RoofDef, List<IntVec3>> content in def.roofs)
            {
                foreach (IntVec3 position in content.Value)
                {
                    IntVec3 cell = position + center;
                    if (cell.InBounds(map)) map.roofGrid.SetRoof(cell, content.Key);
                }
            }
            foreach (KeyValuePair<RoofDef, List<CellRect>> content in def.roofRects)
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 position in rect.Cells)
                    {
                        IntVec3 cell = position + center;
                        if (cell.InBounds(map)) map.roofGrid.SetRoof(cell, content.Key);
                    }
        }

        internal static void SetSurfaceDepths(Map map, CustomMapDataDef def, IntVec3 center)
        {
            foreach (var content in def.snowDepthRects)
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 position in rect.Cells)
                    {
                        IntVec3 cell = position + center;
                        if (cell.InBounds(map)) map.snowGrid.SetDepth(cell, content.Key);
                    }
            if (def.sandDepthRects.Count == 0) return;
            if (map.sandGrid == null)
            {
                Log.Warning($"[CQF] Sand depth in {def.defName} requires a map with a sand grid.");
                return;
            }
            foreach (var content in def.sandDepthRects)
                foreach (CellRect rect in content.Value)
                    foreach (IntVec3 position in rect.Cells)
                    {
                        IntVec3 cell = position + center;
                        if (cell.InBounds(map)) map.sandGrid.SetDepth(cell, content.Key);
                    }
        }

        private static void Pretreat(Map map, CustomMapDataDef def, IntVec3 center,
            bool isGenerateByCore, List<IntVec3> disgenerate2, 
            bool destroyThings = false, Func<Thing, bool> validator = null)
        {
            HashSet<IntVec3> customMapCells = def.GetOccupiedPositions();
            CellRect rect = CustomMapDataDef.GetRect(center, customMapCells);
            List<Thing> things = new List<Thing>();
            if (map.fogGrid == null)
            {
                map.ConstructComponents();
            }
            foreach (IntVec3 cell in rect.Cells)
            {
                if (!cell.InBounds(map)) continue;
                IntVec3 position = cell - center;
                if (!customMapCells.Contains(position) || def.disdestroy.Contains(position)) continue;
                if (!isGenerateByCore && destroyThings) map.roofGrid.SetRoof(cell, null);
                List<Thing> occupants = cell.GetThingList(map);
                if (validator == null) things.AddRange(occupants);
                else things.AddRange(occupants.ListFullCopy().FindAll(t => validator(t)));
                if (isGenerateByCore) disgenerate2.Add(cell);
            }
            if (!isGenerateByCore || destroyThings)
            {
                foreach (Thing thing in things)
                {
                    if (thing.def.destroyable && !thing.Destroyed && !(thing is CustomMapExit)
                        && !(thing is Skyfaller))
                    {
                        thing.Destroy();
                    }
                }
            }
        }

        private static void Fog(Map map, CustomMapDataDef def, IntVec3 center, bool isGenerateByCore, bool isSubMap = false)
        {
            if (isSubMap)
            {
                return;
            }
            map.fogGrid.Refog(CellRect.WholeMap(map)); 
            List<IntVec3> rootsToUnfog = MapGenerator.rootsToUnfog;
            for (int i = 0; i < rootsToUnfog.Count; i++)
            {
                FloodFillerFog.FloodUnfog(rootsToUnfog[i], map);
                map.fogGrid.Unfog(rootsToUnfog[i]);
            }
            UnfogMapFromEdge(map);
            if (!def.fogged)
            {
                // CellRect.FromLimits 包含末端坐标；地图尺寸是格数，因此末端必须减一。
                var end = center + new IntVec3(def.size.x - 1, def.size.y - 1, def.size.z - 1);
                end.y = 1;
                foreach (var c in CellRect.FromLimits(center,end).Cells)
                {
                    map.fogGrid.Unfog(c);    
                }
            }
            if (Current.ProgramState == ProgramState.Playing)
            {
                map.roofGrid.Drawer.SetDirty();
            } 
        }
        private static void UnfogMapFromEdge(Map map)
        {
            Predicate<IntVec3> validator = (IntVec3 c) => c.Standable(map) && !c.Roofed(map) && 
                                                          map.reachability.CanReachMapEdge(c, 
                                                              TraverseParms.For(TraverseMode.NoPassClosedDoorsOrWater, Danger.Deadly, false, false, false, true, false));
            IntVec3 root;
            if (!CellFinder.TryFindRandomCellNear(map.Center, map, 30, validator, out root, -1) && !CellFinder.TryFindRandomEdgeCellWith(validator, map, 0f, out root) && !CellFinder.TryFindRandomCell(map, validator, out root))
            {
                return;
            }
            FloodFillerFog.FloodUnfog(root, map);
        }
        public static Faction faction;
        public static List<IntVec3> disgenerate = new List<IntVec3>();
        public static ReplaceData replaceData = null;
        public static Dictionary<CustomMapDataDef, int> generatedCount = new Dictionary<CustomMapDataDef, int>();
        public static Dictionary<string, int> generatedLimit_Key = new Dictionary<string, int>();
        public static Dictionary<string, int> generatedCount_Key = new Dictionary<string, int>();
        public static Dictionary<string, Lord> lordsWithName = new Dictionary<string, Lord>();
        public static Dictionary<Lord, LordData> lordsWithData = new Dictionary<Lord, LordData>();
        public static Dictionary<Lord, Dictionary<string, TargetInfo>> lordsWithTarget = new Dictionary<Lord, Dictionary<string, TargetInfo>>();

        public static List<ExecutiveRequest> requests = new List<ExecutiveRequest>();
    }
}
