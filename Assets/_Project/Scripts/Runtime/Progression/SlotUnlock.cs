using BuyucuArena.Spells;

namespace BuyucuArena.Progression
{
    public static class SlotUnlock
    {
        public const int NotFound = -1;

        public static int LevelForSlot(SpellKit kit, int slot, int[] pickLevels)
        {
            if (kit == null || pickLevels == null || slot < 0) return NotFound;
            var options = kit.PickOptions;
            if (options == null) return NotFound;
            for (int pick = 0; pick < pickLevels.Length && pick < 6; pick++)
            {
                for (int option = 0; option < 2; option++)
                {
                    int index = 2 * pick + option;
                    if (index >= options.Length) continue;
                    var modifier = options[index];
                    if (modifier != null && modifier.GrantSpellId != 0 && modifier.TargetSlot == slot)
                        return pickLevels[pick];
                }
            }
            return NotFound;
        }
    }
}
