using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BetterCELoadouts
{
    // Adds an "Any melee weapon" entry to Combat Extended's generic loadout items.
    internal static class MeleeGeneric
    {
        // Written into saves and exported loadouts.
        private const string DefName = "BetterCELoadouts_AnyMeleeWeapon";

        private static readonly Type? GenericType = AccessTools.TypeByName("CombatExtended.LoadoutGenericDef");
        private static readonly FieldInfo? LambdaField = Field("_lambda");
        private static readonly FieldInfo? RequestGroupField = Field("thingRequestGroup");
        private static readonly FieldInfo? CountTypeField = Field("defaultCountType");
        private static readonly MethodInfo? GiveShortHash = AccessTools.Method(typeof(ShortHashGiver), "GiveShortHash",
            new[] { typeof(Def), typeof(Type), typeof(HashSet<ushort>) });

        private static FieldInfo? Field(string name) => GenericType == null ? null : AccessTools.Field(GenericType, name);

        public static bool TryRegister()
        {
            if (GenericType == null || LambdaField?.FieldType != typeof(Predicate<ThingDef>) || RequestGroupField == null
                || CountTypeField?.FieldType.IsEnum != true || !Enum.IsDefined(CountTypeField.FieldType, "pickupDrop") || GiveShortHash == null)
            {
                return false;
            }

            // CE adds its own generic items in this constructor, which may not have run yet.
            RuntimeHelpers.RunClassConstructor(GenericType.TypeHandle);

            Def def = (Def)Activator.CreateInstance(GenericType)!;
            def.defName = DefName;
            def.label = "BetterCELoadouts_AnyMeleeWeapon".Translate();
            LambdaField.SetValue(def, (Predicate<ThingDef>)IsMeleeWeapon);
            RequestGroupField.SetValue(def, ThingRequestGroup.Weapon);
            CountTypeField.SetValue(def, Enum.Parse(CountTypeField.FieldType, "pickupDrop"));

            HashSet<ushort> taken = new(GenDefDatabase.GetAllDefsInDatabaseForDef(GenericType).Select(d => d.shortHash));
            GiveShortHash.Invoke(null, new object[] { def, GenericType, taken });
            Type database = typeof(DefDatabase<>).MakeGenericType(GenericType);
            AccessTools.Method(database, "Add", new[] { GenericType }).Invoke(null, new object[] { def });
            AccessTools.Method(database, "InitializeShortHashDictionary").Invoke(null, null);
            return true;
        }

        // The category check leaves out items such as logs and beer, which the game also counts as melee weapons.
        private static bool IsMeleeWeapon(ThingDef def) =>
            def != null && def.IsMeleeWeapon && def.IsWithinCategory(ThingCategoryDefOf.Weapons);
    }
}
