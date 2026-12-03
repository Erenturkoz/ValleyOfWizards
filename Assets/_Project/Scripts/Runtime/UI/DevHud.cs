using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Player;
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

        private GUIStyle _label;
        private GUIStyle _big;
        private GUIStyle _center;
        private Texture2D _white;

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
        }

        private void FindLocalPlayer()
        {
            PlayerCombat[] all = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].IsOwner)
                    continue;
                _combat = all[i];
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

            if (_combat == null || _dead)
                return;

            DrawStatus();
        }

        private void DrawStatus()
        {
            int max = settings != null ? settings.MaxHealth : 100;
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
            if (slotCount != _shownSlotCount || _caster.KitName != _shownSlotKit)
            {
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
                    string slotName = string.IsNullOrEmpty(_slotNames[i]) ? "—" : _slotNames[i];
                    _cooldownTexts[i] = slotName + (string.IsNullOrEmpty(_slotNames[i]) ? "" : tenths > 0
                        ? "  " + (tenths / 10) + "." + (tenths % 10) + " sn"
                        : "  hazır");
                }
                GUI.Label(new Rect(x, y + i * rowH, 320f, rowH), _cooldownTexts[i], _label);
            }
        }
    }
}
