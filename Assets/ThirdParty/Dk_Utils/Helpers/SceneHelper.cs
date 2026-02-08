#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace Dk_Utils
{
    public static class SceneHelper
    {

        public static bool IsSceneInBuild(string scenePathOrName)
        {
            if (scenePathOrName.EndsWith(".unity"))
            {
                return EditorBuildSettings.scenes.Any(s => s.path == scenePathOrName);
            }

            return EditorBuildSettings.scenes.Any(s =>
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(s.path);
                return name == scenePathOrName;
            });
        }
    }
}


#endif
