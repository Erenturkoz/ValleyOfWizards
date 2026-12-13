using System;
using System.Collections.Generic;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.UI
{
    public enum TreeNodeState
    {
        /// <summary>In the build.</summary>
        Taken,
        /// <summary>Touches the centre or a taken node and a point is free: one click takes it.</summary>
        Takeable,
        /// <summary>Cannot be taken now; <see cref="TreeNodeView.Closed"/> says why.</summary>
        Closed
    }

    public enum TreeClosedReason
    {
        None,
        /// <summary>No taken neighbour and not next to the centre (a keystone beyond the limit says KeystoneLimit instead).</summary>
        NotLinked,
        /// <summary>Linked, but every point is spent.</summary>
        NoPoints,
        /// <summary>Linked, but two keystones are already taken.</summary>
        KeystoneLimit,
        /// <summary>The rules refuse it for a reason the screen has no text for.</summary>
        Other
    }

    public enum TreeTone { Info, Good, Warn, Bad }

    /// <summary>What the screen needs from a class's tree content; SkillTreeAssetContent adapts the real asset.</summary>
    public interface ITreeContent
    {
        string NameOf(byte node);
        string DescribeEffect(byte node);
        string DescribeCost(byte node);
        /// <summary>Spell slot 0..5 a node changes, or -1 for global nodes.</summary>
        int SlotOf(byte node);
        string BranchName(int branch);
        byte SpellFor(int slot, SkillTreeState state);
        byte[] Candidates(int slot);
        bool TryChooseSpell(ref SkillTreeState state, int slot, byte option);
        TreeBonuses BonusesFor(SkillTreeState state);
        int ChangedSlots(SkillTreeState before, SkillTreeState after);
    }

    public sealed class SkillTreeAssetContent : ITreeContent
    {
        private readonly SkillTreeAsset _tree;

        public SkillTreeAssetContent(SkillTreeAsset tree) => _tree = tree ? tree : throw new ArgumentNullException(nameof(tree));

        public SkillTreeAsset Tree => _tree;
        public string NameOf(byte node) => _tree.NameOf(node);
        public string DescribeEffect(byte node) => _tree.DescribeEffect(node);
        public string DescribeCost(byte node) => _tree.DescribeCost(node);
        public int SlotOf(byte node) => _tree.SlotOf(node);
        public string BranchName(int branch) => _tree.BranchName(branch);
        public byte SpellFor(int slot, SkillTreeState state) => _tree.SpellFor(slot, state);
        public byte[] Candidates(int slot) => _tree.Candidates(slot);
        public bool TryChooseSpell(ref SkillTreeState state, int slot, byte option) => _tree.TryChooseSpell(ref state, slot, option);
        public TreeBonuses BonusesFor(SkillTreeState state) => _tree.BonusesFor(state);
        public int ChangedSlots(SkillTreeState before, SkillTreeState after) => _tree.ChangedSlots(before, after);
    }

    public sealed class TreeNodeView
    {
        public byte Id;
        public TreeNodeKind Kind;
        public int Branch;
        public string Name;
        public TreeNodeState State;
        public TreeClosedReason Closed;
        /// <summary>Spell slot the node changes, -1 for global nodes.</summary>
        public int Slot;
        /// <summary>Current spell of that slot (icon of a notable), null for global nodes.</summary>
        public SpellDefinition Spell;
    }

    public sealed class TreeCandidateView
    {
        public byte SpellId;
        public string Name;
        public SpellDefinition Spell;
        public bool Selected;
        /// <summary>Set when choosing this one moves another slot's spell: "E slotunda A yerine B gelir.".</summary>
        public string Note = string.Empty;
    }

    /// <summary>One of the three free spell choices (Q, E, F) in the middle of the tree.</summary>
    public sealed class TreeSpellChoiceView
    {
        public int Slot;
        public string Key;
        public bool Locked;
        public int UnlockLevel;
        /// <summary>"Level 7'de açılır" (suffix by pronunciation) while locked, otherwise empty.</summary>
        public string LockLabel = string.Empty;
        public readonly TreeCandidateView[] Candidates = new TreeCandidateView[2];
    }

    /// <summary>Tooltip text for a hovered node, plus the shortest path to light up on a distant one.</summary>
    public sealed class TreeHoverInfo
    {
        public byte Node;
        public string Title = string.Empty;
        public string Subtitle = string.Empty;
        public string Effect = string.Empty;
        public string Cost = string.Empty;
        /// <summary>What a click does, or why it cannot.</summary>
        public string Action = string.Empty;
        public TreeTone Tone;
        /// <summary>Nodes of the shortest way in, target included; 0 when the node is next to the build.</summary>
        public ulong Path;
        public int PathCost;
        /// <summary>"4 puan" or "4 puan · 2 puan eksik"; empty without a path.</summary>
        public string PathText = string.Empty;
        /// <summary>"Q, E: 5 sn bekleme" when a click would lock spells.</summary>
        public string LockHint = string.Empty;
    }

    /// <summary>What a click would change; also how the screen recognises the server's answer for the sound.</summary>
    public readonly struct TreePreview
    {
        public static readonly TreePreview None = default;
        public bool Valid { get; }
        public bool Release { get; }
        /// <summary>The node, or for a spell choice the OptionBits index (slot - 2).</summary>
        public byte Node { get; }
        public byte Option { get; }
        /// <summary>Taken nodes that would be released (including the clicked node on a release).</summary>
        public ulong Released { get; }
        /// <summary>Bit per slot whose spell or numbers would change.</summary>
        public int ChangedSlots { get; }
        /// <summary>A spell choice, not a node.</summary>
        public bool Spell { get; }

        public TreePreview(bool valid, bool release, byte node, byte option, ulong released, int changedSlots, bool spell = false)
        {
            Valid = valid;
            Release = release;
            Node = node;
            Option = option;
            Released = released;
            ChangedSlots = changedSlots;
            Spell = spell;
        }
    }

    /// <summary>
    /// Plain C# model of the K skill tree screen: 48 nodes with their state, the three spell choices, the
    /// points, totals and tooltips. Every decision comes from SkillTreeRules and the content (never its own
    /// copy of a rule), so the screen cannot disagree with the server.
    /// </summary>
    public sealed class SkillTreeViewModel
    {
        public const string LockSeconds = "5 sn bekleme";
        public const int ChoiceSlots = 3;
        public const int FirstChoiceSlot = 2;

        public ITreeContent Content { get; }
        public SkillTreeState State { get; }
        public int Level { get; }
        public int Spent { get; }
        public int UnspentPoints { get; }
        public int Keystones { get; }
        public bool Dead { get; }
        public SpellDefinition Ultimate { get; }
        public bool UltimateUnlocked => Level >= ProgressionRules.UltimateLevel;
        public IReadOnlyList<TreeNodeView> Nodes => _nodes;
        public IReadOnlyList<TreeSpellChoiceView> Choices => _choices;
        public IReadOnlyList<string> BonusLines { get; }
        /// <summary>"3 puan" / "Puan yok".</summary>
        public string PointsLabel => UnspentPoints > 0 ? UnspentPoints + " puan" : "Puan yok";
        /// <summary>"1/2".</summary>
        public string KeystoneText => Keystones + "/" + SkillTreeTopology.MaxKeystones;

        private readonly TreeNodeView[] _nodes = new TreeNodeView[SkillTreeTopology.NodeCount];
        private readonly TreeSpellChoiceView[] _choices = new TreeSpellChoiceView[ChoiceSlots];
        private readonly Func<byte, SpellDefinition> _spells;
        private readonly int[] _branchTaken = new int[SkillTreeTopology.BranchCount];

        public SkillTreeViewModel(ITreeContent content, Func<byte, SpellDefinition> spells, SkillTreeState state, int level,
            byte ultimateSpellId = 0, bool dead = false)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _spells = spells;
            State = state;
            Level = Mathf.Clamp(level, 1, ProgressionRules.MaxLevel);
            Dead = dead;
            Spent = SkillTreeRules.SpentPoints(state);
            UnspentPoints = Math.Max(0, SkillTreeRules.UnspentPoints(state, Level));
            Keystones = SkillTreeRules.Keystones(state);
            Ultimate = Spell(ultimateSpellId);
            BonusLines = TreeBonusLines.Build(content.BonusesFor(state));

            for (int i = 0; i < _nodes.Length; i++) _nodes[i] = BuildNode((byte)i);
            for (int i = 0; i < _choices.Length; i++) _choices[i] = BuildChoice(FirstChoiceSlot + i);
        }

        public TreeNodeView Node(byte id) => id < _nodes.Length ? _nodes[id] : null;

        public TreeSpellChoiceView ChoiceFor(int slot) =>
            slot >= FirstChoiceSlot && slot < FirstChoiceSlot + ChoiceSlots ? _choices[slot - FirstChoiceSlot] : null;

        /// <summary>Taken nodes of one branch, for the label beside the branch.</summary>
        public int TakenInBranch(int branch) => branch >= 0 && branch < _branchTaken.Length ? _branchTaken[branch] : 0;

        public bool CanTake(byte node) => node < _nodes.Length && _nodes[node].State == TreeNodeState.Takeable;

        public bool CanRelease(byte node) =>
            node < _nodes.Length && _nodes[node].State == TreeNodeState.Taken && SkillTreeRules.CanRelease(State, node);

        private SpellDefinition Spell(byte id) => id != 0 && _spells != null ? _spells(id) : null;

        private TreeNodeView BuildNode(byte id)
        {
            var kind = SkillTreeTopology.KindOf(id);
            var node = new TreeNodeView
            {
                Id = id,
                Kind = kind,
                Branch = id / SkillTreeTopology.NodesPerBranch,
                Name = Content.NameOf(id) ?? string.Empty,
                Slot = Content.SlotOf(id)
            };
            if (node.Slot >= 0 && node.Slot < SlotsWithSpell)
                node.Spell = Spell(Content.SpellFor(node.Slot, State));
            else if (node.Slot == SpellSlots.Ultimate)
                node.Spell = Ultimate;

            if ((State.Taken & (1UL << id)) != 0)
            {
                node.State = TreeNodeState.Taken;
                _branchTaken[node.Branch]++;
            }
            else if (SkillTreeRules.CanTake(State, id, Level))
            {
                node.State = TreeNodeState.Takeable;
            }
            else
            {
                node.State = TreeNodeState.Closed;
                node.Closed = ReasonFor(id, kind);
            }
            return node;
        }

        private const int SlotsWithSpell = 5;

        private TreeClosedReason ReasonFor(byte id, TreeNodeKind kind)
        {
            if (kind == TreeNodeKind.Keystone && Keystones >= SkillTreeTopology.MaxKeystones) return TreeClosedReason.KeystoneLimit;
            bool linked = SkillTreeTopology.IsRoot(id) || (SkillTreeTopology.NeighboursOf(id) & State.Taken) != 0;
            if (!linked) return TreeClosedReason.NotLinked;
            if (UnspentPoints <= 0) return TreeClosedReason.NoPoints;
            return TreeClosedReason.Other;
        }

        private TreeSpellChoiceView BuildChoice(int slot)
        {
            bool locked = !SkillTreeRules.SlotUnlocked(slot, Level);
            var view = new TreeSpellChoiceView
            {
                Slot = slot,
                Key = SpellSlots.ShortKeys[slot],
                Locked = locked,
                UnlockLevel = SpellSlots.UnlockLevel(slot),
                LockLabel = locked ? TreeText.AtLevel(SpellSlots.UnlockLevel(slot)) + " açılır" : string.Empty
            };
            byte[] candidates = Content.Candidates(slot) ?? Array.Empty<byte>();
            byte current = Content.SpellFor(slot, State);
            for (int o = 0; o < 2; o++)
            {
                byte id = o < candidates.Length ? candidates[o] : (byte)0;
                var spell = Spell(id);
                var candidate = new TreeCandidateView
                {
                    SpellId = id,
                    Spell = spell,
                    Name = spell != null && !string.IsNullOrEmpty(spell.DisplayName) ? spell.DisplayName : "Büyü " + (o + 1),
                    Selected = id != 0 && id == current
                };
                if (!locked && !candidate.Selected && id != 0) candidate.Note = MoveNote(slot, (byte)o);
                view.Candidates[o] = candidate;
            }
            return view;
        }

        /// <summary>Which other slots change their spell when this candidate is chosen.</summary>
        private string MoveNote(int slot, byte option)
        {
            var after = State;
            if (!Content.TryChooseSpell(ref after, slot, option)) return string.Empty;
            string note = string.Empty;
            for (int other = FirstChoiceSlot; other < FirstChoiceSlot + ChoiceSlots; other++)
            {
                if (other == slot) continue;
                byte before = Content.SpellFor(other, State);
                byte next = Content.SpellFor(other, after);
                if (before == next) continue;
                if (note.Length > 0) note += " ";
                note += SpellSlots.ShortKeys[other] + " slotunda " + NameOf(before) + " yerine " + NameOf(next) + " gelir.";
            }
            return note;
        }

        private string NameOf(byte spellId)
        {
            var spell = Spell(spellId);
            return spell != null && !string.IsNullOrEmpty(spell.DisplayName) ? spell.DisplayName : "başka büyü";
        }

        /// <summary>What a left click (take) or right click (release) on a node would change.</summary>
        public TreePreview PreviewNode(byte node, bool release)
        {
            if (node >= _nodes.Length) return TreePreview.None;
            var after = State;
            bool ok = release ? SkillTreeRules.TryRelease(ref after, node) : SkillTreeRules.TryTake(ref after, node, Level);
            if (!ok) return TreePreview.None;
            return new TreePreview(true, release, node, 0, State.Taken & ~after.Taken, Content.ChangedSlots(State, after));
        }

        /// <summary>What picking a candidate of Q/E/F would change; none for a locked slot or the spell already chosen.</summary>
        public TreePreview PreviewSpell(int slot, byte option)
        {
            var choice = ChoiceFor(slot);
            if (choice == null || choice.Locked || option > 1 || choice.Candidates[option].Selected) return TreePreview.None;
            var after = State;
            if (!Content.TryChooseSpell(ref after, slot, option)) return TreePreview.None;
            return new TreePreview(true, false, (byte)(slot - FirstChoiceSlot), option, 0, Content.ChangedSlots(State, after), spell: true);
        }

        /// <summary>Tooltip for a node.</summary>
        public TreeHoverInfo Hover(byte id)
        {
            var node = Node(id);
            if (node == null) return null;
            var info = new TreeHoverInfo
            {
                Node = id,
                Title = node.Name,
                Subtitle = KindText(node.Kind) + " · " + Content.BranchName(node.Branch),
                Effect = Content.DescribeEffect(id) ?? string.Empty,
                Cost = Content.DescribeCost(id) ?? string.Empty
            };
            switch (node.State)
            {
                case TreeNodeState.Taken:
                    if (SkillTreeRules.CanRelease(State, id))
                    {
                        info.Action = "Sağ tık: bırak, puanın geri gelir.";
                        info.Tone = TreeTone.Good;
                        info.LockHint = LockHintFor(PreviewNode(id, true));
                    }
                    else
                    {
                        info.Action = ReleaseRefusal;
                        info.Tone = TreeTone.Bad;
                    }
                    break;
                case TreeNodeState.Takeable:
                    info.Action = "Sol tık: al, 1 puan harcar.";
                    info.Tone = TreeTone.Good;
                    info.LockHint = LockHintFor(PreviewNode(id, false));
                    break;
                default:
                    FillClosed(info, node);
                    break;
            }
            return info;
        }

        public const string ReleaseRefusal = "Bırakılamaz: ona bağlı düğümler kopar. Önce uçtakileri bırak.";

        private void FillClosed(TreeHoverInfo info, TreeNodeView node)
        {
            info.Tone = TreeTone.Warn;
            if (node.Closed == TreeClosedReason.KeystoneLimit)
            {
                info.Action = "En fazla " + SkillTreeTopology.MaxKeystones + " ana yetenek alınır.";
                info.Tone = TreeTone.Bad;
                return;
            }
            ulong path = SkillTreeRules.PathTo(State.Taken, node.Id);
            int cost = BitCount(path);
            if (cost >= 2)
            {
                info.Path = path;
                info.PathCost = cost;
                info.PathText = cost + " puan" + (cost > UnspentPoints ? " · " + (cost - UnspentPoints) + " puan eksik" : string.Empty);
                info.Action = "Kilitli: önce yoldaki düğümleri al.";
                return;
            }
            switch (node.Closed)
            {
                case TreeClosedReason.NoPoints:
                    info.Action = "Puanın yok. Level atla ya da başka bir düğümü bırak.";
                    info.Tone = TreeTone.Bad;
                    break;
                case TreeClosedReason.NotLinked:
                    info.Action = "Kilitli: önce yanındaki bir düğümü al.";
                    break;
                default:
                    info.Action = "Şu an alınamaz.";
                    break;
            }
        }

        private static string KindText(TreeNodeKind kind) => kind switch
        {
            TreeNodeKind.Keystone => "Ana yetenek",
            TreeNodeKind.Notable => "Büyük düğüm",
            _ => "Küçük düğüm"
        };

        /// <summary>"Q, E: 5 sn bekleme" for the slots a preview would lock; empty when none.</summary>
        public static string LockHintFor(TreePreview preview)
        {
            if (!preview.Valid || preview.ChangedSlots == 0) return string.Empty;
            string keys = string.Empty;
            for (int slot = 0; slot < SpellSlots.Count; slot++)
            {
                if ((preview.ChangedSlots & (1 << slot)) == 0) continue;
                if (keys.Length > 0) keys += ", ";
                keys += SpellSlots.ShortKeys[slot];
            }
            return keys.Length == 0 ? string.Empty : keys + ": " + LockSeconds;
        }

        public static int BitCount(ulong bits)
        {
            int count = 0;
            for (; bits != 0; bits &= bits - 1) count++;
            return count;
        }
    }
}
