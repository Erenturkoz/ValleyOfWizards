using System;
using BuyucuArena.Match;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuyucuArena.Audio
{
    /// <summary>Monotonic countdown: clock corrections cannot replay a second already heard.</summary>
    public sealed class CountdownBeeps
    {
        private int _last = int.MaxValue;
        public void Reset() => _last = int.MaxValue;
        public bool TryBeep(double remaining)
        {
            if (double.IsNaN(remaining) || double.IsInfinity(remaining) || remaining <= 0d) return false;
            int second = (int)Math.Min(int.MaxValue, Math.Ceiling(remaining));
            if (second >= _last) return false;
            _last = second;
            return true;
        }
    }

    /// <summary>Lives with the music so its fade survives an immediate scene unload.</summary>
    [RequireComponent(typeof(MusicPlayer))]
    public sealed class MatchSounds : MonoBehaviour
    {
        private static MatchSounds _instance;
        private MusicPlayer _music;
        private MatchDirector _director;
        private MatchPhase? _phase;
        private readonly CountdownBeeps _beeps = new();
        private bool _menu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            _music = GetComponent<MusicPlayer>();
            DontDestroyOnLoad(gameObject);
        }
        private void OnEnable()
        {
            if (_instance != this) return;
            MatchDirector.PhaseChanged += OnPhase;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        private void Start()
        {
            if (_instance == this) SetScene(SceneManager.GetActiveScene());
        }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SetScene(scene);
        private void SetScene(Scene scene)
        {
            _menu = scene.name == "MainMenu";
            _director = null;
            _phase = null;
            _beeps.Reset();
            if (_menu) _music.PlayMenu();
            else _music.Stop(1f);
        }
        private void Update()
        {
            if (_instance != this || _menu) return;
            var director = MatchDirector.Instance;
            if (director == null || !director.IsClientStarted) return;
            if (_director != director || _phase != director.Phase.Value) OnPhase();
            if (_phase == MatchPhase.Countdown && _beeps.TryBeep(director.SecondsRemaining))
                SoundPlayer.Play(SoundEvent.CountdownBeep);
        }
        private void OnPhase()
        {
            var director = MatchDirector.Instance;
            if (director == null || !director.IsClientStarted) return;
            var next = director.Phase.Value;
            if (_director == director && _phase == next) return;
            _director = director;
            _phase = next;
            _beeps.Reset();
            _music.Stop(1f);
            if (next == MatchPhase.Playing) SoundPlayer.Play(SoundEvent.MatchStart);
            else if (next == MatchPhase.Results) SoundPlayer.Play(SoundEvent.Victory);
        }
        private void OnDisable()
        {
            MatchDirector.PhaseChanged -= OnPhase;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
        private void OnDestroy() { if (_instance == this) _instance = null; }
    }
}
