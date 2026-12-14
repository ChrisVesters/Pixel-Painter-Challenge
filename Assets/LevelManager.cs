using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using TMPro;

public enum LevelState
{
	Playing,
	Won,
	Lost
}

public class LevelManager : MonoBehaviour
{
	public static LevelManager Instance { get; private set; }

	public TextAsset levelFile;

	public TextMeshProUGUI cellsLabel;
	public TextMeshProUGUI movesLabel;

	private LevelData levelData;

	public int gridSizeX { get; private set; } = 6;
	public int gridSizeY { get; private set; } = 6;

	private Color[,] levelColors;
	public Color currentColor { get; set; } = Color.white;

	public LevelState state { get; private set; } = LevelState.Playing;
	public event Action<LevelState> stateChanged;

	private int correctCells = 0;
	private int movesLeft;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}
		Instance = this;

		levelData = JsonUtility.FromJson<LevelData>(levelFile.text);

		levelColors = new Color[2 * gridSizeY, 2 * gridSizeX];
		for (int y = -gridSizeY; y < gridSizeY; ++y)
		{
			int yIndex = y + gridSizeY;
			for (int x = -gridSizeX; x < gridSizeX; ++x)
			{
				int xIndex = x + gridSizeX;
				int offset = (yIndex * 2 * gridSizeX) + xIndex;
				levelColors[yIndex, xIndex] = levelData.colors[levelData.grid[offset]];
			}
		}

		currentColor = levelData.colors[0];
		movesLeft = levelData.moves;

		updateCellsLabel();
		updateMovesLabel();
	}

	public Color getCellColor(Vector2Int cell)
	{
		int y = cell.y + gridSizeY;
		int x = cell.x + gridSizeX;
		return levelColors[y, x];
	}

	public Color[] getPaintColors() {
		return levelData.colors;
	}

	public void increaseCorrectCells()
	{
		++correctCells;
		updateCellsLabel();
	}

	public void decreaseCorrectCells()
	{
		--correctCells;
		updateCellsLabel();
	}

	// Must be called after the whole shape is filled, as the number of correct
	// cells changes cell by cell while filling.
	public void finishStroke()
	{
		--movesLeft;
		updateMovesLabel();

		// Check for a win first: the last move can still complete the picture.
		if (correctCells == totalCells)
		{
			setState(LevelState.Won);
		}
		else if (movesLeft <= 0)
		{
			setState(LevelState.Lost);
		}
	}

	// Undoing is free: the move is given back.
	public void undoStroke()
	{
		++movesLeft;
		updateMovesLabel();
		setState(LevelState.Playing);
	}

	public void restart()
	{
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	private void setState(LevelState newState)
	{
		if (state == newState)
		{
			return;
		}

		state = newState;
		stateChanged?.Invoke(state);
	}

	private int totalCells => (2 * gridSizeX) * (2 * gridSizeY);

	private void updateCellsLabel()
	{
		cellsLabel.text = correctCells + "/" + totalCells;
	}

	private void updateMovesLabel()
	{
		movesLabel.text = movesLeft.ToString();
	}
}