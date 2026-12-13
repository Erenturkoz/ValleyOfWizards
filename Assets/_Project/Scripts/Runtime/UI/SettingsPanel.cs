using System;
using System.Globalization;
using BuyucuArena.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// The shared settings overlay (main menu and ESC menu). Not a UIDocument: <see cref="Attach"/>
    /// adds (or binds) the overlay inside a screen's existing visual tree and returns the controller.
    /// Changes are written to <see cref="GameSettings"/> immediately; prefs are saved on close.
    /// The controller's GameObject lives as long as the host stays in a panel.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        public const string RootName = "settings-panel";
        public const string SensitivityName = "settings-sensitivity";
        public const string SensitivityValueName = "settings-sensitivity-value";
        public const string HudScaleName = "settings-hud-scale";
        public const string HudScaleValueName = "settings-hud-scale-value";
        public const string InvertYName = "settings-invert-y";
        public const string FullscreenName = "settings-fullscreen";
        public const string CloseName = "settings-close";
        public const string MasterVolumeName = "settings-volume-master";
        public const string MusicVolumeName = "settings-volume-music";
        public const string SfxVolumeName = "settings-volume-sfx";

        public event Action Closed;

        public bool IsOpen => _root != null && _root.style.display != DisplayStyle.None;

        private VisualElement _host;
        private VisualElement _root;
        private Slider _sensitivity;
        private Label _sensitivityValue;
        private SliderInt _hudScale;
        private Label _hudScaleValue;
        private Toggle _invertY;
        private Toggle _fullscreen;
        private Button _close;
        private Slider _masterVolume;
        private Slider _musicVolume;
        private Slider _sfxVolume;
        private bool _ownsRoot;

        /// <summary>
        /// Attaches the settings overlay to <paramref name="host"/> (typically a UIDocument's
        /// rootVisualElement). Reuses an element named "settings-panel" if the host already has one.
        /// The panel starts hidden.
        /// </summary>
        public static SettingsPanel Attach(VisualElement host)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));

            var root = host.Q<VisualElement>(RootName);
            bool owns = root == null;
            if (owns)
            {
                root = BuildTree();
                host.Add(root);
            }
            else if (root.userData is SettingsPanel existing && existing != null)
            {
                return existing;
            }
            else if (root.parent is TemplateContainer container)
            {
                container.style.position = Position.Absolute;
                container.style.left = 0;
                container.style.top = 0;
                container.style.right = 0;
                container.style.bottom = 0;
            }

            var go = new GameObject("SettingsPanel");
            var panel = go.AddComponent<SettingsPanel>();
            panel.Bind(host, root, owns);
            root.userData = panel;
            return panel;
        }

        public void Show()
        {
            if (_root == null) return;
            Refresh();
            _root.RemoveFromClassList("hidden");
            _root.style.display = DisplayStyle.Flex;
            _root.BringToFront();
            _close?.Focus();
        }

        public void Hide()
        {
            if (_root == null) return;
            bool wasOpen = IsOpen;
            _root.style.display = DisplayStyle.None;
            if (!wasOpen) return;
            GameSettings.Save();
            Closed?.Invoke();
        }

        private void Bind(VisualElement host, VisualElement root, bool ownsRoot)
        {
            _host = host;
            _root = root;
            _ownsRoot = ownsRoot;
            _root.style.display = DisplayStyle.None;
            _root.pickingMode = PickingMode.Position;

            _sensitivity = root.Q<Slider>(SensitivityName);
            _sensitivityValue = root.Q<Label>(SensitivityValueName);
            _hudScale = root.Q<SliderInt>(HudScaleName);
            _hudScaleValue = root.Q<Label>(HudScaleValueName);
            _invertY = root.Q<Toggle>(InvertYName);
            _fullscreen = root.Q<Toggle>(FullscreenName);
            _close = root.Q<Button>(CloseName);
            _masterVolume = root.Q<Slider>(MasterVolumeName);
            _musicVolume = root.Q<Slider>(MusicVolumeName);
            _sfxVolume = root.Q<Slider>(SfxVolumeName);
            BindVolume(_masterVolume, OnMasterVolumeChanged);
            BindVolume(_musicVolume, OnMusicVolumeChanged);
            BindVolume(_sfxVolume, OnSfxVolumeChanged);

            if (_sensitivity != null)
            {
                _sensitivity.lowValue = GameSettings.MinSensitivity;
                _sensitivity.highValue = GameSettings.MaxSensitivity;
                _sensitivity.RegisterValueChangedCallback(OnSensitivityChanged);
            }
            if (_hudScale != null)
            {
                _hudScale.lowValue = HudScaleRules.MinPercent;
                _hudScale.highValue = HudScaleRules.MaxPercent;
                _hudScale.pageSize = HudScaleRules.StepPercent;
                _hudScale.RegisterValueChangedCallback(OnHudScaleChanged);
                _hudScale.RegisterCallback<KeyDownEvent>(OnHudScaleKey, TrickleDown.TrickleDown);
            }
            _invertY?.RegisterValueChangedCallback(OnInvertYChanged);
            _fullscreen?.RegisterValueChangedCallback(OnFullscreenChanged);
            if (_close != null) _close.clicked += Hide;

            _host.RegisterCallback<DetachFromPanelEvent>(OnHostDetached);
            Refresh();
        }

        private void Refresh()
        {
            float sensitivity = GameSettings.MouseSensitivity;
            _sensitivity?.SetValueWithoutNotify(sensitivity);
            UpdateSensitivityText(sensitivity);
            int hudPercent = HudScaleRules.ToPercent(GameSettings.HudScale);
            _hudScale?.SetValueWithoutNotify(hudPercent);
            if (_hudScaleValue != null) _hudScaleValue.text = HudScaleRules.LabelOfPercent(hudPercent);
            _invertY?.SetValueWithoutNotify(GameSettings.InvertY);
            _fullscreen?.SetValueWithoutNotify(GameSettings.Fullscreen);
            _masterVolume?.SetValueWithoutNotify(GameSettings.GetVolume(VolumeChannel.Master));
            _musicVolume?.SetValueWithoutNotify(GameSettings.GetVolume(VolumeChannel.Music));
            _sfxVolume?.SetValueWithoutNotify(GameSettings.GetVolume(VolumeChannel.Sfx));
        }

        private static void BindVolume(Slider slider, EventCallback<ChangeEvent<float>> callback)
        {
            if (slider == null) return;
            slider.lowValue = 0f;
            slider.highValue = 1f;
            slider.RegisterValueChangedCallback(callback);
        }

        private void OnMasterVolumeChanged(ChangeEvent<float> evt) => GameSettings.SetVolume(VolumeChannel.Master, evt.newValue);
        private void OnMusicVolumeChanged(ChangeEvent<float> evt) => GameSettings.SetVolume(VolumeChannel.Music, evt.newValue);
        private void OnSfxVolumeChanged(ChangeEvent<float> evt) => GameSettings.SetVolume(VolumeChannel.Sfx, evt.newValue);

        private void OnSensitivityChanged(ChangeEvent<float> evt)
        {
            GameSettings.MouseSensitivity = evt.newValue;
            UpdateSensitivityText(GameSettings.MouseSensitivity);
        }

        /// <summary>Arrow keys move one whole 5 % step (the slider's own step of 1 would snap straight back).</summary>
        private void OnHudScaleKey(KeyDownEvent evt)
        {
            int direction = evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.UpArrow ? 1
                : evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.DownArrow ? -1 : 0;
            if (direction == 0) return;
            evt.StopPropagation();
            int next = HudScaleRules.Nudge(_hudScale.value, direction);
            _hudScale.SetValueWithoutNotify(next);
            if (_hudScaleValue != null) _hudScaleValue.text = HudScaleRules.LabelOfPercent(next);
            GameSettings.HudScale = next / 100f;
        }

        private void OnHudScaleChanged(ChangeEvent<int> evt)
        {
            int snapped = HudScaleRules.ToPercent(evt.newValue / 100f);
            if (snapped != evt.newValue) _hudScale.SetValueWithoutNotify(snapped);
            if (_hudScaleValue != null) _hudScaleValue.text = HudScaleRules.LabelOfPercent(snapped);
            GameSettings.HudScale = snapped / 100f;
        }

        private void OnInvertYChanged(ChangeEvent<bool> evt) => GameSettings.InvertY = evt.newValue;

        private void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            GameSettings.Fullscreen = evt.newValue;
            GameSettings.ApplyDisplay();
        }

        private void UpdateSensitivityText(float value)
        {
            // Turkish decimal comma: 1,25
            if (_sensitivityValue != null)
                _sensitivityValue.text = value.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        }

        private void OnHostDetached(DetachFromPanelEvent evt)
        {
            if (evt.target != _host) return;
            if (this != null) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_sensitivity != null) _sensitivity.UnregisterValueChangedCallback(OnSensitivityChanged);
            _hudScale?.UnregisterValueChangedCallback(OnHudScaleChanged);
            _hudScale?.UnregisterCallback<KeyDownEvent>(OnHudScaleKey, TrickleDown.TrickleDown);
            _invertY?.UnregisterValueChangedCallback(OnInvertYChanged);
            _fullscreen?.UnregisterValueChangedCallback(OnFullscreenChanged);
            _masterVolume?.UnregisterValueChangedCallback(OnMasterVolumeChanged);
            _musicVolume?.UnregisterValueChangedCallback(OnMusicVolumeChanged);
            _sfxVolume?.UnregisterValueChangedCallback(OnSfxVolumeChanged);
            if (_close != null) _close.clicked -= Hide;
            _host?.UnregisterCallback<DetachFromPanelEvent>(OnHostDetached);
            if (_ownsRoot) _root?.RemoveFromHierarchy();
            else if (_root != null) _root.style.display = DisplayStyle.None;
            _root = null;
            Closed = null;
        }

        /// <summary>Same tree as SettingsPanel.uxml, built from code so no asset loading is needed.</summary>
        private static VisualElement BuildTree()
        {
            var root = new VisualElement { name = RootName };
            root.AddToClassList("overlay");

            var box = new VisualElement { name = "settings-box" };
            box.AddToClassList("panel");
            box.AddToClassList("settings");
            root.Add(box);

            var title = new Label("Ayarlar");
            title.AddToClassList("title");
            box.Add(title);

            var sensitivityRow = new VisualElement();
            sensitivityRow.AddToClassList("row");
            sensitivityRow.AddToClassList("settings__field");
            var slider = new Slider("Fare hassasiyeti", GameSettings.MinSensitivity, GameSettings.MaxSensitivity)
            {
                name = SensitivityName,
                value = GameSettings.DefaultSensitivity
            };
            slider.style.flexGrow = 1;
            sensitivityRow.Add(slider);
            var value = new Label("1,00") { name = SensitivityValueName };
            value.AddToClassList("settings__value");
            value.AddToClassList("numeric");
            sensitivityRow.Add(value);
            box.Add(sensitivityRow);

            var hudRow = new VisualElement();
            hudRow.AddToClassList("row");
            hudRow.AddToClassList("settings__field");
            var hudSlider = new SliderInt("HUD boyutu", HudScaleRules.MinPercent, HudScaleRules.MaxPercent)
            {
                name = HudScaleName,
                value = (int)(HudScaleRules.Default * 100f)
            };
            hudSlider.style.flexGrow = 1;
            hudRow.Add(hudSlider);
            var hudValue = new Label("%100") { name = HudScaleValueName };
            hudValue.AddToClassList("settings__value");
            hudValue.AddToClassList("numeric");
            hudRow.Add(hudValue);
            box.Add(hudRow);

            var invertY = new Toggle("Y eksenini ters çevir") { name = InvertYName };
            invertY.AddToClassList("settings__field");
            box.Add(invertY);

            var fullscreen = new Toggle("Tam ekran") { name = FullscreenName, value = true };
            fullscreen.AddToClassList("settings__field");
            box.Add(fullscreen);

            AddVolumeSlider(box, MasterVolumeName, "Ana ses", 0.8f);
            AddVolumeSlider(box, MusicVolumeName, "Müzik", 0.6f);
            AddVolumeSlider(box, SfxVolumeName, "Efekt", 0.8f);

            var close = new Button { name = CloseName, text = "Kapat" };
            close.AddToClassList("button");
            close.AddToClassList("button--primary");
            close.AddToClassList("settings__close");
            box.Add(close);
            var credits = new Label("Büyü sesleri: Magic Spell SFX — Leonardo Calvo (The Sound Rack), CC BY 4.0");
            credits.style.fontSize = 10;
            credits.style.whiteSpace = WhiteSpace.Normal;
            credits.style.marginTop = 8;
            box.Add(credits);

            return root;
        }

        private static void AddVolumeSlider(VisualElement box, string name, string label, float value)
        {
            var slider = new Slider(label, 0f, 1f) { name = name, value = value };
            slider.AddToClassList("settings__field");
            box.Add(slider);
        }
    }
}
