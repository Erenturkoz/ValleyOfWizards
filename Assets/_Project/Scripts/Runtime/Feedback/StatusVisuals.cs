using BuyucuArena.Elements;
using BuyucuArena.Player;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Shows the player's active statuses (<see cref="PlayerStatus.Active"/>): one effect per
    /// status from <see cref="StatusDefinition.Visual"/>, instantiated once under the graphics
    /// anchor and toggled afterwards, plus a colour tint on the model for the tinted statuses
    /// (Chilled, Frozen) via a property block. Client side only, cosmetic, no per-frame work:
    /// everything happens in the SyncVar callback.
    /// </summary>
    [RequireComponent(typeof(PlayerStatus))]
    public sealed class StatusVisuals : MonoBehaviour
    {
        private static readonly StatusKind[] Kinds =
        {
            StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned
        };

        // Tint priority: the strongest tinted status wins.
        private static readonly StatusKind[] TintPriority = { StatusKind.Frozen, StatusKind.Chilled };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private PlayerStatus status;
        [SerializeField] private ElementCatalog catalog;
        [Tooltip("Transform the effects follow (the smoothed Graphics object). Effects are authored in player space, feet at 0.")]
        [SerializeField] private Transform anchor;
        [Tooltip("Model renderers tinted by Chilled/Frozen.")]
        [SerializeField] private Renderer[] tintRenderers;
        [SerializeField] private StatusKind tintedStatuses = StatusKind.Chilled | StatusKind.Frozen;
        [SerializeField, Range(0f, 1f)] private float tintStrength = 1f;

        private readonly PooledEffect[] _effects = new PooledEffect[Kinds.Length];
        private MaterialPropertyBlock _block;
        private StatusKind _shown;
        private bool _tinted;
        private bool _subscribed;

        private void Awake()
        {
            if (status == null) status = GetComponent<PlayerStatus>();
            if (anchor == null) anchor = transform;
            _block = new MaterialPropertyBlock();

            if (catalog == null)
            {
                Debug.LogWarning($"[StatusVisuals] No element catalog on {name}; status visuals disabled.", this);
                return;
            }

            var root = new GameObject("StatusFx").transform;
            root.SetParent(anchor, false);
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (!catalog.TryGetStatus(Kinds[i], out var definition) || definition.Visual == null)
                    continue;
                var go = Instantiate(definition.Visual, root, false);
                go.name = definition.Visual.name;
                var effect = go.GetComponent<PooledEffect>();
                if (effect == null)
                    effect = go.AddComponent<PooledEffect>();
                effect.Stop(true);
                go.SetActive(false);
                _effects[i] = effect;
            }
        }

        private void OnEnable()
        {
            if (status == null)
                return;
            status.Active.OnChange += HandleActiveChanged;
            _subscribed = true;
            if (status.IsClientStarted)
                Apply(status.Active.Value);
        }

        private void Start()
        {
            // Covers objects whose client side started before this component was enabled.
            if (status != null && status.IsClientStarted)
                Apply(status.Active.Value);
        }

        private void OnDisable()
        {
            if (_subscribed && status != null)
                status.Active.OnChange -= HandleActiveChanged;
            _subscribed = false;
            Apply(StatusKind.None, immediate: true);
        }

        private void HandleActiveChanged(StatusKind previous, StatusKind next, bool asServer)
        {
            // Visuals follow the client view; on a host the client callback also arrives.
            if (asServer)
                return;
            Apply(next);
        }

        private void Apply(StatusKind mask, bool immediate = false)
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                var effect = _effects[i];
                if (effect == null)
                    continue;
                bool on = (mask & Kinds[i]) != 0;
                bool was = (_shown & Kinds[i]) != 0;
                if (on && !was)
                {
                    effect.gameObject.SetActive(true);
                    effect.Play();
                }
                else if (!on && was)
                {
                    // Let flames and drips fade out instead of popping.
                    effect.Stop(immediate);
                }
            }
            _shown = mask;
            ApplyTint(mask);
        }

        private void ApplyTint(StatusKind mask)
        {
            if (tintRenderers == null || tintRenderers.Length == 0)
                return;

            Color tint = Color.white;
            bool any = false;
            if (catalog != null)
            {
                for (int i = 0; i < TintPriority.Length; i++)
                {
                    StatusKind kind = TintPriority[i];
                    if ((mask & kind & tintedStatuses) == 0 || !catalog.TryGetStatus(kind, out var definition))
                        continue;
                    tint = Color.Lerp(Color.white, definition.Tint, tintStrength);
                    any = true;
                    break;
                }
            }

            if (!any && !_tinted)
                return;
            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var r = tintRenderers[i];
                if (r == null)
                    continue;
                if (any)
                {
                    r.GetPropertyBlock(_block);
                    _block.SetColor(BaseColorId, tint);
                    _block.SetColor(ColorId, tint);
                    r.SetPropertyBlock(_block);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
            _tinted = any;
        }
    }
}
