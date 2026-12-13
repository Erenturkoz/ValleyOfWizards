using System;
using System.Collections.Generic;
using BuyucuArena.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Paints a SkillTreeViewModel into SkillTree.uxml. The 48 node elements and three spell choice rows are built
    /// once; state changes only swap classes and texts. Links are drawn with Painter2D on one canvas element, and
    /// pan and zoom move that single canvas, never the nodes. Raises take, release, spell choice and hover; it never
    /// edits the tree itself. Shared by SkillTreeScreen (live) and MenuCapture (sample data).
    /// </summary>
    public sealed class SkillTreeView
    {
        /// <summary>Room the two side cards take from the fitted tree (card width plus gap).</summary>
        public const float SideInset = 366f;
        public const float VerticalInset = 24f;
        public const float TooltipGap = 36f;
        public const float TooltipWidth = 440f;

        private static readonly Color IdleLink = new Color(1f, 1f, 1f, 0.13f);
        private static readonly Color PathColor = new Color(0.56f, 0.89f, 1f, 1f);

        private sealed class NodeElement
        {
            public VisualElement Root;
            public VisualElement Icon;
            public TreeNodeKind Kind;
            public int ShownState = -1;
            public bool Hover;
            public bool Path;
        }

        private sealed class CandidateElement
        {
            public VisualElement Root;
            public VisualElement Icon;
            public Label Name;
            public Label State;
        }

        private sealed class ChoiceElement
        {
            public int Slot;
            public VisualElement Root;
            public VisualElement Lock;
            public Label LockText;
            public Label Note;
            public readonly CandidateElement[] Candidates = new CandidateElement[2];
        }

        public event Action<byte> TakeRequested;
        public event Action<byte> ReleaseRequested;
        public event Action<int, byte> ChooseSpellRequested;
        /// <summary>Node under the pointer (0..47) or -1.</summary>
        public event Action<int> HoverChanged;
        public event Action CloseRequested;

        public VisualElement Root { get; }

        private readonly VisualElement _stage, _viewport, _canvas, _tooltip;
        private readonly Label[] _branchLabels = new Label[SkillTreeTopology.BranchCount];
        private readonly Label _class, _level, _pointsNum, _pointsText, _keystones, _ultName, _ultText;
        private readonly Label _tipTitle, _tipSub, _tipEffect, _tipCost, _tipPath, _tipAction, _tipLock, _notice;
        private readonly VisualElement _points, _dead, _ult, _ultIcon, _bonuses, _choices;
        private readonly NodeElement[] _nodes = new NodeElement[SkillTreeTopology.NodeCount];
        private readonly ChoiceElement[] _choiceElements = new ChoiceElement[SkillTreeViewModel.ChoiceSlots];
        private readonly List<Label> _bonusLabels = new();
        private readonly TreeGesture _gesture = new();
        private readonly List<Vector2> _avoid = new();

        private SkillTreeViewModel _model;
        private Color _classColor = Color.white;
        private ulong _hoverPath;
        private int _hover = -1;
        private TreeCamera _camera;
        private float _fitZoom = 1f;
        private Rect _area;
        private Vector2 _viewportSize;
        private bool _userMoved;
        private bool _fitPending = true;

        public SkillTreeView(VisualElement documentRoot)
        {
            Root = documentRoot.Q<VisualElement>("tree-root");
            _stage = Root.Q<VisualElement>("tree-stage");
            _viewport = Root.Q<VisualElement>("tree-viewport");
            _canvas = Root.Q<VisualElement>("tree-canvas");
            _tooltip = Root.Q<VisualElement>("tree-tooltip");
            for (int b = 0; b < _branchLabels.Length; b++) _branchLabels[b] = Root.Q<Label>("tree-branch-" + b);
            _class = Root.Q<Label>("tree-class");
            _level = Root.Q<Label>("tree-level");
            _points = Root.Q<VisualElement>("tree-points");
            _pointsNum = Root.Q<Label>("tree-points-num");
            _pointsText = Root.Q<Label>("tree-points-text");
            _keystones = Root.Q<Label>("tree-keystones");
            _dead = Root.Q<VisualElement>("tree-dead");
            _bonuses = Root.Q<VisualElement>("tree-bonuses");
            _ult = Root.Q<VisualElement>("tree-ult");
            _ultIcon = Root.Q<VisualElement>("tree-ult-icon");
            _ultName = Root.Q<Label>("tree-ult-name");
            _ultText = Root.Q<Label>("tree-ult-text");
            _choices = Root.Q<VisualElement>("tree-choices");
            _tipTitle = Root.Q<Label>("tree-tip-title");
            _tipSub = Root.Q<Label>("tree-tip-sub");
            _tipEffect = Root.Q<Label>("tree-tip-effect");
            _tipCost = Root.Q<Label>("tree-tip-cost");
            _tipPath = Root.Q<Label>("tree-tip-path");
            _tipAction = Root.Q<Label>("tree-tip-action");
            _tipLock = Root.Q<Label>("tree-tip-lock");
            _notice = Root.Q<Label>("tree-notice");

            var close = Root.Q<Button>("tree-close");
            if (close != null) close.clicked += () => CloseRequested?.Invoke();
            Root.RegisterCallback<ContextClickEvent>(e => e.StopPropagation());

            _tooltip.RegisterCallback<GeometryChangedEvent>(OnTooltipGeometry);
            BuildCanvas();
            BuildChoices();
            _viewport.RegisterCallback<GeometryChangedEvent>(OnViewportGeometry);
            _viewport.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _viewport.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            _viewport.RegisterCallback<PointerUpEvent>(OnPointerUp);
            _viewport.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            _viewport.RegisterCallback<PointerCaptureOutEvent>(_ => _gesture.Cancel());
            _viewport.RegisterCallback<WheelEvent>(OnWheel);
        }

        public bool Visible
        {
            get => !Root.ClassListContains("hidden");
            set
            {
                if (value == Visible) return;
                Root.EnableInClassList("hidden", !value);
                if (!value)
                {
                    _gesture.Cancel();
                    SetHover(-1, null);
                    return;
                }
                _userMoved = false;
                _fitPending = true;
                TryFit();
            }
        }

        /// <summary>Screen pixels between the bottom edge and the tree area (the HUD spell bar lives below).</summary>
        public void SetBottomReserve(float pixels) => _stage.style.bottom = pixels;

        // ---------- Build ----------

        private void BuildCanvas()
        {
            Rect bounds = TreeLayout.Bounds;
            _canvas.style.width = bounds.width;
            _canvas.style.height = bounds.height;
            _canvas.style.transformOrigin = new TransformOrigin(Length.Percent(0f), Length.Percent(0f));
            _canvas.generateVisualContent += DrawLinks;

            for (int i = 0; i < _nodes.Length; i++)
            {
                var kind = SkillTreeTopology.KindOf((byte)i);
                float size = TreeLayout.VisualSize(kind);
                var root = Make("tn");
                root.AddToClassList(kind == TreeNodeKind.Keystone ? "tn--keystone" : kind == TreeNodeKind.Notable ? "tn--notable" : "tn--small");
                root.style.width = size;
                root.style.height = size;
                Vector2 local = TreeLayout.NodeWorld((byte)i) - bounds.min;
                root.style.left = local.x - size * 0.5f;
                root.style.top = local.y - size * 0.5f;
                root.Add(Make("tn__glow"));
                root.Add(Make("tn__shape"));
                root.Add(Make("tn__dot"));
                var element = new NodeElement { Root = root, Kind = kind };
                if (kind != TreeNodeKind.Small)
                {
                    element.Icon = Make("tn__icon");
                    root.Add(element.Icon);
                }
                var lockGlyph = HudSlotView.LockGlyph();
                lockGlyph.AddToClassList("tn__lock");
                lockGlyph.pickingMode = PickingMode.Ignore;
                root.Add(lockGlyph);
                _canvas.Add(root);
                _nodes[i] = element;
            }
        }

        private void BuildChoices()
        {
            for (int c = 0; c < _choiceElements.Length; c++)
            {
                int slot = SkillTreeViewModel.FirstChoiceSlot + c;
                var choice = new ChoiceElement { Slot = slot, Root = Make("tree-choice") };
                var head = Make("tree-choice__head");
                head.Add(MakeLabel("tree-choice__key", SpellSlots.ShortKeys[slot]));
                choice.Lock = Make("tree-choice__lock");
                choice.Lock.Add(HudSlotView.LockGlyph());
                choice.LockText = MakeLabel("tree-choice__lock-text", string.Empty);
                choice.Lock.Add(choice.LockText);
                head.Add(choice.Lock);
                choice.Root.Add(head);

                var cands = Make("tree-choice__cands");
                for (byte o = 0; o < 2; o++)
                {
                    var candidate = new CandidateElement { Root = Make("tree-cand") };
                    candidate.Root.pickingMode = PickingMode.Position;
                    candidate.Icon = Make("tree-cand__icon");
                    candidate.Name = MakeLabel("tree-cand__name", string.Empty);
                    candidate.State = MakeLabel("tree-cand__state", string.Empty);
                    candidate.Root.Add(candidate.Icon);
                    candidate.Root.Add(candidate.Name);
                    candidate.Root.Add(candidate.State);
                    byte option = o;
                    candidate.Root.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button == 0) ChooseSpellRequested?.Invoke(slot, option);
                        e.StopPropagation();
                    });
                    cands.Add(candidate.Root);
                    choice.Candidates[o] = candidate;
                }
                choice.Root.Add(cands);
                choice.Note = MakeLabel("tree-choice__note", string.Empty);
                choice.Root.Add(choice.Note);
                _choices.Add(choice.Root);
                _choiceElements[c] = choice;
            }
        }

        // ---------- Painting ----------

        /// <summary>Full repaint after the tree state, level or class changed.</summary>
        public void Apply(SkillTreeViewModel model, string className, Color classColor)
        {
            if (model == null) return;
            _model = model;
            _classColor = classColor;
            _class.text = className;
            _class.style.color = classColor;
            _level.text = "Level " + model.Level;
            _pointsNum.text = model.UnspentPoints.ToString();
            _pointsText.text = model.UnspentPoints > 0 ? "puan" : "puan yok";
            _points.EnableInClassList("tree-points--empty", model.UnspentPoints <= 0);
            _keystones.text = model.KeystoneText;
            _dead.EnableInClassList("hidden", !model.Dead);

            var ult = model.Ultimate;
            _ult.EnableInClassList("hidden", ult == null);
            _ult.EnableInClassList("tree-ult--locked", !model.UltimateUnlocked);
            if (ult != null)
            {
                SetIcon(_ultIcon, ult.Icon);
                _ultName.text = "R · " + ult.DisplayName;
                _ultText.text = model.UltimateUnlocked ? "Son büyü hazır" : TreeText.AtLevel(ProgressionRules.UltimateLevel) + " gelir";
            }

            ApplyBonuses(model.BonusLines);
            ApplyChoices(model);
            ApplyNodes(model);
            ApplyBranchLabels(model);
            _canvas.MarkDirtyRepaint();
        }

        private void ApplyBonuses(IReadOnlyList<string> lines)
        {
            int count = Math.Max(1, lines.Count);
            while (_bonusLabels.Count < count)
            {
                var label = MakeLabel("tree-bonus", string.Empty);
                _bonusLabels.Add(label);
                _bonuses.Add(label);
            }
            for (int i = 0; i < _bonusLabels.Count; i++)
            {
                var label = _bonusLabels[i];
                bool used = i < count;
                label.EnableInClassList("hidden", !used);
                if (!used) continue;
                bool none = lines.Count == 0;
                label.EnableInClassList("tree-bonus--none", none);
                label.text = none ? "Henüz bir şey yok" : lines[i];
            }
        }

        private void ApplyChoices(SkillTreeViewModel model)
        {
            for (int c = 0; c < _choiceElements.Length; c++)
            {
                var view = model.ChoiceFor(_choiceElements[c].Slot);
                var element = _choiceElements[c];
                element.Lock.EnableInClassList("hidden", !view.Locked);
                element.LockText.text = view.LockLabel;
                string note = string.Empty;
                for (int o = 0; o < 2; o++)
                {
                    var candidate = view.Candidates[o];
                    var ui = element.Candidates[o];
                    SetIcon(ui.Icon, candidate.Spell != null ? candidate.Spell.Icon : null);
                    ui.Name.text = candidate.Name;
                    ui.State.text = view.Locked ? "Kilitli" : candidate.Selected ? "Seçili" : "Seç";
                    ui.Root.EnableInClassList("tree-cand--selected", !view.Locked && candidate.Selected);
                    ui.Root.EnableInClassList("tree-cand--locked", view.Locked);
                    if (note.Length == 0 && candidate.Note.Length > 0) note = candidate.Spell != null ? candidate.Name + " seçersen: " + candidate.Note : candidate.Note;
                }
                element.Note.EnableInClassList("hidden", note.Length == 0);
                element.Note.text = note;
            }
        }

        private void ApplyNodes(SkillTreeViewModel model)
        {
            for (int i = 0; i < _nodes.Length; i++)
            {
                var view = model.Nodes[i];
                var element = _nodes[i];
                int state = (int)view.State;
                if (state != element.ShownState)
                {
                    if (element.ShownState >= 0) element.Root.RemoveFromClassList(StateClass(element.ShownState));
                    element.Root.AddToClassList(StateClass(state));
                    element.ShownState = state;
                }
                if (element.Icon != null) SetIcon(element.Icon, view.Spell != null ? view.Spell.Icon : null);
            }
        }

        private void ApplyBranchLabels(SkillTreeViewModel model)
        {
            for (int b = 0; b < _branchLabels.Length; b++)
                _branchLabels[b].text = model.Content.BranchName(b) + "  " + model.TakenInBranch(b) + "/" + SkillTreeTopology.NodesPerBranch;
        }

        private static string StateClass(int state) => state switch
        {
            (int)TreeNodeState.Taken => "tn--taken",
            (int)TreeNodeState.Takeable => "tn--takeable",
            _ => "tn--closed"
        };

        /// <summary>Hover and tooltip only; cheap, called whenever the pointer moves to another node.</summary>
        public void SetHover(int node, TreeHoverInfo info)
        {
            ulong path = info != null ? info.Path : 0UL;
            for (int i = 0; i < _nodes.Length; i++)
            {
                var element = _nodes[i];
                bool hover = i == node;
                bool onPath = (path & (1UL << i)) != 0;
                if (hover != element.Hover)
                {
                    element.Hover = hover;
                    element.Root.EnableInClassList("tn--hover", hover);
                }
                if (onPath != element.Path)
                {
                    element.Path = onPath;
                    element.Root.EnableInClassList("tn--path", onPath);
                }
            }
            bool repaint = path != _hoverPath;
            _hoverPath = path;
            _hover = node;
            ApplyTooltip(info);
            if (repaint) _canvas.MarkDirtyRepaint();
        }

        private void ApplyTooltip(TreeHoverInfo info)
        {
            if (info == null)
            {
                _tooltip.EnableInClassList("hidden", true);
                return;
            }
            _tipTitle.text = info.Title;
            _tipSub.text = info.Subtitle;
            _tipEffect.text = info.Effect;
            _tipEffect.EnableInClassList("hidden", info.Effect.Length == 0);
            _tipCost.text = info.Cost.Length > 0 ? "Bedel: " + info.Cost : string.Empty;
            _tipCost.EnableInClassList("hidden", info.Cost.Length == 0);
            _tipPath.text = info.PathText.Length > 0 ? "Yol: " + info.PathText : string.Empty;
            _tipPath.EnableInClassList("hidden", info.PathText.Length == 0);
            _tipAction.text = info.Action;
            SetTone(_tipAction, info.Tone);
            _tipLock.text = info.LockHint;
            _tipLock.EnableInClassList("hidden", info.LockHint.Length == 0);
            _tooltip.EnableInClassList("hidden", false);
            PositionTooltip();
        }

        private static void SetTone(Label label, TreeTone tone)
        {
            label.EnableInClassList("tree-tip__action--good", tone == TreeTone.Good);
            label.EnableInClassList("tree-tip__action--warn", tone == TreeTone.Warn);
            label.EnableInClassList("tree-tip__action--bad", tone == TreeTone.Bad);
        }

        private void PositionTooltip()
        {
            if (_hover < 0 || _viewportSize.x <= 0f) return;
            Vector2 anchor = TreeCanvasMath.ToScreen(_camera, TreeLayout.NodeWorld((byte)_hover));
            _avoid.Clear();
            for (int i = 0; i < _nodes.Length; i++)
                if ((_hoverPath & (1UL << i)) != 0 && i != _hover)
                    _avoid.Add(TreeCanvasMath.ToScreen(_camera, TreeLayout.NodeWorld((byte)i)));
            Vector2 size = _tooltip.layout.size;
            if (size.x < 10f || float.IsNaN(size.x)) size = new Vector2(TooltipWidth, 200f);
            Rect rect = TreeText.PlaceTooltip(anchor, _viewportSize, size, _avoid, TooltipGap);
            var auto = new StyleLength(StyleKeyword.Auto);
            _tooltip.style.right = auto;
            _tooltip.style.bottom = auto;
            _tooltip.style.left = rect.x;
            _tooltip.style.top = rect.y;
        }

        private void OnTooltipGeometry(GeometryChangedEvent evt)
        {
            if (evt.oldRect.size != evt.newRect.size) PositionTooltip();
        }

        public void ShowNotice(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            _notice.EnableInClassList("hidden", !show);
            if (show && _notice.text != text) _notice.text = text;
        }

        private void DrawLinks(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var links = TreeLayout.Links;
            Vector2 offset = -TreeLayout.Bounds.min;
            ulong taken = _model != null ? _model.State.Taken : 0UL;
            ulong path = _hoverPath;

            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            StrokeKind(painter, links, offset, taken, path, TreeLinkKind.Idle, 3f, IdleLink);

            Color glow = _classColor;
            glow.a = 0.24f;
            StrokeKind(painter, links, offset, taken, path, TreeLinkKind.Taken, 13f, glow);
            Color core = Color.Lerp(_classColor, Color.white, 0.35f);
            StrokeKind(painter, links, offset, taken, path, TreeLinkKind.Taken, 4.5f, core);

            Color pathGlow = PathColor;
            pathGlow.a = 0.25f;
            StrokeKind(painter, links, offset, taken, path, TreeLinkKind.Path, 13f, pathGlow);
            StrokeKind(painter, links, offset, taken, path, TreeLinkKind.Path, 4.5f, PathColor);
        }

        private static void StrokeKind(Painter2D painter, IReadOnlyList<TreeLink> links, Vector2 offset, ulong taken, ulong path,
            TreeLinkKind kind, float width, Color color)
        {
            painter.lineWidth = width;
            painter.strokeColor = color;
            painter.BeginPath();
            bool any = false;
            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (TreeLayout.KindOf(link, taken, path) != kind) continue;
                painter.MoveTo(link.PointA + offset);
                painter.LineTo(link.PointB + offset);
                any = true;
            }
            if (any) painter.Stroke();
        }

        // ---------- Camera ----------

        private void OnViewportGeometry(GeometryChangedEvent evt)
        {
            _viewportSize = evt.newRect.size;
            if (_viewportSize.x <= 0f || _viewportSize.y <= 0f) return;
            float inset = SideInset;
            if (_viewportSize.x - 2f * inset < 320f) inset = 0f;
            _area = new Rect(inset, VerticalInset, _viewportSize.x - 2f * inset, Mathf.Max(100f, _viewportSize.y - 2f * VerticalInset));
            _fitZoom = TreeCanvasMath.FitZoom(TreeLayout.Bounds, _area);
            if (!_userMoved || _fitPending) TryFit();
            else
            {
                _camera = new TreeCamera(_camera.Pan, TreeCanvasMath.ClampZoom(_camera.Zoom, _fitZoom));
                _camera = TreeCanvasMath.ClampPan(_camera, TreeLayout.Bounds, _area);
                ApplyCamera();
            }
        }

        private void TryFit()
        {
            if (_viewportSize.x <= 0f || _area.width <= 0f) return;
            _camera = TreeCanvasMath.Fit(TreeLayout.Bounds, _area);
            _fitPending = false;
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            Vector2 min = TreeLayout.Bounds.min;
            Vector2 translate = _camera.Pan + min * _camera.Zoom;
            _canvas.style.translate = new Translate(translate.x, translate.y);
            _canvas.style.scale = new Scale(new Vector3(_camera.Zoom, _camera.Zoom, 1f));
            for (int b = 0; b < _branchLabels.Length; b++)
            {
                Vector2 screen = TreeCanvasMath.ToScreen(_camera, TreeLayout.BranchLabelWorld(b));
                _branchLabels[b].style.left = screen.x;
                _branchLabels[b].style.top = screen.y;
            }
            PositionTooltip();
        }

        // ---------- Pointer ----------

        private int NodeAtScreen(Vector2 screen) =>
            TreeCanvasMath.NodeAt(TreeCanvasMath.ToWorld(_camera, screen), TreeLayout.NodeCentres, TreeLayout.NodeHitRadii);

        private void UpdateHover(Vector2 screen)
        {
            int node = NodeAtScreen(screen);
            if (node == _hover) return;
            HoverChanged?.Invoke(node);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            _gesture.Press(evt.localPosition, evt.button);
            _viewport.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            Vector2 position = evt.localPosition;
            if (_gesture.Pressed)
            {
                if (!_gesture.Move(position, out Vector2 delta)) return;
                if (_hover >= 0) HoverChanged?.Invoke(-1);
                _userMoved = true;
                _camera = TreeCanvasMath.PanBy(_camera, delta, TreeLayout.Bounds, _area);
                ApplyCamera();
                return;
            }
            UpdateHover(position);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (_viewport.HasPointerCapture(evt.pointerId)) _viewport.ReleasePointer(evt.pointerId);
            Vector2 position = evt.localPosition;
            if (_gesture.Release(out int button))
            {
                int node = NodeAtScreen(position);
                if (node >= 0)
                {
                    if (button == 0) TakeRequested?.Invoke((byte)node);
                    else if (button == 1) ReleaseRequested?.Invoke((byte)node);
                }
            }
            UpdateHover(position);
            evt.StopPropagation();
        }

        private void OnPointerLeave(PointerLeaveEvent evt)
        {
            if (_gesture.Pressed) return;
            if (_hover >= 0) HoverChanged?.Invoke(-1);
        }

        private void OnWheel(WheelEvent evt)
        {
            float factor = TreeCanvasMath.WheelFactor(evt.delta.y);
            _userMoved = true;
            _camera = TreeCanvasMath.ZoomAt(_camera, evt.localMousePosition, factor, TreeLayout.Bounds, _area, _fitZoom);
            ApplyCamera();
            UpdateHover(evt.localMousePosition);
            evt.StopPropagation();
        }

        // ---------- Helpers ----------

        private static void SetIcon(VisualElement element, Sprite sprite)
        {
            element.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
        }

        private static VisualElement Make(string cls)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(cls);
            return element;
        }

        private static Label MakeLabel(string cls, string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(cls);
            return label;
        }
    }
}
