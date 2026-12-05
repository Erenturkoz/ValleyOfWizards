using BuyucuArena.Match;
using BuyucuArena.Player;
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

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) return;
            _root = root.Q<VisualElement>("spectator-root");
            _caption = root.Q<Label>("spectator-caption");
            _health = root.Q<VisualElement>("spectator-health");
            if (_caption != null) _caption.enableRichText = false;
        }

        private void Update()
        {
            if (_root == null) return;

            var target = SpectatorCamera.Instance != null ? SpectatorCamera.Instance.Target : null;
            var director = MatchDirector.Instance;
            if (target == null || !target.IsSpawned || director == null)
            {
                _root.EnableInClassList("hidden", true);
                return;
            }

            string name = director.TryGetEntry(target.OwnerId, out var entry) ? entry.Name : "?";
            var progression = target.GetComponent<PlayerProgression>();
            int level = progression != null ? progression.Level.Value : 1;
            _caption.text = $"İzleniyor: {name} · Lv {level}";

            var combat = target.GetComponent<PlayerCombat>();
            float fraction = combat != null && combat.MaxHealth.Value > 0
                ? Mathf.Clamp01(combat.Health.Value / (float)combat.MaxHealth.Value) : 0f;
            _health.style.width = Length.Percent(fraction * 100f);
            _health.EnableInClassList("bar__fill--low", fraction <= LowHealthFraction);
            _health.EnableInClassList("bar__fill--health", fraction > LowHealthFraction);
            _root.EnableInClassList("hidden", false);
        }
    }
}
