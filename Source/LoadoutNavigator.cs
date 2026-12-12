using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BetterCELoadouts
{
    // Dropping a loadout on another makes it a child; on the header or empty space, top-level.
    internal static partial class LoadoutNavigator
    {
        public const float Width = 220f;
        public const float Gap = 12f;

        // Match CE's dialog.
        private const float HeaderHeight = 30f;
        private const float Margin = 6f;
        private const float RowHeight = 28f;
        private const float Indent = 14f;
        private const float ToggleSize = 18f;
        private const float DragThreshold = 6f;
        private const float DeleteSize = 16f;

        // Collapsed parents, held weakly so loadouts from earlier games are let go.
        private static readonly ConditionalWeakTable<object, object> Collapsed = new();

        // Window state, reset when a new window opens.
        private static System.WeakReference<object>? lastDialog;
        private static Vector2 scrollPosition;
        private static object? pressed;
        private static string pressedLabel = "";
        private static Vector2 pressPosition;
        private static bool dragging;
        private static float ghostWidth;
        private static readonly QuickSearchWidget Search = new();

        // Set for each frame's draw, so the skin runs it without a new delegate.
        private static Rect drawRect;
        private static object? drawDialog;
        private static readonly Action DrawFrame = DrawCurrent;

        // Fixed text, translated when a window opens.
        private static string headerText = "";
        private static string dropText = "";
        private static string noLoadoutsText = "";
        private static string newTip = "";
        private static string copyTip = "";
        private static string selectToCopyTip = "";
        private static string ceLoadTip = "";
        private static string ceSaveTip = "";
        private static string nothingToSaveTip = "";
        private static string deleteTip = "";
        private static string rowHint = "";

        public static void Draw(Rect rect, object dialog)
        {
            drawRect = rect;
            drawDialog = dialog;
            try
            {
                if (!Skin.Current.Run(Skin.ListPart, DrawFrame))
                {
                    Skin.FallBack(null);
                }
            }
            finally
            {
                drawDialog = null;
            }
        }

        private static void DrawCurrent()
        {
            Rect rect = drawRect;
            object dialog = drawDialog!;
            Skin skin = Skin.Current;
            Text.Font = GameFont.Small;
            Event e = Event.current;
            if (lastDialog == null || !lastDialog.TryGetTarget(out object? last) || last != dialog)
            {
                StartWindow(dialog);
            }
            if (e.rawType == EventType.MouseDown)
            {
                pressed = null;
                dragging = false;
            }

            bool canManage = CeLoadouts.CanManage;
            object? current = CeLoadouts.Current(dialog);
            RefreshRows(current, canManage);

            bool clearingParent = dragging && pressed != null && CeLoadouts.Parent(pressed) != null;
            Rect body = skin.Panel(rect, clearingParent ? dropText : headerText, clearingParent, out Rect headerRect);
            Rect controlsRect = new(body.x, body.yMax - HeaderHeight, body.width, HeaderHeight);
            float listBottom = canManage ? controlsRect.y - Margin : body.yMax;
            if (PawnComparison.Available)
            {
                Rect compareRect = new(body.x, listBottom - HeaderHeight, body.width, HeaderHeight);
                PawnComparison.DrawButton(compareRect, dialog, current);
                listBottom = compareRect.y - Margin;
            }
            Rect searchRect = new(body.x, body.y, body.width, skin.SearchHeight);
            skin.Search(searchRect, Search, MarkDirty);
            Rect listRect = new(body.x, searchRect.yMax + Margin, body.width, listBottom - searchRect.yMax - Margin);
            if (canManage)
            {
                DrawControls(controlsRect, dialog, current != null);
            }
            bool canReparent = CeLoadouts.CanReparent;

            if (Rows.Count == 0)
            {
                renaming = null;
                if (!anyLoadouts)
                {
                    skin.Empty(listRect, noLoadoutsText);
                }
                return;
            }
            HandleArrowKeys(dialog, current, listRect.height);

            bool overHeader = Mouse.IsOver(headerRect);
            bool overList = Mouse.IsOver(listRect);
            Rect viewRect = skin.BeginList(listRect, ref scrollPosition, Rows.Count * RowHeight);
            renameDrawn = false;
            object? hovered = null;
            int hoveredIndex = Mathf.FloorToInt(e.mousePosition.y / RowHeight);
            if (overList && hoveredIndex >= 0 && hoveredIndex < Rows.Count)
            {
                hovered = Rows[hoveredIndex].Loadout;
            }
            object? target = dragging && hovered != null && CeLoadouts.CanBeParent(pressed!, hovered) ? hovered : null;

            for (int i = 0; i < Rows.Count; i++)
            {
                DrawRow(skin, new Rect(0f, i * RowHeight, viewRect.width, RowHeight), Rows[i], i, dialog, current, target, canManage);
            }

            if (pressed != null && canReparent && !dragging && e.type == EventType.MouseDrag && (e.mousePosition - pressPosition).magnitude > DragThreshold)
            {
                dragging = true;
                ghostWidth = Text.CalcSize(pressedLabel).x + Margin * 2;
            }
            skin.EndList();
            if (!renameDrawn && e.type == EventType.Repaint)
            {
                renaming = null;
            }

            if (pressed != null && e.rawType == EventType.MouseUp)
            {
                if (dragging)
                {
                    Drop(pressed, target, overHeader || (overList && hovered == null));
                }
                else if (hovered == pressed && pressed != current)
                {
                    CeLoadouts.Select(dialog, pressed);
                }
                pressed = null;
                dragging = false;
                e.Use();
            }

            if (dragging && pressed != null)
            {
                Vector2 mouse = e.mousePosition;
                skin.Ghost(new Rect(mouse.x + 12f, mouse.y - RowHeight / 2f, ghostWidth, RowHeight), pressedLabel);
            }
            skin.Divider(rect, listRect);
        }

        private static void StartWindow(object dialog)
        {
            lastDialog = new System.WeakReference<object>(dialog);
            scrollPosition = Vector2.zero;
            pressed = null;
            dragging = false;
            dirty = true;
            renaming = null;
            Search.Reset();
            TruncateCache.Clear();

            headerText = "CE_Loadouts".Translate();
            dropText = "BetterCELoadouts_DropToClearParent".Translate();
            noLoadoutsText = "CE_NoLoadouts".Translate();
            newTip = "CE_NewLoadout".Translate();
            copyTip = "CE_CopyLoadout".Translate();
            selectToCopyTip = "BetterCELoadouts_SelectToCopy".Translate();
            ceLoadTip = "CE_LoadLoadout".Translate();
            ceSaveTip = "CE_SaveLoadout".Translate();
            nothingToSaveTip = "BetterCELoadouts_NothingToSave".Translate();
            deleteTip = "CE_DeleteLoadout".Translate();
            rowHint = CeLoadouts.CanRename ? "BetterCELoadouts_RowHint".Translate() : "";
        }

        private static void DrawControls(Rect row, object dialog, bool hasLoadout)
        {
            Skin skin = Skin.Current;
            float width = (row.width - Margin * 3) / 4f;
            Rect newRect = new(row.x, row.y, width, row.height);
            Rect copyRect = new(newRect.xMax + Margin, row.y, width, row.height);
            Rect loadRect = new(copyRect.xMax + Margin, row.y, width, row.height);
            Rect saveRect = new(loadRect.xMax + Margin, row.y, width, row.height);

            if (skin.ListButton(newRect, ListAction.New, newTip, true) && CeLoadouts.New() is object created)
            {
                CeLoadouts.Select(dialog, created);
            }
            if (skin.ListButton(copyRect, ListAction.Copy, hasLoadout ? copyTip : selectToCopyTip, hasLoadout))
            {
                TopBar.CopyRequested = true;
            }

            // With sets, Load and Save open a menu, so they need no tooltip of their own.
            bool sets = LoadoutSets.Available;
            if (skin.ListButton(loadRect, ListAction.Load, sets ? null : ceLoadTip, true))
            {
                if (sets)
                {
                    skin.Menu(ceLoadTip, "folder-open", false, new List<MenuEntry>
                    {
                        new() { Label = "BetterCELoadouts_LoadOne".Translate(), Action = () => TopBar.LoadRequested = true },
                        new() { Label = "BetterCELoadouts_LoadAll".Translate(), Action = LoadoutSets.LoadAll },
                    }, Belongs(dialog));
                }
                else
                {
                    TopBar.LoadRequested = true;
                }
            }

            // With sets, Save is available whenever there's a loadout in the list; saving just the selected one needs a selection.
            bool canSave = sets ? anyLoadouts : hasLoadout;
            string? saveTip = !canSave ? nothingToSaveTip : sets ? null : ceSaveTip;
            if (skin.ListButton(saveRect, ListAction.Save, saveTip, canSave))
            {
                if (sets)
                {
                    skin.Menu(ceSaveTip, "floppy-disk", false, new List<MenuEntry>
                    {
                        new()
                        {
                            Label = "BetterCELoadouts_SaveOne".Translate(),
                            Action = hasLoadout ? () => TopBar.SaveRequested = true : null,
                            Tip = hasLoadout ? null : "BetterCELoadouts_SelectToSave".Translate().ToString(),
                        },
                        new() { Label = "BetterCELoadouts_SaveAll".Translate(), Action = LoadoutSets.SaveAll },
                    }, Belongs(dialog));
                }
                else
                {
                    TopBar.SaveRequested = true;
                }
            }
        }

        // Menus opened from the window close with it.
        public static Func<bool> Belongs(object dialog)
        {
            Window window = (Window)dialog;
            return () => Find.WindowStack.IsOpen(window);
        }

        private static void DrawRow(Skin skin, Rect row, Row entry, int index, object dialog, object? current, object? target, bool canManage)
        {
            skin.Row(row, index, entry.Loadout == current, entry.Loadout == target);

            Rect deleteRect = new(row.x + Margin, row.y + (row.height - DeleteSize) / 2f, DeleteSize, DeleteSize);
            if (entry.Deletable && skin.DeleteButton(deleteRect, deleteTip))
            {
                ConfirmDelete(dialog, entry.Loadout);
            }

            float x = row.x + Margin + (canManage ? DeleteSize + Margin : 0f) + entry.Depth * Indent;
            Rect toggleRect = new(x, row.y + (row.height - ToggleSize) / 2f, ToggleSize, ToggleSize);
            if (entry.HasChildren)
            {
                bool collapsed = IsCollapsed(entry.Loadout);
                if (skin.FoldButton(toggleRect, collapsed))
                {
                    SetCollapsed(entry.Loadout, !collapsed);
                }
            }
            x += ToggleSize + Margin;

            float countWidth = skin.CountWidth;
            Rect countRect = new(row.xMax - countWidth - Margin, row.y, countWidth, row.height);
            Rect labelRect = new(x, row.y, countRect.x - x - Margin, row.height);

            if (entry.Loadout == renaming)
            {
                DrawRenameField(skin, labelRect, dialog);
            }
            else
            {
                skin.Name(labelRect, entry.Label, entry.TooBig, TruncateCache);
            }
            if (entry.Pawns.Length > 0)
            {
                skin.Count(countRect, entry.Pawns);
            }

            Event e = Event.current;
            if (pressed == null && Mouse.IsOver(row))
            {
                skin.RowTip(row, entry.Label, entry.TipBody, entry.Tooltip);
            }
            if (e.type == EventType.MouseDown && e.button == 1 && Mouse.IsOver(row))
            {
                OpenMenu(dialog, entry.Loadout);
                e.Use();
            }
            if (e.type == EventType.MouseDown && e.button == 0 && Mouse.IsOver(row) && entry.Loadout != renaming
                && !(entry.HasChildren && Mouse.IsOver(toggleRect)) && !(entry.Deletable && Mouse.IsOver(deleteRect)))
            {
                UI.UnfocusCurrentControl();
                if (e.clickCount == 2 && CeLoadouts.CanRename)
                {
                    StartRename(entry.Loadout);
                    e.Use();
                    return;
                }
                pressed = entry.Loadout;
                pressedLabel = entry.Label;
                pressPosition = e.mousePosition;
                e.Use();
            }
        }

        // CE's delete moves the loadout's colonists to the default loadout.
        private static void ConfirmDelete(object dialog, object loadout)
        {
            Skin.Current.Confirm("BetterCELoadouts_ConfirmDelete".Translate(CeLoadouts.Label(loadout)), () =>
            {
                if (CeLoadouts.Current(dialog) == loadout)
                {
                    CeLoadouts.Select(dialog, null);
                }
                // CE keeps a cached parent after it's deleted, so children are made top-level first.
                foreach (object child in CeLoadouts.Loadouts())
                {
                    if (CeLoadouts.Parent(child) == loadout)
                    {
                        CeLoadouts.SetParent(child, null);
                    }
                }
                CeLoadouts.Remove(loadout);
                dirty = true;
            });
        }

        private static void Drop(object loadout, object? target, bool toTopLevel)
        {
            if (target != null && CeLoadouts.Parent(loadout) != target)
            {
                CeLoadouts.SetParent(loadout, target);
                SetCollapsed(target, false);
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
            }
            else if (target == null && toTopLevel && CeLoadouts.Parent(loadout) != null)
            {
                CeLoadouts.SetParent(loadout, null);
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
            }
            dirty = true;
        }

        private static bool IsCollapsed(object loadout) => Collapsed.TryGetValue(loadout, out _);

        private static void SetCollapsed(object loadout, bool collapsed)
        {
            Collapsed.Remove(loadout);
            if (collapsed)
            {
                Collapsed.Add(loadout, loadout);
            }
            dirty = true;
        }
    }
}
