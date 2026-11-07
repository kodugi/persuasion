using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Investigation
{
    /// <summary>Owns Investigation BGM and sound-effect playback.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private AudioSource effectsSource;
        private AudioSource bgmSource;
        private AudioSource loopingSource;
        private AudioClip introBGM, mainBGM, dreamBGM, guardBGM;
        private AudioClip jumpScareSound, gameOverSound, soulPlaceSound, eyeSound, bigEyeSound, glitchSound;
        private AudioClip[] laughterSounds;
        private float soundEffectVolume, jumpScareVolume, jumpScareDuration;
        private Coroutine laughterCoroutine, jumpScareStopCoroutine;
        private bool audioLockedForJumpScare;
        private string lastBGMId;

        public void Initialize(AudioSource effects, AudioSource bgm, AudioClip intro, AudioClip main,
            AudioClip dream, AudioClip guard, AudioClip jumpScare, AudioClip gameOver,
            AudioClip[] laughter, AudioClip soul, AudioClip eye, AudioClip bigEye, AudioClip glitch,
            float effectVolume, float scareVolume, float scareDuration)
        {
            effectsSource = effects;
            bgmSource = bgm;
            introBGM = intro;
            mainBGM = main;
            dreamBGM = dream;
            guardBGM = guard;
            jumpScareSound = jumpScare;
            gameOverSound = gameOver;
            laughterSounds = laughter;
            soulPlaceSound = soul;
            eyeSound = eye;
            bigEyeSound = bigEye;
            glitchSound = glitch;
            soundEffectVolume = effectVolume;
            jumpScareVolume = scareVolume;
            jumpScareDuration = scareDuration;

            ConfigureSource(effectsSource, false);
            ConfigureSource(bgmSource, true);
            loopingSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(loopingSource, true);
            loopingSource.playOnAwake = false;
        }

        public void PlayBGM(string id, float maximumDuration = -1f)
        {
            if (audioLockedForJumpScare && id != ChiefManager.JumpScareSoundId) return;
            switch (id)
            {
                case ChiefManager.JumpScareSoundId: PlayJumpScare(maximumDuration); return;
                case ChiefManager.GameOverSoundId: PlayLoopingEffect(gameOverSound); return;
                case ChiefManager.LaughterSoundId: PlayLaughterLoop(); return;
                case ChiefManager.SoulPlaceSoundId: PlayOneShot(soulPlaceSound); return;
                case ChiefManager.EyeSoundId: PlayOneShot(eyeSound); return;
                case ChiefManager.BigEyeSoundId: PlayOneShot(bigEyeSound); return;
                case ChiefManager.GlitchSoundId: PlayOneShot(glitchSound); return;
            }

            AudioClip clip = id switch
            {
                ChiefManager.IntroBGMId => introBGM,
                ChiefManager.MainBGMId => mainBGM,
                ChiefManager.DreamBGMId => dreamBGM,
                "Guard" => guardBGM,
                _ => null
            };
            if (clip == null)
            {
                Debug.LogError("no clip for sound id: " + id);
                return;
            }

            StopOngoingEffects();
            lastBGMId = id;
            bgmSource.loop = true;
            bgmSource.volume = 1f;
            if (clip == bgmSource.resource && bgmSource.isPlaying) return;
            bgmSource.resource = clip;
            bgmSource.Play();
        }

        public void PlayOneShot(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("AudioManager sound effect clip is missing.", this);
                return;
            }
            effectsSource.PlayOneShot(clip, soundEffectVolume);
        }

        public void ResetAudioAfterGameOver(bool resumeBGM = true)
        {
            audioLockedForJumpScare = false;
            if (jumpScareStopCoroutine != null)
            {
                StopCoroutine(jumpScareStopCoroutine);
                jumpScareStopCoroutine = null;
            }
            StopOngoingEffects();
            effectsSource.Stop();
            effectsSource.resource = null;
            effectsSource.volume = soundEffectVolume;
            if (resumeBGM && !string.IsNullOrEmpty(lastBGMId))
            {
                string resumeId = lastBGMId;
                lastBGMId = null;
                PlayBGM(resumeId);
            }
        }

        public void StopBGM()
        {
            bgmSource.Stop();
            bgmSource.resource = null;
            lastBGMId = null;
        }

        private void PlayLoopingEffect(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogWarning("AudioManager looping sound effect clip is missing.", this);
                return;
            }
            StopLaughterLoop();
            if (loopingSource.resource == clip && loopingSource.isPlaying) return;
            loopingSource.Stop();
            loopingSource.resource = clip;
            loopingSource.loop = true;
            loopingSource.volume = soundEffectVolume;
            loopingSource.Play();
        }

        private void PlayLaughterLoop()
        {
            if (laughterCoroutine != null) return;
            AudioClip[] clips = laughterSounds == null
                ? Array.Empty<AudioClip>() : laughterSounds.Where(clip => clip != null).ToArray();
            if (clips.Length == 0)
            {
                Debug.LogWarning("AudioManager laughter clips are missing.", this);
                return;
            }
            loopingSource.Stop();
            loopingSource.loop = false;
            laughterCoroutine = StartCoroutine(PlayLaughterLoopCore(clips));
        }

        private IEnumerator PlayLaughterLoopCore(AudioClip[] clips)
        {
            int index = 0;
            while (!audioLockedForJumpScare)
            {
                AudioClip clip = clips[index];
                loopingSource.resource = clip;
                loopingSource.volume = soundEffectVolume;
                loopingSource.Play();
                yield return new WaitForSeconds(clip.length);
                index = (index + 1) % clips.Length;
            }
            laughterCoroutine = null;
        }

        private void StopLaughterLoop()
        {
            if (laughterCoroutine == null) return;
            StopCoroutine(laughterCoroutine);
            laughterCoroutine = null;
        }

        private void StopOngoingEffects()
        {
            StopLaughterLoop();
            if (loopingSource == null) return;
            loopingSource.Stop();
            loopingSource.resource = null;
        }

        private void PlayJumpScare(float maximumDuration)
        {
            if (jumpScareSound == null)
            {
                Debug.LogWarning("AudioManager jump-scare clip is missing.", this);
                return;
            }
            StopLaughterLoop();
            foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                source.Stop();
            audioLockedForJumpScare = true;
            effectsSource.resource = jumpScareSound;
            effectsSource.loop = false;
            effectsSource.volume = jumpScareVolume;
            effectsSource.Play();
            float requested = maximumDuration > 0f ? maximumDuration : jumpScareDuration;
            float duration = requested > 0f ? Mathf.Min(requested, jumpScareSound.length) : jumpScareSound.length;
            jumpScareStopCoroutine = StartCoroutine(StopJumpScareAfter(duration));
        }

        private IEnumerator StopJumpScareAfter(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            effectsSource.Stop();
            effectsSource.resource = null;
            effectsSource.volume = soundEffectVolume;
            jumpScareStopCoroutine = null;
        }

        private static void ConfigureSource(AudioSource source, bool loop)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
        }
    }
}
