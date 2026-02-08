using Dk_Utils.EditorTool;
using Dk_Utils.SaveSystem.Examples;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.SceneManagement.Editor {
    [CustomPropertyDrawer(typeof(BaseScene), true)]
    public class BaseScenePropertyDrawer : PropertyDrawer {

        private ObjectField assetField;
        private TextField guidField;


        private SerializedProperty guidProp;
        private SerializedProperty nameProp;
        private SerializedProperty useAddressablesProp;
        private SerializedProperty addressablesPathProp;

        private Label assetWarningLabel;

        private SerializedProperty property;

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            this.property = property;

            VisualElement sceneInfo = new VisualElement();

            PropertyField propertyField = new PropertyField(property);


            assetField = new ObjectField("Scene") {
                objectType = typeof(SceneAsset)
            };


            sceneInfo.Add(assetField);
            assetWarningLabel = new Label {
                style = {
                    fontSize = 10,
                    unityFontStyleAndWeight = FontStyle.Italic,
                    color = Color.red
                }
            };
            sceneInfo.Add(assetWarningLabel);


            guidProp = property.FindPropertyRelative("guid");
            nameProp = property.FindPropertyRelative("name");
            useAddressablesProp = property.FindPropertyRelative("useAddressables");
            addressablesPathProp = property.FindPropertyRelative("addressablesPath");

            UpdateWithGUID();

            assetField.RegisterValueChangedCallback(
                (callback) => UpdateWithSceneAsset()
            );


            propertyField.RegisterCallbackOnce<GeometryChangedEvent>(
                (callback) => {
                    guidField = propertyField.Query<TextField>().Where(f => f.bindingPath == guidProp.propertyPath).Build().First();
                    guidField.RegisterValueChangedCallback(
                        (callback) => {
                            UpdateWithGUID();
                        }
                    );
                    guidField.style.display = DisplayStyle.None;

                    var useAddreassablesField = propertyField.Query<Toggle>().Where(f => f.bindingPath == useAddressablesProp.propertyPath).Build().First();
                    useAddreassablesField.RegisterValueChangedCallback(
                        (callback) => {
                            UpdateWarnings();
                        }
                    );

                    if (propertyField.childCount > 0) {
                        var container = propertyField.Q<Foldout>().Q<VisualElement>("unity-content");

                        // Insert visual as the first child if not already added
                        if (container != null && sceneInfo.parent != container) {
                            container.Insert(0, sceneInfo); // Insert at index 0 (top)
                        }
                    }
                }
            );

            return propertyField;
        }

        public void UpdateWithGUID() {
            SceneAsset asset = null;
            string path = AssetDatabase.GUIDToAssetPath(guidProp.stringValue);
            if (!string.IsNullOrEmpty(path)) {

                asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);

                if(asset != null) {
                    nameProp.stringValue = asset.name;
                    addressablesPathProp.stringValue = useAddressablesProp.boolValue ? AddressablesHelper.GetAddressablePathFromAssetPath(path) : string.Empty;

                    return;
                }
            }
            assetField.SetValueWithoutNotify(asset);
            nameProp.stringValue = string.Empty;
            addressablesPathProp.stringValue = null;

            UpdateWarnings();
            property.serializedObject.ApplyModifiedProperties();
        }

        public void UpdateWithSceneAsset() {
            var asset = assetField.value as SceneAsset;

            if(asset == null) {
                guidField.SetValueWithoutNotify(string.Empty);
                nameProp.stringValue = string.Empty;
                addressablesPathProp.stringValue = string.Empty;
            }
            else {
                string path = AssetDatabase.GetAssetPath(asset);

                guidProp.stringValue = AssetDatabase.AssetPathToGUID(path);
                nameProp.stringValue = asset.name;
                addressablesPathProp.stringValue = useAddressablesProp.boolValue ? AddressablesHelper.GetAddressablePathFromAssetPath(path) : string.Empty;

            }

            UpdateWarnings();
            property.serializedObject.ApplyModifiedProperties();
        }

        public void UpdateWarnings() {
            assetWarningLabel.text = string.Empty;
            string path = AssetDatabase.GUIDToAssetPath(guidProp.stringValue);

            if(string.IsNullOrEmpty(path)) {
                return;
            }

            if (!SceneHelper.IsSceneInBuild(path)) {
                assetWarningLabel.text += "Scene is not in Build";
            }

            if (useAddressablesProp.boolValue) {
                string addressablesPath = AddressablesHelper.GetAddressablePathFromAssetPath(path);
                if (string.IsNullOrEmpty(addressablesPath)) {
                    if (!string.IsNullOrEmpty(assetWarningLabel.text)) {
                        assetWarningLabel.text += "\n";
                    }
                    assetWarningLabel.text += "Can't find addressable path.";
                }
            }
        }
    }
}
