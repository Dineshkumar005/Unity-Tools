using System;
using UnityEngine;

namespace Dk_Utils.Animations
{
    [Serializable]
    public class AnimatorConfig
    {
        public enum AnimationDurationType
        {
            Fixed,
            Dynamic
        }

        [Header("Animation")]
        public string animatorStateName;
        public int layer = 0;
        public float duration;
        public float offsetDuration = 0;
        public float exitOffset = 0.15f;
        public float waitTimeout = 0.25f;

        [Header("Animation Duration Type")]
        public AnimationDurationType animationDurationType = AnimationDurationType.Fixed;
        protected float animationDuration = 0f;

        [Header("Crossfade")]
        public bool crossfade;
        public float crossfadeDuration = 0.15f;

        public Action started;
        public Action ended;
        public Action interrupted;


        internal bool stopRequested;
        public void Stop() {
            stopRequested = true;
        }

        public bool IsValid()
        {
            return !string.IsNullOrEmpty(animatorStateName) && layer >= 0 && duration >= 0 && offsetDuration >= 0 && exitOffset >= 0;
        }
    }
}