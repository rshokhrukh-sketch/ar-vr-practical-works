using System;
using UnityEngine;

namespace TreasureHunt
{
    public enum Sfx { Coin, Crystal, Bonus, Chest, Win, Lose, Tap, Step }

    /// <summary>
    /// Звук игры: эффекты (монета, кристалл, бонус, сундук, победа, проигрыш), фоновая музыка,
    /// глобальное выключение звука (сохраняется в PlayerPrefs и действует во всех сценах).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        const string PrefKey = "th_sound_on";

        public AudioSource sfxSource, musicSource;
        public AudioClip coin, crystal, bonus, chest, win, lose, tap, step, music;
        [Range(0, 1)] public float musicVolume = 0.35f;

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            private set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public static event Action<bool> SoundChanged;

        void Awake()
        {
            Instance = this;
            Apply();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Toggle()
        {
            SoundOn = !SoundOn;
            Apply();
            SoundChanged?.Invoke(SoundOn);
            if (SoundOn) Play(Sfx.Tap);
        }

        void Apply()
        {
            AudioListener.volume = SoundOn ? 1f : 0f;
            if (musicSource != null) musicSource.volume = musicVolume;
        }

        public void PlayMusic()
        {
            if (musicSource == null || music == null) return;
            musicSource.clip = music;
            musicSource.loop = true;
            if (!musicSource.isPlaying) musicSource.Play();
        }

        public void StopMusic() { if (musicSource != null) musicSource.Stop(); }
        public void PauseMusic(bool paused) { if (musicSource == null) return; if (paused) musicSource.Pause(); else musicSource.UnPause(); }

        public void Play(Sfx s, float volume = 1f)
        {
            if (sfxSource == null) return;
            var clip = s switch
            {
                Sfx.Coin => coin, Sfx.Crystal => crystal, Sfx.Bonus => bonus, Sfx.Chest => chest,
                Sfx.Win => win, Sfx.Lose => lose, Sfx.Tap => tap, Sfx.Step => step, _ => null
            };
            if (clip != null) sfxSource.PlayOneShot(clip, volume);
        }
    }
}
