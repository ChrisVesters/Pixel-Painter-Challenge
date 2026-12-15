using UnityEngine;

// The choices of the player, kept between sessions.
public static class GameSettings
{
	public static bool Symbols
	{
		get => Get("ShowSymbols", false);
		set => Set("ShowSymbols", value);
	}

	public static bool Sound
	{
		get => Get("Sound", true);
		set => Set("Sound", value);
	}

	public static bool Vibration
	{
		get => Get("Vibration", true);
		set => Set("Vibration", value);
	}

	// Off for players who prefer less motion: changes then happen at once.
	public static bool Animations
	{
		get => Get("Animations", true);
		set => Set("Animations", value);
	}

	private static bool Get(string key, bool defaultValue)
	{
		return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;
	}

	private static void Set(string key, bool value)
	{
		PlayerPrefs.SetInt(key, value ? 1 : 0);
		PlayerPrefs.Save();
	}
}
