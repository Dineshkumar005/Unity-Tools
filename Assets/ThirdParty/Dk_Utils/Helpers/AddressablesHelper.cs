#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets;

namespace Dk_Utils
{
    public static class AddressablesHelper
    {

        public static string GetAddressablePathFromGUID(string guid) {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(assetPath)) {
                Debug.LogWarning("Can't find addressable path.");
                return null;
            }

            return GetAddressablePathFromAssetPath(assetPath);
        }

        public static string GetAddressablePathFromAssetPath(string assetPath)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError("Addressable Asset Settings is null");
                return null;
            }

            string guid = AssetDatabase.AssetPathToGUID(assetPath);

            AddressableAssetEntry entry = settings.FindAssetEntry(guid);
            if (entry != null)
            {
                return entry.address;
            }

            Debug.LogWarning("Can't find addressable path.");
            return null;
        }
    }
}
#endif
