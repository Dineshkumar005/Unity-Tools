using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Extensions {
    public static class Misc {
        public static int NextOf(this int value, int size) {
            return (value + 1) % size;
        }

        public static int GetClosestHitIndex(this RaycastHit[] hits, int hitCount, Transform root = null) {
            int closestIndex = -1;
            float minDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++) {
                // Skip hits on the object itself or its children
                if (root != null && hits[i].transform.root == root)
                    continue;

                // Found a potential candidate
                if (hits[i].distance < minDistance) {
                    minDistance = hits[i].distance;
                    closestIndex = i;
                }
            }

            return closestIndex;
        }

        public static void Buffer<T>(this List<T> buffer, ICollection<T> values) {
            buffer.Clear();
            foreach (T item in values) {
                buffer.Add(item);
            }
        }

        public static void BufferKeys<T, K>(this List<T> buffer, Dictionary<T, K> dictionary) {
            buffer.Clear();
            foreach (var item in dictionary) {
                buffer.Add(item.Key);
            }
        }

        public static void BufferValues<T, K>(this List<K> buffer, Dictionary<T, K> dictionary) {
            buffer.Clear();
            foreach (var item in dictionary) {
                buffer.Add(item.Value);
            }
        }

        public static T[] SubArray<T>(this T[] array, int startIndex, int length = -1) {
            if(length == -1) {
                length = array.Length - startIndex;
            }

            if(length == startIndex) {
                return Array.Empty<T>();
            }

            T[] result = new T[length];
            Array.Copy(array, startIndex, result, 0, length);
            return result;
        }
    }
}