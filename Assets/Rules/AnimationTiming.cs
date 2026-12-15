using System.Collections.Generic;
using System.Linq;

using UnityEngine;

// When cells change during the fill and reveal animations, in seconds.
public static class AnimationTiming
{
	// How long one cell takes to pop in.
	public const float CELL_DURATION = 0.18f;

	// How long the borders take to fade out when the picture is complete.
	public const float FADE_DURATION = 0.3f;

	// The fill spreads from the middle of the shape at this many cells per second.
	private const float FILL_SPEED = 60;

	// The reveal sweeps from the bottom left to the top right in this time.
	private const float REVEAL_SWEEP = 0.6f;

	// When each cell of a stroke starts to change, after the stroke.
	public static Dictionary<Vector2Int, float> GetFillDelays(ICollection<Vector2Int> shape)
	{
		if (shape.Count == 0)
		{
			return new Dictionary<Vector2Int, float>();
		}

		Vector2 center = shape.Aggregate(Vector2.zero, (sum, cell) => sum + cell) / shape.Count;
		return shape.ToDictionary(cell => cell, cell => Vector2.Distance(cell, center) / FILL_SPEED);
	}

	// How long the fill of a stroke takes.
	public static float GetFillDuration(Dictionary<Vector2Int, float> delays)
	{
		return delays.Count == 0 ? 0 : delays.Values.Max() + CELL_DURATION;
	}

	// When the border of a cell starts to fade, after the reveal starts.
	public static float GetRevealDelay(Vector2Int cell, RectInt bounds)
	{
		int steps = Mathf.Max(1, bounds.width + bounds.height - 2);
		return REVEAL_SWEEP * (cell.x + cell.y) / steps;
	}

	public static float RevealDuration => REVEAL_SWEEP + FADE_DURATION;

	// The size of a cell that pops in: it grows, overshoots a little and settles.
	public static float GetPopScale(float progress)
	{
		float t = Mathf.Clamp01(progress) - 1;
		const float overshoot = 1.70158f;
		float eased = 1 + (overshoot + 1) * t * t * t + overshoot * t * t;
		return Mathf.LerpUnclamped(0.5f, 1, eased);
	}
}
