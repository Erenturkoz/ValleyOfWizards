using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Briefly swaps the model's renderers to a shared flash material, then restores whatever
    /// materials they had at flash start. No material instances are created and nothing is
    /// allocated per frame: material lists are pooled per renderer. Disabled while idle.
    /// </summary>
    /// <remarks>
    /// A shared-material swap is used instead of a MaterialPropertyBlock tint because a lit
    /// white-ish placeholder material barely changes when its base colour goes white; an unlit
    /// white material reads as a clear flash regardless of shader or lighting.
    /// </remarks>
    public sealed class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Material flashMaterial;

        public Material FlashMaterial => flashMaterial;

        private List<Material>[] _originals;
        private List<Material> _flashList;
        private float _endTime;
        private bool _flashing;

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);

            _originals = new List<Material>[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                _originals[i] = new List<Material>(2);
            _flashList = new List<Material>(2);
            enabled = false;
        }

        /// <summary>Shows the flash for <paramref name="seconds"/>; overlapping calls extend it.</summary>
        public void Play(float seconds)
        {
            if (flashMaterial == null || seconds <= 0f || !gameObject.activeInHierarchy)
                return;

            _endTime = Mathf.Max(_endTime, Time.unscaledTime + seconds);
            if (!_flashing)
                Apply();
            enabled = true;
        }

        private void Update()
        {
            if (Time.unscaledTime >= _endTime)
                enabled = false; // OnDisable restores.
        }

        private void OnDisable() => Restore();

        private void Apply()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                    continue;

                List<Material> original = _originals[i];
                r.GetSharedMaterials(original);
                _flashList.Clear();
                for (int m = 0; m < original.Count; m++)
                    _flashList.Add(flashMaterial);
                r.SetSharedMaterials(_flashList);
            }
            _flashing = true;
        }

        private void Restore()
        {
            if (!_flashing)
                return;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].SetSharedMaterials(_originals[i]);
            }
            _flashing = false;
            _endTime = 0f;
        }
    }
}
