
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Breezinstein.Tools.Audio
{
    /// <summary>
    /// Manages all audio related functionality.
    /// </summary>
    [AddComponentMenu("Breeze's Tools/Audio/Audio Manager")]
    public class AudioManager : MonoBehaviour
    {
        private static AudioSettings m_Settings;

        /// <summary>
        /// Gets or sets the audio settings.
        /// </summary>
        public static AudioSettings Settings
        {
            get
            {
                if (m_Settings == null)
                {
                    m_Settings = AudioSettings.Load();
                }

                return m_Settings;
            }
            set
            {
                m_Settings = value;
                AudioSettings.Save(m_Settings);
            }
        }

        public AudioLibrary AudioLibrary;
        [SerializeField] private bool logPlayedClips = false;

        private AudioSource m_EffectsSource;
        private AudioSource m_MusicSource;
        private AudioSource m_VoiceSource;

        private const int INITIAL_SFX_POOL_SIZE = 4;
        private readonly List<AudioSource> m_SfxPool = new List<AudioSource>();
        private Transform m_SfxPoolParent;
        private int m_SfxPoolSourceCount = 0;

        [SerializeField] private AudioMixer m_AudioMixer;
        private AudioMixerGroup m_MusicGroup;
        private AudioMixerGroup m_EffectsGroup;
        private AudioMixerGroup m_VoiceGroup;

        public static AudioManager Instance;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(this.gameObject);
            }
            DontDestroyOnLoad(this.gameObject);

            m_MusicGroup = m_AudioMixer.FindMatchingGroups("BGM")[0];
            m_EffectsGroup = m_AudioMixer.FindMatchingGroups("SFX")[0];
            m_VoiceGroup = m_AudioMixer.FindMatchingGroups("Voice")[0];

            m_EffectsSource = CreateAudioSource(AudioSourceType.EFFECT);
            m_MusicSource = CreateAudioSource(AudioSourceType.MUSIC);
            m_VoiceSource = CreateAudioSource(AudioSourceType.VOICE);

            // Initialize SFX pool
            m_SfxPoolParent = new GameObject("SFX Pool").transform;
            m_SfxPoolParent.SetParent(transform);
            for (int i = 0; i < INITIAL_SFX_POOL_SIZE; i++)
            {
                m_SfxPool.Add(CreatePooledSfxSource());
            }

            UpdateVolumes();

        }

        /// <summary>
        /// Updates the volume of the audio sources.
        /// </summary>
        public void UpdateVolumes()
        {
            m_AudioMixer.SetFloat("MainVolume", Mathf.Log10(Settings.MainVolume) * 20);
            m_MusicGroup.audioMixer.SetFloat("BGMVolume", Mathf.Log10(Settings.MusicVolume) * 20);
            m_EffectsGroup.audioMixer.SetFloat("SFXVolume", Mathf.Log10(Settings.EffectsVolume) * 20);
            m_VoiceGroup.audioMixer.SetFloat("VoiceVolume", Mathf.Log10(Settings.VoiceVolume) * 20);
        }

        /// <summary>
        /// Sets the volume of the specified audio source.
        /// </summary>
        public void SetVolume(AudioSourceType sourceType, float volume)
        {
            volume = Mathf.Clamp(volume, AudioSettings.MIN_VOLUME, 1f);
            switch (sourceType)
            {
                case AudioSourceType.MUSIC:
                    Settings.MusicVolume = volume;
                    break;
                case AudioSourceType.EFFECT:
                    Settings.EffectsVolume = volume;
                    break;
                case AudioSourceType.MAIN:
                    Settings.MainVolume = volume;
                    break;
                case AudioSourceType.VOICE:
                    Settings.VoiceVolume = volume;
                    break;
                default:
                    break;
            }
            AudioSettings.Save(Settings);
            UpdateVolumes();
        }

        /// <summary>
        /// Toggles the specified audio source.
        /// </summary>
        public void ToggleSource(AudioSourceType sourceType)
        {
            switch (sourceType)
            {
                case AudioSourceType.MUSIC:
                    Settings.MusicEnabled = !Settings.MusicEnabled;
                    break;
                case AudioSourceType.EFFECT:
                    Settings.EffectsEnabled = !Settings.EffectsEnabled;
                    break;
                case AudioSourceType.MAIN:
                    Settings.MainEnabled = !Settings.MainEnabled;
                    break;
                case AudioSourceType.VOICE:
                    Settings.VoiceEnabled = !Settings.VoiceEnabled;
                    break;
                default:
                    break;
            }
            AudioSettings.Save(Settings);
            UpdateVolumes();
        }

        /// <summary>
        /// Creates an audio source of the specified type.
        /// </summary>
        private AudioSource CreateAudioSource(AudioSourceType sourceType)
        {
            AudioSource source = new GameObject().AddComponent<AudioSource>();
            source.transform.parent = transform;
            switch (sourceType)
            {
                case AudioSourceType.MUSIC:
                    source.name = "music source";
                    source.playOnAwake = true;
                    source.loop = true;
                    source.outputAudioMixerGroup = m_MusicGroup;
                    break;
                case AudioSourceType.EFFECT:
                    source.name = "effects source";
                    source.playOnAwake = false;
                    source.outputAudioMixerGroup = m_EffectsGroup;
                    break;
                case AudioSourceType.VOICE:
                    source.name = "voice source";
                    source.playOnAwake = false;
                    source.outputAudioMixerGroup = m_VoiceGroup;
                    break;
                default:
                    break;
            }
            return source;
        }

        /// <summary>
        /// Creates a pooled AudioSource for sound effects.
        /// </summary>
        private AudioSource CreatePooledSfxSource()
        {
            var go = new GameObject($"sfx_pool_{m_SfxPoolSourceCount++}");
            go.transform.SetParent(m_SfxPoolParent);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = m_EffectsGroup;
            source.spatialBlend = 0f; // default 2D
            return source;
        }

        /// <summary>
        /// Gets an available (non-playing) AudioSource from the SFX pool,
        /// growing the pool if all sources are busy.
        /// </summary>
        private AudioSource GetAvailableSfxSource()
        {
            for (int i = 0; i < m_SfxPool.Count; i++)
            {
                if (!m_SfxPool[i].isPlaying)
                    return m_SfxPool[i];
            }

            // All sources are busy – expand the pool
            var source = CreatePooledSfxSource();
            m_SfxPool.Add(source);
            return source;
        }

        /// <summary>
        /// Configures and plays an AudioSource with the given item's clip and volume.
        /// </summary>
        private static void PlaySfxSource(AudioSource source, AudioItem item, float volumeScale = 1f)
        {
            source.clip = item.clip;
            source.volume = item.volume * volumeScale;
            source.Play();
            if (Instance.logPlayedClips)
            {
                Debug.Log($"Playing SFX: {item.clip.name} at volume {item.volume * volumeScale}");
            }
        }

        /// <summary>
        /// Plays a sound effect with the specified clip name (2D, non-positional).
        /// </summary>
        public static void PlaySoundEffect(string clipName, float volumeScale = 1f)
        {
            if (Instance == null) return;
            AudioItem item = GetAudioClip(clipName);
            if (item == null) return;

            AudioSource source = Instance.GetAvailableSfxSource();
            source.spatialBlend = 0f;
            source.transform.localPosition = Vector3.zero;
            PlaySfxSource(source, item, volumeScale);
        }

        /// <summary>
        /// Plays a sound effect with the specified clip name at a world-space position (3D spatial).
        /// </summary>
        /// <param name="clipName">Name of the clip registered in the AudioLibrary.</param>
        /// <param name="position">World-space position to play the sound at.</param>
        /// <param name="volumeScale">Volume scale (0-1). Defaults to 1.</param>
        public static void PlaySoundEffect(string clipName, Vector3 position, float volumeScale = 1f)
        {
            if (Instance == null) return;
            AudioItem item = GetAudioClip(clipName);
            if (item == null) return;

            AudioSource source = Instance.GetAvailableSfxSource();
            source.spatialBlend = 1f;
            source.transform.position = position;
            PlaySfxSource(source, item, volumeScale);
        }

        /// <summary>
        /// Plays music with the specified clip name.
        /// </summary>
        public static void PlayMusic(string clipName, bool restart = true)
        {
            if (Instance == null) return;
            Instance.UpdateVolumes();
            AudioItem item = GetAudioClip(clipName);
            if(Instance.m_MusicSource.clip == item.clip && !restart) return;
            Instance.m_MusicSource.clip = item.clip;
            Instance.m_MusicSource.volume = item.volume;
            Instance.m_MusicSource.Play();
            if (Instance.logPlayedClips)
            {
                Debug.Log($"Playing Music: {item.clip.name} at volume {item.volume}");
            }
        }

        /// <summary>
        /// Plays random music.
        /// </summary>
        public static void PlayRandomMusic()
        {
            Instance.UpdateVolumes();
            // TODO play random music
            Instance.m_MusicSource.clip = GetRandomAudioClip(AudioSourceType.MUSIC);
            Instance.m_MusicSource.Play();
            if (Instance.logPlayedClips)
            {
                Debug.Log($"Playing Random Music: {Instance.m_MusicSource.clip.name}");
            }
        }

        /// <summary>
        /// Stops the music.
        /// </summary>
        public static void StopMusic()
        {
            Instance.m_MusicSource.Stop();
            if (Instance.logPlayedClips)            {
                Debug.Log("Stopping Music");
            }
        }

        /// <summary>
        /// Plays a voice clip with the specified clip name.
        /// </summary>
        /// <param name="clipName">Name of the clip registered in the AudioLibrary.</param>
        /// <param name="volumeScale">Volume scale (0-1). Defaults to 1.</param>
        public static void PlayVoice(string clipName, float volumeScale = 1f)
        {
            Instance.UpdateVolumes();
            AudioItem item = GetAudioClip(clipName);
            Instance.m_VoiceSource.PlayOneShot(item.clip, item.volume * volumeScale);
            if (Instance.logPlayedClips)
            {
                Debug.Log($"Playing Voice: {item.clip.name} at volume {item.volume * volumeScale}");
            }
        }

        /// <summary>
        /// Plays a voice clip directly from an AudioClip reference.
        /// Stops any currently playing voice before starting the new one.
        /// </summary>
        /// <param name="clip">The AudioClip to play.</param>
        /// <param name="volume">Volume scale (0-1). Defaults to 1.</param>
        public static void PlayVoiceClip(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || clip == null) return;
            Instance.UpdateVolumes();
            Instance.m_VoiceSource.Stop();
            Instance.m_VoiceSource.clip = clip;
            Instance.m_VoiceSource.volume = volume;
            Instance.m_VoiceSource.Play();
            if (Instance.logPlayedClips)
            {
                Debug.Log($"Playing Voice Clip: {clip.name} at volume {volume}");
            }
        }

        /// <summary>
        /// Stops the voice.
        /// </summary>
        public static void StopVoice()
        {
            Instance.m_VoiceSource.Stop();
        }

        /// <summary>
        /// Gets a random audio clip of the specified category.
        /// </summary>
        private static AudioClip GetRandomAudioClip(AudioSourceType category)
        {
            //Get all clips of that category
            List<AudioItem> clips = new List<AudioItem>();
            foreach (var item in Instance.AudioLibrary.clips)
            {
                if (item.Value.category == category)
                {
                    clips.Add(item.Value);
                }
            }

            return clips[UnityEngine.Random.Range(0, clips.Count)].clip;
        }

        /// <summary>
        /// Gets an audio clip with the specified name.
        /// </summary>
        private static AudioItem GetAudioClip(string clipName)
        {
            AudioItem audioItem;
            if (Instance.AudioLibrary.clips.TryGetValue(clipName, out audioItem))
            {
                return audioItem;
            }
            else
            {
                Debug.LogError("Audio clip not found: " + clipName);
                return null;
            }
        }

        /// <summary>
        /// Enum for audio source types.
        /// </summary>
        public enum AudioSourceType
        {
            MUSIC = 0,
            EFFECT = 1,
            MAIN = 2,
            VOICE = 3
        }
    }
}