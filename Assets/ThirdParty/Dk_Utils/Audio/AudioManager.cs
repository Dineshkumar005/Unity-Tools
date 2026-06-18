using Dk_Utils.Events;
using Dk_Utils.ObjectPooling;
using Dk_Utils.Tools;
using UnityEngine;

namespace Dk_Utils.AudioTools
{
    public class AudioManager : MonoBehaviour
    {
        private const string POOL_NAME = "AudioSourcePool";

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

            public VolumeSettings(float volume = 1) {
                Music = volume;
                SFX = volume;
                UI = volume;
                Voice = volume;
                Master = volume;
            }
        }

        public static VolumeSettings volume = new VolumeSettings(1);


        [SerializeField] private AudioPlayer musicSource;
        [SerializeField] private AudioPlayer sfxSource;
        [SerializeField] private AudioPlayer uiSource;
        [SerializeField] private AudioPlayer voiceSource;

        public PoolConfig poolConfig = new PoolConfig(POOL_NAME) {
            initialSize = 20,
            autoExpand = true,
            maxSize = 40,
            create = () => {
                GameObject obj = new GameObject("Pooled AudioPlayer");
                AudioSource audioSource = obj.AddComponent<AudioSource>();
                PooledObject pooledObject = obj.AddComponent<PooledObject>();
                AudioPlayer audioPlayer = obj.AddComponent<AudioPlayer>();
                return pooledObject;
            },
            //disableOnReturn = true
        };


        private AudioPlayer defaultMusicSource;
        private AudioPlayer defaultSFXSource;
        private AudioPlayer defaultUISource;
        private AudioPlayer defaultVoiceSource;

        public AudioPlayer MusicSource {
            get {
                return musicSource ?? defaultMusicSource;
            }
            set => musicSource = value;
        }
        public AudioPlayer SFXSource {
            get {
                return sfxSource ?? defaultSFXSource;
            }
            set => sfxSource = value;
        }
        public AudioPlayer UISource {
            get {
                return uiSource ?? defaultUISource;
            }
            set => uiSource = value;
        }
        public AudioPlayer VoiceSource {
            get {
                return voiceSource ?? defaultVoiceSource;
            }
            set => voiceSource = value;
        }


        private EventChannel eventChannel;

        protected void Awake() {
            defaultMusicSource = CreateAudioPlayer("Music Source");
            defaultSFXSource = CreateAudioPlayer("SFX Source");
            defaultUISource = CreateAudioPlayer("UI Source");
            defaultVoiceSource = CreateAudioPlayer("Music Source");

            eventChannel = EventRegistry.GetOrCreateEventChannel("Audio");
            eventChannel.AddListener(
                new EventListenerParameters {
                    EventType = typeof(Audio),
                    Callback = OnAudioEvent
                });

            if(poolConfig.prefab == null) {
                ObjectPool.CreateObjectPool(this, poolConfig);
            }
        }

        private AudioPlayer CreateAudioPlayer(string name) {
            var go = new GameObject(name);
            go.transform.SetParent(transform);

            go.AddComponent<AudioSource>();
            return go.AddComponent<AudioPlayer>();
        }

        private void OnAudioEvent(EventListenerCallbackContext cc) {
            if (cc.EventData is Audio audio) {
                cc.Respond(this, PlayAudio(audio));
            }
        }

        private bool PlayAudio(Audio audio) {
            if (audio == null || audio.clip == null)
                return false;

            AudioPlayer player = null;

            if (audio.config.requiresSeparateSource || audio.config.overridePosition) {
                player = ObjectPool.GetPooledObject<AudioPlayer>(poolConfig.poolName, true);
            }
            else {
                switch (audio.type) {
                    case Audio.AudioType.Music:
                        player = MusicSource;
                        break;
                    case Audio.AudioType.SFX:
                        player = SFXSource;
                        break;
                    case Audio.AudioType.UI:
                        player = UISource;
                        break;
                    case Audio.AudioType.Voice:
                        player = VoiceSource;
                        break;
                }
            }

            if (player == null) {
                Debug.LogWarning("AudioPlayer not available.");
                return false;
            }

            if (audio.config.overridePosition)
                player.transform.position = audio.config.position;

            player.Play(audio);
            return true;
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