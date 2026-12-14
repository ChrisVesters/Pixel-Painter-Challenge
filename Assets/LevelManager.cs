using System;

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelManager : MonoBehaviour
{
	private static readonly RectInt BOUNDS = new(-6, -6, 12, 12);

	public static LevelManager Instance { get; private set; }

	public TextAsset levelFile;

	public TextMeshProUGUI cellsLabel;
	public TextMeshProUGUI movesLabel;

	private LevelData levelData;

	public LevelGame game { get; private set; }
	public Color currentColor { get; set; }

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

		levelData = JsonUtility.FromJson<LevelData>(levelFile.text);
		game = new LevelGame(levelData, BOUNDS);
		currentColor = levelData.colors[0];

		updateLabels();
	}

	public Color[] getPaintColors() {
		return levelData.colors;
	}

	public void paint(Outline outline)
	{
		game.Paint(outline.GetShape(), currentColor);
		handleChange();
	}

	public void undo()
	{
		game.Undo();
		handleChange();
	}

	public void restart()
	{
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	private void handleChange()
	{
		updateLabels();
		changed?.Invoke();
	}

	private void updateLabels()
	{
		cellsLabel.text = game.CorrectCells + "/" + game.TotalCells;
		movesLabel.text = game.MovesLeft.ToString();
	}
}
