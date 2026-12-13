using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// The dash box beside the spell slots (Hud.uxml "hud-dash"): class-coloured frame, one pip per charge
    /// (filled = ready, hollow = recharging), the same cooldown sweep and seconds as a spell slot, and the
    /// "Shift" key chip. Built once in code, repainted only when something changed, no per-frame allocation.
    /// Shared by HudScreen and MenuCapture.
    /// </summary>
    public sealed class DashIndicatorView
    {
        public VisualElement Root { get; }
        private readonly VisualElement[] _pips = new VisualElement[DashIndicatorModel.MaxPips];
        private readonly CooldownSweep _sweep;
        private readonly Label _name;
        private readonly Label _time;
        private readonly Label _key;

        private DashIndicatorState _shownState = (DashIndicatorState)255;
        private int _shownCharges = -1, _shownMax = -1;
        private int _shownKit = -1;
        private string _shownClass;

        public DashIndicatorView(VisualElement host)
        {
            Root = host;
            Root.Clear();
            Root.AddToClassList("hud-dash");

            var pipRow = Make("hud-dash__pips");
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = Make("hud-dash__pip");
                pipRow.Add(_pips[i]);
            }
            _sweep = new CooldownSweep();
            _sweep.AddToClassList("hud-dash__sweep");
            _name = MakeLabel("hud-dash__name");
            _name.text = DashIndicatorModel.NameText;
            _time = MakeLabel("numeric hud-dash__time");
            _key = MakeLabel("hud-dash__key");
            _key.text = DashIndicatorModel.KeyText;

            Root.Add(_sweep);
            Root.Add(pipRow);
            Root.Add(_name);
            Root.Add(_time);
            Root.Add(_key);
        }

        public void Apply(in DashIndicatorModel model, byte kit)
        {
            if (model.State != _shownState)
            {
                bool hidden = model.State == DashIndicatorState.Hidden;
                Root.EnableInClassList("hidden", hidden);
                Root.EnableInClassList("hud-dash--ready", model.State == DashIndicatorState.Ready);
                Root.EnableInClassList("hud-dash--partial", model.State == DashIndicatorState.Partial);
                Root.EnableInClassList("hud-dash--empty", model.State == DashIndicatorState.Empty);
                _name.EnableInClassList("hidden", model.State == DashIndicatorState.Partial || model.State == DashIndicatorState.Empty);
                _shownState = model.State;
            }
            if (model.State == DashIndicatorState.Hidden) return;

            if (kit != _shownKit)
            {
                _shownKit = kit;
                if (_shownClass != null) Root.RemoveFromClassList(_shownClass);
                _shownClass = ClassPalette.UssClassOf(kit);
                Root.AddToClassList(_shownClass);
            }
            if (model.Charges != _shownCharges || model.MaxCharges != _shownMax)
            {
                _shownCharges = model.Charges;
                _shownMax = model.MaxCharges;
                for (int i = 0; i < _pips.Length; i++)
                {
                    _pips[i].EnableInClassList("hidden", !model.PipVisible(i));
                    _pips[i].EnableInClassList("hud-dash__pip--full", model.PipFilled(i));
                }
            }
            _sweep.Fraction = model.SweepFraction;
            if (_time.text != model.TimeText) _time.text = model.TimeText;
        }

        private static VisualElement Make(string classes)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) element.AddToClassList(c);
            return element;
        }

        private static Label MakeLabel(string classes)
        {
            var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            foreach (var c in classes.Split(' ')) label.AddToClassList(c);
            return label;
        }
    }
}
