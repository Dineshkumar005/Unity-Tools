using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace Game.UI
{
    public class NotificationManager : MonoBehaviour
    {
        public enum ENotificationType
        {
            Info,
            Warning,
            Error,
            Success
        }

        [Header("Notification Settings")]
        [SerializeField] private GameObject notificationPrefab;
        [SerializeField] private float notificationDuration = 3f;
        [SerializeField] private float notificationFadeDuration = 1f;

        [Header("Customize View")]
        [SerializeField] private Color infoColor = Color.white;
        [SerializeField] private Color successColor = Color.green;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color errorColor = Color.red;
        [SerializeField] private int maxNotifications = 5;
        [SerializeField] private Vector2 notificationOffset = new Vector2(0, 10);


        private List<GameObject> notifications = new List<GameObject>();
        private List<Coroutine> notifiers = new List<Coroutine>();
        private Canvas canvas;

        public static NotificationManager Instance { get; private set; }

        private void Awake() {
            if (Instance == null) {
                Instance = this;
                InitializeCanvas();

            }
            else {
                Destroy(gameObject);
            }
        }

        private void InitializeCanvas() {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null) {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;

                CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
                canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasScaler.referenceResolution = new Vector2(Screen.width, Screen.height);

                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        public void ShowNotification(string message, ENotificationType notificationType = ENotificationType.Info) {
            GameObject notificationObject = Instantiate(notificationPrefab, transform);
            TMP_Text text = notificationObject.GetComponent<TMP_Text>();

            text.text = message;

            switch (notificationType) {
                case ENotificationType.Info:
                    text.color = infoColor;
                    break;
                case ENotificationType.Warning:
                    text.color = warningColor;
                    break;
                case ENotificationType.Error:
                    text.color = errorColor;
                    break;
                case ENotificationType.Success:
                    text.color = successColor;
                    break;
            }

            notifications.Add(notificationObject);
            notifiers.Add(StartCoroutine("ShowNotificationCoroutine", text));

        }

        private IEnumerator ShowNotificationCoroutine(TMP_Text text) {

            if (notifications.Count > maxNotifications) {
                Destroy(notifications[0]);
                notifications.RemoveAt(0);
                StopCoroutine(notifiers[0]);
                notifiers.RemoveAt(0);
            }


            for (int i = 0; i < notifications.Count; i++) {
                notifications[i].transform.localPosition += new Vector3(notificationOffset.x, text.preferredHeight + notificationOffset.y, 0);
            }
            Color color = text.color;

            float timer = 0f;

            yield return new WaitForSeconds(notificationDuration);

            while (timer < notificationFadeDuration) {
                timer += Time.deltaTime;

                color.a = Mathf.Lerp(1, 0, timer / notificationFadeDuration);
                text.color = color;

                yield return null;
            }

            notifiers.Remove(notifiers[0]);
            notifications.Remove(text.gameObject);
            Destroy(text.gameObject);
            yield return null;
        }
    }
}