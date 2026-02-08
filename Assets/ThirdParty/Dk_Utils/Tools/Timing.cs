using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.Tools
{

    public class Timing : MonoBehaviour
    {
        internal enum UpdateMode
        {
            Update,
            EndOfFrame,
            FixedUpdate
        }

        #region TimingYieldInstruction

        public class TimingYieldInstruction
        {

            public Action onComplete;
            internal UpdateMode updateMode = UpdateMode.Update;

            public bool isValid { get; protected set; } = true;

            internal virtual bool Start() {
                return isValid;
            }

            internal virtual bool Tick() {
                return isValid;
            }
        }

        public class WaitForSeconds : TimingYieldInstruction
        {
            internal float timeRemaining = 0;
            internal bool pauseOnTimeScaleZero = false;

            public WaitForSeconds(float seconds) {
                timeRemaining = seconds;
            }


            public WaitForSeconds(float seconds, bool pauseOnTimeScaleZero = false) {
                timeRemaining = seconds;
                this.pauseOnTimeScaleZero |= pauseOnTimeScaleZero;
            }

            internal override bool Start() {
                return timeRemaining >= 0;
            }

            internal override bool Tick() {
                if (!isValid) {
                    return false;
                }

                if(Time.timeScale <= 0) {
                    return true;
                }

                timeRemaining -= Time.deltaTime;
                if (timeRemaining <= 0) {
                    isValid = false;
                }

                return true;
            }
        }

        public class WaitForSecondsRealTime : TimingYieldInstruction
        {
            internal float startTime = 0;
            internal float duration;

            public WaitForSecondsRealTime(float seconds) {
                duration = seconds;
            }

            internal override bool Start() {
                startTime = Time.realtimeSinceStartup;
                return duration >= 0;
            }

            internal override bool Tick() {
                if (!isValid) {
                    return false;
                }

                if (Time.realtimeSinceStartup - startTime >= duration) {
                    isValid = false;
                }

                return true;
            }
        }

        public class WaitUntil : TimingYieldInstruction
        {
            internal Func<bool> predicate;

            internal float timeout;
            internal WaitTimeoutMode timeoutMode;
            internal Action onTimeOut;

            public WaitUntil(Func<bool> predicate) {
                this.predicate = predicate;
            }

            public WaitUntil(Func<bool> predicate, float timeout, Action onTimeout, WaitTimeoutMode timeoutMode = WaitTimeoutMode.Realtime) {
                this.predicate = predicate;
                this.timeout = timeout;
                this.timeoutMode = timeoutMode;
            }

            internal override bool Start() {
                isValid = predicate?.Invoke() ?? false;
                return isValid;
            }

            internal override bool Tick() {
                if (!isValid) {
                    return false;
                }

                switch (timeoutMode) {
                    case WaitTimeoutMode.Realtime:
                        timeout -= Time.realtimeSinceStartup;
                        break;
                    case WaitTimeoutMode.InGameTime:
                        timeout -= Time.deltaTime;
                        break;
                }

                if (timeout <= 0) {
                    onTimeOut?.Invoke();
                    isValid = false;
                    return false;
                }

                isValid = predicate?.Invoke() ?? false;

                return true;
            }
        }

        public class WaitForFixedUpdate : TimingYieldInstruction
        {
            internal override bool Start() {
                updateMode = UpdateMode.FixedUpdate;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }

        public class WaitForEndOfFrame : TimingYieldInstruction
        {
            internal override bool Start() {
                updateMode = UpdateMode.EndOfFrame;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }

        public class WaitWhile : TimingYieldInstruction
        {
            private Func<bool> predicate;

            public WaitWhile(Func<bool> predicate) {
                this.predicate = predicate;
            }

            internal override bool Tick() {
                isValid = predicate?.Invoke() ?? false;
                return isValid;
            }
        }

        public class WaitFor : TimingYieldInstruction {
            internal CoroutineHandle handle;
            internal IEnumerator<TimingYieldInstruction> coroutine;

            public WaitFor(IEnumerator<TimingYieldInstruction> coroutine) {
                this.coroutine = coroutine;
            }

            internal override bool Start() {
                handle = Timing.Start(coroutine);
                return handle != null;
            }

            internal override bool Tick() {
                isValid = handle.isRunning;
                return isValid;
            }
        }

        public class WaitForTask : TimingYieldInstruction
        {
            private Task task;

            public WaitForTask(Task task) {
                this.task = task;
            }

            internal override bool Start() {
                isValid = task != null;
                return isValid;
            }

            internal override bool Tick() {
                isValid = !task.IsCompleted;
                return isValid;
            }
        }


        #endregion

        #region coroutineData

        public class CoroutineHandle {
            internal CoroutineData coroutineData;

            public string id {
                get {
                    return coroutineData == null ? null : coroutineData.id;
                }
            }

            public bool isPaused {
                get {
                    return coroutineData != null && coroutineData.isPaused;
                }
            }

            public bool isRunning {
                get {
                    return coroutineData != null && coroutineData.isRunning;
                }
            }


            internal CoroutineHandle(CoroutineData coroutineData) {
                this.coroutineData = coroutineData;
            }

            public void Pause() {
                coroutineData?.Pause();
            }

            public void Resume() {
                coroutineData?.Resume();
            }
            public void Stop() {
                if(coroutineData != null) {
                    coroutineData.isRunning = false;
                }
            }
        }

        [Serializable]
        internal class CoroutineData
        {
            public string id;
            public string tag;
            public int priority;
            public bool useTimeOut;
            public float timeout; // In seconds
            public Action onComplete;

            public IEnumerator<TimingYieldInstruction> routine;
            public TimingYieldInstruction yieldInstruction;
            internal UpdateMode updateMode = UpdateMode.Update;
            public bool runInFixedUpdate;
            public bool isRunning = true;
            public bool isPaused = false;

            public float elapsedTime = 0f;
            public float executionTimeMs = 0f; // Performance tracking

            private System.Diagnostics.Stopwatch stopwatch;

            internal CoroutineData(string id, IEnumerator<TimingYieldInstruction> routine, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
                this.id = id;
                this.routine = routine;
                this.tag = tag;
                this.priority = priority;
                this.timeout = timeout;
                this.onComplete = onComplete;

                stopwatch = new System.Diagnostics.Stopwatch();
            }

            internal bool Tick() {
                if (!isRunning || routine == null || isPaused)
                    return false;

                elapsedTime += Time.deltaTime;

                if (useTimeOut && timeout > 0f && elapsedTime > timeout) {
                    isRunning = false;
                    onComplete?.Invoke();
                    return false;
                }

                stopwatch.Restart();

                if (yieldInstruction != null) {
                    if (!yieldInstruction.Tick()) {
                        yieldInstruction = null;
                        updateMode = UpdateMode.Update;
                    }
                    return true;
                }

                bool hasNext = routine.MoveNext();
                stopwatch.Stop();
                executionTimeMs = stopwatch.ElapsedMilliseconds;

                if (!hasNext) {
                    isRunning = false;
                    onComplete?.Invoke();
                    return false;
                }

                TimingYieldInstruction instruction = routine.Current;

                if (instruction != null) {
                    if (!instruction.Start()) {
                        return true;
                    }

                    yieldInstruction = instruction;

                    if (updateMode != instruction.updateMode) {
                        updateMode = instruction.updateMode;
                        return false;
                    }
                }



                return hasNext;
            }

            public void Pause() {
                isPaused = true;
            }

            public void Resume() {
                isRunning = false;
            }
        }

        #endregion

        #region Instance/Static
        private static Timing _instance;

        private static Timing instance {
            get {
                if (_instance == null) {
                    _instance = new GameObject("Timing").AddComponent<Timing>();
                    DontDestroyOnLoad(instance);
                }
                return _instance;
            }
        }


        public static CoroutineHandle Start(IEnumerator<TimingYieldInstruction> routine, string id = null, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
            var data = GenerateCoroutineData(routine, id, tag, priority, timeout, onComplete);

            Start(data);
            return new CoroutineHandle(data);
        }

        public static CoroutineHandle StartWaitForSeconds(float duration, Action onComplete, bool pauseOnTimeScaleZero = false) {
            IEnumerator<TimingYieldInstruction> routine = instance.GetTimingYieldInstruction(new WaitForSeconds(duration, pauseOnTimeScaleZero));

            var data = GenerateCoroutineData(routine, onComplete: onComplete);
            Start(data);
            return new CoroutineHandle(data);
        }

        public static CoroutineHandle StartWaitWhile(Func<bool> predicate, Action onComplete) {
            IEnumerator<TimingYieldInstruction> routine = instance.GetTimingYieldInstruction(new WaitWhile(predicate));

            var data = GenerateCoroutineData(routine, onComplete: onComplete);
            Start(data);
            return new CoroutineHandle(data);
        }

        private static CoroutineData GenerateCoroutineData(IEnumerator<TimingYieldInstruction> routine, string id = null, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
            id ??= Guid.NewGuid().ToString();

            var data = new CoroutineData(id, routine, tag, priority, timeout, onComplete);

            data.yieldInstruction = routine.Current;
            data.yieldInstruction?.Start();
            data.updateMode = data.yieldInstruction?.updateMode ?? UpdateMode.Update;

            return data;
        }

        private static void Start(CoroutineData coroutineData) {
            var newList = instance.GetRoutineList(coroutineData.updateMode, coroutineData.priority, true);
            newList.Add(coroutineData);

            instance.coroutineMap[coroutineData.id] = coroutineData;
        }


        private IEnumerator<TimingYieldInstruction> GetTimingYieldInstruction(TimingYieldInstruction yieldInstruction) {
            yield return yieldInstruction;
        }

        public static void StopCoroutineByID(string id) {
            if (instance.coroutineMap.ContainsKey(id)) {
                var routine = instance.coroutineMap[id];

                if (routine != null) {
                    instance.coroutineMap.Remove(id);
                    instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
                }
            }
        }

        public static void StopAllCoroutineWithTag(string tag) {
            List<CoroutineData> routines = instance.coroutineMap.Values.Where((routine)=> routine.tag == tag).ToList();
            foreach(var routine in routines) {
                instance.coroutineMap.Remove(routine.id);
                instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
            }
        }

        public static void StopManaged(CoroutineHandle handle) {
            if (instance.coroutineMap.ContainsKey(handle.id)) {
                var routine = instance.coroutineMap[handle.id];
                instance.coroutineMap.Remove(routine.id);
                instance.GetRoutineList(routine.updateMode, routine.priority).Remove(routine);
            }
        }

        public static void PauseCoroutine(string id) {
            if (instance.coroutineMap.ContainsKey(id)) {
                var routine = instance.coroutineMap[id];
                routine.Pause();
            }
        }

        public static void ResumeCoroutine(string id) {
            if (instance.coroutineMap.ContainsKey(id)) {
                var routine = instance.coroutineMap[id];
                routine.Resume();
            }
        }

        #endregion

        private SortedDictionary<int, List<CoroutineData>> updateRoutines = new();
        private Dictionary<int, List<CoroutineData>> fixedUpdateRoutines = new();
        private Dictionary<int, List<CoroutineData>> endOfFrameRoutines = new();
        private Coroutine endOfRoutineHolder;

        private Dictionary<string, CoroutineData> coroutineMap = new();

        private void Awake() {
            endOfRoutineHolder = base.StartCoroutine(EndOfFrameWatcher());
        }

        private void Update() {
            List<int> keys = updateRoutines.Keys.ToList();

            foreach (int key in keys) {
                List<CoroutineData> routines = updateRoutines[key];
                for (int i = routines.Count - 1; i >= 0; i--) {
                    var routine = routines[i];
                    if (routine == null) {
                        routines.RemoveAt(i);
                        continue;
                    }

                    if (!routine.Tick()) {
                        if (routine.isRunning) {
                            SwitchUpdateMode(UpdateMode.Update, routine);
                        }
                        else {
                            coroutineMap.Remove(routine.id);
                            routines.RemoveAt(i);
                        }
                    }
                }

                if (routines.Count < 0) {
                    updateRoutines.Remove(key);
                }
            }
        }

        private void FixedUpdate() {
            List<int> keys = fixedUpdateRoutines.Keys.ToList();

            foreach (int key in keys) {
                List<CoroutineData> routines = fixedUpdateRoutines[key];
                for (int i = routines.Count - 1; i >= 0; i--) {
                    var routine = routines[i];
                    if (routine == null) {
                        routines.RemoveAt(i);
                        continue;
                    }

                    if (!routine.Tick()) {
                        if (routine.isRunning) {
                            SwitchUpdateMode(UpdateMode.Update, routine);
                        }
                        else {
                            coroutineMap.Remove(routine.id);
                            routines.RemoveAt(i);
                        }
                    }
                }

                if (routines.Count < 0) {
                    fixedUpdateRoutines.Remove(key);
                }
            }
        }

        private IEnumerator EndOfFrameWatcher() {
            while (true) {
                yield return new WaitForEndOfFrame();

                List<int> keys = endOfFrameRoutines.Keys.ToList();

                foreach (int key in keys) {
                    List<CoroutineData> routines = endOfFrameRoutines[key];
                    for (int i = routines.Count - 1; i >= 0; i--) {
                        var routine = routines[i];
                        if (routine == null) {
                            routines.RemoveAt(i);
                            continue;
                        }

                        if (!routine.Tick()) {
                            if (routine.isRunning) {
                                SwitchUpdateMode(UpdateMode.Update, routine);
                            }
                            else {
                                coroutineMap.Remove(routine.id);
                                routines.RemoveAt(i);
                            }
                        }
                    }

                    if (routines.Count < 0) {
                        endOfFrameRoutines.Remove(key);
                    }
                }
            }
        }

        private void SwitchUpdateMode(UpdateMode fromMode, CoroutineData data) {
            if (fromMode == data.updateMode)
                return;

            // Remove from current
            GetRoutineList(fromMode, data.priority)?.Remove(data);

            // Add to new
            var newList = GetRoutineList(data.updateMode, data.priority, true);
            newList.Add(data);
        }


        private List<CoroutineData> GetRoutineList(UpdateMode mode, int priority, bool createIfMissing = false) {
            switch (mode) {
                case UpdateMode.Update:
                    if (createIfMissing && !updateRoutines.ContainsKey(priority))
                        updateRoutines[priority] = new();
                    return updateRoutines.TryGetValue(priority, out var uList) ? uList : null;
                case UpdateMode.FixedUpdate:
                    if (createIfMissing && !fixedUpdateRoutines.ContainsKey(priority))
                        fixedUpdateRoutines[priority] = new();
                    return fixedUpdateRoutines.TryGetValue(priority, out var fList) ? fList : null;
                case UpdateMode.EndOfFrame:
                    if (createIfMissing && !endOfFrameRoutines.ContainsKey(priority))
                        endOfFrameRoutines[priority] = new();
                    return endOfFrameRoutines.TryGetValue(priority, out var eList) ? eList : null;
            }
            return null;
        }


        private void OnDisable() {
            if (endOfRoutineHolder != null) {
                base.StopCoroutine(endOfRoutineHolder);
            }
        }

        private void OnDestroy() {
            if (endOfRoutineHolder != null) {
                base.StopCoroutine(endOfRoutineHolder);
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