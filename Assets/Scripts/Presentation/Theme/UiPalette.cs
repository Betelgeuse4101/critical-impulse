using UnityEngine;

namespace CriticalImpulse.Presentation
{
    [CreateAssetMenu(menuName = "Critical Impulse/UI Palette")]
    public sealed class UiPalette : ScriptableObject
    {
        public Color Text = Color.black;
        public Color Muted = Color.gray;
        public Color Player = Color.blue;
        public Color Opponent = Color.red;
        public Color Background = Color.white;
        public Color Button = Color.gray;
        public Color Disabled = Color.white;

        [Range(0f, 1f)] public float SelectionBackgroundMix = 0.72f;
        [Range(0f, 1f)] public float HoverTextMix = 0.15f;
        [Range(0f, 1f)] public float PressedBackgroundMix = 0.2f;
    }
}
