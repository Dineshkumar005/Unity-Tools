using System;
using System.Collections.Generic;
using UnityEditor;

namespace Dk_Utils.Editor {
    public class AssetUtility {

        public static List<string> GetAllAssetPathsOfType(Type type) {
            return GetAllAssetPathsOfType(type.Name);
        }

        public static List<string> GetAllAssetPathsOfType<T>() where T : UnityEngine.Object {
            return GetAllAssetPathsOfType(typeof(T).Name);
        }

        public static List<string> GetAllAssetPathsOfType(string typeName) {
            var guids = AssetDatabase.FindAssets($"t:{typeName}");
            var results = new List<string>();

            foreach (var guid in guids) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                results.Add(path);
            }

            return results;
        }

        public static List<T> LoadAllAssets<T>() where T : UnityEngine.Object {
            var assets = new List<T>();

            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");

            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);

                if (asset != null)
                    assets.Add(asset);
            }

            return assets;
        }
    }
}
