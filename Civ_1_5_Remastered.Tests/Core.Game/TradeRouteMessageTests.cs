using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.Rules;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>The message of a new trade route tells the trade it brings every turn, not only the one-time revenue.</summary>
	public class TradeRouteMessageTests
	{
		[Fact]
		public Task TheMessageShowsTheTradePerTurn() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			short person = engine.World.PersonParticipantIndex;
			short[] own = Enumerable.Range(0, engine.World.Towns.Length)
				.Where(index => engine.World.Towns[index].ConditionMarker != 0xff && engine.World.Towns[index].ParticipantIndex == person)
				.Select(index => (short)index).ToArray();

			if (own.Length < 2)
			{
				return false;
			}

			short homeIndex = own[0];
			short townIndex = own[1];
			City home = engine.World.Towns[homeIndex];
			City town = engine.World.Towns[townIndex];
			UnitMemory troops = new UnitMemory(engine.Processor);

			for (int route = 0; route < 3; route++)
			{
				home.CommerceTownIndices[route] = -1;
			}

			string Found()
			{
				ushort caravan = engine.UnitOperations.CreateUnit(person, UnitKinds.Caravan, home.Place.X, home.Place.Y);
				Assert.NotEqual(0xffff, caravan);
				troops.Assign(person, caravan, UnitMemory.BaseTown, (byte)homeIndex);
				string shown = "";

				// The dialog's text is read while the message waits for a key (the status bar redraws the text buffer after it); other
				// messages that come up meanwhile (as the population one) are kept too.
				game.Waiting = _ => shown += engine.Words.ToString();
				engine.Conquest.FoundTradeRoute(person, (short)caravan, townIndex);
				game.Waiting = null;

				return shown;
			}

			int expected = (home.RootCommerce + town.RootCommerce + 4) >> 4;
			string first = Found();

			Assert.Contains($"Revenue: $", first);
			Assert.Contains($"Trade per turn: +{expected} in ", first);
			Assert.Contains(townIndex, home.CommerceTownIndices.Select(index => (short)index));

			string second = Found();

			Assert.Contains("route already exists", second);
			Assert.DoesNotContain("Trade per turn", second);

			return true;
		});
	}
}
