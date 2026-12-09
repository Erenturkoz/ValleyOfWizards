using System;
using System.Collections.Generic;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>How one option card of a tree node looks. Every state also has its own text label.</summary>
    public enum TreeOptionState
    {
        /// <summary>This option is taken.</summary>
        Taken,
        /// <summary>Can be taken for one point.</summary>
        Available,
        /// <summary>The node is taken with the other option; switching to this one is free.</summary>
        Switch,
        /// <summary>The node above is not taken yet.</summary>
        LockedPrerequisite,
        /// <summary>The slot (column) unlocks at a later level.</summary>
        LockedLevel,
        /// <summary>No unspent point left.</summary>
        Unaffordable,
        /// <summary>Spell choice whose spell already sits in another slot.</summary>
        SpellInUse
    }

    public sealed class TreeOptionView
    {
        public byte Node;
        public byte Option;
        public string Title;
        /// <summary>SkillTreeAsset.Describe text for the tooltip.</summary>
        public string Description;
        /// <summary>Candidate spell of a Q/E/F spell-choice node; null for upgrades.</summary>
        public SpellDefinition Spell;
        public TreeOptionState State;
        /// <summary>Short state text on the card ("Alındı", "Al · 1 puan", "Lv 7", "Puan yok", "E slotunda" …).</summary>
        public string StateLabel;
        /// <summary>Longer reason for the tooltip.</summary>
        public string Reason;
        public bool CanTake => State == TreeOptionState.Available || State == TreeOptionState.Switch;
    }

    public sealed class TreeNodeView
    {
        public byte Id;
        public int Column;
        public int Row;
        public bool IsSpellChoice;
        public bool Taken;
        public readonly TreeOptionView[] Options = new TreeOptionView[2];
    }

    public sealed class TreeColumnView
    {
        public int Column;
        public string Key;
        public bool Locked;
        public int UnlockLevel;
        /// <summary>"Q — Level 3" while locked, otherwise empty.</summary>
        public string LockLabel;
        /// <summary>Spell currently in this slot, null when none (Q/E/F not chosen yet or unknown id).</summary>
        public SpellDefinition Spell;
        public string SpellName;
        public readonly List<TreeNodeView> Nodes = new();
    }

    /// <summary>What a click on a card would do: nodes it would release and slots it would put on cooldown.</summary>
    public readonly struct TreePreview
    {
        public static readonly TreePreview None = default;
        public bool Valid { get; }
        public bool Release { get; }
        public byte Node { get; }
        public byte Option { get; }
        /// <summary>Taken nodes that would be released (including the hovered node on a release).</summary>
        public ulong Released { get; }
        /// <summary>Bit per slot whose spell or numbers would change.</summary>
        public int ChangedSlots { get; }

        public TreePreview(bool valid, bool release, byte node, byte option, ulong released, int changedSlots)
        {
            Valid = valid;
            Release = release;
            Node = node;
            Option = option;
            Released = released;
            ChangedSlots = changedSlots;
        }

        public bool Releases(byte node) => Valid && (Released & (1UL << node)) != 0;
    }

    /// <summary>
    /// Plain C# model of the Tab skill tree screen: five columns (Sol, Sağ, Q, E, F) of rows of
    /// two-option nodes, each option with a state the screen paints. Built from the kit's
    /// SkillTreeAsset, the synchronised SkillTreeState and the level; uses SkillTreeRules for every
    /// decision so the screen can never disagree with the server's rules.
    /// </summary>
    public sealed class SkillTreeViewModel
    {
        public const string CooldownHint = "5 sn bekleme";
        public const int Columns = 5;

        public SkillTreeAsset Tree { get; }
        public SkillTreeState State { get; }
        public int Level { get; }
        public int UnspentPoints { get; }
        public bool Dead { get; }
        public SpellDefinition Ultimate { get; }
        public bool UltimateUnlocked => Level >= ProgressionRules.UltimateLevel;
        public IReadOnlyList<TreeColumnView> ColumnViews => _columns;
        /// <summary>"3 puan" / "Puan yok".</summary>
        public string PointsLabel => UnspentPoints > 0 ? UnspentPoints + " puan" : "Puan yok";

        private readonly TreeColumnView[] _columns = new TreeColumnView[Columns];
        private readonly Dictionary<byte, TreeNodeView> _byId = new();
        private readonly SkillTreeLayout _layout;

        public SkillTreeViewModel(SkillTreeAsset tree, SpellCatalog catalog, SkillTreeState state, int level,
            byte ultimateSpellId = 0, bool dead = false)
        {
            Tree = tree ? tree : throw new ArgumentNullException(nameof(tree));
            State = state;
            Level = Mathf.Clamp(level, 1, ProgressionRules.MaxLevel);
            Dead = dead;
            UnspentPoints = Math.Max(0, SkillTreeRules.UnspentPoints(state, Level));
            Ultimate = Spell(catalog, ultimateSpellId);
            _layout = tree.BuildLayout();

            for (int c = 0; c < Columns; c++)
            {
                var spell = Spell(catalog, tree.SpellFor(c, state));
                bool locked = !SkillTreeRules.SlotUnlocked(c, Level);
                _columns[c] = new TreeColumnView
                {
                    Column = c,
                    Key = SpellSlots.Keys[c],
                    Locked = locked,
                    UnlockLevel = SpellSlots.UnlockLevel(c),
                    LockLabel = locked ? SpellSlots.LockText(c) : string.Empty,
                    Spell = spell,
                    SpellName = spell != null ? spell.DisplayName : string.Empty
                };
            }

            foreach (var node in _layout.Nodes)
            {
                var view = new TreeNodeView
                {
                    Id = node.Id,
                    Column = node.Column,
                    Row = node.Row,
                    IsSpellChoice = tree.IsSpellChoice(node.Id),
                    Taken = IsTaken(state, node.Id)
                };
                byte[] candidates = view.IsSpellChoice ? tree.Candidates(node.Column) : null;
                for (byte o = 0; o < 2; o++)
                {
                    var option = new TreeOptionView { Node = node.Id, Option = o, Description = tree.Describe(node.Id, o) };
                    if (view.IsSpellChoice)
                    {
                        option.Spell = candidates != null && candidates.Length > o ? Spell(catalog, candidates[o]) : null;
                        option.Title = option.Spell != null ? option.Spell.DisplayName : "Büyü " + (o + 1);
                    }
                    else
                    {
                        option.Title = tree.TryGetOption(node.Id, o, out var mod) ? mod.DisplayName : "?";
                    }
                    view.Options[o] = option;
                }
                _byId[node.Id] = view;
                _columns[node.Column].Nodes.Add(view);
            }
            foreach (var column in _columns) column.Nodes.Sort((a, b) => a.Row.CompareTo(b.Row));
            foreach (var view in _byId.Values)
                for (int o = 0; o < 2; o++) Classify(view, view.Options[o]);
        }

        public TreeNodeView Node(byte id) => _byId.TryGetValue(id, out var view) ? view : null;

        public TreeOptionView Option(byte node, byte option) =>
            option < 2 && _byId.TryGetValue(node, out var view) ? view.Options[option] : null;

        private static bool IsTaken(SkillTreeState s, byte id) => (s.Taken & (1UL << id)) != 0;
        private static bool OptionOne(SkillTreeState s, byte id) => (s.OptionBits & (1UL << id)) != 0;

        private static SpellDefinition Spell(SpellCatalog catalog, byte id) =>
            id != 0 && catalog != null && catalog.TryGet(id, out var spell) ? spell : null;

        private void Classify(TreeNodeView node, TreeOptionView option)
        {
            var column = _columns[node.Column];
            if (column.Locked)
            {
                Set(option, TreeOptionState.LockedLevel, "Lv " + column.UnlockLevel,
                    column.Key + " slotu Level " + column.UnlockLevel + "'te açılır.");
                return;
            }
            if (node.Taken)
            {
                bool chosen = OptionOne(State, node.Id) == (option.Option == 1);
                if (chosen)
                {
                    Set(option, TreeOptionState.Taken, "Alındı", "Sağ tık: bırak, puan geri gelir.");
                    return;
                }
                if (node.IsSpellChoice && Tree.SpellConflict(State, node.Id, option.Option))
                {
                    SetInUse(option);
                    return;
                }
                Set(option, TreeOptionState.Switch, "Değiştir", "Sol tık: bu seçeneğe geç (puan harcamaz).");
                return;
            }
            if (node.Row > 0 && !AboveTaken(node))
            {
                Set(option, TreeOptionState.LockedPrerequisite, "Önce üstteki",
                    "Önce bu sütunda üstteki basamağı al.");
                return;
            }
            if (node.IsSpellChoice && Tree.SpellConflict(State, node.Id, option.Option))
            {
                SetInUse(option);
                return;
            }
            if (UnspentPoints <= 0)
            {
                Set(option, TreeOptionState.Unaffordable, "Puan yok",
                    "Puan yok: level atla ya da başka bir basamağı bırak.");
                return;
            }
            Set(option, TreeOptionState.Available, "Al · 1 puan", "Sol tık: al (1 puan).");
        }

        private void SetInUse(TreeOptionView option)
        {
            string other = "başka bir";
            for (int c = 0; c < Columns; c++)
                if (option.Spell != null && Tree.SpellFor(c, State) == option.Spell.Id) other = SpellSlots.Keys[c];
            Set(option, TreeOptionState.SpellInUse, other + " slotunda",
                "Bu büyü zaten " + other + " slotunda. Bir büyü aynı anda tek slotta olabilir.");
        }

        private bool AboveTaken(TreeNodeView node)
        {
            foreach (var other in _columns[node.Column].Nodes)
                if (other.Row == node.Row - 1) return other.Taken;
            return false;
        }

        private static void Set(TreeOptionView option, TreeOptionState state, string label, string reason)
        {
            option.State = state;
            option.StateLabel = label;
            option.Reason = reason;
        }

        /// <summary>What a left click (take) or right click (release) on this option would change.</summary>
        public TreePreview Preview(byte node, byte option, bool release)
        {
            var view = Node(node);
            if (view == null || option > 1) return TreePreview.None;
            var after = State;
            bool ok;
            if (release)
            {
                ok = SkillTreeRules.TryRelease(_layout, ref after, node);
            }
            else
            {
                ok = view.Options[option].CanTake && SkillTreeRules.TryTake(_layout, ref after, node, option, Level);
            }
            if (!ok) return TreePreview.None;
            ulong released = State.Taken & ~after.Taken;
            int changed = SkillTreeRules.ChangedSlots(_layout, State, after);
            return new TreePreview(true, release, node, option, released, changed);
        }

        /// <summary>"Q 5 sn bekleme" style hint for the slots a preview would change.</summary>
        public static string CooldownHintFor(TreePreview preview)
        {
            if (!preview.Valid || preview.ChangedSlots == 0) return string.Empty;
            var keys = new List<string>();
            for (int c = 0; c < Columns; c++)
                if ((preview.ChangedSlots & (1 << c)) != 0) keys.Add(SpellSlots.Keys[c]);
            return string.Join(", ", keys) + ": " + CooldownHint;
        }

        /// <summary>Number of released nodes in a preview.</summary>
        public static int ReleasedCount(TreePreview preview)
        {
            int count = 0;
            for (ulong bits = preview.Valid ? preview.Released : 0; bits != 0; bits &= bits - 1) count++;
            return count;
        }
    }
}
