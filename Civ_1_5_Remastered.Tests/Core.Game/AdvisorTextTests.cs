using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.Core.Shared.Texts;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	/// <summary>Advisor texts from king.txt are found even when its index misses them (the unit limit message came out empty).</summary>
	public class AdvisorTextTests
	{
		[Fact]
		public Task EveryKingTextTopicHasText() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			string[] topics = File.ReadAllLines(Path.Combine(GameFiles.Folder!, "KING.TXT"), System.Text.Encoding.Latin1)
				.Where(line => line.StartsWith('*') && line != "*END").Distinct().ToArray();

			Assert.Contains("*UMAX", topics);

			foreach (string topic in topics)
			{
				engine.Words.Clear();

				Assert.NotEqual(0xffff, engine.BlockText.LoadTextFromFile(GameTexts.FileKingText, topic));
				Assert.False(string.IsNullOrWhiteSpace(engine.Words.ToString()), topic);
			}

			engine.Words.Clear();
			engine.BlockText.ShowTextDialog(GameTexts.TopicUnitMaximum);
			Assert.StartsWith("Sire, our population can not", engine.Words.ToString());

			return true;
		});

		[Fact]
		public Task ACivilizationAtTheUnitLimitCannotBribe() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(1), (game, save) =>
		{
			var engine = game.Engine;
			short person = engine.World.PersonParticipantIndex;
			UnitMemory troops = new UnitMemory(engine.Processor);
			short[] computers = Enumerable.Range(1, 7).Select(participant => (short)participant)
				.Where(participant => participant != person && (engine.World.LiveRealms & (1 << participant)) != 0).ToArray();

			if (computers.Length < 2)
			{
				return false;
			}

			short seller = computers[0];
			short buyer = computers[1];

			for (short troop = 0; troop < UnitMemory.TroopTally; troop++)
			{
				if (troops.TroopKind(seller, troop) < 0 || engine.UnitOperations.CountUnitsByDomainInStack(seller, troop, 2) > 1)
				{
					continue;
				}

				// Fill every free slot of the buyer at the seller unit's tile's neighbour (any land tile of the buyer works).
				int horizontal = troops.PullSigned(seller, troop, UnitMemory.Horizontal);
				int vertical = troops.PullSigned(seller, troop, UnitMemory.Vertical);
				sbyte kind = troops.TroopKind(seller, troop);

				while (engine.UnitOperations.CreateUnit(buyer, 1, horizontal, vertical + 1) != 0xffff)
				{
				}

				engine.World.Participants[seller].Gold = 0;
				engine.World.Participants[buyer].Gold = 30000;

				engine.Diplomats.BuyUnit(seller, troop, buyer);

				Assert.Equal(kind, troops.TroopKind(seller, troop));
				Assert.Equal(30000, engine.World.Participants[buyer].Gold);

				return true;
			}

			return false;
		});
	}
}
