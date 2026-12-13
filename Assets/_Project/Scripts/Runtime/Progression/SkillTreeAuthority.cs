using BuyucuArena.Spells;

namespace BuyucuArena.Progression
{
    public enum TreeAction : byte { Take, Release, ChooseSpell }

    /// <summary>Server transaction; ownership, class and match checks belong to the caller.</summary>
    public static class SkillTreeAuthority
    {
        public static bool Handle(SkillTreeAsset tree, int level, ref SkillTreeState state,
            SkillCooldownState cooldowns, TreeAction action, byte target, byte option)
        {
            if (tree == null || cooldowns == null || option > 1) return false;
            var next = state;
            switch (action)
            {
                case TreeAction.Take:
                    if (option != 0 || !SkillTreeRules.TryTake(ref next, target, level)) return false;
                    break;
                case TreeAction.Release:
                    if (option != 0 || !SkillTreeRules.TryRelease(ref next, target)) return false;
                    break;
                case TreeAction.ChooseSpell:
                    if (!SkillTreeRules.SlotUnlocked(target, level) ||
                        !tree.TryChooseSpell(ref next, target, option)) return false;
                    break;
                default: return false;
            }
            int changed = tree.ChangedSlots(state, next);
            for (int slot = 0; slot < 6; slot++)
                if ((changed & (1 << slot)) != 0)
                    cooldowns.Change(slot, tree.SpellFor(slot, state), tree.SpellFor(slot, next));
            state = next;
            return true;
        }
    }
}
