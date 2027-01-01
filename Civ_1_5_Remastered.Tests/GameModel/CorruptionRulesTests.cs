using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class CorruptionRulesTests
	{
		private const int Monarchy = 2;

		[Fact]
		public void DistantCityLosesTradeWithoutCourthouse()
		{
			// 20 trade, 16 tiles from the palace: 20 * 16 * 3 / 120 = 8.
			Assert.Equal(8, CorruptionRules.Corruption(20, 16, Monarchy, courthouse: false, palace: false));
		}

		[Fact]
		public void AnarchyCorruptionNeverExceedsTrade()
		{
			// 19 trade, 31 tiles from the palace under Anarchy: 19 * 31 * 3 / 80 = 22, more than the city makes.
			Assert.Equal(19, CorruptionRules.Corruption(19, 31, 0, courthouse: false, palace: false));
			Assert.Equal(9, CorruptionRules.Corruption(9, 32, 0, courthouse: false, palace: false));
		}

		[Fact]
		public void CourthouseRemovesThreeQuarters()
		{
			Assert.Equal(2, CorruptionRules.Corruption(20, 16, Monarchy, courthouse: true, palace: false));
		}

		[Fact]
		public void DemocracyHasNoCorruption()
		{
			Assert.Equal(0, CorruptionRules.Corruption(20, 16, CorruptionRules.DemocracyRegime, courthouse: false, palace: false));
		}

		[Fact]
		public void CommunismIgnoresTheDistance()
		{
			int near = CorruptionRules.Corruption(30, 2, CorruptionRules.CommunismRegime, courthouse: false, palace: false);
			int far = CorruptionRules.Corruption(30, 25, CorruptionRules.CommunismRegime, courthouse: false, palace: false);

			Assert.Equal(near, far);
			Assert.Equal(6, near);
		}

		[Fact]
		public void PalaceHalvesCorruptionAndOverridesCourthouse()
		{
			Assert.Equal(4, CorruptionRules.Corruption(20, 16, Monarchy, courthouse: false, palace: true));
			Assert.Equal(4, CorruptionRules.Corruption(20, 16, Monarchy, courthouse: true, palace: true));
			Assert.Equal(0, CorruptionRules.Corruption(0, 16, Monarchy, courthouse: false, palace: false));
		}

		[Fact]
		public void HigherRegimesReduceCorruptionForSameTradeAndDistance()
		{
			const int despotism = 1;
			const int republic = 4;

			int despotismCorruption = CorruptionRules.Corruption(20, 10, despotism, courthouse: false, palace: false);
			int monarchyCorruption = CorruptionRules.Corruption(20, 10, Monarchy, courthouse: false, palace: false);
			int republicCorruption = CorruptionRules.Corruption(20, 10, republic, courthouse: false, palace: false);

			Assert.Equal(6, despotismCorruption);
			Assert.Equal(5, monarchyCorruption);
			Assert.Equal(3, republicCorruption);
			Assert.True(despotismCorruption > monarchyCorruption && monarchyCorruption > republicCorruption);
		}

		[Fact]
		public void AnarchyHasHighestCorruptionZeroDistanceHasNoneAndCommunismCourthouseReducesByThreeQuarters()
		{
			const int anarchy = 0;

			Assert.Equal(12, CorruptionRules.Corruption(20, 16, anarchy, courthouse: false, palace: false));
			Assert.Equal(3, CorruptionRules.Corruption(20, 16, anarchy, courthouse: true, palace: false));
			Assert.Equal(0, CorruptionRules.Corruption(20, 0, anarchy, courthouse: false, palace: false));
			Assert.Equal(1, CorruptionRules.Corruption(30, 25, CorruptionRules.CommunismRegime, courthouse: true, palace: false));
		}
	}
}
