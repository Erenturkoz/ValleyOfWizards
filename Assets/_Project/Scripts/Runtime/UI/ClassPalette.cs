using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// The single source of class (kit) colours, Turkish names and USS class names.
    /// Kit numbers: 0 Ateş, 1 Buz, 2 Fırtına, 3 Su, 4 Toprak. Anything else is "unknown" (grey, "?").
    /// </summary>
    public static class ClassPalette
    {
        public const byte KitCount = 5;

        public const string UssFire = "class-fire";
        public const string UssFrost = "class-frost";
        public const string UssStorm = "class-storm";
        public const string UssWater = "class-water";
        public const string UssEarth = "class-earth";
        public const string UssUnknown = "class-none";

        private static readonly Color Fire = new Color32(0xFF, 0x78, 0x2E, 0xFF);
        private static readonly Color Frost = new Color32(0x91, 0xCD, 0xFF, 0xFF);
        private static readonly Color Storm = new Color32(0xA6, 0x78, 0xF2, 0xFF);
        private static readonly Color Water = new Color32(0x2B, 0xC6, 0xA5, 0xFF);
        private static readonly Color Earth = new Color32(0xC0, 0x8E, 0x55, 0xFF);
        private static readonly Color Unknown = new Color32(0x8A, 0x8F, 0x98, 0xFF);

        public static Color ColorOf(byte kit)
        {
            switch (kit)
            {
                case 0: return Fire;
                case 1: return Frost;
                case 2: return Storm;
                case 3: return Water;
                case 4: return Earth;
                default: return Unknown;
            }
        }

        /// <summary>Element frame colour for spell icons (kill feed, tree): Fire, Frost, Lightning = storm, Wind, Water, Earth.</summary>
        public static Color ColorOfElement(BuyucuArena.Elements.ElementKind element)
        {
            switch (element)
            {
                case BuyucuArena.Elements.ElementKind.Fire: return Fire;
                case BuyucuArena.Elements.ElementKind.Frost: return Frost;
                case BuyucuArena.Elements.ElementKind.Lightning: return Storm;
                case BuyucuArena.Elements.ElementKind.Wind: return new Color32(0x9F, 0xE0, 0xC2, 0xFF);
                case BuyucuArena.Elements.ElementKind.Water: return Water;
                case BuyucuArena.Elements.ElementKind.Earth: return Earth;
                default: return Unknown;
            }
        }

        public static string NameOf(byte kit)
        {
            switch (kit)
            {
                case 0: return "Ateş";
                case 1: return "Buz";
                case 2: return "Fırtına";
                case 3: return "Su";
                case 4: return "Toprak";
                default: return "?";
            }
        }

        /// <summary>USS class defined in Common.uss that tints border and text with the class colour.</summary>
        public static string UssClassOf(byte kit)
        {
            switch (kit)
            {
                case 0: return UssFire;
                case 1: return UssFrost;
                case 2: return UssStorm;
                case 3: return UssWater;
                case 4: return UssEarth;
                default: return UssUnknown;
            }
        }
    }
}
