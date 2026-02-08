using Dk_Utils.Tools;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Animations
{
    public class AnimatorStatePlayer
    {
        private Animator animator;

        public AnimatorStatePlayer(Animator animator) {
            this.animator = animator;
        }

        private struct AnimatorStatePlayInfo
        {
            public Timing.CoroutineHandle coroutineHandle;
            public AnimatorConfig config;
        }

        private Dictionary<int, AnimatorStatePlayInfo> playInfo = new();


        public void Play(AnimatorConfig config) {
            if (config == null) {
                Debug.LogError("AnimatorStateConfig is null");
                return;
            }

            if(!config.IsValid()) {
                Debug.LogError("AnimatorStateConfig is not valid: " + config.animatorStateName);
                return;
            }

            if (playInfo.TryGetValue(config.layer, out AnimatorStatePlayInfo info)) {
                Stop(info.config);
            }
            Start(config);
        }

        private IEnumerator<Timing.TimingYieldInstruction> PlayCoroutine(AnimatorConfig config) {
            string clipName = config.animatorStateName;
            int clipHash = Animator.StringToHash(clipName);


            float timeElapsed = 0f;


            while (true) {
                var stateInfo = animator.GetCurrentAnimatorStateInfo(config.layer);
                if (stateInfo.shortNameHash == clipHash || stateInfo.IsName(clipName))
                    break;

                if (config.waitTimeout > 0f && timeElapsed > config.waitTimeout) {
                    config.interrupted?.Invoke();
                    Stop(config);
                    yield break;
                }

                timeElapsed += Time.deltaTime;
                yield return null;
            }

            config.started?.Invoke();



            while (true) {
                if(config.stopRequested) {
                    config.interrupted?.Invoke();
                    Stop(config);
                    yield break;
                }

                var stateInfo = animator.GetCurrentAnimatorStateInfo(config.layer);
                var transitionInfo = animator.GetAnimatorTransitionInfo(config.layer);

                bool stillPlaying = (stateInfo.shortNameHash == clipHash || stateInfo.IsName(clipName)) &&
                                    !transitionInfo.anyState &&
                                    !transitionInfo.IsName(clipName);

                if (!stillPlaying) {
                    config.interrupted?.Invoke();
                    Stop(config);
                    yield break;
                }

                timeElapsed += Time.deltaTime;

                if (config.animationDurationType == AnimatorConfig.AnimationDurationType.Fixed) {
                    if (timeElapsed >= config.duration)
                        break;
                }
                else if (timeElapsed >= stateInfo.length / stateInfo.speed) {
                    break;
                }

                yield return null;
            }

            Stop(config);
        }

        private void Stop(AnimatorConfig config) {
            if (playInfo.TryGetValue(config.layer, out AnimatorStatePlayInfo info)) {
                info.coroutineHandle.Stop();
                playInfo.Remove(config.layer);
            }
            animator.StopPlayback();
            config.ended?.Invoke();
        }

        private void Start(AnimatorConfig config) {
            if (config.crossfade) {
                animator.CrossFade(config.animatorStateName, config.crossfadeDuration, config.layer, config.offsetDuration);
                return;
            }
            animator.Play(config.animatorStateName, config.layer, config.offsetDuration);
            config.started?.Invoke();

            var handle = Timing.Start(PlayCoroutine(config));
            var info = new AnimatorStatePlayInfo {
                coroutineHandle = handle,
                config = config
            };
            this.playInfo[config.layer] = info;
        }
    }
}