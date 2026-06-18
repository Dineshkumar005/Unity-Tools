using UnityEditor;

namespace Dk_Utils.Inventory.Editor {
    public static class ItemUndoUtility {
        public static void RecordDatabase(ItemDatabase db, string name) {
            Undo.RegisterCompleteObjectUndo(db, name);
            EditorUtility.SetDirty(db);
        }

        public static void RecordItem(Item item, string name) {
            Undo.RecordObject(item, name);
            EditorUtility.SetDirty(item);
        }
    }
}
