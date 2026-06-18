using Dk_Utils.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Dk_Utils.Tools.Scheduling
{
    /// <summary>
    /// A Magical Coroutine Manager
    /// </summary>
    public partial class Chronos : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() {
            if(_instance != null) {
                GameObject.Destroy(_instance);
                _instance = null;
            }

            if (_instance == null) {
                _instance = new GameObject("Chronos").AddComponent<Chronos>();
                DontDestroyOnLoad(_instance);
                idCounter = 0;
            }
        }

        #region Instance/Static
        private static Chronos _instance;

        private static Chronos instance {
            get {
                if (_instance == null) {
                    Initialize();
                }
                return _instance;
            }
        }


        public static ChronosLeyLink Start(IEnumerator<ChronosPulse> routine, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
            var data = GenerateCoroutineData(routine, tag, priority, timeout, onComplete);

            Start(data);
            return new ChronosLeyLink(data);
        }

        public static ChronosLeyLink StartWaitForSeconds(float duration, Action onComplete) {
            IEnumerator<ChronosPulse> routine = instance.GetTimingYieldInstruction(new WaitForSeconds(duration));

            var data = GenerateCoroutineData(routine, onComplete: onComplete);
            Start(data);
            return new ChronosLeyLink(data);
        }

        public static ChronosLeyLink StartWaitWhile(Func<bool> predicate, Action onComplete) {
            IEnumerator<ChronosPulse> routine = instance.GetTimingYieldInstruction(new WaitWhile(predicate));

            var data = GenerateCoroutineData(routine, onComplete: onComplete);
            Start(data);
            return new ChronosLeyLink(data);
        }

        private static LayLine GenerateCoroutineData(IEnumerator<ChronosPulse> routine, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
            int id = ++idCounter;
            
/*
            var data = new CoroutineData(id, routine, tag, priority, timeout, onComplete);

            data.yieldInstruction = routine.Current;
            data.yieldInstruction?.Start();
            data.updateMode = data.yieldInstruction?.updateMode ?? UpdateMode.Update;
*/
            return new LayLine(id, routine, tag, priority, timeout, onComplete);
        }

        private static void Start(LayLine coroutineData) {
            var newList = instance.GetRoutineList(coroutineData.updateMode, coroutineData.priority, true);
            newList.Add(coroutineData);

            instance.layMap[coroutineData.id] = coroutineData;
        }


        private IEnumerator<ChronosPulse> GetTimingYieldInstruction(ChronosPulse yieldInstruction) {
            yield return yieldInstruction;
        }

        public static void StopCoroutineByID(int id) {
            if (instance.layMap.ContainsKey(id)) {
                var routine = instance.layMap[id];

                if (routine != null) {
                    instance.layMap.Remove(id);
                    instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
                }
            }
        }

        public static void StopAllCoroutineWithTag(string tag) {
            _keyBuffer.Clear();
            foreach (var routine in instance.layMap.Values) {
                if(routine.tag == tag) {
                    _keyBuffer.Add(routine.id);
                    instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
                }
            }

            foreach (var id in _keyBuffer) {
                instance.layMap.Remove(id);
            }
        }

        public static void StopManaged(ChronosLeyLink handle) {
            if (instance.layMap.ContainsKey(handle.id)) {
                var routine = instance.layMap[handle.id];
                instance.layMap.Remove(routine.id);
                instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
            }
        }

        public static void PauseCoroutine(int id) {
            if (instance.layMap.ContainsKey(id)) {
                var routine = instance.layMap[id];
                routine.Pause();
            }
        }

        public static void ResumeCoroutine(int id) {
            if (instance.layMap.ContainsKey(id)) {
                var routine = instance.layMap[id];
                routine.Continue();
            }
        }

        #endregion


        public const int MAX_PRIORITY = 256;

        private List<LayLine>[] updateLayLines = new List<LayLine>[MAX_PRIORITY];
        private List<LayLine>[] fixedUpdateLayLines = new List<LayLine>[MAX_PRIORITY];
        private List<LayLine>[] endOfFrameLayLines = new List<LayLine>[MAX_PRIORITY];
        private Coroutine endOfFramePulseGenerator;

        private Dictionary<int, LayLine> layMap = new();

        private static readonly List<int> _keyBuffer = new();
        private static readonly WaitForEndOfFrame endOfFramePulses = new WaitForEndOfFrame();
        private static int idCounter;


        private void Awake() {
            endOfFramePulseGenerator = base.StartCoroutine(EndOfFrameWatcher());
        }

        private void Update() {
            UpdateRoutines(updateLayLines, ChronosPhase.Update);
        }

        private void FixedUpdate() {
            UpdateRoutines(fixedUpdateLayLines, ChronosPhase.FixedUpdate);
        }

        private IEnumerator EndOfFrameWatcher() {
            while (true) {
                yield return endOfFramePulses;
                UpdateRoutines(endOfFrameLayLines, ChronosPhase.EndOfFrame);
            }
        }


        private void SwitchUpdateMode(ChronosPhase fromMode, LayLine data) {
            if (fromMode == data.updateMode)
                return;

            // Remove from current
            GetRoutineList(fromMode, data.priority)?.Remove(data);

            // Add to new
            var newList = GetRoutineList(data.updateMode, data.priority, true);
            newList.Add(data);
        }


        private List<LayLine> GetRoutineList(ChronosPhase mode, int priority, bool createIfMissing = false) {
            switch (mode) {
                case ChronosPhase.Update:
                    if (createIfMissing && updateLayLines[priority] == null)
                        updateLayLines[priority] = new();
                    return updateLayLines[priority];
                case ChronosPhase.FixedUpdate:
                    if (createIfMissing && fixedUpdateLayLines[priority] == null)
                        fixedUpdateLayLines[priority] = new();
                    return fixedUpdateLayLines[priority];
                case ChronosPhase.EndOfFrame:
                    if (createIfMissing && endOfFrameLayLines[priority] == null)
                        endOfFrameLayLines[priority] = new();
                    return endOfFrameLayLines[priority];
            }
            return null;
        }

        private void UpdateRoutines(List<LayLine>[] routinesList, ChronosPhase updateMode) {
            for (int i = 0; i < MAX_PRIORITY; i++) {
                List<LayLine> routines = routinesList[i];
                if (routines == null || routines.Count == 0)
                    continue;

                for (int j = routines.Count - 1; j >= 0; j--) {
                    var routine = routines[j];
                    if (routine == null) {
                        routines.RemoveAt(j);
                        continue;
                    }

                    if (!routine.Tick()) {
                        if (routine.isRunning) {
                            SwitchUpdateMode(updateMode, routine);
                        }
                        else {
                            layMap.Remove(routine.id);
                            routines.RemoveAt(j);
                        }
                    }
                }
            }
        }


        private void OnDisable() {
            if (endOfFramePulseGenerator != null) {
                base.StopCoroutine(endOfFramePulseGenerator);
            }
        }

        private void OnDestroy() {
            if (endOfFramePulseGenerator != null) {
                base.StopCoroutine(endOfFramePulseGenerator);
            }
        }

        #region blcking unity functions
        [System.Obsolete("Unity coroutine function, use RunCoroutine instead.", true)]
        public new Coroutine StartCoroutine(System.Collections.IEnumerator routine) { return null; }

        [System.Obsolete("Unity coroutine function, use RunCoroutine instead.", true)]
        public new Coroutine StartCoroutine(string methodName, object value) { return null; }

        [System.Obsolete("Unity coroutine function, use RunCoroutine instead.", true)]
        public new Coroutine StartCoroutine(string methodName) { return null; }

        [System.Obsolete("Unity coroutine function, use RunCoroutine instead.", true)]
        public new Coroutine StartCoroutine_Auto(System.Collections.IEnumerator routine) { return null; }

        [System.Obsolete("Unity coroutine function, use KillCoroutines instead.", true)]
        public new void StopCoroutine(string methodName) { }

        [System.Obsolete("Unity coroutine function, use KillCoroutines instead.", true)]
        public new void StopCoroutine(System.Collections.IEnumerator routine) { }

        [System.Obsolete("Unity coroutine function, use KillCoroutines instead.", true)]
        public new void StopCoroutine(Coroutine routine) { }

        [System.Obsolete("Unity coroutine function, use KillCoroutines instead.", true)]
        public new void StopAllCoroutines() { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void Destroy(UnityEngine.Object obj) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void Destroy(UnityEngine.Object obj, float f) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void DestroyObject(UnityEngine.Object obj) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void DestroyObject(UnityEngine.Object obj, float f) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void DestroyImmediate(UnityEngine.Object obj) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void DestroyImmediate(UnityEngine.Object obj, bool b) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void Instantiate(UnityEngine.Object obj) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void Instantiate(UnityEngine.Object original, Vector3 position, Quaternion rotation) { }

        [System.Obsolete("Use your own GameObject for this.", true)]
        public new static void Instantiate<T>(T original) where T : UnityEngine.Object { }

        [System.Obsolete("Just.. no.", true)]
        public new static T FindObjectOfType<T>() where T : UnityEngine.Object { return null; }

        [System.Obsolete("Just.. no.", true)]
        public new static UnityEngine.Object FindObjectOfType(System.Type t) { return null; }

        [System.Obsolete("Just.. no.", true)]
        public new static T[] FindObjectsOfType<T>() where T : UnityEngine.Object { return null; }

        [System.Obsolete("Just.. no.", true)]
        public new static UnityEngine.Object[] FindObjectsOfType(System.Type t) { return null; }

        [System.Obsolete("Just.. no.", true)]
        public new static void print(object message) { }

        #endregion
    }
}