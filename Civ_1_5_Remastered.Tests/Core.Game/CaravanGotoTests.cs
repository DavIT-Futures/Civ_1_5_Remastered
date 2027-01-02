using System.Reflection;
using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.Rules;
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

		/// <summary>
		/// Meeting a foreign unit stops a GoTo order (as in the original game), but no longer for a human player's
		/// Caravan on a road or railroad: it goes on.
		/// </summary>
		[Theory]
		[InlineData(Caravan, MovementRules.RoadBit, true)]
		[InlineData(Caravan, RailroadRules.RailroadBit, true)]
		[InlineData(Caravan, 0, false)]
		[InlineData(UnitKinds.Phalanx, MovementRules.RoadBit, false)]
		public Task MeetingAForeignUnitStopsGotoExceptACaravanOnARoad(short kind, int road, bool kept) => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;

			if (!FindTileNextToForeignUnit(game, out (int Horizontal, int Vertical) tile))
			{
				return false;
			}

			ushort created = engine.UnitOperations.CreateUnit(person, kind, tile.Horizontal, tile.Vertical);

			if (created == 0xffff)
			{
				return false;
			}

			ushort before = engine.MapOperations.ObtainTileImprovements(tile.Horizontal, tile.Vertical);
			engine.MapOperations.RemoveTileImprovements(MovementRules.RoadBit | RailroadRules.RailroadBit, tile.Horizontal, tile.Vertical);

			if (road != 0)
			{
				engine.MapOperations.AssignTileImprovements((ushort)road, tile.Horizontal, tile.Vertical);
			}

			troops.Assign(person, created, UnitMemory.TravelHorizontal, 1);
			troops.Assign(person, created, UnitMemory.TravelVertical, 1);

			engine.UnitOperations.ShiftUnit(tile.Horizontal, tile.Vertical, person, (short)created, 0);

			Assert.Equal(kept, troops.Pull(person, created, UnitMemory.TravelHorizontal) != 0xff);

			engine.MapOperations.RemoveTileImprovements(MovementRules.RoadBit | RailroadRules.RailroadBit, tile.Horizontal, tile.Vertical);
			engine.MapOperations.AssignTileImprovements((ushort)(before & (MovementRules.RoadBit | RailroadRules.RailroadBit)), tile.Horizontal, tile.Vertical);

			return true;
		});

		/// <summary>An empty land tile, not a city, next to a land unit of a computer civilization.</summary>
		private static bool FindTileNextToForeignUnit(ComputerExpansionSimulation game, out (int Horizontal, int Vertical) tile)
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;
			tile = (0, 0);

			for (short other = 1; other < UnitMemory.ParticipantTally; other++)
			{
				if (other == person)
				{
					continue;
				}

				for (int troop = 0; troop < UnitMemory.TroopTally; troop++)
				{
					if (!troops.Exists(other, troop))
					{
						continue;
					}

					int horizontal = troops.Pull(other, troop, UnitMemory.Horizontal);
					int vertical = troops.Pull(other, troop, UnitMemory.Vertical);

					if (horizontal < 2 || horizontal > 77 || vertical < 2 || vertical > 47 || engine.MapOperations.ObtainTerrainType(horizontal, vertical) == MapRules.OceanTerrain)
					{
						continue;
					}

					for (int near = 0; near < 9; near++)
					{
						(int Horizontal, int Vertical) next = (horizontal + (near % 3) - 1, vertical + (near / 3) - 1);

						if (next == (horizontal, vertical) ||
							engine.MapOperations.ObtainTerrainType(next.Horizontal, next.Vertical) == MapRules.OceanTerrain ||
							engine.MapOperations.ObtainTileOwner(next.Horizontal, next.Vertical) != 0xffff ||
							(engine.MapOperations.ObtainTileImprovements(next.Horizontal, next.Vertical) & 1) != 0)
						{
							continue;
						}

						tile = next;

						return true;
					}
				}
			}

			return false;
		}
	}
}
