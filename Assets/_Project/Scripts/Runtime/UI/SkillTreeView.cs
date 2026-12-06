using System;
using System.Collections.Generic;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Paints a SkillTreeViewModel into SkillTree.uxml: builds the five columns of option cards once
    /// per tree asset, then only swaps classes and texts. Raises take/release/hover; it never edits
    /// the tree itself. Shared by SkillTreeScreen (live) and MenuCapture (sample data).
    /// </summary>
    public sealed class SkillTreeView
    {
        private static readonly string[] StateClasses =
        {
            "tree-card--taken", "tree-card--available", "tree-card--switch", "tree-card--prereq",
            "tree-card--level", "tree-card--poor", "tree-card--inuse"
        };

        private sealed class Card
        {
            public byte Node;
            public byte Option;
            public VisualElement Root;
            public VisualElement Icon;
            public Label Title;
            public Label State;
            public string ShownClass;
        }

        private sealed class Column
        {
            public VisualElement Root;
            public Label Key;
            public VisualElement Icon;
            public Label Name;
            public VisualElement Lock;
            public Label LockText;
        }

        public event Action<byte, byte> TakeRequested;
        public event Action<byte, byte> ReleaseRequested;
        /// <summary>Hovered card (node, option), or null when the pointer leaves every card.</summary>
        public event Action<(byte Node, byte Option)?> HoverChanged;
        public event Action CloseRequested;

        public VisualElement Root { get; }
        private readonly VisualElement _columnsHost;
        private readonly Label _class, _level, _pointsNum, _pointsText, _ultName, _ultText;
        private readonly VisualElement _points, _dead, _ult, _ultIcon;
        private readonly Label _detailTitle, _detailBody, _detailReason, _detailCooldown;
        private readonly Column[] _columns = new Column[SkillTreeViewModel.Columns];
        private readonly Dictionary<int, Card> _cards = new();
        private readonly Dictionary<byte, VisualElement> _links = new();
        private SkillTreeAsset _builtFor;

        public SkillTreeView(VisualElement documentRoot)
        {
            Root = documentRoot.Q<VisualElement>("tree-root");
            _columnsHost = Root.Q<VisualElement>("tree-columns");
            _class = Root.Q<Label>("tree-class");
            _level = Root.Q<Label>("tree-level");
            _points = Root.Q<VisualElement>("tree-points");
            _pointsNum = Root.Q<Label>("tree-points-num");
            _pointsText = Root.Q<Label>("tree-points-text");
            _dead = Root.Q<VisualElement>("tree-dead");
            _ult = Root.Q<VisualElement>("tree-ult");
            _ultIcon = Root.Q<VisualElement>("tree-ult-icon");
            _ultName = Root.Q<Label>("tree-ult-name");
            _ultText = Root.Q<Label>("tree-ult-text");
            _detailTitle = Root.Q<Label>("tree-detail-title");
            _detailBody = Root.Q<Label>("tree-detail-body");
            _detailReason = Root.Q<Label>("tree-detail-reason");
            _detailCooldown = Root.Q<Label>("tree-detail-cooldown");
            var close = Root.Q<Button>("tree-close");
            if (close != null) close.clicked += () => CloseRequested?.Invoke();
            // Right clicks must not open anything behind the panel.
            Root.RegisterCallback<ContextClickEvent>(e => e.StopPropagation());
        }

        public bool Visible
        {
            get => !Root.ClassListContains("hidden");
            set => Root.EnableInClassList("hidden", !value);
        }

        private static int Key(byte node, byte option) => node * 2 + option;

        private void Build(SkillTreeViewModel model)
        {
            _columnsHost.Clear();
            _cards.Clear();
            _links.Clear();
            for (int c = 0; c < SkillTreeViewModel.Columns; c++)
            {
                var columnModel = model.ColumnViews[c];
                var column = new Column { Root = Make("tree-column") };
                var head = Make("tree-column__head");
                column.Key = MakeLabel("tree-column__key", columnModel.Key);
                if (columnModel.Key.Length > 2) column.Key.AddToClassList("tree-column__key--wide");
                column.Icon = Make("tree-column__icon");
                column.Name = MakeLabel("tree-column__name", string.Empty);
                column.Lock = Make("tree-column__lock");
                column.Lock.Add(HudSlotView.LockGlyph());
                column.LockText = MakeLabel("tree-column__lock-text", string.Empty);
                column.Lock.Add(column.LockText);
                head.Add(column.Key);
                head.Add(column.Icon);
                head.Add(column.Name);
                head.Add(column.Lock);
                column.Root.Add(head);

                for (int i = 0; i < columnModel.Nodes.Count; i++)
                {
                    var node = columnModel.Nodes[i];
                    if (i > 0)
                    {
                        var link = Make("tree-link");
                        _links[node.Id] = link;
                        column.Root.Add(link);
                    }
                    var row = Make("tree-node");
                    for (byte o = 0; o < 2; o++) row.Add(BuildCard(node, o));
                    column.Root.Add(row);
                }
                _columns[c] = column;
                _columnsHost.Add(column.Root);
            }
            _builtFor = model.Tree;
        }

        private VisualElement BuildCard(TreeNodeView node, byte option)
        {
            var card = new Card { Node = node.Id, Option = option, Root = Make("tree-card") };
            card.Root.pickingMode = PickingMode.Position;
            if (node.IsSpellChoice)
            {
                card.Root.AddToClassList("tree-card--spell");
                card.Icon = Make("tree-card__icon");
                card.Root.Add(card.Icon);
            }
            card.Title = MakeLabel("tree-card__title", string.Empty);
            card.State = MakeLabel("tree-card__state", string.Empty);
            card.Root.Add(card.Title);
            card.Root.Add(card.State);
            card.Root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) TakeRequested?.Invoke(card.Node, card.Option);
                else if (e.button == 1) ReleaseRequested?.Invoke(card.Node, card.Option);
                e.StopPropagation();
            });
            card.Root.RegisterCallback<PointerEnterEvent>(_ => HoverChanged?.Invoke((card.Node, card.Option)));
            card.Root.RegisterCallback<PointerLeaveEvent>(_ => HoverChanged?.Invoke(null));
            _cards[Key(node.Id, option)] = card;
            return card.Root;
        }

        /// <param name="hovered">Card under the pointer (detail bar), or null.</param>
        /// <param name="preview">What clicking the hovered card would release / put on cooldown.</param>
        public void Apply(SkillTreeViewModel model, string className, Color classColor,
            (byte Node, byte Option)? hovered, TreePreview preview)
        {
            if (model == null) return;
            if (_builtFor != model.Tree || _cards.Count == 0) Build(model);

            _class.text = className;
            _class.style.color = classColor;
            _level.text = "Level " + model.Level;
            _pointsNum.text = model.UnspentPoints.ToString();
            _pointsText.text = model.UnspentPoints > 0 ? "puan" : "puan yok";
            _points.EnableInClassList("tree-points--empty", model.UnspentPoints <= 0);
            _dead.EnableInClassList("hidden", !model.Dead);

            var ult = model.Ultimate;
            _ult.EnableInClassList("hidden", ult == null);
            _ult.EnableInClassList("tree-ult--locked", !model.UltimateUnlocked);
            if (ult != null)
            {
                SetIcon(_ultIcon, ult.Icon);
                _ultName.text = "R · " + ult.DisplayName;
                _ultText.text = model.UltimateUnlocked ? "Son büyü hazır" : "Level 15'te otomatik gelir";
            }

            for (int c = 0; c < SkillTreeViewModel.Columns; c++)
            {
                var view = model.ColumnViews[c];
                var column = _columns[c];
                column.Root.EnableInClassList("tree-column--locked", view.Locked);
                column.Lock.EnableInClassList("hidden", !view.Locked);
                column.LockText.text = view.LockLabel;
                bool hasSpell = !view.Locked && view.Spell != null;
                column.Icon.EnableInClassList("hidden", !hasSpell);
                column.Name.EnableInClassList("hidden", view.Locked);
                if (hasSpell) SetIcon(column.Icon, view.Spell.Icon);
                column.Name.text = hasSpell ? view.SpellName : "Büyü seç";
                column.Name.EnableInClassList("tree-column__name--none", !hasSpell);

                foreach (var node in view.Nodes)
                {
                    if (_links.TryGetValue(node.Id, out var link)) link.EnableInClassList("tree-link--taken", node.Taken);
                    for (byte o = 0; o < 2; o++)
                        ApplyCard(node, node.Options[o], hovered, preview);
                }
            }
            ApplyDetail(model, hovered, preview);
        }

        private void ApplyCard(TreeNodeView node, TreeOptionView option, (byte Node, byte Option)? hovered, TreePreview preview)
        {
            if (!_cards.TryGetValue(Key(node.Id, option.Option), out var card)) return;
            string cls = StateClasses[(int)option.State];
            if (cls != card.ShownClass)
            {
                if (card.ShownClass != null) card.Root.RemoveFromClassList(card.ShownClass);
                card.Root.AddToClassList(cls);
                card.ShownClass = cls;
            }
            bool releasing = option.State == TreeOptionState.Taken && preview.Releases(node.Id);
            card.Root.EnableInClassList("tree-card--releasing", releasing);
            card.Root.EnableInClassList("tree-card--focus",
                hovered.HasValue && hovered.Value.Node == node.Id && hovered.Value.Option == option.Option && !releasing);
            card.Title.text = option.Title;
            card.State.text = releasing ? "Bırakılacak" : option.StateLabel;
            if (card.Icon != null) SetIcon(card.Icon, option.Spell != null ? option.Spell.Icon : null);
        }

        private void ApplyDetail(SkillTreeViewModel model, (byte Node, byte Option)? hovered, TreePreview preview)
        {
            var option = hovered.HasValue ? model.Option(hovered.Value.Node, hovered.Value.Option) : null;
            if (option == null)
            {
                _detailTitle.text = model.UnspentPoints > 0
                    ? model.UnspentPoints + " puanın var: bir kart seç"
                    : "Puanların harcandı";
                _detailBody.text = "Her basamakta iki seçenekten biri alınır; alttaki basamak için üstteki alınmış olmalı.";
                _detailReason.text = "Bir kartın üstüne gel: ne yaptığını ve tıklayınca ne olacağını burada gör.";
                _detailCooldown.EnableInClassList("hidden", true);
                return;
            }
            _detailTitle.text = option.Title;
            // Describe() already starts with the modifier name for upgrades: keep only the text after it.
            string body = option.Description ?? string.Empty;
            int colon = body.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0 && body.StartsWith(option.Title, StringComparison.Ordinal)) body = body.Substring(colon + 2);
            _detailBody.text = body;

            string reason = option.Reason;
            int released = SkillTreeViewModel.ReleasedCount(preview);
            if (preview.Valid && preview.Release && released > 0)
                reason = "Sağ tık: " + released + " basamak bırakılır, " + released + " puan geri gelir.";
            else if (preview.Valid && !preview.Release && released > 0)
                reason = option.Reason + " Bu slotun " + released + " güçlendirmesi sıfırlanır.";
            _detailReason.text = reason;

            string hint = SkillTreeViewModel.CooldownHintFor(preview);
            _detailCooldown.EnableInClassList("hidden", hint.Length == 0);
            _detailCooldown.text = hint;
        }

        private static void SetIcon(VisualElement element, Sprite sprite)
        {
            element.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
        }

        private static VisualElement Make(string cls)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(cls);
            return element;
        }

        private static Label MakeLabel(string cls, string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(cls);
            return label;
        }
    }
}
