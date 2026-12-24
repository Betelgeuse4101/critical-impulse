using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal sealed class Slot
    {
        public Slot(Button button, Text label, Image icon)
        {
            Button = button;
            Label = label;
            Icon = icon;
        }

        public Button Button { get; }
        public Text Label { get; }
        public Image Icon { get; }
        public bool CanUse { get; set; }
        public string Detail { get; set; }
    }
}
