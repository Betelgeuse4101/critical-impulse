using CriticalImpulse.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal static class ExperimentInput
    {
        public static bool SubmitPressed => Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.Space);
        public static bool CancelPressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool SubmittingSelection { get; private set; }

        public static (ImpulseType? Claim, Participant Target)
            ReadDeclaration(Participant self, Participant opponent)
        {
            ImpulseType? claim = null;
            if (Input.GetKeyDown(KeyCode.Alpha1)) claim = ImpulseType.Stable;
            else if (Input.GetKeyDown(KeyCode.Alpha2))
                claim = ImpulseType.Critical;

            Participant target = null;
            if (Input.GetKeyDown(KeyCode.A)) target = self;
            else if (Input.GetKeyDown(KeyCode.D))
                target = opponent;
            return (claim, target);
        }

        public static ResponseChoice? ReadResponse()
        {
            if (Input.GetKeyDown(KeyCode.T)) return ResponseChoice.Trust;
            if (Input.GetKeyDown(KeyCode.M)) return ResponseChoice.Measure;
            return null;
        }

        public static void ClearFocus()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        public static bool HandleFocus(Transform root,
            Selectable[] focusOrder = null)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            var current = SelectedControl(root, events);
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                bool backwards = Input.GetKey(KeyCode.LeftShift)
                    || Input.GetKey(KeyCode.RightShift);
                var controls = focusOrder
                    ?? root.GetComponentsInChildren<Selectable>();
                FocusNext(controls, current, backwards);
                return true;
            }
            else if (current != null && SubmitPressed)
            {
                SubmittingSelection = true;
                try
                {
                    ExecuteEvents.Execute(current.gameObject,
                        new BaseEventData(events), ExecuteEvents.submitHandler);
                }
                finally
                {
                    SubmittingSelection = false;
                }
                return true;
            }

            return false;
        }

        private static Selectable SelectedControl(Transform root,
            EventSystem events)
        {
            var current = events.currentSelectedGameObject;
            if (current == null) return null;
            var control = current.GetComponent<Selectable>();
            if (control != null && current.transform.IsChildOf(root)
                && CanFocus(control)) return control;

            events.SetSelectedGameObject(null);
            return null;
        }

        private static void FocusNext(Selectable[] controls,
            Selectable current, bool backwards)
        {
            int start = System.Array.IndexOf(controls, current);
            int direction = backwards ? -1 : 1;
            if (start < 0 && backwards) start = 0;
            for (int step = 1; step <= controls.Length; step++)
            {
                int index = (start + direction * step + controls.Length)
                    % controls.Length;
                var control = controls[index];
                if (!CanFocus(control)) continue;
                control.Select();
                return;
            }
        }

        private static bool CanFocus(Selectable control) =>
            control.isActiveAndEnabled && control.IsInteractable();
    }
}
