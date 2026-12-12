using System;
using Verse;

namespace BetterCELoadouts
{
    // A menu entry; a null action greys it out. Entries with the same section number are grouped together.
    public sealed class MenuEntry
    {
        public string Label = "";
        public Action? Action;
        public string? Tip;
        public Pawn? Pawn;
        public string? Value;
        public bool ValueWarns;
        public bool On;
        public int Section;
    }
}
