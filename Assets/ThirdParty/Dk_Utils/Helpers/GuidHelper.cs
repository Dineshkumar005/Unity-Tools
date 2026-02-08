#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Dk_Utils
{
    public static class GuidHelper
    {
        public static string InstanceIdToGuid(int instanceId)
        {
            Object obj = EditorUtility.EntityIdToObject(instanceId);
            if (obj == null)
                return null;

            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path))
                return null;

            return AssetDatabase.AssetPathToGUID(path);
        }
    }
}
#endif
