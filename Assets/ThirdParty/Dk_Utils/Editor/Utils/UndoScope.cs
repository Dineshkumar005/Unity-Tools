using System;
using UnityEditor;

namespace Dk_Utils.EditorTools {

    public struct UndoScope : IDisposable {
        private readonly int group;

        public UndoScope(string name) {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(name);
            group = Undo.GetCurrentGroup();
        }

        public UndoScope(string name, params UnityEngine.Object[] objects) {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(name);
            group = Undo.GetCurrentGroup();

            foreach (var obj in objects)
                Undo.RecordObject(obj, name);
        }


        public void Dispose() {
            Undo.CollapseUndoOperations(group);
        }
    }
}
