using System.Linq;

using NUnit.Framework;

public class SoundSynthTests
{
	[Test]
	public void LengthFollowsTheNotes()
	{
		float[] samples = SoundSynth.Play(0.5f, new SoundSynth.Note(440, 0.1f), new SoundSynth.Note(880, 0.2f));

		Assert.AreEqual((int)(0.1f * SoundSynth.SAMPLE_RATE) + (int)(0.2f * SoundSynth.SAMPLE_RATE), samples.Length);
	}

	[Test]
	public void StaysWithinTheVolume()
	{
		float[] samples = SoundSynth.Play(0.5f, new SoundSynth.Note(440, 0.1f), new SoundSynth.Note(1320, 0.1f));

		Assert.LessOrEqual(samples.Max(sample => System.Math.Abs(sample)), 0.5f);
		Assert.Greater(samples.Max(), 0.1f);
	}

	[Test]
	public void StartsAndEndsSilent()
	{
		float[] samples = SoundSynth.Play(1, new SoundSynth.Note(440, 0.1f));

		Assert.AreEqual(0, samples[0], 0.01f);
		Assert.AreEqual(0, samples[samples.Length - 1], 0.01f);
	}

	[Test]
	public void PitchIsInSemitonesFromA4()
	{
		Assert.AreEqual(440, SoundSynth.Pitch(0), 0.01f);
		Assert.AreEqual(880, SoundSynth.Pitch(12), 0.01f);
		Assert.AreEqual(523.25f, SoundSynth.Pitch(3), 0.01f);
	}
}
