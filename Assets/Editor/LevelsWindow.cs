using System;
using System.IO;
using System.Linq;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Lists the levels, to play them, import new ones and record solutions.
public class LevelsWindow : EditorWindow
{
	private const string FOLDER = "Assets/Resources/Levels";
	private const string SCENE = "Assets/Scenes/Level.unity";

	private Vector2 scroll;

	[MenuItem("Pixel Painter/Levels")]
	private static void Open()
	{
		GetWindow<LevelsWindow>("Levels");
	}

	// Keep up with the level that is being played.
	void OnInspectorUpdate()
	{
		Repaint();
	}

	void OnGUI()
	{
		EditorGUILayout.BeginHorizontal();
		if (GUILayout.Button("Import image..."))
		{
			ImportImage();
		}
		if (GUILayout.Button("Reset progress") && EditorUtility.DisplayDialog("Reset progress",
			"Forget which levels were completed, such that only the first level is unlocked? This also resets the count of level starts until the next ad.", "Reset", "Cancel"))
		{
			SavedProgress.Reset();
			Ads.Reset();
		}
		EditorGUILayout.EndHorizontal();

		DrawCurrentLevel();

		scroll = EditorGUILayout.BeginScrollView(scroll);
		foreach (TextAsset level in LevelManager.LoadLevels())
		{
			DrawLevel(level);
		}
		EditorGUILayout.EndScrollView();
	}

	private void DrawCurrentLevel()
	{
		LevelManager manager = Application.isPlaying ? LevelManager.Instance : null;
		if (manager == null || manager.game == null)
		{
			EditorGUILayout.HelpBox("Play a level and win it to record its solution.", MessageType.Info);
			return;
		}

		EditorGUILayout.HelpBox($"Playing {manager.levelName}: {manager.strokes.Count} strokes used.", MessageType.None);
		using (new EditorGUI.DisabledScope(manager.game.State != LevelState.Won))
		{
			if (GUILayout.Button("Save as solution"))
			{
				SaveSolution(manager.levelName, manager.strokes.ToArray());
			}
		}
	}

	private static void DrawLevel(TextAsset level)
	{
		LevelData data = LevelData.FromJson(level.text);

		EditorGUILayout.BeginHorizontal();
		EditorGUILayout.LabelField(level.name, GUILayout.MinWidth(100));
		EditorGUILayout.LabelField($"{data.width} x {data.height}", GUILayout.Width(60));
		EditorGUILayout.LabelField(data.solution.Length == 0 ? "No solution" : $"Solved in {data.solution.Length}", GUILayout.Width(80));

		// The most strokes for 3, 2 and 1 stars.
		EditorGUILayout.LabelField(new GUIContent("Stars", "The most strokes for 3, 2 and 1 stars"), GUILayout.Width(36));
		int[] stars = data.stars.Select(limit => EditorGUILayout.DelayedIntField(limit, GUILayout.Width(28))).ToArray();
		if (!stars.SequenceEqual(data.stars))
		{
			data.stars = stars;
			data.FixStars();
			Save(level.name, data);
		}

		if (GUILayout.Button("Play", GUILayout.Width(50)))
		{
			Play(level.name);
		}
		EditorGUILayout.EndHorizontal();
	}

	private static void Play(string levelName)
	{
		if (Application.isPlaying)
		{
			SessionState.SetString(LevelManager.EDITOR_LEVEL_KEY, levelName);
			LevelManager.Instance.restart();
		}
		else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
		{
			SessionState.SetString(LevelManager.EDITOR_LEVEL_KEY, levelName);
			EditorSceneManager.OpenScene(SCENE);
			EditorApplication.EnterPlaymode();
		}
	}

	private static void ImportImage()
	{
		string path = EditorUtility.OpenFilePanel("Import image", "", "png");
		if (path == "")
		{
			return;
		}

		try
		{
			string levelName = Import(path);
			EditorUtility.DisplayDialog("Level imported", $"Created {levelName}. Play it and save your solution to set the star limits.", "OK");
		}
		catch (Exception exception) when (exception is ArgumentException || exception is IOException)
		{
			EditorUtility.DisplayDialog("Can not import image", exception.Message, "OK");
		}
	}

	// Creates a level from a PNG file, and returns its name.
	public static string Import(string path)
	{
		Texture2D texture = new(1, 1);
		LevelData data;
		try
		{
			if (!texture.LoadImage(File.ReadAllBytes(path)))
			{
				throw new ArgumentException("This is not a valid image.");
			}
			data = LevelImporter.Import(texture.GetPixels32(), texture.width, texture.height);
		}
		finally
		{
			DestroyImmediate(texture);
		}

		string levelName = Path.GetFileNameWithoutExtension(path);
		if (File.Exists(GetPath(levelName)))
		{
			throw new ArgumentException($"There already is a level called {levelName}. Rename the image first.");
		}

		Save(levelName, data);
		return levelName;
	}

	public static void SaveSolution(string levelName, Stroke[] solution)
	{
		LevelData data = LevelData.FromJson(File.ReadAllText(GetPath(levelName)));

		// The first solution replaces the default limits. Later ones keep them,
		// but a longer solution must still earn 3 stars.
		if (data.solution.Length == 0)
		{
			data.stars = LevelData.GetDefaultStars(solution.Length);
		}
		data.solution = solution;
		data.FixStars();
		Save(levelName, data);
	}

	private static void Save(string levelName, LevelData data)
	{
		Directory.CreateDirectory(FOLDER);
		File.WriteAllText(GetPath(levelName), data.ToJson());
		AssetDatabase.ImportAsset(GetPath(levelName));
	}

	private static string GetPath(string levelName)
	{
		return $"{FOLDER}/{levelName}.json";
	}
}
