using BuyucuArena.Match;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>Big centred 3-2-1 during the Countdown phase (inside Lobby.uxml; never blocks clicks).</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CountdownView : MonoBehaviour
    {
        private VisualElement _root;
        private Label _number;
        private int _shownNumber = -1;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _root = root?.Q<VisualElement>("countdown-root");
            _number = root?.Q<Label>("countdown-number");
            _shownNumber = -1;
            if (_root == null || _number == null)
                Debug.LogError("[CountdownView] Lobby.uxml is missing the countdown elements.", this);
        }

        private void Update()
        {
            if (_root == null || _number == null) return;
            var director = MatchDirector.Instance;
            bool show = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Countdown;
            _root.EnableInClassList("hidden", !show);
            if (!show)
            {
                _shownNumber = -1;
                return;
            }

            int number = Mathf.Max(1, Mathf.CeilToInt(director.SecondsRemaining));
            if (number == _shownNumber) return;
            _shownNumber = number;
            _number.text = number.ToString();
            _number.style.scale = new Scale(new Vector3(1.3f, 1.3f, 1f));
            _number.schedule.Execute(() => _number.style.scale = new StyleScale(StyleKeyword.Null)).ExecuteLater(30);
        }
    }
}
