using UnityEngine;

// KeyClicker.cs
// Plays key clicks, each at a slightly random pitch. Clicks take turns on several audio sources: changing
// one source's pitch would also bend the click it is still playing, which is audible when sliding quickly
// across keys.
public class KeyClicker
{
    private const int VoiceCount = 6;

    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private int nextVoice;

    // Uses the given source and adds copies of it to the same object.
    public KeyClicker(AudioSource source)
    {
        voices[0] = source;
        for (int i = 1; i < voices.Length; i++)
        {
            AudioSource copy = source.gameObject.AddComponent<AudioSource>();
            copy.playOnAwake = false;
            copy.volume = source.volume;
            copy.spatialBlend = source.spatialBlend;
            copy.outputAudioMixerGroup = source.outputAudioMixerGroup;
            voices[i] = copy;
        }
    }

    public void Play(AudioClip clip, Vector2 pitchRange)
    {
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.pitch = Random.Range(pitchRange.x, pitchRange.y);
        voice.PlayOneShot(clip, GameSettings.SoundVolume);
    }
}
