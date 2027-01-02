using System.Reflection;
using Civ_1_5_Remastered.Core.Shared.Services;
using Civ_1_5_Remastered.Core.Shared.State;
using Civ_1_5_Remastered.GameModel.State;
using Civ_1_5_Remastered.Tests.Core.Game;

namespace Civ_1_5_Remastered.Tests.Core.UI
{
	/// <summary>
	/// The Trade Routes report (Shift+F5): what it counts for a city's routes is what the city earns with them minus
	/// what it earns without them (trade, and the gold, luxuries and science after Marketplace, Bank, Library, University),
	/// and the report draws a screen. CIV_PREVIEW=folder also saves the screen as a PNG.
	/// </summary>
	public class TradeRoutesReportTests
	{
		[Fact]
		public Task TheReportCountsWhatTheRoutesBring() => FittingSaves.OnFirstFittingSave(TimeSpan.FromMinutes(2), (game, save) =>
		{
			var engine = game.Engine;
			short person = engine.World.PersonParticipantIndex;
			engine.World.ParticipantMarkers = (short)(1 << person);

			short[] own = Enumerable.Range(0, engine.World.Towns.Length)
				.Where(index => engine.World.Towns[index].ConditionMarker != 0xff && engine.World.Towns[index].ParticipantIndex == person)
				.Select(index => (short)index).ToArray();
			short[] foreign = Enumerable.Range(0, engine.World.Towns.Length)
				.Where(index => engine.World.Towns[index].ConditionMarker != 0xff && engine.World.Towns[index].ParticipantIndex != person)
				.Select(index => (short)index).ToArray();

			if (own.Length < 3 || foreign.Length < 1)
			{
				return false;
			}

			// The first city trades with two own cities and a foreign one, a Marketplace and a Bank make the gold grow.
			City home = engine.World.Towns[own[0]];
			home.CommerceTownIndices[0] = (sbyte)own[1];
			home.CommerceTownIndices[1] = (sbyte)own[2];
			home.CommerceTownIndices[2] = (sbyte)foreign[0];
			home.Add(CityStructure.Marketplace);
			home.Add(CityStructure.Bank);

			foreach (short townIndex in own)
			{
				City town = engine.World.Towns[townIndex];
				TradeRouteYield yield = engine.CityOperations.MeasureTradeRoutes(townIndex);

				engine.CityOperations.HandleCity(townIndex, -1);
				int trade = (short)engine.Globals.CityTurn.Trade;
				int gold = (short)engine.Globals.CityTurn.Taxes;
				int luxuries = (short)engine.Globals.CityTurn.Luxuries;
				int science = (short)engine.Globals.CityTurn.Science;

				sbyte[] routes = (sbyte[])town.CommerceTownIndices.Clone();
				Assert.Equal(routes.Count(partner => partner != -1), yield.Routes.Count);

				for (int route = 0; route < 3; route++)
				{
					town.CommerceTownIndices[route] = -1;
				}

				engine.CityOperations.HandleCity(townIndex, -1);
				Array.Copy(routes, town.CommerceTownIndices, 3);

				Assert.Equal(trade - (short)engine.Globals.CityTurn.Trade, yield.Trade);

				if ((town.ConditionMarker & 1) == 0)
				{
					Assert.Equal(gold - (short)engine.Globals.CityTurn.Taxes, yield.Gold);
					Assert.Equal(luxuries - (short)engine.Globals.CityTurn.Luxuries, yield.Luxuries);
					Assert.Equal(science - (short)engine.Globals.CityTurn.Science, yield.Science);
				}
			}

			TradeRouteYield first = engine.CityOperations.MeasureTradeRoutes(own[0]);
			Assert.Equal(3, first.Routes.Count);
			Assert.True(first.Trade > 0);

			// The screen: a page is drawn, then any key closes it.
			string? output = Environment.GetEnvironmentVariable("CIV_PREVIEW");
			var display = engine.VideoCard.Displays[0];
			List<byte[]> pages = new List<byte[]>();

			game.Feeding = false;
			game.Waiting = step =>
			{
				pages.Add((byte[])display.PictureStorage.Clone());

				if (output != null)
				{
					MethodInfo saving = typeof(MapScreenPreview).GetMethod("Save", BindingFlags.NonPublic | BindingFlags.Static)!;
					saving.Invoke(null, new object[] { display, Path.Combine(output, $"trade_routes_{step}.png") });
				}

				game.StepKey = 0x1b;
			};

			lock (engine.VideoCard.Tokens)
			{
				engine.VideoCard.Tokens.Clear();
			}

			engine.Briefings.ShowTradeRoutesReport(person);
			game.Waiting = null;

			Assert.NotEmpty(pages);
			Assert.Contains(pages[0], dot => dot != pages[0][0]);

			return true;
		});
	}
}
