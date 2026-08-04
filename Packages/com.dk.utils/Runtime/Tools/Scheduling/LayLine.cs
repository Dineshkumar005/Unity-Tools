using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools.Scheduling {
    [Serializable]
    internal class Awaitable {
        public int id;
        public string tag;
        public int priority;
        public bool useTimeOut;
        public float timeout; // In seconds
        public Action onComplete;

        [NonSerialized] public IEnumerator<Awaiter> routine;
        [NonSerialized] public Awaiter yieldInstruction;
        internal UpdateMode updateMode = UpdateMode.Update;
        public bool runInFixedUpdate;
        public bool isRunning = true;
        public bool isPaused = false;

        public float elapsedTime = 0f;

#if UNITY_EDITOR
        public float executionTimeMs = 0f;
        private System.Diagnostics.Stopwatch stopwatch;
#endif
        internal Awaitable(int id, IEnumerator<Awaiter> routine, string tag = null, int priority = 0, float timeout = 0f, Action onComplete = null) {
            this.id = id;
            this.routine = routine;
            this.tag = tag;
            this.priority = priority;
            this.timeout = timeout;
            this.onComplete = onComplete;

#if UNITY_EDITOR
            stopwatch = new System.Diagnostics.Stopwatch();
#endif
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

#if UNITY_EDITOR
            stopwatch.Restart();
#endif

            if (yieldInstruction != null) {
                if (!yieldInstruction.Tick()) {
                    yieldInstruction = null;
                    updateMode = UpdateMode.Update;
                }
                return true;
            }

            bool hasNext = routine.MoveNext();

#if UNITY_EDITOR
            stopwatch.Stop();
            executionTimeMs = stopwatch.ElapsedMilliseconds;
#endif

            if (!hasNext) {
                isRunning = false;
                onComplete?.Invoke();
                return false;
            }

            Awaiter instruction = routine.Current;

            if (instruction != null) {
                instruction.Reset();
                if (!instruction.Start()) {
                    return true;
                }

                yieldInstruction = instruction;

                if (updateMode != instruction.phase) {
                    updateMode = instruction.phase;
                    return false;
                }
            }



            return hasNext;
        }

        public void Pause() {
            isPaused = true;
        }

        public void Continue() {
            isPaused = false;
        }
    }
}