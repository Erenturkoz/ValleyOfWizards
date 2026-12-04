using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Temporary IMGUI HUD for development; the real HUD arrives in Plan 5.</summary>
    public sealed class DevHud : MonoBehaviour
    {
        [SerializeField] private CombatSettings settings;
        [SerializeField] private ElementCatalog catalog;

        private const float FindInterval = 0.5f;

        private PlayerCombat _combat;
        private PlayerCaster _caster;
        private PlayerStatus _status;
        private float _nextFind;

        private bool _dead;
        private bool _eliminated;
        private float _respawnEndsAt;
        private int _shownRespawn = -1;
        private string _respawnText = string.Empty;
        private string _deadStocksText = string.Empty;

        private int _shownHealth = -1;
        private int _shownMax = -1;
        private string _healthText = string.Empty;
        private int _shownStocks = -1;
        private string _stocksText = string.Empty;
        private int _shownSlotCount;
        private string[] _slotNames = new string[0];
        private int _shownSlotPicks = -1;
        private string _pickHeaderUnlocked = "";
        private readonly string[] _cooldownTexts = new string[8];
        private readonly int[] _cooldownTenths = new int[8];

        private const float ReactionSeconds = 1f;
        private const string KitHint = "1 Ateş · 2 Buz · 3 Fırtına";
        private static readonly StatusKind[] StatusBits =
        {
            StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned
        };
        private static readonly string[] FallbackNames = { "Yanıyor", "Islak", "Üşümüş", "Donmuş", "Sersem" };

        private StatusKind _shownStatus = (StatusKind)255;
        private readonly string[] _statusNames = new string[StatusBits.Length];
        private readonly Color[] _statusTints = new Color[StatusBits.Length];
        private int _activeStatusCount;
        private readonly int[] _activeStatusIndex = new int[StatusBits.Length];

        private string _shownSlotKit;
        private string _shownKit;
        private string _kitText = string.Empty;
        private string _reactionText = string.Empty;
        private float _reactionEndsAt;

        [SerializeField] private ProgressionSettings progression;

        private const float MilestoneSeconds = 2f;
        private const int UltimateSlot = 3;
        private static readonly Color LockedTint = new Color(1f, 1f, 1f, 0.4f);
        private static readonly string[] LevelNames = BuildLevelNames();

        private PlayerProgression _progression;
        private SpellLoadout _loadout;
        private int _lastLevel;
        private string _milestoneText = string.Empty;
        private float _milestoneEndsAt;
        private int _shownPowerLevel = -1;
        private int _shownLevelForText = -1;
        private string _levelText = string.Empty;
        private int _shownXp = -1;
        private string _xpText = string.Empty;
        private int _shownPickKey = -1;
        private string _pickHeader = string.Empty;
        private string _pickLeft = string.Empty;
        private string _pickRight = string.Empty;
        private bool _shownUltimateOpen;

        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _card;
        private GUIStyle _big;
        private GUIStyle _center;
        private Texture2D _white;

        private static string[] BuildLevelNames()
        {
            var names = new string[ProgressionRules.MaxLevel + 1];
            for (int i = 1; i < names.Length; i++)
                names[i] = "Level " + i + "!";
            return names;
        }

        private void OnEnable()
        {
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

        private void HandleReaction(byte reactionId, Vector3 point, int triggerer, int target)
        {
            if (_combat == null)
                return;
            int me = _combat.OwnerId;
            if (triggerer != me && target != me)
                return;
            if (catalog == null || !catalog.TryGetReaction(reactionId, out ReactionDefinition def))
                return;
            _reactionText = def.DisplayName + "!";
            _reactionEndsAt = Time.unscaledTime + ReactionSeconds;
        }

        private void HandleDied(float respawnSeconds, int remainingStocks)
        {
            _dead = true;
            _respawnEndsAt = Time.unscaledTime + respawnSeconds;
            _deadStocksText = "Hak " + remainingStocks;
            _shownRespawn = -1;
        }

        private void HandleEliminated()
        {
            _eliminated = true;
        }

        private void Update()
        {
            if (_combat == null && Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + FindInterval;
                FindLocalPlayer();
            }
            TrackLevelUp();
        }

        private void TrackLevelUp()
        {
            if (_combat == null || _progression == null)
                return;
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

        private void FindLocalPlayer()
        {
            PlayerCombat[] all = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].IsOwner)
                    continue;
                _combat = all[i];
                _progression = all[i].GetComponent<PlayerProgression>();
                _loadout = all[i].GetComponent<SpellLoadout>();
                _lastLevel = _progression != null ? _progression.Level.Value : 0;
                _shownPickKey = -1;
                _shownLevelForText = -1;
                _shownPowerLevel = -1;
                _shownXp = -1;
                _caster = all[i].GetComponent<PlayerCaster>();
                _status = all[i].GetComponent<PlayerStatus>();
                _shownStatus = (StatusKind)255;
                _shownSlotCount = -1;
                _dead = false;
                return;
            }
        }

        private void EnsureStyles()
        {
            if (_label != null)
                return;
            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(_label) { fontSize = 16 };
            _card = new GUIStyle(_label) { fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            _card.padding = new RectOffset(10, 10, 6, 6);
            _big = new GUIStyle(_label) { fontSize = 72, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = new Color(0.95f, 0.2f, 0.2f);
            _center = new GUIStyle(_label) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Death notifications survive despawn, including the final stock reaching zero.
            if (_dead || _eliminated)
                GUI.Label(new Rect(24f, Screen.height - 54f, 320f, 30f), _deadStocksText, _label);

            if (_eliminated)
            {
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "Elendin", _big);
                return;
            }

            if (_dead)
            {
                int secs = Mathf.Max(0, Mathf.CeilToInt(_respawnEndsAt - Time.unscaledTime));
                if (secs != _shownRespawn)
                {
                    _shownRespawn = secs;
                    _respawnText = "Yeniden doğuluyor… " + secs;
                }
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), _respawnText, _center);
            }

            if (Time.unscaledTime < _reactionEndsAt)
                GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 60f), _reactionText, _center);

            if (Time.unscaledTime < _milestoneEndsAt)
                GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 60f), _milestoneText, _center);

            if (_combat == null || _dead)
                return;

            DrawStatus();
            DrawPickPanel();
        }

        private void DrawLevel(float x, float barBottomY, float barH)
        {
            if (_progression == null)
                return;
            int level = _progression.Level.Value;
            int power = _progression.PowerLevel.Value;
            if (level != _shownLevelForText || power != _shownPowerLevel)
            {
                _shownLevelForText = level;
                _shownPowerLevel = power;
                _levelText = power > level ? "Lv " + level + " (güç " + power + ")" : "Lv " + level;
                _shownXp = -1;
            }

            const float w = 200f;
            GUI.Label(new Rect(x, barBottomY - barH - 30f, w + 120f, 30f), _levelText, _label);

            int xp = _progression.Xp.Value;
            float fill = 1f;
            if (xp != _shownXp)
            {
                _shownXp = xp;
                _xpText = level >= ProgressionRules.MaxLevel || progression == null
                    ? "MAKS"
                    : xp + "/" + progression.XpToReach[level];
            }
            if (level < ProgressionRules.MaxLevel && progression != null)
            {
                int from = progression.XpToReach[level - 1];
                int to = progression.XpToReach[level];
                fill = Mathf.Clamp01((xp - from) / (float)Mathf.Max(1, to - from));
            }
            const float h = 20f;
            float y = barBottomY - h - 4f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, w, h), _white);
            GUI.color = new Color(0.35f, 0.6f, 0.95f);
            GUI.DrawTexture(new Rect(x, y, w * fill, h), _white);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 6f, y - 1f, w, h + 2f), _xpText, _small);
        }

        private void DrawPickPanel()
        {
            if (_progression == null || _caster == null || _loadout == null || _loadout.Kits == null)
                return;
            int kit = _caster.Kit.Value;
            if (kit < 0 || kit >= _loadout.Kits.Length || _progression.PendingPicks(kit) <= 0)
                return;
            int pickIndex = PickBook.DecodeCount(_progression.PicksOf(kit));
            int key = kit * 100 + pickIndex;
            if (key != _shownPickKey)
            {
                _shownPickKey = key;
                SpellKit def = _loadout.Kits[kit];
                int pickLevel = progression != null && pickIndex < progression.PickLevels.Length
                    ? progression.PickLevels[pickIndex] : _progression.Level.Value;
                _pickHeader = "Seçim (Lv " + pickLevel + ")";
                _pickHeaderUnlocked = _pickHeader + "  (seçmek için oyuna tıkla)";
                _pickLeft = CardText("Z", def, pickIndex, 0);
                _pickRight = CardText("X", def, pickIndex, 1);
            }

            const float cardW = 380f;
            const float cardH = 90f;
            float x = Screen.width * 0.5f - cardW - 8f;
            float y = Screen.height - 24f - cardH;
            // Z/X are ignored while the cursor is free (PlayerCaster), so say so.
            GUI.Label(new Rect(x, y - 34f, cardW * 2f + 16f, 30f),
                Cursor.lockState == CursorLockMode.Locked ? _pickHeader : _pickHeaderUnlocked, _label);
            DrawCard(new Rect(x, y, cardW, cardH), _pickLeft);
            DrawCard(new Rect(x + cardW + 16f, y, cardW, cardH), _pickRight);
        }

        private void DrawCard(Rect rect, string text)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(rect, _white);
            GUI.color = Color.white;
            GUI.Label(rect, text, _card);
        }

        private static string CardText(string key, SpellKit def, int pickIndex, int option)
        {
            if (def != null && def.TryGetPickOption(pickIndex, option, out SpellModifier m))
                return "[" + key + "] " + m.DisplayName + " — " + m.Description;
            return "[" + key + "] —";
        }

        private void DrawStatus()
        {
            int max = _combat.MaxHealth.Value > 0 ? _combat.MaxHealth.Value : 150;
            int health = _combat.Health.Value;
            int stocks = _combat.Stocks.Value;

            if (health != _shownHealth || max != _shownMax)
            {
                _shownHealth = health;
                _shownMax = max;
                _healthText = "Can " + health + "/" + max;
            }
            if (stocks != _shownStocks)
            {
                _shownStocks = stocks;
                int total = settings != null ? Mathf.Max(settings.Stocks, stocks) : stocks;
                var sb = new System.Text.StringBuilder("Hak ");
                for (int i = 0; i < total; i++)
                    sb.Append(i < stocks ? "♥ " : "♡ ");
                _stocksText = sb.ToString();
            }

            const float x = 24f;
            float y = Screen.height - 24f;
            const float barW = 320f;
            const float barH = 26f;
            const float rowH = 30f;

            int slotCount = _caster != null ? _caster.SlotCount : 0;
            y -= slotCount * rowH;
            if (_caster != null)
            {
                DrawSlots(x, y, rowH, slotCount);
                y -= rowH;
                DrawKit(x, y, barW, rowH);
            }

            y -= rowH;
            GUI.Label(new Rect(x, y, barW, rowH), _stocksText, _label);

            y -= barH + 6f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, barW, barH), _white);
            GUI.color = new Color(0.8f, 0.15f, 0.15f);
            float fill = max > 0 ? Mathf.Clamp01(health / (float)max) : 0f;
            GUI.DrawTexture(new Rect(x, y, barW * fill, barH), _white);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 8f, y - 2f, barW, barH + 4f), _healthText, _label);
            DrawLevel(x + barW + 16f, y + barH, barH);

            RefreshStatuses();
            float top = y;
            for (int i = 0; i < _activeStatusCount; i++)
            {
                top -= rowH;
                int idx = _activeStatusIndex[i];
                GUI.color = _statusTints[idx];
                GUI.Label(new Rect(x, top, barW, rowH), _statusNames[idx], _label);
            }
            GUI.color = Color.white;

            if (_combat.IsProtected.Value)
                GUI.Label(new Rect(x, top - rowH, barW, rowH), "Korumalı", _label);
        }

        private void RefreshStatuses()
        {
            StatusKind active = _status != null ? _status.Active.Value : StatusKind.None;
            if (active == _shownStatus)
                return;
            _shownStatus = active;
            _activeStatusCount = 0;
            for (int i = 0; i < StatusBits.Length; i++)
            {
                if ((active & StatusBits[i]) == 0)
                    continue;
                if (catalog != null && catalog.TryGetStatus(StatusBits[i], out StatusDefinition def))
                {
                    _statusNames[i] = def.DisplayName;
                    Color tint = def.Tint;
                    tint.a = 1f;
                    _statusTints[i] = Color.Lerp(tint, Color.white, 0.35f);
                }
                else
                {
                    _statusNames[i] = FallbackNames[i];
                    _statusTints[i] = Color.white;
                }
                _activeStatusIndex[_activeStatusCount++] = i;
            }
        }

        private void DrawKit(float x, float y, float width, float rowH)
        {
            string kit = _caster.KitName;
            if (kit != _shownKit)
            {
                _shownKit = kit;
                _kitText = (string.IsNullOrEmpty(kit) ? "Kit" : kit) + "   " + KitHint;
            }
            GUI.Label(new Rect(x, y, width + 200f, rowH), _kitText, _label);
        }

        private void DrawSlots(float x, float y, float rowH, int slotCount)
        {
            bool ultimateOpen = slotCount > UltimateSlot && _caster.SlotUnlocked(UltimateSlot);
            // Picks can fill an empty slot (e.g. Q), so the synced pick bits are part of the key.
            int picks = _progression != null ? _progression.PicksOf(_caster.Kit.Value) : 0;
            if (slotCount != _shownSlotCount || _caster.KitName != _shownSlotKit || ultimateOpen != _shownUltimateOpen ||
                picks != _shownSlotPicks)
            {
                _shownSlotPicks = picks;
                _shownUltimateOpen = ultimateOpen;
                _shownSlotCount = slotCount;
                _shownSlotKit = _caster.KitName;
                _slotNames = new string[slotCount];
                for (int i = 0; i < slotCount; i++)
                    _slotNames[i] = _caster.SlotName(i);
                for (int i = 0; i < _cooldownTenths.Length; i++)
                    _cooldownTenths[i] = -1;
            }

            for (int i = 0; i < slotCount && i < _cooldownTexts.Length; i++)
            {
                int tenths = Mathf.CeilToInt(_caster.CooldownRemaining(i) * 10f);
                if (tenths != _cooldownTenths[i])
                {
                    _cooldownTenths[i] = tenths;
                    if (i == UltimateSlot && !ultimateOpen)
                    {
                        _cooldownTexts[i] = "R — Lv " + (progression != null ? progression.UltimateLevel : ProgressionRules.MaxLevel);
                    }
                    else
                    {
                        string slotName = string.IsNullOrEmpty(_slotNames[i]) ? "—" : _slotNames[i];
                        _cooldownTexts[i] = slotName + (string.IsNullOrEmpty(_slotNames[i]) ? "" : tenths > 0
                            ? "  " + (tenths / 10) + "." + (tenths % 10) + " sn"
                            : "  hazır");
                    }
                }
                bool locked = i == UltimateSlot && !ultimateOpen;
                if (locked)
                    GUI.color = LockedTint;
                GUI.Label(new Rect(x, y + i * rowH, 320f, rowH), _cooldownTexts[i], _label);
                if (locked)
                    GUI.color = Color.white;
            }
        }
    }
}
