using System;
using UnityEngine;

namespace Dk_Utils.Animations
{
    [System.Serializable]
    public class AnimationSequenceClip
    {
        public AnimationClip animationClip = null;
        public float speed = 1.0f;
        public int layer = 0;

        public bool crossfade = false;
        public float crossfadeDuration = 0.1f;

        public Action OnAnimationStart;
        public Action OnAnimationInterrupt;
        public Action OnAnimationEnd;

        internal bool stopRequested = false;

        public AnimationSequenceClip(AnimationClip clip, float speed = 1.0f, int layer = 0) {
            this.animationClip = clip;
            this.speed = speed;
            this.layer = layer;
        }

        public void Stop() {
            stopRequested = true;
        }

        public bool IsValid()
        {
            return animationClip != null && speed > 0 && layer >= 0 && crossfadeDuration >= 0;
        }
    }
}