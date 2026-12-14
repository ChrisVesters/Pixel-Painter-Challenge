using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

// Draws the grid, and turns clicks on it into an outline.
public class RenderGrid : MonoBehaviour
{
	// The grid is scaled to fit in a square of this size, in world units.
	public const int SIZE = 312;

	private const int Z_LAYER_BORDER = 2;
	private const int Z_LAYER_FILL = 0;
	private const int Z_LAYER_HIGHLIGHT = 1;

	private Tilemap tilemap;
	private LevelGame game;

	private Outline outline;
	private Vector2Int? hoverPosition = null;
	private Color highlightColor;

	private Tile fill;
	private Tile fillCorner;

	public bool CanUndo => !outline.IsEmpty || game.CanUndo;

	void Awake()
	{
		tilemap = GetComponent<Tilemap>();
		fill = Resources.Load<Tile>("Fill");
		fillCorner = Resources.Load<Tile>("Fill Corner");
	}

	void Start()
	{
		game = LevelManager.Instance.game;
		outline = new Outline(game.Bounds);
		FitGrid();

		Tile border = Resources.Load<Tile>("Border");
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			SetTile(cell, Z_LAYER_BORDER, border, game.GetTargetColor(cell));
			SetTile(cell, Z_LAYER_FILL, fill, game.GetColor(cell));
		}

		LevelManager.Instance.changed += DrawColors;
	}

	// Scales the grid to the available size, and centers it.
	private void FitGrid()
	{
		Vector2 size = game.Bounds.size;
		float cellSize = SIZE / Mathf.Max(size.x, size.y);

		Transform gridTransform = tilemap.layoutGrid.transform;
		gridTransform.localScale = new Vector3(cellSize, cellSize, 1);
		gridTransform.position = -size * cellSize / 2;
	}

	// Discards the outline in progress, or undoes the last stroke if there is none.
	public void Undo()
	{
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
		if (game.State != LevelState.Playing)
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
			HandleClick(cellPos);
		}

		if (!outline.IsEmpty)
		{
			UpdateHover(cellPos);
		}
	}

	private void HandleClick(Vector2Int cell)
	{
		if (!game.Bounds.Contains(cell))
		{
			CancelOutline();
		}
		else if (!outline.IsEmpty && outline.Last == cell)
		{
			RemoveLastCorner();
		}
		else if (outline.IsClosedBy(cell))
		{
			LevelManager.Instance.paint(outline);
			CancelOutline();
		}
		else if (outline.CanAdd(cell))
		{
			outline.Add(cell);
			Highlight(cell, fillCorner);
		}
	}

	// Shows the line that would be added by clicking on the cell.
	private void UpdateHover(Vector2Int cell)
	{
		if (hoverPosition.HasValue && outline.CanAdd(hoverPosition.Value))
		{
			ClearHighlight(outline.Last, hoverPosition.Value);
		}

		if (outline.CanAdd(cell))
		{
			Highlight(outline.Last, cell);
		}

		hoverPosition = cell;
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

	private void RemoveLastCorner()
	{
		Vector2Int corner = outline.Last;
		ClearHighlight(corner);
		if (outline.Corners.Count > 1)
		{
			ClearHighlight(outline.Corners[outline.Corners.Count - 2], corner);
		}

		outline.RemoveLast();
	}

	private void CancelOutline()
	{
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			ClearHighlight(cell);
		}

		outline.Clear();
		hoverPosition = null;
	}

	private void Highlight(Vector2Int cell, Tile tile)
	{
		SetTile(cell, Z_LAYER_HIGHLIGHT, tile, GetHighlightColor());
	}

	private void Highlight(Vector2Int start, Vector2Int end)
	{
		foreach (Vector2Int cell in Outline.GetLine(start, end))
		{
			// Keep the tile that marks the starting point.
			if (cell != outline.First)
			{
				Highlight(cell, fill);
			}
		}
	}

	// Keeps an outline in progress in sync with the selected color.
	private void RecolorHighlight()
	{
		highlightColor = LevelManager.Instance.currentColor;
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			Vector3Int position = new(cell.x, cell.y, Z_LAYER_HIGHLIGHT);
			if (tilemap.HasTile(position))
			{
				tilemap.SetColor(position, GetHighlightColor());
			}
		}
	}

	private Color GetHighlightColor()
	{
		Color color = LevelManager.Instance.currentColor;
		return new Color(color.r, color.g, color.b, 0.5f);
	}

	private void ClearHighlight(Vector2Int cell)
	{
		tilemap.SetTile(new Vector3Int(cell.x, cell.y, Z_LAYER_HIGHLIGHT), null);
	}

	private void ClearHighlight(Vector2Int start, Vector2Int end)
	{
		foreach (Vector2Int cell in Outline.GetLine(start, end))
		{
			// Keep the tile that marks the starting point.
			if (cell != outline.First)
			{
				ClearHighlight(cell);
			}
		}
	}

	private void DrawColors()
	{
		foreach (Vector2Int cell in game.Bounds.allPositionsWithin)
		{
			tilemap.SetColor(new Vector3Int(cell.x, cell.y, Z_LAYER_FILL), game.GetColor(cell));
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
