using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace QuestEditor_Library
{
    public class Dialog_SelectDialogImage : Window
    {
        public Dialog_SelectDialogImage(Action<string> selectAction, string? currentPath = null)
            : this(selectAction, currentPath, "DialogImage_Title".Translate(), false) { }

        private Dialog_SelectDialogImage(Action<string> selectAction, string? currentPath, string title, bool allTextures)
        {
            this.selectAction = selectAction;
            this.currentPath = currentPath;
            this.title = title;
            this.forcePause = true;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = false;
            this.doCloseX = true;
            this.images = allTextures ? LoadedModManager.RunningModsListForReading
                .SelectMany(mod => mod.GetContentHolder<Texture2D>().contentList.Keys.Select(path =>
                    new DialogImageResource(mod.Name, mod.PackageIdPlayerFacing, path, Path.GetFileName(path))))
                .OrderBy(image => image.modName).ThenBy(image => image.path).ToList() : LoadImages();
            this.modNames = this.images.Select(x => x.modName).Distinct().OrderBy(x => x).ToList();
            this.UpdateFilteredImages();
        }

        public override Vector2 InitialSize => new Vector2(900f, 700f);

        internal static void DrawPathField(Rect row, string label, string? path, Action<string> select)
        {
            float labelWidth = Mathf.Min(150f, row.width * 0.38f);
            Widgets.Label(new Rect(row.x, row.y, labelWidth, row.height), label);
            Rect icon = new(row.x + labelWidth, row.y, row.height, row.height);
            if (!path.NullOrEmpty() && ContentFinder<Texture2D>.Get(path!, false) is { } texture)
                Widgets.DrawTextureFitted(icon, texture, 1f);
            float buttonWidth = Mathf.Min(72f, Mathf.Max(44f, row.width * 0.18f));
            Rect button = new(row.xMax - buttonWidth, row.y, buttonWidth, row.height);
            if (Widgets.ButtonInvisible(icon) || CQFUIStyle.ButtonText(button, "Select".Translate(), false))
                Find.WindowStack.Add(new Dialog_SelectDialogImage(select, path ?? string.Empty, label, true));
            TooltipHandler.TipRegion(icon, path.NullOrEmpty() ? label : path);
            Rect field = new(icon.xMax + 4f, row.y, Mathf.Max(0f, button.x - icon.xMax - 8f), row.height);
            string edited = Widgets.TextField(field, path ?? string.Empty);
            if (edited != (path ?? string.Empty)) select(edited);
        }

        public override void DoWindowContents(Rect inRect)
        {
            using CQFUIScope cqfUIScope = new CQFUIScope(inRect.width, inRect.height);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, Mathf.Max(0f, inRect.width - 30f), 35f), this.title);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, 40f, 80f, 25f), "DialogImage_Mod".Translate());
            if (CQFUIStyle.ButtonText(new Rect(85f, 40f, Mathf.Max(40f, Mathf.Min(260f, inRect.width - 85f)), 25f), this.selectedMod.NullOrEmpty() ? "DialogImage_All".Translate() : this.selectedMod, false))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption("DialogImage_All".Translate(), () =>
                    {
                        this.selectedMod = string.Empty;
                        this.UpdateFilteredImages();
                    })
                };
                this.modNames.ForEach(x => options.Add(new FloatMenuOption(x, () =>
                {
                    this.selectedMod = x;
                    this.UpdateFilteredImages();
                })));
                Find.WindowStack.Add(new FloatMenu(options));
            }

            float searchY = inRect.width < 760f ? 75f : 40f;
            float searchX = inRect.width < 760f ? 0f : 360f;
            Widgets.Label(new Rect(searchX, searchY, 60f, 25f), "DialogImage_Search".Translate());
            string text = Widgets.TextField(new Rect(searchX + 65f, searchY, Mathf.Max(40f, inRect.width - searchX - 65f), 25f), this.searchTerm);
            if (text != this.searchTerm)
            {
                this.searchTerm = text;
                this.UpdateFilteredImages();
            }

            float top = searchY + 35f;
            float contentWidth = inRect.width - 16f;
            float visibleHeight = inRect.height - top;
            float viewHeight = Mathf.Max(visibleHeight, this.contentHeight);
            Widgets.BeginScrollView(new Rect(0f, top, inRect.width, visibleHeight), ref this.scrollPosition, new Rect(0f, 0f, contentWidth, viewHeight));
            using CQFUIScope contentScope = new CQFUIScope(contentWidth);
            float visibleTop = this.scrollPosition.y;
            float visibleBottom = visibleTop + visibleHeight;
            foreach ((DialogImageResource image, float y, bool startsGroup) in this.filteredImages)
            {
                if (y - 30f > visibleBottom) break;
                if (y + 60f < visibleTop) continue;
                if (startsGroup)
                    Widgets.Label(new Rect(0f, y - 30f, contentWidth, 25f), image.modName.Colorize(CQFUIStyle.Accent));

                Rect rowRect = new Rect(0f, y, contentWidth, 60f);
                if (image.path == this.currentPath)
                {
                    CQFUIStyle.DrawHighlightSelected(rowRect);
                }

                Texture2D texture = ContentFinder<Texture2D>.Get(image.path, false);
                Rect imageRect = new Rect(0f, y, 60f, 60f);
                if (texture != null)
                {
                    Widgets.DrawTextureFitted(imageRect, texture, 1f);
                }

                if (Widgets.ButtonInvisible(rowRect))
                {
                    this.selectAction(image.path);
                    this.Close();
                }

                Widgets.Label(new Rect(70f, y, contentWidth - 80f, 25f), image.fileName);
                Widgets.Label(new Rect(70f, y + 28f, contentWidth - 80f, 25f), image.packageId);
                TooltipHandler.TipRegion(rowRect, image.modName + "\n" + image.packageId + "\n" + image.path);
            }
            Widgets.EndScrollView();
        }

        private List<DialogImageResource> LoadImages()
        {
            List<DialogImageResource> result = new List<DialogImageResource>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
            {
                string dir = Path.Combine(mod.RootDir, "Textures", "UI", "CQF", "DialogImage");
                if (!Directory.Exists(dir))
                {
                    continue;
                }

                foreach (string file in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
                    {
                        continue;
                    }

                    string relativePath = file.Substring(dir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string withoutExtension = Path.Combine("UI", "CQF", "DialogImage", Path.ChangeExtension(relativePath, null) ?? string.Empty).Replace("\\", "/");
                    result.Add(new DialogImageResource(mod.Name, mod.PackageIdPlayerFacing, withoutExtension, Path.GetFileNameWithoutExtension(file)));
                }
            }

            return result.OrderBy(x => x.modName).ThenBy(x => x.path).ToList();
        }

        private void UpdateFilteredImages()
        {
            this.filteredImages.Clear();
            this.scrollPosition = Vector2.zero;
            float y = 0f;
            string? lastMod = null;
            foreach (DialogImageResource image in this.images)
            {
                if ((!this.selectedMod.NullOrEmpty() && image.modName != this.selectedMod) ||
                    (!this.searchTerm.NullOrEmpty() && image.path.IndexOf(this.searchTerm, StringComparison.OrdinalIgnoreCase) < 0))
                    continue;
                bool startsGroup = image.modName != lastMod;
                if (startsGroup) y += 30f;
                this.filteredImages.Add((image, y, startsGroup));
                y += 65f;
                lastMod = image.modName;
            }
            this.contentHeight = y + 10f;
        }

        private readonly Action<string> selectAction;
        private readonly string? currentPath;
        private readonly string title;
        private readonly List<DialogImageResource> images;
        private readonly List<string> modNames;
        private readonly List<(DialogImageResource Image, float Y, bool StartsGroup)> filteredImages = new();
        private string selectedMod = string.Empty;
        private string searchTerm = string.Empty;
        private Vector2 scrollPosition;
        private float contentHeight;
    }

    public class DialogImageResource
    {
        public DialogImageResource(string modName, string packageId, string path, string fileName)
        {
            this.modName = modName;
            this.packageId = packageId;
            this.path = path;
            this.fileName = fileName;
        }

        public string modName;
        public string packageId;
        public string path;
        public string fileName;
    }
}
