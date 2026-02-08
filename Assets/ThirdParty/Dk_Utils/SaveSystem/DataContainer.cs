using UnityEngine;
using System.Collections.Generic;
using Unity.Plastic.Newtonsoft.Json;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Dk_Utils.SaveSystem
{
    public class DataContainer
    {

        [System.Serializable]
        public class DataContainerInfo {
            public string containerName;

            public string relativeDirectory;
            public string fileName;
            public readonly string fileExtension = ".json";
            public bool encrypted = true;

            public Func<string> fileNamePrefix = null;

            internal DataContainerInfo() { }

            internal DataContainerInfo(string dataName, string fileName, string relativeDirectory = null, bool encrypted = true) {
                this.containerName = dataName;
                this.fileName = fileName;
                this.relativeDirectory = relativeDirectory;
                this.encrypted = encrypted;
            }

            internal DataContainerInfo(string dataName, Func<string> fileNamePrefix, string relativeDirectory = null, bool encrypted = true) {
                this.containerName = dataName;
                this.fileNamePrefix = fileNamePrefix;
                this.relativeDirectory = relativeDirectory;
                this.encrypted = encrypted;
            }
        }

        public DataContainerInfo info { get; protected set; } = new DataContainerInfo();

        public JsonSerializerSettings settings = new JsonSerializerSettings {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            PreserveReferencesHandling = PreserveReferencesHandling.Objects,
            Formatting = Formatting.Indented,
            TypeNameHandling = TypeNameHandling.All,
            ContractResolver = new IgnoreUnityPropertiesResolver(),
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            Converters = new List<JsonConverter> {
                new ScriptableObjectCreationConverter()
            },
        };

        protected DataContainer() {}

        internal DataContainer(string dataName, string fileName, string relativeDirectory = null, bool encrypted = true) {
            info = new DataContainerInfo(dataName, fileName, relativeDirectory, encrypted);
            SetValue("DataContainerHeader", info);
        }

        internal DataContainer(string dataName, Func<string> fileNamePrefix, string relativeDirectory = null, bool encrypted = true) {
            info = new DataContainerInfo(dataName, fileNamePrefix, relativeDirectory, encrypted);
            SetValue("DataContainerHeader", info);
        }

        public interface IInfo
        {
            public void SetValue(string key, object value);
        }

        public class Info<T> : IInfo
        {
            public string sceneName;
            public T value;

            public void SetValue(string key, object value) {
                if (value is T typedValue) {
                    this.value = typedValue;
                }
            }

        }

        private Dictionary<string, IInfo> dataDictionary = new Dictionary<string, IInfo>();

        public void SetValue<T>(string key, T value) {
            if (dataDictionary.ContainsKey(key)) {
                dataDictionary[key].SetValue(key, value);
            }
            else {
                dataDictionary[key] = new Info<T> { sceneName = key, value = value };
            }
        }

        public T GetValue<T>(string key) {
            if (dataDictionary.ContainsKey(key)) {
                if (dataDictionary[key] is Info<T> info) {
                    return info.value;
                }
            }
            Debug.LogWarning($"Key {key} not found in data dictionary or type mismatch.");
            return default;
        }

        public bool TryGetValue<T>(string key, out T value) {
            if (dataDictionary.ContainsKey(key)) {
                if (dataDictionary[key] is Info<T> info) {
                    value = info.value;
                    return true;
                }
            }
            value = default;
            return false;
        }

        public void RemoveValue(string key) {
            if (dataDictionary.ContainsKey(key)) {
                dataDictionary.Remove(key);
            }
            else {
                Debug.LogWarning($"Key {key} not found in data dictionary.");
            }
        }

        public void Clear() {
            dataDictionary.Clear();
        }



        #region save

        public bool Save(bool overrideFile = false) {
            string fileDirectory = GameSave.DEFAULT_PATH;

            if (!string.IsNullOrEmpty(info.relativeDirectory)) {
                fileDirectory = Path.Combine(fileDirectory, info.relativeDirectory);
            }

            if (!Directory.Exists(fileDirectory)) {
                Directory.CreateDirectory(fileDirectory);
            }

            string dataString = JsonConvert.SerializeObject(dataDictionary, settings);
            string newFileName = string.Empty;

            if (info.fileNamePrefix != null) {
                newFileName = info.fileNamePrefix.Invoke() + info.fileExtension;
            }
            else if(!string.IsNullOrEmpty(info.fileName)) {
                newFileName = info.containerName + " " + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + info.fileExtension;
            }
            //string fileName = SceneManager.GetActiveScene().name + " " + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + ".json";
            string filePath = Path.Combine(fileDirectory, info.fileName + info.fileExtension);

            if (File.Exists(filePath)) {
                if (overrideFile) {
                    File.Delete(filePath);
                }
                else {
                    Debug.LogError("File already exists. Use overrideFile to overwrite.");
                    return false;
                }
            }

            using FileStream fileStream = File.Create(filePath);
            if (info.encrypted) {
                return WriteEncryptedData(fileStream, dataString);
            }

            fileStream.Close();
            File.WriteAllText(filePath, dataString);
            return true;
        }

        private bool WriteEncryptedData(FileStream fileStream, string dataString) {
            using Aes aes = Aes.Create();
            aes.Key = new byte[32]; // 256-bit key
            aes.IV = new byte[16]; // 128-bit IV
            using ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using CryptoStream cryptoStream = new CryptoStream(
                fileStream,
                encryptor,
                CryptoStreamMode.Write
            );

            cryptoStream.Write(Encoding.ASCII.GetBytes(dataString));

            return true;
        }

        #endregion save

        #region load
        public void Load(string loadFilePath) {

            try {
                if (!File.Exists(loadFilePath)) {
                    return;
                }

                string dataString = info.encrypted ? ReadEncryptedData(loadFilePath) : File.ReadAllText(loadFilePath);
                dataDictionary = JsonConvert.DeserializeObject<Dictionary<string, IInfo>>(dataString, settings);
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
        }

        public static DataContainer Load(string loadFilePath, bool encrypted, JsonSerializerSettings settings = null) {
            try {
                if (!File.Exists(loadFilePath)) {
                    return null;
                }

                DataContainer container = new DataContainer();
                if(settings == null) {
                    settings = container.settings;
                }

                string dataString = encrypted ? ReadEncryptedData(loadFilePath) : File.ReadAllText(loadFilePath);
                container.dataDictionary = JsonConvert.DeserializeObject<Dictionary<string, IInfo>>(dataString, settings);

                container.info = container.GetValue<DataContainerInfo>("DataContainerHeader");
                return container;
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }

            return null;
        }

        public void LoadLatest() {
            string loadFilePath = GameSave.DEFAULT_PATH;

            if (!string.IsNullOrEmpty(info.relativeDirectory)) {
                loadFilePath = Path.Combine(loadFilePath, info.relativeDirectory);
            }

            try {
                if (string.IsNullOrEmpty(loadFilePath)) {
                    loadFilePath = GameSave.DEFAULT_PATH;
                    return;
                }

                string[] files = Directory.GetFiles(loadFilePath, "*.json", SearchOption.AllDirectories)
                    .OrderByDescending(File.GetLastWriteTime)
                    .ToArray();

                if(files.Length <= 0) {
                    return;
                }

                string dataString = info.encrypted ? ReadEncryptedData(files[files.Length - 1]) : File.ReadAllText(files[files.Length - 1]);
                dataDictionary = JsonConvert.DeserializeObject<Dictionary<string, IInfo>>(dataString, settings);

                info = GetValue<DataContainerInfo>("DataContainerHeader");
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
        }

        public static string ReadEncryptedData(string pathString) {
            byte[] fileBytes = File.ReadAllBytes(pathString);
            using Aes aes = Aes.Create();

            aes.Key = new byte[32]; // 256-bit key
            aes.IV = new byte[16]; // 128-bit IV

            using ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using MemoryStream memoryStream = new MemoryStream(fileBytes);
            using CryptoStream cryptoStream = new CryptoStream(
                memoryStream,
                decryptor,
                CryptoStreamMode.Read
            );

            using StreamReader reader = new StreamReader(cryptoStream);
            string decryptedString = reader.ReadToEnd();

            return decryptedString;
        }
        #endregion load
    }
}