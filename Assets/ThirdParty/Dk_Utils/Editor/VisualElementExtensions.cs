using Dk_Utils.EditorTool;
using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {
    public static class VisualElementExtensions {

        private const string TRACKER_NAME = "PropertyTracker";

        public static void AddTracker(this VisualElement element, SerializedProperty property, Action<SerializedProperty> callback = null) {
            RemoveTracker(element);

            var tracker = new VisualElement();
            tracker.name = TRACKER_NAME;

            EventCallback<AttachToPanelEvent> attachEvent = e => tracker.TrackPropertyValue(property, callback);
            tracker.RegisterCallback(attachEvent);
            tracker.userData = attachEvent;

            tracker.style.display = DisplayStyle.None;
            element.Add(tracker);
        }

        public static void AddTracker(this VisualElement element, SerializedObject obj ,Action<SerializedObject> callback = null) {
            RemoveTracker(element);

            var tracker = new VisualElement();
            tracker.name = TRACKER_NAME;

            EventCallback<AttachToPanelEvent> attachEvent = e => element.TrackSerializedObjectValue(obj, _ => callback?.Invoke(obj));
            tracker.RegisterCallback(attachEvent);
            tracker.userData = attachEvent;

            tracker.style.display = DisplayStyle.Flex;
            tracker.style.flexGrow = 1;
            tracker.style.flexShrink = 1;

            element.Add(tracker);
        }

        public static void RemoveTracker(this VisualElement element) {
            var existingTracker = element.Q<VisualElement>(TRACKER_NAME);
            if (existingTracker != null) {
                existingTracker.RemoveFromHierarchy();
                if(existingTracker.userData is EventCallback<AttachToPanelEvent> attachEvent) {
                    existingTracker.UnregisterCallback(attachEvent);
                    existingTracker.userData = null;
                }
            }
        }

        public static Button CreateButton(string name, string bg_name = null) {
            Button button = new Button();
            button.name = name;

            button.style.width = 18;
            button.style.height = 18;

            button.style.SetPadding(0, 0, 0, 0);
            button.style.SetMargin(1, 0, 1, 1);

            button.style.SetBorderRadius(3, 3, 3, 3);
            button.style.SetBorder(1, 1, 1, 1);
            var borderColor = new Color(0.1411765f, 0.1411765f, 0.1411765f, 1);
            button.style.SetBorderColor(borderColor, borderColor, borderColor, borderColor);

            button.style.justifyContent = Justify.Center;
            button.style.alignItems = Align.Center;

            if (bg_name != null) {
                VisualElement label = new VisualElement();
                label.name = "BG";
                label.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);
                label.style.width = 16;
                label.style.height = 16;
                button.Add(label);
            }

            return button;
        }
    }
}