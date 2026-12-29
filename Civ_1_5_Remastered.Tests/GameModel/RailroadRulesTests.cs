using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class RailroadRulesTests
	{
		[Fact]
		public void HasRailroadAndIsFreeStepRespectFlagsAndStepCap()
		{
			Assert.True(RailroadRules.HasRailroad(RailroadRules.RailroadBit, playerKnowsRailroad: false));
			Assert.True(RailroadRules.HasRailroad(RailroadRules.CityBit, playerKnowsRailroad: true));
			Assert.False(RailroadRules.HasRailroad(RailroadRules.CityBit, playerKnowsRailroad: false));

			Assert.True(RailroadRules.IsFreeStep(movedByHand: true, freeStepsThisTurn: RailroadRules.MaximumFreeStepsPerTurn));
			Assert.True(RailroadRules.IsFreeStep(movedByHand: false, freeStepsThisTurn: RailroadRules.MaximumFreeStepsPerTurn - 1));
			Assert.False(RailroadRules.IsFreeStep(movedByHand: false, freeStepsThisTurn: RailroadRules.MaximumFreeStepsPerTurn));
		}
	}
}
