using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BetterCELoadouts
{
    // The vanilla look; the UI Rethemed add-on replaces Current with its own skin when UI Rethemed - Core is active.
    public class Skin
    {
        public const string ListPart = "LoadoutList";
        private const float HeaderHeight = 30f;
        private const float Margin = 6f;
        private const float IconSize = 20f;
        private const float ScrollBar = 16f;

        private static readonly Skin Vanilla = new();
        private static readonly Texture2D DarkBackground = SolidColorMaterials.NewSolidColorTexture(0f, 0f, 0f, .2f);
        private static readonly Color GhostBackground = new(0f, 0f, 0f, .6f);

        public static Skin Current { get; private set; } = Vanilla;

        public static void Use(Skin skin) => Current = skin;

        public static void FallBack(Exception? cause)
        {
            if (Current == Vanilla)
            {
                return;
            }
            Current = Vanilla;
            LoadoutNavigator.MarkDirty();
            Log.Warning("[Better CE Loadouts] The UI Rethemed look failed; using the vanilla look for this session." + (cause == null ? "" : " " + cause));
        }

        public virtual float SearchHeight => 24f;
        public virtual float CountWidth => 30f;
        public virtual Color TooBig => ColorLibrary.RedReadable;
        public virtual Color Short => ColorLibrary.RedReadable;

        // Returns false when the part failed and the vanilla look should take over.
        public virtual bool Run(string part, Action draw)
        {
            draw();
            return true;
        }

        // Draws the panel and returns the room inside it, below its title bar.
        public virtual Rect Panel(Rect rect, string title, bool dropping, out Rect titleBar)
        {
            titleBar = new Rect(rect.x, rect.y, rect.width, HeaderHeight);
            Text.Anchor = TextAnchor.MiddleLeft;
            if (dropping)
            {
                if (Mouse.IsOver(titleBar))
                {
                    Widgets.DrawHighlight(titleBar);
                }
                GUI.color = Color.grey;
            }
            Widgets.Label(titleBar, title);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            return new Rect(rect.x, titleBar.yMax + Margin, rect.width, rect.yMax - titleBar.yMax - Margin);
        }

        public virtual void Divider(Rect panel, Rect list)
        {
            Widgets.DrawLineVertical(panel.xMax + LoadoutNavigator.Gap / 2f, list.y, list.height);
        }

        public virtual void Search(Rect rect, QuickSearchWidget search, Action changed)
        {
            search.OnGUI(rect, changed);
        }

        public virtual void Empty(Rect rect, string text)
        {
            GUI.color = Color.grey;
            Widgets.Label(rect, text);
            GUI.color = Color.white;
        }

        public virtual Rect BeginList(Rect outRect, ref Vector2 scroll, float height)
        {
            Rect view = new(0f, 0f, outRect.width, height);
            if (height > outRect.height)
            {
                view.width -= ScrollBar;
            }
            Widgets.BeginScrollView(outRect, ref scroll, view);
            return view;
        }

        public virtual void EndList()
        {
            Widgets.EndScrollView();
        }

        public virtual void Row(Rect row, int index, bool selected, bool target)
        {
            if (index % 2 == 0)
            {
                GUI.DrawTexture(row, DarkBackground);
            }
            if (selected)
            {
                Widgets.DrawHighlightSelected(row);
            }
            if (target)
            {
                Widgets.DrawBox(row);
            }
            Widgets.DrawHighlightIfMouseover(row);
        }

        public virtual bool DeleteButton(Rect rect, string tip)
        {
            bool clicked = Widgets.ButtonImage(rect, TexButton.Delete);
            if (Mouse.IsOver(rect))
            {
                TooltipHandler.TipRegion(rect, tip);
            }
            return clicked;
        }

        public virtual bool FoldButton(Rect rect, bool collapsed)
        {
            return Widgets.ButtonImage(rect, collapsed ? TexButton.Reveal : TexButton.Collapse);
        }

        public virtual void Name(Rect rect, string label, bool tooBig, Dictionary<string, string> truncateCache)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            GUI.color = tooBig ? TooBig : Color.white;
            Widgets.Label(rect, label.Truncate(rect.width, truncateCache));
            GUI.color = Color.white;
            Text.WordWrap = true;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        public virtual void Count(Rect rect, string count)
        {
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = Color.grey;
            Widgets.Label(rect, count);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        public virtual void RowTip(Rect row, string title, string body, string full)
        {
            TooltipHandler.TipRegion(row, full);
        }

        public virtual string RenameField(Rect rect, string text, string control)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.SetNextControlName(control);
            string result = Widgets.TextField(rect, text);
            Text.Anchor = TextAnchor.UpperLeft;
            return result;
        }

        public virtual void Ghost(Rect rect, string label)
        {
            Widgets.DrawBoxSolid(rect, GhostBackground);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect, label);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        public virtual bool ListButton(Rect rect, ListAction which, string? tip, bool active)
        {
            bool clicked = Widgets.ButtonText(rect, "", true, true, active);
            Rect iconRect = new(rect.center.x - IconSize / 2f, rect.center.y - IconSize / 2f, IconSize, IconSize);
            GUI.color = active ? Color.white : Color.grey;
            GUI.DrawTexture(iconRect, VanillaIcons.For(which));
            GUI.color = Color.white;
            if (tip != null)
            {
                TooltipHandler.TipRegion(rect, tip);
            }
            return clicked;
        }

        public virtual bool CompareButton(Rect rect, string label, string tip, bool active)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            bool clicked = Widgets.ButtonText(rect, label, true, true, active);
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(rect, tip);
            return clicked;
        }

        // The vanilla menu shows the title only when vanillaTitle is set; icon names a UI Rethemed icon.
        public virtual void Menu(string title, string icon, bool vanillaTitle, List<MenuEntry> entries, Func<bool> belongs)
        {
            List<FloatMenuOption> options = new(entries.Count);
            foreach (MenuEntry entry in entries)
            {
                string label = entry.Value == null ? entry.Label : "BetterCELoadouts_CompareOption".Translate(entry.Label, entry.Value).ToString();
                FloatMenuOption option = new(label, entry.Action);
                if (entry.Tip != null)
                {
                    option.tooltip = new TipSignal(entry.Tip);
                }
                options.Add(option);
            }
            Find.WindowStack.Add(vanillaTitle ? new FloatMenu(options, title) : new FloatMenu(options));
        }

        public virtual void Confirm(string text, Action confirmed)
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, confirmed, true));
        }

        [StaticConstructorOnStartup]
        private static class VanillaIcons
        {
            private static readonly Texture2D New = ContentFinder<Texture2D>.Get("UI/BetterCELoadouts_New");
            private static readonly Texture2D Copy = ContentFinder<Texture2D>.Get("UI/BetterCELoadouts_Copy");
            private static readonly Texture2D Load = ContentFinder<Texture2D>.Get("UI/BetterCELoadouts_Load");
            private static readonly Texture2D Save = ContentFinder<Texture2D>.Get("UI/BetterCELoadouts_Save");

            public static Texture2D For(ListAction which) => which switch
            {
                ListAction.New => New,
                ListAction.Copy => Copy,
                ListAction.Load => Load,
                _ => Save,
            };
        }
    }
}
