using NUnit.Framework;

public class AdScheduleTests
{
	[Test]
	public void AnAdIsDueEveryIntervalStarts()
	{
		AdSchedule schedule = new(0);

		for (int round = 0; round < 3; ++round)
		{
			for (int start = 1; start < AdSchedule.INTERVAL; ++start)
			{
				Assert.IsFalse(schedule.StartLevel(1), $"Round {round}, start {start}");
			}
			Assert.IsTrue(schedule.StartLevel(1), $"Round {round}");
			schedule.AdShown();
		}
	}

	[Test]
	public void NoAdsAndNoCountingInTheFirstPack()
	{
		AdSchedule schedule = new(0);

		for (int start = 0; start < 3 * AdSchedule.INTERVAL; ++start)
		{
			Assert.IsFalse(schedule.StartLevel(0));
		}
		Assert.AreEqual(0, schedule.Starts);
	}

	[Test]
	public void AnAdThatWasNotShownStaysDue()
	{
		AdSchedule schedule = new(AdSchedule.INTERVAL - 1);

		Assert.IsTrue(schedule.StartLevel(1));
		Assert.IsTrue(schedule.StartLevel(1));
		schedule.AdShown();
		Assert.IsFalse(schedule.StartLevel(1));
	}

	[Test]
	public void TheCountIsKeptBetweenSessions()
	{
		AdSchedule schedule = new(AdSchedule.INTERVAL - 1);

		Assert.IsTrue(schedule.StartLevel(2));
	}

	[Test]
	public void ASavedCountThatIsNegativeStartsAtZero()
	{
		Assert.AreEqual(0, new AdSchedule(-3).Starts);
	}
}
