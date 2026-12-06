using System;
using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>Match results table (Results.uxml). Shown while the match phase is Results.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ResultsScreen : MonoBehaviour
    {
        private VisualElement _root;
        private Label _title;
        private VisualElement _rows;
        private Label _footer;
        private readonly List<string> _winnerNames = new(8);

        private bool _built;
        private bool _shown;
        private int _stamp;
        private bool _hasStamp;
        private int _shownSeconds = -1;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _root = root?.Q<VisualElement>("results-root");
            _title = root?.Q<Label>("results-title");
            _rows = root?.Q<VisualElement>("results-rows");
            _footer = root?.Q<Label>("results-footer");
            if (_root == null || _title == null || _rows == null || _footer == null)
            {
                Debug.LogError("[ResultsScreen] Results.uxml is missing required elements.", this);
                return;
            }

            _title.enableRichText = false;
            _built = true;
            _shown = false;
            _hasStamp = false;
        }

        private void OnDisable()
        {
            if (_shown) PlayerInputReader.SetBlocked(this, false);
            _shown = false;
            _built = false;
        }

        private void Update()
        {
            if (!_built) return;
            var director = MatchDirector.Instance;
            bool show = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Results;
            if (show != _shown)
            {
                _shown = show;
                _root.EnableInClassList("hidden", !show);
                PlayerInputReader.SetBlocked(this, show);
                _hasStamp = false;
                _shownSeconds = -1;
            }
            if (!show) return;

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            int stamp = ComputeStamp(director);
            if (!_hasStamp || stamp != _stamp)
            {
                _stamp = stamp;
                _hasStamp = true;
                Rebuild(director);
            }

            int seconds = Mathf.Max(0, Mathf.CeilToInt(director.SecondsRemaining));
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _footer.text = $"{seconds} sn sonra lobiye dönülüyor";
            }
        }

        private static int ComputeStamp(MatchDirector director)
        {
            var hash = new HashCode();
            hash.Add(director.ClientManager.Connection.ClientId);
            for (int i = 0; i < director.Results.Count; i++)
            {
                var row = director.Results[i];
                hash.Add(row.ClientId);
                hash.Add(row.Rank);
                hash.Add(row.Name);
                hash.Add(row.Kills);
                hash.Add(row.Assists);
                hash.Add(row.Deaths);
                hash.Add(row.DamageDealt);
                hash.Add(row.Level);
                hash.Add(row.Winner);
                hash.Add(row.Left);
            }
            return hash.ToHashCode();
        }

        private void Rebuild(MatchDirector director)
        {
            int localId = director.ClientManager.Connection.ClientId;
            _rows.Clear();
            _winnerNames.Clear();
            for (int i = 0; i < director.Results.Count; i++)
            {
                var row = director.Results[i];
                if (row.Winner) _winnerNames.Add(row.Name);
                _rows.Add(BuildRow(row, row.ClientId == localId));
            }

            if (_winnerNames.Count == 0) _title.text = string.Empty;
            else if (_winnerNames.Count == 1) _title.text = $"{_winnerNames[0]} kazandı!";
            else _title.text = "Berabere: " + string.Join(", ", _winnerNames);
        }

        internal static VisualElement BuildRow(ResultRow data, bool isLocal)
        {
            var row = new VisualElement();
            row.AddToClassList("list-row");
            if (data.Winner) row.AddToClassList("list-row--highlight");

            row.Add(NewLabel(data.Rank.ToString(), "label", "numeric", "results__col-rank"));
            string name = data.Left ? $"{data.Name} (ayrıldı)" : data.Name;
            var nameLabel = NewLabel(name, data.Left ? "label-muted" : "label", "results__col-name",
                ClassPalette.UssClassOf(data.Kit));
            if (isLocal) nameLabel.AddToClassList("results__row-local");
            row.Add(nameLabel);
            row.Add(NewLabel(data.Kills.ToString(), "label", "numeric", "results__col-stat"));
            row.Add(NewLabel(data.Assists.ToString(), "label", "numeric", "results__col-stat"));
            row.Add(NewLabel(data.Deaths.ToString(), "label", "numeric", "results__col-stat"));
            row.Add(NewLabel(data.DamageDealt.ToString(), "label", "numeric", "results__col-stat"));
            row.Add(NewLabel(data.Level.ToString(), "label", "numeric", "results__col-stat"));
            return row;
        }

        private static Label NewLabel(string text, params string[] classes)
        {
            var label = new Label(text) { enableRichText = false };
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }
    }
}
