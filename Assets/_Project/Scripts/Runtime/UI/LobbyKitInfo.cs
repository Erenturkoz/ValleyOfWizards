using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Spell icons and names the lobby shows per kit: Sol tık, Sağ tık and the ultimate. Shared by LobbyScreen and MenuCapture.</summary>
    public static class LobbyKitInfo
    {
        public static void Build(SpellCatalog catalog, SpellKit[] kits, out LobbySpellModel[][] spells, out Sprite[] emblems)
        {
            spells = new LobbySpellModel[ClassPalette.KitCount][];
            emblems = new Sprite[ClassPalette.KitCount];
            if (catalog == null || kits == null) return;
            for (int kit = 0; kit < ClassPalette.KitCount && kit < kits.Length; kit++)
            {
                var asset = kits[kit];
                if (asset == null) continue;
                var list = new LobbySpellModel[3];
                list[0] = Describe(catalog, asset.Tree != null ? asset.Tree.SpellFor(0, default) : (byte)0, "Sol");
                list[1] = Describe(catalog, asset.Tree != null ? asset.Tree.SpellFor(1, default) : (byte)0, "Sağ");
                list[2] = Describe(catalog, asset.UltimateSpellId, "R");
                spells[kit] = list;
                emblems[kit] = list[0].Icon;
            }
        }

        private static LobbySpellModel Describe(SpellCatalog catalog, byte id, string key)
        {
            var model = new LobbySpellModel { Key = key, Name = "?" };
            if (id != 0 && catalog.TryGet(id, out var spell))
            {
                model.Icon = spell.Icon;
                model.Name = spell.DisplayName;
            }
            return model;
        }
    }
}
