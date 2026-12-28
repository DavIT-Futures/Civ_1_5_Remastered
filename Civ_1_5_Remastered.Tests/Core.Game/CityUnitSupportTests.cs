using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.Rules;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>
	/// A city supports its units in every slot, also from 128 up: before, the city screen and the shield upkeep went over
	/// the first 128 slots only, so a settler built once a civilization had 128 units did not show in its home city and
	/// cost no shield there.
	/// </summary>
	public class CityUnitSupportTests
	{
		private const short Republic = 4;

		[Fact]
		public Task ASettlerPastTheOriginalSlotsIsSupportedByItsHomeCity() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;
			short townIndex = (short)Array.FindIndex(engine.World.Towns, city => city.ConditionMarker != 0xff && city.ParticipantIndex == person);

			if (townIndex < 0)
			{
				return false;
			}

			City town = engine.World.Towns[townIndex];

			// Every military unit costs a shield, so each one the city supports shows in its upkeep.
			engine.World.Participants[person].RegimeKind = Republic;
			engine.World.DiagonalMarkers |= 2;

			// Diplomats are not military: they fill the slots below 128 without changing the upkeep.
			while (Enumerable.Range(0, UnitMemory.TroopTally).Count(troop => troops.Exists(person, troop)) < 150)
			{
				Assert.NotEqual(0xffff, engine.UnitOperations.CreateUnit(person, UnitKinds.Diplomat, town.Place.X, town.Place.Y));
			}

			engine.CityOperations.HandleCity(townIndex, -1);
			var before = (engine.Globals.CityTurn.Settlers, engine.Globals.CityTurn.SpecialSlots, engine.Globals.CityTurn.UnitUpkeep);

			ushort settler = engine.UnitOperations.CreateUnit(person, 0, town.Place.X, town.Place.Y);

			Assert.True(settler >= UnitMemory.OriginalTroopTally && settler != 0xffff);
			Assert.Equal(townIndex, troops.PullSigned(person, (short)settler, UnitMemory.BaseTown));

			engine.CityOperations.HandleCity(townIndex, -1);

			// It eats (Settlers), counts among the supported units (SpecialSlots) and costs a shield (UnitUpkeep).
			Assert.Equal(before.Settlers + 1, engine.Globals.CityTurn.Settlers);
			Assert.Equal(before.SpecialSlots + 1, engine.Globals.CityTurn.SpecialSlots);
			Assert.Equal(before.UnitUpkeep + 1, engine.Globals.CityTurn.UnitUpkeep);

			return true;
		});

		[Fact]
		public Task AMilitaryUnitPastTheOriginalSlotsCostsAShield() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;
			short townIndex = (short)Array.FindIndex(engine.World.Towns, city => city.ConditionMarker != 0xff && city.ParticipantIndex == person);

			if (townIndex < 0)
			{
				return false;
			}

			City town = engine.World.Towns[townIndex];
			engine.World.Participants[person].RegimeKind = Republic;
			engine.World.DiagonalMarkers |= 2;

			while (Enumerable.Range(0, UnitMemory.TroopTally).Count(troop => troops.Exists(person, troop)) < 200)
			{
				Assert.NotEqual(0xffff, engine.UnitOperations.CreateUnit(person, UnitKinds.Diplomat, town.Place.X, town.Place.Y));
			}

			engine.CityOperations.HandleCity(townIndex, -1);
			int before = engine.Globals.CityTurn.UnitUpkeep;

			ushort pikemen = engine.UnitOperations.CreateUnit(person, UnitKinds.Pikemen, town.Place.X, town.Place.Y);
			Assert.True(pikemen >= 200 && pikemen != 0xffff);

			engine.CityOperations.HandleCity(townIndex, -1);
			Assert.Equal(before + 1, engine.Globals.CityTurn.UnitUpkeep);

			return true;
		});
	}
}
