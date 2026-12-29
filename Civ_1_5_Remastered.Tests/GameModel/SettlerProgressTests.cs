using System.Drawing;
using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class SettlerProgressTests
	{
		private static readonly Point Site = new Point(35, 41);

		[Fact]
		public void SettlersThatWalkTowardsTheSiteAreNotStuck()
		{
			SettlerProgress progress = new SettlerProgress();

			for (int round = 0; round < 10; round++)
			{
				Assert.False(progress.Report(3, 30, new Point(46 - round, 26 + round), Site, round));
			}
		}

		[Fact]
		public void SettlersThatStandStillAreStuckAndTheSiteIsBlocked()
		{
			SettlerProgress progress = new SettlerProgress();
			Point here = new Point(46, 26);

			Assert.False(progress.Report(3, 30, here, Site, 231 - SettlerProgress.StandStillRounds));
			Assert.True(progress.Report(3, 30, here, Site, 231));

			Assert.True(progress.Blocked(3, Site, 232));
			Assert.True(progress.Blocked(3, new Point(33, 42), 232));
			Assert.False(progress.Blocked(4, Site, 232));
			Assert.False(progress.Blocked(3, Site, 231 + SettlerProgress.BlockedRounds));
			Assert.True(progress.Resting(3, 30, 232));
			Assert.False(progress.Resting(3, 30, 231 + SettlerProgress.RestRounds));
			Assert.Contains(new Point(32, 41), progress.Avoided(3, 48, 232));
		}

		[Fact]
		public void SettlersSteppingBackAndForthAreStuck()
		{
			SettlerProgress progress = new SettlerProgress();
			bool stuck = false;

			for (int round = 0; round < SettlerProgress.NoProgressRounds + 1 && !stuck; round++)
			{
				stuck = progress.Report(3, 30, new Point((round & 1) == 0 ? 46 : 47, 26), Site, round);
			}

			Assert.True(stuck);
		}

		[Fact]
		public void SettlersWithNoWayOutGiveUpAtOnce()
		{
			SettlerProgress progress = new SettlerProgress();

			progress.GiveUp(3, 30, Site, 229);

			Assert.True(progress.Blocked(3, Site, 229));
			Assert.True(progress.Resting(3, 30, 229));
		}

		[Fact]
		public void OtherSettlersAvoidTheSiteASettlerWalksTo()
		{
			SettlerProgress progress = new SettlerProgress();

			progress.Report(3, 30, new Point(46, 26), Site, 229);

			Assert.Contains(Site, progress.Avoided(3, 48, 229));
			Assert.DoesNotContain(Site, progress.Avoided(3, 30, 229));
			Assert.DoesNotContain(Site, progress.Avoided(3, 48, 231));
		}
	}
}
