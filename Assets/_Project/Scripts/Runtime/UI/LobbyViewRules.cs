using System.Collections.Generic;
using System.Globalization;
using BuyucuArena.Match;

namespace BuyucuArena.UI
{
    /// <summary>One entry of the lobby class picker. <see cref="Kit"/> is <see cref="LockedKit"/> for classes not playable yet.</summary>
    public readonly struct LobbyClassOption
    {
        public readonly byte Kit;
        public readonly string Name;
        public readonly string Tagline;
        public readonly string UssClass;

        public LobbyClassOption(byte kit, string name, string tagline, string ussClass)
        {
            Kit = kit;
            Name = name;
            Tagline = tagline;
            UssClass = ussClass;
        }

        public bool Locked => Kit == LobbyViewRules.LockedKit;
    }

    /// <summary>Lobby presentation rules: card slots, ordering, ready/start texts, class picker data. Plain C#.</summary>
    public static class LobbyViewRules
    {
        public const int SlotCount = LobbyRoster.MaxPlayers;
        public const int SlotsPerColumn = SlotCount / 2;
        public const byte LockedKit = 255;

        private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

        public static readonly LobbyClassOption[] ClassOptions =
        {
            new LobbyClassOption(0, "Ateş", "Alan baskısı, yıkıcı güç", ClassPalette.UssFire),
            new LobbyClassOption(1, "Buz", "Nişan al, yavaşlat, kır", ClassPalette.UssFrost),
            new LobbyClassOption(2, "Fırtına", "Sürükle, savur, zincirle", ClassPalette.UssStorm),
            new LobbyClassOption(LockedKit, "Su", "Akıntıyla yeniden konumla", "class-water"),
            new LobbyClassOption(LockedKit, "Toprak", "Ağır vuruş, dar geçit", "class-earth")
        };

        public static int EmptySlots(int playerCount) => SlotCount - System.Math.Max(0, System.Math.Min(playerCount, SlotCount));

        public static bool IsRightColumn(int slot) => slot >= SlotsPerColumn;

        /// <summary>Card order: the host first, everyone else in join order. Fills <paramref name="order"/> with entry indices.</summary>
        public static void CardOrder(IReadOnlyList<LobbyEntry> entries, int hostClientId, List<int> order)
        {
            order.Clear();
            int count = System.Math.Min(entries.Count, SlotCount);
            for (int i = 0; i < count; i++)
                if (entries[i].ClientId == hostClientId) order.Add(i);
            for (int i = 0; i < count; i++)
                if (entries[i].ClientId != hostClientId) order.Add(i);
        }

        /// <summary>Players who count as ready: the host always does, others by their ready flag.</summary>
        public static int ReadyCount(IReadOnlyList<LobbyEntry> entries, int hostClientId)
        {
            int ready = 0;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].ClientId == hostClientId || entries[i].Ready) ready++;
            return ready;
        }

        public static string ReadyLabel(int ready, int players) => ready + "/" + players + " oyuncu hazır";

        public static bool CanStart(int ready, int players) => ready >= players;

        /// <summary>Why the host's Başlat button is off, or an empty string when the match can start.</summary>
        public static string StartReason(int ready, int players) =>
            CanStart(ready, players) ? string.Empty : ReadyLabel(ready, players);

        public static string Upper(string text) => (text ?? string.Empty).ToUpper(Turkish);
    }
}
