using UnityEngine;

namespace BuyucuArena.UI
{
    public sealed class Crosshair : MonoBehaviour
    {
        private const float Length = 8f;
        private const float Thickness = 2f;
        private static Texture2D _white;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Cursor.lockState != CursorLockMode.Locked)
                return;

            if (_white == null)
                _white = Texture2D.whiteTexture;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - Length, cy - Thickness * 0.5f, Length * 2f, Thickness), _white);
            GUI.DrawTexture(new Rect(cx - Thickness * 0.5f, cy - Length, Thickness, Length * 2f), _white);
        }
    }
}
