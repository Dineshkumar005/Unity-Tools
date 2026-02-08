using Dk_Utils.Events;
using Dk_Utils.ObjectPooling;
using Dk_Utils.Tools;
using UnityEngine;

namespace Dk_Utils.Audio
{
    public class AudioManager : MonoBehaviour
    {

        [System.Serializable]
        public struct VolumeSettings {
            public float Master;

            public float Music;
            public float SFX;
            public float UI;
            public float Voice;

            public float EffectiveMusic => Music * Master;
            public float EffectiveSfx => SFX * Master;
            public float EffectiveUI => UI * Master;
            public float EffectiveVoice => Voice * Master;
        }

        public static VolumeSettings volume;


        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioSource voiceSource;


        private AudioSource defaultMusicSource;
        private AudioSource defaultSFXSource;
        private AudioSource defaultUISource;
        private AudioSource defaultVoiceSource;

        public AudioSource MusicSource {
            get {
                return musicSource ?? defaultUISource;
            }
            set => musicSource = value;
        }
        public AudioSource SFXSource {
            get {
                return sfxSource ?? defaultMusicSource;
            }
            set => sfxSource = value;
        }
        public AudioSource UISource {
            get {
                return uiSource ?? defaultVoiceSource;
            }
            set => uiSource = value;
        }
        public AudioSource VoiceSource {
            get {
                return voiceSource ?? defaultVoiceSource;
            }
            set => voiceSource = value;
        }


        private EventChannel eventChannel;

        protected void Awake() {
            defaultMusicSource = new GameObject("Music Source").AddComponent<AudioSource>();
            defaultMusicSource.transform.SetParent(transform, false);

            defaultSFXSource = new GameObject("SFX Source").AddComponent<AudioSource>();
            defaultSFXSource.transform.SetParent(transform, false);

            defaultUISource = new GameObject("UI Source").AddComponent<AudioSource>();
            defaultUISource.transform.SetParent(transform, false);

            defaultVoiceSource = new GameObject("Music Source").AddComponent<AudioSource>();
            defaultVoiceSource.transform.SetParent(transform, false);



            eventChannel = EventRegistry.GetOrCreateEventChannel("Audio");
            eventChannel.AddListener(
                new EventListenerParameters {
                    EventType = typeof(Audio),
                    Callback = OnAudioEvent
                });

            ObjectPool.CreateObjectPool(this, new PoolConfig("AudioSourcePool") {
                initialSize = 10,
                autoExpand = true,
                maxSize = 15,
                poolParent = transform,
                create = () => {
                    GameObject obj = new GameObject("AudioManager");
                    AudioSource audioSource = obj.AddComponent<AudioSource>();
                    PooledObject pooledObject = obj.AddComponent<PooledObject>();
                    return pooledObject;
                },
                disableOnReturn = false
            });
        }

        private void OnAudioEvent(EventListenerCallbackContext cc) {
            if (cc.EventData is Audio audio) {
                AudioSource audioSource = PlayAudio(audio);
                cc.Respond(this, audioSource);
            }
        }

        private AudioSource PlayAudio(Audio audio) {
            AudioSource source = null;

            if (audio.config.requiresSeparateSource) {
                source = ObjectPool.GetPooledObject<AudioSource>("AudioSourcePool", true);

                if (source == null) {
                    Debug.LogError("Failed to get AudioSource from pool");
                    return null;
                }


                if (audio.config.hasParentTransform) {
                    if (audio.config.parentTransform == null) {
                        Debug.LogError("Parent transform is null, cannot set parent for audio source.");
                        return null;
                    }

                    source.transform.SetParent(audio.config.parentTransform, false);
                }
            }
            else if (audio.config.overridePosition) {
                AudioSource.PlayClipAtPoint(audio.clip, audio.config.position, audio.volume);
                return null;
            }
            else {
                switch (audio.type) {
                    case Audio.AudioType.Music:
                        source = MusicSource;
                        break;
                    case Audio.AudioType.SFX:
                        source = SFXSource;
                        break;
                    case Audio.AudioType.Voice:
                        source = UISource;
                        break;
                    default:
                        source = ObjectPool.GetPooledObject<AudioSource>("AudioSourcePool", true);

                        if (source == null) {
                            Debug.LogError("Failed to get AudioSource from pool");
                            return null;
                        }
                        break;
                }
            }

            if (source == null || audio.clip == null) {
                Debug.LogWarning("Audio source or clip is null, cannot play audio.");
                return null;
            }

            switch (audio.type) {
                case Audio.AudioType.Music:
                    source.volume = volume.EffectiveMusic * audio.volume; 
                    break;
                case Audio.AudioType.SFX:
                    source.volume = volume.EffectiveSfx * audio.volume;
                    break;
                case Audio.AudioType.Voice:
                    source.volume = volume.EffectiveVoice * audio.volume;
                    break;
                case Audio.AudioType.UI:
                    source.volume = volume.EffectiveUI * audio.volume;
                    break;
            }

            switch (audio.loopMode) {
                case Audio.LoopMode.Loop:
                    source.loop = true;
                    break;
                case Audio.LoopMode.Once:
                    source.loop = false;
                    Timing.StartWaitForSeconds(audio.clip.length, () => {
                        Stop(audio, source);
                    });
                    break;
                case Audio.LoopMode.OneShot:
                    source.PlayOneShot(audio.clip, audio.volume);
                    Timing.StartWaitForSeconds(audio.clip.length, () => {
                        Stop(audio, source);
                    });
                    return null; // OneShot does not use the main source
            }

            source.clip = audio.clip;
            source.Play();

            return source;
        }

        public void Stop(Audio audio, AudioSource audioSource) {
            if (audio == null || audioSource == null) {
                return;
            }

            if (audioSource.isPlaying && audioSource.clip == audio.clip) {
                audioSource.Stop();
            }

            if (audio.config.requiresSeparateSource) {
                PooledObject pooledObject = audioSource.GetComponent<PooledObject>();
                pooledObject?.ReturnToPool();
            }
        }

        private void OnDestroy() {
            if (eventChannel != null) {
                eventChannel.RemoveListener(
                    new EventListenerParameters {
                        EventType = typeof(Audio),
                        Callback = OnAudioEvent
                    });
                eventChannel = null;
            }
        }
    }
}