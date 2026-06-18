using UnityEngine;
using System;
using System.Collections.Generic;

namespace Dk_Utils.StateMachine {
    public class StateMachineCallbacks {
        #region Base CallBack Classes

        public class CallBack {
            public CallBack Base;

            private Action listeners;
            private Action _cachedInvoke;

            public CallBack() {
                _cachedInvoke = Invoke;
            }

            public void Subscribe(Action listener) {
                listeners += listener;
            }

            public void Unsubscribe(Action listener) {
                listeners -= listener;
            }

            public void Invoke() {
                listeners?.Invoke();
            }

            public void ReceiveFrom(CallBack callBack) {
                if (callBack == null || callBack == this) return; // avoid self-receiving
                if (IsBaseAncestor(callBack)) return; // avoid cycles

                if (Base != null)
                    Clear();

                Base = callBack;
                Base.Subscribe(_cachedInvoke);
            }

            private bool IsBaseAncestor(CallBack cb) {
                var current = Base;
                while (current != null) {
                    if (current == cb) return true;
                    current = current.Base;
                }
                return false;
            }

            public void Clear() {
                if (Base != null) {
                    Base.Unsubscribe(_cachedInvoke);
                }

                Base = null;
                listeners = null;
            }

            public static CallBack operator +(CallBack c, Action listener) {
                c.Subscribe(listener);
                return c;
            }

            public static CallBack operator -(CallBack c, Action listener) {
                c.Unsubscribe(listener);
                return c;
            }
        }

        public class CallBack<T> {
            public CallBack<T> Base;

            private Action<T> listeners;
            private Action<T> _cachedInvoke;

            public CallBack() {
                _cachedInvoke = Invoke;
            }

            public void Subscribe(Action<T> listener) {
                listeners += listener;
            }

            public void Unsubscribe(Action<T> listener) {
                listeners -= listener;
            }

            public void Invoke(T value) {
                listeners?.Invoke(value);
            }

            public void ReceiveFrom(CallBack<T> callBack) {
                if (callBack == null || callBack == this) return; // avoid self-receiving
                if (IsBaseAncestor(callBack)) return; // avoid cycles

                if (Base != null)
                    Clear();

                Base = callBack;
                Base.Subscribe(_cachedInvoke);
            }

            private bool IsBaseAncestor(CallBack<T> cb) {
                var current = Base;
                while (current != null) {
                    if (current == cb) return true;
                    current = current.Base;
                }
                return false;
            }

            public void Clear() {
                if (Base != null) {
                    Base.Unsubscribe(_cachedInvoke);
                }

                Base = null;
                listeners = null;
            }

            public static CallBack<T> operator +(CallBack<T> c, Action<T> listener) {
                c.Subscribe(listener);
                return c;
            }

            public static CallBack<T> operator -(CallBack<T> c, Action<T> listener) {
                c.Unsubscribe(listener);
                return c;
            }
        }


        #endregion

        #region Public Callbacks

        public CallBack Update = new();
        public CallBack PreUpdate = new();
        public CallBack PostUpdate = new();
        public CallBack LateUpdate = new();
        public CallBack FixedUpdate = new();
        public CallBack AnimatorMove = new();
        public CallBack<int> AnimatorIK = new();
        public CallBack<Collider> TriggerEnter = new();
        public CallBack<Collider> TriggerStay = new();
        public CallBack<Collider> TriggerExit = new();
        public CallBack<Collision> CollisionEnter = new();
        public CallBack<Collision> CollisionStay = new();
        public CallBack<Collision> CollisionExit = new();
        public CallBack OnDestroy = new();

        #endregion

        #region Helpers

        /// <summary>
        /// Receives callbacks from another StateMachineCallbacks container.
        /// Merges all callbacks hierarchically.
        /// </summary>
        public void ReceiveFrom(StateMachineCallbacks other) {
            if (other == null) return;

            Update.ReceiveFrom(other.Update);
            PreUpdate.ReceiveFrom(other.PreUpdate);
            PostUpdate.ReceiveFrom(other.PostUpdate);
            LateUpdate.ReceiveFrom(other.LateUpdate);
            FixedUpdate.ReceiveFrom(other.FixedUpdate);
            AnimatorMove.ReceiveFrom(other.AnimatorMove);

            AnimatorIK.ReceiveFrom(other.AnimatorIK);
            TriggerEnter.ReceiveFrom(other.TriggerEnter);
            TriggerStay.ReceiveFrom(other.TriggerStay);
            TriggerExit.ReceiveFrom(other.TriggerExit);
            CollisionEnter.ReceiveFrom(other.CollisionEnter);
            CollisionStay.ReceiveFrom(other.CollisionStay);
            CollisionExit.ReceiveFrom(other.CollisionExit);

            OnDestroy.ReceiveFrom(other.OnDestroy);
        }

        /// <summary>
        /// Clears all callbacks and unhooks from any base callbacks.
        /// </summary>
        public void ClearAll() {
            Update.Clear();
            PreUpdate.Clear();
            PostUpdate.Clear();
            LateUpdate.Clear();
            FixedUpdate.Clear();
            AnimatorMove.Clear();

            AnimatorIK.Clear();
            TriggerEnter.Clear();
            TriggerStay.Clear();
            TriggerExit.Clear();
            CollisionEnter.Clear();
            CollisionStay.Clear();
            CollisionExit.Clear();

            OnDestroy.Clear();
        }

        #endregion
    }
}