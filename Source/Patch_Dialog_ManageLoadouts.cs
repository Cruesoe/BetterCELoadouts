using System;
using UnityEngine;
using Verse;

namespace BetterCELoadouts
{
    internal static class Patch_Dialog_ManageLoadouts
    {
        // CE's 30px top bar plus two 6px margins.
        private const float TopBarSpace = 42f;

        public static void InitialSizePostfix(ref Vector2 __result)
        {
            __result.x = Mathf.Min(__result.x + LoadoutNavigator.Width + LoadoutNavigator.Gap, UI.screenWidth);
        }

        // While a colonist is chosen to compare with, CE's Mass and Bulk bars use theirs until the finalizer restores CE's values.
        public static void DoWindowContentsPrefix(Window __instance, ref Rect canvas, out bool __state)
        {
            __state = false;
            __instance.closeOnAccept = false;
            // The game handles Escape before the window draws, so it's let through while a loadout is being renamed.
            __instance.closeOnCancel = !LoadoutNavigator.Renaming;
            if (CeLoadouts.CanSort)
            {
                LoadoutAmmo.RefreshIfChanged(__instance);
            }
            LoadoutNavigator.Draw(new Rect(canvas.x, canvas.y, LoadoutNavigator.Width, canvas.height), __instance);
            SlotStock.StartFrame(__instance);
            if (PawnComparison.Available)
            {
                PawnComparison.Apply();
            }

            float offset = LoadoutNavigator.Width + LoadoutNavigator.Gap;
            float lift = CeLoadouts.CanManage ? TopBarSpace : 0f;
            Rect content = new(canvas.x + offset, canvas.y - lift, canvas.width - offset, canvas.height + lift);
            Widgets.BeginGroup(content);
            __state = true;
            canvas = content.AtZero();
        }

        public static Exception? DoWindowContentsFinalizer(Exception? __exception, bool __state)
        {
            if (__state)
            {
                Widgets.EndGroup();
            }
            PawnComparison.Restore();
            SlotStock.EndFrame();
            // Slot edits change a loadout's mass and bulk, so the list's fit check is redone after any click or key.
            if (Event.current.rawType is EventType.MouseDown or EventType.MouseUp or EventType.KeyDown)
            {
                LoadoutNavigator.MarkDirty();
            }
            TopBar.CopyRequested = false;
            TopBar.LoadRequested = false;
            TopBar.SaveRequested = false;
            return __exception;
        }

        // Runs after CE rebuilds its item list (on opening, switching category and filtering).
        public static void SetSourcePostfix(object __instance)
        {
            if (ColonyStock.For(__instance) is ColonyStock stock)
            {
                CeLoadouts.SortSourceByStock(__instance, stock.StoredDefs, LoadoutAmmo.For(CeLoadouts.Current(__instance)));
            }
        }
    }
}
