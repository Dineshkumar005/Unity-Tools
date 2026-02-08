//using Dk_Utils.EditorTools;
//using System;
//using System.Collections.Generic;
//using UnityEditor;
//using UnityEngine;
//using System.Reflection;

//namespace Dk_Utils.UnityTools.Editor
//{
//    [CustomPropertyDrawer(typeof(ITriggerFilter2D), true)]
//    public class GenericTriggerFilter2DPropertyDrawer : PropertyDrawer
//    {
//        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
//            EditorGUI.BeginProperty(position, label, property);

//            Rect fieldRect = position;

            

//            if(property.managedReferenceValue != null) {
//                GUIContent fieldLabel = new GUIContent(ObjectNames.NicifyVariableName(property.managedReferenceValue.GetType().Name));
//                fieldRect.height = EditorGUI.GetPropertyHeight(property, fieldLabel, true);
//                EditorGUI.PropertyField(fieldRect, property, fieldLabel, true);
                
//                fieldRect.y += fieldRect.height + EditorGUIUtility.standardVerticalSpacing;
//                fieldRect.height = EditorGUIUtility.singleLineHeight;
//                if (property.isExpanded) {
//                    DrawChooseFilterButton(fieldRect, property);
//                }
//            }
//            else {
//                fieldRect.height = EditorGUIUtility.singleLineHeight;
//                DrawChooseFilterButton(fieldRect, property);
//            }
//            EditorGUI.EndProperty();
//        }

//        public void DrawChooseFilterButton(Rect position, SerializedProperty property) {
//            if (GUI.Button(position, "Choose Filter")) {
//                GenericMenu menu = new GenericMenu();
//                List<Type> types = GetAllTriggerFilters();
//                foreach (Type type in types) {
//                    menu.AddItem(new GUIContent(type.Name), false, () => {
//                        property.managedReferenceValue = Activator.CreateInstance(type);
//                        property.serializedObject.ApplyModifiedProperties();
//                    });
//                }
//                menu.ShowAsContext();
//            }
//        }

//        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
//            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
//            if (property.managedReferenceValue != null) {
//                if(property.isExpanded) {
//                    height += EditorGUI.GetPropertyHeight(property, label, true);
//                    height += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
//                }
//            }
//            return height;
//        }

//        public List<Type> GetAllTriggerFilters() {
//            List<Type> types = new List<Type>();

//            Type targetType = typeof(Dk_Utils.UnityTools.ITriggerFilter2D);
//            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

//            foreach (Assembly assembly in assemblies) {
//                foreach (Type type in assembly.GetTypes()) {
//                    if (targetType.IsAssignableFrom(type) && !type.IsAbstract && targetType != type) {
//                        types.Add(type);
//                    }
//                }
//            }
//            return types;
//        }
//    }
//}
//using Dk_Utils.EditorTools;
//using System;
//using System.Collections.Generic;
//using UnityEditor;
//using UnityEngine;
//using System.Reflection;

//namespace Dk_Utils.UnityTools.Editor
//{
//    [CustomPropertyDrawer(typeof(ITriggerFilter2D), true)]
//    public class GenericTriggerFilter2DPropertyDrawer : PropertyDrawer
//    {
//        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
//            EditorGUI.BeginProperty(position, label, property);

//            Rect fieldRect = position;

            

//            if(property.managedReferenceValue != null) {
//                GUIContent fieldLabel = new GUIContent(ObjectNames.NicifyVariableName(property.managedReferenceValue.GetType().Name));
//                fieldRect.height = EditorGUI.GetPropertyHeight(property, fieldLabel, true);
//                EditorGUI.PropertyField(fieldRect, property, fieldLabel, true);
                
//                fieldRect.y += fieldRect.height + EditorGUIUtility.standardVerticalSpacing;
//                fieldRect.height = EditorGUIUtility.singleLineHeight;
//                if (property.isExpanded) {
//                    DrawChooseFilterButton(fieldRect, property);
//                }
//            }
//            else {
//                fieldRect.height = EditorGUIUtility.singleLineHeight;
//                DrawChooseFilterButton(fieldRect, property);
//            }
//            EditorGUI.EndProperty();
//        }

//        public void DrawChooseFilterButton(Rect position, SerializedProperty property) {
//            if (GUI.Button(position, "Choose Filter")) {
//                GenericMenu menu = new GenericMenu();
//                List<Type> types = GetAllTriggerFilters();
//                foreach (Type type in types) {
//                    menu.AddItem(new GUIContent(type.Name), false, () => {
//                        property.managedReferenceValue = Activator.CreateInstance(type);
//                        property.serializedObject.ApplyModifiedProperties();
//                    });
//                }
//                menu.ShowAsContext();
//            }
//        }

//        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
//            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
//            if (property.managedReferenceValue != null) {
//                if(property.isExpanded) {
//                    height += EditorGUI.GetPropertyHeight(property, label, true);
//                    height += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
//                }
//            }
//            return height;
//        }

//        public List<Type> GetAllTriggerFilters() {
//            List<Type> types = new List<Type>();

//            Type targetType = typeof(Dk_Utils.UnityTools.ITriggerFilter2D);
//            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

//            foreach (Assembly assembly in assemblies) {
//                foreach (Type type in assembly.GetTypes()) {
//                    if (targetType.IsAssignableFrom(type) && !type.IsAbstract && targetType != type) {
//                        types.Add(type);
//                    }
//                }
//            }
//            return types;
//        }
//    }
//}