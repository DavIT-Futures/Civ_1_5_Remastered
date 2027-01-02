using System.Reflection;
using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.State;
using Civ_1_5_Remastered.Tests.Solution;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>
	/// A human player's Caravan on a GoTo order passes through its own cities without the "Keep moving / Establish
	/// trade route" question; it is asked only in the city the order leads to, or when the Caravan moves by hand.
	/// Computer civilizations keep the original behaviour.
	/// </summary>
	public class CaravanGotoTests
	{
		private const short Caravan = 0x1b;

		[Fact]
		public async Task OnlyTheGotoDestinationAsksAboutATradeRoute()
		{
			if (GameFiles.Folder == null || GameFiles.Find("*.SVE").FirstOrDefault() is not string save)
			{
				return;
			}

			await Task.Run(() =>
			{
				using ComputerExpansionSimulation game = new ComputerExpansionSimulation(Path.GetFileName(save));

				if (!game.Loaded)
				{
					return;
				}

				var engine = game.Engine;
				UnitMemory troops = new UnitMemory(engine.Processor);
				short person = engine.World.PersonParticipantIndex;
				City? own = engine.World.Towns.FirstOrDefault(town => town.ConditionMarker != 0xff && town.ParticipantIndex == person);
				City? other = engine.World.Towns.FirstOrDefault(town => town.ConditionMarker != 0xff && town.ParticipantIndex != person && town.ParticipantIndex > 0);

				if (own == null || other == null)
				{
					return;
				}

				object controller = engine.TurnLogic;
				MethodInfo passes = controller.GetType().GetMethod("PassesThroughOwnCityOnGoto", BindingFlags.Instance | BindingFlags.NonPublic)!;

				bool Passes(short participant, City town, int travelHorizontal, int travelVertical)
				{
					ushort created = engine.UnitOperations.CreateUnit(participant, Caravan, town.Place.X, town.Place.Y);
					Assert.NotEqual(0xffff, created);

					troops.Assign(participant, created, UnitMemory.TravelHorizontal, (byte)travelHorizontal);
					troops.Assign(participant, created, UnitMemory.TravelVertical, (byte)travelVertical);

					bool result = (bool)passes.Invoke(controller, new object[] { participant, (short)created, town })!;
					engine.UnitOperations.DestroyUnit(participant, (short)created);

					return result;
				}

				// GoTo to a city further away: walk through without asking.
				Assert.True(Passes(person, own, other.Place.X, other.Place.Y));

				// GoTo to this very city: ask.
				Assert.False(Passes(person, own, own.Place.X, own.Place.Y));

				// Moved by hand: ask, as before.
				Assert.False(Passes(person, own, 0xff, 0));

				// A computer civilization keeps the original rule.
				Assert.False(Passes(other.ParticipantIndex, other, own.Place.X, own.Place.Y));
			}).WaitAsync(TimeSpan.FromMinutes(2));
		}
	}
}
