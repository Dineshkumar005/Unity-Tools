#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
//using System.Linq;

namespace Dk_Utils
{
    public static class SceneHelper
    {

        public static bool IsSceneInBuild(string scenePathOrName)
        {
            // Get the scenes array once to avoid repeated property access
            var scenes = UnityEditor.EditorBuildSettings.scenes;

            if (scenePathOrName.EndsWith(".unity")) {
                for (int i = 0; i < scenes.Length; i++) {
                    if (scenes[i].path == scenePathOrName) {
                        return true;
                    }
                }
                return false;
            }

            // Case where we are checking by Name only
            for (int i = 0; i < scenes.Length; i++) {
                string path = scenes[i].path;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);

                if (name == scenePathOrName) {
                    return true;
                }
            }

            return false;
        }
    }
}


#endif
