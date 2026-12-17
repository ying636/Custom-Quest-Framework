using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace QuestEditor_Library
{
    public class MapComponent_CustomMapData : MapComponent, IDisposable
    {
        public MapComponent_CustomMapData(Map map) : base(map)
        {
#if RIMWORLD_1_7
            if (map.events != null) SubscribeMapEvents();
#endif
        }
        public CQFMapRegionCollection Regions => this.regions ??= new CQFMapRegionCollection();
#if RIMWORLD_1_7
        public CustomMapBackgroundData BackgroundForDrawing => this.backgroundPreview ?? this.background;

        public void RegisterPassage(CQFAction_MapPassage passage) =>
            (passages ??= new CQFMapPassageIndex()).Register(map, passage);

        public void SetBackgroundPreview(CustomMapBackgroundData? preview)
        {
            bool drewEdges = this.BackgroundForDrawing?.enableTerrainEdges == true;
            this.backgroundPreview = preview;
            if (drewEdges != (this.BackgroundForDrawing?.enableTerrainEdges == true))
                this.map.mapDrawer.RegenerateEverythingNow();
            this.RefreshBackgroundDrawing();
        }

        public void RefreshBackgroundDrawing()
        {
            if (this.map.mapDrawer.GlobalLayers == null) return;
            if (this.map.mapDrawer.GetGlobalLayer<MapDrawLayer_CQFCustomBackground>() is { } backdrop) backdrop.Dirty = true;
            if (this.map.mapDrawer.GetGlobalLayer<MapDrawLayer_CQFBackgroundStructures>() is { } scene) scene.Dirty = true;
        }
#else
        public CustomMapBackgroundData BackgroundForDrawing => this.background;
#endif

        public List<MapParent_Custom> Submaps 
        {
            get 
            {
                if (this.subMaps == null) 
                {
                    this.subMaps = new List<MapParent_Custom>();
                }
                return this.subMaps;
            }
        }
        public Dictionary<Thing, List<InteractionOperation>> ExtraOperations
        {
            get
            {
                if (this.extraOperations == null)
                {
                    this.extraOperations = new Dictionary<Thing, List<InteractionOperation>>();
                }
                return this.extraOperations;
            }
        }
        public Dictionary<Building, List<PawnSpawnData>> PawnSpawnDatas_Building
        {
            get 
            {
                if (this.pawnSpawnDatas_Building == null) 
                {
                    this.pawnSpawnDatas_Building = new Dictionary<Building, List<PawnSpawnData>>();
                }
                return this.pawnSpawnDatas_Building;
            }
        }
        public List<LordWithName> Lords 
        {
            get 
            {
                if (this.customLords == null) 
                {
                    this.customLords = new List<LordWithName>();
                }
                return this.customLords;
            }
        }
        public List<ThingActionTrigger> Triggers 
        {
            get
            {
                triggersExposed = true;
                damageIndex = null;
                return triggers ??= new List<ThingActionTrigger>();
            }
        }
        internal bool HasDamageTriggers => triggers is { Count: > 0 };
        public List<CQFEventArea> EventAreas
        {
            get
            {
                if (this.eventAreas == null)
                {
                    this.eventAreas = new List<CQFEventArea>();
                }
                return this.eventAreas;
            }
        }
        public Dictionary<string, IntVec3> StartCells
        {
            get
            {
                if (this.startCells == null)
                {
                    this.startCells = new Dictionary<string, IntVec3>();
                }
                return this.startCells;
            }
        }
        public string QuestTag => this.questTag.NullOrEmpty() ? null : this.questTag;
        public override void FinalizeInit()
        {
            base.FinalizeInit();
#if RIMWORLD_1_7
            SubscribeMapEvents();
#endif
            GameComponent_MapManager.Instance?.Module?.MapAdded(map);
        }
        public override void MapRemoved()
        {
            Dispose();
            base.MapRemoved();
        }
        public void Dispose()
        {
            damageIndex = null;
            Current.Game?.GetComponent<GameComponent_MapManager>()?.ForgetMap(map);
#if RIMWORLD_1_7
            if (subscribedEvents != null)
            {
                subscribedEvents.ThingSpawned -= Notify_ThingSpawned;
                subscribedEvents.ThingDespawned -= Notify_ThingDespawned;
                subscribedEvents = null;
            }
#endif
        }
        public bool TryGetLord(string name, out Lord lord)
        {
            foreach (LordWithName entry in this.Lords)
            {
                if (entry.name != name) continue;
                lord = entry.lord;
                return !name.NullOrEmpty();
            }
            lord = null;
            return false;
        }
        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (!this.init)
            {
                this.init = true;
#if RIMWORLD_1_7
                if (this.map?.listerThings != null)
                    foreach (Thing thing in this.map.listerThings.ThingsInGroup(ThingRequestGroup.MapPortal))
#else
                if (this.map?.spawnedThings != null)
                    foreach (Thing thing in this.map.spawnedThings)
#endif
                        if (thing is CustomMapEntrance entrance && entrance.CustomMap?.Parent is MapParent_Custom parent)
                            this.AddSubMap(parent);
                this.RebuildEventAreaPawnCache();
            }
            if (this.pawnSpawnDatas_Tick is { Count: > 0 })
            {
                foreach (PawnDataWithPosAndTime data in this.pawnSpawnDatas_Tick)
                    if (++data.time > data.data.timeToSpawn)
                        this.SpawnScheduledPawns(data);
            }
            if (this.eventAreas is { Count: > 0 } && Find.TickManager.TicksGame % 60 == 0)
            {
                this.CheckEventAreas();
            }
#if RIMWORLD_1_7
            passages?.Tick(map!);
#endif
        }
        public void AddOrReplaceEventArea(CQFEventArea area, bool replaceExisting = true)
        {
            if (area == null || area.key.NullOrEmpty())
            {
                return;
            }
            if (replaceExisting)
            {
                this.EventAreas.RemoveAll(a => a.key == area.key);
            }
            CQFEventArea oldArea = this.EventAreas.Find(a => a.key == area.key);
            if (oldArea != null)
            {
                oldArea.Merge(area);
                oldArea.InitializeRuntime(this.map);
                return;
            }
            area.InitializeRuntime(this.map);
            this.EventAreas.Add(area);
        }
        public CQFEventArea GetEventArea(string key)
        {
            if (key.NullOrEmpty())
            {
                return null;
            }
            return this.EventAreas.Find(a => a.key == key);
        }
        public void RemoveEventArea(string key)
        {
            if (key.NullOrEmpty())
            {
                return;
            }
            this.EventAreas.RemoveAll(a => a.key == key);
        }
        public void Notify_PawnSpawned(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }
            foreach (CQFEventArea area in this.EventAreas)
            {
                area.Notify_PawnSpawned(pawn, this.map);
            }
        }
        public void Notify_PawnDespawned(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }
            foreach (CQFEventArea area in this.EventAreas)
            {
                area.Notify_PawnDespawned(pawn);
            }
        }
        internal void RegisterThingTrigger(Thing thing, string key, ActionTriggerMode mode, List<CQFAction> actions, bool replace)
        {
            triggers ??= new();
            ThingActionTrigger? trigger = triggers.Find(entry => entry.key == key);
            if (trigger == null)
            {
                trigger = new ThingActionTrigger { key = key, mode = mode, actions = actions.ListFullCopy() };
                triggers.Add(trigger);
            }
            else if (replace)
            {
                trigger.actions = actions.ListFullCopy();
                trigger.mode = mode;
            }
            if (!trigger.things.Contains(thing)) trigger.things.Add(thing);
            damageIndex = null;
        }

        public void Notify_ThingDamaged(Thing thing, DamageInfo dinfo) 
        {
            if (thing is Building building &&
                pawnSpawnDatas_Building is { Count: > 0 } && pawnSpawnDatas_Building.TryGetValue(building,
                out List<PawnSpawnData> list))
            {
                foreach (PawnSpawnData data in list)
                {
                    if (data is PawnSpawnData pawnData && pawnData.spawnType == SpawnType.BuildingDamaged)
                    {
                        bool foundLord = this.TryGetLord(pawnData.lordDataName, out Lord lord);
                        string tag = this.QuestTag;
                        data.Spawn(building.Position, building.Map, tag, GetSpawnQuest(tag), foundLord ? lord : null);
                    }
                }
            }
            if (!HasDamageTriggers) return;
            List<ThingActionTrigger>? matches = null;
            if (triggersExposed)
            {
                foreach (ThingActionTrigger trigger in triggers)
                    if (trigger.mode == ActionTriggerMode.Damaged && trigger.things.Contains(thing))
                        (matches ??= new()).Add(trigger);
            }
            else
            {
                damageIndex ??= BuildDamageIndex();
                damageIndex.TryGetValue(thing, out matches);
            }
            if (matches == null) return;
            foreach (ThingActionTrigger trigger in matches)
            {
                trigger.Trigger(new Dictionary<string, TargetInfo>() 
                {
                    ["CustomThing"] = thing,
                    ["Trigger"] = dinfo.Instigator
                },GameTools.GetQuestFromThing(thing));
            }
        }
        public void AddSubMap(MapParent_Custom sub)
        {
            if (!this.Submaps.Contains(sub)) 
            {
                this.Submaps.Add(sub);
            }
        }
        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) 
            {
                this.PawnSpawnDatas_Building.RemoveAll(b => b.Key == null || b.Key.Destroyed);
            } 
            Scribe_Values.Look(ref this.questTag,"questTag");
            Scribe_Collections.Look(ref this.subMaps, "QE_MapComponent_CustomMapData_subMaps",LookMode.Reference);
            Scribe_Collections.Look(ref this.customLords, "QE_MapComponent_CustomMapData_customLords", LookMode.Deep);
            Scribe_Collections.Look(ref this.designatedAndMap, "CQF_MapComponent_designatedAndMap", LookMode.Reference, LookMode.Reference);
            Scribe_Collections.Look(ref this.route, "QE_MapComponent_Editor_route", LookMode.Value, LookMode.Deep);
            Scribe_Collections.Look(ref this.extraOperations, "QE_MapComponent_Editor_extraOperations", LookMode.Reference, LookMode.Deep,ref this.extraOperations_Thing,ref this.extraOperations_Operation);

            Scribe_Collections.Look(ref this.pawnSpawnDatas_Building, "QE_LordJob_DefendAndPatrol_pawnSpawnDatas_Building", LookMode.Reference, LookMode.Deep, ref this.tmpBuildings, ref this.tmpPawnDatas);
            Scribe_Collections.Look(ref this.pawnSpawnDatas_Tick, "QE_LordJob_DefendAndPatrol_pawnSpawnDatas_Tick", LookMode.Deep);
            Scribe_Collections.Look(ref this.triggers, "triggers",LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars) damageIndex = null;
            Scribe_Collections.Look(ref this.eventAreas, "eventAreas", LookMode.Deep);
            Scribe_Collections.Look(ref this.startCells, "startCells", LookMode.Value,LookMode.Value);
            Scribe_Deep.Look(ref this.background, "background");
            Scribe_Deep.Look(ref this.regions, "CQF_MapRegions");
