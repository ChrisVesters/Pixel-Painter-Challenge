using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelManager : MonoBehaviour
{
	// The editor can set this to choose the level to play.
	public const string EDITOR_LEVEL_KEY = "PixelPainter.Level";

	public const string LEVEL_SCENE = "Level";
	public const string LEVEL_SELECT_SCENE = "LevelSelect";

	public static LevelManager Instance { get; private set; }

	// Static, such that it is kept when the scene is loaded again.
	private static int levelIndex = 0;

	public TextMeshProUGUI levelLabel;
	public TextMeshProUGUI cellsLabel;
	public TextMeshProUGUI movesLabel;

	private TextAsset[] levels;
	private LevelData levelData;

	public LevelGame game { get; private set; }
	public LevelData data => levelData;
	public Color currentColor { get; set; }

	// The paint color that the tutorial points at, if any.
	public Color? hintColor { get; set; }

	public string levelName => levels[levelIndex].name;
	public bool hasNext => levelIndex < levels.Length - 1;

	// The strokes that were used so far, without the ones that were undone.
	public List<Stroke> strokes { get; } = new();

	// Called after every stroke and undo.
	public event Action changed;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}
		Instance = this;

		levels = LoadLevels();
#if UNITY_EDITOR
		string editorLevel = UnityEditor.SessionState.GetString(EDITOR_LEVEL_KEY, "");
		UnityEditor.SessionState.EraseString(EDITOR_LEVEL_KEY);
		if (editorLevel != "")
		{
			levelIndex = Math.Max(0, Array.FindIndex(levels, level => level.name == editorLevel));
		}
#endif

		levelData = LevelData.FromJson(levels[levelIndex].text);
		game = new LevelGame(levelData);
		currentColor = levelData.colors[0];

		levelLabel.text = levelName;
		updateLabels();
	}

	// The levels are played in the order of their names.
	public static TextAsset[] LoadLevels()
	{
		return Resources.LoadAll<TextAsset>("Levels")
			.OrderBy(level => level.name, StringComparer.Ordinal)
			.ToArray();
	}

	public Color[] getPaintColors() {
		return levelData.colors;
	}

	public void paint(Outline outline)
	{
		game.Paint(outline.GetShape(), currentColor);
		strokes.Add(new Stroke
		{
			color = Array.IndexOf(levelData.colors, currentColor),
			corners = outline.Corners.ToArray()
		});
		Feedback.Play(game.State switch
		{
			LevelState.Won => FeedbackEvent.Win,
			LevelState.Lost => FeedbackEvent.Lose,
			_ => FeedbackEvent.Paint
		});
		handleChange();
	}

	public void undo()
	{
		game.Undo();
		strokes.RemoveAt(strokes.Count - 1);
		Feedback.Play(FeedbackEvent.Undo);
		handleChange();
	}

	public static void Play(int index)
	{
		levelIndex = index;
		SceneManager.LoadScene(LEVEL_SCENE);
	}

	public void restart()
	{
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	public void showLevels()
	{
		SceneManager.LoadScene(LEVEL_SELECT_SCENE);
	}

	public void next()
	{
		++levelIndex;
		restart();
	}

	private void handleChange()
	{
		// A won level can not be undone, so this happens once.
		if (game.State == LevelState.Won)
		{
			SavedProgress.CompleteLevel(levelName, strokes.Count);
		}

		updateLabels();
		changed?.Invoke();
	}

	private void updateLabels()
	{
		cellsLabel.text = game.CorrectCells + "/" + game.TotalCells;
		// How many strokes are left before a star is lost. StrokeTrack shows the rest.
		int movesLeft = game.MovesLeftForStars;
		movesLabel.text = movesLeft == 1 ? "1 stroke left" : $"{movesLeft} strokes left";
	}
}
