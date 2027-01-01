using Civ_1_5_Remastered.Core.Composition;

namespace Civ_1_5_Remastered.Tests.Core
{
	public partial class SaveGameRoundTripTests
	{
		/// <summary>A treasury over 30000 comes back whole from a saved game; the .SVE itself holds 30000.</summary>
		[Fact]
		public async Task ATreasuryOverThirtyThousandSurvivesSavingAndLoading()
		{
			string? saveFile = GameFiles.Folder == null ? null : GameFiles.Find("*.SVE").FirstOrDefault();
			if (saveFile == null)
			{
				return;
			}

			string folder = Path.GetDirectoryName(GameFiles.ScratchFile("x"))!;
			string work = Path.Combine(folder, System.Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(work);
			string stem = Path.GetFileNameWithoutExtension(saveFile);
			foreach (string extension in new[] { ".SVE", ".MAP", ".HP", ".EXT" })
			{
				string original = Path.Combine(GameFiles.Folder!, stem + extension);
				if (File.Exists(original))
				{
					File.Copy(original, Path.Combine(work, stem + extension));
				}
			}

			int[] reloaded = new int[8];
			await Task.Run(() =>
			{
				GameEngine engine = new GameEngine(new SilentHost());
				engine.Processor.StandardFolder = GameFiles.Folder + Path.DirectorySeparatorChar;
				engine.PrepareMachine();
				engine.Processor.StandardFolder = work + Path.DirectorySeparatorChar;
				engine.VideoCard.ReserveScreen(2);

				Assert.True(engine.SaveLoad.LoadGameContent(stem + ".SVE"));
				engine.World.Participants[1].Gold = 123456;
				engine.World.Participants[2].Gold = 30000;
				engine.World.Participants[3].Gold = 777;
				Assert.True(engine.SaveLoad.SaveGameContent("RICHGOLD.SVE"));

				engine.World.Participants[1].Gold = 0;
				Assert.True(engine.SaveLoad.LoadGameContent("RICHGOLD.SVE"));
				for (int index = 0; index < 8; index++)
				{
					reloaded[index] = engine.World.Participants[index].Gold;
				}
			}).WaitAsync(System.TimeSpan.FromSeconds(30));

			Assert.Equal(123456, reloaded[1]);
			Assert.Equal(30000, reloaded[2]);
			Assert.Equal(777, reloaded[3]);
		}
	}
}