#if RIMWORLD_1_7
            Scribe_Deep.Look(ref passages, "CQF_MapPassages");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) passages?.Restore(map);
#endif
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                this.EventAreas.RemoveAll(a => a == null || a.key.NullOrEmpty());
            }
        }
#if RIMWORLD_1_7
        private void SubscribeMapEvents()
        {
            if (ReferenceEquals(subscribedEvents, map.events)) return;
            if (subscribedEvents != null)
            {
                subscribedEvents.ThingSpawned -= Notify_ThingSpawned;
                subscribedEvents.ThingDespawned -= Notify_ThingDespawned;
            }
            subscribedEvents = map.events ?? throw new InvalidOperationException("[CQF] Map events are unavailable during map initialization.");
            subscribedEvents.ThingSpawned += Notify_ThingSpawned;
            subscribedEvents.ThingDespawned += Notify_ThingDespawned;
        }
        private void Notify_ThingSpawned(Thing thing)
        {
            GameComponent_MapManager? manager = GameComponent_MapManager.Instance;
            manager?.NotifyMapActivity(map);
            if (thing is CQFMapPortal) manager?.InvalidateCrossMapRoutes();
            if (thing is Pawn pawn)
            {
                if (map.Parent is CQFCompositeMapParent) manager?.NotifyCompositeEdgeSpawned(pawn, map);
                passages?.Spawned(pawn);
                Notify_PawnSpawned(pawn);
            }
        }
        private void Notify_ThingDespawned(Thing thing)
        {
            GameComponent_MapManager? manager = GameComponent_MapManager.Instance;
            manager?.NotifyMapActivity(map);
            if (thing is CQFMapPortal) manager?.InvalidateCrossMapRoutes();
            if (thing is Pawn pawn)
            {
                passages?.Despawned(pawn);
                Notify_PawnDespawned(pawn);
            }
        }
