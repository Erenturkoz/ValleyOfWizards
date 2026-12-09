using System;
using BuyucuArena.Audio;
using BuyucuArena.Match;
using BuyucuArena.Progression;
using BuyucuArena.Player;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Tab skill tree screen (UIDocument SkillTree.uxml). Owns the Tab toggle (PlayerInputReader.TreeOpen):
    /// while open the player still moves but cannot aim or cast, and the cursor is free. Works while
    /// dead (the retained owned player object keeps the tree RPCs). Clicks only send
    /// RequestTake/RequestRelease; the screen repaints from the synchronised state (TreeChanged).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SkillTreeScreen : MonoBehaviour
    {
        public static event Action<SoundEvent> SoundFeedback;
        private SkillTreeState _soundState;
        private TreePreview _soundPreview;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSoundFeedback() => SoundFeedback = null;
        [SerializeField] private SpellCatalog catalog;

        private const float FindInterval = 0.5f;

        private SkillTreeView _view;
        private PlayerProgression _progression;
        private PlayerCaster _caster;
        private PlayerCombat _combat;
        private PlayerInputReader _input;
        private SpellLoadout _loadout;
        private float _nextFind;
        private bool _dirty = true;
        private SkillTreeViewModel _model;
        private (byte Node, byte Option)? _hovered;
        private int _shownLevel = -1;
        private byte _shownKit = 255;
        private bool _shownDead;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root?.Q<VisualElement>("tree-root") == null)
            {
                Debug.LogError("[SkillTreeScreen] tree-root not found in SkillTree.uxml.", this);
                return;
            }
            _view = new SkillTreeView(root);
            _view.Visible = false;
            _view.TakeRequested += OnTake;
            _view.ReleaseRequested += OnRelease;
            _view.HoverChanged += OnHover;
            _view.CloseRequested += Close;
        }

        private void OnDisable()
        {
            Unbind();
            if (_view != null)
            {
                _view.TakeRequested -= OnTake;
                _view.ReleaseRequested -= OnRelease;
                _view.HoverChanged -= OnHover;
                _view.CloseRequested -= Close;
            }
            PlayerInputReader.TreeOpen = false;
        }

        private void Close() => PlayerInputReader.TreeOpen = false;

        private void Update()
        {
            if (_view == null) return;
            var director = MatchDirector.Instance;
            bool playing = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Playing &&
                !director.LocalIsSpectator;
            if (!playing)
            {
                if (_progression != null) Unbind();
                PlayerInputReader.TreeOpen = false;
                _view.Visible = false;
                return;
            }

            // The owned object changes on respawn (and a dead one is kept until then): re-find when it goes away.
            if ((_progression == null || !_progression.IsSpawned) && Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + FindInterval;
                Bind(FindLocal());
            }
            if (_progression == null)
            {
                PlayerInputReader.TreeOpen = false;
                _view.Visible = false;
                return;
            }

            if (_input != null && _input.ConsumeToggleTreePressed())
                PlayerInputReader.TreeOpen = !PlayerInputReader.TreeOpen;
            bool open = PlayerInputReader.TreeOpen;
            if (open != _view.Visible)
            {
                _view.Visible = open;
                _hovered = null;
                _dirty = true;
            }
            if (!open) return;

            bool dead = _combat != null && _combat.Health.Value <= 0;
            if (_progression.Level.Value != _shownLevel || (_caster != null && _caster.Kit.Value != _shownKit) || dead != _shownDead) _dirty = true;
            if (_dirty) Refresh(dead);
        }

        /// <summary>Prefer the living owned player; fall back to the retained dead one.</summary>
        private static PlayerProgression FindLocal()
        {
            PlayerProgression fallback = null;
            foreach (var progression in FindObjectsByType<PlayerProgression>(FindObjectsSortMode.None))
            {
                if (!progression.IsOwner || !progression.IsSpawned) continue;
                var combat = progression.GetComponent<PlayerCombat>();
                if (combat == null || combat.IsTrainingDummy) continue;
                if (combat.Health.Value > 0) return progression;
                fallback = progression;
            }
            return fallback;
        }

        private void Bind(PlayerProgression progression)
        {
            if (progression == _progression) return;
            Unbind();
            if (progression == null) return;
            _progression = progression;
            _caster = progression.GetComponent<PlayerCaster>();
            _combat = progression.GetComponent<PlayerCombat>();
            _input = progression.GetComponent<PlayerInputReader>();
            _loadout = progression.GetComponent<SpellLoadout>();
            _progression.TreeChanged += MarkDirty;
            _soundState = _progression.TreeState;
            _soundPreview = TreePreview.None;
            _dirty = true;
        }

        private void Unbind()
        {
            if (_progression != null) _progression.TreeChanged -= MarkDirty;
            _progression = null;
            _caster = null;
            _combat = null;
            _input = null;
            _loadout = null;
            _model = null;
            _hovered = null;
            _soundPreview = TreePreview.None;
        }

        private void MarkDirty()
        {
            _dirty = true;
            if (_progression == null) return;
            var director = MatchDirector.Instance;
            UpdateSoundState(_progression.TreeState, director != null && director.Phase.Value == MatchPhase.Playing);
        }

        private void UpdateSoundState(SkillTreeState next, bool playing)
        {
            if (!playing) _soundPreview = TreePreview.None;
            if (next.Taken == _soundState.Taken && next.OptionBits == _soundState.OptionBits) return;
            // Only an acknowledged local request can produce feedback. Resets and unrelated syncs are silent.
            ulong nodeBit = 1UL << _soundPreview.Node;
            bool matches = _soundPreview.Valid && (next.Taken == (_soundPreview.Release
                ? _soundState.Taken & ~_soundPreview.Released
                : (_soundState.Taken & ~_soundPreview.Released) | nodeBit)) &&
                (_soundPreview.Release || ((next.OptionBits & nodeBit) != 0) == (_soundPreview.Option != 0));
            var preview = _soundPreview;
            _soundState = next;
            _soundPreview = TreePreview.None;
            if (!matches) return;
            SoundFeedback?.Invoke(preview.Release ? SoundEvent.SkillRelease : SoundEvent.SkillTake);
            if (preview.ChangedSlots != 0) SoundFeedback?.Invoke(SoundEvent.SkillLocked);
        }

        private void Refresh(bool dead)
        {
            _dirty = false;
            var tree = _progression.Tree;
            if (tree == null || _caster == null) return;
            _shownLevel = _progression.Level.Value;
            _shownKit = _caster.Kit.Value;
            _shownDead = dead;
            byte ultimate = 0;
            var kits = _loadout != null ? _loadout.Kits : null;
            if (kits != null && _shownKit < kits.Length && kits[_shownKit] != null) ultimate = kits[_shownKit].UltimateSpellId;
            _model = new SkillTreeViewModel(tree, catalog, _progression.TreeState, _shownLevel, ultimate, dead);
            Paint();
        }

        private void Paint()
        {
            if (_model == null) return;
            _view.Apply(_model, ClassPalette.NameOf(_shownKit), ClassPalette.ColorOf(_shownKit), _hovered, PreviewFor(_model, _hovered));
        }

        /// <summary>Hovering a taken card previews its release (right click); any other card previews taking it.</summary>
        public static TreePreview PreviewFor(SkillTreeViewModel model, (byte Node, byte Option)? hovered)
        {
            if (model == null || !hovered.HasValue) return TreePreview.None;
            var option = model.Option(hovered.Value.Node, hovered.Value.Option);
            if (option == null) return TreePreview.None;
            if (option.State == TreeOptionState.Taken) return model.Preview(option.Node, option.Option, true);
            return option.CanTake ? model.Preview(option.Node, option.Option, false) : TreePreview.None;
        }

        private void OnHover((byte Node, byte Option)? hovered)
        {
            _hovered = hovered;
            Paint();
        }

        private void OnTake(byte node, byte option)
        {
            var view = _model?.Option(node, option);
            if (view == null || !view.CanTake || _progression == null)
            {
                SoundFeedback?.Invoke(SoundEvent.SkillLocked);
                return;
            }
            _soundPreview = _model.Preview(node, option, false);
            _progression.RequestTake(node, option);
        }

        private void OnRelease(byte node, byte option)
        {
            var view = _model?.Option(node, option);
            if (view == null || view.State != TreeOptionState.Taken || _progression == null)
            {
                SoundFeedback?.Invoke(SoundEvent.SkillLocked);
                return;
            }
            _soundPreview = _model.Preview(node, option, true);
            _progression.RequestRelease(node);
        }
    }
}
