using System.Collections.Generic;
using UnityEngine;

namespace LostHeritage
{
    /// <summary>
    /// Music and sound effects, played by file name:
    ///   Sound.I.Play("tap")        plays Resources/Audio/SFX/tap
    ///   Sound.I.Music("level_1")   loops Resources/Audio/Music/level_1
    /// A missing file only prints a warning, so the game still runs before the audio is ready.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        public static Sound I { get; private set; }

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool Muted { get; private set; }

        AudioSource musicSource;
        AudioSource sfxSource;
        string currentTrack;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly HashSet<string> reported = new HashSet<string>();

        void Awake()
        {
            I = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            MusicVolume = PlayerPrefs.GetFloat("lh_music_volume", 0.8f);
            SfxVolume = PlayerPrefs.GetFloat("lh_sfx_volume", 1f);
            musicSource.volume = MusicVolume;
            sfxSource.volume = SfxVolume;
            Muted = PlayerPrefs.GetInt("lh_muted", 0) == 1;
            ApplyMute();
        }

        /// <summary>Android may kill a game in the background without quitting it, so keep the volume settings now.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        /// <summary>Mute toggle (menu and HUD speaker button). Saved with PlayerPrefs.</summary>
        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt("lh_muted", Muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMute();
        }

        void ApplyMute()
        {
            musicSource.mute = Muted;
            sfxSource.mute = Muted;
        }

        AudioClip Load(string path)
        {
            AudioClip clip;
            if (cache.TryGetValue(path, out clip)) return clip;
            clip = Resources.Load<AudioClip>(path);
            if (clip == null && reported.Add(path))
                Debug.LogWarning("[The Lost Heritage] Missing sound file: Resources/" + path);
            cache[path] = clip;
            return clip;
        }

        public void Play(string clipName)
        {
            var clip = Load("Audio/SFX/" + clipName);
            if (clip != null) sfxSource.PlayOneShot(clip);
        }

        public void Music(string track)
        {
            if (currentTrack == track && musicSource.isPlaying) return;
            currentTrack = track;
            var clip = Load("Audio/Music/" + track);
            musicSource.Stop();
            if (clip == null) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Round(Mathf.Clamp01(value) * 20f) / 20f;
            musicSource.volume = MusicVolume;
            PlayerPrefs.SetFloat("lh_music_volume", MusicVolume);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Round(Mathf.Clamp01(value) * 20f) / 20f;
            sfxSource.volume = SfxVolume;
            PlayerPrefs.SetFloat("lh_sfx_volume", SfxVolume);
        }
    }
}
