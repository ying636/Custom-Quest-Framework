using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class ScenPart_GenerateCustomMapInCentre : ScenPart
    {
        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Rect scenPartRect = listing.GetScenPartRect(this, (this.maps.Count + (placement == CQFStructurePlacement.CenterOffset ? 2 : 1)) * 30f + ScenPart.RowHeight);
            CQFEditorTools.DrawButtonWithIcon(scenPartRect.y, () => CQFEditorTools.DrawFloatMenu(DefDatabase<CustomMapDataDef>.AllDefsListForReading, d => this.maps.Add(d), d => d.label), () => CQFEditorTools.DrawFloatMenu(this.maps, d => this.maps.Remove(d), d => d.label), scenPartRect.width + 20f, 20);
            scenPartRect.y += 30f;
            scenPartRect.height = 28f;
            if (CQFUIStyle.ButtonText(scenPartRect, PlacementLabel(), false))
            {
                CQFEditorTools.DrawFloatMenu(Enum.GetValues(typeof(CQFStructurePlacement)).Cast<CQFStructurePlacement>().ToList(),
                    mode => placement = mode, mode => ("CQF_Scenario_" + mode).Translate().ToString());
            }
            scenPartRect.y += 30f;
            if (placement == CQFStructurePlacement.CenterOffset)
            {
                float half = scenPartRect.width / 2f;
                Widgets.Label(new Rect(scenPartRect.x, scenPartRect.y, 20f, 28f), "X");
                Widgets.TextFieldNumeric(new Rect(scenPartRect.x + 20f, scenPartRect.y, half - 25f, 28f), ref offsetX, ref bufferX, -10000, 10000);
                Widgets.Label(new Rect(scenPartRect.x + half, scenPartRect.y, 20f, 28f), "Z");
                Widgets.TextFieldNumeric(new Rect(scenPartRect.x + half + 20f, scenPartRect.y, half - 20f, 28f), ref offsetZ, ref bufferZ, -10000, 10000);
                scenPartRect.y += 30f;
            }
            this.maps.ForEach(m =>
            {
                Widgets.Label(scenPartRect, m.label.NullOrEmpty() ? m.defName : m.label);
                scenPartRect.y += 30f;
            });
        }

        public override string Summary(Scenario scen)
        {
            string[] structures = this.maps?.Where(data => data != null)
                .Select(data => data.label.NullOrEmpty() ? data.defName : data.LabelCap.ToString()).ToArray()
                ?? Array.Empty<string>();
            return structures.Length == 0
                ? "CQF_Scenario_CentreStructureEmpty".Translate()
                : "CQF_Scenario_CentreStructureSummary".Translate(string.Join(", ", structures)) + " (" + PlacementLabel() + ")";
        }

        public override void GenerateIntoMap(Map map)
        {
            base.GenerateIntoMap(map);
            if (Find.TickManager.TicksGame < 5f && map != null)
            {
                var valid = maps?.Where(m => m != null && m.size.x > 0 && m.size.z > 0 && m.size.x <= map.Size.x && m.size.z <= map.Size.z).ToList();
                if (valid == null || valid.Count == 0)
                {
                    Log.Warning(maps == null || maps.Count == 0 ? "CQF_Scenario_CentreStructureEmpty".Translate().ToString() : "CQF_Scenario_NoFittingStructure".Translate().ToString());
                    return;
                }
                CustomMapDataDef data = valid.RandomElement();
                GenStep_CustomMap.SpawnCustomMap(map, new GenStepParams(), data, null, false, PlacementCenter(map.Size, map.Center, data.size), false, false, false, data.destroyAllThing, false, t => t is Building);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref this.maps, "maps", LookMode.Def);
            Scribe_Values.Look(ref placement, "placement", CQFStructurePlacement.MapCenter);
            Scribe_Values.Look(ref offsetX, "offsetX");
            Scribe_Values.Look(ref offsetZ, "offsetZ");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                maps ??= new List<CustomMapDataDef>();
                maps.RemoveAll(m => m == null);
            }
        }

        private string PlacementLabel()
        {
            string mode = ("CQF_Scenario_" + placement).Translate();
            return placement == CQFStructurePlacement.CenterOffset ? $"{mode} ({offsetX}, {offsetZ})" : mode;
        }

        private IntVec3 PlacementCenter(IntVec3 mapSize, IntVec3 center, IntVec3 size)
        {
            int minX = size.x / 2;
            int minZ = size.z / 2;
            int maxX = mapSize.x - size.x + minX;
            int maxZ = mapSize.z - size.z + minZ;
            if (placement == CQFStructurePlacement.Random || placement == CQFStructurePlacement.RandomEdge)
            {
                int x = Rand.RangeInclusive(minX, maxX);
                int z = Rand.RangeInclusive(minZ, maxZ);
                if (placement == CQFStructurePlacement.RandomEdge)
                {
                    switch (Rand.Range(0, 4))
                    {
                        case 0: x = minX; break;
                        case 1: x = maxX; break;
                        case 2: z = minZ; break;
                        case 3: z = maxZ; break;
                    }
                }
                return new IntVec3(x, 0, z);
            }
            if (placement == CQFStructurePlacement.CenterOffset)
            {
                center.x = (int)Math.Max(minX, Math.Min(maxX, (long)center.x + offsetX));
                center.z = (int)Math.Max(minZ, Math.Min(maxZ, (long)center.z + offsetZ));
            }
            return center;
        }

        public CQFStructurePlacement placement;
        public int offsetX;
        public int offsetZ;
        private string bufferX = null!;
        private string bufferZ = null!;
        public List<CustomMapDataDef> maps = new List<CustomMapDataDef>();
    }
}
