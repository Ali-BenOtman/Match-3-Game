using System;

namespace Match3.Core
{
    /// <summary>
    /// Makes a placeholder key-click sound from maths, so the hub has sound before any real audio file exists.
    /// A short decaying tone (the "body" of the click) mixed with a very short noise burst (the "tick").
    /// High tone + short decay sounds like a clicky switch; low tone + longer decay sounds like a deep "thock".
    /// Returns samples between -1 and 1 for a mono clip. The same inputs always give the same sound.
    /// </summary>
    public static class ClickSynth
    {
        public static float[] Generate(int sampleRate, float toneHz, float decaySeconds, float noiseMix, float lengthSeconds, int seed)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException("sampleRate");
            if (decaySeconds <= 0f) throw new ArgumentOutOfRangeException("decaySeconds");
            if (lengthSeconds <= 0f) throw new ArgumentOutOfRangeException("lengthSeconds");

            float mix = noiseMix < 0f ? 0f : (noiseMix > 1f ? 1f : noiseMix);
            int count = (int)(sampleRate * lengthSeconds);
            var samples = new float[count];
            var random = new Random(seed);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float tone = (float)(Math.Sin(2.0 * Math.PI * toneHz * t) * Math.Exp(-t / decaySeconds));
                float noise = ((float)random.NextDouble() * 2f - 1f) * (float)Math.Exp(-t / (decaySeconds * 0.3f));

                float value = 0.8f * ((1f - mix) * tone + mix * noise);
                samples[i] = value < -1f ? -1f : (value > 1f ? 1f : value);
            }

            return samples;
        }
    }
}
