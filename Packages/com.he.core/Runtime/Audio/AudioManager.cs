using System;
using System.Collections.Generic;
using System.Threading;
using He.Core.Patterns;
using He.Core.Pooling;
using UnityEngine;
using UnityEngine.Audio;

namespace He.Core.Audio
{
    /// <summary>
    /// Zero-GC pooled audio controller supporting 2D/3D SFX, frequent-sound voice stealing,
    /// and smooth dual-channel music crossfading via Unity 6 <see cref="Awaitable"/>.
    /// </summary>
    [AddComponentMenu("He Core/Audio/Audio Manager")]
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Pool Settings")]
        [SerializeField] private SoundEmitter emitterPrefab;
        [SerializeField] private int defaultPoolCapacity = 16;
        [SerializeField] private int maxPoolSize = 64;
        [SerializeField] private int maxFrequentSoundInstances = 8;

        private ComponentPool<SoundEmitter> m_EmitterPool;
        private readonly Queue<SoundEmitter> m_FrequentEmitters = new(16);
        private readonly Dictionary<SoundDataSO, int> m_LastClipIndexMap = new(32);

        private AudioSource m_MusicSourceA;
        private AudioSource m_MusicSourceB;
        private bool m_UseSourceA = true;
        private CancellationTokenSource m_MusicFadeCts;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this)
            {
                return;
            }

            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (m_EmitterPool != null)
            {
                return;
            }

            var poolRoot = new GameObject("SFX Pool");
            poolRoot.transform.SetParent(transform, false);

            m_EmitterPool = new ComponentPool<SoundEmitter>(
                createFunc: () =>
                {
                    if (emitterPrefab != null)
                    {
                        return Instantiate(emitterPrefab, poolRoot.transform);
                    }

                    var go = new GameObject("SoundEmitter", typeof(AudioSource), typeof(SoundEmitter));
                    go.transform.SetParent(poolRoot.transform, false);
                    return go.GetComponent<SoundEmitter>();
                },
                parent: poolRoot.transform,
                defaultCapacity: defaultPoolCapacity,
                maxSize: maxPoolSize);

            m_EmitterPool.Prewarm(Mathf.Min(defaultPoolCapacity, 8));

            m_MusicSourceA = CreateMusicSource("Music Channel A");
            m_MusicSourceB = CreateMusicSource("Music Channel B");
        }

        /// <summary>
        /// Plays a <see cref="SoundDataSO"/> using a pooled <see cref="SoundEmitter"/>.
        /// Returns the emitter handle (or null if the sound data has no valid clips).
        /// </summary>
        public SoundEmitter PlaySound(SoundDataSO data, Vector3 position = default, Transform followTarget = null)
        {
            if (data == null)
            {
                return null;
            }

            EnsureInitialized();

            int lastIndex = m_LastClipIndexMap.TryGetValue(data, out int cachedIndex) ? cachedIndex : -1;
            AudioClip clip = data.GetRandomClip(ref lastIndex);
            if (clip == null)
            {
                return null;
            }

            m_LastClipIndexMap[data] = lastIndex;

            if (data.frequentSound)
            {
                EnforceFrequentVoiceLimit();
            }

            SoundEmitter emitter = m_EmitterPool.Get();
            emitter.Initialize(data, clip, ReturnEmitter);
            emitter.WithPosition(position);
            if (followTarget != null)
            {
                emitter.Follow(followTarget);
            }

            if (data.frequentSound)
            {
                m_FrequentEmitters.Enqueue(emitter);
            }

            emitter.Play();
            return emitter;
        }

        /// <summary>
        /// Smoothly crossfades background music to <paramref name="clip"/> over <paramref name="fadeDuration"/> seconds.
        /// </summary>
        public async Awaitable CrossfadeMusicAsync(
            AudioClip clip,
            float fadeDuration = 1f,
            float targetVolume = 1f,
            AudioMixerGroup mixerGroup = null,
            bool loop = true)
        {
            EnsureInitialized();

            CancelMusicFade();
            m_MusicFadeCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            CancellationToken ct = m_MusicFadeCts.Token;

            AudioSource outgoing = m_UseSourceA ? m_MusicSourceA : m_MusicSourceB;
            AudioSource incoming = m_UseSourceA ? m_MusicSourceB : m_MusicSourceA;
            m_UseSourceA = !m_UseSourceA;

            incoming.clip = clip;
            incoming.loop = loop;
            incoming.outputAudioMixerGroup = mixerGroup;
            incoming.volume = 0f;

            if (clip != null)
            {
                incoming.Play();
            }

            float outgoingStartVolume = outgoing.volume;
            float duration = Mathf.Max(0f, fadeDuration);

            if (duration <= 0.001f)
            {
                outgoing.volume = 0f;
                outgoing.Stop();
                incoming.volume = clip != null ? Mathf.Clamp01(targetVolume) : 0f;
                return;
            }

            float elapsed = 0f;
            float clampedTarget = Mathf.Clamp01(targetVolume);

            try
            {
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    outgoing.volume = Mathf.Lerp(outgoingStartVolume, 0f, t);
                    incoming.volume = clip != null ? Mathf.Lerp(0f, clampedTarget, t) : 0f;
                    await Awaitable.NextFrameAsync(ct);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            outgoing.volume = 0f;
            outgoing.Stop();
            incoming.volume = clip != null ? clampedTarget : 0f;
        }

        public Awaitable StopMusicAsync(float fadeOutDuration = 0.5f)
        {
            return CrossfadeMusicAsync(null, fadeOutDuration, 0f);
        }

        public void StopAllSounds()
        {
            m_FrequentEmitters.Clear();
            m_EmitterPool?.ReleaseAllActive();
        }

        protected override void OnDestroy()
        {
            CancelMusicFade();
            m_FrequentEmitters.Clear();
            m_LastClipIndexMap.Clear();
            m_EmitterPool?.Dispose();
            m_EmitterPool = null;
            base.OnDestroy();
        }

        private void EnforceFrequentVoiceLimit()
        {
            while (m_FrequentEmitters.Count > 0)
            {
                SoundEmitter oldest = m_FrequentEmitters.Peek();
                if (oldest == null || !oldest.IsPlaying)
                {
                    m_FrequentEmitters.Dequeue();
                    continue;
                }

                if (m_FrequentEmitters.Count >= maxFrequentSoundInstances)
                {
                    m_FrequentEmitters.Dequeue().Stop();
                }
                else
                {
                    break;
                }
            }
        }

        private void ReturnEmitter(SoundEmitter emitter)
        {
            m_EmitterPool?.Release(emitter);
        }

        private AudioSource CreateMusicSource(string channelName)
        {
            var go = new GameObject(channelName, typeof(AudioSource));
            go.transform.SetParent(transform, false);
            var source = go.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            return source;
        }

        private void CancelMusicFade()
        {
            if (m_MusicFadeCts != null)
            {
                m_MusicFadeCts.Cancel();
                m_MusicFadeCts.Dispose();
                m_MusicFadeCts = null;
            }
        }
    }
}
