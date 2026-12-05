using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// The single source of class (kit) colours, Turkish names and USS class names.
    /// Kit numbers: 0 Ateş, 1 Buz, 2 Fırtına. Anything else is "unknown" (grey, "?").
    /// </summary>
    public static class ClassPalette
    {
        public const byte KitCount = 3;

        public const string UssFire = "class-fire";
        public const string UssFrost = "class-frost";
        public const string UssStorm = "class-storm";
        public const string UssUnknown = "class-none";

        private static readonly Color Fire = new Color32(0xE5, 0x53, 0x3D, 0xFF);
        private static readonly Color Frost = new Color32(0x4F, 0xA3, 0xE8, 0xFF);
        private static readonly Color Storm = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color Unknown = new Color32(0x8A, 0x8F, 0x98, 0xFF);

        public static Color ColorOf(byte kit)
        {
            switch (kit)
            {
                case 0: return Fire;
                case 1: return Frost;
                case 2: return Storm;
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
                default: return UssUnknown;
            }
        }
    }
}
