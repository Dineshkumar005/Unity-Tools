using DG.Tweening.Plugins.Core.PathCore;
using Dk_Utils.EditorTools;
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Search;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    internal class EmptyItemDatabasePanel : VisualElement {

        public Action<ItemDatabase> OnOpen;

        public EmptyItemDatabasePanel() {
            ApplyStyles();
            AddOptions();
        }

        private void ApplyStyles() {
            style.flexGrow = 1;
            style.flexShrink = 1;

            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
        }


        private void AddOptions() {
            var openBtn = new Button() {
                text = "Open Item Database"
            };

            openBtn.RegisterCallback<ClickEvent>((e) => {

                var window = CustomPickerWindow.GetInstance();
                var assets = AssetUtility.GetAllAssetPathsOfType<ItemDatabase>();

                foreach (var assetPath in assets) {
                    window.AddItem(
                        name: $"{System.IO.Path.GetFileName(assetPath)} <color=#888888>({assetPath}</color>)",
                        () => {
                            OnOpen?.Invoke(AssetDatabase.LoadAssetAtPath<ItemDatabase>(assetPath));
                        },
                        icon: AssetDatabase.GetCachedIcon(assetPath) as Texture2D
                    );
                }

                window.Show(openBtn.worldBound, "Select Item Database");
            });


            Add(openBtn);
        }
    }

}
