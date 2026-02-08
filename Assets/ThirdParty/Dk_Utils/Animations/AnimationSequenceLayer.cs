using Dk_Utils.Tools;
using System.Collections.Generic;
using UnityEngine;


namespace Dk_Utils.Animations
{
    internal class AnimationSequenceLayer
    {
        public int layer;

        public string primaryName;
        public string secondaryName;

        public bool isPlaying => animationCoroutine != null && animationCoroutine.isRunning;
        private bool isPrimary;

        private Timing.CoroutineHandle animationCoroutine;
        private AnimationSequenceClip next;
        private AnimationSequenceClip current;

        private Animator animator;
        private AnimatorOverrideController overrideController;


        public AnimationSequenceLayer(int layer, string prefix, Animator animator, AnimatorOverrideController animatorOverride) {
            this.layer = layer;
            primaryName = $"{prefix}_{layer}1";
            secondaryName = $"{prefix}_{layer}2";

            this.animator = animator;
            this.overrideController = animatorOverride;
        }

        protected IEnumerator<Timing.TimingYieldInstruction> PlayAnimationCoroutine(AnimationSequenceClip animation) {

            string clipName = isPrimary ? primaryName : secondaryName;
            StartAnimation(clipName, animation);

            current = animation;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(animation.layer);
            int clipHash = Animator.StringToHash(clipName);

            while (!stateInfo.IsName(clipName) && !stateInfo.shortNameHash.Equals(clipHash)) {
                yield return null;
                stateInfo = animator.GetCurrentAnimatorStateInfo(animation.layer);
                if (animation.stopRequested) {
                    break;
                }
            }

            if (animation.stopRequested) {
                animation.OnAnimationInterrupt?.Invoke();
                MoveToNextAnimation();
                 yield break;
            }

            float animationLength = animation.animationClip.length / animation.speed;
            float elapsedTime = 0.0f;

            animation.OnAnimationStart?.Invoke();

            while (elapsedTime < animationLength) {
                elapsedTime += Time.deltaTime;

                stateInfo = animator.GetCurrentAnimatorStateInfo(animation.layer);
                AnimatorTransitionInfo transitionInfo = animator.GetAnimatorTransitionInfo(animation.layer);

                bool isStillCurrent = stateInfo.shortNameHash == clipHash && !transitionInfo.anyState;

                if (!isStillCurrent)
                    break;

                yield return null;
            }

            if (animation.stopRequested) {
                animation.OnAnimationInterrupt?.Invoke();
                MoveToNextAnimation();
                yield break;
            }

            if (elapsedTime >= animationLength) {
                animation.OnAnimationEnd?.Invoke();
            }

            animationCoroutine = null;
            current = null;
            MoveToNextAnimation();
        }

        protected virtual void MoveToNextAnimation() {
            isPrimary = !isPrimary;
            if (animationCoroutine != null) {
                current?.OnAnimationInterrupt?.Invoke();
                animationCoroutine.Stop();
            }

            if(next == null) {
                return;
            }

            animationCoroutine = Timing.Start(PlayAnimationCoroutine(next));
            next = null;
        }

        public virtual void SetAnimation(AnimationSequenceClip animationInfo) {
            next = animationInfo;

            if (!isPlaying) {
                MoveToNextAnimation();
            }
        }

        protected virtual void StartAnimation(string clipName, AnimationSequenceClip animation) {
            overrideController[clipName] = animation.animationClip;
            animation.stopRequested = false;


            if (animation == null || !animation.crossfade || animation.crossfadeDuration <= 0.0f) {
                SetAnimation(animation);
                return;
            }

            animator.CrossFade(clipName, animation.crossfadeDuration, animation.layer, 0.0f);
        }
    }
}