using System;

namespace BuyucuArena.Progression
{
    /// <summary>Two bits per pick: chosen flag followed by option. Kits keep independent histories.</summary>
    public sealed class PickBook
    {
        private readonly ushort[] _kits;
        private readonly int _pickCount;

        public PickBook(int kitCount, int pickCount)
        {
            if (kitCount < 1) throw new ArgumentOutOfRangeException(nameof(kitCount));
            if (pickCount < 0 || pickCount > 8) throw new ArgumentOutOfRangeException(nameof(pickCount));
            _kits = new ushort[kitCount];
            _pickCount = pickCount;
        }

        public int ChosenCount(int kit) => DecodeCount(Encode(kit));
        public int OptionAt(int kit, int pick) => DecodeOption(Encode(kit), pick);

        public bool TryChoose(int kit, int option, int picksUnlocked)
        {
            if (kit < 0 || kit >= _kits.Length || (option != 0 && option != 1)) return false;
            int pick = ChosenCount(kit);
            if (pick >= _pickCount || pick >= picksUnlocked) return false;
            _kits[kit] |= (ushort)((1 | (option << 1)) << (2 * pick));
            return true;
        }

        public ushort Encode(int kit)
        {
            if (kit < 0 || kit >= _kits.Length) throw new ArgumentOutOfRangeException(nameof(kit));
            return _kits[kit];
        }

        public static int DecodeOption(ushort bits, int pick)
        {
            if (pick < 0 || pick >= 8 || (bits & (1 << (2 * pick))) == 0) return -1;
            return (bits >> (2 * pick + 1)) & 1;
        }

        public static int DecodeCount(ushort bits)
        {
            int count = 0;
            for (int i = 0; i < 8; i++)
                if ((bits & (1 << (2 * i))) != 0) count++;
            return count;
        }
    }
}
