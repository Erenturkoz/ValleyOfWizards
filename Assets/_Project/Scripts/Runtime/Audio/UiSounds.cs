using System;
using System.Collections.Generic;
using BuyucuArena.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Audio
{
    /// <summary>Scene-owned UI Toolkit button bindings, including runtime-created lobby/settings buttons.</summary>
    public sealed class UiSounds : MonoBehaviour
    {
        private readonly Dictionary<Button, ButtonSoundBinding> _buttons = new();
        private readonly List<Button> _removed = new();
        private UIDocument[] _documents = Array.Empty<UIDocument>();
        private Action<Button> _registerButton;
        private float _nextPoll;
        private void OnEnable() => SkillTreeScreen.SoundFeedback += OnSkillFeedback;
        private void Start()
        {
            _registerButton = RegisterButton;
            var documents = FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var supported = new List<UIDocument>(documents.Length);
            foreach (var document in documents)
                if (document.GetComponent<MainMenuScreen>() != null || document.GetComponent<LobbyScreen>() != null ||
                    document.GetComponent<PauseMenu>() != null || document.GetComponent<ResultsScreen>() != null ||
                    document.GetComponent<SkillTreeScreen>() != null) supported.Add(document);
            _documents = supported.ToArray();
        }
        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.3f;
            foreach (var document in _documents)
            {
                if (document == null || !document.isActiveAndEnabled) continue;
                document.rootVisualElement?.Query<Button>().ForEach(_registerButton);
            }
            _removed.Clear();
            foreach (var pair in _buttons)
                if (pair.Key.panel == null) { pair.Value.Dispose(); _removed.Add(pair.Key); }
            foreach (var button in _removed) _buttons.Remove(button);
        }
        private void RegisterButton(Button button)
        {
            if (!_buttons.ContainsKey(button)) _buttons.Add(button, Register(button, IsBack(button.name)));
        }
        private static bool IsBack(string name) => name == "settings-close" || name == "pause-resume" ||
            name == "pause-leave" || name == "lobby-leave" || name == "tree-close" || name == "menu-quit";
        public static ButtonSoundBinding Register(Button button, bool back = false) => new(button, back);
        private static void OnSkillFeedback(SoundEvent sound) => SoundPlayer.Play(sound);
        private void OnDisable()
        {
            SkillTreeScreen.SoundFeedback -= OnSkillFeedback;
            foreach (var binding in _buttons.Values) binding.Dispose();
            _buttons.Clear();
        }
    }

    public sealed class ButtonSoundBinding : IDisposable
    {
        private Button _button;
        private readonly bool _back;
        public ButtonSoundBinding(Button button, bool back)
        {
            _button = button;
            _back = back;
            if (button == null) return;
            button.RegisterCallback<PointerEnterEvent>(OnEnter);
            button.clicked += OnClick;
        }
        private void OnEnter(PointerEnterEvent evt)
        {
            if (_button.enabledInHierarchy) SoundPlayer.Play(SoundEvent.UiHover);
        }
        private void OnClick()
        {
            // The action may already have disabled/hidden this button (e.g. connecting).
            SoundPlayer.Play(_back ? SoundEvent.UiBack : SoundEvent.UiClick);
        }
        public void Dispose()
        {
            if (_button == null) return;
            _button.UnregisterCallback<PointerEnterEvent>(OnEnter);
            _button.clicked -= OnClick;
            _button = null;
        }
    }
}
