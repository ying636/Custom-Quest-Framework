using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    [StaticConstructorOnStartup]
    public class QuestEditor_SaveMapToFile : Page, ICQFAIEditorHost
    {
        public QuestEditor_SaveMapToFile() { this.saveMode = SaveMode.None; def.isPart = false; }
        public QuestEditor_SaveMapToFile(List<IntVec3> poss, IntVec3 centre, IntVec3 size, SaveMode saveMode)
        {
            poss.RemoveAll(p => !p.InBounds(Find.CurrentMap));
            this.poss = poss;
            this.centre = centre;
            this.mapSize = size + new IntVec3(1,0,1);
            this.saveMode = saveMode;
            def.isPart = true;
        }
        public override Vector2 InitialSize => new Vector2(Mathf.Min(size.x, UI.screenWidth - 24f), Mathf.Min(size.y, UI.screenHeight - 24f));
        public override string PageTitle => "SaveMapToFile".Translate();
        public CQFAIEditorContext? AIContext => Find.CurrentMap is Map map ? CQFAILiveMapContext.Create(map) : null;
#if RIMWORLD_1_7
        public bool PanoramaBackground { get; private set; }

        public override void PreOpen()
        {
            base.PreOpen();
            PanoramaBackground = Find.CurrentMap is Map map
                && MapComponent_CustomMapData.GetComp(map).background?.DrawOnCameraVisibleArea == true;
        }
#endif

        public override void DoWindowContents(Rect inRect)
        {
            using CQFUIScope cqfUIScope = new CQFUIScope(inRect.width, inRect.height);
            base.DrawPageTitle(inRect);
            if (Widgets.CloseButtonFor(inRect))
            {
                this.Close();
            }

            const float titleHeight = 52f;
            const float footerHeight = 48f;
            Rect outRect = new Rect(0f, titleHeight, inRect.width, inRect.height - titleHeight - footerHeight - 10f);
            float contentWidth = outRect.width - 20f;
            Rect viewRect = new Rect(0f, 0f, contentWidth, Mathf.Max(this.y, outRect.height));
            Widgets.BeginScrollView(outRect, ref this.pos, viewRect);
            using CQFUIScope cqfContentScope1 = new CQFUIScope(viewRect.width);

            float y = 0f;
            this.DrawBasicSection(ref y, contentWidth);
            this.DrawGenerationSection(ref y, contentWidth);
            this.DrawMapContentSection(ref y, contentWidth);
            this.DrawDataToolsSection(ref y, contentWidth);
            Widgets.EndScrollView();
            this.y = y + 4f;

            float buttonWidth = (inRect.width - 12f) / 2f;
            float footerY = inRect.height - footerHeight;
            if (CQFUIStyle.ButtonText(new Rect(0f, footerY, buttonWidth, 40f), "Load".Translate()))
            {
                this.OpenLoadMenu();
            }
            if (CQFUIStyle.ButtonText(new Rect(buttonWidth + 12f, footerY, buttonWidth, 40f), "OK".Translate()))
            {
                if (this.saveMode == SaveMode.None)
                {
                    Find.CurrentMap.GetComponent<MapComponent_CustomMapData>().Lords.ForEach(l =>
                    QuestEditor_SaveMapToFile.def.lordDatas.Add(l.data));
                    Save(() => QuestEditor_SaveMapToFile.def.LoadData(Find.CurrentMap));
                }
                else
                {
                    Save(() => QuestEditor_SaveMapToFile.def.LoadData(Find.CurrentMap,this.poss,this.mapSize));
                }
            }
        }

        public virtual void Save(Action saveAction)
        {
            if (QuestEditor_SaveMapToFile.def.label == null || QuestEditor_SaveMapToFile.def.defName == null || def.defName == "UnnamedDef")
            {
                Messages.Message("NoName".Translate(), MessageTypeDefOf.CautionInput);
                return;
            }
            if (Find.CurrentMap == null)
            {
                Messages.Message("SaveInNonEditorMap".Translate(), MessageTypeDefOf.CautionInput);
                return;
            }
            string path = Path.Combine(CQFContentPaths.Quests, "Map", QuestEditor_SaveMapToFile.def.defName + ".xml");
            LongEventHandler.QueueLongEvent((Action)(() =>
            {
                saveAction();
#if RIMWORLD_1_7
                if (!def.isPart) def.SetPanoramaBackground(this.PanoramaBackground);
#endif
                XElement defXml = QuestEditor_SaveMapToFile.def.SaveToXElement("QuestEditor_Library.CustomMapDataDef");
                new CQFContentTextExport(def.defName).Save(defXml, typeof(CustomMapDataDef), path);
                Messages.Message("SaveSucceed".Translate(path), MessageTypeDefOf.PositiveEvent);
                if (!DefDatabase<CustomMapDataDef>.AllDefsListForReading.Exists(d => d.defName == def.defName))
                {
                    DefDatabase<CustomMapDataDef>.Add(def);
                }
                def = new CustomMapDataDef() {isPart = def.isPart, destroyAllThing = def.destroyAllThing};
            }), "SaveToFile".Translate(), true, (Exception x) =>
            {
                Log.Error("Save map XML failed: " + x);
                Messages.Message("CQF_DialogGraph_Error".Translate(x.Message), MessageTypeDefOf.RejectInput);
            });
            this.saveMode = SaveMode.None;
            this.Close();
        }

        private void DrawBasicSection(ref float y, float width)
        {
            float sectionHeight = def.isPart ? 114f : 184f;
            Rect sectionRect = new Rect(0f, y, width, sectionHeight);
            CQFUIStyle.DrawMenuSection(sectionRect);
            Widgets.Label(new Rect(12f, y + 8f, width - 24f, 25f),
                "CQF_MapSave_BasicInformation".Translate().Colorize(CQFUIStyle.Accent));
            y += 38f;
            this.DrawTextRow(ref y, width, "MapDataDefName".Translate(), ref def.defName);
            this.DrawTextRow(ref y, width, "MapName".Translate(), ref def.label);
            if (!def.isPart)
            {
                def.description = Widgets.TextArea(this.DrawRowLabel(y, width, "MapDesc".Translate(), 58f), def.description);
                y += 66f;
            }
            y = sectionRect.yMax + 10f;
        }

        private void DrawGenerationSection(ref float y, float width)
        {
            Rect sectionRect = new Rect(0f, y, width, 146f);
            CQFUIStyle.DrawMenuSection(sectionRect);
            Widgets.Label(new Rect(12f, y + 8f, width - 24f, 25f),
                "CQF_MapSave_Generation".Translate().Colorize(CQFUIStyle.Accent));
            y += 38f;
            this.DrawCheckboxRow(ref y, width, "FoggedWhenPlayerEnter".Translate(), ref def.fogged);

            Rect chanceRect = new Rect(12f, y, width - 24f, 30f);
            Widgets.DrawHighlightIfMouseover(chanceRect);
            Rect chanceField = this.DrawRowLabel(y, width, "GenerationChance".Translate());
            chanceField.width += 25f;
            Widgets.TextFieldPercent(chanceField,
                ref def.commonality, ref this.buffer);
            y += 32f;

            Rect limitRect = new Rect(12f, y, width - 24f, 30f);
            Widgets.DrawHighlightIfMouseover(limitRect);
            Widgets.TextFieldNumeric(this.DrawRowLabel(y, width, "GenerationLimit".Translate()),
                ref def.generationLimit, ref this.buffer2, 0);
            TooltipHandler.TipRegion(limitRect, "GenerationLimitTip".Translate());
            y = sectionRect.yMax + 10f;
        }

        private void DrawMapContentSection(ref float y, float width)
        {
            bool drawFullMapOptions = !def.isPart;
            float sectionHeight = drawFullMapOptions ? 148f : 82f;
#if RIMWORLD_1_7
            if (drawFullMapOptions) sectionHeight += 32f;
#endif
            Rect sectionRect = new Rect(0f, y, width, sectionHeight);
            CQFUIStyle.DrawMenuSection(sectionRect);
            Widgets.Label(new Rect(12f, y + 8f, width - 24f, 25f),
                "CQF_MapSave_MapContent".Translate().Colorize(CQFUIStyle.Accent));
            y += 38f;
            this.DrawCheckboxRow(ref y, width, "CustomMapIsPart".Translate(), ref def.isPart,
                "CustomMapIsPartTip".Translate());
            if (drawFullMapOptions)
            {
#if RIMWORLD_1_7
                bool panorama = this.PanoramaBackground;
                this.DrawCheckboxRow(ref y, width, "CQF_BackgroundPlacementPanorama".Translate(), ref panorama);
                this.PanoramaBackground = panorama;
#endif
                this.DrawCheckboxRow(ref y, width, "CustomMapDestroyAllThing".Translate(), ref def.destroyAllThing,
                    "CustomMapDestroyAllThingTip".Translate());
                Rect reserveRect = new Rect(12f, y, width - 24f, 30f);
                if (CQFUIStyle.ButtonText(reserveRect,
                        "ReserveGenerationThing".Translate(def.reserveThing == null
                            ? "NoGenerate".Translate().ToString()
                            : def.reserveThing?.stuff?.label + def.reserveThing?.def?.label), false))
                {
                    this.OpenReserveThingMenu();
                }
                TooltipHandler.TipRegion(reserveRect, "ReserveGenerationThing_MapDef_Tip".Translate());
            }
            y = sectionRect.yMax + 10f;
        }

        private void DrawDataToolsSection(ref float y, float width)
        {
            Rect sectionRect = new Rect(0f, y, width, 88f);
            CQFUIStyle.DrawMenuSection(sectionRect);
            Widgets.Label(new Rect(12f, y + 8f, width - 24f, 25f),
                "CQF_MapSave_DataTools".Translate().Colorize(CQFUIStyle.Accent));
            y += 40f;
            float buttonWidth = (width - 36f) / 2f;
            Rect replaceRect = new Rect(12f, y, buttonWidth, 32f);
            if (CQFUIStyle.ButtonText(replaceRect, "ReplaceDatas".Translate(), false))
            {
                Find.WindowStack.Add(new Window_ReplaceData(def));
            }
            TooltipHandler.TipRegion(replaceRect, "ReplaceDefTip".Translate());
            if (CQFUIStyle.ButtonText(new Rect(replaceRect.xMax + 12f, y, buttonWidth, 32f),
                    "AdvancedSetting".Translate(), false))
            {
                Find.WindowStack.Add(new Dialog_MapMisc(def));
            }
            y = sectionRect.yMax + 10f;
        }

        private void DrawCheckboxRow(ref float y, float width, string label, ref bool value, string tip = "")
        {
            Rect rowRect = new Rect(12f, y, width - 24f, 30f);
            Widgets.DrawHighlightIfMouseover(rowRect);
            Rect field = this.DrawRowLabel(y, width, label);
            if (Widgets.ButtonInvisible(new Rect(18f, y + 2f, field.x - 24f, 26f)))
            {
                value = !value;
            }
            Widgets.Checkbox(new Vector2(field.xMax - 24f, field.y + 1f), ref value, 24f);
            if (!tip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rowRect, tip);
            }
            y += 32f;
        }

        private void DrawTextRow(ref float y, float width, string label, ref string value)
        {
            Rect rowRect = new Rect(12f, y, width - 24f, 30f);
            Widgets.DrawHighlightIfMouseover(rowRect);
            value = Widgets.TextField(this.DrawRowLabel(y, width, label), value);
            y += 32f;
        }

        private Rect DrawRowLabel(float y, float width, string label, float fieldHeight = 26f)
        {
            using CQFUIScope scope = new CQFUIScope();
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            float labelWidth = Mathf.Min(130f, (width - 36f) * 0.4f);
            Rect labelRect = new Rect(18f, y + 2f, labelWidth, 26f);
            Widgets.LabelEllipses(labelRect, label);
            return new Rect(labelRect.xMax + 6f, y + 2f, Mathf.Max(20f, width - labelRect.xMax - 49f), fieldHeight);
        }

        private void OpenLoadMenu()
        {
            CQFEditorTools.DrawFloatMenu(DefDatabase<CustomMapDataDef>.AllDefsListForReading.ToList(), x =>
            {
                def = x.Copy(null);
                this.buffer = (100f * x.commonality).ToString();
                def.generationLimit = x.generationLimit;
                def.thingDatas.Clear();
                def.customThings.Clear();
                def.roofRects.Clear();
                def.terrainsRect.Clear();
                def.roofs.Clear();
                def.terrains.Clear();
                def.pawns.Clear();
                def.specialSpawnPawns.Clear();
                def.lordDatas.Clear();
                def.zoneCores.Clear();
                def.generationActions.Clear();
                this.buffer2 = x.generationLimit.ToString();
            }, x => x.label);
        }

        private void OpenReserveThingMenu()
        {
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new FloatMenuOption("NoGenerate".Translate(), () => def.reserveThing = null),
                new FloatMenuOption("Select".Translate(), () =>
                {
                    def.reserveThing = new ThingData();
                    Find.WindowStack.Add(new Dialog_Select<ThingDef>(new TextureSelectDrawer<ThingDef>(
                        Designator_SpawnThing.Bespawnable, t => t.uiIcon, t => t.label, t =>
                        {
                            def.reserveThing.def = t;
                            def.reserveThing.hitPoint = t.BaseMaxHitPoints;
                            if (t.MadeFromStuff)
                            {
                                Find.WindowStack.Add(new Dialog_Select<ThingDef>(new TextureSelectDrawer<ThingDef>(
                                    GenStuff.AllowedStuffsFor(t).ToList(), s => s.uiIcon, s => s.label, s =>
                                    {
                                        def.reserveThing.stuff = s;
                                        def.reserveThing.hitPoint = (int)(t.BaseMaxHitPoints *
                                            (s.stuffProps.statFactors.Find(s2 => s2.stat == StatDefOf.MaxHitPoints)
                                                is StatModifier stat ? stat.value : 1f));
                                    }, t2 => t2.graphic?.Color ?? Color.white), "CQF_PawnEditor_SelectStuff".Translate()));
                            }
                        }, t => t.graphic?.Color ?? Color.white), "Select".Translate()));
                })
            }));
        }

        public SaveMode saveMode = SaveMode.None;
        public float y = 0f;
        public static CustomMapDataDef def = new CustomMapDataDef();
        public static readonly Texture2D arrowIcon = ContentFinder<Texture2D>.Get("UI/Icon_Arrow", true);

        private List<IntVec3> poss;
        private IntVec3 centre;
        private IntVec3 mapSize;
        private string buffer;
        private string buffer2;
        private Vector2 pos = Vector2.zero;
        private static readonly Vector2 size = new Vector2(480f, 580f);
    }
}
