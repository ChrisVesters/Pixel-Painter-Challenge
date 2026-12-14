using UnityEngine;
using UnityEngine.UI;

using TMPro;

// The buttons above the grid, and the panel that is shown when the level is over.
public class LevelScreen : MonoBehaviour
{
	public RenderGrid grid;

	public Button undoButton;
	public Button restartButton;

	// Covers the whole screen, so that nothing behind it can be pressed.
	public GameObject endPanel;
	public TextMeshProUGUI endLabel;
	public Button endUndoButton;
	public Button endRestartButton;
	public Button endNextButton;

	void Start()
	{
		undoButton.onClick.AddListener(grid.Undo);
		restartButton.onClick.AddListener(LevelManager.Instance.restart);
		endUndoButton.onClick.AddListener(grid.Undo);
		endRestartButton.onClick.AddListener(LevelManager.Instance.restart);
		endNextButton.onClick.AddListener(LevelManager.Instance.next);

		LevelManager.Instance.changed += ShowState;
		ShowState();
	}

	void Update()
	{
		undoButton.interactable = grid.CanUndo;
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
		endLabel.text = won ? "Picture complete!" : "Out of moves";
		endUndoButton.gameObject.SetActive(!won);
		endNextButton.gameObject.SetActive(won && LevelManager.Instance.hasNext);

		// The paint buttons are created later, so they would be drawn on top.
		endPanel.transform.SetAsLastSibling();
	}
}
