using BuyucuArena.Spells;

namespace BuyucuArena.Progression
{
    /// <summary>Server request transaction without FishNet or scene dependencies.</summary>
    public static class SkillTreeAuthority
    {
        public static bool Handle(SkillTreeAsset tree, int playerClass, int requestedClass, int level,
            ref SkillTreeState state, SkillCooldownState cooldowns, byte node, byte option, bool release = false)
        {
            if (tree == null || playerClass < 0 || playerClass >= 3 || requestedClass != playerClass || cooldowns == null)
                return false;
            var layout = tree.BuildLayout();
            var next = state;
            if (release)
            {
                if (!SkillTreeRules.TryRelease(layout, ref next, node)) return false;
            }
            else
            {
                if (tree.SpellConflict(state, node, option) ||
                    (!tree.IsSpellChoice(node) && !tree.TryGetOption(node, option, out _)) ||
                    !SkillTreeRules.TryTake(layout, ref next, node, option, level)) return false;
            }
            int changed = SkillTreeRules.ChangedSlots(layout, state, next);
            for (int slot = 0; slot < 5; slot++)
                if ((changed & (1 << slot)) != 0)
                    cooldowns.Change(slot, tree.SpellFor(slot, state), tree.SpellFor(slot, next));
            state = next;
            return true;
        }
    }
}
