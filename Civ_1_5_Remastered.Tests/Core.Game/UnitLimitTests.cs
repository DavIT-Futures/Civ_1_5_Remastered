using Civ_1_5_Remastered.Core.Shared.State;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>
	/// A civilization can have 254 units (the original 127): units 128 and up live outside the original memory and the
	/// saved game, the extras file keeps them, and a game saved before keeps every slot from 128 up empty.
	/// </summary>
	public class UnitLimitTests
	{
		private const int Settlers = 0;
		private const int Militia = 1;

		[Fact]
		public Task ACivilizationCanHaveTwiceTheOriginalUnits() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);

			for (int participant = 0; participant < UnitMemory.ParticipantTally; participant++)
			{
				for (int troop = UnitMemory.OriginalTroopTally; troop < UnitMemory.TroopTally; troop++)
				{
					Assert.False(troops.Exists(participant, troop));
				}
			}

			short owner = ComputerWithUnit(game, out int horizontal, out int vertical);

			if (owner < 0)
			{
				return false;
			}

			while (engine.UnitOperations.CreateUnit(owner, Militia, horizontal, vertical) != 0xffff)
			{
			}

			int units = Enumerable.Range(0, UnitMemory.TroopTally).Count(troop => troops.Exists(owner, troop));
			Assert.Equal(254, units);
			Assert.False(troops.Exists(owner, UnitMemory.ScratchTroop));

			return true;
		});

		[Fact]
		public Task UnitsBeyondTheOriginalSlotsSurviveSavingAndLoading() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short owner = ComputerWithUnit(game, out int horizontal, out int vertical);

			if (owner < 0)
			{
				return false;
			}

			List<ushort> made = new List<ushort>();
			ushort created;

			while ((created = engine.UnitOperations.CreateUnit(owner, Militia, horizontal, vertical)) != 0xffff)
			{
				made.Add(created);
			}

			ushort high = made.Last();
			Assert.True(high >= 200);

			// A settler far beyond 128, in the same stack.
			engine.UnitOperations.DestroyUnit(owner, (short)high);
			Assert.Equal(high, engine.UnitOperations.CreateUnit(owner, Settlers, horizontal, vertical));

			byte[] before = Snapshot(troops, owner);
			short[] tally = (short[])engine.World.Participants[owner].LiveTroops.Clone();

			engine.SaveLoad.SaveGameContent("LIMIT.SVE");
			Assert.True(engine.SaveLoad.LoadGameContent("LIMIT.SVE"));

			Assert.Equal(before, Snapshot(troops, owner));
			Assert.Equal(tally, engine.World.Participants[owner].LiveTroops);
			Assert.Equal(Settlers, troops.TroopKind(owner, high));

			// The whole stack, units past 128 included, is still one ring.
			int stacked = Enumerable.Range(0, UnitMemory.TroopTally).Count(troop => troops.Exists(owner, troop) && troops.StandsAt(owner, troop, horizontal, vertical));
			Assert.True(stacked > 200);
			int ring = 0;
			short current = troops.Following(owner, high);

			while (current != -1 && current != high && ring <= UnitMemory.TroopTally)
			{
				current = troops.Following(owner, current);
				ring++;
			}

			Assert.Equal((short)high, current);
			Assert.Equal(stacked - 1, ring);

			// A unit past 128 leaves the stack and the ring closes.
			engine.UnitOperations.DestroyUnit(owner, (short)made.First(troop => troop >= 150 && troop != high));
			int left = 0;
			current = troops.Following(owner, high);

			while (current != -1 && current != high && left <= UnitMemory.TroopTally)
			{
				current = troops.Following(owner, current);
				left++;
			}

			Assert.Equal((short)high, current);
			Assert.Equal(stacked - 2, left);

			return true;
		});

		private static short ComputerWithUnit(ComputerExpansionSimulation game, out int horizontal, out int vertical)
		{
			var engine = game.Engine;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short person = engine.World.PersonParticipantIndex;
			horizontal = 0;
			vertical = 0;

			for (short participant = 1; participant < UnitMemory.ParticipantTally; participant++)
			{
				if (participant == person || (engine.World.LiveRealms & (1 << participant)) == 0)
				{
					continue;
				}

				for (int troop = 0; troop < UnitMemory.OriginalTroopTally; troop++)
				{
					if (troops.Exists(participant, troop) && troops.TroopKind(participant, troop) == Settlers)
					{
						horizontal = troops.Pull(participant, troop, UnitMemory.Horizontal);
						vertical = troops.Pull(participant, troop, UnitMemory.Vertical);

						return participant;
					}
				}
			}

			return -1;
		}

		private static byte[] Snapshot(UnitMemory troops, short owner)
		{
			List<byte> records = new List<byte>();

			for (int troop = 0; troop < UnitMemory.TroopTally; troop++)
			{
				for (int field = 0; field < UnitMemory.TroopStride; field++)
				{
					records.Add(troops.Pull(owner, troop, field));
				}
			}

			return records.ToArray();
		}
	}
}
