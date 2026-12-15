using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

// A group of levels that opens once the player has earned enough stars.
[Serializable]
public class LevelPack
{
	public string name;

	// The number of levels in the pack, which follow the levels of the pack before.
	public int levels;

	// The stars needed in total, from all levels, to open the pack.
	public int stars;
}

// The contents of the packs file: Assets/Resources/Packs.json.
[Serializable]
public class PackFile
{
	public LevelPack[] packs = new LevelPack[0];

	public static PackFile FromJson(string json)
	{
		return JsonUtility.FromJson<PackFile>(json) ?? new PackFile();
	}
}

// Every level in its pack, and which of them the player can play. A pack opens
// when the player has earned enough stars in total. In an open pack, the first
// level can be played, and every level after a completed one. A completed level
// stays unlocked, even if the packs change.
public class LevelList
{
	public const int MIN_SHOWCASE_LEVELS = 5;

	public int Count => names.Count;
	public IReadOnlyList<LevelPack> Packs => packs;

	private readonly IReadOnlyList<string> names;
	private readonly IReadOnlyList<int[]> starLimits;
	private readonly List<LevelPack> packs;

	// The first level of each pack, and one more for the end of the last pack.
	private readonly int[] firstLevels;

	// Levels after the last pack are added to it, such that a new level can be
	// played before the packs are updated. LevelTests checks that they match.
	public LevelList(IReadOnlyList<string> names, IReadOnlyList<int[]> starLimits, IEnumerable<LevelPack> packs)
	{
		if (names.Count != starLimits.Count)
		{
			throw new ArgumentException("Every level needs its star limits");
		}

		this.names = names;
		this.starLimits = starLimits;
		this.packs = packs.ToList();
		if (this.packs.Count == 0)
		{
			this.packs.Add(new LevelPack { name = "Levels", levels = names.Count, stars = 0 });
		}

		firstLevels = new int[this.packs.Count + 1];
		for (int pack = 0; pack < this.packs.Count; ++pack)
		{
			firstLevels[pack + 1] = Math.Min(names.Count, firstLevels[pack] + Math.Max(0, this.packs[pack].levels));
		}
		firstLevels[this.packs.Count] = names.Count;
	}

	// Levels are played in the order of the number their name starts with, so
	// that "100 Crab" comes after "99 Rabbit". Names without one come last.
	public static IEnumerable<string> Sort(IEnumerable<string> names)
	{
		return names.OrderBy(GetNumber).ThenBy(name => name, StringComparer.Ordinal);
	}

	private static int GetNumber(string name)
	{
		int digits = name.TakeWhile(char.IsDigit).Count();
		return digits > 0 && int.TryParse(name.Substring(0, digits), out int number) ? number : int.MaxValue;
	}

	public string GetName(int level)
	{
		return names[level];
	}

	public int GetPack(int level)
	{
		for (int pack = 0; pack < packs.Count; ++pack)
		{
			if (level < firstLevels[pack + 1])
			{
				return pack;
			}
		}
		throw new ArgumentOutOfRangeException(nameof(level));
	}

	public int GetFirstLevel(int pack)
	{
		return firstLevels[pack];
	}

	public int GetLevelCount(int pack)
	{
		return firstLevels[pack + 1] - firstLevels[pack];
	}

	// The stars of the best result of a level, which follow the limits of the
	// level if those change.
	public int GetStars(Progress progress, int level)
	{
		int? strokes = progress.GetBestStrokes(names[level]);
		return strokes is int best ? starLimits[level].Count(limit => best <= limit) : 0;
	}

	public int GetTotalStars(Progress progress)
	{
		return Enumerable.Range(0, Count).Sum(level => GetStars(progress, level));
	}

	public int GetPackStars(Progress progress, int pack)
	{
		return Enumerable.Range(GetFirstLevel(pack), GetLevelCount(pack)).Sum(level => GetStars(progress, level));
	}

	public int GetMaxPackStars(int pack)
	{
		return GetLevelCount(pack) * LevelData.MAX_STARS;
	}

	public bool IsPackOpen(Progress progress, int pack)
	{
		return pack == 0 || GetTotalStars(progress) >= packs[pack].stars;
	}

	public bool IsUnlocked(Progress progress, int level)
	{
		if (progress.IsCompleted(names[level]))
		{
			return true;
		}

		int pack = GetPack(level);
		return IsPackOpen(progress, pack)
			&& (level == GetFirstLevel(pack) || progress.IsCompleted(names[level - 1]));
	}

	// The levels whose pictures the main menu paints: the unlocked ones, or
	// the first pack while fewer than a few are unlocked, so that there is some
	// variety without showing pictures of later packs.
	public List<int> GetShowcaseLevels(Progress progress)
	{
		List<int> unlocked = Enumerable.Range(0, Count).Where(level => IsUnlocked(progress, level)).ToList();
		return unlocked.Count >= MIN_SHOWCASE_LEVELS ? unlocked : Enumerable.Range(0, GetLevelCount(0)).ToList();
	}

	// The first level that can be played but is not completed yet, or the last
	// unlocked level if all of them are.
	public int GetNextLevel(Progress progress)
	{
		int last = 0;
		for (int level = 0; level < Count; ++level)
		{
			if (IsUnlocked(progress, level))
			{
				if (!progress.IsCompleted(names[level]))
				{
					return level;
				}
				last = level;
			}
		}
		return last;
	}
}