#endif
        private void SpawnScheduledPawns(PawnDataWithPosAndTime schedule)
        {
            schedule.time = 0;
            int count = schedule.data.count.RandomInRange;
            for (int i = 0; i < count; i++)
            {
                bool foundLord = this.TryGetLord(schedule.data.lordDataName, out Lord lord);
                string tag = this.QuestTag;
                schedule.data.Spawn(schedule.position, this.map, tag, GetSpawnQuest(tag), foundLord ? lord : null, foundLord);
            }
        }
        private static Quest? GetSpawnQuest(string? tag)
        {
            if (tag == null || !tag.StartsWith("Quest", StringComparison.Ordinal)) return null;
#if RIMWORLD_1_7
            ReadOnlySpan<char> suffix = tag.AsSpan(5);
            if (!int.TryParse(suffix, out int id)) return null;
            Span<char> canonical = stackalloc char[16];
            if (!id.TryFormat(canonical, out int length) || !suffix.SequenceEqual(canonical[..length])) return null;
            foreach (Quest quest in Find.QuestManager.QuestsListForReading)
                if (quest.id == id) return quest;
            return null;
#else
            return Find.QuestManager.QuestsListForReading.Find(q => "Quest" + q.id == tag);
#endif
        }
        private void CheckEventAreas()
        {
            Quest quest = GameTools.GetQuestFromMap(this.map);
            this.eventAreaCheckBuffer.Clear();
            this.eventAreaCheckBuffer.AddRange(this.EventAreas);
            try
            {
                foreach (CQFEventArea area in this.eventAreaCheckBuffer)
                {
                    if (!this.EventAreas.Contains(area))
                    {
                        continue;
                    }
                    try
                    {
                        area.TryTrigger(this.map, quest);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"[CQF] CQFEventArea.TryTrigger: key={area?.key}, map={this.map.uniqueID}, {ex}");
                    }
                }
            }
            finally
            {
                this.eventAreaCheckBuffer.Clear();
            }
        }
        private void RebuildEventAreaPawnCache()
        {
            foreach (CQFEventArea area in this.EventAreas)
            {
                area.InitializeRuntime(this.map);
            }
        }
 
        public bool init = false;
        public List<MapParent_Custom> subMaps = new List<MapParent_Custom>();
        public Dictionary<Thing, Thing> designatedAndMap = new Dictionary<Thing, Thing>();

        List<ThingActionTrigger> triggers = new List<ThingActionTrigger>();
        List<CQFEventArea> eventAreas = new List<CQFEventArea>();

        public Dictionary<Building, List<PawnSpawnData>> pawnSpawnDatas_Building = new Dictionary<Building, List<PawnSpawnData>>();
        public List<Building> tmpBuildings = new List<Building>();
        public List<List<PawnSpawnData>> tmpPawnDatas = new List<List<PawnSpawnData>>();
        public List<PawnDataWithPosAndTime> pawnSpawnDatas_Tick = new List<PawnDataWithPosAndTime>();

        private List<LordWithName> customLords = new List<LordWithName>();

        private Dictionary<Thing, List<InteractionOperation>> extraOperations = new Dictionary<Thing, List<InteractionOperation>>();
        private List<Thing> extraOperations_Thing = new List<Thing>();
        private List<List<InteractionOperation>> extraOperations_Operation = new List<List<InteractionOperation>>();

        Dictionary<string,IntVec3> startCells = new Dictionary<string,IntVec3>();

        public Dictionary<string, Route> route = new Dictionary<string, Route>();

        public string questTag = "";

        public CustomMapBackgroundData background;
