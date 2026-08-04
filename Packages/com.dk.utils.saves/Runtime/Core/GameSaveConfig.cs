using UnityEngine;

namespace Dk_Utils.Saves {
    [CreateAssetMenu(menuName = "Dk_Utils/Game Save Config", fileName = "GameSaveConfig")]
    public class GameSaveConfig : ScriptableObject {
        public GameSave.RootPathMode RootPathMode = GameSave.RootPathMode.PersistentDataPath;
        public string BaseFolderName = "data";
        public string CustomRootPath;
        public bool alwaysEncrypt = false;
    }
}