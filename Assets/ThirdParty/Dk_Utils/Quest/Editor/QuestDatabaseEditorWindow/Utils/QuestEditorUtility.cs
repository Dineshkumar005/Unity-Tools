
using Dk_Utils.EditorTools;
using System;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Quests.Editor {
    internal class QuestEditorUtility {

        public static QuestSO CreateQuest(QuestDatabase database) {
            string itemPath = GetItemsPath(database);
            string itemName = "New Quest";
            string itemAssetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(itemPath, itemName + ".asset"));
            itemName = System.IO.Path.GetFileNameWithoutExtension(itemAssetPath);

            var item = ScriptableObject.CreateInstance<QuestSO>();
            item.name = itemName;
            item.info.QuestName = itemName;

            Undo.RegisterCreatedObjectUndo(item, "Quest Created");

            AssetDatabase.CreateAsset(item, itemAssetPath);
            EditorUtility.SetDirty(item);
            return item;
        }

        public static string GetItemsPath(QuestDatabase questDatabase) {
            string assetPath = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(questDatabase));
            var itemPath = System.IO.Path.Combine(assetPath, "Quests");

            return itemPath;
        }


        public static bool AddNewItem(QuestDatabase questDatabase, int index = -1) {
            if (index == -1) {

                using (new UndoScope("Create and Add Quest")) {
                    var quest = CreateQuest(questDatabase);
                    Undo.RegisterCompleteObjectUndo(questDatabase, "Add New Quest");
                    questDatabase.quests.Add(quest);
                    EditorUtility.SetDirty(questDatabase);
                }
                return true;
            }
            else if (questDatabase.quests.Count <= index || index < 0) {
                return false;
            }
            else {
                var quest = questDatabase.quests[index];
                if (quest != null) {
                    return false;
                }

                using (new UndoScope("Create and Add Missing Quest")) {
                    quest = CreateQuest(questDatabase);
                    Undo.RegisterCompleteObjectUndo(questDatabase, "Add New Quest");
                    questDatabase.quests[index] = quest;
                    EditorUtility.SetDirty(questDatabase);
                }

                return true;
            }
        }

        public static bool RemoveQuest(QuestDatabase questDatabase, int index) {
            if (EditorUtility.DisplayDialog("Delete Item", "You Can't Undo this Action, Are you sure you want to continue?", "Yes", "No")) {
                DeleteItem(questDatabase, index);
                return true;
            }

            return false;
        }

        private static void DeleteItem(QuestDatabase questDatabase, int index) {

            using (new UndoScope("Delete Quest")) {
                var quest = questDatabase.quests[index];

                Undo.RegisterCompleteObjectUndo(questDatabase, "Remove Item");
                questDatabase.quests.RemoveAt(index);

                EditorUtility.SetDirty(questDatabase);

                if (quest && IsItemInItemFolder(questDatabase, quest)) {
                    var path = AssetDatabase.GetAssetPath(quest);
                    AssetDatabase.MoveAssetToTrash(path);
                }

                AssetDatabase.SaveAssets();
            }
        }

        private static bool IsItemInItemFolder(QuestDatabase questDatabase, QuestSO quest) {
            if (quest == null)
                return false;

            string assetPath = AssetDatabase.GetAssetPath(quest);

            if (string.IsNullOrEmpty(assetPath))
                return false;

            assetPath = assetPath.Replace("\\", "/");
            string normalizedItemPath = GetItemsPath(questDatabase).Replace("\\", "/");

            return assetPath.StartsWith(normalizedItemPath, StringComparison.OrdinalIgnoreCase);
        }


        public static EditorWindow GetEditorWindow(QuestDatabase questDatabase) {
            QuestDatabaseEditorWindow[] windows = Resources.FindObjectsOfTypeAll<QuestDatabaseEditorWindow>();
            foreach (var window in windows) {
                if (window.questsDatabase == questDatabase) {
                    return window;
                }
            }
            return null;
        }

        public static void Rename(QuestSO questSO, string name) {
            Undo.RegisterCompleteObjectUndo(questSO, "Rename Item");
            AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(questSO), name);
            questSO.info.QuestName = name;
            EditorUtility.SetDirty(questSO);
        }

        public static void SyncAssets(QuestDatabase questDatabase) {
            var itemPath = GetItemsPath(questDatabase);

            foreach (var questSO in questDatabase.quests) {
                if (questSO == null) continue;

                if (!AssetDatabase.Contains(questSO)) {
                    string itemAssetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(itemPath, questSO.name + ".asset"));
                    questSO.name = System.IO.Path.GetFileNameWithoutExtension(itemAssetPath);

                    AssetDatabase.CreateAsset(questSO, itemAssetPath);
                }
            }


            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { itemPath });
            bool changed = false;

            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);

                if (asset == null) {
                    changed = true;
                    AssetDatabase.DeleteAsset(path);
                }
            }

            AssetDatabase.Refresh();


            if (changed) {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        public static bool HaveDuplicateQuestSONames(QuestDatabase questDatabase, int index) {
            if (index < 0 || questDatabase.quests.Count <= index) {
                return false;
            }

            var questSO = questDatabase.quests[index];
            if (questSO == null) {
                return false;
            }

            return HaveDuplicateQuestSONames(questDatabase, index, questSO.name);
        }

        public static bool HaveDuplicateQuestSONames(QuestDatabase questDatabase, int index, string questSOName) {
            for (int i = 0; i < questDatabase.quests.Count; i++) {
                var checkItem = questDatabase.quests[i];
                if (i == index || checkItem == null) {
                    continue;
                }

                if (string.Equals(questSOName, checkItem.name, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        public static bool HaveDuplicateIDs(QuestDatabase questDatabase, int index, string questID) {
            for (int i = 0; i < questDatabase.quests.Count; i++) {
                var checkItem = questDatabase.quests[i];
                if (i == index || checkItem == null) {
                    continue;
                }

                if (string.Equals(questID, checkItem.info.QuestID, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }
    }
}
