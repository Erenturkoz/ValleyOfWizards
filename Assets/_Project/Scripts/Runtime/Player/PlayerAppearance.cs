using BuyucuArena.Elements;
using BuyucuArena.UI;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>Colours the placeholder body from the server-selected match kit on every client.</summary>
    [RequireComponent(typeof(PlayerCaster))]
    public sealed class PlayerAppearance : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private PlayerCaster _caster;
        private PlayerStatus _status;
        private Renderer _body;
        private MaterialPropertyBlock _block;
        private bool _refreshTint;

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _caster = GetComponent<PlayerCaster>();
            _status = GetComponent<PlayerStatus>();
            _body = transform.Find("Graphics/Body")?.GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _caster.Kit.OnChange += OnKitChanged;
            if (_status != null) _status.Active.OnChange += OnStatusChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // Initial snapshots and late observers need a tint even when Kit is the default 0.
            ApplyTint();
        }

        public override void OnStopNetwork()
        {
            if (_caster != null) _caster.Kit.OnChange -= OnKitChanged;
            if (_status != null) _status.Active.OnChange -= OnStatusChanged;
            _refreshTint = false;
            base.OnStopNetwork();
        }

        private void OnKitChanged(byte previous, byte next, bool asServer)
        {
            if (!asServer) _refreshTint = true;
        }

        private void OnStatusChanged(StatusKind previous, StatusKind next, bool asServer)
        {
            // StatusVisuals temporarily tints Chilled/Frozen, then clears the property block.
            // Restore after all SyncVar callbacks, independent of component subscription order.
            if (!asServer) _refreshTint = true;
        }

        private void LateUpdate()
        {
            if (!_refreshTint || !IsClientStarted) return;
            _refreshTint = false;
            ApplyTint();
        }

        private void ApplyTint()
        {
            if (_body == null || _caster == null) return;
            // Preserve the temporary status colours configured by FeedbackAssetBuilder.
            if (_status != null && (_status.Active.Value & (StatusKind.Chilled | StatusKind.Frozen)) != 0)
                return;
            _body.GetPropertyBlock(_block);
            Color color = ClassPalette.ColorOf(_caster.Kit.Value);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            _body.SetPropertyBlock(_block);
        }
    }
}
