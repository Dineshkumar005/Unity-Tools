using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor  {
    public class SpriteField : VisualElement {
        public ObjectField spriteField {  get; private set; }
        public Image preview { get; private set; }

        public Sprite value {
            get => spriteField.value as Sprite;
            set {
                spriteField.value = value;
                UpdatePreview(value);
            }
        }

        public SpriteField(string label = "Sprite") {
            style.flexDirection = FlexDirection.Column;

            spriteField = new ObjectField(label) {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };

            preview = new Image {
                style =
                {
                    width = Length.Percent(100),
                    height = 64,
                    marginTop = 4,
                    backgroundColor = new Color(.25f, 0.25f, 0.25f)
                },
                scaleMode = ScaleMode.ScaleToFit
            };

            spriteField.RegisterValueChangedCallback(evt =>
            {
                UpdatePreview(evt.newValue as Sprite);
            });

            Add(spriteField);
            Add(preview);
        }

        private void UpdatePreview(Sprite sprite) {
            if (sprite != null) {
                preview.image = sprite.texture;
            }
            else {
                preview.image = null;
            }
        }
    }
}
