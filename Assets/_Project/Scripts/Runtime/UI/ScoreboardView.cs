using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Hold-Tab scoreboard (scoreboard-root inside Hud.uxml). Reads MatchDirector.Scores (kills, deaths, stocks,
    /// level at the last server publish) and prefers the live level from each player's PlayerProgression.
    /// Listens to its own clone of the "Scoreboard" action so it also works while spectating or dead.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ScoreboardView : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        /// <summary>True while the table is on screen; OverheadLabels hides name tags then.</summary>
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        [SerializeField] private InputActionAsset actions;

        private InputActionAsset _instance;
        private InputAction _hold;
        private VisualElement _root, _rows;
        private Label _time, _alive;
        private readonly List<ScoreEntry> _list = new(8);
        private readonly Dictionary<int, byte> _liveLevels = new(8);
        private float _nextRefresh;
        private PlayerProgression[] _progressions;
        private int _progressionCount = -1;
        private int _shownSignature = int.MinValue;
        private int _shownAlive = -1, _shownCount = -1, _shownSeconds = -1;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement?.Q<VisualElement>("scoreboard-root");
            if (_root == null)
            {
                Debug.LogError("[ScoreboardView] scoreboard-root not found in Hud.uxml.", this);
                return;
            }
            _rows = _root.Q<VisualElement>("scoreboard-rows");
            _time = _root.Q<Label>("scoreboard-time");
            _alive = _root.Q<Label>("scoreboard-alive");
            if (actions != null)
            {
                _instance = Instantiate(actions);
                _hold = _instance.FindAction("Player/Scoreboard", throwIfNotFound: true);
                _hold.Enable();
            }
        }

        private void OnDisable()
        {
            SetOpen(false);
            _hold?.Disable();
            _hold = null;
            if (_instance != null) Destroy(_instance);
            _instance = null;
        }

        private void Update()
        {
            if (_root == null) return;
            var director = MatchDirector.Instance;
            bool playing = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Playing;
            bool held = playing && _hold != null && _hold.IsPressed() &&
                !PlayerInputReader.AnyLocalBlock && !PlayerInputReader.TreeOpen;
            if (held != IsOpen)
            {
                SetOpen(held);
                _nextRefresh = 0f;
                if (held)
                {
                    _progressions = null;
                    _shownSignature = int.MinValue;
                }
            }
            if (!held || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            Refresh(director);
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            _root?.EnableInClassList("hidden", !open);
        }

        private void Refresh(MatchDirector director)
        {
            var scores = director.Scores;
            if (_progressions == null || scores.Count != _progressionCount || HasDestroyed(_progressions))
            {
                _progressionCount = scores.Count;
                _progressions = FindObjectsByType<PlayerProgression>(FindObjectsSortMode.None);
            }
            CollectLiveLevels();

            _list.Clear();
            for (int i = 0; i < scores.Count; i++)
            {
                var entry = scores[i];
                if (_liveLevels.TryGetValue(entry.ClientId, out byte level)) entry.Level = level;
                _list.Add(entry);
            }
            int signature = ScoreboardRules.Signature(_list) * 31 + director.LocalClientId;
            if (signature != _shownSignature)
            {
                _shownSignature = signature;
                ScoreboardRules.Order(_list);
                Populate(_rows, _list, director.LocalClientId, director.Stocks.Value);
                int alive = ScoreboardRules.AliveCount(_list);
                if (alive != _shownAlive || _list.Count != _shownCount)
                {
                    _shownAlive = alive;
                    _shownCount = _list.Count;
                    _alive.text = alive + " / " + _list.Count;
                }
            }

            int seconds = Mathf.CeilToInt(director.SecondsRemaining);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _time.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            }
        }

        private static bool HasDestroyed(PlayerProgression[] list)
        {
            for (int i = 0; i < list.Length; i++)
                if (list[i] == null) return true;
            return false;
        }

        private void CollectLiveLevels()
        {
            _liveLevels.Clear();
            for (int i = 0; i < _progressions.Length; i++)
            {
                var progression = _progressions[i];
                if (progression == null || !progression.IsSpawned || progression.OwnerId < 0) continue;
                _liveLevels[progression.OwnerId] = progression.Level.Value;
            }
        }

        /// <summary>Rebuilds the table rows from an already ordered list. Also used by MenuCapture.</summary>
        public static void Populate(VisualElement rows, IReadOnlyList<ScoreEntry> ordered, int localClientId, int totalStocks)
        {
            if (rows == null) return;
            rows.Clear();
            for (int i = 0; i < ordered.Count; i++)
                rows.Add(BuildRow(ordered[i], i + 1, ordered[i].ClientId == localClientId, totalStocks));
        }

        public static VisualElement BuildRow(ScoreEntry entry, int rank, bool me, int totalStocks)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("sb-row");
            if (me) row.AddToClassList("sb-row--me");
            if (rank == 1) row.AddToClassList("sb-row--first");
            bool isOut = entry.Eliminated || entry.Left;
            if (isOut) row.AddToClassList("sb-row--out");
            Color color = ClassPalette.ColorOf(entry.Kit);
            row.style.borderLeftColor = color;

            row.Add(Cell(rank.ToString(), "sb-col", "sb-col--rank", "numeric"));
            var classCell = new VisualElement { pickingMode = PickingMode.Ignore };
            classCell.AddToClassList("sb-col--class");
            var diamond = new VisualElement { pickingMode = PickingMode.Ignore };
            diamond.AddToClassList("sb-class");
            diamond.style.borderTopColor = diamond.style.borderBottomColor =
                diamond.style.borderLeftColor = diamond.style.borderRightColor = color;
            classCell.Add(diamond);
            row.Add(classCell);

            var name = new VisualElement { pickingMode = PickingMode.Ignore };
            name.AddToClassList("sb-col--name");
            name.style.flexDirection = FlexDirection.Row;
            name.style.alignItems = Align.Center;
            name.Add(Cell(entry.Name ?? string.Empty, "sb-name"));
            if (me) name.Add(Cell("SEN", "sb-you"));
            var className = Cell(ClassPalette.NameOf(entry.Kit), "sb-class-name");
            className.style.color = color;
            name.Add(className);
            if (entry.Left) name.Add(Cell("AYRILDI", "sb-out"));
            else if (entry.Eliminated) name.Add(Cell("ELENDİ", "sb-out"));
            row.Add(name);

            row.Add(Cell(entry.Level.ToString(), "sb-col", "sb-col--level", "numeric"));
            row.Add(Cell(entry.Kills.ToString(), "sb-col", "sb-col--kills", "numeric"));
            row.Add(Cell(entry.Deaths.ToString(), "sb-col", "sb-col--deaths", "numeric"));

            var stocks = new VisualElement { pickingMode = PickingMode.Ignore };
            stocks.AddToClassList("row");
            stocks.AddToClassList("sb-stocks");
            int total = Mathf.Max(totalStocks, entry.Stocks);
            for (int i = 0; i < total; i++)
            {
                var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                heart.AddToClassList("hud-heart");
                if (i >= entry.Stocks) heart.AddToClassList("hud-heart--empty");
                stocks.Add(heart);
            }
            row.Add(stocks);
            return row;
        }

        private static Label Cell(string text, string first, string second = null, string third = null)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(first);
            if (second != null) label.AddToClassList(second);
            if (third != null) label.AddToClassList(third);
            return label;
        }
    }
}
