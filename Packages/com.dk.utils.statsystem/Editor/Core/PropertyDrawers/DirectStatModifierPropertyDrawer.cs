using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.StatSystem.Editor {
    [CustomPropertyDrawer(typeof(DirectStatModifier), true)]
    public class DirectStatModifierPropertyDrawer : ModifierPropertyDrawer {
        private string[] disableProperties = { "isValueCalculated", "calculatedValue", "timeLeft" };

        public override VisualElement ElementFactory(SerializedProperty modifierProperty, SerializedProperty targetProperty) {
            foreach (var disableProperty in disableProperties) {
                if (targetProperty.name == disableProperty) {
                    var field = new PropertyField(targetProperty.Copy());
                    field.SetEnabled(false);
                    return field;
                }
            }

            return base.ElementFactory(modifierProperty, targetProperty);
        }
    }
}