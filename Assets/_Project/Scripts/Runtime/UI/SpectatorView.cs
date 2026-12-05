using BuyucuArena.Match;
using BuyucuArena.Player;
using FishNet.Object;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>Bottom caption and health bar for whoever <see cref="SpectatorCamera"/> follows.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SpectatorView : MonoBehaviour
    {
        private const float LowHealthFraction = 0.3f;

        private VisualElement _root;
        private Label _caption;
        private VisualElement _health;
        private NetworkObject _cachedTarget;
        private PlayerProgression _progression;
        private PlayerCombat _combat;
        private string _shownName;
        private int _shownLevel = -1;
        private float _shownFraction = -1f;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) return;
            _root = root.Q<VisualElement>("spectator-root");
            _caption = root.Q<Label>("spectator-caption");
            _health = root.Q<VisualElement>("spectator-health");
            if (_caption != null) _caption.enableRichText = false;
            _cachedTarget = null;
        }

        private void Update()
        {
            if (_root == null) return;

            var target = SpectatorCamera.Instance != null ? SpectatorCamera.Instance.Target : null;
            var director = MatchDirector.Instance;
            if (target == null || !target.IsSpawned || director == null)
            {
                _root.EnableInClassList("hidden", true);
                _cachedTarget = null;
                return;
            }

            if (target != _cachedTarget)
            {
                _cachedTarget = target;
                _progression = target.GetComponent<PlayerProgression>();
                _combat = target.GetComponent<PlayerCombat>();
                _shownName = null;
                _shownLevel = -1;
                _shownFraction = -1f;
            }

            string name = director.TryGetEntry(target.OwnerId, out var entry) ? entry.Name : "?";
            int level = _progression != null ? _progression.Level.Value : 1;
            if (name != _shownName || level != _shownLevel)
            {
                _shownName = name;
                _shownLevel = level;
                _caption.text = $"İzleniyor: {name} · Lv {level}";
            }

            float fraction = _combat != null && _combat.MaxHealth.Value > 0
                ? Mathf.Clamp01(_combat.Health.Value / (float)_combat.MaxHealth.Value) : 0f;
            if (!Mathf.Approximately(fraction, _shownFraction))
            {
                _shownFraction = fraction;
                _health.style.width = Length.Percent(fraction * 100f);
                _health.EnableInClassList("bar__fill--low", fraction <= LowHealthFraction);
                _health.EnableInClassList("bar__fill--health", fraction > LowHealthFraction);
            }
            _root.EnableInClassList("hidden", false);
        }
    }
}
