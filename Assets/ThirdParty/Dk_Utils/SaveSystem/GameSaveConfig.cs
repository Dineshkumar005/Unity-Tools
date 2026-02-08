using UnityEngine;

namespace Dk_Utils.SaveSystem
{
    [CreateAssetMenu( fileName = "GameSaveConfig")]
    public class GameSaveConfig : ScriptableObject
    {
        public GameSave.RootPathMode RootPathMode = GameSave.RootPathMode.PersistentDataPath;
        public string BaseFolderName = "data";
        public string CustomRootPath;
        public bool alwaysEncrypt = false;
    }
}