using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

using static LevelManager;

public class RenderGrid : MonoBehaviour
{
	private const int Z_LAYER_BORDER = 2;
	private const int Z_LAYER_FILL = 0;
	private const int Z_LAYER_HIGHLIGHT = 1;

	private Tilemap tilemap;

	private readonly List<Vector2Int> points = new();
	private Vector2Int? hoverPosition = null;
	private Color highlightColor;

	// The cells in the last stroke, with the color they had before.
	// Null if there is nothing to undo: only the last stroke can be undone.
	private Dictionary<Vector2Int, Color> lastStroke = null;

	public bool CanUndo => points.Count > 0 || lastStroke != null;

	private Tile fill;
	private Tile fillCorner;

	void Start()
	{
		tilemap = GetComponent<Tilemap>();
		fill = Resources.Load<Tile>("Fill");
		fillCorner = Resources.Load<Tile>("Fill Corner");

		Tile border = Resources.Load<Tile>("Border");

		LevelManager levelManager = LevelManager.Instance;
		for (int y = -levelManager.gridSizeY; y < levelManager.gridSizeY; ++y)
		{
			for (int x = -levelManager.gridSizeX; x < levelManager.gridSizeX; ++x)
			{
				Vector2Int cellPos = new(x, y);

				Vector3Int borderPos = new Vector3Int(x, y, Z_LAYER_BORDER);
				tilemap.SetTile(borderPos, border);
				tilemap.SetTileFlags(borderPos, TileFlags.None);
				tilemap.SetColor(borderPos, levelManager.getCellColor(cellPos));

				Vector3Int pos = new Vector3Int(x, y, Z_LAYER_FILL);
				tilemap.SetTile(pos, fill);
				tilemap.SetTileFlags(pos, TileFlags.None);

				// Cells that already look right do not need to be painted.
				if (tilemap.GetColor(pos) == levelManager.getCellColor(cellPos))
				{
					levelManager.increaseCorrectCells();
				}
			}
		}
	}

	// Discards the outline in progress, or undoes the last stroke if there is none.
	public void Undo()
	{
		if (points.Count > 0)
		{
			CancelOutline();
			return;
		}

		if (lastStroke == null)
		{
			return;
		}

		foreach (KeyValuePair<Vector2Int, Color> cell in lastStroke)
		{
			SetCellColor(cell.Key, cell.Value);
		}
		lastStroke = null;
		LevelManager.Instance.undoStroke();
	}

	void Update()
	{
		if (LevelManager.Instance.state != LevelState.Playing)
		{
			return;
		}

		// The mouse, pen or touchscreen that was used last.
		Pointer pointer = Pointer.current;
		if (pointer == null)
		{
			return;
		}

		Vector2 pointerPos = pointer.position.ReadValue();
		Vector3 worldPos = Camera.main.ScreenToWorldPoint(pointerPos);
		Vector2Int cellPos = (Vector2Int)tilemap.WorldToCell(worldPos);

		if (highlightColor != LevelManager.Instance.currentColor)
		{
			RecolorHighlight();
		}

		if (pointer.press.wasReleasedThisFrame && !IsOverUI(pointerPos))
		{
			hoverPosition = null;

			if (!IsValidTilePosition(cellPos))
			{
				CancelOutline();
				return;
			}

			if (points.Count == 0)
			{
				HighlightCorner(cellPos);
				points.Add(cellPos);
				return;
			}

			if (points[points.Count - 1] == cellPos)
			{
				ClearHighlight(cellPos);
				if (points.Count > 1)
				{
					ClearHighlight(points[points.Count - 2], cellPos);
				}
				points.Remove(cellPos);
				return;
			}

			if (IsValidPoint(cellPos))
			{
				if (points[0] == cellPos)
				{
					lastStroke = new Dictionary<Vector2Int, Color>();
					FillShape();
					CancelOutline();
					LevelManager.Instance.finishStroke();

					if (LevelManager.Instance.state != LevelState.Playing)
					{
						return;
					}
				}
				else
				{
					HighlightCorner(cellPos);
					points.Add(cellPos);
				}
			}
		}

		if (points.Count == 0)
		{
			return;
		}

		if (hoverPosition.HasValue && IsValidPoint(hoverPosition.Value))
		{
			ClearHighlight(points[points.Count - 1], hoverPosition.Value);
		}

		if (IsValidPoint(cellPos))
		{
			Highlight(points[points.Count - 1], cellPos);
		}

		hoverPosition = cellPos;
	}

	// Raycasts instead of using IsPointerOverGameObject, as that is not reliable
	// when a touch ends.
	private bool IsOverUI(Vector2 screenPosition)
	{
		PointerEventData eventData = new(EventSystem.current) { position = screenPosition };
		List<RaycastResult> results = new();
		EventSystem.current.RaycastAll(eventData, results);
		return results.Count > 0;
	}

	private bool IsValidTilePosition(Vector2Int position)
	{
		return tilemap.GetTile((Vector3Int)position) != null;
	}

