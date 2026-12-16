using System;

// Decides when an ad is shown: before every INTERVAL-th start of a level,
// restarts included, but never in the first pack. Starts in the first pack are
// not counted either, so that the second pack does not open with an ad.
//
// An ad that is due but can not be shown, for example without internet, stays
// due, and is shown before the next start instead.
public class AdSchedule
{
	public const int INTERVAL = 5;

	// The level starts since the last ad, which is saved between sessions.
	public int Starts { get; private set; }

	public AdSchedule(int starts)
	{
		Starts = Math.Max(0, starts);
	}

	// Counts the start of a level in the given pack, and returns whether an ad
	// is due before it.
	public bool StartLevel(int pack)
	{
		if (pack == 0)
		{
			return false;
		}
		++Starts;
		return Starts >= INTERVAL;
	}

	public void AdShown()
	{
		Starts = 0;
	}
}
