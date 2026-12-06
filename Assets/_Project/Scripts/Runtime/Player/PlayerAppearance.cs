using BuyucuArena.UI;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>Applies the shared class material for the server-selected match kit to the body renderers.</summary>
    [RequireComponent(typeof(PlayerCaster))]
    public sealed class PlayerAppearance : NetworkBehaviour
    {
        [SerializeField] private Renderer body;
        [Tooltip("Other renderers that share the body's class material (hat, head, arms, legs, cape).")]
        [SerializeField] private Renderer[] bodyParts;
        [SerializeField] private Material[] classMaterials;

        private PlayerCaster _caster;

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _caster = GetComponent<PlayerCaster>();
            ValidateMaterials();
            _caster.Kit.OnChange += OnKitChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // Initial snapshots and late observers also need the default kit's material.
            ApplyMaterial(_caster.Kit.Value);
        }

        public override void OnStopNetwork()
        {
            if (_caster != null) _caster.Kit.OnChange -= OnKitChanged;
            base.OnStopNetwork();
        }

        private void OnKitChanged(byte previous, byte next, bool asServer)
        {
            if (!asServer) ApplyMaterial(next);
        }

        private bool ValidateMaterials()
        {
            if (body == null || classMaterials == null || classMaterials.Length != ClassPalette.KitCount)
            {
                Debug.LogError("[PlayerAppearance] Missing body renderer or class materials; rebuild the player prefab.", this);
                return false;
            }
            for (int kit = 0; kit < classMaterials.Length; kit++)
            {
                if (classMaterials[kit] != null) continue;
                Debug.LogError($"[PlayerAppearance] Missing class material for kit {kit}; rebuild the player prefab.", this);
                return false;
            }
            return true;
        }

        private void ApplyMaterial(byte kit)
        {
            if (!ValidateMaterials()) return;
            if (kit >= classMaterials.Length)
            {
                Debug.LogError($"[PlayerAppearance] Invalid kit {kit}.", this);
                return;
            }
            var material = classMaterials[kit];
            body.sharedMaterial = material;
            if (bodyParts == null) return;
            foreach (var part in bodyParts)
                if (part != null) part.sharedMaterial = material;
        }
    }
}