	private bool IsValidPoint(Vector2Int end)
	{
		if (!IsValidTilePosition(end))
		{
			return false;
		}

		if (points.Count == 0)
		{
			return true;
		}

		Vector2Int start = points[points.Count - 1];
		return IsValidLine(start, end) && !CrossesOtherLines(start, end);
	}

	private bool IsValidLine(Vector2Int start, Vector2Int end)
	{
		int deltaX = start.x - end.x;
		int deltaY = start.y - end.y;

		if (deltaX == 0 && deltaY == 0)
		{
			return false;
		}

		return deltaX == 0 || deltaY == 0
			|| Math.Abs(deltaX) == Math.Abs(deltaY);
	}

	// To find orientation of ordered triplet (s(tart), m(iddle), e(nd)).
	// The function returns following values
	// 0 --> p, q and r are collinear
	// 1 --> Clockwise
	// -1 --> Counterclockwise
	private int Orientation(Vector2Int s, Vector2Int m, Vector2Int e)
	{
		return Math.Sign((m.y - s.y) * (e.x - m.x) - (m.x - s.x) * (e.y - m.y));
	}

	// Check if point lies on the segment se.
	// Note: This method only works if the points are collinear.
	private bool OnSegment(Vector2Int s, Vector2Int e, Vector2Int point)
	{
		bool overlapX = point.x <= Math.Max(s.x, e.x) && point.x >= Math.Min(s.x, e.x);
		bool overlapY = point.y <= Math.Max(s.y, e.y) && point.y >= Math.Min(s.y, e.y);

		return overlapX && overlapY;
	}

	private bool CrossesOtherLines(Vector2Int start, Vector2Int end)
	{
		// Well, no, not if there is no other segment yet.
		int startIndex = 0;
		if ((points.Count > 2) && (end == points[0]))
		{
			startIndex = 1;
		}

		for (int index = startIndex; index < points.Count - 1; index++)
		{
			Vector2Int lineStart = points[index];
			Vector2Int lineEnd = points[index + 1];

			int o1 = Orientation(start, end, lineStart);
			int o2 = Orientation(start, end, lineEnd);
			int o3 = Orientation(lineStart, lineEnd, start);
			int o4 = Orientation(lineStart, lineEnd, end);

			if (start == lineEnd)
			{
				// Check if segment goes back on previous segment.
				// If o1 is not 0, then the segements are not on the same line.
				if (o1 != 0)
				{
					return false;
				}

				// Check direction of segments.
				int xDirection = Math.Sign(end.x - start.x);
				int yDirection = Math.Sign(end.y - start.y);

				int lineXDirection = Math.Sign(lineEnd.x - lineStart.x);
				int lineYDirection = Math.Sign(lineEnd.y - lineStart.y);

				return (xDirection != lineXDirection) || (yDirection != lineYDirection);
			}

			if (o1 != o2 && o3 != o4)
			{
				return true;
			}

			// Existing segment and new segment are on the same line.
			// Check for overlaps.
			if (o1 == 0 && OnSegment(start, end, lineStart))
			{
				return true;
			}

			if (o2 == 0 && OnSegment(start, end, lineEnd))
			{
				return true;
			}

			if (o3 == 0 && OnSegment(lineStart, lineEnd, start))
			{
				return true;
			}

			if (o4 == 0 && OnSegment(lineStart, lineEnd, end))
			{
				return true;
			}
		}

		return false;
	}

	// Does not include the start point, but does include the end point.
	private Vector2Int[] GetLinePositions(Vector2Int start, Vector2Int end)
	{
		int deltaX = end.x - start.x;
		int deltaY = end.y - start.y;

		if (deltaX == 0 && deltaY == 0)
		{
			return new Vector2Int[0] { };
		}

		int steps = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
		int stepX = deltaX / steps;
		int stepY = deltaY / steps;

		Vector2Int[] positions = new Vector2Int[steps];
		for (int step = 1; step <= steps; ++step)
		{
			Vector2Int position = new(start.x + step * stepX, start.y + step * stepY);
			positions[step - 1] = position;
		}

		return positions;
	}

	private void HighlightCorner(Vector2Int cell)
	{
		Highlight(cell, fillCorner);
	}

	private void Highlight(Vector2Int cell, Tile tile) {
		Color currentColor = LevelManager.Instance.currentColor;
		Color color = new(currentColor.r, currentColor.g, currentColor.b, 0.5f);
		Vector3Int highlightPos = new(cell.x, cell.y, Z_LAYER_HIGHLIGHT);

		tilemap.SetTile(highlightPos, tile);
		tilemap.SetTileFlags(highlightPos, TileFlags.None);
		tilemap.SetColor(highlightPos, color);
	}

	private void Highlight(Vector2Int start, Vector2Int end)
	{
		Vector2Int[] positions = GetLinePositions(start, end);

		int endIndex = positions.Length;
		if (end == points[0]) {
			endIndex -= 1;
		}

		for (int i = 0; i < endIndex; ++i)
		{
			Highlight(positions[i], fill);
		}
	}

