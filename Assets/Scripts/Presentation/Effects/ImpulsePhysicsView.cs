using System;
using System.Collections;
using CriticalImpulse.Simulation;
using UnityEngine;

namespace CriticalImpulse.Presentation
{
    public sealed class ImpulsePhysicsView : MonoBehaviour
    {
        private const float MinimumTime = 0.001f;

        [SerializeField, Min(MinimumTime)] private float chargeDuration;
        [SerializeField, Min(0f)] private float arcDuration;
        [SerializeField, Min(0f)] private float fadeDuration;
        [SerializeField, Min(MinimumTime)] private float flashInterval;
        [SerializeField, Range(0f, 1f)] private float blockedArcReach;

        private readonly ChargeModel charge = new ChargeModel();
        private ElectricArcGraphic arc;

        public IEnumerator Play(RectTransform origin, RectTransform target,
            Color tint, bool blocked, Action<float> chargeChanged,
            Action arcStarted)
        {
            if (arc == null)
            {
                var effect = new GameObject("ElectricArc",
                    typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(ElectricArcGraphic));
                effect.layer = gameObject.layer;
                effect.transform.SetParent(transform, false);
                arc = effect.GetComponent<ElectricArcGraphic>();
                arc.rectTransform.anchorMin = Vector2.zero;
                arc.rectTransform.anchorMax = Vector2.one;
                arc.rectTransform.sizeDelta = Vector2.zero;
                arc.raycastTarget = false;
            }

            Vector2 start = arc.rectTransform.InverseTransformPoint(
                origin.TransformPoint(origin.rect.center));
            Vector2 end = arc.rectTransform.InverseTransformPoint(
                target.TransformPoint(target.rect.center));
            if (blocked) end = Vector2.Lerp(start, end, blockedArcReach);
            arc.gameObject.SetActive(true);

            float charging = Mathf.Max(MinimumTime, chargeDuration);
            float flicker = Mathf.Max(MinimumTime, flashInterval);
            float peakVoltage = 1f - Mathf.Exp(
                -charging / (float)ChargeModel.ChargeTimeConstant);
            float duration = charging + arcDuration + fadeDuration;
            int previousFlash = -1;
            bool dischargeStarted = false;
            for (float elapsed = 0f; elapsed < duration;
                elapsed += Time.unscaledDeltaTime)
            {
                charge.Reset();
                charge.Step(Mathf.Min(elapsed, charging), true);
                charge.Step(Mathf.Max(0f, elapsed - charging), false);
                float voltage = (float)charge.Voltage;
                chargeChanged(voltage / peakVoltage);
                if (elapsed >= charging && !dischargeStarted)
                {
                    dischargeStarted = true;
                    arcStarted();
                }
                int flash = Mathf.FloorToInt(elapsed / flicker);
                if (flash != previousFlash || elapsed < charging)
                {
                    arc.Draw(start, Vector2.Lerp(start, end,
                        elapsed < charging
                            ? voltage / peakVoltage : 1f), tint);
                    previousFlash = flash;
                }
                arc.canvasRenderer.SetAlpha(
                    Mathf.Clamp01(voltage / peakVoltage));
                yield return null;
            }
            chargeChanged(0f);
            ResetVisuals();
        }

        private void ResetVisuals()
        {
            charge.Reset();
            if (arc != null) arc.gameObject.SetActive(false);
        }

        private void OnDisable() => ResetVisuals();
    }
}
