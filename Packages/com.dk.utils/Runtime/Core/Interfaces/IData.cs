#if HAS_NETCODE

using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Dk_Utils.Netcode {
    public interface IData {
        public object GetData();
    }

    public struct CompressedNetworkType : INetworkSerializable {
        private string m_CompressedName;
        private Type m_CachedType;

        public Type Type {
            get {
                // Resolve and cache the type on first access
                if (m_CachedType == null && !string.IsNullOrEmpty(m_CompressedName)) {
                    m_CachedType = Decompress(m_CompressedName);
                    if (m_CachedType == null) {
                        Debug.LogError($"[Netcode] Failed to decompress type: {m_CompressedName}");
                    }
                }
                return m_CachedType;
            }
            set {
                m_CachedType = value;
                m_CompressedName = Compress(value);
            }
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
            serializer.SerializeValue(ref m_CompressedName);
        }

        private static readonly Dictionary<string, Type> s_TypeCache = new Dictionary<string, Type>();

        public static string Compress(Type type) {
            if (type == null) return string.Empty;

            // Return format: "MyNamespace.MyClass, Assembly-CSharp"
            return $"{type.FullName}, {type.Assembly.GetName().Name}";
        }

        public static Type Decompress(string compressedName) {
            if (string.IsNullOrEmpty(compressedName)) return null;

            if (s_TypeCache.TryGetValue(compressedName, out Type cachedType)) {
                return cachedType;
            }
            
            Type resolvedType = Type.GetType(compressedName);

            if (resolvedType == null) {
                int commaIndex = compressedName.IndexOf(',');
                string fullName = commaIndex == -1 ? compressedName : compressedName.Substring(0, commaIndex).Trim();

                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                    resolvedType = assembly.GetType(fullName);
                    if (resolvedType != null) break;
                }
            }

            if (resolvedType != null) {
                s_TypeCache[compressedName] = resolvedType;
            }
            else {
                Debug.LogError($"[Netcode] Failed to resolve type: '{compressedName}'. Ensure it isn't stripped by IL2CPP!");
            }

            return resolvedType;
        }
    }

    public interface INetworkSerializableData : IData, INetworkSerializable {

        public static INetworkSerializableData From<T>(T data) {
            var type = data.GetType();

            if (type.IsPrimitive) {
                var propertyType = typeof(PrimitiveData<>).MakeGenericType(type);

                return (INetworkSerializableData)Activator.CreateInstance(propertyType)!;
            }

            if (typeof(INetworkSerializeByMemcpy).IsAssignableFrom(type)) {
                var propertyType = typeof(MemcpyData<>).MakeGenericType(type);

                return (INetworkSerializableData)Activator.CreateInstance(propertyType)!;
            }

            if (typeof(INetworkSerializable).IsAssignableFrom(type)) {
                var propertyType = typeof(NetworkSerializableData<>).MakeGenericType(type);

                return (INetworkSerializableData)Activator.CreateInstance(propertyType)!;
            }

            return null;
        }

        public static INetworkSerializableData FromPrimitive<T1>(T1 data) where T1 : unmanaged, IComparable, IConvertible, IComparable<T1>, IEquatable<T1> {
            return new PrimitiveData<T1>(data);
        }

        public static INetworkSerializableData FromUnmanaged<T1>(T1 data) where T1 : unmanaged, INetworkSerializeByMemcpy {
            return new MemcpyData<T1>(data);
        }

        public static INetworkSerializableData FromNetworkSerializable<T1>(T1 data) where T1 : INetworkSerializable {
            return new NetworkSerializableData<T1>(data);
        }
    }



    public struct PrimitiveData<T> : INetworkSerializableData where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> {
        public T data;

        public PrimitiveData(T value) {
            this.data = value;
        }

        public object GetData() {
            return data;
        }

        public void NetworkSerialize<T1>(BufferSerializer<T1> serializer) where T1 : IReaderWriter {
            serializer.SerializeValue(ref data);
        }
    }


    public struct MemcpyData<T> : INetworkSerializableData where T : unmanaged, INetworkSerializeByMemcpy {
        public T data;

        public MemcpyData(T value) {
            this.data = value;
        }

        public object GetData() {
            return data;
        }

        public void NetworkSerialize<T1>(BufferSerializer<T1> serializer) where T1 : IReaderWriter {
            serializer.SerializeValue(ref data);
        }
    }


    public struct NetworkSerializableData<T> : INetworkSerializableData where T : INetworkSerializable {
        internal CompressedNetworkType dataType;
        public T data;

        public NetworkSerializableData(T data) {
            this.data = data;
            dataType = new CompressedNetworkType() {
                Type = data.GetType()
            };
        }

        public object GetData() {
            return data;
        }

        public void NetworkSerialize<T1>(BufferSerializer<T1> serializer) where T1 : IReaderWriter {
            if (serializer.IsWriter) {
                serializer.GetFastBufferWriter().WriteValueSafe(data);
            }
            else if (serializer.IsReader) {
                data = (T) Activator.CreateInstance(dataType.Type);
                data.NetworkSerialize(serializer);
            }
        }
    }

    public struct DataWrapper : INetworkSerializable {
        public INetworkSerializableData data;
        internal CompressedNetworkType dataType;

        public object GetData() {
            return data.GetData();
        }

        public DataWrapper(INetworkSerializableData propertyData) {
            dataType = new CompressedNetworkType() {
                Type = propertyData.GetType()
            };
            data = propertyData;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
            serializer.SerializeValue(ref dataType);

            if (serializer.IsWriter) {
                serializer.GetFastBufferWriter().WriteValueSafe(data);
            }
            else if (serializer.IsReader) {
                data = Activator.CreateInstance(dataType.Type) as INetworkSerializableData;
                data.NetworkSerialize(serializer);
            }
        }

        public static bool TryGetWrappedData(object data, out DataWrapper dataWrapper) {
            var serializableData = INetworkSerializableData.From(data);
            dataWrapper = serializableData == null ? default : new DataWrapper(serializableData);
            return serializableData != null;
        }
    }
}

#endif