	// Keeps an outline in progress in sync with the selected color.
	private void RecolorHighlight()
	{
		highlightColor = LevelManager.Instance.currentColor;
		Color color = new(highlightColor.r, highlightColor.g, highlightColor.b, 0.5f);

		LevelManager levelManager = LevelManager.Instance;
		for (int y = -levelManager.gridSizeY; y < levelManager.gridSizeY; ++y)
		{
			for (int x = -levelManager.gridSizeX; x < levelManager.gridSizeX; ++x)
			{
				if (IsHighlighted(new Vector2Int(x, y)))
				{
					tilemap.SetColor(new Vector3Int(x, y, Z_LAYER_HIGHLIGHT), color);
				}
			}
		}
	}

	private bool IsHighlighted(Vector2Int cell)
	{
		Vector3Int position = new(cell.x, cell.y, Z_LAYER_HIGHLIGHT);
		return tilemap.HasTile(position);
	}

	private void CancelOutline()
	{
		ClearAllHighlight();
		if (points.Count > 0 && hoverPosition.HasValue && IsValidPoint(hoverPosition.Value))
		{
			ClearHighlight(points[points.Count - 1], hoverPosition.Value);
		}

		points.Clear();
		hoverPosition = null;
	}

	private void ClearAllHighlight()
	{
		if (points.Count == 0)
		{
			return;
		}

		ClearHighlight(points[0]);
		for (int index = 0; index < points.Count; index++)
		{
			Vector2Int start = points[index];
			Vector2Int end = points[(index + 1) % points.Count];
			ClearHighlight(start, end);
		}
	}

	private void ClearHighlight(Vector2Int cell)
	{
		Vector3Int highlightPos = new(cell.x, cell.y, Z_LAYER_HIGHLIGHT);
		tilemap.SetTile(highlightPos, null);
	}

	private void ClearHighlight(Vector2Int start, Vector2Int end)
	{
		Vector2Int[] positions = GetLinePositions(start, end);
		for (int i = 0; i < positions.Length; ++i)
		{
			// Don't clear the starting point.
			if (positions[i] == points[0])
			{
				continue;
			}

			ClearHighlight(positions[i]);
		}
	}

	private void FillShape()
	{
		LevelManager levelManager = LevelManager.Instance;
		for (int y = -levelManager.gridSizeY; y < levelManager.gridSizeY; ++y)
		{
			bool inShape = false;
			for (int x = -levelManager.gridSizeX; x < levelManager.gridSizeX; ++x)
			{
				Vector2Int pos = new(x, y);
				bool highlighted = IsHighlighted(pos);
				if (highlighted)
				{
					int index = points.IndexOf(new Vector2Int(x, y));
					if (index != -1)
					{
						int nextX = x;

						int prevIndex = index;
						int prevYDirection;
						do
						{
							prevIndex = (prevIndex == 0) ? points.Count - 1 : prevIndex - 1;
							prevYDirection = y - points[prevIndex].y;

							if (prevYDirection == 0)
							{
								nextX = Math.Max(nextX, points[prevIndex].x);
							}
						} while (prevYDirection == 0);

						int nextIndex = index;
						int nextYDirection;
						do
						{
							nextIndex = (nextIndex == points.Count - 1) ? 0 : nextIndex + 1;
							nextYDirection = points[nextIndex].y - y;

							if (nextYDirection == 0)
							{
								nextX = Math.Max(nextX, points[nextIndex].x);
							}
						} while (nextYDirection == 0);

						if (nextX != x)
						{
							Fill(pos);
							Fill(pos, new Vector2Int(nextX, y));

							x = nextX;
						}

						// If monoticity does not change, we are no longer in the shape.
						if (prevYDirection * nextYDirection > 0)
						{
							inShape = !inShape;
						}
					}
					else
					{
						inShape = !inShape;
					}
				} 

				if (highlighted || inShape)
				{
					Fill(pos);
				}
			}
		}
	}

	private void Fill(Vector2Int cell)
	{
		Color previousColor = tilemap.GetColor(new Vector3Int(cell.x, cell.y, Z_LAYER_FILL));

		// A cell can be filled more than once in a stroke, keep the original color.
		lastStroke.TryAdd(cell, previousColor);
		SetCellColor(cell, LevelManager.Instance.currentColor);
	}

	// Changes the color of a cell and keeps the number of correct cells up to date.
	private void SetCellColor(Vector2Int cell, Color color)
	{
		LevelManager levelManager = LevelManager.Instance;
		Vector3Int fillPos = new(cell.x, cell.y, Z_LAYER_FILL);
		Color targetColor = levelManager.getCellColor(cell);
		Color previousColor = tilemap.GetColor(fillPos);

		if (previousColor == color) {
			return;
		}

		if (color == targetColor) {
			levelManager.increaseCorrectCells();
		} else if (previousColor == targetColor) {
			levelManager.decreaseCorrectCells();
		}

		tilemap.SetColor(fillPos, color);
	}

	private void Fill(Vector2Int start, Vector2Int end)
	{
		Vector2Int[] positions = GetLinePositions(start, end);
		for (int i = 0; i < positions.Length; ++i)
		{
			Fill(positions[i]);
		}
	}
}
