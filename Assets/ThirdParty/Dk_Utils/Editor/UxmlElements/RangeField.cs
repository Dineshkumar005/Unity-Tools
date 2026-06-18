using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {
    public class RangeField : VisualElement {

        private Slider slider;
        private SliderInt sliderInt;

        private float _min = 0;
        [UxmlAttribute("min")]
        public float min {
            get {
                if (isInt) {
                    return (int)_min;
                }
                return _min;
            }
            set {
                sliderInt.lowValue = Mathf.RoundToInt(value);
                slider.lowValue = value;
                _min = value;
            }
        }

        private float _max = 1;
        [UxmlAttribute("max")]
        public float max {
            get {
                if (isInt) {
                    return (int) _max;
                }
                return _max;
            }
            set {
                sliderInt.highValue = Mathf.RoundToInt(value);
                slider.highValue = value;
                _max = value;
            }
        }

        private bool _isInt = false;
        [UxmlAttribute("isInt")]
        public bool isInt {
            get => _isInt;
            set {
                if (_isInt == value) {
                    return;
                }

                if (value) {
                    slider.RemoveFromHierarchy();
                    Add(sliderInt);
                }
                else {
                    sliderInt.RemoveFromHierarchy();
                    Add(slider);
                }
                _isInt = value;
            }
        }

        public float value {
            get {
                if (isInt) {
                    return sliderInt.value;
                }
                return slider.value;
            }

            set {
                slider.value = value;
                sliderInt.value = Mathf.RoundToInt(value);
            }
        }

        private SerializedProperty property;

        public RangeField() {
            Draw();
        }

        private void Draw() {
            style.flexDirection = FlexDirection.Row;

            slider = new Slider();
            slider.name = "ValueSlider";
            slider.style.flexGrow = 1;
            slider.showInputField = true;

            sliderInt = new SliderInt();
            sliderInt.name = "ValueSliderInt";
            sliderInt.style.flexGrow = 1;
            sliderInt.showInputField = true;

            Add(slider);

            min = 0;
            max = 1;
        }


        public void BindProperty(SerializedProperty property) {
            if (this.property != null || property == null) {
                return;
            }

            if(property.propertyType == SerializedPropertyType.Integer) {
                isInt = true;
                sliderInt.BindProperty(property);
                sliderInt.label = property.name;
            }
            else {
                isInt = false;
                slider.BindProperty(property);
                slider.label = property.name;
            }



            this.property = property;
        }

        public void Unbind() {
            this.property = null;
            sliderInt.Unbind();
            slider.Unbind();
        }
    }
}

