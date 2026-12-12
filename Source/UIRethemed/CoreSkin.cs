using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BetterCELoadouts;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace BetterCELoadoutsUIRethemed
{
    [StaticConstructorOnStartup]
    public class CoreSkin : Skin
    {
        private const string PackageId = "cruesoe.betterceloadouts";
        private const string SearchControl = "BetterCELoadoutsSearch";
        private const string NoMatches = "0";
        private const float CountIconSize = 16f;

        private static readonly Texture2D PanelIcon = CoreWidgets.Icon("backpack");
        private static readonly Texture2D UsersIcon = CoreWidgets.Icon("users");
        private static readonly Texture2D CompareIcon = CoreWidgets.Icon("scales");
        private static readonly Texture2D NewIcon = CoreWidgets.Icon("plus");
        private static readonly Texture2D CopyIcon = CoreWidgets.Icon("copy");
        private static readonly Texture2D LoadIcon = CoreWidgets.Icon("folder-open");
        private static readonly Texture2D SaveIcon = CoreWidgets.Icon("floppy-disk");
        private static readonly Color DropHover = new(1f, 1f, 1f, .06f);

        // Session lifetime: translated once on first use.
        private string? searchHint;

        static CoreSkin()
        {
            Failsafe.Label(ListPart, "BetterCELoadouts_CorePart");
            Use(new CoreSkin());
        }

        public override float SearchHeight => 28f;
        public override float CountWidth => 40f;
        public override Color TooBig => Theme.ModColor(PackageId, "TooBig");

        // Drawn inside Combat Extended's slot rows, outside the list's failsafe.
        public override Color Short
        {
            get
            {
                try
                {
                    return ShortColor();
                }
                catch (Exception ex)
                {
                    FallBack(ex);
                    return ColorLibrary.RedReadable;
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Color ShortColor() => Theme.ModColor(PackageId, "Short");

        public override bool Run(string part, Action draw)
        {
            try
            {
                return Failsafe.Run(part, draw);
            }
            finally
            {
                Theme.CloseScrolls();
                Theme.Reset();
            }
        }

        public override Rect Panel(Rect rect, string title, bool dropping, out Rect titleBar)
        {
            Rect inner = CoreWidgets.Panel(rect, title, PanelIcon, out titleBar);
            if (dropping && Mouse.IsOver(titleBar))
            {
                Rounded.Fill(titleBar, DropHover, Corners.Top);
            }
            return inner;
        }

        public override void Divider(Rect panel, Rect list)
        {
        }

        public override void Search(Rect rect, QuickSearchWidget search, Action changed)
        {
            searchHint ??= "BetterCELoadouts_SearchHint".Translate();
            string text = search.filter.Text ?? "";
            if (SearchField.Draw(rect, ref text, SearchControl, searchHint, search.noResultsMatched ? NoMatches : null))
            {
                search.filter.Text = text;
                changed();
            }
        }

        public override void Empty(Rect rect, string text)
        {
            CoreWidgets.Empty(rect, text);
        }

        public override Rect BeginList(Rect outRect, ref Vector2 scroll, float height)
        {
            return Theme.BeginScroll(outRect, ref scroll, height);
        }

        public override void EndList()
        {
            Theme.EndScroll();
        }

        public override void Row(Rect row, int index, bool selected, bool target)
        {
            Rect face = new(row.x, row.y + 1f, row.width, row.height - 2f);
            CoreWidgets.ListRow(face, selected, index % 2 == 1, Theme.HighlightBlue);
            if (target)
            {
                Rounded.Border(face, Theme.HighlightYellow);
            }
        }

        public override bool DeleteButton(Rect rect, string tip)
        {
            return CoreWidgets.IconButton(rect, CoreWidgets.DeleteTex, tip);
        }

        public override bool FoldButton(Rect rect, bool collapsed)
        {
            return CoreWidgets.IconButton(rect, collapsed ? CoreWidgets.CollapsedTex : CoreWidgets.ExpandedTex, null);
        }

        public override void Name(Rect rect, string label, bool tooBig, Dictionary<string, string> truncateCache)
        {
            Theme.LabelTruncated(rect, label, TextAnchor.MiddleLeft, tooBig ? TooBig : Theme.TextBright);
        }

        public override void Count(Rect rect, string count)
        {
            float width = CountIconSize + 3f + CoreWidgets.Width(count, GameFont.Small) + 2f;
            CoreWidgets.IconText(rect.xMax - width, rect, UsersIcon, count, Theme.TextDim, CountIconSize, GameFont.Small);
        }

        public override void RowTip(Rect row, string title, string body, string full)
        {
            CoreWidgets.Tip(row, title, body);
        }

        public override string RenameField(Rect rect, string text, string control)
        {
            SearchField.TextBox(rect, ref text, control, null, int.MaxValue, TextAnchor.MiddleLeft);
            return text;
        }

        public override void Ghost(Rect rect, string label)
        {
            Rounded.Fill(rect, Theme.BGDark);
            Rounded.Border(rect, Theme.WindowOutline);
            Theme.Label(rect, label, TextAnchor.MiddleCenter, Theme.TextBright);
        }

        public override bool ListButton(Rect rect, ListAction which, string? tip, bool active)
        {
            Texture2D icon = which switch
            {
                ListAction.New => NewIcon,
                ListAction.Copy => CopyIcon,
                ListAction.Load => LoadIcon,
                _ => SaveIcon,
            };
            return CoreWidgets.Button(rect, "", icon, null, active, tip);
        }

        public override bool CompareButton(Rect rect, string label, string tip, bool active)
        {
            return CoreWidgets.Button(rect, label, CompareIcon, null, active, tip);
        }

        public override void Menu(string title, string icon, bool vanillaTitle, List<MenuEntry> entries, Func<bool> belongs)
        {
            Color warns = TooBig;
            List<ChoiceSection> sections = new();
            ChoiceSection? section = null;
            int number = 0;
            foreach (MenuEntry entry in entries)
            {
                if (section == null || entry.Section != number)
                {
                    section = new ChoiceSection();
                    sections.Add(section);
                    number = entry.Section;
                }
                section.items.Add(new ChoiceItem
                {
                    label = entry.Label,
                    action = entry.Action,
                    enabled = entry.Action != null,
                    tip = entry.Tip,
                    pawn = entry.Pawn,
                    on = entry.On,
                    value = entry.Value,
                    valueColor = entry.ValueWarns ? warns : null,
                });
            }
            Texture2D titleIcon = CoreWidgets.Icon(icon);
            Failsafe.Later(() => Find.WindowStack.Add(new ChoiceMenu(title, titleIcon, () => sections, null, belongs)));
        }

        public override void Confirm(string text, Action confirmed)
        {
            Failsafe.Later(() => CoreWidgets.Confirm(text, confirmed));
        }
    }
}
