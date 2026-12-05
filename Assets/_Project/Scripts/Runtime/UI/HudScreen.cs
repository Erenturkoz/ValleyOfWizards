using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Match;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Match HUD (UIDocument Hud.uxml, layout A). Visible only while a match is Playing; the timer
    /// and kill feed stay up while spectating, the player panel only for a living local player.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudScreen : MonoBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        [SerializeField] private ProgressionSettings progression;

        private const float FindInterval = 0.5f;
        private const float ReactionSeconds = 1f;
        private const float MilestoneSeconds = 2f;
        private const int UltimateSlot = 3;
        private const int SlotViews = 4;
        private const float LowHealth = 0.3f;

        private static readonly StatusKind[] StatusBits =
        {
            StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned
        };
        private static readonly string[] FallbackNames = { "Yanıyor", "Islak", "Üşümüş", "Donmuş", "Sersem" };
        private static readonly string[] LevelNames = BuildLevelNames();

        private VisualElement _root;
        private Label _timer, _remaining, _reaction, _milestone, _death, _deathSub;
        private VisualElement _picks, _player, _hearts, _healthFill, _xpFill, _statuses;
        private Label _pickHeader, _pickLeft, _pickRight;
        private Label _level, _class, _protected, _healthText, _xpText;
        private readonly VisualElement[] _slot = new VisualElement[SlotViews];
        private readonly VisualElement[] _slotCooldown = new VisualElement[SlotViews];
        private readonly Label[] _slotKey = new Label[SlotViews];
        private readonly Label[] _slotName = new Label[SlotViews];
        private readonly Label[] _slotTime = new Label[SlotViews];

        private PlayerCombat _combat;
        private PlayerCaster _caster;
        private PlayerStatus _status;
        private PlayerProgression _progression;
        private SpellLoadout _loadout;
        private float _nextFind;

        private bool _shownVisible;
        private bool _dead;
        private bool _eliminated;
        private float _respawnEndsAt;
        private int _shownRespawn = -1;
        private int _deathStocks;

        private int _shownSeconds = -1;
        private int _shownRemaining = -1;
        private int _shownHealth = -1, _shownMax = -1;
        private int _shownStocks = -1, _shownTotal = -1;
        private int _shownLevel = -1, _shownPower = -1;
        private int _shownXp = -1;
        private int _shownKit = -1;
        private bool _shownProtected;
        private bool _shownLow;
        private StatusKind _shownStatus = (StatusKind)255;
        private int _shownPickKey = -1;
        private int _shownPickCursor = -1;
        private string _pickHeaderText = string.Empty;
        private string _pickHeaderUnlocked = string.Empty;

        private int _shownSlotCount = -1;
        private string _shownSlotKit;
        private int _shownSlotPicks = -1;
        private int _shownSlotLevel = -1;
        private bool _shownUltimateOpen;
        private readonly string[] _slotNames = new string[SlotViews];
        private readonly int[] _cooldownTenths = new int[SlotViews];
        private readonly float[] _cooldownTotal = new float[SlotViews];
        private readonly float[] _cooldownLast = new float[SlotViews];

        private int _lastLevel;
        private string _milestoneText = string.Empty;
        private float _milestoneEndsAt;
        private string _reactionText = string.Empty;
        private float _reactionEndsAt;

        private static string[] BuildLevelNames()
        {
            var names = new string[ProgressionRules.MaxLevel + 1];
            for (int i = 1; i < names.Length; i++)
                names[i] = "Level " + i + "!";
            return names;
        }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement?.Q<VisualElement>("hud-root");
            if (_root == null)
            {
                Debug.LogError("[HudScreen] hud-root not found in Hud.uxml.", this);
                return;
            }
            _timer = _root.Q<Label>("hud-timer");
            _remaining = _root.Q<Label>("hud-remaining");
            _reaction = _root.Q<Label>("hud-reaction");
            _milestone = _root.Q<Label>("hud-milestone");
            _death = _root.Q<Label>("hud-death");
            _deathSub = _root.Q<Label>("hud-death-sub");
            _picks = _root.Q<VisualElement>("hud-picks");
            _pickHeader = _root.Q<Label>("hud-pick-header");
            _pickLeft = _root.Q<Label>("hud-pick-left");
            _pickRight = _root.Q<Label>("hud-pick-right");
            _player = _root.Q<VisualElement>("hud-player");
            _statuses = _root.Q<VisualElement>("hud-statuses");
            _hearts = _root.Q<VisualElement>("hud-hearts");
            _healthFill = _root.Q<VisualElement>("hud-health-fill");
            _xpFill = _root.Q<VisualElement>("hud-xp-fill");
            _level = _root.Q<Label>("hud-level");
            _class = _root.Q<Label>("hud-class");
            _protected = _root.Q<Label>("hud-protected");
            _healthText = _root.Q<Label>("hud-health-text");
            _xpText = _root.Q<Label>("hud-xp-text");
            for (int i = 0; i < SlotViews; i++)
            {
                _slot[i] = _root.Q<VisualElement>("hud-slot-" + i);
                _slotCooldown[i] = _root.Q<VisualElement>("hud-slot-" + i + "-cd");
                _slotKey[i] = _root.Q<Label>("hud-slot-" + i + "-key");
                _slotName[i] = _root.Q<Label>("hud-slot-" + i + "-name");
                _slotTime[i] = _root.Q<Label>("hud-slot-" + i + "-time");
            }

            _shownVisible = true;
            SetVisible(false);
            ResetLocalState();
            MatchEvents.OnLocalDied += HandleDied;
            MatchEvents.OnLocalEliminated += HandleEliminated;
            ReactionEvents.OnReaction += HandleReaction;
        }

        private void OnDisable()
        {
            MatchEvents.OnLocalDied -= HandleDied;
            MatchEvents.OnLocalEliminated -= HandleEliminated;
            ReactionEvents.OnReaction -= HandleReaction;
        }

        private void SetVisible(bool visible)
        {
            if (_root == null || visible == _shownVisible) return;
            _shownVisible = visible;
            _root.EnableInClassList("hidden", !visible);
        }

        private void ResetLocalState()
        {
            _dead = false;
            _eliminated = false;
            _combat = null;
            _caster = null;
            _status = null;
            _progression = null;
            _loadout = null;
            _lastLevel = 0;
            _milestoneEndsAt = 0f;
            _reactionEndsAt = 0f;
            InvalidateCaches();
        }

        private void InvalidateCaches()
        {
            _shownSeconds = _shownRemaining = _shownHealth = _shownMax = -1;
            _shownStocks = _shownTotal = _shownLevel = _shownPower = _shownXp = _shownKit = -1;
            _shownPickKey = -1;
            _shownPickCursor = -1;
            _shownSlotCount = -1;
            _shownStatus = (StatusKind)255;
            _shownRespawn = -1;
        }

        private void HandleReaction(byte reactionId, Vector3 point, int triggerer, int target)
        {
            if (_combat == null) return;
            int me = _combat.OwnerId;
            if (triggerer != me && target != me) return;
            if (catalog == null || !catalog.TryGetReaction(reactionId, out ReactionDefinition def)) return;
            _reactionText = def.DisplayName + "!";
            _reactionEndsAt = Time.unscaledTime + ReactionSeconds;
        }

        private void HandleDied(float respawnSeconds, int remainingStocks)
        {
            _dead = true;
            _respawnEndsAt = Time.unscaledTime + respawnSeconds;
            _deathStocks = remainingStocks;
            _shownRespawn = -1;
        }

        private void HandleEliminated() => _eliminated = true;

        private void Update()
        {
            if (_root == null) return;
            var director = MatchDirector.Instance;
            bool playing = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Playing;
            if (!playing)
            {
                SetVisible(false);
                if (director == null || director.Phase.Value != MatchPhase.Results)
                    ResetLocalState();
                return;
            }
            SetVisible(true);

            UpdateTop(director);
            UpdateAnnouncements();

            if (_combat == null && !director.LocalIsSpectator && Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + FindInterval;
                FindLocalPlayer();
            }
            TrackLevelUp();
            if (_dead && _combat != null && _combat.Health.Value > 0 && Time.unscaledTime > _respawnEndsAt)
                _dead = false;

            UpdateDeath();
            bool showPlayer = _combat != null && !_dead && !_eliminated && !director.LocalIsSpectator;
            _player.EnableInClassList("hidden", !showPlayer);
            _statuses.EnableInClassList("hidden", !showPlayer);
            if (showPlayer)
            {
                UpdateStatus(director);
                UpdateLevel();
                UpdateSlots();
                UpdateStatusBadges();
            }
            UpdatePicks(showPlayer);
        }

        private void UpdateTop(MatchDirector director)
        {
            int seconds = Mathf.CeilToInt(director.SecondsRemaining);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _timer.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            }
            int left = director.PlayersWithStocks;
            if (left != _shownRemaining)
            {
                _shownRemaining = left;
                _remaining.text = "Kalan: " + left + " oyuncu";
            }
        }

        private void UpdateAnnouncements()
        {
            float now = Time.unscaledTime;
            SetText(_reaction, _reactionText, now < _reactionEndsAt);
            SetText(_milestone, _milestoneText, now < _milestoneEndsAt);
        }

        private static void SetText(Label label, string text, bool visible)
        {
            label.EnableInClassList("hidden", !visible);
            if (visible && label.text != text) label.text = text;
        }

        private void UpdateDeath()
        {
            if (_eliminated)
            {
                _death.EnableInClassList("hidden", false);
                if (_death.text != "Elendin — izliyorsun") _death.text = "Elendin — izliyorsun";
                _deathSub.EnableInClassList("hidden", true);
                return;
            }
            if (!_dead)
            {
                _death.EnableInClassList("hidden", true);
                _deathSub.EnableInClassList("hidden", true);
                return;
            }
            int secs = Mathf.Max(0, Mathf.CeilToInt(_respawnEndsAt - Time.unscaledTime));
            if (secs != _shownRespawn)
            {
                _shownRespawn = secs;
                _death.text = secs + " sn sonra doğacaksın";
                _deathSub.text = "Hak: " + _deathStocks;
            }
            _death.EnableInClassList("hidden", false);
            _deathSub.EnableInClassList("hidden", false);
        }

        private void FindLocalPlayer()
        {
            PlayerCombat[] all = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].IsOwner || all[i].IsTrainingDummy) continue;
                _combat = all[i];
                _progression = all[i].GetComponent<PlayerProgression>();
                _loadout = all[i].GetComponent<SpellLoadout>();
                _caster = all[i].GetComponent<PlayerCaster>();
                _status = all[i].GetComponent<PlayerStatus>();
                _lastLevel = _progression != null ? _progression.Level.Value : 0;
                InvalidateCaches();
                _dead = false;
                return;
            }
        }

        private void TrackLevelUp()
        {
            if (_combat == null || _progression == null) return;
            int level = _progression.Level.Value;
            if (_lastLevel > 0 && level > _lastLevel)
            {
                // Several levels can arrive at once; announce the highest milestone crossed.
                _milestoneText = Crossed(_lastLevel, level, 10) ? "Son büyü hazır: R"
                    : Crossed(_lastLevel, level, 8) ? "Tempo arttı!"
                    : Crossed(_lastLevel, level, 3) ? "Hasar açıldı!"
                    : LevelNames[Mathf.Clamp(level, 1, ProgressionRules.MaxLevel)];
                _milestoneEndsAt = Time.unscaledTime + MilestoneSeconds;
            }
            _lastLevel = level;
        }

        private static bool Crossed(int from, int to, int milestone) => from < milestone && to >= milestone;

        private void UpdateStatus(MatchDirector director)
        {
            int max = _combat.MaxHealth.Value > 0 ? _combat.MaxHealth.Value : 150;
            int health = _combat.Health.Value;
            if (health != _shownHealth || max != _shownMax)
            {
                _shownHealth = health;
                _shownMax = max;
                _healthText.text = health + " / " + max;
                float fill = Mathf.Clamp01(health / (float)max);
                _healthFill.style.width = new Length(fill * 100f, LengthUnit.Percent);
                bool low = fill < LowHealth;
                if (low != _shownLow)
                {
                    _shownLow = low;
                    _healthFill.EnableInClassList("bar__fill--low", low);
                    _healthFill.EnableInClassList("bar__fill--health", !low);
                }
            }

            int stocks = _combat.Stocks.Value;
            int total = Mathf.Max(director.Stocks.Value, stocks);
            if (stocks != _shownStocks || total != _shownTotal)
            {
                _shownStocks = stocks;
                _shownTotal = total;
                _hearts.Clear();
                for (int i = 0; i < total; i++)
                {
                    var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                    heart.AddToClassList("hud-heart");
                    if (i >= stocks) heart.AddToClassList("hud-heart--empty");
                    _hearts.Add(heart);
                }
            }

            bool isProtected = _combat.IsProtected.Value;
            if (isProtected != _shownProtected)
            {
                _shownProtected = isProtected;
                _protected.EnableInClassList("hidden", !isProtected);
            }

            if (_caster != null && _caster.Kit.Value != _shownKit)
            {
                byte kit = _caster.Kit.Value;
                _shownKit = kit;
                _class.text = ClassPalette.NameOf(kit);
                _class.style.color = ClassPalette.ColorOf(kit);
            }
        }

        private void UpdateLevel()
        {
            if (_progression == null) return;
            int level = _progression.Level.Value;
            int power = _progression.PowerLevel.Value;
            int xp = _progression.Xp.Value;
            if (level != _shownLevel || power != _shownPower)
            {
                _shownLevel = level;
                _shownPower = power;
                _level.text = power > level ? "Lv " + level + " (güç " + power + ")" : "Lv " + level;
                _shownXp = -1;
            }
            if (xp == _shownXp) return;
            _shownXp = xp;
            float fill = 1f;
            if (level >= ProgressionRules.MaxLevel || progression == null)
            {
                _xpText.text = "MAKS";
            }
            else
            {
                int from = progression.XpToReach[level - 1];
                int to = progression.XpToReach[level];
                fill = Mathf.Clamp01((xp - from) / (float)Mathf.Max(1, to - from));
                _xpText.text = xp + "/" + to;
            }
            _xpFill.style.width = new Length(fill * 100f, LengthUnit.Percent);
        }

        private void UpdateSlots()
        {
            if (_caster == null) return;
            int slotCount = Mathf.Min(_caster.SlotCount, SlotViews);
            bool ultimateOpen = _caster.SlotCount > UltimateSlot && _caster.SlotUnlocked(UltimateSlot);
            // Picks can fill an empty slot (e.g. Q), so the synced pick bits are part of the key.
            int picks = _progression != null ? _progression.PicksOf(_caster.Kit.Value) : 0;
            int level = _progression != null ? _progression.Level.Value : 0;
            if (level != _shownSlotLevel || slotCount != _shownSlotCount || _caster.KitName != _shownSlotKit || ultimateOpen != _shownUltimateOpen ||
                picks != _shownSlotPicks)
            {
                _shownSlotLevel = level;
                _shownSlotPicks = picks;
                _shownUltimateOpen = ultimateOpen;
                _shownSlotCount = slotCount;
                _shownSlotKit = _caster.KitName;
                for (int i = 0; i < SlotViews; i++)
                {
                    _slotNames[i] = i < slotCount ? _caster.SlotName(i) : string.Empty;
                    _cooldownTenths[i] = -1;
                    _cooldownTotal[i] = 0f;
                    _cooldownLast[i] = 0f;
                    bool ultimateLocked = i == UltimateSlot && !ultimateOpen;
                    int unlockLevel = ultimateLocked ? (progression != null ? progression.UltimateLevel : ProgressionRules.MaxLevel)
                        : SlotUnlock.NotFound;
                    if (!ultimateLocked && i < UltimateSlot && string.IsNullOrEmpty(_slotNames[i]) &&
                        progression != null && _loadout != null && _loadout.Kits != null && _caster.Kit.Value < _loadout.Kits.Length)
                    {
                        int pickUnlock = SlotUnlock.LevelForSlot(_loadout.Kits[_caster.Kit.Value], i, progression.PickLevels);
                        if (pickUnlock > level) unlockLevel = pickUnlock;
                    }
                    bool locked = unlockLevel != SlotUnlock.NotFound;
                    _slot[i].EnableInClassList("hud-slot--locked", locked);
                    _slotName[i].text = locked
                        ? "Lv " + unlockLevel
                        : string.IsNullOrEmpty(_slotNames[i]) ? "—" : _slotNames[i];
                }
            }

            for (int i = 0; i < slotCount; i++)
            {
                bool locked = i == UltimateSlot && !ultimateOpen;
                float remaining = locked ? 0f : _caster.CooldownRemaining(i);
                if (remaining > _cooldownLast[i] + 0.01f) _cooldownTotal[i] = remaining;
                _cooldownLast[i] = remaining;
                int tenths = Mathf.CeilToInt(remaining * 10f);
                if (tenths == _cooldownTenths[i]) continue;
                _cooldownTenths[i] = tenths;
                _slotTime[i].text = tenths > 0 ? (tenths / 10) + "." + (tenths % 10) : string.Empty;
                float fill = tenths > 0 && _cooldownTotal[i] > 0f ? Mathf.Clamp01(remaining / _cooldownTotal[i]) : 0f;
                _slotCooldown[i].style.height = new Length(fill * 100f, LengthUnit.Percent);
            }
        }

        private void UpdateStatusBadges()
        {
            StatusKind active = _status != null ? _status.Active.Value : StatusKind.None;
            if (active == _shownStatus) return;
            _shownStatus = active;
            _statuses.Clear();
            for (int i = 0; i < StatusBits.Length; i++)
            {
                if ((active & StatusBits[i]) == 0) continue;
                string text = FallbackNames[i];
                Color tint = Color.white;
                if (catalog != null && catalog.TryGetStatus(StatusBits[i], out StatusDefinition def))
                {
                    text = def.DisplayName;
                    tint = def.Tint;
                    tint.a = 1f;
                    tint = Color.Lerp(tint, Color.white, 0.35f);
                }
                var label = new Label(text) { enableRichText = false, pickingMode = PickingMode.Ignore };
                label.AddToClassList("hud-status");
                label.style.color = tint;
                _statuses.Add(label);
            }
        }

        private void UpdatePicks(bool showPlayer)
        {
            bool open = showPlayer && _progression != null && _caster != null && _loadout != null && _loadout.Kits != null &&
                _caster.Kit.Value < _loadout.Kits.Length && _progression.PendingPicks(_caster.Kit.Value) > 0;
            _picks.EnableInClassList("hidden", !open);
            if (!open) return;

            int kit = _caster.Kit.Value;
            int pickIndex = PickBook.DecodeCount(_progression.PicksOf(kit));
            int key = kit * 100 + pickIndex;
            if (key != _shownPickKey)
            {
                _shownPickKey = key;
                SpellKit def = _loadout.Kits[kit];
                int pickLevel = progression != null && pickIndex < progression.PickLevels.Length
                    ? progression.PickLevels[pickIndex] : _progression.Level.Value;
                _pickHeaderText = "Seçim (Lv " + pickLevel + ")";
                _pickHeaderUnlocked = _pickHeaderText + "  (seçmek için oyuna tıkla)";
                _pickLeft.text = CardText("Z", def, pickIndex, 0);
                _pickRight.text = CardText("X", def, pickIndex, 1);
                _shownPickCursor = -1;
            }
            // Z/X are ignored while the cursor is free (PlayerCaster), so say so.
            bool locked = UnityEngine.Cursor.lockState == CursorLockMode.Locked;
            bool showHint = !locked && !PauseMenu.IsOpen;
            int cursor = showHint ? 1 : 0;
            if (cursor != _shownPickCursor)
            {
                _shownPickCursor = cursor;
                _pickHeader.text = showHint ? _pickHeaderUnlocked : _pickHeaderText;
            }
        }

        private static string CardText(string key, SpellKit def, int pickIndex, int option)
        {
            if (def != null && def.TryGetPickOption(pickIndex, option, out SpellModifier m))
                return "[" + key + "] " + m.DisplayName + " — " + m.Description;
            return "[" + key + "] —";
        }
    }
}
