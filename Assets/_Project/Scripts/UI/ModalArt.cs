using UnityEngine;

namespace TiantaiDash
{
    internal static class ModalArt
    {
        internal const int HeadingSize = 64;
        internal const int BodySize = 32;
        internal const int ActionSize = 29;
        internal const int HintSize = 18;
        internal const float OpenSeconds = 0.24f;
        internal const float CloseSeconds = 0.16f;

        internal static Color Ink => UiTheme.Paper;
        internal static Color Accent => UiTheme.ModalAccent;
        internal static Color Muted => UiTheme.ModalMuted;
        internal static Color Rule => UiTheme.ModalRule;
        internal static Color Dim => UiTheme.Dim;

        internal static float Ease(float progress)
        {
            float remaining = 1f - Mathf.Clamp01(progress);
            return 1f - remaining * remaining * remaining;
        }

        internal static Color Fade(Color color, float opacity)
        {
            color.a *= opacity;
            return color;
        }
    }
}
