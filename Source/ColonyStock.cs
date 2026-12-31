using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace BetterCELoadouts
{
    // What the current map holds, counted once per loadout window; CE pauses the game while it's open.
    internal sealed class ColonyStock
    {
        private static readonly ConditionalWeakTable<object, ColonyStock> ByDialog = new();

        // Same rule CE uses to grey out items: things on the map outside fog, minified buildings excluded.
        public readonly HashSet<ThingDef> StoredDefs = new();
        private readonly Dictionary<ThingDef, int> stored = new();
        private readonly Dictionary<ThingDef, int> carried = new();
        private readonly Dictionary<object, (int Stored, int Carried)> slotCounts = new();
        private readonly Dictionary<object, string> labels = new();
        private readonly Dictionary<object, string> tips = new();

        public static ColonyStock? For(object dialog)
        {
            return Find.CurrentMap is Map map ? ByDialog.GetValue(dialog, _ => new ColonyStock(map)) : null;
        }

        private ColonyStock(Map map)
        {
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (!thing.PositionHeld.Fogged(thing.MapHeld) && !thing.GetInnerIfMinified().def.Minifiable)
                {
                    StoredDefs.Add(thing.def);
                    Add(stored, thing);
                }
            }
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (pawn.inventory != null)
                {
                    foreach (Thing thing in pawn.inventory.innerContainer)
                    {
                        Add(carried, thing);
                    }
                }
                if (pawn.equipment != null)
                {
                    foreach (Thing thing in pawn.equipment.AllEquipmentListForReading)
                    {
                        Add(carried, thing);
                    }
                }
                if (pawn.apparel != null)
                {
                    foreach (Thing thing in pawn.apparel.WornApparel)
                    {
                        Add(carried, thing);
                    }
                }
            }
        }

        private static void Add(Dictionary<ThingDef, int> counts, Thing thing)
        {
            counts.TryGetValue(thing.def, out int count);
            counts[thing.def] = count + thing.stackCount;
        }

        private static object? Key(object slot) => (object?)CeLoadouts.SlotThing(slot) ?? CeLoadouts.SlotGeneric(slot);

        // A generic slot counts every item its filter accepts.
        private (int Stored, int Carried) Count(object key)
        {
            if (slotCounts.TryGetValue(key, out (int, int) counts))
            {
                return counts;
            }
            if (key is ThingDef def)
            {
                stored.TryGetValue(def, out int inStore);
                carried.TryGetValue(def, out int onPawns);
                counts = (inStore, onPawns);
            }
            else
            {
                Predicate<ThingDef> accepts = CeLoadouts.Filter(key);
                counts = (Sum(stored, accepts), Sum(carried, accepts));
            }
            slotCounts[key] = counts;
            return counts;
        }

        private static int Sum(Dictionary<ThingDef, int> counts, Predicate<ThingDef> accepts)
        {
            int total = 0;
            foreach (KeyValuePair<ThingDef, int> entry in counts)
            {
                if (accepts(entry.Key))
                {
                    total += entry.Value;
                }
            }
            return total;
        }

        public int Total(object slot) => Key(slot) is object key ? Count(key).Stored + Count(key).Carried : 0;

        public string? Label(object slot)
        {
            if (Key(slot) is not object key)
            {
                return null;
            }
            if (!labels.TryGetValue(key, out string? label))
            {
                (int inStore, int onPawns) = Count(key);
                labels[key] = label = (inStore + onPawns).ToString();
                tips[key] = "BetterCELoadouts_Stock".Translate(inStore + onPawns, inStore, onPawns);
            }
            return label;
        }

        public string Tip(object slot) => Label(slot) == null ? "" : tips[Key(slot)!];
    }
}
