using System;
using System.Linq;

// Makes the sound effects from notes, so that the game needs no sound files.
public static class SoundSynth
{
	public const int SAMPLE_RATE = 44100;

	// Short, to avoid a click at the start of a note.
	private const float ATTACK = 0.005f;

	public struct Note
	{
		public float Frequency;
		public float Duration;

		public Note(float frequency, float duration)
		{
			Frequency = frequency;
			Duration = duration;
		}
	}

	// The notes one after another. Each note fades out, and has a soft overtone
	// to sound less like a test tone.
	public static float[] Play(float volume, params Note[] notes)
	{
		int total = notes.Sum(note => Samples(note.Duration));
		float[] samples = new float[total];

		int start = 0;
		foreach (Note note in notes)
		{
			int count = Samples(note.Duration);
			for (int index = 0; index < count; ++index)
			{
				float time = (float)index / SAMPLE_RATE;
				float attack = Math.Min(1, time / ATTACK);
				// Ends at exactly zero, so the next note does not click either.
				float decay = (float)Math.Pow(1 - (float)index / count, 2);
				double phase = 2 * Math.PI * note.Frequency * time;
				float wave = (float)(0.8 * Math.Sin(phase) + 0.2 * Math.Sin(2 * phase));
				samples[start + index] = volume * attack * decay * wave;
			}
			start += count;
		}

		return samples;
	}

	// The frequency of a note in semitones from A4, which is 440 Hz.
	public static float Pitch(int semitones)
	{
		return 440 * (float)Math.Pow(2, semitones / 12.0);
	}

	private static int Samples(float duration)
	{
		return (int)(duration * SAMPLE_RATE);
	}
}