#if RIMWORLD_1_7
        private CustomMapBackgroundData? backgroundPreview;
#endif

        private CQFMapRegionCollection regions = new CQFMapRegionCollection();



        public static MapComponent_CustomMapData GetComp(Map map)
        {
            return map.GetComponent<MapComponent_CustomMapData>();
        }

        private Dictionary<Thing, List<ThingActionTrigger>> BuildDamageIndex()
        {
            Dictionary<Thing, List<ThingActionTrigger>> index = new();
            foreach (ThingActionTrigger trigger in triggers)
            {
                if (trigger.mode != ActionTriggerMode.Damaged) continue;
                foreach (Thing target in trigger.things)
                {
                    if (target == null) continue;
                    if (!index.TryGetValue(target, out var entries)) index.Add(target, entries = new());
                    if (entries.Count == 0 || entries[entries.Count - 1] != trigger) entries.Add(trigger);
                }
            }
            return index;
        }

        private bool triggersExposed;
        private Dictionary<Thing, List<ThingActionTrigger>>? damageIndex;
        private readonly List<CQFEventArea> eventAreaCheckBuffer = new List<CQFEventArea>();
#if RIMWORLD_1_7
        private CQFMapPassageIndex? passages;
        private MapEvents? subscribedEvents;
#endif
    }
    public class LordWithName : IExposable
    {
        public void ExposeData()
        {
            Scribe_Values.Look(ref this.name, "LordWithName_name");
            Scribe_Deep.Look(ref this.data, "LordWithName_data");
            Scribe_References.Look(ref this.lord, "LordWithName_lord");
        }

        public string name = "default";
        public Lord lord;
        public LordData data = new LordData();
    }

    public class ThingActionTrigger : IExposable
    {
        public void Trigger(Dictionary<string,TargetInfo> targets,Quest quset) 
        {
            foreach (var action in actions)
            {
                action.Work(targets,quset);
            }
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref this.key,"key");
            Scribe_Values.Look(ref this.mode, "mode");
            Scribe_Collections.Look(ref this.things, "things",LookMode.Reference);
            Scribe_Collections.Look(ref this.actions, "actions", LookMode.Deep);
        }

        public string key;
        public List<Thing> things = new List<Thing>();
        public List<CQFAction> actions = new List<CQFAction>();
        public ActionTriggerMode mode;
    }
    public class CQFEventArea : IExposable
    {
        public void AddCell(IntVec3 cell)
        {
            if (!cell.IsValid)
            {
                return;
            }
            if (!this.Cells.Contains(cell))
            {
                this.Cells.Add(cell);
            }
            this.cellSet?.Add(cell);
        }
        public void InitializeRuntime(Map map)
        {
            this.cellSet = new HashSet<IntVec3>(this.Cells);
            this.pawns = new HashSet<Pawn>();
            if (map == null)
            {
                return;
            }
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                this.Notify_PawnSpawned(pawn, map);
            }
        }
        public void Merge(CQFEventArea area)
        {
            foreach (IntVec3 cell in area.Cells)
            {
                this.AddCell(cell);
            }
            if (!area.faction.NullOrEmpty())
            {
                this.faction = area.faction;
            }
            this.onlyHumanlike = area.onlyHumanlike;
            this.actions = area.actions ?? new List<CQFAction>();
        }
        public void Notify_PawnSpawned(Pawn pawn, Map map)
        {
            this.EnsureRuntime(map);
            if (pawn != null && !pawn.Destroyed && pawn.Spawned && pawn.Map == map)
            {
                this.pawns.Add(pawn);
            }
            else
            {
                this.pawns.Remove(pawn);
            }
        }
        public void Notify_PawnDespawned(Pawn pawn)
        {
            this.pawns?.Remove(pawn);
        }
        public bool TryTrigger(Map map, Quest quest)
        {
            this.EnsureRuntime(map);
            this.pawnCheckBuffer.Clear();
            this.pawnCheckBuffer.AddRange(this.pawns);
            try
            {
                foreach (Pawn pawn in this.pawnCheckBuffer)
                {
                    if (pawn == null || pawn.Destroyed || !pawn.Spawned || pawn.Map != map)
                    {
                        this.pawns.Remove(pawn);
                        continue;
                    }
                    if (this.cellSet.Contains(pawn.Position) && this.PawnMatches(pawn, map))
                    {
                        MapComponent_CustomMapData.GetComp(map).EventAreas.Remove(this);
                        this.Trigger(pawn, map, quest);
                        return true;
                    }
                }
            }
            finally
            {
                this.pawnCheckBuffer.Clear();
            }
            return false;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref this.key, "key");
            Scribe_Values.Look(ref this.faction, "faction");
            Scribe_Values.Look(ref this.onlyHumanlike, "onlyHumanlike");
            Scribe_Collections.Look(ref this.cells, "cells", LookMode.Value);
            Scribe_Collections.Look(ref this.actions, "actions", LookMode.Deep);
        }
        private void EnsureRuntime(Map map)
        {
            if (this.cellSet == null || this.pawns == null)
            {
                this.InitializeRuntime(map);
            }
        }
        private bool PawnMatches(Pawn pawn, Map map)
        {
            if (pawn == null || pawn.Destroyed || !pawn.Spawned || pawn.Map != map)
            {
                return false;
            }
            if (this.onlyHumanlike && !pawn.RaceProps.Humanlike)
            {
                return false;
            }
            if (this.faction.NullOrEmpty() || this.faction == "Any")
            {
                return true;
            }
            if (this.faction == "Player")
            {
                return pawn.Faction == Faction.OfPlayer;
            }
            if (this.faction == "Hostile" || this.faction == "RandomHostile")
            {
                return pawn.Faction != null && pawn.Faction.HostileTo(Faction.OfPlayer);
            }
            if (this.faction == "Ally" || this.faction == "RandomAlly")
            {
                return pawn.Faction != null && !pawn.Faction.IsPlayer && pawn.Faction.PlayerRelationKind == FactionRelationKind.Ally;
            }
            if (this.faction == "Neutral" || this.faction == "RandomNeutral")
            {
                return pawn.Faction != null && !pawn.Faction.IsPlayer && pawn.Faction.PlayerRelationKind == FactionRelationKind.Neutral;
            }
            if (this.faction == "MapFaction")
            {
                return pawn.Faction != null && map?.Parent?.Faction != null && pawn.Faction == map.Parent.Faction;
            }
            return pawn.Faction != null && pawn.Faction.def.defName == this.faction;
        }
        private void Trigger(Pawn pawn, Map map, Quest quest)
        {
            Dictionary<string, TargetInfo> targets = new Dictionary<string, TargetInfo>()
            {
                ["Trigger"] = pawn,
                ["Position"] = new TargetInfo(pawn.Position, map),
                ["Map"] = new TargetInfo(pawn.Position, map)
            };
            foreach (CQFAction action in this.actions)
            {
                try
                {
                    action.Work(targets, quest);
                }
                catch (Exception ex)
                {
                    Log.Error($"[CQF] CQFEventArea.Trigger: key={this.key}, map={map.uniqueID}, action={action?.GetType().FullName}, {ex}");
                }
            }
        }

        public List<IntVec3> Cells
        {
            get
            {
                if (this.cells == null)
                {
                    this.cells = new List<IntVec3>();
                }
                return this.cells;
            }
        }

        public string key;
        public string faction;
        public bool onlyHumanlike;
        public List<IntVec3> cells = new List<IntVec3>();
        public List<CQFAction> actions = new List<CQFAction>();

        private HashSet<IntVec3> cellSet;
        private HashSet<Pawn> pawns;
        private readonly List<Pawn> pawnCheckBuffer = new List<Pawn>();
    }
}
