using Dk_Utils.Extensions;
using Dk_Utils.Inventory;
using System;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Editor.Inventory {
    public static class ItemAssetUtility {
        public static Item CreateItem(Type itemType, string folder) {
            var item = ScriptableObject.CreateInstance(itemType) as Item;

            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/{itemType.Name}.asset");

            AssetDatabase.CreateAsset(item, path);

            Undo.RegisterCreatedObjectUndo(item, "Create Item");

            return item;
        }

        public static bool IsInFolder(UnityEngine.Object obj, string folder) {
            string path = AssetDatabase.GetAssetPath(obj);

            return path.StartsWith(folder);
        }

        public static void DeleteAsset(UnityEngine.Object obj) {
            string path = AssetDatabase.GetAssetPath(obj);

            AssetDatabase.MoveAssetToTrash(path);
        }

        public static void SyncAssets(ItemDatabase itemDatabase) {
            var itemPath = GetItemsPath(itemDatabase);

            foreach (var registryItem in itemDatabase.items) {
                if (registryItem.item == null) continue;

                if (!AssetDatabase.Contains(registryItem.item)) {
                    string itemAssetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(itemPath, registryItem.item.name + ".asset"));
                    registryItem.item.name = System.IO.Path.GetFileNameWithoutExtension(itemAssetPath);

                    AssetDatabase.CreateAsset(registryItem.item, itemAssetPath);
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

        public static Item CreateItem(ItemDatabase database, Type itemType) {
            string itemPath = GetItemsPath(database);
            string itemName = ObjectNames.NicifyVariableName(itemType.Name);
            string itemAssetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(itemPath, itemName + ".asset"));
            itemName = System.IO.Path.GetFileNameWithoutExtension(itemAssetPath);

            var item = ScriptableObject.CreateInstance(itemType) as Item;
            item.name = itemName;
            item.categoryID = GetDefaultCategory(database)?.ID ?? 0;

            Undo.RegisterCreatedObjectUndo(item, "Item Created");

            AssetDatabase.CreateAsset(item, itemAssetPath);
            EditorUtility.SetDirty(item);
            return item;
        }


        public static string GetItemsPath(ItemDatabase itemDatabase) {
            string assetPath = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(itemDatabase));
            var itemPath = System.IO.Path.Combine(assetPath, "Items");

            return itemPath;
        }


        public static bool AddNewItem(ItemDatabase itemDatabase, Type itemType, int index = -1) {
            if (index == -1) {

                using (new UndoScope("Create and Add Item")) {

                    var registryItem = new ItemDatabase.RegistryItem();
                    if (itemType != null) {
                        var item = ItemAssetUtility.CreateItem(itemDatabase, itemType);
                        registryItem.item = item;
                        registryItem.id = item.ID;
                        registryItem.itemTypeName = item.GetType().AssemblyQualifiedName;
                    }

                    Undo.RegisterCompleteObjectUndo(itemDatabase, "Add New Item");
                    itemDatabase.items.Add(registryItem);
                    EditorUtility.SetDirty(itemDatabase);
                }


                var newItemIndex = itemDatabase.items.Count - 1;
                return true;
            }
            else if (itemDatabase.items.Count <= index || index < 0) {
                return false;
            }
            else {
                var registryItem = itemDatabase.items[index];
                if (registryItem.item != null) {
                    return false;
                }

                using (new UndoScope("Create and Add Missing Item")) {
                    var item = ItemAssetUtility.CreateItem(itemDatabase, itemType);
                    if (registryItem.id == 0 || string.IsNullOrEmpty(registryItem.itemTypeName)) {
                        registryItem.id = item.ID;
                        registryItem.itemTypeName = itemType.AssemblyQualifiedName;
                    }
                    else {
                        item.ID = registryItem.id;
                    }

                    Undo.RegisterCompleteObjectUndo(itemDatabase, "Add Missing Object");
                    registryItem.item = item;

                    EditorUtility.SetDirty(itemDatabase);
                }

                return true;
            }
        }

        public static ItemCategory GetDefaultCategory(ItemDatabase itemDatabase) {
            foreach (var category in itemDatabase.itemCategories) {
                if (category.isDefault) {
                    return category;
                }
            }
            return null;
        }

        public static bool RemoveItem(ItemDatabase itemDatabase, int index) {
            if (EditorUtility.DisplayDialog("Delete Item", "You Can't Fully Undo this Action, Are you sure you want to continue?", "Yes", "No")) {
                var registryItemToRemove = itemDatabase.items[index];

                DeleteItem(itemDatabase, index);
                return true;
            }

            return false;
        }

        private static void DeleteItem(ItemDatabase itemDatabase, int index) {

            using (new UndoScope("Delete Item")) {
                var item = itemDatabase.items[index].item;

                Undo.RegisterCompleteObjectUndo(itemDatabase, "Remove Item");
                itemDatabase.items.RemoveAt(index);

                EditorUtility.SetDirty(itemDatabase);

                if (item && IsItemInItemFolder(itemDatabase, item)) {
                    var path = AssetDatabase.GetAssetPath(item);
                    AssetDatabase.MoveAssetToTrash(path);
                }

                AssetDatabase.SaveAssets();
            }
        }

        private static bool IsItemInItemFolder(ItemDatabase itemDatabase, Item item) {
            if (item == null)
                return false;

            string assetPath = AssetDatabase.GetAssetPath(item);

            if (string.IsNullOrEmpty(assetPath))
                return false;

            assetPath = assetPath.Replace("\\", "/");
            string normalizedItemPath = GetItemsPath(itemDatabase).Replace("\\", "/");

            return assetPath.StartsWith(normalizedItemPath, StringComparison.OrdinalIgnoreCase);
        }


        public static EditorWindow GetEditorWindow(ItemDatabase itemDatabase) {
            ItemDatabaseEditorWindow[] windows = Resources.FindObjectsOfTypeAll<ItemDatabaseEditorWindow>();
            foreach (var window in windows) {
                if (window.itemDatabase == itemDatabase) {
                    return window;
                }
            }
            return null;
        }

        public static void Rename(Item item, string name) {
            Undo.RegisterCompleteObjectUndo(item, "Rename Item");
            AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(item), name);
            EditorUtility.SetDirty(item);
        }
    }
}
