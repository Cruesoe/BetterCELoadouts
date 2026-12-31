using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace BetterCELoadouts
{
    internal static partial class LoadoutNavigator
    {
        private const string RenameControl = "BetterCELoadoutsRenameField";

        // Window state, reset when a new window opens.
        private static object? renaming;
        private static string renameBuffer = "";
        private static bool focusRename;
        private static bool renameDrawn;

        public static bool Renaming => renaming != null;

        private static void OpenMenu(object dialog, object loadout)
        {
            List<MenuEntry> entries = new();
            if (CeLoadouts.CanAddChild)
            {
                entries.Add(new MenuEntry
                {
                    Label = "BetterCELoadouts_NewChild".Translate(),
                    Action = () =>
                    {
                        if (CeLoadouts.NewChild(loadout) is object child)
                        {
                            SetCollapsed(loadout, false);
                            CeLoadouts.Select(dialog, child);
                            StartRename(child);
                        }
                        dirty = true;
                    },
                });
            }
            if (CeLoadouts.CanRename)
            {
                entries.Add(new MenuEntry { Label = "BetterCELoadouts_Rename".Translate(), Action = () => StartRename(loadout) });
            }
            if (CeLoadouts.CanAssign && CeLoadouts.DefaultLoadout() is object fallback)
            {
                string fallbackLabel = CeLoadouts.Label(fallback);
                foreach (Pawn pawn in CeLoadouts.AssignablePawns().OrderBy(p => CeLoadouts.LoadoutOf(p) == loadout ? 0 : 1).ThenBy(p => p.LabelShortCap))
                {
                    object now = CeLoadouts.LoadoutOf(pawn) ?? fallback;
                    bool usesIt = now == loadout;
                    entries.Add(new MenuEntry
                    {
                        Label = usesIt
                            ? "BetterCELoadouts_Unassign".Translate(pawn.LabelShortCap, fallbackLabel)
                            : "BetterCELoadouts_Assign".Translate(pawn.LabelShortCap, CeLoadouts.Label(now)),
                        Action = () =>
                        {
                            CeLoadouts.Assign(pawn, usesIt ? fallback : loadout);
                            dirty = true;
                        },
                        Pawn = pawn,
                        On = usesIt,
                        Section = 1,
                    });
                }
            }
            if (entries.Count > 0)
            {
                Skin.Current.Menu(CeLoadouts.Label(loadout), "backpack", true, entries, Belongs(dialog));
            }
        }

        private static void StartRename(object loadout)
        {
            renaming = loadout;
            renameBuffer = CeLoadouts.RawLabel(loadout) ?? "";
            focusRename = true;
        }

        // Enter or a click elsewhere keeps the name, Escape drops it. A taken name is numbered as CE numbers copies.
        private static void DrawRenameField(Skin skin, Rect rect, object dialog)
        {
            renameDrawn = true;
            Event e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                CommitRename(dialog);
                e.Use();
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                renaming = null;
                UI.UnfocusCurrentControl();
                e.Use();
                return;
            }
            if (e.rawType == EventType.MouseDown && !Mouse.IsOver(rect))
            {
                CommitRename(dialog);
                return;
            }
            renameBuffer = skin.RenameField(rect, renameBuffer, RenameControl);
            if (focusRename)
            {
                GUI.FocusControl(RenameControl);
                focusRename = false;
            }
        }

        private static void CommitRename(object dialog)
        {
            object? loadout = renaming;
            renaming = null;
            UI.UnfocusCurrentControl();
            string name = renameBuffer.Trim();
            if (loadout == null || name.Length == 0 || name == CeLoadouts.RawLabel(loadout))
            {
                return;
            }
            CeLoadouts.Rename(loadout, CeLoadouts.IsUniqueLabel(name) ? name : CeLoadouts.UniqueLabel(name));
            // Reselecting refreshes CE's own name field.
            if (CeLoadouts.Current(dialog) == loadout)
            {
                CeLoadouts.Select(dialog, loadout);
            }
            dirty = true;
        }

        // Up and Down move through the list while no text field has focus.
        private static void HandleArrowKeys(object dialog, object? current, float listHeight)
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || (e.keyCode != KeyCode.UpArrow && e.keyCode != KeyCode.DownArrow)
                || Rows.Count == 0 || renaming != null || GUIUtility.keyboardControl != 0 || !Find.WindowStack.GetsInput((Window)dialog))
            {
                return;
            }
            int index = Rows.FindIndex(r => r.Loadout == current);
            index = index < 0 ? 0 : Mathf.Clamp(index + (e.keyCode == KeyCode.UpArrow ? -1 : 1), 0, Rows.Count - 1);
            CeLoadouts.Select(dialog, Rows[index].Loadout);
            float top = index * RowHeight;
            if (top < scrollPosition.y)
            {
                scrollPosition.y = top;
            }
            else if (top + RowHeight > scrollPosition.y + listHeight)
            {
                scrollPosition.y = top + RowHeight - listHeight;
            }
            e.Use();
        }
    }
}
