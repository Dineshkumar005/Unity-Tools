using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.StatSystem.Editor {
    [CustomPropertyDrawer(typeof(CycleStatModifier), true)]
    public class CycleStatModifierPropertyDrawer : ModifierPropertyDrawer {
        private string[] disableProperties = { "cycleTimeLeft", "timeLeft" };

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