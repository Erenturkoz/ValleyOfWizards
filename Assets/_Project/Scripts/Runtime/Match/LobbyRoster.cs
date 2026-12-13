using System.Collections.Generic;
using System.Text;
using System.Globalization;

namespace BuyucuArena.Match
{
    public sealed class LobbyMember
    {
        public int ClientId;
        public string Name;
        public byte Kit;
        public bool Ready;
        public bool InMatch;
    }

    public sealed class LobbyRoster
    {
        public const int MaxPlayers = 8;
        private readonly List<LobbyMember> _members = new();

        public IReadOnlyList<LobbyMember> Members { get; }
        public bool Locked { get; set; }

        public LobbyRoster() => Members = _members.AsReadOnly();

        public bool TryJoin(int clientId)
        {
            if (_members.Count >= MaxPlayers || TryGet(clientId, out _))
                return false;
            _members.Add(new LobbyMember { ClientId = clientId, Name = SanitizeName(null, clientId) });
            return true;
        }

        public bool Leave(int clientId)
        {
            return TryGet(clientId, out var member) && _members.Remove(member);
        }

        public bool SetName(int clientId, string raw)
        {
            if (!TryGet(clientId, out var member))
                return false;
            member.Name = SanitizeName(raw, clientId);
            return true;
        }

        public static string SanitizeName(string raw, int clientId)
        {
            var clean = new StringBuilder();
            if (raw != null)
                for (int i = 0; i < raw.Length; i++)
                {
                    var category = CharUnicodeInfo.GetUnicodeCategory(raw, i);
                    int width = char.IsHighSurrogate(raw[i]) && i + 1 < raw.Length &&
                        char.IsLowSurrogate(raw[i + 1]) ? 2 : 1;
                    if (category != UnicodeCategory.Control && category != UnicodeCategory.Format &&
                        category != UnicodeCategory.Surrogate)
                        clean.Append(raw, i, width);
                    i += width - 1;
                }

            string name = clean.ToString().Trim();
            if (name.Length > 16)
                name = name.Substring(0, char.IsHighSurrogate(name[15]) ? 15 : 16).TrimEnd();
            return name.Length == 0 ? $"Oyuncu {(long)clientId + 1}" : name;
        }

        public bool SetKit(int clientId, byte kit)
        {
            if (Locked || kit >= BuyucuArena.UI.ClassPalette.KitCount || !TryGet(clientId, out var member))
                return false;
            member.Kit = kit;
            return true;
        }

        public bool SetReady(int clientId, bool ready)
        {
            if (Locked || !TryGet(clientId, out var member))
                return false;
            member.Ready = ready;
            return true;
        }

        public bool CanStart(int hostClientId)
        {
            if (Locked || !TryGet(hostClientId, out _))
                return false;
            foreach (var member in _members)
                if (member.ClientId != hostClientId && !member.Ready)
                    return false;
            return true;
        }

        public void ClearReady()
        {
            foreach (var member in _members)
                member.Ready = false;
        }

        public void ClearInMatch()
        {
            foreach (var member in _members)
                member.InMatch = false;
        }

        public void MarkAllInMatch()
        {
            foreach (var member in _members)
                member.InMatch = true;
        }

        public bool TryGet(int clientId, out LobbyMember member)
        {
            foreach (var candidate in _members)
            {
                if (candidate.ClientId != clientId)
                    continue;
                member = candidate;
                return true;
            }
            member = null;
            return false;
        }
    }
}
