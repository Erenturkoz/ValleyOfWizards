using BuyucuArena.Audio;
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
    /// Match HUD (UIDocument Hud.uxml, Plan 7 layout). Visible only while a match is Playing; the timer
    /// and kill feed stay up while spectating, the player panel only for a living local player.
    /// Six spell slots (HudSlotView/HudSlotViewModel), level badge + XP, and the pulsing
    /// "K · N yetenek puanı" badge while skill points are unspent, match info (time, rank, kills) top left
    /// and the key hints. The K tree screen is SkillTreeScreen; the Tab table is ScoreboardView.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudScreen : MonoBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        [SerializeField] private ProgressionSettings progression;

        private const float FindInterval = 0.5f;
        private const float ReactionSeconds = 1f;
        private const float MilestoneSeconds = 2f;
        private const float PulseSeconds = 0.55f;
        private const float LowHealth = 0.3f;

        private static readonly StatusKind[] StatusBits =
        {
            StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned
        };
        private static readonly string[] FallbackNames = { "Yanıyor", "Islak", "Üşümüş", "Donmuş", "Sersem" };
        private static readonly string[] LevelNames = BuildLevelNames();

        private VisualElement _root;
        private Label _timer, _remaining, _reaction, _milestone, _death, _deathSub;
        private VisualElement _player, _hearts, _healthFill, _healthLag, _xpFill, _statuses;
        private Label _rank, _kills;
        private int _shownRank = -1, _shownRankTotal = -1;
        private int _scoreSignature = int.MinValue;
        private int _shownKills = -1;
        private Label _level, _class, _protected, _healthText, _xpText, _power, _pointsText;
        private VisualElement _points;
        private HudSlotView[] _slots;
        private DashIndicatorView _dash;
        private NetworkPlayerMotor _motor;
        private VisualElement _energyBar, _energyFill;
        private Label _energyText;
        private int _shownEnergy = -1, _shownEnergyMax = -1;
        private float _energyFlashEndsAt, _nextNoEnergySound;
        private bool _energyFlashing;
        private const float EnergyFlashSeconds = 0.25f;
        private const float NoEnergySoundGap = 0.2f;
        private readonly float[] _cooldownTotal = new float[SpellSlots.Count];
        private readonly float[] _cooldownLast = new float[SpellSlots.Count];
        private int _shownPoints = -1;
        private bool _pulse;
        private float _nextPulse;

        private PlayerCombat _combat;
        private PlayerCaster _caster;
        private PlayerStatus _status;
        private PlayerProgression _progression;
        private SpellLoadout _loadout;
        private float _nextFind;

        private bool _shownVisible;
        private float _shownScale = -1f;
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
            _player = _root.Q<VisualElement>("hud-player");
            _statuses = _root.Q<VisualElement>("hud-statuses");
            _hearts = _root.Q<VisualElement>("hud-hearts");
            _healthFill = _root.Q<VisualElement>("hud-health-fill");
            _healthLag = _root.Q<VisualElement>("hud-health-lag");
            _rank = _root.Q<Label>("hud-rank");
            _kills = _root.Q<Label>("hud-kills");
            _xpFill = _root.Q<VisualElement>("hud-xp-fill");
            _level = _root.Q<Label>("hud-level");
            _class = _root.Q<Label>("hud-class");
            _protected = _root.Q<Label>("hud-protected");
            _healthText = _root.Q<Label>("hud-health-text");
            _xpText = _root.Q<Label>("hud-xp-text");
            _power = _root.Q<Label>("hud-power");
            _points = _root.Q<VisualElement>("hud-points");
            _pointsText = _root.Q<Label>("hud-points-text");
            _energyBar = _root.Q<VisualElement>("hud-energy-bar");
            _energyFill = _root.Q<VisualElement>("hud-energy-fill");
            _energyText = _root.Q<Label>("hud-energy-text");
            _slots = HudSlotView.CreateRow(_root.Q<VisualElement>("hud-slots"));
            var dashHost = _root.Q<VisualElement>("hud-dash");
            _dash = dashHost != null ? new DashIndicatorView(dashHost) : null;

            _shownVisible = true;
            SetVisible(false);
            ResetLocalState();
            _shownScale = -1f;
            ApplyScaleSetting();
            GameSettings.Changed += ApplyScaleSetting;
            MatchEvents.OnLocalDied += HandleDied;
            MatchEvents.OnLocalEliminated += HandleEliminated;
            ReactionEvents.OnReaction += HandleReaction;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= ApplyScaleSetting;
            BindCaster(null);
            MatchEvents.OnLocalDied -= HandleDied;
            MatchEvents.OnLocalEliminated -= HandleEliminated;
            ReactionEvents.OnReaction -= HandleReaction;
        }

        private void ApplyScaleSetting()
        {
            if (_root == null) return;
            float scale = HudScaleRules.Normalize(GameSettings.HudScale);
            if (Mathf.Approximately(scale, _shownScale)) return;
            _shownScale = scale;
            ApplyScale(_root, scale);
        }

        /// <summary>
        /// Scales the match box, kill feed, key hints and bottom block, each around its own screen anchor so it
        /// stays in its corner. Centre messages, scoreboard and menus are left alone. Shared with MenuCapture.
        /// </summary>
        public static void ApplyScale(VisualElement hudRoot, float scale)
        {
            if (hudRoot == null) return;
            ScaleBlock(hudRoot.Q("hud-top"), scale, 0f, 0f);
            ScaleBlock(hudRoot.Q("hud-killfeed"), scale, 100f, 0f);
            ScaleBlock(hudRoot.Q("hud-hints"), scale, 100f, 100f);
            ScaleBlock(hudRoot.Q("hud-bottom"), scale, 50f, 100f);
        }

        private static void ScaleBlock(VisualElement block, float scale, float originXPercent, float originYPercent)
        {
            if (block == null) return;
            block.style.transformOrigin = new TransformOrigin(Length.Percent(originXPercent), Length.Percent(originYPercent));
            block.style.scale = new Scale(new Vector3(scale, scale, 1f));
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
            BindCaster(null);
            _status = null;
            _progression = null;
            _loadout = null;
            _motor = null;
            _lastLevel = 0;
            _milestoneEndsAt = 0f;
            _reactionEndsAt = 0f;
            InvalidateCaches();
        }

        private void InvalidateCaches()
        {
            _shownSeconds = _shownRemaining = _shownHealth = _shownMax = -1;
            _shownEnergy = _shownEnergyMax = -1;
            _shownRank = _shownRankTotal = -1;
            _scoreSignature = int.MinValue;
            _shownKills = -1;
            _shownStocks = _shownTotal = _shownLevel = _shownPower = _shownXp = _shownKit = -1;
            _shownPoints = -1;
            for (int i = 0; i < _cooldownTotal.Length; i++) _cooldownTotal[i] = _cooldownLast[i] = 0f;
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
                UpdateEnergy();
                UpdateLevel();
                UpdateSlots();
                UpdateDash();
                UpdateStatusBadges();
            }
            UpdatePoints(showPlayer);
            _root.EnableInClassList("hud--tree-open", PlayerInputReader.TreeOpen);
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
            UpdateMatchScore(director);
        }

        private void UpdateMatchScore(MatchDirector director)
        {
            if (!director.IsClientStarted) return;
            int me = director.LocalClientId;
            var scores = director.Scores;
            int signature = ScoreboardRules.Signature(scores);
            if (signature != _scoreSignature)
            {
                _scoreSignature = signature;
                int rank = ScoreboardRules.RankOfClient(scores, me);
                if (rank != _shownRank || scores.Count != _shownRankTotal)
                {
                    _shownRank = rank;
                    _shownRankTotal = scores.Count;
                    _rank.text = ScoreboardRules.RankLabel(rank, scores.Count);
                }
            }
            int kills = ScoreboardRules.KillsOf(scores, me);
            if (kills != _shownKills)
            {
                _shownKills = kills;
                _kills.text = kills.ToString();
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
                _motor = all[i].GetComponent<NetworkPlayerMotor>();
                BindCaster(all[i].GetComponent<PlayerCaster>());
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
                _milestoneText = Crossed(_lastLevel, level, ProgressionRules.UltimateLevel) ? "Son büyü hazır: R"
                    : Crossed(_lastLevel, level, SpellSlots.UnlockLevel(4)) ? "F slotu açıldı: büyünü seç (K)"
                    : Crossed(_lastLevel, level, SpellSlots.UnlockLevel(3)) ? "E slotu açıldı: büyünü seç (K)"
                    : Crossed(_lastLevel, level, SpellSlots.UnlockLevel(2)) ? "Q slotu açıldı: büyünü seç (K)"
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
                _healthLag.style.width = new Length(fill * 100f, LengthUnit.Percent);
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

        private void BindCaster(PlayerCaster caster)
        {
            if (_caster == caster) return;
            if (_caster != null) _caster.CastRefusedNoEnergy -= HandleNoEnergy;
            _caster = caster;
            if (_caster != null) _caster.CastRefusedNoEnergy += HandleNoEnergy;
        }

        private void HandleNoEnergy(int slot)
        {
            _energyFlashEndsAt = Time.unscaledTime + EnergyFlashSeconds;
            if (Time.unscaledTime < _nextNoEnergySound) return;
            _nextNoEnergySound = Time.unscaledTime + NoEnergySoundGap;
            SoundPlayer.Play(SoundEvent.NoEnergy);
        }

        private void UpdateEnergy()
        {
            if (_caster == null || _energyBar == null) return;
            float max = _caster.MaxEnergy;
            int whole = EnergyBarModel.Whole(_caster.Energy, max);
            int cap = Mathf.FloorToInt(max);
            if (whole != _shownEnergy || cap != _shownEnergyMax)
            {
                _shownEnergy = whole;
                _shownEnergyMax = cap;
                _energyFill.style.width = new Length(EnergyBarModel.Fraction(whole, max) * 100f, LengthUnit.Percent);
                _energyText.text = EnergyBarModel.Label(whole, max);
            }
            bool flashing = Time.unscaledTime < _energyFlashEndsAt;
            if (flashing == _energyFlashing) return;
            _energyFlashing = flashing;
            _energyBar.EnableInClassList("hud-energy--flash", flashing);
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
                _level.text = level.ToString();
                _power.EnableInClassList("hidden", power <= level);
                _power.text = "güç " + power;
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
            if (_caster == null || _slots == null) return;
            int level = _progression != null ? _progression.Level.Value : 1;
            for (int i = 0; i < _slots.Length; i++)
            {
                float remaining = i < _caster.SlotCount ? _caster.CooldownRemaining(i) : 0f;
                // The sweep's 100% is the largest remaining time seen since this cooldown started
                // (cast cooldowns and the 5 s tree-change lock alike).
                if (remaining > _cooldownLast[i] + 0.01f) _cooldownTotal[i] = remaining;
                _cooldownLast[i] = remaining;
                var spell = i < _caster.SlotCount ? _caster.SpellIn(i) : null;
                _slots[i].Apply(HudSlotViewModel.Create(i, level, spell, remaining, _cooldownTotal[i], _caster.CanAfford(i)));
            }
        }

        private void UpdateDash()
        {
            if (_dash == null || _motor == null) return;
            var model = DashIndicatorModel.Create(_motor.DashCharges, _motor.MaxDashCharges,
                _motor.DashRechargeFraction, _motor.DashRechargeSeconds);
            _dash.Apply(model, _caster != null ? _caster.Kit.Value : (byte)0);
        }

        /// <summary>Pulsing "K · N yetenek puanı" badge; also shown while dead (the tree is editable then).</summary>
        private void UpdatePoints(bool showPlayer)
        {
            int points = _progression != null && !_eliminated ? _progression.UnspentPoints : 0;
            bool show = HudBadgeRules.ShowPointsBadge(points, showPlayer, _dead, PlayerInputReader.TreeOpen);
            ShowPoints(_points, _pointsText, show ? points : 0, ref _shownPoints);
            if (!show) return;
            if (Time.unscaledTime >= _nextPulse)
            {
                _nextPulse = Time.unscaledTime + PulseSeconds;
                _pulse = !_pulse;
                _points.EnableInClassList("hud-points--pulse", _pulse);
            }
        }

        public static void ShowPoints(VisualElement badge, Label text, int points, ref int shown)
        {
            if (badge == null || points == shown) return;
            shown = points;
            badge.EnableInClassList("hidden", points <= 0);
            if (points > 0 && text != null) text.text = HudBadgeRules.PointsText(points);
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

    }
}
