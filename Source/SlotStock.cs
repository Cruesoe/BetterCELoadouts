using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BetterCELoadouts
{
    // Shows how many of each slot's item the colony has, between the slot's name and CE's buttons.
    internal static class SlotStock
    {
        // CE's row: up to three 16px icons 6px apart sit left of the count field, which is where the name's rect ends.
        private const float IconsWidth = (16f + 6f) * 3f;
        private const float StockWidth = 50f;
        private const float Margin = 6f;

        private static readonly MethodInfo Label = AccessTools.Method(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(string) });

        private static readonly Dictionary<string, string> TruncateCache = new();
        private static System.WeakReference<object>? lastDialog;
        private static ColonyStock? stock;

        public static MethodInfo? Target()
        {
            return CeLoadouts.DialogType == null || !CeLoadouts.CanCountSlots ? null : AccessTools.Method(CeLoadouts.DialogType, "DrawSlot");
        }

        // CE draws the name once per slot; the slot (argument 2) is passed along.
        public static bool CanPatch(MethodBase target)
        {
            ParameterInfo[] parameters = target.GetParameters();
            return parameters.Length >= 2 && parameters[1].ParameterType.Name == "LoadoutSlot"
                && PatchProcessor.GetOriginalInstructions(target).Count(i => i.Calls(Label)) == 1;
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo draw = AccessTools.Method(typeof(SlotStock), nameof(DrawLabel));
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(Label))
                {
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_2);
                    instruction.operand = draw;
                }
                yield return instruction;
            }
        }

        // Window state, reset when DoWindowContents sees a new window.
        public static void StartFrame(object dialog)
        {
            if (lastDialog == null || !lastDialog.TryGetTarget(out object? last) || last != dialog)
            {
                lastDialog = new System.WeakReference<object>(dialog);
                TruncateCache.Clear();
            }
            stock = ColonyStock.For(dialog);
        }

        public static void EndFrame()
        {
            stock = null;
        }

        private static void DrawLabel(Rect rect, string label, object slot)
        {
            string? count = stock?.Label(slot);
            if (count == null)
            {
                Widgets.Label(rect, label);
                return;
            }

            Rect stockRect = new(rect.xMax - IconsWidth - StockWidth, rect.y, StockWidth, rect.height);
            Rect nameRect = new(rect.x, rect.y, stockRect.x - rect.x - Margin, rect.height);
            Widgets.Label(nameRect, label.Truncate(nameRect.width, TruncateCache));

            TextAnchor anchor = Text.Anchor;
            Color color = GUI.color;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = color * (stock!.Total(slot) < CeLoadouts.SlotCount(slot) ? ColorLibrary.RedReadable : Color.grey);
            Widgets.Label(stockRect, count);
            GUI.color = color;
            Text.Anchor = anchor;
            TooltipHandler.TipRegion(stockRect, stock.Tip(slot));
        }
    }
}
