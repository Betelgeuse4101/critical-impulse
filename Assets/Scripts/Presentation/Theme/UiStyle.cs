using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    public static class UiStyle
    {
        private static UiPalette palette;

        public static Color Text => palette.Text;
        public static Color Muted => palette.Muted;
        public static Color Player => palette.Player;
        public static Color Opponent => palette.Opponent;
        public static Color Background => palette.Background;
        public static Color Button => palette.Button;

        public static void Use(UiPalette value)
        {
            if (value == null)
                throw new System.ArgumentNullException(nameof(value),
                    "Не задана палитра интерфейса.");
            palette = value;
        }

        public static void SetSelected(Button button, bool selected, Color
            accent)
        {
            Color color = selected ? Color.Lerp(accent, Background,
                palette.SelectionBackgroundMix) : Button;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = Color.Lerp(color, Text, 0.26f);
            colors.highlightedColor = Color.Lerp(color, Text,
                palette.HoverTextMix);
            colors.pressedColor = Color.Lerp(color, Background,
                palette.PressedBackgroundMix);
            colors.disabledColor = palette.Disabled;
            colors.fadeDuration = 0f;
            button.colors = colors;
            Text label = button.GetComponentInChildren<Text>(true);
            label.color = Text;
            label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }
    }
}
