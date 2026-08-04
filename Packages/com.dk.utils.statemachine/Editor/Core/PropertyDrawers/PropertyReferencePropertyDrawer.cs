using Dk_Utils.StateMachine;
using UnityEditor;
using UnityEngine.UIElements;

namespace Dk_Utils.StateMachine.Editor {

    [CustomPropertyDrawer(typeof(BlackBoardVariableRef<>))]
    public class PropertyReferencePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            return new();
        }
    }
}