namespace BuyucuArena.Combat
{
    /// <summary>Bounded per-victim history; no allocations while checking or recording hits.</summary>
    public sealed class VolleyReactionHistory
    {
        private readonly ulong[] _recent = new ulong[64];
        private int _next;

        public bool Contains(ulong volleyId)
        {
            if (volleyId == 0) return false;
            for (int i = 0; i < _recent.Length; i++)
                if (_recent[i] == volleyId) return true;
            return false;
        }

        public void Record(ulong volleyId)
        {
            if (volleyId == 0 || Contains(volleyId)) return;
            _recent[_next] = volleyId;
            _next = (_next + 1) % _recent.Length;
        }

        public void Clear()
        {
            System.Array.Clear(_recent, 0, _recent.Length);
            _next = 0;
        }
    }
}
