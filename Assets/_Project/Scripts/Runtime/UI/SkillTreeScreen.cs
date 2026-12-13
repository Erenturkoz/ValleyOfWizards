using System;
using System.Collections.Generic;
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
    /// K skill tree screen (UIDocument SkillTree.uxml). Owns the K toggle (PlayerInputReader.TreeOpen):
    /// while open the player still moves but cannot aim or cast, and the cursor is free. Works while
    /// dead (the retained owned player object keeps the tree RPCs). Clicks only send
    /// RequestTake/RequestRelease/RequestSpell; the screen repaints from the synchronised state (TreeChanged).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SkillTreeScreen : MonoBehaviour
    {
        public static event Action<SoundEvent> SoundFeedback;
        private SkillTreeState _soundState;
        private TreePreview _soundPreview;
        /// <summary>Clicks made before the server answered the previous one; each is acknowledged in turn.</summary>
        private readonly Queue<TreePreview> _queuedPreviews = new();
        private const int MaxQueuedPreviews = 4;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSoundFeedback() => SoundFeedback = null;
        [SerializeField] private SpellCatalog catalog;

        private const float FindInterval = 0.5f;
        private const float NoticeSeconds = 2.6f;

        private SkillTreeView _view;
        private PlayerProgression _progression;
        private PlayerCaster _caster;
        private PlayerCombat _combat;
        private PlayerInputReader _input;
        private SpellLoadout _loadout;
        private float _nextFind;
        private bool _dirty = true;
        private SkillTreeViewModel _model;
        private SkillTreeAssetContent _content;
        private Func<byte, SpellDefinition> _lookup;
        private int _hovered = -1;
        private TreeHoverInfo _hoverInfo;
        private float _noticeEndsAt;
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
            _lookup = LookupSpell;
            _view = new SkillTreeView(root);
            _view.Visible = false;
            _view.TakeRequested += OnTake;
            _view.ReleaseRequested += OnRelease;
            _view.ChooseSpellRequested += OnChooseSpell;
            _view.HoverChanged += OnHover;
            _view.CloseRequested += Close;
            GameSettings.Changed += UpdateReserve;
            UpdateReserve();
        }

        private void OnDisable()
        {
            Unbind();
            GameSettings.Changed -= UpdateReserve;
            if (_view != null)
            {
                _view.TakeRequested -= OnTake;
                _view.ReleaseRequested -= OnRelease;
                _view.ChooseSpellRequested -= OnChooseSpell;
                _view.HoverChanged -= OnHover;
                _view.CloseRequested -= Close;
            }
            PlayerInputReader.TreeOpen = false;
        }

        private void Close() => PlayerInputReader.TreeOpen = false;

        /// <summary>The tree area ends above the HUD spell bar, whatever size the player chose for the HUD.</summary>
        private void UpdateReserve() => _view?.SetBottomReserve(HudScaleRules.BottomReserve(GameSettings.HudScale));

        private SpellDefinition LookupSpell(byte id) => catalog != null && catalog.TryGet(id, out var spell) ? spell : null;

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
                _hovered = -1;
                _hoverInfo = null;
                _dirty = true;
                if (open) UpdateReserve();
            }
            if (!open) return;

            if (_noticeEndsAt > 0f && Time.unscaledTime >= _noticeEndsAt)
            {
                _noticeEndsAt = 0f;
                _view.ShowNotice(null);
            }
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
            _queuedPreviews.Clear();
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
            _content = null;
            _hovered = -1;
            _hoverInfo = null;
            _soundPreview = TreePreview.None;
            _queuedPreviews.Clear();
        }

        private void Pend(TreePreview preview)
        {
            if (!_soundPreview.Valid) _soundPreview = preview;
            else if (_queuedPreviews.Count < MaxQueuedPreviews) _queuedPreviews.Enqueue(preview);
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
            if (!playing)
            {
                _soundPreview = TreePreview.None;
                _queuedPreviews.Clear();
            }
            if (next.Taken == _soundState.Taken && next.OptionBits == _soundState.OptionBits) return;
            // Only an acknowledged local request can produce feedback. Resets and unrelated syncs are silent.
            var preview = _soundPreview;
            bool matches = Acknowledges(preview, _soundState, next);
            _soundState = next;
            _soundPreview = TreePreview.None;
            if (!matches)
            {
                _queuedPreviews.Clear();
                return;
            }
            if (_queuedPreviews.Count > 0) _soundPreview = _queuedPreviews.Dequeue();
            SoundFeedback?.Invoke(preview.Release ? SoundEvent.SkillRelease : SoundEvent.SkillTake);
            if (preview.ChangedSlots != 0) SoundFeedback?.Invoke(SoundEvent.SkillLocked);
        }

        /// <summary>True when the server's new state is exactly the result the local click predicted.</summary>
        public static bool Acknowledges(TreePreview preview, SkillTreeState before, SkillTreeState after)
        {
            if (!preview.Valid || preview.Node >= SkillTreeTopology.NodeCount) return false;
            ulong bit = 1UL << preview.Node;
            bool optionSet = (after.OptionBits & bit) != 0;
            if (preview.Spell) return after.Taken == before.Taken && optionSet == (preview.Option != 0);
            ulong expected = preview.Release ? before.Taken & ~preview.Released : before.Taken | bit;
            if (after.Taken != expected) return false;
            return preview.Option == 0 || optionSet;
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
            if (_content == null || _content.Tree != tree) _content = new SkillTreeAssetContent(tree);
            _model = new SkillTreeViewModel(_content, _lookup, _progression.TreeState, _shownLevel, ultimate, dead);
            _view.Apply(_model, ClassPalette.NameOf(_shownKit), ClassPalette.ColorOf(_shownKit));
            _hoverInfo = _hovered >= 0 ? _model.Hover((byte)_hovered) : null;
            _view.SetHover(_hovered, _hoverInfo);
        }

        private void OnHover(int node)
        {
            _hovered = node;
            _hoverInfo = node >= 0 && _model != null ? _model.Hover((byte)node) : null;
            _view.SetHover(_hoverInfo != null ? node : -1, _hoverInfo);
        }

        private void Notice(string text)
        {
            _view.ShowNotice(text);
            _noticeEndsAt = Time.unscaledTime + NoticeSeconds;
        }

        private void OnTake(byte node)
        {
            if (_model == null || _progression == null || !_model.CanTake(node))
            {
                SoundFeedback?.Invoke(SoundEvent.SkillLocked);
                var info = _model?.Hover(node);
                if (info != null) Notice(info.Action);
                return;
            }
            Pend(_model.PreviewNode(node, false));
            _progression.RequestTake(node);
        }

        private void OnRelease(byte node)
        {
            if (_model == null || _progression == null || !_model.CanRelease(node))
            {
                SoundFeedback?.Invoke(SoundEvent.SkillLocked);
                var view = _model?.Node(node);
                if (view == null) return;
                Notice(view.State == TreeNodeState.Taken ? SkillTreeViewModel.ReleaseRefusal : "Bu düğüm alınmamış.");
                return;
            }
            Pend(_model.PreviewNode(node, true));
            _progression.RequestRelease(node);
        }

        private void OnChooseSpell(int slot, byte option)
        {
            var choice = _model?.ChoiceFor(slot);
            if (choice == null || _progression == null) return;
            if (choice.Locked)
            {
                SoundFeedback?.Invoke(SoundEvent.SkillLocked);
                Notice(choice.Key + " slotu " + choice.LockLabel + ".");
                return;
            }
            var preview = _model.PreviewSpell(slot, option);
            if (!preview.Valid) return;
            Pend(preview);
            _progression.RequestSpell((byte)slot, option);
        }
    }
}
