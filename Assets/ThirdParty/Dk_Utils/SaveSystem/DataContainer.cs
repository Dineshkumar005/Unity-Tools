using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
//using System.Linq;

namespace Dk_Utils.SaveSystem
{
    public class DataContainer
    {
        #region container info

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

            public string GetFilePath(bool newFile = false) {
                string fileDirectory = GameSave.DEFAULT_PATH;

                if (!string.IsNullOrEmpty(relativeDirectory)) {
                    fileDirectory = Path.Combine(fileDirectory, relativeDirectory);
                }

                if (!Directory.Exists(fileDirectory)) {
                    Directory.CreateDirectory(fileDirectory);
                }

                string filePath = Path.Combine(fileDirectory, fileName + fileExtension);


                if (!newFile) {
                    return filePath;
                }

                string newFileName = string.Empty;

                if (fileNamePrefix != null) {
                    newFileName = fileNamePrefix.Invoke() + fileExtension;
                }
                else if (!string.IsNullOrEmpty(fileName)) {
                    newFileName = containerName + " " + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + fileExtension;
                }
                //string fileName = SceneManager.GetActiveScene().name + " " + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + ".json";
                string newFilePath = Path.Combine(fileDirectory, newFileName);
                return newFilePath;
            }
        }

        #endregion

        #region data

        [Serializable]
        public abstract class BaseData {
            public string sceneName;

            public abstract void SetValue(string key, object value);
            public abstract T GetValue<T>();
            public abstract object GetRawValue();
        }

        [System.Serializable]
        public class Data<T> : BaseData {
            [SerializeReference]
            public T value;

            public override void SetValue(string key, object value) {
                if (value is T typedValue) {
                    this.value = typedValue;
                }
            }

            public override TV GetValue<TV>() {
                if (value is TV castValue) {
                    return castValue;
                }
                return default;
            }

            public override object GetRawValue() {
                return value;
            }
        }

        #endregion

        #region fields

        public DataContainerInfo info { get; protected set; } = new DataContainerInfo();
        private Dictionary<string, BaseData> dataDictionary = new Dictionary<string, BaseData>();
        
        public bool isBusy { get; protected set; } = false;

        public JsonSerializerSettings settings = new JsonSerializerSettings {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            PreserveReferencesHandling = PreserveReferencesHandling.Objects,
            Formatting = Formatting.Indented,
            TypeNameHandling = TypeNameHandling.Auto,
            ContractResolver = new IgnoreUnityPropertiesResolver(),
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            Converters = new List<JsonConverter> {
                new ScriptableObjectCreationConverter()
            },
        };

        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        #endregion

        #region constructors

        protected DataContainer() {}

        internal DataContainer(string dataName, string fileName, string relativeDirectory = null, bool encrypted = true) {
            info = new DataContainerInfo(dataName, fileName, relativeDirectory, encrypted);
            SetValue("DataContainerHeader", info);
        }

        internal DataContainer(string dataName, Func<string> fileNamePrefix, string relativeDirectory = null, bool encrypted = true) {
            info = new DataContainerInfo(dataName, fileNamePrefix, relativeDirectory, encrypted);
            SetValue("DataContainerHeader", info);
        }

        internal static BaseData CreateInfo(Type type) {
            return Activator.CreateInstance(typeof(Data<>).MakeGenericType(type)) as BaseData;
        }

        #endregion

        #region get / set operations

        public void SetValue<T>(string key, T value) {
            if (dataDictionary.TryGetValue(key, out var info)) {
                info.SetValue(key, value);
            }
            else {
                dataDictionary[key] = new Data<T> { sceneName = key, value = value };
            }
        }

        public T GetValue<T>(string key) {
            if(dataDictionary.TryGetValue(key, out BaseData info)) {
                return info.GetValue<T>();
            }

            Debug.LogWarning($"Key {key} not found in data dictionary or type mismatch.");
            return default;
        }

        public object GetRawValue(string key) {
            if(dataDictionary.TryGetValue(key, out BaseData info)) {
                return info.GetRawValue();
            }

