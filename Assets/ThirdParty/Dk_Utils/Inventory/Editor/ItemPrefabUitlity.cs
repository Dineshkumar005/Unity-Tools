using Dk_Utils.ObjectPooling;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemPrefabUtility {

        public static bool SetupPrefab(GameObject source, GameObject template, string prefabName, string path, out string message, out GameObject finalPrefab) {
            message = string.Empty;
            finalPrefab = null;
            if (source == null) {
                message = "Source prefab is null. Cannot create variant.";
                return false;
            }

            string prefabPath = System.IO.Path.Combine(path, prefabName);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null) {
                if (EditorUtility.DisplayDialog("Warning", "Prefab already exists. Do you want to override?", "ok", "Cancel")) {
                    AssetDatabase.DeleteAsset(prefabPath);
                }
                else {
                    return false;
                }
            }

            if (template != null) {
                var itemPos = template.transform.Find("__Item__");
                if (itemPos.childCount > 0) {
                    message = "Item position should not contain any children.";
                    return false;
                }
            }

            GameObject instance = GetInstance(source);
            GameObject templateInstance = GetInstance(template);

            if (templateInstance != null) {
                var placeholder = templateInstance.transform.Find("__Item__");

                if (placeholder == null) {
                    message = "Template does not contain a '__Item__' placeholder.";
                    Object.DestroyImmediate(templateInstance);
                    Object.DestroyImmediate(instance);
                    return false;
                }

                instance.transform.SetParent(placeholder.transform, false);

                finalPrefab = PrefabUtility.SaveAsPrefabAsset(templateInstance, prefabPath);
                Object.DestroyImmediate(templateInstance);
                Object.DestroyImmediate(instance);
            }
            else {
                finalPrefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Object.DestroyImmediate(instance);
            }

            if (finalPrefab != null && finalPrefab.GetComponent<PooledObject>() == null) {
                finalPrefab.AddComponent<PooledObject>();
            }

            return true;
        }

        private static GameObject GetInstance(GameObject source) {
            if (source == null)
                return null;

            if (!EditorUtility.IsPersistent(source)) {
                return GameObject.Instantiate(source);
            }

            return PrefabUtility.InstantiatePrefab(source) as GameObject;
        }

        public static bool IsPrefabValid(Item item, GameObject prefab) {
            if(item == null || prefab == null) {
                return false;
            }

            if (item.useUniqueInstance) {
                return prefab.TryGetComponent(out PooledObject pooledObject);
            }

            return true;
        }
    }
}