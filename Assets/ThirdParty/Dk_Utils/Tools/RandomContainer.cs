using Dk_Utils.Extensions;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools {

    [System.Serializable]
    public class RandomContainer<T> {
        public T defaultValue;
        public List<T> values;
        public bool randomize;

        private int current = -1;
        public RandomContainer() { }

        public RandomContainer(params T[] elements) {
            foreach (var e in elements) {
                values.Add(e);
            }
        }

        public T GetCurrentClip() {
            if (current == -1) {
                return defaultValue;
            }
            return values[current];
        }

        public T MoveToNextNext() {
            if (values.Count <= 0) {
                return defaultValue;
            }

            current = randomize ? UnityEngine.Random.Range(0, values.Count) : current.NextOf(values.Count);
            return values[current];
        }

        public void Reset() {
            current = -1;
        }

        public static implicit operator T(RandomContainer<T> container) {
            return container.GetCurrentClip();
        }

        public bool IsEmpty() {
            return values == null && values.Count <= 0;
        }
    }
}
