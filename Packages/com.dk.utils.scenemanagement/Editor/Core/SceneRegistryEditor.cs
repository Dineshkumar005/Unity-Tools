using Dk_Utils.Editor;
using Dk_Utils.Extensions;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.SceneManagement.Editor {

    [CustomEditor(typeof(SceneRegistry), true)]
    public partial class SceneRegistryEditor : UnityEditor.Editor {       
        public override VisualElement CreateInspectorGUI() {
            VisualElement root = new VisualElement();
            root.DrawPropertyDrawers(serializedObject, GetElements);
            return root;
        }

        private VisualElement GetElements(SerializedProperty targetProperty) {
            if (targetProperty.name == "sceneList") {
                var field = new GenericListField();
                field.allowAddOrRemove = false;
                field.makeCustomElement = MakeElement;
                field.bindCustomElement = BindElement;
                field.unbindCustomElement = UnbindElement;

                field.BindProperty(targetProperty);
                return field;
            }

            if(targetProperty.name == "m_Script") {
                var field = new PropertyField(targetProperty.Copy());
                field.SetEnabled(false);
                return field;
            }

            return new PropertyField(targetProperty.Copy());
        }

        private VisualElement MakeElement() {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;
            container.style.alignItems = Align.Center;
            container.style.SetPadding(2, 2, 2, 2);

            var assetField = new ObjectField();
            assetField.name = "AssetField";
            assetField.style.flexGrow = 1;
            assetField.SetEnabled(false);
            container.Add(assetField);

            var warningBtn = Dk_Utils.Editor.VisualElementExtensions.CreateButton("WarningButton", "console.warnicon.sml");
            warningBtn.name = "WarningButton";
            warningBtn.style.display = DisplayStyle.None;
            container.Add(warningBtn);

            var modeToggleBtn = Dk_Utils.Editor.VisualElementExtensions.CreateButton("ModeToggleBtn");
            modeToggleBtn.style.width = 30;
            container.Add(modeToggleBtn);

            return container;
        }

        private void BindElement(VisualElement element, SerializedProperty property) {
            var assetField = element.Q<ObjectField>("AssetField");
            var warningBtn = element.Q<Button>("WarningButton");
            var modeToggleBtn = element.Q<Button>("ModeToggleBtn");

            SerializedProperty sceneAssetProp = property.FindPropertyRelative("sceneAsset");
            SerializedProperty useAddressablesProp = property.FindPropertyRelative("useAddressables");

            modeToggleBtn.RegisterCallbackSafe<ClickEvent>(e => {
                if(useAddressablesProp == null) {
                    return;
                }

                useAddressablesProp.boolValue = !useAddressablesProp.boolValue;
                serializedObject.ApplyModifiedProperties();
            });

            assetField.BindProperty(sceneAssetProp);
            assetField.label = string.Empty;

            void RefreshWarningState() {
                property.serializedObject.Update();

                string warningText = string.Empty;
                System.Action fixAction = null;

                if (sceneAssetProp.objectReferenceValue != null) {
                    string path = AssetDatabase.GetAssetPath(sceneAssetProp.objectReferenceValue);

                    var buildScene = EditorBuildSettings.scenes.FirstOrDefault(s => s.path == path);
                    bool inBuildList = buildScene != null;
                    bool isEnabledInBuild = buildScene != null && buildScene.enabled;

                    if (useAddressablesProp != null && useAddressablesProp.boolValue) {
#if HAS_ADDRESSABLES
                        string addressablesPath =  EditorAddressablesHelper.GetAddressablePathFromAssetPath(path, false);
                        if (string.IsNullOrEmpty(addressablesPath)) {
                            warningText = "Scene is not in an Addressables group. Click to fix.";
                            fixAction = () => { EditorAddressablesHelper.PromptMakeAddressable(path); };
                        }
#endif
                    }
                    else if (inBuildList && !isEnabledInBuild) {
                        warningText = "Scene is in Build Settings but is currently disabled. Click to fix.";
                        fixAction = () => { SceneUtility.PromptEnableInBuild(path); };
                    }
                    else if (!inBuildList) {
                        warningText = "Scene is missing from Build Settings. Click to fix.";
                        fixAction = () => { SceneUtility.PromptAddToBuild(path); };
                    }
                }

                if (string.IsNullOrEmpty(warningText)) {
                    warningBtn.style.display = DisplayStyle.None;
                }
                else {
                    warningBtn.style.display = DisplayStyle.Flex;
                    warningBtn.tooltip = warningText;

                    warningBtn.clickable = new Clickable(() => fixAction?.Invoke());
                }

                modeToggleBtn.text = useAddressablesProp != null && useAddressablesProp.boolValue ? "Adr" : "SM";
                modeToggleBtn.style.backgroundColor = useAddressablesProp != null && useAddressablesProp.boolValue ? Color.darkCyan : Color.forestGreen;
            }

            element.TrackPropertyValue(sceneAssetProp, _ => RefreshWarningState());
            if(useAddressablesProp != null) element.TrackPropertyValue(useAddressablesProp, _ => RefreshWarningState());

            RefreshWarningState();
        }

        private void UnbindElement(VisualElement element) {
            element.Q<ObjectField>("AssetField").Unbind();
            element.Unbind();

            element.Q<Button>("ModeToggleBtn").UnregisterCallbackSafe<ClickEvent>();
        }
    }
}