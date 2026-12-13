using BuyucuArena.Elements;
using BuyucuArena.Match;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>IMGUI labels above other players (name · level, class colour) and training dummies (health bar, statuses).</summary>
    public sealed class OverheadLabels : MonoBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        [SerializeField] private float maxDistance = 45f;
        [SerializeField] private float heightOffset = 2.6f;

        private const float RefreshInterval = 0.5f;
        private const float BarW = 90f;
        private const float BarH = 10f;
        private const float RowH = 20f;
        private const int MaxLevel = ProgressionRules.MaxLevel;
        private const float VisibilityInterval = 0.1f;

        private static readonly StatusKind[] StatusBits =
        {
            StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned
        };
        private static readonly string[] FallbackNames = { "Yanıyor", "Islak", "Üşümüş", "Donmuş", "Sersem" };
        private static readonly string[] LevelTexts = BuildLevelTexts();

        private struct Entry
        {
            public PlayerCombat Combat;
            public PlayerProgression Progression;
            public PlayerStatus Status;
            public StatusKind ShownStatus;
            public string StatusText;
            public bool Visible;
            public int ShownLevel;
            public string TagText;
            public Color TagColor;
        }

        private Entry[] _entries = new Entry[0];
        private int _count;
        private float _nextRefresh;
        private Camera _camera;
        private GUIStyle _style;
        private Texture2D _white;
        private float _nextVisibility;
        private readonly RaycastHit[] _sightHits = new RaycastHit[16];

        private static string[] BuildLevelTexts()
        {
            var texts = new string[MaxLevel + 1];
            for (int i = 0; i < texts.Length; i++)
                texts[i] = "Lv " + i;
            return texts;
        }

        private void Refresh()
        {
            PlayerCombat[] all = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
            if (_entries.Length < all.Length)
                _entries = new Entry[all.Length];
            _count = 0;
            _nextVisibility = 0f; // rebuilt entries start hidden; check sight on this same frame
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].IsOwner && !all[i].IsTrainingDummy)
                    continue;
                _entries[_count++] = new Entry
                {
                    Combat = all[i],
                    Progression = all[i].GetComponent<PlayerProgression>(),
                    Status = all[i].GetComponent<PlayerStatus>(),
                    ShownStatus = (StatusKind)255,
                    StatusText = string.Empty,
                    Visible = false,
                    ShownLevel = -1,
                    TagText = null
                };
            }
        }

        private void EnsureStyle()
        {
            if (_style != null)
                return;
            _white = Texture2D.whiteTexture;
            _style = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = false };
            _style.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            // IMGUI draws over UI Toolkit, so hide the labels whenever a menu covers the game: the skill tree,
            // the scoreboard, or any screen that blocks input (lobby, pause/settings, results).
            if (PlayerInputReader.TreeOpen || ScoreboardView.IsOpen || PlayerInputReader.AnyLocalBlock)
                return;
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + RefreshInterval;
                Refresh();
            }
            if (_camera == null)
                _camera = Camera.main;
            if (_camera == null)
                return;
            EnsureStyle();

            Vector3 camPos = _camera.transform.position;
            float maxSqr = maxDistance * maxDistance;
            bool checkSight = Time.unscaledTime >= _nextVisibility;
            if (checkSight) _nextVisibility = Time.unscaledTime + VisibilityInterval;
            for (int i = 0; i < _count; i++)
            {
                ref Entry e = ref _entries[i];
                if (e.Combat == null)
                    continue;
                Vector3 world = e.Combat.transform.position + Vector3.up * heightOffset;
                if ((world - camPos).sqrMagnitude > maxSqr)
                    continue;
                Vector3 screen = _camera.WorldToScreenPoint(world);
                if (screen.z <= 0f)
                    continue;
                float x = screen.x;
                float y = Screen.height - screen.y;
                if (e.Combat.IsTrainingDummy)
                    DrawDummy(ref e, x, y);
                else if (e.Combat.Health.Value > 0)
                {
                    // Player levels hide behind walls and cover so a tag never reveals a hidden player.
                    if (checkSight) e.Visible = HasLineOfSight(camPos, e.Combat);
                    if (e.Visible) DrawPlayer(ref e, x, y);
                }
            }
            GUI.color = Color.white;
        }

        /// <summary>True when no non-player collider blocks the line from the camera to the target's chest or head.</summary>
        private bool HasLineOfSight(Vector3 from, PlayerCombat target)
        {
            Vector3 basePos = target.transform.position;
            return ClearRay(from, basePos + Vector3.up * 1.7f, target) || ClearRay(from, basePos + Vector3.up * 1.0f, target);
        }

        private bool ClearRay(Vector3 from, Vector3 to, PlayerCombat target)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.01f) return true;
            int count = Physics.RaycastNonAlloc(from, delta / distance, _sightHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Bodies (the target, the local player, other players, dummies) never block the tag.
                if (_sightHits[i].collider.GetComponentInParent<PlayerCombat>() == null)
                    return false;
            }
            return true;
        }

        private void DrawPlayer(ref Entry e, float x, float y)
        {
            if (e.Progression == null)
                return;
            int level = Mathf.Clamp(e.Progression.Level.Value, 0, MaxLevel);
            if (level != e.ShownLevel || e.TagText == null)
            {
                e.ShownLevel = level;
                string name = string.Empty;
                byte kit = byte.MaxValue;
                var director = MatchDirector.Instance;
                if (director != null && director.TryGetEntry(e.Combat.OwnerId, out var entry))
                {
                    name = entry.Name;
                    kit = entry.Kit;
                }
                e.TagText = string.IsNullOrEmpty(name) ? LevelTexts[level] : name + " · " + LevelTexts[level];
                e.TagColor = ClassPalette.ColorOf(kit);
            }
            var rect = new Rect(x - 140f, y - RowH, 280f, RowH);
            _style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), e.TagText, _style);
            _style.normal.textColor = e.TagColor;
            GUI.Label(rect, e.TagText, _style);
        }

        private void DrawDummy(ref Entry e, float x, float y)
        {
            int max = Mathf.Max(1, e.Combat.MaxHealth.Value);
            float fill = Mathf.Clamp01(e.Combat.Health.Value / (float)max);
            var bar = new Rect(x - BarW * 0.5f, y - BarH, BarW, BarH);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(bar, _white);
            GUI.color = new Color(0.8f, 0.15f, 0.15f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, BarW * fill, BarH), _white);
            GUI.color = Color.white;

            StatusKind active = e.Status != null ? e.Status.Active.Value : StatusKind.None;
            if (active != e.ShownStatus)
            {
                e.ShownStatus = active;
                e.StatusText = BuildStatusText(active);
            }
            if (e.StatusText.Length > 0)
                GUI.Label(new Rect(x - 100f, y - BarH - RowH, 200f, RowH), e.StatusText, _style);
        }

        private string BuildStatusText(StatusKind active)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < StatusBits.Length; i++)
            {
                if ((active & StatusBits[i]) == 0)
                    continue;
                if (sb.Length > 0)
                    sb.Append(", ");
                if (catalog != null && catalog.TryGetStatus(StatusBits[i], out StatusDefinition def))
                    sb.Append(def.DisplayName);
                else
                    sb.Append(FallbackNames[i]);
            }
            return sb.ToString();
        }
    }
}
