//using UnityEngine;
//using System.Collections.Generic;
//using System.Collections;
//using System;
//using System.Linq;

//namespace Dk_Utils.Tools
//{
//    public class CoroutineManager : MonoBehaviour
//    {
//        private static CoroutineManager _instance;

//        [Serializable]
//        internal class CoroutineData
//        {
//            public object source;
//            public string id;
//            public IEnumerator routine;
//            public Coroutine coroutine;
//            public string tag => config.tag;

//            public CoroutineConfig config { get; private set; } = new CoroutineConfig();

//            public bool isPaused { get; protected set; } = false;

//            public bool isRunning => coroutine != null;

//            public CoroutineData(object source, string id, IEnumerator routine, CoroutineConfig config = null) {
//                this.source = source;
//                this.id = id;
//                this.routine = routine;
//                this.config = config;
//            }

//            public void Start() {
//                coroutine = instance.StartCoroutine(RoutineWrapper(routine));
//            }

//            private IEnumerator RoutineWrapper(IEnumerator routine) {

//                if (config.isPausable) {
//                    while (true) {
//                        if (isPaused)
//                            yield return null;
//                        else if (!routine.MoveNext())
//                            break;
//                        else
//                            yield return routine.Current;
//                    }
//                } else {
//                    yield return instance.StartCoroutine(routine);
//                }

//                Complete();
//            }

//            private void Complete() {
//                config.onComplete.Invoke();
//            }

//            public void Stop() {
//                if (coroutine != null) {
//                    instance.StopCoroutine(routine);
//                }
//            }

//            public void Pause() {
//                isPaused = true;
//            }

//            public void Resume() {
//                isPaused = false;
//            }

//            public override bool Equals(object obj) {
//                if (obj is CoroutineData other) {
//                    return id == other.id && source == other.source;
//                }
//                return false;
//            }

//            public override int GetHashCode() {
//                return HashCode.Combine(id, source);
//            }
//        }

//        [SerializeReference]
//        private List<CoroutineData> coroutines = new List<CoroutineData>();

//        private static CoroutineManager instance {
//            get {
//                if (_instance == null) {
//                    GameObject go = new GameObject("CoroutineManager");
//                    _instance = go.AddComponent<CoroutineManager>();
//                    DontDestroyOnLoad(go);
//                }
//                return _instance;
//            }
//        }

//        public class CoroutineConfig {
//            public string tag;
//            public Action onComplete;
//            public float timeOut;
//            public bool isPausable;
//        }

//#region Coroutine Manager

//        public static Coroutine StartManagedCoroutine(object source, IEnumerator routine, CoroutineConfig config = null) {
//            string id = Guid.NewGuid().ToString(); // fallback ID
//            return StartManagedCoroutine(source, id, routine, config);
//        }

//        public static Coroutine StartManagedCoroutine(object source, IEnumerator routine, string tag) {
//            string id = Guid.NewGuid().ToString(); // fallback ID
//            CoroutineConfig config = new CoroutineConfig() {
//                tag = tag,
//            };
//            return StartManagedCoroutine(source, id, routine, config);
//        }

//        public static Coroutine StartManagedCoroutine(object source, IEnumerator routine, Action onComplete) {
//            string id = Guid.NewGuid().ToString(); // fallback ID
//            CoroutineConfig config = new CoroutineConfig() {
//                onComplete = onComplete
//            };
//            return StartManagedCoroutine(source, id, routine, config);
//        }

//        public static Coroutine StartManagedCoroutine(object source, IEnumerator routine, bool isPauseable = false) {
//            string id = Guid.NewGuid().ToString(); // fallback ID
//            CoroutineConfig config = new CoroutineConfig() {
//                isPausable = isPauseable
//            };
//            return StartManagedCoroutine(source, id, routine, config);
//        }


//        public static Coroutine StartManagedCoroutine(object source, string id, IEnumerator routine, CoroutineConfig config = null) {
//            if(string.IsNullOrEmpty(id)) {
//                Debug.LogError("Coroutine ID cannot be null or empty");
//                return null;
//            }

//            CoroutineData data = new CoroutineData(source, id, routine, config);
//            if (instance.coroutines.Contains(data)) {
//                Debug.LogWarning($"Coroutine with ID {id} is already running. Stopping it first.");
//                StopManagedCoroutine(id, source);
//            }

//            instance.coroutines.Add(data);
//            data.Start();

//            return data.coroutine;
//        }

//        public static void StopManagedCoroutine(string id, object source) {
//            if (string.IsNullOrEmpty(id)) {
//                Debug.LogError("Coroutine ID cannot be null or empty");
//                return;
//            }

