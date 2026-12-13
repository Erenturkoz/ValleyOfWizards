using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Top-right kill feed: at most 5 rows, each fades after 6 seconds. A kill shows the killing spell's
    /// icon in an element-coloured frame between killer and victim; rows involving the local player are gold-edged.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class KillFeedView : MonoBehaviour
    {
        [SerializeField] private SpellCatalog spells;

        public const int MaxRows = 5;
        public const float RowSeconds = 6f;
        private const float FadeSeconds = 1f;

        private struct Row
        {
            public VisualElement Element;
            public float ExpiresAt;
        }

        private readonly List<Row> _rows = new(MaxRows + 1);
        private VisualElement _container;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _container = root?.Q<VisualElement>("hud-killfeed");
            MatchDirector.KillFeed += OnKillFeed;
            MatchDirector.PhaseChanged += OnPhaseChanged;
        }

        private void OnPhaseChanged()
        {
            var director = MatchDirector.Instance;
            if (director != null && director.Phase.Value != MatchPhase.Playing) Clear();
        }

        private void OnDisable()
        {
            MatchDirector.KillFeed -= OnKillFeed;
            MatchDirector.PhaseChanged -= OnPhaseChanged;
            Clear();
            _container = null;
        }

        public void Clear()
        {
            for (int i = 0; i < _rows.Count; i++)
                _rows[i].Element.RemoveFromHierarchy();
            _rows.Clear();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _rows.Count - 1; i >= 0; i--)
            {
                float left = _rows[i].ExpiresAt - now;
                if (left <= 0f)
                {
                    _rows[i].Element.RemoveFromHierarchy();
                    _rows.RemoveAt(i);
                }
                else
                {
                    _rows[i].Element.style.opacity = Mathf.Clamp01(left / FadeSeconds);
                }
            }
        }

        private void OnKillFeed(KillFeedEntry entry)
        {
            if (_container == null) return;
            var element = BuildRow(entry, spells, LocalName());
            _container.Add(element);
            _rows.Add(new Row { Element = element, ExpiresAt = Time.unscaledTime + RowSeconds });
            while (_rows.Count > MaxRows)
            {
                _rows[0].Element.RemoveFromHierarchy();
                _rows.RemoveAt(0);
            }
        }

        private static string LocalName()
        {
            var director = MatchDirector.Instance;
            return director != null && director.TryGetEntry(director.LocalClientId, out var local) ? local.Name : null;
        }

        public static VisualElement BuildRow(KillFeedEntry entry, SpellCatalog spells, string localName)
        {
            var row = new VisualElement();
            row.AddToClassList("killfeed__row");
            row.pickingMode = PickingMode.Ignore;
            if (localName != null && (entry.TargetName == localName || (entry.Kind == KillFeedKind.Kill && entry.ActorName == localName)))
                row.AddToClassList("killfeed__row--me");

            switch (entry.Kind)
            {
                case KillFeedKind.Kill:
                    row.Add(Part(entry.ActorName, ClassPalette.ColorOf(entry.ActorKit)));
                    row.Add(SpellIcon(entry.SpellId, spells));
                    row.Add(Part(entry.TargetName, ClassPalette.ColorOf(entry.TargetKit)));
                    if (entry.Eliminated) row.Add(Tail("elendi"));
                    break;
                case KillFeedKind.Died:
                    row.Add(Part(entry.TargetName, ClassPalette.ColorOf(entry.TargetKit)));
                    row.Add(Tail(entry.Eliminated ? "elendi" : "öldü"));
                    break;
                default:
                    row.Add(Part(entry.TargetName, ClassPalette.ColorOf(entry.TargetKit)));
                    row.Add(Tail("ayrıldı"));
                    break;
            }
            return row;
        }

        private static VisualElement SpellIcon(byte spellId, SpellCatalog spells)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("killfeed__spell");
            if (spells != null && spellId != 0 && spells.TryGet(spellId, out var spell))
            {
                icon.style.borderTopColor = icon.style.borderBottomColor =
                    icon.style.borderLeftColor = icon.style.borderRightColor = ClassPalette.ColorOfElement(spell.Element);
                if (spell.Icon != null) icon.style.backgroundImage = new StyleBackground(spell.Icon);
            }
            else
            {
                icon.AddToClassList("killfeed__spell--none");
            }
            return icon;
        }

        private static Label Part(string text, Color color)
        {
            var label = Make(text);
            label.AddToClassList("killfeed__part");
            label.style.color = color;
            return label;
        }

        private static Label Tail(string text)
        {
            var label = Make(text);
            label.AddToClassList("killfeed__part");
            label.AddToClassList("killfeed__tail");
            return label;
        }

        private static Label Make(string text)
        {
            var label = new Label(text ?? string.Empty) { enableRichText = false };
            label.pickingMode = PickingMode.Ignore;
            return label;
        }
    }
}
