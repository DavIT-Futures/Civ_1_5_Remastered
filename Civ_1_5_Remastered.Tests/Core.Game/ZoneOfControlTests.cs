using System.Reflection;
using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>
	/// The zone of control holds every military unit, the extra kinds too: before, the rule ended at the Diplomat (kind
	/// 26), so the Pikemen (kind 28) stepped from one tile next to a foreign unit to another as freely as a Diplomat.
	/// </summary>
	public class ZoneOfControlTests
	{
		private const short Phalanx = 2;

		[Theory]
		[InlineData(UnitKinds.Pikemen, true)]
		[InlineData(Phalanx, true)]
		[InlineData(0, true)]
		[InlineData(UnitKinds.Diplomat, false)]
		[InlineData(UnitKinds.Diplomat + 1, false)]
		public Task AUnitBetweenTwoTilesNextToAForeignUnitIsStopped(short kind, bool stopped) => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);

			if (!FindPassage(game, out short mover, out (int Horizontal, int Vertical) from, out (int Horizontal, int Vertical) to))
			{
				return false;
			}

			ushort created = engine.UnitOperations.CreateUnit(mover, kind, from.Horizontal, from.Vertical);

			if (created == 0xffff)
			{
				return false;
			}

			engine.World.SessionPreferenceMarkers &= unchecked((short)~1);
			troops.Assign(mover, created, UnitMemory.TravelHorizontal, 5);

			object controller = engine.TurnLogic;
			object turn = controller.GetType().GetField("turn", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(controller)!;
			void Set(string name, int value) => turn.GetType().GetProperty(name)!.SetValue(turn, (ushort)value);

			Set("Troop", created);
			Set("UnitHorizontal", from.Horizontal);
			Set("UnitVertical", from.Vertical);
			Set("TargetHorizontal", to.Horizontal);
			Set("TargetVertical", to.Vertical);
			Set("StartTerrain", engine.MapOperations.ObtainTerrainType(from.Horizontal, from.Vertical));
			Set("OtherUnit", engine.MapOperations.ObtainUnitAtTile(to.Horizontal, to.Vertical));

			MethodInfo zone = controller.GetType().GetMethod("StoppedByZoneOfControl", BindingFlags.Instance | BindingFlags.NonPublic)!;
			Assert.Equal(stopped, (bool)zone.Invoke(controller, new object[] { mover })!);

			// A stopped unit loses its travel target; a passing one keeps it.
			Assert.Equal(stopped, troops.Pull(mover, created, UnitMemory.TravelHorizontal) == 0xff);

			return true;
		});

		/// <summary>
		/// GoTo follows the same rule: a Caravan or a Diplomat on GoTo steps from one tile next to a foreign unit to
		/// another (along a road or railroad past foreign units) instead of stopping; a military unit is still held.
		/// </summary>
		[Theory]
		[InlineData(Phalanx, false)]
		[InlineData(UnitKinds.Diplomat, true)]
		[InlineData(UnitKinds.Diplomat + 1, true)]
		public Task GotoStepsBetweenTwoTilesNextToAForeignUnitOnlyForUnitsTheZoneDoesNotHold(short kind, bool allowed) => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;

			if (!FindPassage(game, out short mover, out (int Horizontal, int Vertical) from, out (int Horizontal, int Vertical) to))
			{
				return false;
			}

			ushort created = engine.UnitOperations.CreateUnit(mover, kind, from.Horizontal, from.Vertical);

			if (created == 0xffff)
			{
				return false;
			}

			ushort occupied = engine.UnitOperations.MayOccupyTile(mover, from.Horizontal, from.Vertical);
			Assert.NotEqual(0, occupied);

			object planner = engine.Routing;
			MethodInfo mayGoto = planner.GetType().GetMethod("MayGotoTile", BindingFlags.Instance | BindingFlags.NonPublic)!;
			object[] arguments = { mover, UnitMemory.Offset(mover, created), (short)to.Horizontal, (short)to.Vertical, occupied, (ushort)0 };

			Assert.Equal(allowed, (bool)mayGoto.Invoke(planner, arguments)!);

			return true;
		});

		/// <summary>
		/// A computer civilization and two empty land tiles next to each other, both next to a unit of another
		/// civilization, neither of them a city.
		/// </summary>
		private static bool FindPassage(ComputerExpansionSimulation game, out short mover, out (int Horizontal, int Vertical) from, out (int Horizontal, int Vertical) to)
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;
			mover = -1;
			from = (0, 0);
			to = (0, 0);

			bool Empty(int horizontal, int vertical) =>
				engine.MapOperations.ObtainTerrainType(horizontal, vertical) != MapRules.OceanTerrain &&
				engine.MapOperations.ObtainTileOwner(horizontal, vertical) == 0xffff &&
				(engine.MapOperations.ObtainTileImprovements(horizontal, vertical) & 1) == 0;

			for (short participant = 1; participant < UnitMemory.ParticipantTally; participant++)
			{
				if (participant == person || engine.World.Participants[participant].TownTally == 0)
				{
					continue;
				}

				for (short other = 0; other < UnitMemory.ParticipantTally; other++)
				{
					if (other == participant)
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

						if (horizontal < 3 || horizontal > 76 || vertical < 3 || vertical > 46 || engine.MapOperations.ObtainTerrainType(horizontal, vertical) == MapRules.OceanTerrain)
						{
							continue;
						}

						for (int first = 0; first < 9; first++)
						{
							(int Horizontal, int Vertical) start = (horizontal + (first % 3) - 1, vertical + (first / 3) - 1);

							if (start == (horizontal, vertical) || !Empty(start.Horizontal, start.Vertical))
							{
								continue;
							}

							for (int second = 0; second < 9; second++)
							{
								(int Horizontal, int Vertical) next = (horizontal + (second % 3) - 1, vertical + (second / 3) - 1);

								if (next == (horizontal, vertical) || next == start || Math.Abs(start.Horizontal - next.Horizontal) > 1 ||
									Math.Abs(start.Vertical - next.Vertical) > 1 || !Empty(next.Horizontal, next.Vertical))
								{
									continue;
								}

								mover = participant;
								from = start;
								to = next;

								return true;
							}
						}
					}
				}
			}

			return false;
		}
	}
}
