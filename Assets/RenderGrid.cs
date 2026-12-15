using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

// Draws the grid, and turns taps and drags on it into an outline.
//
// Every tap adds a corner. Dragging shows the line to the next corner, which is
// added when the pointer is released. Starting a new outline by dragging adds
// both ends of the line.
public class RenderGrid : MonoBehaviour
{
	private const int Z_LAYER_FILL = 0;
	private const int Z_LAYER_HIGHLIGHT = 1;
	private const int Z_LAYER_BORDER = 2;
	private const int Z_LAYER_SYMBOL = 3;
	private const int Z_LAYER_MARKER = 4;
	private const int Z_LAYER_HINT = 5;

	public static readonly Color HINT_COLOR = new(1f, 0.78f, 0.2f, 1f);

	// How often the hint pulses per second.
	public const float HINT_PULSE_SPEED = 1.5f;

	// How far outside the grid still counts as the nearest cell, in cells.
	private const float EDGE_TOLERANCE = 0.5f;

	private Tilemap tilemap;
	private LevelGame game;
	private Outline outline;

	private Tile fill;
	private Tile startMarker;
	private Tile cornerMarker;
	private Tile lineMarker;
	private Tile blockedMarker;

	private bool showSymbols;

	// Where the pointer was pressed. Null if it is not pressed.
	private Vector2Int? pressedCell = null;
	private bool startedOutline;

	// What was drawn last, to only draw the outline again when it changes.
	private Vector2Int? drawnPointer = null;
	private Color drawnColor;
	private bool outlineChanged = false;
	private readonly List<Vector2Int> drawnCells = new();

	public bool CanUndo => !outline.IsEmpty || game.CanUndo;

	// The corners of the outline in progress.
	public IReadOnlyList<Vector2Int> Corners => outline.Corners;

	// The cell that the tutorial points at.
	private Vector2Int? hintCell = null;

	// Until when the fill and reveal animations run.
	private float busyUntil;

	// A cell of the last stroke that still has to pop in.
	private class CellAnimation
	{
		public Vector2Int Cell;
		public float Start;
		public bool Started;
	}

	private readonly List<CellAnimation> cellAnimations = new();

	// The cells of the stroke that is being painted, to animate them.
	private HashSet<Vector2Int> paintedShape = null;

	// When the borders started to fade, once the picture is complete.
	private float? revealStart = null;

	// Why the line that was last drawn is not allowed.
	public LineProblem Problem { get; private set; } = LineProblem.None;

	void Awake()
	{
		tilemap = GetComponent<Tilemap>();
		fill = Resources.Load<Tile>("Fill");
		startMarker = Resources.Load<Tile>("Markers/Start");
		cornerMarker = Resources.Load<Tile>("Markers/Corner");
		lineMarker = Resources.Load<Tile>("Markers/Line");
		blockedMarker = Resources.Load<Tile>("Markers/Blocked");
	}

	void Start()
	{
		game = LevelManager.Instance.game;
		outline = new Outline(game.Bounds);

		Tile border = Resources.Load<Tile>("Border");
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			SetTile(cell, Z_LAYER_BORDER, border, game.GetTargetColor(cell));
			SetTile(cell, Z_LAYER_FILL, fill, game.GetColor(cell));
		}
		DrawSymbols();