            Debug.LogWarning($"Key {key} not found in data dictionary or type mismatch.");
            return default;
        }

        public bool TryGetValue<T>(string key, out T value) {
            if (dataDictionary.TryGetValue(key, out BaseData info)) {
                value = info.GetValue<T>();
                return true;
            }

            Debug.LogWarning($"Key {key} not found in data dictionary or type mismatch.");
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

        #endregion

        #region save

        public bool Save(bool overrideFile = false) {

            string dataString = JsonConvert.SerializeObject(dataDictionary, settings);
            string filePath = info.GetFilePath(!overrideFile);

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

            cryptoStream.Write(Encoding.UTF8.GetBytes(dataString));
            return true;
        }

        #endregion save

        #region save async

        public async Task<bool> SaveAsync(bool overrideFile = false, bool serializeOnMainThread = false) {
            if (!_semaphore.Wait(0)) {
                Debug.LogWarning("Data Container is Busy");
                return false;
            }

            try {
                isBusy = true;
                string dataString = serializeOnMainThread ?
                    JsonConvert.SerializeObject(dataDictionary, settings) :
                    await Task.Run(() =>
                        JsonConvert.SerializeObject(dataDictionary, settings)
                    );

                string filePath = info.GetFilePath(!overrideFile);
                if (File.Exists(filePath)) {
                    if (overrideFile) {
                        File.Delete(filePath);
                    }
                    else {
                        throw new Exception("File already exists. Use overrideFile to overwrite.");
                    }
                }

                using FileStream fileStream = File.Create(filePath);
                if (info.encrypted) {
                    return await WriteEncryptedDataAsync(fileStream, dataString);
                }

                fileStream.Close();
                await File.WriteAllTextAsync(filePath, dataString);
                return true;
            }
            catch (Exception e) {
                Debug.LogError("Error Saving Async : " + e.Message);
            }
            finally {
                isBusy = false;
                _semaphore.Release();
            }

            return false;
        }

        private async Task<bool> WriteEncryptedDataAsync(FileStream fileStream, string dataString) {
            using Aes aes = Aes.Create();
            aes.Key = new byte[32]; // 256-bit key
            aes.IV = new byte[16]; // 128-bit IV
            using ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using CryptoStream cryptoStream = new CryptoStream(
                fileStream,
                encryptor,
                CryptoStreamMode.Write
            );

            await cryptoStream.WriteAsync(Encoding.UTF8.GetBytes(dataString));
            return true;
        }

        #endregion


        #region load
        public void Load(string loadFilePath) {

            try {
                if (!File.Exists(loadFilePath)) {
                    return;
                }

                string dataString = info.encrypted ? ReadEncryptedData(loadFilePath) : File.ReadAllText(loadFilePath);
                dataDictionary = JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings);
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
        }

        public static DataContainer Load(string loadFilePath, bool encrypted, JsonSerializerSettings settings = null) {
            try {
                if (!File.Exists(loadFilePath)) {
                    throw new FileNotFoundException($"File not Found {loadFilePath}");
                }

                DataContainer container = new DataContainer();
                if(settings == null) {
                    settings = container.settings;
                }

                string dataString = encrypted ? ReadEncryptedData(loadFilePath) : File.ReadAllText(loadFilePath);
                var dictionary = JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings);
                if (dictionary == null)
                    throw new Exception("Failed to deserialize save data.");

                container.dataDictionary = dictionary;

                var header = container.GetValue<DataContainerInfo>("DataContainerHeader");
                if (header == null)
                    throw new Exception("Save file missing DataContainerHeader.");

                container.info = header;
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

                string[] files = Directory.GetFiles(loadFilePath, "*.json", SearchOption.AllDirectories);
                Array.Sort(files, CompareFilesByDate);

                if (files.Length <= 0) {
                    return;
                }

                string dataString = info.encrypted ? ReadEncryptedData(files[files.Length - 1]) : File.ReadAllText(files[files.Length - 1]);
                dataDictionary = JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings);

                info = GetValue<DataContainerInfo>("DataContainerHeader");
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
        }

