using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {
    public static class VisualElementExtensions {

        private const string TRACKER_NAME = "PropertyTracker";

        internal class TrackerData<TEventType> where TEventType : EventBase<TEventType>, new() {
            public SerializedObject serializedObject;
            public string propertyPath;
            public EventCallback<TEventType> callback;

            public SerializedProperty GetProperty() {
                if (serializedObject == null || string.IsNullOrEmpty(propertyPath))
                    return null;

                serializedObject.UpdateIfRequiredOrScript();
                return serializedObject.FindProperty(propertyPath);
            }
        }


        public static void AddTracker(this VisualElement element, SerializedProperty property, Action<SerializedProperty> callback = null) {
            RemoveTracker(element);

            var tracker = new VisualElement();
            tracker.name = TRACKER_NAME;

            var trackerData = new TrackerData<AttachToPanelEvent> {
                serializedObject = property.serializedObject,
                propertyPath = property.propertyPath
            };

            EventCallback<AttachToPanelEvent> attachEvent = e => {
                if (!SerializedPropertyUtility.IsPropertyValid(property)) {
                    element.RemoveTracker();
                    return;
                }

                tracker.TrackPropertyValue(trackerData.GetProperty(), callback);
            };

            tracker.RegisterCallback(attachEvent);
            trackerData.callback = attachEvent;
            tracker.userData = trackerData; ;

            tracker.style.display = DisplayStyle.None;
            element.Add(tracker);
        }

        public static void AddTracker(this VisualElement element, SerializedObject obj, Action<SerializedObject> callback = null) {
            RemoveTracker(element);

            var tracker = new VisualElement();
            tracker.name = TRACKER_NAME;

            EventCallback<AttachToPanelEvent> attachEvent = e => element.TrackSerializedObjectValue(obj, _ => callback?.Invoke(obj));
            tracker.RegisterCallback(attachEvent);
            tracker.userData = attachEvent;

            tracker.style.display = DisplayStyle.Flex;
            element.Add(tracker);
        }

        public static void RemoveTracker(this VisualElement element) {
            var existingTracker = element.Q<VisualElement>(TRACKER_NAME);
            if (existingTracker != null) {
                existingTracker.RemoveFromHierarchy();
                if (existingTracker.userData is EventCallback<AttachToPanelEvent> attachEvent) {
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
            button.style.SetMargin(1, 0, 2, 1);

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
                label.style.width = 15;
                label.style.height = 15;
                label.style.flexShrink = 0;
                button.Add(label);
            }

            return button;
        }

        public static void ToggleInClassList(this VisualElement element, string className, bool enable) {
            var hasClass = element.ClassListContains(className);
            if (hasClass == enable) {
                return;
            }

            if (enable) {
                element.AddToClassList(className);
            }
            else {
                element.RemoveFromClassList(className);
            }
        }


        public static void Hide(this VisualElement element) {
            if (element != null) {
                element.style.display = DisplayStyle.None;
            }
        }

        public static void Show(this VisualElement element) {
            if (element != null) {
                element.style.display = DisplayStyle.Flex;
            }
        }

        public static void ToggleDisplayStyle(this VisualElement element, bool flex) {
            if (element != null) {
                element.style.display = flex ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }


        public static bool isVisible(this VisualElement element) {
            return element.style.display == DisplayStyle.Flex;
        }


        public static void RegisterCallbackSafe<T>(this VisualElement element, EventCallback<T> callback) where T : EventBase<T>, new() {
            element.RegisterCallback(callback);

            if (element.userData is not Dictionary<Type, object> dict) {
                dict = new Dictionary<Type, object>();
                element.userData = dict;
            }

            dict[typeof(T)] = callback;
        }

        public static void UnregisterCallbackSafe<T>(this VisualElement element) where T : EventBase<T>, new() {
            if (element.userData is Dictionary<Type, object> dict &&
                dict.TryGetValue(typeof(T), out var obj) &&
                obj is EventCallback<T> callback) {
                element.UnregisterCallback(callback);
                dict.Remove(typeof(T));
            }
        }
        public static void DrawPropertyDrawers(this VisualElement element, SerializedProperty property, Func<SerializedProperty, VisualElement> factory) {
            var iterator = property.Copy();
            var end = iterator.GetEndProperty();

            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                enterChildren = false;

                var field = factory?.Invoke(iterator);
                if(field != null) {
                    element.Add(field);
                }
            }
        }

        public static void DrawPropertyDrawers(this VisualElement element, SerializedObject serializedObject, Func<SerializedProperty, VisualElement> factory) {
            var iterator = serializedObject.GetIterator();
            var enterChildren = true;

            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;

                var field = factory?.Invoke(iterator);
                if (field != null) {
                    element.Add(field);
                }
            }
        }

        public static void DrawPropertyDrawersExcept(this VisualElement element, SerializedProperty property, params string[] excludedProperties) {
            var excluded = new HashSet<string>(excludedProperties);

            var iterator = property.Copy();
            var end = iterator.GetEndProperty();

            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                enterChildren = false;

                if (excluded.Contains(iterator.name))
                    continue;

                element.Add(new PropertyField(iterator.Copy()));
            }
        }

        public static void DrawPropertyDrawersFor(this VisualElement element, SerializedProperty property, bool originalOrder = true, params string[] properties) {
            var included = new HashSet<string>(properties);

            if (originalOrder) {
                var iterator = property.Copy();
                var end = iterator.GetEndProperty();

                bool enterChildren = true;

                while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                    enterChildren = false;

                    if (!included.Contains(iterator.name))
                        continue;

                    element.Add(new PropertyField(iterator.Copy()));
                }
            }
            else {
                foreach(var prop in included) {
                    DrawPropertyDrawer(element, property, prop);
                }
            }
        }

        public static void DrawPropertyDrawer(this VisualElement element, SerializedProperty property, string propertyName, bool enabled = true) {
            var targetProp = property.FindPropertyRelative(propertyName);
            if(targetProp == null) {
                return;
            }

            var field = new PropertyField(targetProp.Copy());
            field.SetEnabled(enabled);
            element.Add(field);
        }
    }
}