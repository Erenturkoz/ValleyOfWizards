using System.Collections.Generic;

namespace BuyucuArena.Elements
{
    /// <summary>Finds the first matching reaction without mutating gameplay state.</summary>
    public static class ReactionResolver
    {
        public static bool TryResolveStatus(IReadOnlyList<ReactionRule> rules,
            StatusKind active, ElementKind element, SpellTags tags, out ReactionRule rule) =>
            TryResolveStatus(rules, active, element, tags, StatusKind.None, out rule);

        /// <summary>
        /// Like the overload above, but skips rules whose result status is in <paramref name="blockedResults"/>
        /// (e.g. a lock the target is immune to), so a reaction never fires without its effect.
        /// </summary>
        public static bool TryResolveStatus(IReadOnlyList<ReactionRule> rules, StatusKind active,
            ElementKind element, SpellTags tags, StatusKind blockedResults, out ReactionRule rule)
        {
            if (rules != null)
            {
                for (int i = 0; i < rules.Count; i++)
                {
                    var candidate = rules[i];
                    if (candidate.Target == ReactionTarget.Status &&
                        candidate.RequiredStatus != StatusKind.None &&
                        (active & candidate.RequiredStatus) == candidate.RequiredStatus &&
                        (candidate.ResultStatus & blockedResults) == 0 &&
                        MatchesTrigger(candidate, element, tags))
                    {
                        rule = candidate;
                        return true;
                    }
                }
            }
            rule = default;
            return false;
        }

        public static bool TryResolveZone(IReadOnlyList<ReactionRule> rules,
            byte zoneKind, ElementKind element, SpellTags tags, out ReactionRule rule)
        {
            if (rules != null && zoneKind != 0)
            {
                for (int i = 0; i < rules.Count; i++)
                {
                    var candidate = rules[i];
                    if (candidate.Target == ReactionTarget.Zone &&
                        candidate.RequiredZoneKind == zoneKind &&
                        MatchesTrigger(candidate, element, tags))
                    {
                        rule = candidate;
                        return true;
                    }
                }
            }
            rule = default;
            return false;
        }

        private static bool MatchesTrigger(ReactionRule rule, ElementKind element, SpellTags tags) =>
            (rule.TriggerElement == ElementKind.None || rule.TriggerElement == element) &&
            (tags & rule.RequiredTags) == rule.RequiredTags;
    }
}
