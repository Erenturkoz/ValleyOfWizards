using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Tells a click from a drag on the tree viewport. A press that moves further than
    /// <see cref="DragThreshold"/> becomes a drag for good and never ends in a click.
    /// </summary>
    public sealed class TreeGesture
    {
        public const float DragThreshold = 6f;

        private Vector2 _start;
        private Vector2 _last;

        public bool Pressed { get; private set; }
        public bool Dragging { get; private set; }
        public int Button { get; private set; }

        public void Press(Vector2 position, int button)
        {
            Pressed = true;
            Dragging = false;
            Button = button;
            _start = position;
            _last = position;
        }

        /// <summary>Returns true while dragging; <paramref name="delta"/> is how far to pan since the last call.</summary>
        public bool Move(Vector2 position, out Vector2 delta)
        {
            delta = Vector2.zero;
            if (!Pressed) return false;
            if (!Dragging)
            {
                if ((position - _start).sqrMagnitude < DragThreshold * DragThreshold) return false;
                Dragging = true;
                _last = _start;
            }
            delta = position - _last;
            _last = position;
            return true;
        }

        /// <summary>Ends the press; true when it was a click (no drag). <paramref name="button"/> is the pressed button.</summary>
        public bool Release(out int button)
        {
            button = Button;
            bool click = Pressed && !Dragging;
            Cancel();
            return click;
        }

        public void Cancel()
        {
            Pressed = false;
            Dragging = false;
        }
    }
}
