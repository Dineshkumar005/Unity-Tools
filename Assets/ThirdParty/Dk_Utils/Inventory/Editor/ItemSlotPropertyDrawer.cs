using Dk_Utils.EditorTools;
using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    [CustomPropertyDrawer(typeof(BasicItemSlot), true)]
    [CustomPropertyDrawer(typeof(GenericItemSlot<>), true)]
    public class ItemSlotPropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            VisualElement root = new VisualElement();

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            root.Add(header);

            var Container = new VisualElement();
            root.Add(Container);

            SerializedProperty itemProp = property.FindPropertyRelative("slotItem");
            SerializedProperty dataProp = property.FindPropertyRelative("itemData");

            SerializedObject itemSerializedObject = null;


            Button viewBtn = EditorTools.VisualElementExtensions.CreateButton("ViewButton", "d_scenevis_hidden");
            header.Add(viewBtn);

            var itemField = new ObjectField {
                name = "ItemField",
                label = property.displayName,
                allowSceneObjects = false
            };

            itemField.style.flexGrow = 1;
            itemField.style.flexShrink = 1;

            itemField.labelElement.style.width = Length.Percent(38);
            itemField.labelElement.style.maxWidth = Length.Percent(38);
            itemField.labelElement.style.minWidth = Length.Percent(10);

            Type strictType = (property.boxedValue as ItemSlot)?.GetSupportedItemType();
            if (strictType != null && strictType.IsClass) {
                itemField.objectType = strictType;
            }

            header.Add(itemField);

            var quantityTextField = new IntegerField { name = "QuantityTextField" };
            Container.Add(quantityTextField);

            var quantityField = new RangeField { name = "QuantityField" };
            Container.Add(quantityField);

            var itemDataField = new PropertyField { name = "DataPropertyField", label = "" };
            Container.Add(itemDataField);


            viewBtn.RegisterCallback<ClickEvent>(e => SetElementVisibility(!Container.isVisible()));

            void SetElementVisibility(bool visible) {
                VisualElement bg = viewBtn.Q<VisualElement>("BG");
                if (visible) {
                    Container.Show();
                    if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                    

                    RebindItemData();
                    itemDataField.RegisterCallbackOnce<GeometryChangedEvent>(e => {
                        if (itemDataField.childCount > 0 && itemDataField.ElementAt(0) is Foldout foldout) {
                            foldout.Q<Toggle>().Q<VisualElement>().style.height = 0;
                            foldout.Q<VisualElement>("unity-content").style.marginLeft = 0;

                            foldout.value = true;
                        }
                    });

                }
                else {
                    UnbindAll();

                    property.isExpanded = false;
                    Container.Hide();
                    if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
                }
            }

            void UnbindAll() {
                quantityTextField.Unbind();
                quantityField.Unbind();
                itemDataField.Unbind();
            }

            void ToggleQuantityField(Item item) {
                quantityTextField.Unbind();
                quantityField.Unbind();
                quantityTextField.Hide();
                quantityField.Hide();

                if (dataProp == null || dataProp.boxedValue == null) {
                    return;
                }

                var quantityProp = dataProp.FindPropertyRelative(nameof(ItemData.quantity));

                if (item == null || !item.isStackable) {
                    return;
                }
                else {
                    if (item.maxStackSize < 0) {
                        quantityTextField.label = quantityProp.displayName;

                        quantityTextField.Show();
                        quantityTextField.BindProperty(quantityProp);
                    }
                    else {
                        quantityField.min = 1;
                        quantityField.max = item.maxStackSize;
                        quantityField.value = quantityProp.intValue;

                        quantityField.Show();
                        quantityField.BindProperty(quantityProp);
                    }
                }
            }

            void RebindItemData() {
                itemDataField.Unbind();

                if (dataProp == null) {
                    itemDataField.Hide();
                }
                else {
                    itemDataField.Show();
                    itemDataField.BindProperty(dataProp);
                }
            }

            void UpdateData(Item item) {
                bool changed = false;

                if (!Application.isPlaying) {
                    dataProp = property.FindPropertyRelative("itemData");
                    if (item != null) {
                        if (dataProp.boxedValue == null) {
                            dataProp.boxedValue = item.GenerateData();
                            changed = true;
                        }
                        else {
                            if (dataProp.FindPropertyRelative("itemID").intValue != item.ID) {
                                dataProp.boxedValue = item.GenerateData();
                                changed = true;
                            }
                        }
                    }
                    else if(dataProp.boxedValue != null){
                        changed = true;
                        dataProp.boxedValue = null;
                    }

                    if (changed) {
                        dataProp?.serializedObject.ApplyModifiedProperties();
                    }
                }
                else {

                    if (item != null) {
                        if(itemSerializedObject?.targetObject != item) {
                            UnbindAll();

                            itemSerializedObject?.Dispose();
                            dataProp = null;
                            changed = true;
                        }
                        
                        if(dataProp == null){
                            itemSerializedObject = new SerializedObject(item);
                            dataProp = itemSerializedObject.FindProperty("data");
                            changed = true;
                        }
                    }
                    else {
                        if(dataProp != null || itemSerializedObject != null) {
                            UnbindAll();

                            itemSerializedObject?.Dispose();
                            dataProp = null;
                            changed = true;
                        }
                    }

                }

                if (changed) {
                    if (Container.isVisible()) {
                        RebindItemData();
                    }
                }
            }

            void Track(Item item) {
                UpdateData(item);
                ToggleQuantityField(item);
            }


            itemField.BindProperty(itemProp);
            itemField.RegisterCallback<ChangeEvent<UnityEngine.Object>>(e => {
                Track(itemField.value as Item);
            });

            void OnPlayStateChange(PlayModeStateChange state) {
                itemField.SetEnabled(!Application.isPlaying);
            }

            EditorApplication.playModeStateChanged += OnPlayStateChange;
            SetElementVisibility(property.isExpanded);
            return root;
        }

        #region Static Finders (These can remain unchanged)
        public static T FindAssetByName<T>(string name) where T : UnityEngine.Object {
            string[] guids = AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}");
            if (guids.Length == 0) return null;
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        public static Item FindItemByName(Type type, string name) {
            string[] guids = AssetDatabase.FindAssets($"{name} t:{type.Name}");
            if (guids.Length == 0) return null;
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath(path, type) as Item;
        }
        #endregion
    }
}