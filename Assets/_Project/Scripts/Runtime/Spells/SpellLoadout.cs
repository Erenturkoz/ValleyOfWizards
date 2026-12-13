using UnityEngine;

namespace BuyucuArena.Spells
{
    public sealed class SpellLoadout : MonoBehaviour
    {
        public SpellKit[] Kits = new SpellKit[BuyucuArena.UI.ClassPalette.KitCount];
    }
}
