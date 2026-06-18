using Dk_Utils.ObjectPooling;
using Dk_Utils.Tools;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.AudioTools {

    [RequireComponent(typeof(AudioSource))]
    public class AudioPlayer : MonoBehaviour {

        [SerializeReference]
        public Audio current;

        private AudioSource audioSource;
        private PooledObject pooledObject;

        public bool isPlaying => current != null && current.isPlaying && audioSource.isPlaying;

        private float waitTimer;
        private bool waiting;

        private void Awake() {
            audioSource = GetComponent<AudioSource>();
            pooledObject = GetComponent<PooledObject>();
            audioSource.loop = false;
        }

        public void Play(Audio audio) {
            Stop();

            if (audio == null || audio.clip == null || audio.clip.IsEmpty()) {
                Debug.LogWarning("Invalid Audio");
                Release();
                return;
            }

            current = audio;

            SetupParent();
            SetUpLocation();
            SetupVolume();
            PlayClip(audio);
        }

        private void PlayClip(Audio audio) {
            current.clip.Reset();
            var clip = current.clip.GetCurrentClip();

            if (current.loopMode == Audio.LoopMode.OneShot) {
                audioSource.PlayOneShot(clip, current.volume);
                return;
            }

            audioSource.clip = clip;
            audioSource.Play();
        }


        private void SetupParent() {
            if (!current.config.hasParentTransform)
                return;

            if (current.config.parentTransform == null) {
                Debug.LogError("Parent Transform is null");
                Stop();
                return;
            }

            transform.SetParent(current.config.parentTransform, false);
        }

        private void SetUpLocation() {
            var position = current.config.overridePosition
                ? current.config.position
                : Vector3.zero;

            if (current.config.hasParentTransform) {
                transform.localPosition = position;
            }
            else {
                transform.position = position;
            }
        }

        private void SetupVolume() {
            switch (current.type) {
                case Audio.AudioType.Music:
                    audioSource.volume = AudioManager.volume.EffectiveMusic * current.volume;
                    break;
                case Audio.AudioType.SFX:
                    audioSource.volume = AudioManager.volume.EffectiveSfx * current.volume;
                    break;
                case Audio.AudioType.Voice:
                    audioSource.volume = AudioManager.volume.EffectiveVoice * current.volume;
                    break;
                case Audio.AudioType.UI:
                    audioSource.volume = AudioManager.volume.EffectiveUI * current.volume;
                    break;
            }
        }

        private void Update() {
            if (current == null) {
                Release();
                return;
            }

            HandleRestart();
            HandlePause();
            HandleWait();

            if (!audioSource.isPlaying && !waiting) {
                if (current.loopMode == Audio.LoopMode.Loop) {
                    PlayNextClip();
                }
                else {
                    Release();
                    return;
                }
            }

            if (!current.isPlaying) {
                Release();
            }
        }

        private void HandleRestart() {
            if (current.restartRequested) {
                Play(current);
            }
        }

        private void HandlePause() {
            if (!current.config.pauseAtTimeScaleZero)
                return;

            if (Time.timeScale <= 0f) {
                if (audioSource.isPlaying)
                    audioSource.Pause();
            }
            else {
                if (!audioSource.isPlaying)
                    audioSource.UnPause();
            }
        }

        private void HandleWait() {
            if (!audioSource.isPlaying && !waiting) {
                waiting = true;
                waitTimer = current.config.interval;
            }

            if (waiting) {
                waitTimer -= Time.unscaledDeltaTime;

                if (waitTimer <= 0f) {
                    waiting = false;
                }
            }
        }

        private void PlayNextClip() {
            var nextClip = current.clip.MoveToNextNext();
            audioSource.clip = nextClip;
            audioSource.Play();
        }

        private void Stop() {
            current?.Stop();
            audioSource?.Stop();
            current = null;
            waitTimer = 0;
        }

        private void Release() {
            Stop();
            pooledObject?.Release();
        }
    }
}
