using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>Owner-only, non-networked ring using the spell's authored element material.</summary>
    [RequireComponent(typeof(PlayerCaster))]
    [DefaultExecutionOrder(1000)]
    public sealed class GroundAimPreview : MonoBehaviour
    {
        private PlayerCaster _caster;
        private readonly GameObject[] _rings = new GameObject[PlayerCaster.FixedSlotCount];
        private readonly SpellDefinition[] _definitions = new SpellDefinition[PlayerCaster.FixedSlotCount];

        private void Awake() => _caster = GetComponent<PlayerCaster>();

        private void LateUpdate()
        {
            for (int slot = 0; slot < _rings.Length; slot++)
            {
                if (!_caster.TryGetGroundAimPreview(slot, out var definition, out var spell, out var point))
                {
                    if (_rings[slot] != null) _rings[slot].SetActive(false);
                    continue;
                }
                if (_definitions[slot] != definition || _rings[slot] == null)
                {
                    DestroyRing(slot);
                    // Copy only the radius-one ring, excluding timed particles and impact effects.
                    var source = definition.TelegraphVisual != null
                        ? definition.TelegraphVisual.transform.Find("Ring") : null;
                    if (source == null) continue;
                    var root = new GameObject("Ground Aim Preview");
                    Instantiate(source.gameObject, root.transform, false);
                    _rings[slot] = root;
                    _definitions[slot] = definition;
                }
                // Match SpellWorld's downward ground projection after its 3D range clamp.
                float nearest = float.PositiveInfinity;
                Vector3 ground = point;
                foreach (var hit in Physics.RaycastAll(point + Vector3.up * 2f, Vector3.down,
                    Mathf.Infinity, SpellWorld.PlayerHitMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance >= nearest || hit.collider.GetComponentInParent<PlayerCombat>() != null) continue;
                    nearest = hit.distance;
                    ground = hit.point;
                }
                _rings[slot].transform.position = ground + Vector3.up * 0.015f;
                _rings[slot].transform.localScale = new Vector3(spell.Radius, 1f, spell.Radius);
                _rings[slot].SetActive(true);
            }
        }

        private void OnDisable()
        {
            for (int slot = 0; slot < _rings.Length; slot++) DestroyRing(slot);
        }

        private void DestroyRing(int slot)
        {
            if (_rings[slot] != null)
            {
                _rings[slot].SetActive(false);
                Destroy(_rings[slot]);
            }
            _rings[slot] = null;
            _definitions[slot] = null;
        }
    }
}
