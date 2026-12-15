using UnityEngine;

// Keeps the progress of the player between sessions.
public static class SavedProgress
{
	private const string KEY = "Progress";

	public static Progress Load()
	{
		return Progress.FromJson(PlayerPrefs.GetString(KEY, ""));
	}

	public static void CompleteLevel(string level, int strokes)
	{
		Progress progress = Load();
		progress.Complete(level, strokes);
		PlayerPrefs.SetString(KEY, progress.ToJson());
		PlayerPrefs.Save();
	}

	public static void Reset()
	{
		PlayerPrefs.DeleteKey(KEY);
		PlayerPrefs.Save();
	}
}
