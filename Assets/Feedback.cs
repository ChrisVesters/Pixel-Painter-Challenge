using System.Collections.Generic;

using UnityEngine;

public enum FeedbackEvent
{
	Corner,
	Blocked,
	Paint,
	Undo,
	Win,
	Lose
}

// Sound and vibration for what happens in the game, as far as the settings allow.
public static class Feedback
{
	private static AudioSource source;
	private static readonly Dictionary<FeedbackEvent, AudioClip> clips = new();

#if UNITY_ANDROID && !UNITY_EDITOR
	private static AndroidJavaObject vibrator;
#endif

	public static void Play(FeedbackEvent feedbackEvent)
	{
		if (GameSettings.Sound)
		{
			GetSource().PlayOneShot(GetClip(feedbackEvent));
		}
		if (GameSettings.Vibration)
		{
			Vibrate(GetVibration(feedbackEvent));
		}
	}

	// In milliseconds. Short, as a tap on the finger rather than a buzz.
	private static long GetVibration(FeedbackEvent feedbackEvent)
	{
		return feedbackEvent switch
		{
			FeedbackEvent.Corner => 8,
			FeedbackEvent.Blocked => 40,
			FeedbackEvent.Paint => 20,
			FeedbackEvent.Undo => 12,
			FeedbackEvent.Win => 60,
			FeedbackEvent.Lose => 80,
			_ => 0
		};
	}

	private static float[] CreateSamples(FeedbackEvent feedbackEvent)
	{
		// Semitones from A4: C5 is 3, E5 7, G5 10 and C6 15.
		return feedbackEvent switch
		{
			FeedbackEvent.Corner => SoundSynth.Play(0.2f, Note(15, 0.05f)),
			FeedbackEvent.Blocked => SoundSynth.Play(0.3f, Note(-14, 0.08f), Note(-16, 0.12f)),
			FeedbackEvent.Paint => SoundSynth.Play(0.3f, Note(3, 0.06f), Note(10, 0.14f)),
			FeedbackEvent.Undo => SoundSynth.Play(0.25f, Note(10, 0.06f), Note(3, 0.12f)),
			FeedbackEvent.Win => SoundSynth.Play(0.35f, Note(3, 0.1f), Note(7, 0.1f), Note(10, 0.1f), Note(15, 0.45f)),
			FeedbackEvent.Lose => SoundSynth.Play(0.3f, Note(-2, 0.15f), Note(-5, 0.15f), Note(-9, 0.4f)),
			_ => new float[1]
		};
	}

	private static SoundSynth.Note Note(int semitones, float duration)
	{
		return new SoundSynth.Note(SoundSynth.Pitch(semitones), duration);
	}

	private static AudioClip GetClip(FeedbackEvent feedbackEvent)
	{
		if (!clips.TryGetValue(feedbackEvent, out AudioClip clip))
		{
			float[] samples = CreateSamples(feedbackEvent);
			clip = AudioClip.Create(feedbackEvent.ToString(), samples.Length, 1, SoundSynth.SAMPLE_RATE, false);
			clip.SetData(samples, 0);
			clips[feedbackEvent] = clip;
		}
		return clip;
	}

	// Kept when scenes are loaded, so a sound can finish after the scene changes.
	private static AudioSource GetSource()
	{
		if (source == null)
		{
			GameObject sourceObject = new("Feedback");
			Object.DontDestroyOnLoad(sourceObject);
			source = sourceObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.spatialBlend = 0;
		}
		return source;
	}

	private static void Vibrate(long milliseconds)
	{
#if UNITY_ANDROID && !UNITY_EDITOR
		try
		{
			if (vibrator == null)
			{
				vibrator = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
			}

			// The default strength of the phone.
			using AndroidJavaClass effectClass = new("android.os.VibrationEffect");
			using AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1);
			vibrator.Call("vibrate", effect);
		}
		catch (AndroidJavaException)
		{
			// Unity only asks for permission to vibrate when Handheld.Vibrate is
			// used, so this line is also needed for the code above to work.
			Handheld.Vibrate();
		}
#elif UNITY_IOS && !UNITY_EDITOR
		// iOS has no control over the length.
		if (milliseconds >= 40)
		{
			Handheld.Vibrate();
		}
#endif
	}
}