        private static int CompareFilesByDate(string x, string y) {
            DateTime dateX = File.GetLastWriteTime(x);
            DateTime dateY = File.GetLastWriteTime(y);

            // To get descending order (newest first), we compare Y to X
            return dateY.CompareTo(dateX);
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

        #region LoadAsync

        public async Task LoadAsync(string loadFilePath, bool serializeOnMainThread = false) {
            if (!_semaphore.Wait(0)) {
                Debug.LogWarning("Data Container is Busy");
                return;
            }

            try {
                isBusy = true;
    
                if (!File.Exists(loadFilePath)) {
                    throw new FileNotFoundException($"File not Found {loadFilePath}");
                }

                string dataString = info.encrypted ?
                    await ReadEncryptedDataAsync(loadFilePath) :
                    await File.ReadAllTextAsync(loadFilePath);

                dataDictionary = serializeOnMainThread ?
                    JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings) :
                    await Task.Run(() =>
                        JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings)
                );
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
            finally {
                isBusy = false;
                _semaphore.Release();
            }
        }

        public async Task LoadLatestAsync(bool serializeOnMainThread = false) {
            string loadFilePath = GameSave.DEFAULT_PATH;

            if (!string.IsNullOrEmpty(info.relativeDirectory)) {
                loadFilePath = Path.Combine(loadFilePath, info.relativeDirectory);
            }

            try {
                if (string.IsNullOrEmpty(loadFilePath)) {
                    loadFilePath = GameSave.DEFAULT_PATH;
                    return;
                }

                string[] files = Directory.GetFiles(loadFilePath, "*.json", SearchOption.AllDirectories);
                Array.Sort(files, CompareFilesByDate);

                if (files.Length <= 0) {
                    return;
                }

                string dataString = info.encrypted ? 
                    await ReadEncryptedDataAsync(files[files.Length - 1]) : 
                    await File.ReadAllTextAsync(files[files.Length - 1]);

                dataDictionary = serializeOnMainThread ?
                    JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings) :
                    await Task.Run(() =>
                        JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings)
                );

                info = GetValue<DataContainerInfo>("DataContainerHeader");
            }
            catch (Exception e) {
                Debug.LogError("Error loading save file: " + e.Message);
            }
        }

        public static async Task<DataContainer> LoadAsync(string loadFilePath, bool encrypted, JsonSerializerSettings settings = null, bool serializeOnMainThread = false) {
            try {
                return await AsyncLoader(loadFilePath, encrypted, settings, serializeOnMainThread);
            }
            catch (Exception e) {
                Debug.Log("Async Load Error : " + e.Message);
                return null;
            }
        }

        private static async Task<DataContainer> AsyncLoader(string loadFilePath, bool encrypted, JsonSerializerSettings settings = null, bool serializeOnMainThread = false) {
            if (!File.Exists(loadFilePath)) {
                throw new FileNotFoundException($"File not Found {loadFilePath}");
            }

            DataContainer container = new DataContainer();
            settings = settings ?? container.settings;

            string dataString = encrypted ?
                await ReadEncryptedDataAsync(loadFilePath) :
                await File.ReadAllTextAsync(loadFilePath);

            var dictionary = serializeOnMainThread ?
                JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings) :
                await Task.Run(() =>
                    JsonConvert.DeserializeObject<Dictionary<string, BaseData>>(dataString, settings)
            );
            if (dictionary == null)
                throw new Exception("Failed to deserialize save data.");

            container.dataDictionary = dictionary;

            var header = container.GetValue<DataContainerInfo>("DataContainerHeader");
            if (header == null)
                throw new Exception("Save file missing DataContainerHeader.");

            container.info = header;

            return container;
        }

        public static async Task<string> ReadEncryptedDataAsync(string pathString) {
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
            string decryptedString = await reader.ReadToEndAsync();

            return decryptedString;
        }

        #endregion
    }
}