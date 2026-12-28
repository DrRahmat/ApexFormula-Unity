using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Multi-layer procedural F1 Power Unit audio engine:
    /// V6-hybrid + V10 upper harmonic scream, upshift ignition-cut pop,
    /// downshift exhaust crackle, ERS turbine whine, wind rush, tyre scrub,
    /// rain patter, kerb rumble, contact crunch, and FIA start tones.
    /// </summary>
    public class AudioSynth : MonoBehaviour
    {
        private const int SR = 44100;
        private const float MasterTrim = 0.82f;

        private AudioSource engineLow;
        private AudioSource engineHigh;
        private AudioSource ersSrc;
        private AudioSource windSrc;
        private AudioSource tyreSrc;
        private AudioSource rainSrc;
        private AudioSource sfxSrc;

        private AudioClip beepClip;
        private AudioClip goClip;
        private AudioClip shiftClip;
        private AudioClip crackleClip;
        private AudioClip crashClip;
        private AudioClip clickClip;
        private AudioClip whooshClip;
        private AudioClip cheerClip;
        private AudioClip shutterClip;

        private float enginePitch = 0.7f;
        private float engineVol = 0f;
        private float shiftDip = 0f;
        private float whooshCd = 0f;
        private bool drivingPaused;

        private void Awake()
        {
            engineLow = MakeLoop("EngineLow", BuildEngineClip(105f, false));
            engineHigh = MakeLoop("EngineHigh", BuildEngineClip(210f, true));
            ersSrc = MakeLoop("ErsWhine", BuildToneLoop(520f, 0.35f));
            windSrc = MakeLoop("WindNoise", BuildNoiseLoop(0.16f, 0.12f));
            tyreSrc = MakeLoop("TyreScrub", BuildToneLoop(860f, 0.45f));
            rainSrc = MakeLoop("RainAmb", BuildNoiseLoop(0.45f, 0.40f));

            sfxSrc = gameObject.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            sfxSrc.spatialBlend = 0f;

            beepClip = BuildToneBurst(440f, 0.13f, 0.38f);
            goClip = BuildChordBurst(new[] { 660f, 880f, 1320f }, 0.32f, 0.42f);
            shiftClip = BuildNoiseBurst(0.065f, 0.45f, 180f);
            crackleClip = BuildCrackleBurst(0.20f, 0.30f);
            crashClip = BuildNoiseBurst(0.24f, 0.65f, 95f);
            clickClip = BuildToneBurst(920f, 0.04f, 0.25f);
            whooshClip = BuildWhoosh(0.26f, 0.35f);
            cheerClip = BuildChordBurst(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.65f, 0.36f);
            shutterClip = BuildNoiseBurst(0.055f, 0.35f, 1400f);

            ApplySoundEnabled(SaveData.SoundOn);
        }

        public void ApplySoundEnabled(bool on)
        {
            AudioListener.volume = on ? MasterTrim : 0f;
        }

        public void SetDrivingAudioPaused(bool paused)
        {
            if (drivingPaused == paused) return;
            drivingPaused = paused;
            var loops = new[] { engineLow, engineHigh, ersSrc, windSrc, tyreSrc, rainSrc };
            foreach (var source in loops)
            {
                if (source == null) continue;
                if (paused) source.Pause();
                else source.UnPause();
            }
        }

        public void UpdateTelemetry(float rpm01, float speed01, float slip01, bool racing, bool ersActive, bool rain, bool onKerb, float dt)
        {
            if (whooshCd > 0f) whooshCd -= dt;
            shiftDip = Mathf.MoveTowards(shiftDip, 0f, dt * 8f);

            float targetPitch = racing ? Mathf.Lerp(0.68f, 2.38f, rpm01) : Mathf.Lerp(0.55f, 1.35f, rpm01);
            targetPitch -= shiftDip * 0.22f;
            enginePitch = Mathf.Lerp(enginePitch, targetPitch, 1f - Mathf.Exp(-18f * dt));

            float targetVol = racing ? (0.28f + rpm01 * 0.22f) : 0.07f;
            engineVol = Mathf.Lerp(engineVol, targetVol, 1f - Mathf.Exp(-10f * dt));

            engineLow.pitch = enginePitch;
            engineLow.volume = engineVol * (1f - shiftDip * 0.35f);

            engineHigh.pitch = enginePitch * 1.12f;
            engineHigh.volume = engineVol * Mathf.SmoothStep(0.38f, 0.96f, rpm01) * 0.62f;

            // ERS electric whine
            float ersTarget = (racing && ersActive) ? 0.24f : 0f;
            ersSrc.volume = Mathf.Lerp(ersSrc.volume, ersTarget, 1f - Mathf.Exp(-12f * dt));
            ersSrc.pitch = Mathf.Lerp(0.85f, 1.85f, speed01);

            // Aero wind rush
            windSrc.volume = racing ? Mathf.Pow(speed01, 1.6f) * 0.22f : 0f;
            windSrc.pitch = 0.75f + speed01 * 0.9f;

            // Tyre scrub & kerb buzz
            float tyreTarget = racing ? Mathf.Clamp01(slip01 * 0.9f + (onKerb ? 0.35f : 0f)) * 0.22f : 0f;
            tyreSrc.volume = Mathf.Lerp(tyreSrc.volume, tyreTarget, 1f - Mathf.Exp(-14f * dt));
            tyreSrc.pitch = onKerb ? 0.38f : Mathf.Lerp(0.85f, 1.35f, slip01);

            // Rain ambient loop
            rainSrc.volume = Mathf.Lerp(rainSrc.volume, rain ? (racing ? 0.14f : 0.08f) : 0f, 1f - Mathf.Exp(-5f * dt));
        }

        public void OnUpshift()
        {
            shiftDip = 1f;
            PlayOne(shiftClip, 0.55f, Random.Range(0.95f, 1.08f));
        }

        public void OnDownshift()
        {
            PlayOne(crackleClip, 0.45f, Random.Range(0.92f, 1.08f));
        }

        public void PlayBeep(bool go) => PlayOne(go ? goClip : beepClip, go ? 0.75f : 0.55f, 1f);
        public void PlayClick() => PlayOne(clickClip, 0.45f, 1f);
        public void PlayCrash() => PlayOne(crashClip, 0.85f, Random.Range(0.85f, 1.15f));
        public void PlayCheer() => PlayOne(cheerClip, 0.65f, 1f);
        public void PlayShutter() => PlayOne(shutterClip, 0.60f, 1f);

        public void PlayWhoosh()
        {
            if (whooshCd > 0f) return;
            whooshCd = 0.45f;
            PlayOne(whooshClip, 0.52f, Random.Range(0.9f, 1.12f));
        }

        private void PlayOne(AudioClip clip, float vol, float pitch)
        {
            if (!SaveData.SoundOn || clip == null || sfxSrc == null) return;
            sfxSrc.pitch = pitch;
            sfxSrc.PlayOneShot(clip, vol);
        }

        private AudioSource MakeLoop(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.Play();
            return src;
        }

        private static AudioClip BuildEngineClip(float fundamental, bool upperLayer)
        {
            // Seamless integer-cycle loop so there is ZERO click at loop boundary
            int cycles = upperLayer ? 48 : 24;
            int samples = Mathf.RoundToInt(cycles * (SR / fundamental));
            var buf = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples * cycles * Mathf.PI * 2f;
                float v = upperLayer
                    ? Mathf.Sin(t) * 0.42f + Mathf.Sin(t * 2f) * 0.30f + Mathf.Sin(t * 3f) * 0.18f + Mathf.Sin(t * 5f) * 0.10f
                    : Mathf.Sin(t) * 0.50f + Mathf.Sin(t * 1.5f) * 0.25f + Mathf.Sin(t * 2f) * 0.18f + Mathf.Sin(t * 4f) * 0.09f;
                // Soft tanh harmonic warmth
                buf[i] = (float)System.Math.Tanh(v * 1.35f) * 0.55f;
            }
            return MakeClip("Engine", buf);
        }

        private static AudioClip BuildToneLoop(float freq, float amp)
        {
            int cycles = 32;
            int samples = Mathf.RoundToInt(cycles * (SR / freq));
            var buf = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples * cycles * Mathf.PI * 2f;
                buf[i] = (Mathf.Sin(t) * 0.65f + Mathf.Sin(t * 2f) * 0.35f) * amp;
            }
            return MakeClip("Tone", buf);
        }

        private static AudioClip BuildNoiseLoop(float lp, float amp)
        {
            int samples = SR * 2;
            var buf = new float[samples];
            var rng = new System.Random(1337);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, white, lp);
                buf[i] = prev * amp;
            }
            return MakeClip("Noise", buf);
        }

        private static AudioClip BuildToneBurst(float freq, float dur, float amp)
        {
            int samples = Mathf.RoundToInt(SR * dur);
            var buf = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float env = Mathf.Sin(Mathf.Min(1f, u * 10f) * Mathf.PI * 0.5f) * (1f - u);
                float t = i / (float)SR * freq * Mathf.PI * 2f;
                buf[i] = (Mathf.Sin(t) * 0.8f + Mathf.Sin(t * 2f) * 0.2f) * env * amp;
            }
            return MakeClip("ToneBurst", buf);
        }

        private static AudioClip BuildChordBurst(float[] freqs, float dur, float amp)
        {
            int samples = Mathf.RoundToInt(SR * dur);
            var buf = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float env = Mathf.Min(1f, u * 16f) * Mathf.Pow(1f - u, 1.4f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += Mathf.Sin(i / (float)SR * freqs[f] * Mathf.PI * 2f);
                buf[i] = (sum / freqs.Length) * env * amp;
            }
            return MakeClip("Chord", buf);
        }

        private static AudioClip BuildNoiseBurst(float dur, float amp, float thumpFreq)
        {
            int samples = Mathf.RoundToInt(SR * dur);
            var buf = new float[samples];
            var rng = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float env = Mathf.Pow(1f - u, 2.2f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(i / (float)SR * thumpFreq * (1f - u * 0.5f) * Mathf.PI * 2f);
                buf[i] = (white * 0.55f + thump * 0.45f) * env * amp;
            }
            return MakeClip("Burst", buf);
        }

        private static AudioClip BuildCrackleBurst(float dur, float amp)
        {
            int samples = Mathf.RoundToInt(SR * dur);
            var buf = new float[samples];
            var rng = new System.Random(77);
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float pop = (Mathf.Sin(u * 45f) > 0.72f) ? 1f : 0.12f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                buf[i] = n * pop * (1f - u) * amp;
            }
            return MakeClip("Crackle", buf);
        }

        private static AudioClip BuildWhoosh(float dur, float amp)
        {
            int samples = Mathf.RoundToInt(SR * dur);
            var buf = new float[samples];
            var rng = new System.Random(99);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float env = Mathf.Sin(u * Mathf.PI);
                float lp = 0.08f + env * 0.35f;
                prev = Mathf.Lerp(prev, (float)(rng.NextDouble() * 2.0 - 1.0), lp);
                buf[i] = prev * env * amp;
            }
            return MakeClip("Whoosh", buf);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
