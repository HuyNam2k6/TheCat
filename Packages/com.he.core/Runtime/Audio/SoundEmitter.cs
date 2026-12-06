using System;
using He.Core.Pooling;
using UnityEngine;

namespace He.Core.Audio
{
    /// <summary>
    /// Pooled audio playback node controlled by <see cref="AudioManager"/>.
    /// Automatically returns itself to the pool upon clip completion using Unity 6 <see cref="Awaitable"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    [AddComponentMenu("He Core/Audio/Sound Emitter")]
    public class SoundEmitter : MonoBehaviour, IPoolable
    {
        private AudioSource m_AudioSource;
        private Action<SoundEmitter> m_OnComplete;
        private Transform m_FollowTarget;
        private int m_PlayGeneration;
        private bool m_IsPlaying;

        public SoundDataSO Data { get; private set; }
        public AudioSource Source => m_AudioSource != null ? m_AudioSource : (m_AudioSource = GetComponent<AudioSource>());
        public bool IsPlaying => m_IsPlaying;

        private void Awake()
        {
            m_AudioSource = GetComponent<AudioSource>();
            m_AudioSource.playOnAwake = false;
        }

        private void LateUpdate()
        {
            if (m_IsPlaying && m_FollowTarget != null)
            {
                transform.position = m_FollowTarget.position;
            }
        }

        public void Initialize(SoundDataSO data, AudioClip clip, Action<SoundEmitter> onComplete)
        {
            Data = data;
            m_OnComplete = onComplete;

            AudioSource src = Source;
            src.clip = clip;
            src.outputAudioMixerGroup = data.mixerGroup;
            src.loop = data.loop;
            src.priority = data.priority;
            src.volume = data.GetRandomizedVolume();
            src.pitch = data.GetRandomizedPitch();
            src.spatialBlend = data.spatialBlend;
            src.minDistance = data.minDistance;
            src.maxDistance = data.maxDistance;
        }

        public SoundEmitter WithPosition(Vector3 worldPosition)
        {
            transform.position = worldPosition;
            return this;
        }

        public SoundEmitter Follow(Transform target)
        {
            m_FollowTarget = target;
            if (target != null)
            {
                transform.position = target.position;
            }

            return this;
        }

        public void Play()
        {
            AudioSource src = Source;
            if (src.clip == null)
            {
                Complete();
                return;
            }

            m_PlayGeneration++;
            m_IsPlaying = true;
            src.Play();

            if (!src.loop)
            {
                float speed = Mathf.Max(0.01f, Mathf.Abs(src.pitch));
                float duration = src.clip.length / speed;
                _ = WaitAndCompleteAsync(duration, m_PlayGeneration);
            }
        }

        public void Stop()
        {
            m_PlayGeneration++;
            if (m_AudioSource != null && m_AudioSource.isPlaying)
            {
                m_AudioSource.Stop();
            }

            if (m_IsPlaying)
            {
                Complete();
            }
        }

        public void OnSpawnFromPool()
        {
            m_FollowTarget = null;
            m_IsPlaying = false;
        }

        public void OnReturnToPool()
        {
            m_PlayGeneration++;
            m_IsPlaying = false;
            m_FollowTarget = null;
            Data = null;
            m_OnComplete = null;

            if (m_AudioSource != null)
            {
                m_AudioSource.Stop();
                m_AudioSource.clip = null;
            }
        }

        private async Awaitable WaitAndCompleteAsync(float durationSeconds, int generation)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(durationSeconds, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (this == null || !m_IsPlaying || m_PlayGeneration != generation)
            {
                return;
            }

            Complete();
        }

        private void Complete()
        {
            m_IsPlaying = false;
            Action<SoundEmitter> callback = m_OnComplete;
            m_OnComplete = null;
            callback?.Invoke(this);
        }
    }
}
