using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Civ_1_5_Remastered.Core.Composition;
using Civ_1_5_Remastered.GameModel.State;
using Civ_1_5_Remastered.Tests.Solution;

namespace Civ_1_5_Remastered.Tests.Core.Game
{
	public class TreasuryOverflowTests
	{
		/// <summary>
		/// A treasury at the 16-bit limit that receives the taxes of its cities must not wrap to a
		/// negative number; it used to, and the upkeep that followed then sold the city's buildings
		/// ("can't maintain") although the treasury was full.
		/// </summary>
		[Fact]
		public async Task TaxesOnAFullTreasuryDoNotSellBuildings()
		{
			if (GameFiles.Folder == null)
			{
				return;
			}

			string? saveFile = GameFiles.Find("*.SVE").FirstOrDefault();
			if (saveFile == null)
			{
				return;
			}

			await Task.Run(() =>
			{
				using ComputerExpansionSimulation game = new ComputerExpansionSimulation(Path.GetFileName(saveFile));
				if (!game.Loaded)
				{
					return;
				}

				GameEngine engine = game.Engine;
				engine.World.ParticipantMarkers = (short)(1 << engine.World.PersonParticipantIndex);
				short humanIndex = (short)engine.World.PersonParticipantIndex;
				Player player = engine.World.Participants[humanIndex];
				if (player.RegimeKind == 0)
				{
					player.RegimeKind = 1;
				}

				for (short townIndex = 0; townIndex < engine.World.Towns.Length; townIndex++)
				{
					City town = engine.World.Towns[townIndex];
					if (town.ConditionMarker == 0xff || town.ParticipantIndex != humanIndex)
					{
						continue;
					}

					uint structures = town.Structures; // a building may be completed, none may be sold
					player.Gold = short.MaxValue;

					engine.CityOperations.HandleCity(townIndex, 0);

					Assert.True(player.Gold > 0, $"gold {player.Gold} after city {townIndex}");
					Assert.Equal(0u, structures & ~town.Structures);
				}
			});
		}
	}
}
