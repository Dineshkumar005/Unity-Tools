using Dk_Utils.ObjectPooling;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemPrefabUtility {

        public static bool SetupPrefab(GameObject source, GameObject template, string prefabName, string path, System.Type componentType, out string message, out GameObject finalPrefab) {
            message = string.Empty;
            finalPrefab = null;
            if (source == null) {
                message = "Source prefab is null. Cannot create variant.";
                return false;
            }

            if (template != null) {
                var itemPos = template.transform.Find("__Item__");

                if(itemPos == null) {
                    message = "Template does not contain a '__Item__' placeholder.";
                    return false;
                }

                if (itemPos.childCount > 0) {
                    message = "Item position should not contain any children.";
                    return false;
                }
            }

            if(componentType != null) {
                if(source.GetComponent(componentType) == null && (!template || template.GetComponent(componentType) == null)) {
                    message = "Can't Find Required Component";
                    return false;
                }
            }

            string prefabPath = $"{path}/{prefabName}.prefab";
            prefabPath = prefabPath.Replace("\\", "/");

            if (!AssetDatabase.IsValidFolder(path)) {
                message = "path does not exist";
                return false;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null) {
                if(source == prefab) {
                    finalPrefab = source;
                    return true;
                }

                if (EditorUtility.DisplayDialog("Warning", "Prefab already exists. Do you want to override?", "ok", "Cancel")) {
                    AssetDatabase.MoveAssetToTrash(prefabPath);
                }
                else {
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

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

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
    }
}