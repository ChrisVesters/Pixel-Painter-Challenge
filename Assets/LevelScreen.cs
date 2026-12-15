using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

// The buttons and messages around the grid, and the panel that is shown when the level is over.
public class LevelScreen : MonoBehaviour
{
	private const string SYMBOLS_KEY = "ShowSymbols";

	public RenderGrid grid;
	public CanvasSetup paintButtons;

	public TextMeshProUGUI messageLabel;
	public Button symbolsButton;
	public TextMeshProUGUI symbolsLabel;

	public Button undoButton;
	public Button restartButton;
	public Button levelsButton;

	// Covers the whole screen, so that nothing behind it can be pressed.
	public GameObject endPanel;
	public TextMeshProUGUI endLabel;
	public StarRow endStars;
	public Button endUndoButton;
	public Button endRestartButton;
	public Button endNextButton;
	public Button endLevelsButton;

	void Start()
	{
		undoButton.onClick.AddListener(grid.Undo);
		restartButton.onClick.AddListener(LevelManager.Instance.restart);
		endUndoButton.onClick.AddListener(grid.Undo);
		endRestartButton.onClick.AddListener(LevelManager.Instance.restart);
		endNextButton.onClick.AddListener(LevelManager.Instance.next);
		levelsButton.onClick.AddListener(LevelManager.Instance.showLevels);
		endLevelsButton.onClick.AddListener(LevelManager.Instance.showLevels);

		symbolsButton.onClick.AddListener(ToggleSymbols);
		ShowSymbols();

		LevelManager.Instance.changed += ShowState;
		ShowState();
	}

	void Update()
	{
		undoButton.interactable = grid.CanUndo;
		messageLabel.text = GetMessage(grid.Problem);

		// The back button on Android.
		if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
		{
			LevelManager.Instance.showLevels();
		}
	}

	private static string GetMessage(LineProblem problem)
	{
		return problem switch
		{
			LineProblem.WrongAngle => "Only straight lines and exact diagonals",
			LineProblem.Crossing => "Lines can't cross or touch each other",
			LineProblem.TooFewCorners => "A shape needs at least 3 corners",
			_ => ""
		};
	}

	private void ToggleSymbols()
	{
		PlayerPrefs.SetInt(SYMBOLS_KEY, PlayerPrefs.GetInt(SYMBOLS_KEY) == 0 ? 1 : 0);
		PlayerPrefs.Save();
		ShowSymbols();
	}

	private void ShowSymbols()
	{
		bool show = PlayerPrefs.GetInt(SYMBOLS_KEY) != 0;
		symbolsLabel.text = show ? "Symbols: on" : "Symbols: off";
		grid.ShowSymbols(show);
		paintButtons.ShowSymbols(show);
	}

	private void ShowState()
	{
		LevelState state = LevelManager.Instance.game.State;
		bool playing = state == LevelState.Playing;
		undoButton.gameObject.SetActive(playing);
		restartButton.gameObject.SetActive(playing);
		endPanel.SetActive(!playing);

		if (playing)
		{
			return;
		}

		bool won = state == LevelState.Won;
		LevelGame game = LevelManager.Instance.game;
		endStars.gameObject.SetActive(won);
		endStars.Show(game.Stars);
		endLabel.text = !won ? "Out of strokes"
			: game.Stars == LevelData.MAX_STARS ? "Perfect!"
			: $"3 stars takes {game.StarLimits[0]} strokes";
		endUndoButton.gameObject.SetActive(!won);
		endNextButton.gameObject.SetActive(won && LevelManager.Instance.hasNext);

		// The paint buttons are created later, so they would be drawn on top.
		endPanel.transform.SetAsLastSibling();
	}
}
