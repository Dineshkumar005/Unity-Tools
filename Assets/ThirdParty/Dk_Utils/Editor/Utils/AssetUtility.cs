using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;

namespace Dk_Utils.EditorTools {
    public class AssetUtility {

        public static List<string> GetAllAssetPathsOfType<T>() where T : UnityEngine.Object {
            var guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            var results = new List<string>();

            foreach (var guid in guids) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                results.Add(path);
            }

            return results;
        }
    }
}
