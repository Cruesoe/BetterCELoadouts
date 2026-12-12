using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BetterCELoadouts
{
    internal static partial class LoadoutNavigator
    {
        private readonly struct Row
        {
            public readonly object Loadout;
            public readonly string Label;
            public readonly int Depth;
            public readonly bool HasChildren;
            public readonly bool Deletable;
            public readonly bool TooBig;
            public readonly string Pawns;
            public readonly string TipBody;
            public readonly string Tooltip;

            public Row(object loadout, string label, int depth, bool hasChildren, bool deletable, bool tooBig, string pawns, string tipBody)
            {
                Loadout = loadout;
                Label = label;
                Depth = depth;
                HasChildren = hasChildren;
                Deletable = deletable;
                TooBig = tooBig;
                Pawns = pawns;
                TipBody = tipBody;
                Tooltip = label + "\n" + tipBody;
            }
        }

        // Rows for the open window, rebuilt when it opens, the loadouts change, or after a click or key press.
        private static readonly List<Row> Rows = new();
        private static readonly Dictionary<string, string> TruncateCache = new();
        private static bool dirty = true;
        private static bool anyLoadouts;
        private static int lastCount = -1;
        private static object? lastCurrent;
        private static string? lastLabel;
        private static object? lastParent;
        private static int lastComparison;

        // Only set while BuildRows runs.
        private static Dictionary<object, List<object>> buildChildren = new();
        private static Dictionary<object, bool>? buildVisible;

        public static void MarkDirty() => dirty = true;

        private static void RefreshRows(object? current, bool canManage)
        {
            int count = CeLoadouts.Count();
            string? label = current == null ? null : CeLoadouts.RawLabel(current);
            object? parent = current == null ? null : CeLoadouts.Parent(current);
            int comparison = PawnComparison.Version;
            if (!dirty && count == lastCount && current == lastCurrent && ReferenceEquals(label, lastLabel) && parent == lastParent && comparison == lastComparison)
            {
                return;
            }
            dirty = false;
            lastCount = count;
            lastCurrent = current;
            lastLabel = label;
            lastParent = parent;
            lastComparison = comparison;

            List<object> loadouts = CeLoadouts.Loadouts();
            anyLoadouts = loadouts.Count > 0;
            TruncateCache.Clear();
            BuildRows(loadouts, canManage, CeLoadouts.PawnsByLoadout());
            Search.noResultsMatched = Search.filter.Active && Rows.Count == 0;
        }

        // Depth-first, skipping the children of collapsed parents; a search shows matches and their parents, expanded.
        private static void BuildRows(List<object> loadouts, bool canManage, Dictionary<object, List<Pawn>> pawns)
        {
            HashSet<object> known = new(loadouts);
            buildChildren = new Dictionary<object, List<object>>();
            buildVisible = Search.filter.Active ? new Dictionary<object, bool>() : null;
            List<object> roots = new();
            foreach (object loadout in loadouts)
            {
                object? parent = CeLoadouts.Parent(loadout);
                if (parent != null && known.Contains(parent))
                {
                    if (!buildChildren.TryGetValue(parent, out List<object>? list))
                    {
                        buildChildren[parent] = list = new List<object>();
                    }
                    list.Add(loadout);
                }
                else
                {
                    roots.Add(loadout);
                }
            }

            Rows.Clear();
            foreach (object root in roots)
            {
                AddRows(root, 0, canManage, pawns);
            }
            buildChildren = new Dictionary<object, List<object>>();
            buildVisible = null;
        }

        private static bool Visible(object loadout)
        {
            if (buildVisible == null)
            {
                return true;
            }
            if (!buildVisible.TryGetValue(loadout, out bool visible))
            {
                visible = Search.filter.Matches(CeLoadouts.Label(loadout))
                    || (buildChildren.TryGetValue(loadout, out List<object>? kids) && kids.Any(Visible));
                buildVisible[loadout] = visible;
            }
            return visible;
        }

        private static void AddRows(object loadout, int depth, bool canManage, Dictionary<object, List<Pawn>> pawns)
        {
            if (!Visible(loadout))
            {
                return;
            }
            buildChildren.TryGetValue(loadout, out List<object>? kids);
            pawns.TryGetValue(loadout, out List<Pawn>? users);
            string label = CeLoadouts.Label(loadout);
            string? warning = PawnComparison.Available ? PawnComparison.FitWarning(loadout) : null;
            int userCount = users?.Count ?? 0;
            Rows.Add(new Row(loadout, label, depth, kids != null, canManage && CeLoadouts.CanBeDeleted(loadout), warning != null,
                userCount > 0 ? userCount.ToString() : "", TipBody(loadout, users, warning)));
            if (kids != null && (buildVisible != null || !IsCollapsed(loadout)))
            {
                foreach (object child in kids)
                {
                    AddRows(child, depth + 1, canManage, pawns);
                }
            }
        }

        // The tooltip below the loadout's name.
        private static string TipBody(object loadout, List<Pawn>? users, string? warning)
        {
            string body = CeLoadouts.Parent(loadout) is object parent
                ? "BetterCELoadouts_InheritsFrom".Translate(CeLoadouts.Label(parent)) + "\n"
                : "";
            body += users == null
                ? "BetterCELoadouts_NoAssignedPawns".Translate().ToString()
                : "BetterCELoadouts_AssignedPawns".Translate(users.Count, string.Join(", ", users.Select(p => p.LabelShortCap).OrderBy(n => n))).ToString();
            if (warning != null)
            {
                body += "\n" + warning.Colorize(ColorLibrary.RedReadable);
            }
            if (rowHint.Length > 0)
            {
                body += "\n\n" + rowHint;
            }
            return body;
        }
    }
}
