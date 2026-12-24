using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal static class UiWidgets
    {
        public static RectTransform Panel(Transform parent, string name,
            float x, float y, float width, float height)
        {
            var panel = new GameObject(name, typeof(RectTransform));
            panel.layer = parent.gameObject.layer;
            var rect = (RectTransform)panel.transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            return rect;
        }

        public static void Place(RectTransform rect, float x, float y,
            float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static Image Image(Transform parent, string name,
            float x, float y, float width, float height, Color tint)
        {
            var rect = Panel(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, Font font, string name,
            string value, float x, float y, float width, float height,
            int size = 20, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var rect = Panel(parent, name, x, y, width, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.color = UiStyle.Text;
            label.fontSize = size;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(Transform parent, Font font, string name,
            string label, float x, float y, float width, float height,
            int size = 20)
        {
            var graphic = Image(parent, name, x, y, width, height,
                Color.white);
            graphic.raycastTarget = true;
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            Label(button.transform, font, "Label", label,
                4, 0, width - 8, height, size);
            UiStyle.SetSelected(button, false, UiStyle.Player);
            return button;
        }

        public static Sprite LoadSprite(string name)
        {
            var texture = Resources.Load<Texture2D>($"GameArt/{name}");
            if (texture == null)
            {
                Debug.LogError($"Не найдена текстура GameArt/{name}.");
                return null;
            }

            return Sprite.Create(texture, new Rect(0, 0,
                texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        public static void Focus(Button button)
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
                button.Select();
        }
    }
}
