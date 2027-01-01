using System.IO;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	/// <summary>
	/// The treasury of the original game is a 16-bit value capped at 30000. Taxes of a turn are added city by city
	/// and the cap came only after all cities, so a rich treasury passed 32767 and wrapped to a negative number; the
	/// upkeep of the next city then found it empty and sold its buildings. The remaster keeps the whole treasury.
	/// </summary>
	public class PlayerGoldTests
	{
		[Fact]
		public void AddingPastTheSixteenBitLimitDoesNotWrap()
		{
			Player player = new Player();
			player.Gold = 31198;

			player.Gold += 2800;

			Assert.Equal(33998, player.Gold);
		}

		[Fact]
		public void TheOriginalFormulasSeeAtMostThirtyThousand()
		{
			Player player = new Player { Gold = 123456 };
			Assert.Equal(30000, player.ClassicGold);

			player.Gold = 1234;
			Assert.Equal(1234, player.ClassicGold);

			player.Gold = -50;
			Assert.Equal(-50, player.ClassicGold);
		}

		[Fact]
		public void TheWholeTreasuryIsKeptInTheExtrasFile()
		{
			RemasterExtras extras = new RemasterExtras();
			extras.AssignTreasury(1, 123456);
			extras.AssignTreasury(2, 500);
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.True(loaded.HasTreasuries);
			Assert.Equal(123456, loaded.Treasury(1));
			Assert.Equal(500, loaded.Treasury(2));
			Assert.Equal(0, loaded.Treasury(3));
		}

		[Fact]
		public void AnExtrasFileWithoutTreasuriesStillLoads()
		{
			RemasterExtras extras = new RemasterExtras { World = 2 };
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.False(loaded.HasTreasuries);
			Assert.Equal(2, loaded.World);
		}

		[Fact]
		public void AnOlderReaderReadsTheFileAndIgnoresTheTreasuries()
		{
			// An older remaster reads exactly the bytes of the seventh edition: the file must be the same up to there.
			RemasterExtras plain = new RemasterExtras { World = 2, AtTurnEnd = true };
			RemasterExtras rich = new RemasterExtras { World = 2, AtTurnEnd = true };
			rich.AssignTreasury(0, 99999);
			using MemoryStream plainFlow = new MemoryStream();
			using MemoryStream richFlow = new MemoryStream();
			plain.Store(plainFlow);
			rich.Store(richFlow);

			byte[] plainBytes = plainFlow.ToArray();
			byte[] richBytes = richFlow.ToArray();
			Assert.Equal(plainBytes.Length + RemasterExtras.TreasuryBytes, richBytes.Length);
			Assert.Equal(plainBytes, richBytes[..plainBytes.Length]);
		}
	}
}
