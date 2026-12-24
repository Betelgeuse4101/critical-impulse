using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal static class UiTheme
    {
        public static void Apply(Transform root)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                text.color = UiStyle.Text;
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                Color old = image.color;
                if (Mathf.Abs(old.r - old.g) > 0.02f
                    || Mathf.Abs(old.g - old.b) > 0.02f) continue;
                bool control = image.GetComponent<Selectable>() != null;
                Color shade = control ? Color.white : old.r > 0.9f
                    ? UiStyle.Background : UiStyle.Button;
                shade.a = old.a;
                image.color = shade;
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                UiStyle.SetSelected(button, false, UiStyle.Player);
        }
    }
}
