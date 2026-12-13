using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Cooldown sweep: a dark shade over the icon whose height is the part of the cooldown still to
    /// go; it drains from the bottom up as the spell comes back. (A radial pie drawn with
    /// generateVisualContent did not render in the player build, so this uses a plain element.)
    /// </summary>
    public sealed class CooldownSweep : VisualElement
    {
        private readonly VisualElement _shade;
        private float _fraction = -1f;

        public CooldownSweep()
        {
            pickingMode = PickingMode.Ignore;
            _shade = new VisualElement { pickingMode = PickingMode.Ignore };
            _shade.AddToClassList("cooldown-sweep__shade");
            Add(_shade);
            Fraction = 0f;
        }

        /// <summary>0 = nothing covered, 1 = fully covered.</summary>
        public float Fraction
        {
            get => Mathf.Max(0f, _fraction);
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(value - _fraction) < 0.002f) return;
                _fraction = value;
                _shade.style.height = Length.Percent(value * 100f);
                _shade.style.display = value > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }

    /// <summary>
    /// One HUD spell slot built in code: icon, radial sweep, seconds, key chip, lock glyph with
    /// "Lv N", or "K: seç" when the slot is open but empty. Shared by HudScreen and MenuCapture.
    /// </summary>
    public sealed class HudSlotView
    {
        public VisualElement Root { get; }
        private readonly VisualElement _icon;
        private readonly CooldownSweep _sweep;
        private readonly Label _time;
        private readonly Label _key;
        private readonly VisualElement _lock;
        private readonly Label _lockLevel;
        private readonly Label _empty;
        private const long FlashMillis = 180;
        private Sprite _shownIcon;
        private string _shownState;

        public HudSlotView(int slot)
        {
            Root = Make("hud-slot", "hud-slot-" + slot);
            _icon = Make("hud-slot__icon");
            _sweep = new CooldownSweep();
            _sweep.AddToClassList("hud-slot__sweep");
            _time = MakeLabel("numeric hud-slot__time");
            _empty = MakeLabel("hud-slot__empty");
            _empty.text = "K: seç";
            _lock = Make("hud-slot__lock");
            _lock.Add(LockGlyph());
            _lockLevel = MakeLabel("hud-slot__lv");
            _lock.Add(_lockLevel);
            _key = MakeLabel("hud-slot__key");
            _key.text = SpellSlots.ShortKeys[slot];
            if (slot == SpellSlots.Ultimate) Root.AddToClassList("hud-slot--ult");
            Root.Add(_icon);
            Root.Add(_sweep);
            Root.Add(_time);
            Root.Add(_empty);
            Root.Add(_lock);
            Root.Add(_key);
        }

        /// <summary>Creates the six slots inside <paramref name="container"/> (cleared first).</summary>
        public static HudSlotView[] CreateRow(VisualElement container)
        {
            var views = new HudSlotView[SpellSlots.Count];
            container?.Clear();
            for (int i = 0; i < views.Length; i++)
            {
                views[i] = new HudSlotView(i);
                container?.Add(views[i].Root);
            }
            return views;
        }

        public static VisualElement LockGlyph()
        {
            var glyph = Make("lock-glyph");
            glyph.Add(Make("lock-glyph__shackle"));
            glyph.Add(Make("lock-glyph__body"));
            return glyph;
        }

        public void Apply(in HudSlotViewModel model)
        {
            string state = model.State;
            if (state != _shownState)
            {
                Root.EnableInClassList("hud-slot--locked", model.Locked);
                Root.EnableInClassList("hud-slot--empty", model.Empty);
                Root.EnableInClassList("hud-slot--cooling", state == HudSlotViewModel.StateCooling);
                Root.EnableInClassList("hud-slot--nopower", state == HudSlotViewModel.StateNoPower);
                Root.EnableInClassList("hud-slot--ready", state == HudSlotViewModel.StateReady);
                _lock.EnableInClassList("hidden", !model.Locked);
                _empty.EnableInClassList("hidden", !model.Empty);
                if (HudBadgeRules.ShouldFlashReady(_shownState, state)) Flash();
                _shownState = state;
            }
            if (_lockLevel.text != model.LockLabel) _lockLevel.text = model.LockLabel;
            var icon = model.Locked || model.Empty ? null : model.Icon;
            if (icon != _shownIcon)
            {
                _shownIcon = icon;
                _icon.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground(StyleKeyword.None);
            }
            _sweep.Fraction = model.CooldownFraction;
            if (_time.text != model.CooldownText) _time.text = model.CooldownText;
        }

        private void Flash()
        {
            Root.AddToClassList("hud-slot--flash");
            Root.schedule.Execute(() => Root.RemoveFromClassList("hud-slot--flash")).StartingIn(FlashMillis);
        }

        private static VisualElement Make(string classes, string name = null)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            if (name != null) element.name = name;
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
