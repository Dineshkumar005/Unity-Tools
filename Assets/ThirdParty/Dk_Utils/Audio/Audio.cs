using Dk_Utils.Events;
using Dk_Utils.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Dk_Utils.AudioTools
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

        [System.Serializable]
        public class AudioContainer {
            public AudioClip defaultClip;
            public List<AudioClip> audioClips = new();
            public bool randomize = false;

            private int current = -1;
            public AudioContainer() {}

            public AudioContainer(params AudioClip[] clips) {
                foreach(var clip in clips) {
                    audioClips.Add(clip);
                }
            }

            public AudioClip GetCurrentClip() {
                if (current == -1) {
                    return defaultClip;
                }
                return audioClips[current];
            }

            public AudioClip MoveToNextNext() {
                if(audioClips.Count <= 0) {
                    return defaultClip;
                }

                current = randomize ? UnityEngine.Random.Range(0, audioClips.Count) : current.NextOf(audioClips.Count);
                return audioClips[current];
            }

            public void Reset() {
                current = -1;
            }

            public static implicit operator AudioClip(AudioContainer container) {
                return container.GetCurrentClip();
            }

            public bool IsEmpty() {
                return defaultClip == null && audioClips.Count <= 0;
            }
        }

        public AudioContainer clip;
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
            [Header("Time Settings")]
            public bool pauseAtTimeScaleZero = false;
            public float interval;

            [Header("Location Settings")]
            public bool overridePosition;
            public Vector3 position;

            public bool requiresSeparateSource;

            public bool hasParentTransform;
            public Transform parentTransform;
        }

        private EventChannel audioEventChannel;
        private EventPublishParameters publishParameters;

        public bool isPlaying { get; internal set; }
        public bool restartRequested { get; protected set; }

        public Audio(AudioClip clip, float volume = 1f, AudioType type = AudioType.SFX, LoopMode loopMode = LoopMode.Once) {
            this.clip = new AudioContainer(clip);
            this.volume = volume;
            this.type = type;
            this.loopMode = loopMode;
        }

        public void Toggle(bool play) {
            if(isPlaying == play) {
                return;
            }

            if (play) {
                Play();
            }
            else {
                Stop();
            }
        }

        public void Play(Vector3 position, bool restart = true) {
            config.position = position;
            Play(restart);
        }


        public void Play(bool restart = true) {
            if (isPlaying) {
                restartRequested = restart;
                return;

            }

            if (audioEventChannel == null) {
                audioEventChannel = EventRegistry.GetOrCreateEventChannel("Audio");
            }

            audioEventChannel.Publish(GetEventPublishParameters());
        }

        private EventPublishParameters GetEventPublishParameters() {
            publishParameters = publishParameters ?? new EventPublishParameters() {
                EventType = typeof(Action),
                EventData = this,
                Sender = this,
                Tags = new HashSet<string>() {
                    "Audio",
                    type.ToString(),
                    loopMode.ToString()
                },
                ResponseCallback = OnResponse
            };

#if UNITY_EDITOR
            publishParameters.Tags.Clear();
            publishParameters.Tags.Add("Audio");
            publishParameters.Tags.Add(type.ToString());
            publishParameters.Tags.Add(loopMode.ToString());

#endif

            return publishParameters;
        }

        public void OnResponse(object Sender, object data) {
            isPlaying = data is bool val && val;
        }

        public void Stop() {
            //if (isPlaying && lastAudioSource != null) {
            //    audioManager?.Stop(this, lastAudioSource);
            //    lastAudioSource = null;
            //}

            isPlaying = false;
        }
    }
}