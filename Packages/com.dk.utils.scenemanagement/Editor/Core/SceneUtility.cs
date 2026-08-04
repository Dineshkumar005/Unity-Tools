using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.SceneManagement.Editor {
    internal class SceneUtility {
        internal static void AddToBuildSettings(string scenePath) {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Any(s => s.path == scenePath)) {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[SceneSync] Added '{scenePath}' to Build Settings.");
            }
        }

        internal static void RemoveFromBuildSettings(string scenePath) {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != scenePath).ToArray();
            EditorBuildSettings.scenes = scenes;
            Debug.Log($"[SceneSync] Removed '{scenePath}' from Build Settings to prevent double-packing.");
        }

        internal static void EnableInBuildSettings(string scenePath) {
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++) {
                if (scenes[i].path == scenePath) {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes; // Re-assigning array marks build settings dirty
                    Debug.Log($"[SceneSync] Enabled '{scenePath}' in Build Settings.");
                    break;
                }
            }
        }

        internal static void PromptEnableInBuild(string scenePath) {
            int option = EditorUtility.DisplayDialogComplex(
                "Enable Scene in Build Settings?",
                $"Scene is missing from Build Settings. Would you like to enable the following scene in build settings?\n\n{scenePath}",
                "Enable in Build",
                "Cancel",
                "Open Build Settings"
            );

            if (option == 0) {
                EnableInBuildSettings(scenePath);
            }
            else if (option == 2) {
                UnityEditor.BuildPlayerWindow.ShowBuildPlayerWindow();
            }
        }

        internal static void PromptAddToBuild(string scenePath) {
            int option = EditorUtility.DisplayDialogComplex(
                "Add Scene to Build Settings?",
                $"Scene is missing from Build Settings. Would you like to add the following scene to build settings?\n\n{scenePath}",
                "Add to Build",
                "Cancel",
                "Open Build Settings"
            );

            if (option == 0) {
                AddToBuildSettings(scenePath);
            }
            else if (option == 2) {
                UnityEditor.BuildPlayerWindow.ShowBuildPlayerWindow();
            }
        }

        internal static void PromptRemoveFromBuild(string scenePath) {
            int option = EditorUtility.DisplayDialogComplex(
                "Remove Scene from Build Settings?",
                $"This scene is marked Addressable but is also included in Build Settings (Double-packed!).\n\nWould you like to remove it from Build Settings?\n\n{scenePath}",
                "Remove from Build",
                "Cancel",
                "Open Build Settings"
            );

            if (option == 0) {
                RemoveFromBuildSettings(scenePath);
            }
            else if (option == 2) {
                UnityEditor.BuildPlayerWindow.ShowBuildPlayerWindow();
            }
        }

        internal static int GetBuildIndexByPath(string scenePath) {
            int notEnabledCount = 0;

            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++) {
                var scene = EditorBuildSettings.scenes[i];
                if (scene.path == scenePath) {
                    if (!scene.enabled) {
                        return -1;
                    }

                    return i - notEnabledCount;
                } 
                else if(!scene.enabled) {
                    notEnabledCount++;
                }
            }

            return -1;
        }
    }
}