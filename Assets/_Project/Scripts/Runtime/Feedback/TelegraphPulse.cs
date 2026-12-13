using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Makes a ground warning brighten and flash before it detonates. Colour only (property
    /// block), never size, so the danger radius stays honest.
    /// </summary>
    public sealed class TelegraphPulse : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer[] _renderers;
        private Color[] _baseColors;
        private MaterialPropertyBlock _block;
        private float _startTime, _duration;

        public void Begin(float secondsUntilDetonation, float totalDelaySeconds)
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var material = _renderers[i].sharedMaterial;
                _baseColors[i] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.clear;
            }
            _block = new MaterialPropertyBlock();
            _duration = Mathf.Max(0.05f, totalDelaySeconds);
            _startTime = Time.time - Mathf.Clamp(totalDelaySeconds - secondsUntilDetonation, 0f, totalDelaySeconds);
        }

        private void Update()
        {
            if (_renderers == null) return;
            float progress = Mathf.Clamp01((Time.time - _startTime) / _duration);
            float boost = TelegraphPulseMath.Boost(progress, Time.time);
            float urgency = TelegraphPulseMath.Urgency(progress);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _baseColors[i].a <= 0f) continue;
                var color = _baseColors[i];
                color = new Color(color.r * boost, color.g * boost, color.b * boost, Mathf.Lerp(color.a, 1f, urgency));
                _renderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, color);
                _renderers[i].SetPropertyBlock(_block);
            }
        }
    }
}