//            CoroutineData data = instance.coroutines.Find(c => c.id == id && c.source == source);
//            if (data != null) {
//                if (data.isRunning) {
//                    instance.StopCoroutine(data.coroutine);
//                }
//                instance.coroutines.Remove(data);
//            }
//            else {
//                Debug.LogWarning($"Coroutine with ID {id} not found.");
//            }
//        }

//        public static IEnumerator WaitUntil(Func<bool> condition, Action onComplete) {
//            yield return new WaitUntil(condition);
//            onComplete?.Invoke();
//        }

//        public static IEnumerator WaitForSeconds(float duration, Action onComplete) {
//            yield return new WaitForSeconds(duration);
//            onComplete?.Invoke();
//        }

//        public static List<Coroutine> FindWithAllTag(string tag) {
//            return instance.coroutines.FindAll(c => c.config.tag == tag).Select((x) => x.coroutine).ToList();
//        }

//        public static void StopByTag(string tag) {
//            var toStop = instance.coroutines.FindAll(c => c.config.tag == tag);
//            foreach (var data in toStop) {
//                if (data.isRunning) instance.StopCoroutine(data.coroutine);
//                instance.coroutines.Remove(data);
//            }
//        }

//        public void Pause(string id) {
//            instance.coroutines.Find(c => c.id == id)?.Pause();
//        }

//        public void Resume(string id) {
//            instance.coroutines.Find(c => c.id == id)?.Resume();
//        }

//        public static Coroutine Start(IEnumerator routine) {
//            return instance.StartCoroutine(routine);
//        }

//        public static void Stop(Coroutine coroutine) {
//            if (coroutine != null) {
//                instance.StopCoroutine(coroutine);
//            }
//        }

//        public static void StopAll() {
//            instance.coroutines.Clear();
//            instance.StopAllCoroutines();
//        }

//        public static void StopAllManagedCoroutines() {
//            foreach (var data in instance.coroutines) {
//                if (data.isRunning) {
//                    instance.StopCoroutine(data.coroutine);
//                }
//            }
//            instance.coroutines.Clear();
//        }

//        public static bool IsRunning(string id, object source) =>
//            instance.coroutines.Exists(c => c.id == id && c.source == source && c.isRunning);

//        public static bool IsAnyRunningForSource(object source) =>
//            instance.coroutines.Exists(c => c.source == source && c.isRunning);

//        public static List<string> GetRunningIDs(object source) =>
//            instance.coroutines.FindAll(c => c.source == source && c.isRunning).ConvertAll(c => c.id);


//        #endregion


//        private List<IEnumerator> updateRoutines = new();
//        private List<IEnumerator> fixedUpdateRoutines = new();

//        private void Update() {
//            coroutines.RemoveAll(c => !c.isRunning);
//            for (int i = updateRoutines.Count - 1; i >= 0; i--) {
//                var enumerator = updateRoutines[i];
//                if (enumerator == null) {
//                    updateRoutines.RemoveAt(i);
//                    continue;
//                }

//                bool hasNext = enumerator.MoveNext();

//                if (!hasNext) {
//                    updateRoutines.RemoveAt(i);
//                }
//                else if (enumerator.Current is WaitForEndOfFrame) {
//                    updateRoutines.RemoveAt(i);
//                    fixedUpdateRoutines.Add(enumerator);
//                }

//                switch (enumerator.Current) {
//                    case WaitForEndOfFrame _:
//                        break;
//                    case WaitForFixedUpdate _:
//                        break;
//                    case WaitUntil waitUntil:
//                        break;
//                    case WaitForSeconds waitForSeconds:
//                        break;
//                    case WaitWhile waitWhile:
//                        break;
//                    case WaitForSecondsRealtime waitForSecondsRealtime:
//                        break;
//                }


//            }
//        }

//        private void FixedUpdate() {
//            for (int i = fixedUpdateRoutines.Count - 1; i >= 0; i--) {
//                var enumerator = fixedUpdateRoutines[i];
//                if (enumerator == null) {
//                    fixedUpdateRoutines.RemoveAt(i);
//                    continue;
//                }

//                bool hasNext = enumerator.MoveNext();

//                if (!hasNext) {
//                    fixedUpdateRoutines.RemoveAt(i);
//                }
//                else if (enumerator.Current is not WaitForEndOfFrame) {
//                    fixedUpdateRoutines.RemoveAt(i);
//                    updateRoutines.Add(enumerator);
//                }
//            }
//        }



//        private void OnDestroy() {
//            _instance = null;
//            StopAllCoroutines();
//        }
//    }
//}