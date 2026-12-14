using UnityEngine;

namespace LastGamble.Presentation
{
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;

        public static AudioClip Drone(int seed)
        {
            const float length = 8f;
            int count = (int)(SampleRate * length);
            var data = new float[count];
            var random = new System.Random(seed);
            float noise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0.5f * Sin(55f, t) + 0.3f * Sin(55.375f, t) + 0.22f * Sin(82.5f, t) + 0.12f * Sin(110.25f, t);
                s *= 0.65f + 0.35f * Sin(0.125f, t);
                noise += ((float)random.NextDouble() * 2f - 1f - noise) * 0.02f;
                s += noise * 0.9f;
                data[i] = s;
            }

            float fade = SampleRate * 0.05f;
            for (int i = 0; i < fade; i++)
            {
                float k = i / fade;
                data[i] *= Mathf.Lerp(0.85f, 1f, k);
                data[count - 1 - i] *= Mathf.Lerp(0.85f, 1f, k);
            }

            return Create("Drone", Normalize(data, 0.7f));
        }

        public static AudioClip NoiseBurst(string name, int seed, float duration, float decay, float lowpass, float gain)
        {
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(seed);
            float filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                filtered += (white - filtered) * lowpass;
                float attack = Mathf.Clamp01(t / 0.004f);
                data[i] = filtered * attack * Mathf.Exp(-t * decay);
            }

            return Create(name, Normalize(data, gain));
        }

        public static AudioClip Tone(string name, float frequency, float duration, float attack, float release, float gain)
        {
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Clamp01(t / attack) * Mathf.Clamp01((duration - t) / release);
                data[i] = (Sin(frequency, t) + 0.15f * Sin(frequency * 2f, t)) * envelope;
            }

            return Create(name, Normalize(data, gain));
        }

        public static AudioClip Thump(string name, float startFrequency, float endFrequency, float duration, float gain)
        {
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)count;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, k);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-k * 6f);
            }

            return Create(name, Normalize(data, gain));
        }

        public static AudioClip Heartbeat()
        {
            const float duration = 0.7f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            AddThump(data, 0f, 58f, 0.9f);
            AddThump(data, 0.24f, 52f, 0.6f);
            return Create("Heartbeat", Normalize(data, 0.9f));
        }

        public static AudioClip DealerVoice(int seed)
        {
            const float duration = 0.75f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(seed);
            float baseFrequency = 70f + (float)random.NextDouble() * 25f;
            float phase = 0f;
            float noise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float frequency = baseFrequency * (1f + 0.08f * Mathf.Sin(t * 5f));
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float saw = 0f;
                for (int h = 1; h <= 6; h++)
                {
                    saw += Mathf.Sin(phase * h) / h;
                }

                noise += ((float)random.NextDouble() * 2f - 1f - noise) * 0.15f;
                float tremolo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                float envelope = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duration - t) / 0.25f);
                float s = (saw * 0.8f + noise * 0.6f) * tremolo * envelope;
                data[i] = (float)System.Math.Tanh(s * 2.5f);
            }

            return Create("DealerVoice" + seed, Normalize(data, 0.75f));
        }

        public static AudioClip Drag(int seed)
        {
            const float duration = 2.6f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(seed);
            float low = 0f;
            float lower = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.3f;
                lower += (white - lower) * 0.03f;
                float band = low - lower;

                float stutterRate = Mathf.Lerp(16f, 9f, t / duration);
                float stutter = Mathf.Sin(2f * Mathf.PI * stutterRate * t + 2.5f * Mathf.Sin(2f * Mathf.PI * 1.3f * t)) > -0.2f ? 1f : 0.25f;
                phase += 2f * Mathf.PI * (540f + 90f * Mathf.Sin(2f * Mathf.PI * 1.7f * t)) / SampleRate;
                float squeal = Mathf.Sin(phase) * 0.12f * Mathf.Clamp01(Mathf.Sin(2f * Mathf.PI * 0.8f * t));
                float distance = Mathf.Exp(-t * 1.1f);
                float attack = Mathf.Clamp01((t - 0.12f) / 0.05f);
                float s = (band * 1.6f * stutter + squeal) * distance * attack;

                if (t < 0.3f)
                {
                    s += Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 16f) * 1.4f;
                }

                data[i] = s;
            }

            return Create("Drag", Normalize(data, 0.8f));
        }


        public static AudioClip Gunshot(int seed)
        {
            const float duration = 1.6f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(seed);
            float low = 0f;
            float tail = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.35f;
                tail += (white - tail) * 0.05f;
                float crack = white * Mathf.Exp(-t * 55f) * 1.4f;
                float body = low * Mathf.Exp(-t * 9f);
                float boom = Mathf.Sin(2f * Mathf.PI * (62f - 20f * t) * t) * Mathf.Exp(-t * 7f) * 1.3f;
                float room = tail * Mathf.Exp(-t * 2.4f) * 1.6f;
                data[i] = (float)System.Math.Tanh((crack + body + boom + room) * 2.2f);
            }

            return Create("Gunshot", Normalize(data, 0.95f));
        }

        public static AudioClip DryFire()
        {
            const float duration = 0.12f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(31);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                float click = white * Mathf.Exp(-t * 160f) + Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 90f) * 0.6f
                    + Mathf.Sin(2f * Mathf.PI * 3700f * t) * Mathf.Exp(-t * 120f) * 0.35f;
                data[i] = click;
            }

            return Create("DryFire", Normalize(data, 0.8f));
        }

        public static AudioClip Hammer()
        {
            const float duration = 0.16f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(32);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                float first = white * Mathf.Exp(-t * 120f) * 0.7f;
                float t2 = Mathf.Max(0f, t - 0.05f);
                float second = t > 0.05f ? (Mathf.Sin(2f * Mathf.PI * 1800f * t2) + white * 0.6f) * Mathf.Exp(-t2 * 110f) : 0f;
                data[i] = first + second;
            }

            return Create("Hammer", Normalize(data, 0.7f));
        }

        public static AudioClip CylinderSpin(int seed)
        {
            const float duration = 1.1f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(seed);
            float next = 0f;
            float interval = 0.028f;
            while (next < duration - 0.02f)
            {
                int start = (int)(next * SampleRate);
                float pitch = 2600f + (float)random.NextDouble() * 500f;
                for (int i = start; i < count && i < start + SampleRate / 40; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    data[i] += (Mathf.Sin(2f * Mathf.PI * pitch * t) * 0.6f + ((float)random.NextDouble() * 2f - 1f) * 0.5f) * Mathf.Exp(-t * 170f);
                }

                next += interval;
                interval *= 1.09f;
            }

            return Create("CylinderSpin", Normalize(data, 0.6f));
        }

        public static AudioClip Clink(string name, float pitch, float duration, float gain)
        {
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.002f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * pitch * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * pitch * 2.76f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * pitch * 5.4f * t))
                    * attack * Mathf.Exp(-t * 28f);
            }

            return Create(name, Normalize(data, gain));
        }

        public static AudioClip Tinnitus()
        {
            const float duration = 3.5f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t * 0.9f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 3900f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * 3912f * t)) * envelope;
            }

            return Create("Tinnitus", Normalize(data, 0.35f));
        }

        public static AudioClip Stimulant()
        {
            const float duration = 1.5f;
            int count = (int)(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(33);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.12f;
                float s = 0f;

                if (t < 0.08f)
                {
                    s += white * Mathf.Exp(-t * 90f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 3100f * t) * Mathf.Exp(-t * 70f) * 0.3f;
                }

                if (t > 0.06f && t < 0.35f)
                {
                    s += white * 0.25f * Mathf.Exp(-(t - 0.06f) * 9f);
                }

                foreach (float start in new[] { 0.45f, 0.7f })
                {
                    float u = t - start;
                    if (u > 0f && u < 0.16f)
                    {
                        s += (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 120f, u / 0.16f) * u) * 0.6f + low * 0.6f) * Mathf.Sin(u / 0.16f * Mathf.PI);
                    }
                }

                data[i] = s;
            }

            AddThump(data, 1.02f, 48f, 1.1f);
            AddThump(data, 1.26f, 44f, 0.8f);
            return Create("Stimulant", Normalize(data, 0.9f));
        }

        private static void AddThump(float[] data, float start, float frequency, float gain)
        {
            int offset = (int)(start * SampleRate);
            for (int i = offset; i < data.Length; i++)
            {
                float t = (i - offset) / (float)SampleRate;
                data[i] += Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 18f) * Mathf.Clamp01(t / 0.005f) * gain;
            }
        }

        private static float Sin(float frequency, float t)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        private static float[] Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (float value in data)
            {
                max = Mathf.Max(max, Mathf.Abs(value));
            }

            float scale = peak / max;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] *= scale;
            }

            return data;
        }

        private static AudioClip Create(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
