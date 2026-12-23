using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class ScoreRulesTests
	{
		[Fact]
		public void Components()
		{
			Assert.Equal(8, ScoreRules.ComputeCitizenScore(2, 3, 1));
			Assert.Equal(250, ScoreRules.ComputeSpaceshipScore(50, 10));
			Assert.Equal(0, ScoreRules.ComputeSpaceshipScore(-1, 10));
			Assert.Equal(30, ScoreRules.ComputePeaceBonus(10));
			Assert.Equal(100, ScoreRules.ComputePeaceBonus(40));
			Assert.Equal(0, ScoreRules.ComputePeaceBonus(-1));
			Assert.Equal(15, ScoreRules.ComputeFutureTechnologyScore(3));
			Assert.Equal(20, ScoreRules.ComputePollutionPenalty(2));
			Assert.Equal(1600, ScoreRules.ComputeConquestBonus(3, 100));
		}

		[Fact]
		public void BoundariesAndZeroInputs()
		{
			Assert.Equal(0, ScoreRules.ComputeCitizenScore(0, 0, 0));
			Assert.Equal(0, ScoreRules.ComputeSpaceshipScore(0, 10));
			Assert.Equal(0, ScoreRules.ComputeSpaceshipScore(50, 0));
			Assert.Equal(0, ScoreRules.ComputePeaceBonus(0));
			Assert.Equal(99, ScoreRules.ComputePeaceBonus(33));
			Assert.Equal(100, ScoreRules.ComputePeaceBonus(34));
			Assert.Equal(0, ScoreRules.ComputeFutureTechnologyScore(0));
			Assert.Equal(0, ScoreRules.ComputePollutionPenalty(0));
			Assert.Equal(400, ScoreRules.ComputeConquestBonus(0, 550));
			Assert.Equal(400, ScoreRules.ComputeConquestBonus(1, 600));
		}

		[Fact]
		public void ConquestBonusAndSpaceshipTruncationEdgeCases()
		{
			Assert.Equal(1, ScoreRules.ComputeSpaceshipScore(1, 3));
			Assert.Equal(0, ScoreRules.ComputeSpaceshipScore(50, -2));
			Assert.Equal(-100, ScoreRules.ComputeConquestBonus(0, 800));
			Assert.Equal(2200, ScoreRules.ComputeConquestBonus(7, 0));
			Assert.Equal(20, ScoreRules.ComputeCitizenScore(10, 0, 0));
			Assert.Equal(10, ScoreRules.ComputeCitizenScore(0, 10, 0));
		}
	}
}
