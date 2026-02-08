using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace Dk_Utils.UGUI
{

    public class ProgressBar : MonoBehaviour
    {
        public Image fillImage;
        public float minValue = 0f;
        public float maxValue = 1f;

        public float textValueMultiplier = 1;
        public TextMeshProUGUI text;
        public string format = "{0:F0}/{1:F0}";

        public bool interpolate = true;
        public float interpolateDuration = 0.5f;

        private Coroutine interpolateRoutine;

        public void SetValue(float oldValue, float newValue) {
            if (fillImage == null) {
                Debug.LogError("Fill Image is not assigned in the ProgressBar component.");
                return;
            }

            if (!interpolate) {
                float fillAmount = newValue / maxValue;
                fillImage.fillAmount = fillAmount;
            }
            else {
                if (interpolateRoutine != null) {
                    StopCoroutine(interpolateRoutine);
                }
                interpolateRoutine = StartCoroutine(Interpolate(newValue));
            }

        }

        public void SetValue(float value) {
            if (fillImage == null) {
                Debug.LogError("Fill Image is not assigned in the ProgressBar component.");
                return;
            }
            if (!interpolate) {
                float fillAmount = Mathf.Clamp01(value / maxValue);
                fillImage.fillAmount = fillAmount;
            }
            else {
                if (interpolateRoutine != null) {
                    StopCoroutine(interpolateRoutine);
                }
                interpolateRoutine = StartCoroutine(Interpolate(value));
            }
        }


        private IEnumerator Interpolate(float value) {
            float startFill = fillImage.fillAmount;
            float targetFill = Mathf.Clamp01(value / maxValue);
            float elapsed = 0f;

            while (elapsed < interpolateDuration) {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / interpolateDuration);
                fillImage.fillAmount = Mathf.Lerp(startFill, targetFill, t);

                if (text != null) {
                    try {
                        text.text = string.Format(format, fillImage.fillAmount * maxValue * textValueMultiplier, maxValue * textValueMultiplier);
                    }
                    catch (System.FormatException) {
                        Debug.Log("Text format is invalid");
                        text.text = $"{Mathf.RoundToInt(fillImage.fillAmount * maxValue)}/{Mathf.RoundToInt(maxValue)} Text format is invalid ";
                    }
                }
                yield return null;
            }
            fillImage.fillAmount = targetFill;
            text.text = string.Format(format, value * textValueMultiplier, maxValue * textValueMultiplier);
        }
    }
}