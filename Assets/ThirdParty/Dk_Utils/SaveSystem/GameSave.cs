using System;
//using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;


namespace Dk_Utils.SaveSystem
{
    public class GameSave : ScriptableObject
    {

        public enum RootPathMode {
            PersistentDataPath,
            DataPath,
            CustomPath
        }

        public static string BaseFolderName => instance.config.BaseFolderName;
        public static RootPathMode rootPathMode => instance.config.RootPathMode;
        public static string CustomRootPath => instance.config.CustomRootPath;

        public static string rootPath {
            get {
                switch (rootPathMode) {
                    case RootPathMode.PersistentDataPath:
                        return Application.persistentDataPath;
                    case RootPathMode.DataPath:
                        return Application.dataPath;
                    case RootPathMode.CustomPath:
                        return CustomRootPath;
                    default:
                        return null;
                }
            }
        }


        private static GameSave _instance;
        private static GameSave instance {
            get {
                if (!_instance) {
                    _instance = ScriptableObject.CreateInstance<GameSave>();
                }
                return _instance;
            }
        }
        public static string DEFAULT_PATH =>  Path.Combine(rootPath, BaseFolderName);

        private DataContainer globalData = null;


        public static DataContainer GlobalData => instance.globalData;
        private GameSaveConfig _config;

        public GameSaveConfig config {
            get {
                if(_config == null) {
                    _config = Resources.Load<GameSaveConfig>("GameSaveConfig") ?? ScriptableObject.CreateInstance<GameSaveConfig>();
                }
                return _config;
            }
        }


        private Dictionary<string, DataContainer> gameDataDictionary = new();



        private void Awake() {
            if(_instance == null) {
                _instance = this;
            }

            if(_instance != this) {
                DestroyImmediate(this);
            }

            if (!Directory.Exists(DEFAULT_PATH)) {
                Directory.CreateDirectory(DEFAULT_PATH);
            }

            globalData = new DataContainer(
                "GameData",
                "Game Data",
                encrypted: config.alwaysEncrypt
            );

            globalData.LoadLatest();
        }

        public static DataContainer GetData(string name) {
            if(instance.gameDataDictionary.TryGetValue(name, out DataContainer data)) {
                return data;
            }
            return null;
        }


        public static DataContainer CreateData(string dataName, string fileName, string relativeDirectory = null, bool encrypted = true) {
            if (instance.gameDataDictionary.TryGetValue(dataName, out DataContainer data)) {
                return data;
            }

            var dataContainer = new DataContainer(
                dataName,
                fileName,
                relativeDirectory,
                encrypted
            );

            instance.gameDataDictionary[dataName] = dataContainer;
            return dataContainer;
        }


        public static void CreateData(string dataName, Func<string> fileNamePrefix, string relativeDirectory = null, bool encrypted = true) {
            instance.gameDataDictionary[dataName] = new DataContainer(
                dataName,
                fileNamePrefix,
                relativeDirectory,
                encrypted
            );
        }


        public static T GetValue<T>(string key) {
            if (instance.globalData == null) {
                return default;
            }

            return instance.globalData.GetValue<T>(key);
        }

        public static bool TryGetValue<T>(string key, out T value) {
            if (instance.globalData == null) {
                value = default;
                return false;
            }

            return instance.globalData.TryGetValue(key, out value);
        }

        public static void SetValue<T>(string key, T value) {
            instance.globalData?.SetValue(key, value);
        }

        public static void SaveData(bool overrideData = false, bool serializeOnMainThread = false) {
            if (instance.globalData == null) {
                Debug.LogError("No game data to save.");
                return;
            }
            instance.globalData.Save(overrideData);
        }

        public static async Task SaveDataAsync(bool overrideData = false, bool serializeOnMainThread = false) {
            if (instance.globalData == null) {
                Debug.LogError("No game data to save.");
                return;
            }

            await instance.globalData.SaveAsync(overrideData, serializeOnMainThread);
        }

        public static DataContainer LoadData(string path = null, bool encrypted = true) {
            if (!File.Exists(path)) {
                Debug.LogError($"File {path} does not exist.");
                return null;
            }

            DataContainer data = DataContainer.Load(path, encrypted);
            instance.gameDataDictionary[data.info.containerName] = data;
            return data;
        }

        public static async Task<DataContainer> LoadDataAsync(string path = null, bool encrypted = true, bool serializeOnMainThread = false) {
            if (!File.Exists(path)) {
                Debug.LogError($"File {path} does not exist.");
                return null;
            }

            DataContainer data = await DataContainer.LoadAsync(path, encrypted, null, serializeOnMainThread);
            instance.gameDataDictionary[data.info.containerName] = data;
            return data;
        }

        public static string[] GetAllSaves(string path = null, string pattern = "*.json") {
            if (string.IsNullOrEmpty(path)) {
                path = DEFAULT_PATH;
            }
            if (!Directory.Exists(path)) {
                return new string[0];
            }
            return Directory.GetFiles(path, pattern, SearchOption.AllDirectories).Select(Path.GetFileName).ToArray();
        }

        public static Dictionary<string, string> GetAllSavesWithPath(string path = null, string pattern = "*.json") {
            if (string.IsNullOrEmpty(path)) {
                path = DEFAULT_PATH;
            }
            if (!Directory.Exists(path)) {
                return null;
            }

            string[] files = Directory.GetFiles(path, pattern, SearchOption.AllDirectories);
            Dictionary<string, string> saves = new Dictionary<string, string>();

            foreach (string filePath in files) {
                string fileName = Path.GetFileName(filePath);

                // Manual check to prevent "An item with the same key has already been added"
                if (!saves.ContainsKey(fileName)) {
                    saves.Add(fileName, filePath);
                }
            }

            return saves;
        }

        public static string[] GetAllSavesPath(string path = null, string pattern = "*.json") {
            if (string.IsNullOrEmpty(path)) {
                path = DEFAULT_PATH;
            }
            if (!Directory.Exists(path)) {
                return null;
            }

            return Directory.GetFiles(path, pattern, SearchOption.AllDirectories);
        }
    }
}