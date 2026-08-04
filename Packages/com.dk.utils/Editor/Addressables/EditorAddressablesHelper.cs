#if HAS_ADDRESSABLES

using System;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace Dk_Utils.Editor {
    public static class EditorAddressablesHelper {

        public static string GetAddressablePathFromGUID(string guid) {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(assetPath)) {
                Debug.LogWarning("Can't find addressable path.");
                return null;
            }

            return GetAddressablePathFromAssetPath(assetPath, false);
        }

        public static string GetAddressablePathFromAssetPath(string assetPath, bool create) {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(create);
            if (settings == null) {
                //Debug.LogError("[SceneSync] Could not initialize AddressableAssetSettings.");
                return null;
            }

            string guid = AssetDatabase.AssetPathToGUID(assetPath);

            AddressableAssetEntry entry = settings.FindAssetEntry(guid);
            if (entry != null) {
                return entry.address;
            }

            //Debug.LogWarning("Can't find addressable path.");
            return null;
        }

        public static void MakeAddressable(string scenePath) {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null) {
                Debug.LogError("Addressable Asset Settings not found! Please initialize Addressables first.");
                return;
            }

            var group = settings.DefaultGroup;
            AddSceneToGroup(scenePath, group);
        }

        private static void AddSceneToGroup(string scenePath, AddressableAssetGroup group) {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            string guid = AssetDatabase.AssetPathToGUID(scenePath);

            // Create or move the asset entry into the selected group
            var entry = settings.CreateOrMoveEntry(guid, group);

            // Set the Addressable Address (defaulting to the asset path, or customize to scene name)
            entry.address = scenePath;

            // Mark settings dirty so Unity saves the .asset modification
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SceneSync] Added scene '{scenePath}' to Addressable Group '{group.Name}'.");
        }

        public static void PromptMakeAddressable(string path) {
            int option = EditorUtility.DisplayDialogComplex(
                "Make the Scene Addressable?",
                $"Scene is not in an Addressables group. Would you like to make the following asset addressable?\n\n{path}",
                "Add to Default Group",
                "Cancel",
                "Open Addressable Groups Window"
            );

            if (option == 0) // Add to Default Group
            {
                MakeAddressable(path);
            }
            else if (option == 2) // Open Addressables Window
            {
                EditorApplication.ExecuteMenuItem("Window/Asset Management/Addressables/Groups");
            }
        }
    }
}

#endif