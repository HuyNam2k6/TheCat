using UnityEngine;
using UnityEngine.Audio;

namespace He.Core.Audio
{
    /// <summary>
    /// Reusable ScriptableObject configuration for a sound effect or ambient cue.
    /// Supports randomized clip variations, pitch/volume jitter, spatial settings, and voice-stealing tagging.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundData", menuName = "He Core/Audio/Sound Data")]
    public class SoundDataSO : ScriptableObject
    {
        [Header("Clips")]
        public AudioClip[] clips;
        public AudioMixerGroup mixerGroup;

        [Header("Playback")]
        public bool loop;
        [Tooltip("Tag high-frequency SFX (footsteps, rapid fire) so AudioManager caps active voices.")]
        public bool frequentSound;
        [Range(0, 256)] public int priority = 128;

        [Header("Volume & Pitch")]
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float volumeVariance;
        [Range(-3f, 3f)] public float pitch = 1f;
        [Range(0f, 0.5f)] public float pitchVariance;

        [Header("Spatialization")]
        [Tooltip("0 = 2D UI sound, 1 = full 3D positional sound.")]
        [Range(0f, 1f)] public float spatialBlend;
        public float minDistance = 1f;
        public float maxDistance = 30f;

        /// <summary>
        /// Selects a random clip while avoiding playing the same clip twice in a row when multiple clips exist.
        /// </summary>
        public AudioClip GetRandomClip(ref int lastPlayedIndex)
        {
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            if (clips.Length == 1)
            {
                lastPlayedIndex = 0;
                return clips[0];
            }

            int index = Random.Range(0, clips.Length);
            if (index == lastPlayedIndex)
            {
                index = (index + 1) % clips.Length;
            }

            lastPlayedIndex = index;
            return clips[index];
        }

        public float GetRandomizedVolume()
        {
            if (volumeVariance <= 0f)
            {
                return volume;
            }

            return Mathf.Clamp01(volume + Random.Range(-volumeVariance, volumeVariance));
        }

        public float GetRandomizedPitch()
        {
            if (pitchVariance <= 0f)
            {
                return pitch;
            }

            return Mathf.Clamp(pitch + Random.Range(-pitchVariance, pitchVariance), -3f, 3f);
        }
    }
}
