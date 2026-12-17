using UnityEngine;

namespace ProjectileLab33.Systems
{
    /// <summary>
    /// Менеджер звуковых событий: запуск, удар о землю, ошибка ввода, клик UI.
    /// Поддерживает процедурную генерацию звуковых сигналов при отсутствии внешних WAV-файлов.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Источник и клипы")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip launchClip;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private AudioClip errorClip;
        [SerializeField] private AudioClip uiClickClip;

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            if (launchClip == null) launchClip = CreateSweepClip("SFX_Launch", 220f, 680f, 0.22f, 0.35f);
            if (impactClip == null) impactClip = CreateNoiseBurstClip("SFX_Impact", 0.25f, 0.45f);
            if (errorClip == null) errorClip = CreateToneClip("SFX_Error", 165f, 0.28f, 0.35f);
            if (uiClickClip == null) uiClickClip = CreateToneClip("SFX_Click", 880f, 0.05f, 0.2f);
        }

        public void PlayLaunch() => PlayClip(launchClip);
        public void PlayImpact() => PlayClip(impactClip);
        public void PlayError() => PlayClip(errorClip);
        public void PlayUiClick() => PlayClip(uiClickClip);

        public void SetVolume(float volume01)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(volume01);
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private static AudioClip CreateToneClip(string name, float freq, float duration, float amplitude)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = 1f - (i / (float)samples);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * amplitude;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSweepClip(string name, float f0, float f1, float duration, float amplitude)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float progress = i / (float)samples;
                float freq = Mathf.Lerp(f0, f1, progress);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(progress * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * amplitude;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurstClip(string name, float duration, float amplitude)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(33);
            for (int i = 0; i < samples; i++)
            {
                float env = Mathf.Pow(1f - (i / (float)samples), 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float low = Mathf.Sin(2f * Mathf.PI * 95f * (i / (float)sampleRate));
                data[i] = (noise * 0.6f + low * 0.4f) * env * amplitude;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
