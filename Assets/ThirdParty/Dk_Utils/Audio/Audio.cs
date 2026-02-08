using Dk_Utils.Events;
using System.Collections;
using UnityEngine;

namespace Dk_Utils.Audio
{

    [System.Serializable]
    public class Audio
    {
        public enum AudioType
        {
            Music,
            SFX,
            UI,
            Voice
        }

        public enum LoopMode
        {
            Loop,
            Once,
            OneShot
        }

        public AudioClip clip;
        public float volume = 1;
        public AudioType type;
        public LoopMode loopMode = LoopMode.Once;

        public AudioConfig config = new AudioConfig {
            requiresSeparateSource = false,
            position = Vector3.zero
        };

        [System.Serializable]
        public class AudioConfig
        {
            public bool overridePosition;
            public Vector3 position;

            public bool requiresSeparateSource;

            public bool hasParentTransform;
            public Transform parentTransform;

            public float minInterval;
            protected float lastPlayTime;

            public bool canPlay {
                get {
                    return Time.time - lastPlayTime > minInterval;
                }
            }

            public void UpdatePlayTime() {
                lastPlayTime = Time.time;
            }
        }

        private EventChannel audioEventChannel;

        private AudioManager audioManager;
        private AudioSource lastAudioSource;

        private Coroutine disableRotine;

        public bool isPlaying {
            get {
                if (lastAudioSource == null) {
                    return false;
                }
                if (lastAudioSource.isPlaying && lastAudioSource.clip == clip) {
                    return true;
                }

                lastAudioSource = null;
                return false;
            }
        }

        public Audio(AudioClip clip, float volume = 1f, AudioType type = AudioType.SFX, LoopMode loopMode = LoopMode.Once) {
            this.clip = clip;
            this.volume = volume;
            this.type = type;
            this.loopMode = loopMode;
        }

        public void Play(Vector3 position) {
            config.position = position;
            Play();
        }

        public void Play() {
            if (clip == null) {
                return;
            }

            if (audioEventChannel == null) {
                audioEventChannel = EventRegistry.GetOrCreateEventChannel("Audio");
            }

            if (!config.canPlay) {
                return;
            }

            config.UpdatePlayTime();
            audioEventChannel.Publish(GetEventPublishParameters());
        }

        private EventPublishParameters GetEventPublishParameters() {
            return new EventPublishParameters {
                EventType = typeof(Audio),
                EventData = this,

                Tags = new System.Collections.Generic.HashSet<string>
                {
                "Audio",
                type.ToString(),
                loopMode.ToString()
            },

                ResponseCallback = (sender, obj) => {
                    if (sender is AudioManager manager) {
                        audioManager = manager;
                    }

                    if (obj is AudioSource source) {
                        lastAudioSource = source;
                    }
                }
            };
        }

        public void Stop() {
            if (isPlaying && lastAudioSource != null) {
                audioManager?.Stop(this, lastAudioSource);
                lastAudioSource = null;
            }
        }
    }
}