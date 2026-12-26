using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.Core.Shared.Tables;
using Civ_1_5_Remastered.GameModel.Rules;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>The Military Academy, the second extra city improvement, in a running game.</summary>
	public class MilitaryAcademyGameTests
	{
		private const short BronzeWorking = 0x11;

		[Fact]
		public Task AUnitFromACityWithAnAcademyIsElite() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(2), (game, save) =>
		{
			var engine = game.Engine;
			City? town = engine.World.Towns.FirstOrDefault(city => city.ConditionMarker != 0xff && city.ParticipantIndex > 0 &&
				city.ParticipantIndex != engine.World.PersonParticipantIndex && (engine.World.LiveRealms & (1 << city.ParticipantIndex)) != 0);

			if (town == null)
			{
				return false;
			}

			short owner = town.ParticipantIndex;
			Player player = engine.World.Participants[owner];
			player.FoundScienceMarkers[BronzeWorking >> 4] |= (ushort)(1 << (BronzeWorking & 0xf));
			town.Add(CityStructure.MilitaryAcademy);

			UnitMemory troops = new UnitMemory(engine.Processor);
			HashSet<int> before = Enumerable.Range(0, UnitMemory.TroopTally)
				.Where(troop => troops.TroopKind(owner, troop) == UnitKinds.Phalanx).ToHashSet();

			// The most a computer city pays per ten shields of price is 16 (the easiest level).
			town.PresentMakingIndex = UnitKinds.Phalanx;
			town.MaterialsTally = (short)engine.Tables.UnitCost(UnitKinds.Phalanx, 16);

			game.PlayRound();

			int[] built = Enumerable.Range(0, UnitMemory.TroopTally)
				.Where(troop => troops.TroopKind(owner, troop) == UnitKinds.Phalanx && !before.Contains(troop)).ToArray();

			if (built.Length == 0)
			{
				return false;
			}

			foreach (int troop in built)
			{
				Assert.True((troops.Pull(owner, troop, UnitMemory.Status) & (byte)UnitStatus.Veteran) != 0, $"{save}: the new Phalanx is no veteran");
				Assert.True(engine.World.Vitals.VerifyElite(owner, troop, UnitKinds.Phalanx), $"{save}: the new Phalanx is not elite");
			}

			return true;
		});
	}
}
