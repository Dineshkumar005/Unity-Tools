using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.Tools;

namespace Dk_Utils.Animations
{
    public class AnimatorDriver : MonoBehaviour
    {

        [SerializeField] protected string animationPrefix = string.Empty;

        public AnimatorOverrideController overrideController { get; private set; }


        protected Timing.CoroutineHandle animationCoroutine;
        protected Animator animator;

        private Dictionary<int, AnimationSequenceLayer> sequences = new Dictionary<int, AnimationSequenceLayer>();
        private Dictionary<int, AnimatorStatePlayer> states = new Dictionary<int, AnimatorStatePlayer>();


        protected virtual void Awake() {
            animator = GetComponent<Animator>();

            if (animator.runtimeAnimatorController is AnimatorOverrideController overrideController) {
                this.overrideController = overrideController;
            }
            else {
                this.overrideController = new AnimatorOverrideController(animator.runtimeAnimatorController);
                animator.runtimeAnimatorController = this.overrideController;
            }
        }


        public virtual void Play(AnimationSequenceClip animation) {
            if (sequences.TryGetValue(animation.layer, out AnimationSequenceLayer layer)) {
                layer.SetAnimation(animation);
            }
            else {
                layer = new AnimationSequenceLayer(animation.layer, animationPrefix, animator, overrideController);
                sequences.Add(animation.layer, layer);
                layer.SetAnimation(animation);
            }
        }

        public virtual void Play(AnimatorConfig animation) {
            if (states.TryGetValue(animation.layer, out AnimatorStatePlayer player)) {
                player.Play(animation);
            }
            else {
                player = new AnimatorStatePlayer(animator);
                player.Play(animation);
            }
        }
    }
}