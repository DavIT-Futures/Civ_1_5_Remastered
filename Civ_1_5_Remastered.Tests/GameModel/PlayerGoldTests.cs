using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	/// <summary>
	/// The treasury is a 16-bit value. Taxes of a turn are added city by city and capped at 30000 only
	/// after all cities, so a rich treasury used to pass 32767 and wrap to a negative number; the upkeep
	/// of the next city then found the treasury empty and sold its buildings.
	/// </summary>
	public class PlayerGoldTests
	{
		[Fact]
		public void AddingPastTheSixteenBitLimitSaturatesInsteadOfWrapping()
		{
			Player player = new Player();
			player.Gold = 31198;

			player.Gold += 2800;

			Assert.Equal(short.MaxValue, player.Gold);
		}

		[Fact]
		public void SpendingBelowTheLimitStaysNegative()
		{
			Player player = new Player();
			player.Gold = 5;

			player.Gold -= 40000;

			Assert.Equal(short.MinValue, player.Gold);
		}

		[Fact]
		public void OrdinaryArithmeticIsUnchanged()
		{
			Player player = new Player();
			player.Gold = 100;

			player.Gold += 250;
			player.Gold -= 400;

			Assert.Equal(-50, player.Gold);
		}
	}
}
