using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.StatSystem.Editor {
    [CustomPropertyDrawer(typeof(ActiveStatModifier), true)]
    public class ActiveStatModifierPropertyDrawer : ModifierPropertyDrawer {
        private string[] disableProperties = { "timeLeft" };

        public override VisualElement ElementFactory(SerializedProperty modifierProperty, SerializedProperty targetProperty) {
            foreach(var disableProperty in disableProperties) {
                if(targetProperty.name == disableProperty) {
                    var field = new PropertyField(targetProperty.Copy());
                    field.SetEnabled(false);
                    return field;
                }
            }

            return base.ElementFactory(modifierProperty, targetProperty);
        }
    }
}