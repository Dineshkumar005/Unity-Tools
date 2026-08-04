using Dk_Utils.Tools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Tools.Editor {

    [CustomPropertyDrawer(typeof(Timer))]
    public class TimerPropertyDrawer : PropertyDrawer {

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var intervalProp = property.FindPropertyRelative(nameof(Timer.interval));
            var field = new PropertyField();
            field.BindProperty(intervalProp);
            field.label = property.displayName;
            return field;
        }
    }
}
