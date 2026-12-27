using Civ_1_5_Remastered.GameModel.Rules;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class RemasterExtrasTests
	{
		[Fact]
		public void QueueKeepsOrderAndLimit()
		{
			RemasterExtras extras = new RemasterExtras();
			City town = CreateTown(owner: 1, label: 7);

			for (sbyte item = 1; item <= RemasterExtras.QueueLength; item++)
			{
				Assert.True(extras.Enqueue(3, town, (sbyte)-item));
			}

			Assert.False(extras.Enqueue(3, town, 4));
			Assert.Equal(RemasterExtras.QueueLength, extras.QueueCount(3, town));

			extras.RemoveAt(3, town, 1);
			Assert.Equal(-1, extras.Dequeue(3, town));
			Assert.Equal(-3, extras.Dequeue(3, town));
			Assert.Equal(2, extras.QueueCount(3, town));
		}

		[Fact]
		public void QueueOfLostOrRefoundedCityIsIgnored()
		{
			RemasterExtras extras = new RemasterExtras();
			City town = CreateTown(owner: 1, label: 7);
			extras.Enqueue(5, town, 2);

			town.ParticipantIndex = 3;
			Assert.Equal(0, extras.QueueCount(5, town));

			town.ParticipantIndex = 1;
			town.LabelIndex = 9;
			Assert.Equal(0, extras.QueueCount(5, town));

			town.ConditionMarker = 0xff;
			Assert.Equal(RemasterExtras.EmptySlot, extras.Dequeue(5, town));
		}

		[Fact]
		public void AutomationIsBoundToUnitKind()
		{
			RemasterExtras extras = new RemasterExtras();

			extras.AssignAutomation(1, 10, 0, SettlerAutomation.ConnectCities);

			Assert.Equal(SettlerAutomation.ConnectCities, extras.AutomationMode(1, 10, 0));
			Assert.Equal(SettlerAutomation.None, extras.AutomationMode(1, 10, 5));

			extras.ClearAutomation(1, 10);
			Assert.Equal(SettlerAutomation.None, extras.AutomationMode(1, 10, 0));
		}

		[Fact]
		public void StoreAndImportRoundTrip()
		{
			RemasterExtras extras = new RemasterExtras();
			City town = CreateTown(owner: 2, label: 4);
			extras.Enqueue(9, town, -12);
			extras.Enqueue(9, town, SpecialProjects.Wealth);
			extras.AssignAutomation(2, 77, 0, SettlerAutomation.ImproveKeepExisting);

			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras copy = new RemasterExtras();
			Assert.True(copy.Import(flow));
			Assert.Equal(-12, copy.QueueItem(9, town, 0));
			Assert.Equal(SpecialProjects.Wealth, copy.QueueItem(9, town, 1));
			Assert.Equal(SettlerAutomation.ImproveKeepExisting, copy.AutomationMode(2, 77, 0));
		}

		[Fact]
		public void AutomationRemembersItsCity()
		{
			RemasterExtras extras = new RemasterExtras();

			extras.AssignAutomation(1, 4, 0, SettlerAutomation.ImproveAll, 17);
			extras.AssignAutomation(1, 5, 0, SettlerAutomation.RoadsOnly);

			Assert.Equal(17, extras.AutomationTown(1, 4, 0));
			Assert.Equal(RemasterExtras.Anywhere, extras.AutomationTown(1, 5, 0));

			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras copy = new RemasterExtras();
			Assert.True(copy.Import(flow));
			Assert.Equal(17, copy.AutomationTown(1, 4, 0));

			copy.ClearAutomation(1, 4);
			Assert.Equal(RemasterExtras.Anywhere, copy.AutomationTown(1, 4, 0));
		}

		[Fact]
		public void FirstEditionFilesStillLoad()
		{
			byte[] content = new byte[4 + 1 + (RemasterExtras.TownTally * (2 + RemasterExtras.QueueLength)) +
				(RemasterExtras.ParticipantTally * RemasterExtras.OriginalTroopTally * 2)];
			"OCRX"u8.ToArray().CopyTo(content, 0);
			content[4] = 1;

			for (int townIndex = 0; townIndex < RemasterExtras.TownTally; townIndex++)
			{
				int place = 5 + (townIndex * (2 + RemasterExtras.QueueLength));
				content[place] = 0xff;

				for (int index = 0; index < RemasterExtras.QueueLength; index++)
				{
					content[place + 2 + index] = (byte)RemasterExtras.EmptySlot;
				}
			}

			int automation = 5 + (RemasterExtras.TownTally * (2 + RemasterExtras.QueueLength)) + (((2 * RemasterExtras.OriginalTroopTally) + 9) * 2);
			content[automation] = 0;
			content[automation + 1] = (byte)SettlerAutomation.CleanPollution;

			RemasterExtras extras = new RemasterExtras();
			Assert.True(extras.Import(new MemoryStream(content)));
			Assert.Equal(SettlerAutomation.CleanPollution, extras.AutomationMode(2, 9, 0));
			Assert.Equal(RemasterExtras.Anywhere, extras.AutomationTown(2, 9, 0));
		}

		[Fact]
		public void ImportRejectsForeignData()
		{
			RemasterExtras extras = new RemasterExtras();

			Assert.False(extras.Import(new MemoryStream(new byte[] { 1, 2, 3 })));
		}

		[Fact]
		public void StackSplashSparesHealthyUnits()
		{
			Assert.True(CombatResolver.FallsWithStack(1));
			Assert.True(CombatResolver.FallsWithStack(2));
			Assert.False(CombatResolver.FallsWithStack(3));
		}

		[Fact]
		public void TheWorldIsKeptWithTheGame()
		{
			RemasterExtras extras = new RemasterExtras { World = 2 };
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.Equal(2, loaded.World);

			loaded.WipeAll();
			Assert.Equal(0, loaded.World);
		}

		[Fact]
		public void AnAutosaveKnowsItWasMadeAtTheEndOfTheTurn()
		{
			RemasterExtras extras = new RemasterExtras { World = 3, AtTurnEnd = true };
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.True(loaded.AtTurnEnd);
			Assert.Equal(3, loaded.World);

			loaded.WipeAll();
			Assert.False(loaded.AtTurnEnd);
		}

		[Fact]
		public void ThirdEditionFilesLoadAsSavedAfterTheRound()
		{
			RemasterExtras extras = new RemasterExtras { World = 2, AtTurnEnd = true };
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);

			// A file of the third edition ends with the world: no marker of the end of the turn.
			byte[] content = SixthEdition(flow.ToArray())[..^(RemasterExtras.ExtraStructuresBytes + RemasterExtras.ExtraKindsBytes + 1)];
			content[4] = 3;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(new MemoryStream(content)));
			Assert.Equal(2, loaded.World);
			Assert.False(loaded.AtTurnEnd);
		}

		[Fact]
		public void ExtraKindsSurviveTheFile()
		{
			RemasterExtras extras = new RemasterExtras { AtTurnEnd = true };
			extras.AssignTroopKind(3, 17, UnitKinds.Pikemen);
			extras.AssignMakingKind(42, UnitKinds.Pikemen);
			extras.AssignKeptKind(42, 1, UnitKinds.Pikemen);
			extras.AssignKindTally(3, 0, 0, 5);
			extras.AssignKindTally(7, 2, 0, -1);

			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.True(loaded.AtTurnEnd);
			Assert.Equal(UnitKinds.Pikemen, loaded.TroopKind(3, 17));
			Assert.Equal(RemasterExtras.NoKind, loaded.TroopKind(3, 16));
			Assert.Equal(UnitKinds.Pikemen, loaded.MakingKind(42));
			Assert.Equal(RemasterExtras.NoKind, loaded.KeptKind(42, 0));
			Assert.Equal(UnitKinds.Pikemen, loaded.KeptKind(42, 1));
			Assert.Equal(5, loaded.KindTally(3, 0, 0));
			Assert.Equal(-1, loaded.KindTally(7, 2, 0));

			loaded.WipeAll();
			Assert.Equal(RemasterExtras.NoKind, loaded.TroopKind(3, 17));
			Assert.Equal(0, loaded.KindTally(3, 0, 0));
		}

		[Fact]
		public void FourthEditionFilesLoadWithoutExtraKinds()
		{
			RemasterExtras extras = new RemasterExtras { World = 2, AtTurnEnd = true };
			extras.AssignTroopKind(0, 0, UnitKinds.Pikemen);
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);

			// A file of the fourth edition ends with the marker of the end of the turn.
			byte[] content = SixthEdition(flow.ToArray())[..^(RemasterExtras.ExtraStructuresBytes + RemasterExtras.ExtraKindsBytes)];
			content[4] = 4;

			RemasterExtras loaded = new RemasterExtras();
			loaded.AssignTroopKind(0, 0, UnitKinds.Pikemen);
			Assert.True(loaded.Import(new MemoryStream(content)));
			Assert.Equal(2, loaded.World);
			Assert.True(loaded.AtTurnEnd);
			Assert.Equal(RemasterExtras.NoKind, loaded.TroopKind(0, 0));
		}

		[Fact]
		public void TheCityBitsOfExtraImprovementsSurviveTheFile()
		{
			RemasterExtras extras = new RemasterExtras();
			extras.AssignExtraStructures(5, 1);
			extras.AssignMakingKind(5, unchecked((byte)-BuildingKinds.Stockade));

			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.Equal(1, loaded.ExtraStructures(5));
			Assert.Equal(0, loaded.ExtraStructures(6));
			Assert.Equal(-BuildingKinds.Stockade, (sbyte)loaded.MakingKind(5));

			loaded.WipeAll();
			Assert.Equal(0, loaded.ExtraStructures(5));
		}

		[Fact]
		public void FifthEditionFilesLoadWithoutExtraImprovements()
		{
			RemasterExtras extras = new RemasterExtras();
			extras.AssignTroopKind(1, 2, UnitKinds.Pikemen);
			extras.AssignExtraStructures(5, 1);
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);

			byte[] content = SixthEdition(flow.ToArray())[..^RemasterExtras.ExtraStructuresBytes];
			content[4] = 5;

			RemasterExtras loaded = new RemasterExtras();
			loaded.AssignExtraStructures(5, 1);
			Assert.True(loaded.Import(new MemoryStream(content)));
			Assert.Equal(UnitKinds.Pikemen, loaded.TroopKind(1, 2));
			Assert.Equal(0, loaded.ExtraStructures(5));
		}

		[Fact]
		public void UnitsBeyondTheOriginalSlotsSurviveTheFile()
		{
			RemasterExtras extras = new RemasterExtras();
			extras.AssignTroopKind(4, 200, UnitKinds.Pikemen);
			extras.AssignAutomation(4, 253, 0, SettlerAutomation.ConnectCities, 9);
			int upper = ((4 * (RemasterExtras.TroopTally - RemasterExtras.OriginalTroopTally)) + (200 - RemasterExtras.OriginalTroopTally)) *
				RemasterExtras.TroopRecordBytes;
			extras.UpperTroops[upper + 1] = 33;
			extras.UpperTroops[upper + 3] = 5;

			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);
			flow.Position = 0;

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(flow));
			Assert.Equal(UnitKinds.Pikemen, loaded.TroopKind(4, 200));
			Assert.Equal(SettlerAutomation.ConnectCities, loaded.AutomationMode(4, 253, 0));
			Assert.Equal(9, loaded.AutomationTown(4, 253, 0));
			Assert.Equal(33, loaded.UpperTroops[upper + 1]);
			Assert.Equal(5, loaded.UpperTroops[upper + 3]);

			loaded.WipeAll();
			Assert.Equal(0xff, loaded.UpperTroops[upper + 3]);
		}

		[Fact]
		public void SixthEditionFilesLoadWithEveryNewSlotEmpty()
		{
			RemasterExtras extras = new RemasterExtras { World = 2 };
			extras.AssignTroopKind(1, 2, UnitKinds.Pikemen);
			extras.AssignExtraStructures(5, 1);
			extras.UpperTroops[3] = 5;
			using MemoryStream flow = new MemoryStream();
			extras.Store(flow);

			RemasterExtras loaded = new RemasterExtras();
			Assert.True(loaded.Import(new MemoryStream(SixthEdition(flow.ToArray()))));
			Assert.Equal(2, loaded.World);
			Assert.Equal(UnitKinds.Pikemen, loaded.TroopKind(1, 2));
			Assert.Equal(1, loaded.ExtraStructures(5));
			Assert.Equal(0xff, loaded.UpperTroops[3]);
		}

		/// <summary>A file of the sixth edition (128 units per civilization, no units beyond) made from one of today.</summary>
		private static byte[] SixthEdition(byte[] seventh)
		{
			const int Units = RemasterExtras.TroopTally;
			const int Kept = RemasterExtras.OriginalTroopTally;
			List<byte> sixth = new List<byte>();
			int place = 0;

			void Take(int span)
			{
				sixth.AddRange(seventh.AsSpan(place, span).ToArray());
				place += span;
			}

			void TakeUnits(int bytesPerUnit)
			{
				for (int participant = 0; participant < RemasterExtras.ParticipantTally; participant++)
				{
					Take(Kept * bytesPerUnit);
					place += (Units - Kept) * bytesPerUnit;
				}
			}

			Take(5);
			Take(RemasterExtras.TownTally * (2 + RemasterExtras.QueueLength));
			TakeUnits(3);
			Take(2);
			TakeUnits(1);
			Take(RemasterExtras.ExtraKindsBytes - (RemasterExtras.ParticipantTally * Kept));
			Take(RemasterExtras.ExtraStructuresBytes);

			Assert.Equal(seventh.Length - RemasterExtras.UpperTroopsBytes, place);

			sixth[4] = 6;
			return sixth.ToArray();
		}

		private static City CreateTown(short owner, byte label) => new City
		{
			ParticipantIndex = owner,
			LabelIndex = label,
			ConditionMarker = 0,
		};
	}
}