		LevelManager.Instance.changed += DrawColors;
	}

	// Scales the grid to fit in the area, and centers it.
	public void Place(Rect area)
	{
		Vector2 size = LevelManager.Instance.game.Bounds.size;
		float cellSize = Mathf.Min(area.width / size.x, area.height / size.y);

		Transform gridTransform = tilemap.layoutGrid.transform;
		gridTransform.localScale = new Vector3(cellSize, cellSize, 1);
		gridTransform.position = area.center - size * cellSize / 2;
	}

	// Shows the color that each incorrect cell needs as a symbol.
	public void ShowSymbols(bool show)
	{
		showSymbols = show;
		if (game != null)
		{
			DrawSymbols();
		}
	}

	// Points at a cell, or at nothing.
	public void ShowHint(Vector2Int? cell)
	{
		if (cell == hintCell)
		{
			return;
		}
		if (hintCell.HasValue)
		{
			tilemap.SetTile(new Vector3Int(hintCell.Value.x, hintCell.Value.y, Z_LAYER_HINT), null);
		}
		hintCell = cell;
		if (cell.HasValue)
		{
			SetTile(cell.Value, Z_LAYER_HINT, fill, HINT_COLOR);
		}
	}

	// Discards the outline in progress, or undoes the last stroke if there is none.
	public void Undo()
	{
		Problem = LineProblem.None;
		if (!outline.IsEmpty)
		{
			CancelOutline();
		}
		else if (game.CanUndo)
		{
			LevelManager.Instance.undo();
		}
	}

	void Update()
	{
		AnimateCells();
		AnimateReveal();

		if (hintCell.HasValue)
		{
			float pulse = (Mathf.Sin(Time.time * HINT_PULSE_SPEED * 2 * Mathf.PI) + 1) / 2;
			Color color = HINT_COLOR;
			color.a = Mathf.Lerp(0.2f, 0.7f, pulse);
			tilemap.SetColor(new Vector3Int(hintCell.Value.x, hintCell.Value.y, Z_LAYER_HINT), color);
		}

		// The mouse, pen or touchscreen that was used last.
		Pointer pointer = Pointer.current;
		if (game.State != LevelState.Playing || pointer == null)
		{
			pressedCell = null;
			DrawOutline(null);
			return;
		}

		Vector2 pointerPosition = pointer.position.ReadValue();
		Vector2Int cell = GetCell(pointerPosition);

		// A quick tap can be pressed and released in the same frame.
		if (pointer.press.wasReleasedThisFrame && pressedCell.HasValue)
		{
			Release(cell);
		}
		if (pointer.press.wasPressedThisFrame && game.State == LevelState.Playing && !IsOverUI(pointerPosition))
		{
			Press(cell);
		}
		if (pointer.press.wasReleasedThisFrame && pressedCell.HasValue && !pointer.press.isPressed)
		{
			Release(cell);
		}

		if (pressedCell.HasValue)
		{
			Problem = FindProblem(cell);
		}

		// A finger that is not on the screen does not point at anything.
		bool isPointing = pressedCell.HasValue || pointer is not Touchscreen;
		DrawOutline(isPointing ? cell : null);
	}

	private void Press(Vector2Int cell)
	{
		pressedCell = cell;
		startedOutline = outline.IsEmpty && outline.CanAdd(cell);
		if (startedOutline)
		{
			outline.Add(cell);
			outlineChanged = true;
			Feedback.Play(FeedbackEvent.Corner);
		}
	}

	private void Release(Vector2Int cell)
	{
		bool isTap = cell == pressedCell;
		pressedCell = null;
		Problem = FindProblem(cell);

		// Even if no corner is added, the marker of a blocked line has to go.
		outlineChanged = true;

		if (!game.Bounds.Contains(cell))
		{
			// Only cancel on purpose, and not when a drag ends outside the grid.
			if (isTap)
			{
				CancelOutline();
			}
		}
		else if (!outline.IsEmpty && outline.Last == cell)
		{
			if (isTap && !startedOutline)
			{
				outline.RemoveLast();
				Feedback.Play(FeedbackEvent.Corner);
			}
		}
		else if (outline.IsClosedBy(cell))
		{
			paintedShape = outline.GetShape();
			LevelManager.Instance.paint(outline);
			CancelOutline();
		}
		else if (outline.CanAdd(cell))
		{
			outline.Add(cell);
			Feedback.Play(FeedbackEvent.Corner);
		}
		else if (Problem != LineProblem.None)
		{
			Feedback.Play(FeedbackEvent.Blocked);
		}
	}

	private LineProblem FindProblem(Vector2Int cell)
	{
		// No line is being drawn in these cases.
		if (outline.IsEmpty || cell == outline.Last || !game.Bounds.Contains(cell))
		{
			return LineProblem.None;
		}

		return outline.GetProblem(cell);
	}

	// Just outside the grid counts as the nearest cell, because it is easy to
	// miss the cells along the edge with a finger.
	private Vector2Int GetCell(Vector2 screenPosition)
	{
		Vector2 position = tilemap.WorldToLocal(Camera.main.ScreenToWorldPoint(screenPosition));
		Vector2Int cell = Vector2Int.FloorToInt(position);

		Vector2 size = game.Bounds.size;
		if (position.x >= -EDGE_TOLERANCE && position.x < size.x + EDGE_TOLERANCE
			&& position.y >= -EDGE_TOLERANCE && position.y < size.y + EDGE_TOLERANCE)
		{
			cell.Clamp(game.Bounds.min, game.Bounds.max - Vector2Int.one);
		}

		return cell;
	}

	// Raycasts instead of using IsPointerOverGameObject, as that is not reliable
	// for touches.
	private bool IsOverUI(Vector2 screenPosition)
	{
		PointerEventData eventData = new(EventSystem.current) { position = screenPosition };
		List<RaycastResult> results = new();
		EventSystem.current.RaycastAll(eventData, results);
		return results.Count > 0;
	}

	private void CancelOutline()
	{
		outline.Clear();
		outlineChanged = true;
	}

	// Draws the outline in progress, with the line that would be added by
	// releasing the pointer.
	private void DrawOutline(Vector2Int? pointer)
	{
		Color color = LevelManager.Instance.currentColor;
		if (!outlineChanged && pointer == drawnPointer && color == drawnColor)
		{
			return;
		}
		outlineChanged = false;
		drawnPointer = pointer;
		drawnColor = color;

		foreach (Vector2Int cell in drawnCells)
		{
			tilemap.SetTile(new Vector3Int(cell.x, cell.y, Z_LAYER_HIGHLIGHT), null);
			tilemap.SetTile(new Vector3Int(cell.x, cell.y, Z_LAYER_MARKER), null);
			DrawSymbol(cell);
		}
		drawnCells.Clear();

		if (outline.IsEmpty)
		{
			return;
		}

		for (int index = 1; index < outline.Corners.Count; ++index)
		{
			DrawLine(outline.Corners[index - 1], outline.Corners[index]);
		}
		if (pointer.HasValue && outline.CanAdd(pointer.Value))
		{
			DrawLine(outline.Last, pointer.Value);
		}

		foreach (Vector2Int corner in outline.Corners)
		{
			DrawOutlineCell(corner, cornerMarker);
		}
		DrawOutlineCell(outline.First, startMarker);

		if (pressedCell.HasValue && pointer.HasValue && Problem != LineProblem.None)
		{
			DrawMarker(pointer.Value, blockedMarker);
		}
	}

	private void DrawLine(Vector2Int start, Vector2Int end)
	{
		foreach (Vector2Int cell in Outline.GetLine(start, end))
		{
			DrawOutlineCell(cell, lineMarker);
		}
	}

	private void DrawOutlineCell(Vector2Int cell, Tile marker)
	{
		SetTile(cell, Z_LAYER_HIGHLIGHT, fill, new Color(drawnColor.r, drawnColor.g, drawnColor.b, 0.5f));
		DrawMarker(cell, marker);
	}

	private void DrawMarker(Vector2Int cell, Tile marker)
	{
		drawnCells.Add(cell);
		SetTile(cell, Z_LAYER_MARKER, marker, Color.white);
		// The marker is hard to see on top of a symbol.
		tilemap.SetTile(new Vector3Int(cell.x, cell.y, Z_LAYER_SYMBOL), null);
	}

	// After a stroke the cells pop in, spreading from the middle of the shape.
	// After an undo they change at once.
	private void DrawColors()
	{
		FinishCellAnimations();
		busyUntil = Time.time;

		if (paintedShape != null && GameSettings.Animations)
		{
			Dictionary<Vector2Int, float> delays = AnimationTiming.GetFillDelays(paintedShape);
			foreach (KeyValuePair<Vector2Int, float> delay in delays)
			{
				cellAnimations.Add(new CellAnimation { Cell = delay.Key, Start = Time.time + delay.Value });
			}
			busyUntil += AnimationTiming.GetFillDuration(delays);
		}
		paintedShape = null;

		HashSet<Vector2Int> animated = new();
		foreach (CellAnimation animation in cellAnimations)
		{
			animated.Add(animation.Cell);
		}
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			if (!animated.Contains(cell))
			{
				tilemap.SetColor(new Vector3Int(cell.x, cell.y, Z_LAYER_FILL), game.GetColor(cell));
				DrawSymbol(cell);
			}
		}
		// Hides the symbols below the outline again.
		outlineChanged = true;

		if (game.State == LevelState.Won)
		{
			StartReveal();
		}
	}

	private void AnimateCells()
	{
		for (int index = cellAnimations.Count - 1; index >= 0; --index)
		{
			CellAnimation animation = cellAnimations[index];
			float progress = (Time.time - animation.Start) / AnimationTiming.CELL_DURATION;
			if (progress < 0)
			{
				continue;
			}

			Vector3Int position = new(animation.Cell.x, animation.Cell.y, Z_LAYER_FILL);
			if (!animation.Started)
			{
				animation.Started = true;
				tilemap.SetColor(position, game.GetColor(animation.Cell));
				DrawSymbol(animation.Cell);
			}

			if (progress >= 1)
			{
				tilemap.SetTransformMatrix(position, Matrix4x4.identity);
				cellAnimations.RemoveAt(index);
			}
			else
			{
				tilemap.SetTransformMatrix(position, Matrix4x4.Scale(Vector3.one * AnimationTiming.GetPopScale(progress)));
			}
		}
	}

	private void FinishCellAnimations()
	{
		foreach (CellAnimation animation in cellAnimations)
		{
			Vector3Int position = new(animation.Cell.x, animation.Cell.y, Z_LAYER_FILL);
			tilemap.SetTransformMatrix(position, Matrix4x4.identity);
			tilemap.SetColor(position, game.GetColor(animation.Cell));
		}
		cellAnimations.Clear();
	}

	// Once the picture is complete, the borders fade away to show it, in a
	// sweep that starts when the last stroke has filled.
	private void StartReveal()
	{
		revealStart = busyUntil;
		if (GameSettings.Animations)
		{
			busyUntil += AnimationTiming.RevealDuration;
		}
		else
		{
			revealStart -= AnimationTiming.RevealDuration;
		}
		AnimateReveal();
	}

	private void AnimateReveal()
	{
		if (!revealStart.HasValue)
		{
			return;
		}

		float elapsed = Time.time - revealStart.Value;
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			float progress = (elapsed - AnimationTiming.GetRevealDelay(cell, game.Bounds)) / AnimationTiming.FADE_DURATION;
			Color color = game.GetTargetColor(cell);
			color.a = 1 - Mathf.Clamp01(progress);
			tilemap.SetColor(new Vector3Int(cell.x, cell.y, Z_LAYER_BORDER), color);
		}

		if (elapsed >= AnimationTiming.RevealDuration)
		{
			revealStart = null;
		}
	}

	private void DrawSymbols()
	{
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			DrawSymbol(cell);
		}
		// Hides the symbols below the outline again.
		outlineChanged = true;
	}

	private void DrawSymbol(Vector2Int cell)
	{
		Color color = game.GetColor(cell);
		Color target = game.GetTargetColor(cell);
		if (showSymbols && color != target)
		{
			SetTile(cell, Z_LAYER_SYMBOL, Symbols.GetTile(target), Symbols.GetContrast(color));
		}
		else
		{
			tilemap.SetTile(new Vector3Int(cell.x, cell.y, Z_LAYER_SYMBOL), null);
		}
	}

	private void SetTile(Vector2Int cell, int layer, Tile tile, Color color)
	{
		Vector3Int position = new(cell.x, cell.y, layer);
		tilemap.SetTile(position, tile);
		// The color can not be changed without this.
		tilemap.SetTileFlags(position, TileFlags.None);
		tilemap.SetColor(position, color);
	}
}
