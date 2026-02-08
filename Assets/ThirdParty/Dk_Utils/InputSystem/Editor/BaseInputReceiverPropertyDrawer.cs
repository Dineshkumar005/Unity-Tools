using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using System;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Dk_Utils.Inputs
{

    //[CustomPropertyDrawer(typeof(InputReceiverBase<>), true)]
    public class BaseInputReceiverPropertyDrawer : PropertyDrawer
    {
        private static readonly string[] inputTypeOptions =
        {
            "Action",
            "Receive From Event Channel"
        };

        private static readonly string[] editModeOptions =
        {
            "Using InputActionAsset",
            "Manual",
        };

        private readonly string[] actionFoldedFields = new string[] { "action", "bufferedInput" };
        private readonly string[] eventChannelFoldedFields = new string[] { "actionMapName", "actionName", "eventChannel" };


        private Dictionary<string, SerializedProperty> actionProperties = new Dictionary<string, SerializedProperty>();
        private Dictionary<string, SerializedProperty> eventChannelProperties = new Dictionary<string, SerializedProperty>();

        private SerializedProperty useAction;

        private bool isExtended = false;
        private bool inEditMode = false;
        private bool editUsingInputActionAsset = true;

        Dictionary<string, string> typeMappings = new Dictionary<string, string> {
            { "Single", "float" },
            { "Boolean", "bool" },
            { "Int32", "int" },
        };

        private InputActionAsset inputActionAsset;
        private string[] actionMapNames;
        private string[] actionNames;

        private int selectedActionMapIndex = -1;
        private int selectedActionIndex = -1;

        private bool isMessageVisible = false;
        private string message;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            float y = position.y;
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            // Start iterator at first child
            SerializedProperty iterator = property.Copy();
            SerializedProperty end = iterator.GetEndProperty();
            iterator.NextVisible(true); // skip the parent itself

            Rect rect = position;
            rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;




            if (isExtended = EditorGUI.BeginFoldoutHeaderGroup(rect, isExtended, label)) {

                useAction = property.FindPropertyRelative("useAction");


                EditorGUI.indentLevel++;

                rect.y += rect.height;
                rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                useAction.boolValue = EditorGUI.Popup(rect, "Input Type", useAction.boolValue ? 0 : 1, inputTypeOptions) == 0;
                

                Rect backgroundRect = rect;
                backgroundRect.y += rect.height;
                backgroundRect.height = 0;

                if (useAction.boolValue) {

                    foreach (var propName in actionFoldedFields) {
                        if (!actionProperties.ContainsKey(propName))
                            actionProperties.Add(propName, property.FindPropertyRelative(propName));
                    }
                    backgroundRect.height += GetPropertyHeight(actionProperties.Values);
                    EditorGUI.DrawRect(backgroundRect, new Color(0.2f, 0.2f, 0.2f));


                    foreach (var prop in actionProperties.Values) {
                        rect.y += rect.height;
                        rect.height = EditorGUI.GetPropertyHeight(prop, true) + EditorGUIUtility.standardVerticalSpacing;
                        EditorGUI.PropertyField(rect, prop, true);
                    }
                }
                else {
                    foreach (var propName in eventChannelFoldedFields) {
                        if (!eventChannelProperties.ContainsKey(propName))
                            eventChannelProperties.Add(propName, property.FindPropertyRelative(propName));
                    }
                    backgroundRect.height += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing * 2;

                    backgroundRect.height += GetPropertyHeight(eventChannelProperties.Values);
                    EditorGUI.DrawRect(backgroundRect, new Color(0.2f, 0.2f, 0.2f));

                    if (inEditMode) {
                        rect.y += rect.height;
                        rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                        editUsingInputActionAsset = EditorGUI.Popup(rect, "Edit Mode", editUsingInputActionAsset ? 0 : 1, editModeOptions) == 0;

                        if (editUsingInputActionAsset) {
                            rect.y += rect.height;
                            rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                            inputActionAsset = EditorGUI.ObjectField(rect, "Input Action Asset", inputActionAsset, typeof(InputActionAsset), false) as InputActionAsset;

                        }
                    }

                    if (!inEditMode || (!editUsingInputActionAsset || inputActionAsset == null)) {
                        EditorGUI.BeginDisabledGroup(!inEditMode || editUsingInputActionAsset);
                        rect.y += rect.height;
                        rect.height = EditorGUI.GetPropertyHeight(eventChannelProperties[eventChannelFoldedFields[0]]) + EditorGUIUtility.standardVerticalSpacing;
                        EditorGUI.PropertyField(rect, eventChannelProperties[eventChannelFoldedFields[0]]);

                        rect.y += rect.height;
                        rect.height = EditorGUI.GetPropertyHeight(eventChannelProperties[eventChannelFoldedFields[1]]) + EditorGUIUtility.standardVerticalSpacing;
                        EditorGUI.PropertyField(rect, eventChannelProperties[eventChannelFoldedFields[1]]);

                        EditorGUI.EndDisabledGroup();
                    }
                    else {
                        if (selectedActionMapIndex == -1) {
                            int actionMapIndex = inputActionAsset.actionMaps.IndexOf((x) => x.name == eventChannelProperties[eventChannelFoldedFields[0]].stringValue);
                            actionMapNames = new string[inputActionAsset.actionMaps.Count];
                            for(int i = 0; i < actionMapNames.Length; i++) {
                                actionMapNames[i] = inputActionAsset.actionMaps[i].name;
                            }

                            selectedActionMapIndex = actionMapIndex == -1 ? 0 : actionMapIndex;
                            selectedActionIndex = -1;
                        }

                        rect.y += rect.height;
                        rect.height = EditorGUI.GetPropertyHeight(eventChannelProperties[eventChannelFoldedFields[1]]) + EditorGUIUtility.standardVerticalSpacing;
                        selectedActionMapIndex = EditorGUI.Popup(rect, "Action Map Name", selectedActionMapIndex, actionMapNames);


                        if (selectedActionIndex == -1) {
                            int actionIndex = inputActionAsset.actionMaps.IndexOf((x) => x.name == eventChannelProperties[eventChannelFoldedFields[0]].stringValue);
                            actionNames = new string[inputActionAsset.actionMaps[selectedActionMapIndex].actions.Count];
                            for (int i = 0; i < actionNames.Length; i++) {
                                actionNames[i] = inputActionAsset.actionMaps[selectedActionMapIndex].actions[i].name;
                            }

                            selectedActionIndex = actionIndex == -1 ? 0 : actionIndex;
                        }

                        rect.y += rect.height;
                        rect.height = EditorGUI.GetPropertyHeight(eventChannelProperties[eventChannelFoldedFields[1]]) + EditorGUIUtility.standardVerticalSpacing;
                        selectedActionIndex = EditorGUI.Popup(rect, "Action Name", selectedActionIndex, actionNames);
                    }


                    rect.y += rect.height;
                    rect.height = EditorGUI.GetPropertyHeight(eventChannelProperties[eventChannelFoldedFields[2]]) + EditorGUIUtility.standardVerticalSpacing;

                    EditorGUI.PropertyField(rect, eventChannelProperties[eventChannelFoldedFields[2]]);
                    if (inEditMode) {

                        if (isMessageVisible) {
                            rect.y += rect.height;
                            rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                            EditorGUI.LabelField(rect, message);
                        }

                        EditorGUI.BeginDisabledGroup(!(!editUsingInputActionAsset || inputActionAsset != null));

                        rect.y += rect.height;
                        rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                        if (GUI.Button(rect, "Save")){

                            if (editUsingInputActionAsset) {
                                InputReceiver inputReceiver = GetTargetObjectOfProperty(property) as InputReceiver;

                                string inputType = inputReceiver.GetInputType().ToString().Split('.').Last();
                                if (typeMappings.ContainsKey(inputType)) {
                                    inputType = typeMappings[inputType];
                                }

                                InputAction inputAction = inputActionAsset.actionMaps[selectedActionMapIndex].actions[selectedActionIndex];
                                string currentActionExpectedControlType = inputAction.expectedControlType;

                                if (inputType == currentActionExpectedControlType) {
                                    inEditMode = false;
                                    isMessageVisible = false;

                                    eventChannelProperties[eventChannelFoldedFields[0]].stringValue = inputActionAsset.actionMaps[selectedActionMapIndex].name;
                                    eventChannelProperties[eventChannelFoldedFields[1]].stringValue = inputActionAsset.actionMaps[selectedActionMapIndex].actions[selectedActionIndex].name;
                                }
                                else {
                                    isMessageVisible = true;
                                    message = $"Error : cannot convert from {currentActionExpectedControlType} to {inputType}";
                                }
                            }
                            else {
                                inEditMode = false;
                            }
                        }
                        EditorGUI.EndDisabledGroup();
                    }
                    
                    rect.y += rect.height;
                    rect.height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                    if (GUI.Button(rect, inEditMode ? "Cancel" : "Edit")) {
                        inEditMode = !inEditMode;
                        isMessageVisible = false;
                    }
                }

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndFoldoutHeaderGroup();

            EditorGUI.indentLevel++;
            rect = DrawRestOfTheProperties(rect, property);
            EditorGUI.indentLevel--;

            EditorGUI.EndProperty();
        }

        private object GetTargetObjectOfProperty(SerializedProperty property) {
            if (property == null) return null;

            string[] path = property.propertyPath.Split('.');
            object obj = property.serializedObject.targetObject;

            foreach (string part in path) {
                if (part == "Array") {
                    int startIndex = part.IndexOf("[") + 1;
                    int endIndex = part.IndexOf("]");
                    int index = int.Parse(part.Substring(startIndex, endIndex - startIndex));
                    obj = (obj as System.Collections.IList)[index];
                }
                else {
                    FieldInfo field = obj.GetType().GetField(part, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (field == null) return null;
                    obj = field.GetValue(obj);
                }
            }

            return obj;
        }

        private Rect DrawRestOfTheProperties(Rect rect, SerializedProperty property) {

            var iterator = property.Copy();
            var end = property.GetEndProperty();

            iterator.NextVisible(true);

            while (!SerializedProperty.EqualContents(iterator,  end)) {
                if(actionFoldedFields.Contains(iterator.name) || eventChannelFoldedFields.Contains(iterator.name) || iterator.name == "useAction") {
                    iterator.NextVisible(false);
                    continue;
                }


                rect.y += rect.height;
                rect.height = EditorGUI.GetPropertyHeight(iterator, true) + EditorGUIUtility.standardVerticalSpacing;
                EditorGUI.PropertyField(rect, iterator, true);
                    
                iterator.NextVisible(false);
            }


            return rect;
        }

        public float GetPropertyHeight(IEnumerable<SerializedProperty> properties) {
            float height = 0;
            foreach(var property in properties) {
                height += EditorGUI.GetPropertyHeight(property);
            }
            return height;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {

            float spacing = EditorGUIUtility.standardVerticalSpacing;
            float totalHeight = 0;

            SerializedProperty iterator = property.Copy();
            SerializedProperty end = iterator.GetEndProperty();
            iterator.NextVisible(true); // skip self

            bool useAction = property.FindPropertyRelative("useAction").boolValue;

            while (!SerializedProperty.EqualContents(iterator, end)) {
                bool isFoldedEventChannel = eventChannelFoldedFields.Contains(iterator.name);
                bool isFoldedAction = !isFoldedEventChannel && actionFoldedFields.Contains(iterator.name);

                if (isFoldedEventChannel || isFoldedAction) {
                    if (isExtended) {
                        if (useAction) {
                            if(isFoldedAction) {
                                totalHeight += EditorGUI.GetPropertyHeight(iterator, true) + spacing;
                            }
                        }
                        else {
                            if (isFoldedEventChannel) {
                                totalHeight += EditorGUI.GetPropertyHeight(iterator, true) + spacing;
                            }
                        }
                    }
                }
                else {
                    totalHeight += EditorGUI.GetPropertyHeight(iterator, true) + spacing;
                }

                iterator.NextVisible(false);
            }

            if (isExtended) {
                totalHeight += EditorGUIUtility.singleLineHeight + spacing * 4;

                if (!useAction) {
                    totalHeight += EditorGUIUtility.singleLineHeight + spacing * 2;

                    if (inEditMode) {
                        totalHeight += (EditorGUIUtility.singleLineHeight + spacing) * 2;

                        if (editUsingInputActionAsset) {
                            totalHeight += EditorGUIUtility.singleLineHeight + spacing;
                        }

                        if (isMessageVisible) {
                            totalHeight += EditorGUIUtility.singleLineHeight + spacing;
                        }
                    }
                }
            }

            return totalHeight;
        }
    }
}