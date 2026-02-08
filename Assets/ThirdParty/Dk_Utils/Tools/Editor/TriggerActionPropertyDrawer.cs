//using System.Collections.Generic;
//using System.Linq;
//using UnityEditor;
//using UnityEngine;
//using UnityEngine.UIElements;

//namespace Dk_Utils.UnityTools.Editor
//{
//    [CustomPropertyDrawer(typeof(TriggerAction), true)]
//    public class TriggerActionPropertyDrawer : OldComponentActionPropertyDrawer
//    {
//        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
//            hiddenProps.Add("name");
//            return base.CreatePropertyGUI(property);
//        }
//        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
//            EditorGUI.BeginProperty(position, label, property);

//            Rect fieldRect = position;
//            fieldRect.height = EditorGUIUtility.singleLineHeight;

//            SerializedProperty nameProperty = property.FindPropertyRelative("name");

//            if (property.isExpanded = EditorGUI.Foldout(fieldRect, property.isExpanded, string.IsNullOrEmpty(nameProperty.stringValue) ? "Trigger Action" : nameProperty.stringValue)) {
//                fieldRect.y += fieldRect.height + EditorGUIUtility.standardVerticalSpacing;
//                EditorGUI.PropertyField(fieldRect, nameProperty, new GUIContent("Name"), true);
//                fieldRect = DrawComponentSelectionMenu(fieldRect, property);
//                fieldRect = DrawRestOfTheProps(fieldRect, property);
//            }


//            EditorGUI.EndProperty();
//        }

//        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
//            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
//            if (property.isExpanded) {
//                height += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing * 2;
//                height += GetComponentSelectionMenuHeight(property);
//                height += GetRestOfThePropsHeight(property);
//                height += GetParametersHeight(property);
//            }
//            return height;
//        }
//    }
//}