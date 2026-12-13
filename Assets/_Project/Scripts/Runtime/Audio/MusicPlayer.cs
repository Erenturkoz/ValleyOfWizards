using UnityEngine;
using UnityEngine.Audio;

namespace BuyucuArena.Audio
{
    public sealed class MusicPlayer : MonoBehaviour
    {
        public AudioClip menuTrack;
        public AudioClip matchTrack; // Reserved; no match track in Plan 8.
        public AudioMixerGroup musicGroup;
        public bool playMenuOnStart;
        public float crossfadeSeconds = 1f;

        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly float[] _from = new float[2];
        private readonly float[] _to = new float[2];
        private float _elapsed;
        private float _duration;
        private int _current = -1;
        private bool _fading;

        private void Awake() => EnsureSources();
        private void Start() { if (playMenuOnStart) PlayMenu(); }
        private void EnsureSources()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_sources[i] != null) continue;
                var go = new GameObject($"Music {i}");
                go.transform.SetParent(transform, false);
                _sources[i] = go.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
                _sources[i].dopplerLevel = 0f;
                _sources[i].loop = true;
                _sources[i].volume = 0f;
                _sources[i].outputAudioMixerGroup = musicGroup;
            }
        }

        public void PlayMenu() => Play(menuTrack, crossfadeSeconds);

        public void Play(AudioClip clip, float fade = 1f)
        {
            if (clip == null) return;
            EnsureSources();
            if (_current >= 0 && _sources[_current].clip == clip && _sources[_current].isPlaying)
            {
                BeginFade(_current, fade);
                return;
            }
            _current = _current == 0 ? 1 : 0;
            var source = _sources[_current];
            source.Stop();
            source.clip = clip;
            source.volume = 0f;
            source.Play();
            BeginFade(_current, fade);
        }

        public void Stop(float fade)
        {
            EnsureSources();
            BeginFade(-1, fade);
        }

        private void BeginFade(int target, float fade)
        {
            _elapsed = 0f;
            _duration = Mathf.Max(0f, fade);
            _fading = true;
            for (int i = 0; i < 2; i++) { _from[i] = _sources[i].volume; _to[i] = i == target ? 1f : 0f; }
            if (_duration == 0f) TickFade(0f);
        }

        private void Update() => TickFade(Time.unscaledDeltaTime);
        private void TickFade(float delta)
        {
            if (!_fading) return;
            _elapsed += delta;
            float t = _duration <= 0f ? 1f : Mathf.Clamp01(_elapsed / _duration);
            for (int i = 0; i < 2; i++)
            {
                if (_sources[i] == null) continue;
                _sources[i].volume = Mathf.Lerp(_from[i], _to[i], t);
                if (t >= 1f && _to[i] == 0f) _sources[i].Stop();
            }
            if (t >= 1f) _fading = false;
        }
        private void OnDisable()
        {
            _fading = false;
            _current = -1;
            foreach (var source in _sources)
                if (source != null) { source.Stop(); source.volume = 0f; }
        }
    }
}
