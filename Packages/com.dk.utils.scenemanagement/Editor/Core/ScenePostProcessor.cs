using Dk_Utils.SceneManagement;
using System.Collections.Generic;
using UnityEditor;

using UnityEngine;

#if HAS_ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
#endif


namespace Dk_Utils.SceneManagement.Editor {
    public class ScenePostProcessor : AssetPostprocessor {

        [InitializeOnLoadMethod]
        public static void InitializeSync() {
            EditorBuildSettings.sceneListChanged -= OnSceneListChanged;
            EditorBuildSettings.sceneListChanged += OnSceneListChanged;

#if HAS_ADDRESSABLES
            AddressableAssetSettings.OnModificationGlobal += OnAddressablesModified;
#endif
        }

#if HAS_ADDRESSABLES

        private static void OnAddressablesModified(
            AddressableAssetSettings settings,
            AddressableAssetSettings.ModificationEvent modificationEvent,
            object data) {

            var scenesPathList = new List<string>();

            if(data is AddressableAssetEntry entry) {
                if (!entry.AssetPath.EndsWith(".unity")) {
                    return;
                }

                scenesPathList.Add(entry.AssetPath);
            } else if(data is List<AddressableAssetEntry> addressableAssetEntries) {
                foreach(var assetEntry in addressableAssetEntries) {
                    if (assetEntry.AssetPath.EndsWith(".unity")) {
                        scenesPathList.Add(assetEntry.AssetPath);
                    }
                }
            }

            OnPostprocessAllAssets(scenesPathList.ToArray(), null, null, null);
        }

#endif

    #region update buld settings
    private static void OnSceneListChanged() {
            var registry = GetRegistry();
            if (registry == null) return;

            var buildIndexCache = GetBuildIndexCache();
            bool modified = false;

            foreach (var sceneData in registry.sceneList) {
                if (sceneData.sceneAsset != null) {
                    string path = AssetDatabase.GetAssetPath(sceneData.sceneAsset);
                    int idx = buildIndexCache.GetValueOrDefault(path, -1);

                    if (sceneData.buildIndex != idx) {
                        sceneData.buildIndex = idx;
                        modified = true;
                    }
                }
            }

            if (modified) {
                EditorUtility.SetDirty(registry);
                AssetDatabase.SaveAssets();
            }
        }
        #endregion

        #region post process

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths) {
            if (!HasScene(importedAssets) && !HasScene(deletedAssets) && !HasScene(movedAssets)) return;

            var registry = GetRegistry();
            if (registry == null) return;

            bool modified = false;

            // Handle Deleted Scenes: When a scene is deleted, Unity nullifies its Object reference
            if (registry.sceneList.RemoveAll(x => x.sceneAsset == null) > 0) {
                modified = true;
            }

            // Collect only the paths of imported or moved scenes
            var pathsToProcess = new HashSet<string>();
            if (importedAssets != null) {
                foreach (var p in importedAssets) if (p.EndsWith(".unity")) pathsToProcess.Add(p);
            }
            if (movedAssets != null) {
                foreach (var p in movedAssets) if (p.EndsWith(".unity")) pathsToProcess.Add(p);
            }

            if (pathsToProcess.Count > 0) {
                var buildIndexCache = GetBuildIndexCache();

                foreach (var path in pathsToProcess) {
                    string guid = AssetDatabase.AssetPathToGUID(path);
                    var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                    if (sceneAsset == null) continue;

                    string addressablesPath = string.Empty;

#if HAS_ADDRESSABLES
                    EditorAddressablesHelper.GetAddressablePathFromAssetPath(path, false);
#endif
                    
                    bool useAddressables = !string.IsNullOrEmpty(addressablesPath);
                    int buildIndex = buildIndexCache.GetValueOrDefault(path, -1);

                    var existingData = registry.sceneList.Find(x => x.guid == guid);

                    if (existingData != null) {
                        // Update existing entry
                        existingData.sceneAsset = sceneAsset;
                        existingData.name = sceneAsset.name;
                        existingData.buildIndex = buildIndex;
                        existingData.path = addressablesPath;

#if HAS_ADDRESSABLES
                        existingData.useAddressables = useAddressables;
#endif

                    }
                    else {
                        registry.sceneList.Add(new SceneData {
                            sceneAsset = sceneAsset,
                            guid = guid,
                            name = sceneAsset.name,
                            buildIndex = buildIndex,
                            path = addressablesPath,


#if HAS_ADDRESSABLES
                        existingData.useAddressables = useAddressables;
#endif
                        });
                    }
                    modified = true;
                }
            }

            if (modified) {
                EditorUtility.SetDirty(registry);
                AssetDatabase.SaveAssets();
            }
        }

        private static bool HasScene(string[] paths) {
            if (paths == null) return false;
            for (int i = 0; i < paths.Length; i++) {
                if (paths[i].EndsWith(".unity")) return true;
            }
            return false;
        }

#endregion

        #region full upadte (via menu)

        [MenuItem("Assets/Sync Scene References")]
        public static void UpdateRegistry() {
            var registry = GetRegistry();
            if (registry == null) {
                Debug.LogWarning("[Scene Registry] No SceneRegistry ScriptableObject found in the project.");
                return;
            }

            registry.sceneList.Clear();
            var buildIndexCache = GetBuildIndexCache();

            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
            foreach (string guid in sceneGuids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (path.StartsWith("Packages/")) continue;

                var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (sceneAsset == null) continue;

                string addressablesPath = string.Empty;
#if HAS_ADDRESSABLES
                addressablesPath = EditorAddressablesHelper.GetAddressablePathFromAssetPath(path, false);
#endif
                bool useAddressables = !string.IsNullOrEmpty(addressablesPath);
                int buildIndex = buildIndexCache.GetValueOrDefault(path, -1);
                addressablesPath = !string.IsNullOrEmpty(addressablesPath) ? addressablesPath : path;

                registry.sceneList.Add(new SceneData {
                    sceneAsset = sceneAsset,
                    guid = guid,
                    name = sceneAsset.name,
                    buildIndex = buildIndex,
                    path = addressablesPath,

#if HAS_ADDRESSABLES
                        existingData.useAddressables = useAddressables;
#endif
                });
            }

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Scene Registry] Full Sync Complete. Indexed {registry.sceneList.Count} scenes.");
        }

        #endregion

        #region helpers

        private static SceneRegistry GetRegistry() {
            string[] registryGuids = AssetDatabase.FindAssets("t:SceneRegistry");
            if (registryGuids.Length == 0) return null;

            string registryPath = AssetDatabase.GUIDToAssetPath(registryGuids[0]);
            return AssetDatabase.LoadAssetAtPath<SceneRegistry>(registryPath);
        }

        private static Dictionary<string, int> GetBuildIndexCache() {
            var cache = new Dictionary<string, int>();

            int index = 0;
            foreach (var scene in EditorBuildSettings.scenes) {
                cache[scene.path] = scene.enabled ? SceneUtility.GetBuildIndexByPath(scene.path) : -1;
            }
            return cache;
        }

        #endregion
    }
}