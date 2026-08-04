//using Dk_Utils.EditorTools;
//using System.Collections.Generic;
//using System.Linq;
//using UnityEditor;
//using UnityEngine;
//using UnityEngine.UIElements;

//namespace Dk_Utils.Stats.EditorTools
//{
//    [CustomEditor(typeof(StatsManager))]
//    public class StatsManagerEditor : Editor
//    {
//        private SerializedProperty statsProperty;
//        private StatsManager statsManager;
//        private int currentStat = 0;
//        public bool viewStatInfo = false;
//        private int currentModifier = 0;
//        public bool showModifiers = false;
//        SerializedProperty statModifiersProperty;

//        private int selectedTab = 0; // Tracks the currently selected tab
//        private string[] tabs = { "Stats Info", "Modifiers Info" }; // Tab names

//        private string[] statInfoProperties = { "name", "baseValue", "clamped", "minValue", "maxValue" };


//        private void OnEnable() {
//            statsManager = (StatsManager)target;

//            statsProperty = serializedObject.FindProperty("stats");
//        }

//        public override void OnInspectorGUI() {
//            EditorGUILayout.LabelField("Stats Manager", EditorStyles.boldLabel);
//            if (!Application.isPlaying) {
//                DrawDefaultInspector();
//                return;
//            }

//            EditorGUI.BeginChangeCheck();
//            serializedObject.Update();
//            EditorGUILayout.Space();


//            // Draw Tabs
//            selectedTab = GUILayout.Toolbar(selectedTab, tabs);

//            EditorGUILayout.Space();

//            // Handle Tab Content
//            switch (selectedTab) {
//                case 0: // Stats Info Tab
//                    DrawDefault();
//                    break;

//                case 1:
//                    DrawStatModifierInfo();
//                    break;
//            }

//            EditorGUI.EndChangeCheck();
//        }

//        public void DrawDefault() {
//            if (statsProperty.arraySize == 0) {
//                EditorGUILayout.LabelField("No stats found in this GameObject.");
//            }
//            else {
//                EditorGUILayout.LabelField("Stats Count: " + statsManager.Stats.Count);

//                if (currentStat >= statsProperty.arraySize) {
//                    currentStat = 0;
//                }

//                string currentStatName = statsProperty.GetArrayElementAtIndex(currentStat)?.FindPropertyRelative("name").stringValue ?? "Select Stat";

//                if (EditorGUILayout.DropdownButton(new GUIContent(currentStatName), FocusType.Passive)) {

//                    CustomPickerWindow customPickerWindow = new CustomPickerWindow();

//                    for (int i = 0; i < statsProperty.arraySize; i++) {
//                        string statName = statsProperty.GetArrayElementAtIndex(i)?.FindPropertyRelative("name").stringValue;
//                        int index = i;
//                        customPickerWindow.AddItem(statName, () => {
//                            currentStat = index;
//                        });
//                    }

//                    customPickerWindow.Show(GUILayoutUtility.GetLastRect(), "Select Stat");
//                }

//                SerializedProperty currentStatProperty = statsProperty.GetArrayElementAtIndex(currentStat);


//                statModifiersProperty = currentStatProperty.FindPropertyRelative("statModifiers");
//                EditorGUILayout.LabelField("Stats Modifiers Count = " + statModifiersProperty.arraySize);

//                EditorGUILayout.Space();
//                if (GUILayout.Button(viewStatInfo ? "Hide State Info" : "View State Info")) {
//                    viewStatInfo = !viewStatInfo;
//                }




//                if (viewStatInfo) {
//                    if (currentStatProperty != null) {
//                        EditorGUILayout.Space();

//                        EditorGUI.BeginChangeCheck();

//                        SerializedProperty isDynamicProp = currentStatProperty.FindPropertyRelative("isDynamic");
//                        SerializedProperty currentValProp = currentStatProperty.FindPropertyRelative("_currentValue");

//                        GUI.enabled = isDynamicProp.boolValue;
//                        EditorGUILayout.PropertyField(currentValProp);
//                        GUI.enabled = true;

//                        foreach (string propertyName in statInfoProperties) {
//                            SerializedProperty property = currentStatProperty.FindPropertyRelative(propertyName);
//                            if (property != null) {
//                                EditorGUILayout.PropertyField(property);
//                            }
//                        }
//                        EditorGUILayout.PropertyField(isDynamicProp);

//                        if (EditorGUI.EndChangeCheck()) {
//                            serializedObject.ApplyModifiedProperties();
//                        }
//                    }
//                }
//            }
//        }

//        public void DrawStatModifierInfo() {
//            if (statsProperty.arraySize == 0) {
//                EditorGUILayout.LabelField("No stats found in this GameObject.");
//            }
//            else if (currentStat >= statsProperty.arraySize) {
//                currentStat = 0;
//            }

//            if (currentModifier < 0 || currentModifier >= statModifiersProperty.arraySize) {
//                currentModifier = Mathf.Max(0, statModifiersProperty.arraySize - 1);
//            }

//            EditorGUILayout.LabelField("Stats Modifiers Count = " + statModifiersProperty.arraySize);
//            if (statModifiersProperty.arraySize > 0) {
//                if(currentModifier > statModifiersProperty.arraySize) {
//                    currentModifier = 0;
//                }

//                string currentModifierName = statModifiersProperty.GetArrayElementAtIndex(currentModifier)?.displayName ?? "Select StatModifier";
//                if (EditorGUILayout.DropdownButton(new GUIContent(currentModifierName), FocusType.Passive)) {
//                    CustomPickerWindow customPickerWindow = new CustomPickerWindow();

//                    for (int i = 0; i < statModifiersProperty.arraySize; i++) {
//                        string statModifierName = statModifiersProperty.GetArrayElementAtIndex(i).displayName;
//                        int index = i;
//                        customPickerWindow.AddItem(statModifierName, () => {
//                            currentModifier = index;
//                        });
//                    }

//                    customPickerWindow.Show(GUILayoutUtility.GetLastRect(), "Select Stat");
//                }

//                EditorGUILayout.Space();

//                EditorGUILayout.PropertyField(statModifiersProperty.GetArrayElementAtIndex(currentModifier));
//            }
//            else {
//                EditorGUILayout.LabelField("No stat modifiers found!");
//            }
//        }
//    }
//}