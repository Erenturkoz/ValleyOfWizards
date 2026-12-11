using System;
using BuyucuArena.Match;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    public struct LobbyCardModel
    {
        public string Name;
        public byte Kit;
        public bool Ready;
        public bool Host;
        public bool Local;
        public Sprite Emblem;
    }

    public struct LobbySpellModel
    {
        public Sprite Icon;
        public string Name;
        public string Key;
    }

    /// <summary>Everything the lobby screen shows, as plain data. Built by LobbyScreen from the match state, or by MenuCapture.</summary>
    public sealed class LobbyViewModel
    {
        public string Header = string.Empty;
        public LobbyCardModel[] Cards = Array.Empty<LobbyCardModel>();
        public bool Steam;
        public byte LocalKit;
        public bool LocalReady;
        public bool IsHost;
        public int Stocks = 3;
        public int DurationSeconds = 480;
        public string ReadyLabel = string.Empty;
        public string StartReason = string.Empty;
        public bool CanStart;
        public Sprite[] KitEmblems = new Sprite[ClassPalette.KitCount];
        public LobbySpellModel[][] KitSpells = new LobbySpellModel[ClassPalette.KitCount][];
    }

    /// <summary>
    /// Paints Lobby.uxml (mockup lobby-a.html): player cards left and right, class showcase text and picker in the
    /// middle (the 3D showcase shows through), bottom bar. Holds no game state; actions go out as callbacks.
    /// </summary>
    public sealed class LobbyView
    {
        public sealed class Actions
        {
            public Action<byte> PickKit;
            public Action Invite;
            public Action ToggleReady;
            public Action Start;
            public Action Leave;
            public Action<int?, int?> Config;
        }

        private readonly VisualElement _root;
        private readonly Actions _actions;
        private readonly Label _header;
        private readonly VisualElement _left;
        private readonly VisualElement _right;
        private readonly Button _invite;
        private readonly VisualElement _stocksButtons;
        private readonly VisualElement _durationButtons;
        private readonly Label _stocksValue;
        private readonly Label _durationValue;
        private readonly Label _className;
        private readonly Label _classTagline;
        private readonly VisualElement _spells;
        private readonly VisualElement _picker;
        private readonly Button _ready;
        private readonly Button _start;
        private readonly Button _leave;
        private readonly Label _readyHint;
        private readonly Label _startReason;
        private readonly VisualElement[] _pickerCards = new VisualElement[LobbyViewRules.ClassOptions.Length];
        private readonly Button[] _stockOptions;
        private readonly Button[] _durationOptions;

        public VisualElement Root => _root;

        /// <summary>Returns null (and logs) when Lobby.uxml lacks one of the named elements.</summary>
        public static LobbyView TryCreate(VisualElement documentRoot, Actions actions)
        {
            var root = documentRoot?.Q<VisualElement>("lobby-root");
            if (root == null) return null;
            string[] names = { "lobby-header", "lobby-col-left", "lobby-col-right", "lobby-invite", "lobby-stocks",
                "lobby-durations", "lobby-stocks-value", "lobby-duration-value", "lobby-cname", "lobby-ctag",
                "lobby-spells", "lobby-classes", "lobby-ready", "lobby-start", "lobby-leave", "lobby-ready-hint",
                "lobby-start-reason" };
            foreach (var name in names)
            {
                if (root.Q(name) != null) continue;
                Debug.LogError($"[LobbyView] Lobby.uxml is missing '{name}'.");
                return null;
            }
            return new LobbyView(root, actions);
        }

        private LobbyView(VisualElement root, Actions actions)
        {
            _root = root;
            _actions = actions;
            _header = root.Q<Label>("lobby-header");
            _left = root.Q("lobby-col-left");
            _right = root.Q("lobby-col-right");
            _invite = root.Q<Button>("lobby-invite");
            _stocksButtons = root.Q("lobby-stocks");
            _durationButtons = root.Q("lobby-durations");
            _stocksValue = root.Q<Label>("lobby-stocks-value");
            _durationValue = root.Q<Label>("lobby-duration-value");
            _className = root.Q<Label>("lobby-cname");
            _classTagline = root.Q<Label>("lobby-ctag");
            _spells = root.Q("lobby-spells");
            _picker = root.Q("lobby-classes");
            _ready = root.Q<Button>("lobby-ready");
            _start = root.Q<Button>("lobby-start");
            _leave = root.Q<Button>("lobby-leave");
            _readyHint = root.Q<Label>("lobby-ready-hint");
            _startReason = root.Q<Label>("lobby-start-reason");

            _header.enableRichText = false;
            _stocksButtons.Clear();
            _durationButtons.Clear();
            _picker.Clear();

            var stocks = MatchOptions.Stocks;
            _stockOptions = new Button[stocks.Length];
            for (int i = 0; i < stocks.Length; i++)
            {
                int value = stocks[i];
                _stockOptions[i] = AddOption(_stocksButtons, value.ToString(), () => _actions.Config?.Invoke(value, null));
            }
            var durations = MatchOptions.DurationsSeconds;
            _durationOptions = new Button[durations.Length];
            for (int i = 0; i < durations.Length; i++)
            {
                int value = durations[i];
                _durationOptions[i] = AddOption(_durationButtons, MinutesText(value), () => _actions.Config?.Invoke(null, value));
            }

            BuildPicker();
            _invite.clicked += () => _actions.Invite?.Invoke();
            _ready.clicked += () => _actions.ToggleReady?.Invoke();
            _start.clicked += () => _actions.Start?.Invoke();
            _leave.clicked += () => _actions.Leave?.Invoke();
        }

        public void SetHidden(bool hidden) => _root.EnableInClassList("hidden", hidden);

        public void Apply(LobbyViewModel model)
        {
            _header.text = model.Header;
            _invite.EnableInClassList("hidden", !model.Steam);
            BuildCards(model);
            ApplyClass(model);
            ApplyPicker(model);
            ApplySettings(model);

            _ready.EnableInClassList("lobby-ready--on", model.LocalReady);
            _readyHint.text = model.ReadyLabel;
            _readyHint.EnableInClassList("hidden", model.IsHost && !model.CanStart);
            _start.EnableInClassList("hidden", !model.IsHost);
            _start.SetEnabled(model.IsHost && model.CanStart);
            _startReason.EnableInClassList("hidden", !model.IsHost || model.CanStart);
            _startReason.text = model.StartReason;
        }

        private void BuildCards(LobbyViewModel model)
        {
            _left.Clear();
            _right.Clear();
            for (int slot = 0; slot < LobbyViewRules.SlotCount; slot++)
            {
                var parent = LobbyViewRules.IsRightColumn(slot) ? _right : _left;
                if (slot < model.Cards.Length) parent.Add(BuildCard(model.Cards[slot], slot + 1));
                else parent.Add(BuildEmptyCard(slot + 1, model.Steam));
            }
        }

        private static VisualElement BuildCard(LobbyCardModel card, int number)
        {
            Color color = ClassPalette.ColorOf(card.Kit);
            var root = Div("lobby-card");
            if (card.Ready || card.Host) root.AddToClassList("lobby-card--ready");
            if (card.Local) root.AddToClassList("lobby-card--me");

            var edge = Div("lobby-card__edge");
            edge.style.backgroundColor = color;
            root.Add(edge);

            var emblem = Div("lobby-card__emblem");
            SetBorder(emblem, color);
            if (card.Emblem != null) emblem.style.backgroundImage = new StyleBackground(card.Emblem);
            root.Add(emblem);

            var info = Div("lobby-card__info");
            var nameRow = Div("lobby-card__name-row");
            if (card.Host) nameRow.Add(Div("lobby-crown"));
            nameRow.Add(NewLabel(card.Name, "lobby-card__name"));
            info.Add(nameRow);
            var classLabel = NewLabel(LobbyViewRules.Upper(ClassPalette.NameOf(card.Kit)), "lobby-card__class");
            classLabel.style.color = color;
            info.Add(classLabel);

            string badge = card.Host ? "ODA SAHİBİ" : card.Ready ? "HAZIR" : "BEKLİYOR";
            var badgeLabel = NewLabel(badge, "lobby-badge");
            badgeLabel.AddToClassList(card.Host || card.Ready ? "lobby-badge--ok" : "lobby-badge--wait");
            info.Add(badgeLabel);
            root.Add(info);

            root.Add(NewLabel(number.ToString(), "lobby-card__num", "numeric"));
            if (card.Local) root.Add(NewLabel("SEN", "lobby-card__you"));
            return root;
        }

        private VisualElement BuildEmptyCard(int number, bool steam)
        {
            var root = Div("lobby-card", "lobby-card--empty");
            root.Add(NewLabel(number + "  BEKLENİYOR", "lobby-card__waiting"));
            if (steam)
            {
                root.AddToClassList("lobby-card--invite");
                root.Add(NewLabel("+  Davet et", "lobby-card__invite"));
                root.RegisterCallback<ClickEvent>(_ => _actions.Invite?.Invoke());
            }
            return root;
        }

        private void BuildPicker()
        {
            var options = LobbyViewRules.ClassOptions;
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                var card = Div("lobby-class", option.UssClass);
                var emblem = Div("lobby-class__emblem");
                card.Add(emblem);
                card.Add(NewLabel(LobbyViewRules.Upper(option.Name), "lobby-class__name"));
                if (option.Locked)
                {
                    card.AddToClassList("lobby-class--locked");
                    card.Add(NewLabel("Yakında", "lobby-class__soon"));
                }
                else
                {
                    byte kit = option.Kit;
                    card.RegisterCallback<ClickEvent>(_ => _actions.PickKit?.Invoke(kit));
                }
                _picker.Add(card);
                _pickerCards[i] = card;
            }
        }

        private void ApplyPicker(LobbyViewModel model)
        {
            var options = LobbyViewRules.ClassOptions;
            for (int i = 0; i < options.Length; i++)
            {
                var card = _pickerCards[i];
                bool selected = !options[i].Locked && options[i].Kit == model.LocalKit;
                card.EnableInClassList("lobby-class--selected", selected);
                if (options[i].Locked) continue;
                var emblem = card[0];
                var sprite = options[i].Kit < model.KitEmblems.Length ? model.KitEmblems[options[i].Kit] : null;
                emblem.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
            }
        }

        private void ApplyClass(LobbyViewModel model)
        {
            byte kit = model.LocalKit;
            Color color = ClassPalette.ColorOf(kit);
            _className.text = LobbyViewRules.Upper(ClassPalette.NameOf(kit));
            _className.style.color = color;
            string tagline = string.Empty;
            foreach (var option in LobbyViewRules.ClassOptions)
                if (!option.Locked && option.Kit == kit) tagline = option.Tagline;
            _classTagline.text = LobbyViewRules.Upper(tagline);

            _spells.Clear();
            var spells = kit < model.KitSpells.Length ? model.KitSpells[kit] : null;
            if (spells == null) return;
            foreach (var spell in spells)
            {
                var slot = Div("lobby-spell");
                var icon = Div("lobby-spell__icon");
                SetBorder(icon, color);
                if (spell.Icon != null) icon.style.backgroundImage = new StyleBackground(spell.Icon);
                slot.Add(icon);
                slot.Add(NewLabel(spell.Key, "lobby-spell__key"));
                slot.Add(NewLabel(spell.Name, "lobby-spell__name"));
                _spells.Add(slot);
            }
        }

        private void ApplySettings(LobbyViewModel model)
        {
            var stockValues = MatchOptions.Stocks;
            var durationValues = MatchOptions.DurationsSeconds;
            for (int i = 0; i < _stockOptions.Length; i++)
                _stockOptions[i].EnableInClassList("button--selected", stockValues[i] == model.Stocks);
            for (int i = 0; i < _durationOptions.Length; i++)
                _durationOptions[i].EnableInClassList("button--selected", durationValues[i] == model.DurationSeconds);
            _stocksButtons.EnableInClassList("hidden", !model.IsHost);
            _durationButtons.EnableInClassList("hidden", !model.IsHost);
            _stocksValue.text = model.Stocks.ToString();
            _durationValue.text = MinutesText(model.DurationSeconds);
            _stocksValue.EnableInClassList("hidden", model.IsHost);
            _durationValue.EnableInClassList("hidden", model.IsHost);
        }

        public static string MinutesText(int seconds) => $"{seconds / 60} dk";

        private static Button AddOption(VisualElement parent, string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("button");
            button.AddToClassList("numeric");
            button.AddToClassList("lobby-option");
            parent.Add(button);
            return button;
        }

        private static void SetBorder(VisualElement element, Color color)
        {
            element.style.borderTopColor = element.style.borderBottomColor =
                element.style.borderLeftColor = element.style.borderRightColor = color;
        }

        private static VisualElement Div(params string[] classes)
        {
            var element = new VisualElement();
            foreach (var c in classes) element.AddToClassList(c);
            return element;
        }

        private static Label NewLabel(string text, params string[] classes)
        {
            var label = new Label(text) { enableRichText = false, pickingMode = PickingMode.Ignore };
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }
    }
}
