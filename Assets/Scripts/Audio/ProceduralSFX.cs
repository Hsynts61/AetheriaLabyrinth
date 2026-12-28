using UnityEngine;

namespace Aetheria.Audio
{
    /// <summary>
    /// Harici WAV/MP3 dosyalarına ihtiyaç duymadan çalışma zamanında atmosferik ses efektleri (SFX)
    /// üreten prosedürel ses sentezleyici. İlk kez Unity açanlar için sıfır eksik dosya garantisi sağlar.
    /// </summary>
    public class ProceduralSFX : MonoBehaviour
    {
        public static ProceduralSFX Instance { get; private set; }

        [Range(0f, 1f)]
        public float masterVolume = 0.65f;

        private AudioSource sfxSource;
        private AudioClip clipShard;
        private AudioClip clipKey;
        private AudioClip clipDash;
        private AudioClip clipHit;
        private AudioClip clipPortal;
        private AudioClip clipVictory;
        private AudioClip clipLocked;
        private AudioClip clipUIClick;
        private AudioClip clipFootstep;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            GenerateAllClips();
        }

        private void GenerateAllClips()
        {
            clipShard = CreateChimeClip("SFX_Shard", new[] { 880f, 1318.5f }, 0.22f, 0.35f);
            clipKey = CreateChimeClip("SFX_Key", new[] { 587.33f, 880f, 1174.66f }, 0.45f, 0.45f);
            clipPortal = CreateChimeClip("SFX_Portal", new[] { 440f, 554.37f, 659.25f, 880f }, 0.65f, 0.45f);
            clipVictory = CreateChimeClip("SFX_Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.9f, 0.5f);
            clipDash = CreateWhooshClip("SFX_Dash", 0.18f, 0.35f);
            clipHit = CreateImpactClip("SFX_Hit", 0.28f, 0.55f);
            clipLocked = CreateChimeClip("SFX_Locked", new[] { 220f, 185f }, 0.22f, 0.35f);
            clipUIClick = CreateChimeClip("SFX_Click", new[] { 660f }, 0.08f, 0.25f);
            clipFootstep = CreateImpactClip("SFX_Step", 0.05f, 0.12f);
        }

        public void PlayShardPickup() => PlayClip(clipShard, Random.Range(0.96f, 1.08f));
        public void PlayKeyPickup() => PlayClip(clipKey, 1f);
        public void PlayDash() => PlayClip(clipDash, Random.Range(0.92f, 1.12f));
        public void PlayPlayerHit() => PlayClip(clipHit, Random.Range(0.88f, 1.0f));
        public void PlayPortalWarp() => PlayClip(clipPortal, 1f);
        public void PlayVictoryFanfare() => PlayClip(clipVictory, 1f);
        public void PlayLockedFeedback() => PlayClip(clipLocked, 1f);
        public void PlayUIClick() => PlayClip(clipUIClick, 1.05f);
        public void PlayFootstep() => PlayClip(clipFootstep, Random.Range(0.85f, 1.2f), 0.35f);

        private void PlayClip(AudioClip clip, float pitch, float volumeScale = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, masterVolume * volumeScale);
        }

        private AudioClip CreateChimeClip(string clipName, float[] notes, float duration, float amplitude)
        {
            int sampleCount = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[sampleCount];
            int samplesPerNote = sampleCount / notes.Length;

            for (int i = 0; i < sampleCount; i++)
            {
                int noteIdx = Mathf.Min(notes.Length - 1, i / Mathf.Max(1, samplesPerNote));
                float freq = notes[noteIdx];
                float t = (float)i / SampleRate;
                float localProgress = (float)(i % Mathf.Max(1, samplesPerNote)) / Mathf.Max(1, samplesPerNote);
                float env = Mathf.Exp(-localProgress * 4.2f) * Mathf.Sin(Mathf.Min(1f, localProgress * 18f) * Mathf.PI * 0.5f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f;
                data[i] = wave * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateWhooshClip(string clipName, float duration, float amplitude)
        {
            int sampleCount = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[sampleCount];
            System.Random rng = new System.Random(42);
            float prev = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float progress = (float)i / sampleCount;
                float env = Mathf.Sin(progress * Mathf.PI);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Basit alçak geçiren filtre
                float cutoff = Mathf.Lerp(0.08f, 0.35f, env);
                prev = prev + cutoff * (white - prev);
                data[i] = prev * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateImpactClip(string clipName, float duration, float amplitude)
        {
            int sampleCount = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[sampleCount];
            System.Random rng = new System.Random(1337);

            for (int i = 0; i < sampleCount; i++)
            {
                float progress = (float)i / sampleCount;
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(155f, 42f, progress);
                float env = Mathf.Exp(-progress * 9f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                float body = Mathf.Sin(2f * Mathf.PI * freq * t);
                data[i] = (body + noise) * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
