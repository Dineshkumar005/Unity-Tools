using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inputs.Editor
{
    [CustomPropertyDrawer(typeof(InputActionMapContainer))]
    public class InputActionMapContainerPropertyDrawer : PropertyDrawer
    {
        private const string name = "name";
        private const string actions = "actions";
        private const float customSpacing = 5f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();

            var rect = position;
            rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            Rect bgRect = rect;
            bgRect.height = GetPropertyHeight(property, label) - EditorGUIUtility.standardVerticalSpacing;

            EditorGUI.DrawRect(rect, new Color(0.1f, 0.1f, 0.1f, 0.65f));
            EditorGUI.DrawRect(bgRect, new Color(0.1f, 0.1f, 0.1f, 0.5f));
            GUI.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 1);


            if (property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, property.displayName, true)) {
                rect.x += customSpacing;
                rect.width -= customSpacing;
                DrawActions(rect, property.FindPropertyRelative(actions));
            }

            EditorGUI.EndChangeCheck();
            EditorGUI.EndProperty();
        }

        private Rect DrawActions(Rect rect, SerializedProperty actionsProperty) {
            if (actionsProperty == null || actionsProperty.arraySize <= 0) {
                return rect;
            }

            bool isFirst = true;
            float horizontalSpacing = 50;

            int actionPropertiesCount = 0;
            SerializedProperty iterator = actionsProperty.GetArrayElementAtIndex(0).Copy();
            SerializedProperty end = iterator.GetEndProperty();
            iterator.NextVisible(true);

            while (!SerializedProperty.EqualContents(iterator, end)) {
                if (iterator.name != name) {
                    actionPropertiesCount++;
                }
                iterator.NextVisible(false);
            }

            horizontalSpacing = (rect.width - customSpacing * (actionPropertiesCount + 2)) / (actionPropertiesCount + 1);




            for (int i = 0; i < actionsProperty.arraySize; i++) {
                rect.y += rect.height + EditorGUIUtility.standardVerticalSpacing;

                var actionProperty = actionsProperty.GetArrayElementAtIndex(i);

                if (actionProperty != null) {
                    iterator = actionProperty.Copy();
                    end = iterator.GetEndProperty();
                    iterator.NextVisible(true);

                    if (isFirst) {
                        isFirst = false;

                        Rect headerRect = rect;
                        headerRect.width = horizontalSpacing;
                        headerRect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;


                        Rect actionRect = rect;
                        actionRect.width = horizontalSpacing;
                        actionRect.y += headerRect.height;
                        actionRect.height = EditorGUIUtility.singleLineHeight;


                        var actionNameProperty = actionProperty.FindPropertyRelative(name);

                        EditorGUI.LabelField(headerRect, new GUIContent(actionNameProperty.displayName ,actionNameProperty.displayName), EditorStyles.boldLabel);
                        EditorGUI.LabelField(actionRect, actionNameProperty.stringValue);

                        while (!SerializedProperty.EqualContents(iterator, end)) {
                            headerRect.x += headerRect.width + customSpacing;
                            EditorGUI.LabelField(headerRect, iterator.displayName, EditorStyles.boldLabel);

                            actionRect.height = Mathf.Max(actionRect.height, EditorGUI.GetPropertyHeight(iterator, true));
                            actionRect.x += actionRect.width + customSpacing;
                            EditorGUI.PropertyField(actionRect, iterator, GUIContent.none, true);
                            iterator.NextVisible(false);
                        }

                        rect.height = headerRect.height + actionRect.height;
                    }
                    else {
                        var actionNameProperty = actionProperty.FindPropertyRelative(name);

                        Rect actionRect = rect;
                        actionRect.width = horizontalSpacing;
                        actionRect.height = EditorGUIUtility.singleLineHeight;

                        EditorGUI.LabelField(actionRect, actionNameProperty.stringValue);

                        while (!SerializedProperty.EqualContents(iterator, end)) {
                            actionRect.height = Mathf.Max(actionRect.height, EditorGUI.GetPropertyHeight(iterator, true));

                            actionRect.x += actionRect.width + customSpacing;
                            EditorGUI.PropertyField(actionRect, iterator, GUIContent.none, true);


                            iterator.NextVisible(false);
                        }

                        rect.height = actionRect.height;
                    }

                }

            }


            return rect;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            if (property.isExpanded) {

                SerializedProperty iterator = property.Copy();
                SerializedProperty end = iterator.GetEndProperty();
                iterator.NextVisible(true);

                while (!SerializedProperty.EqualContents(iterator, end)) {
                    if (iterator.name != name) {
                        if (iterator.name == actions) {
                            height += (iterator.arraySize + 1) * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
                        }
                        else {
                            height += EditorGUI.GetPropertyHeight(iterator, true) + EditorGUIUtility.standardVerticalSpacing;
                        }
                    }
                    iterator.NextVisible(false);
                }
            }
            return height + 5;
        }
    }
}