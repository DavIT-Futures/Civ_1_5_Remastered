using System.Collections.Generic;
using System.Linq;

namespace Civ_1_5_Remastered.Core.UI.Reports
{
	public partial class AdvisorScreens
	{
		private const short RoutesTop = 34;
		private const short RoutesPageEnd = 0xa8;
		private const short RoutesFooterStart = 0x94;

		/// <summary>
		/// The Trade Routes report (Shift+F5): every city with trade routes, the trade its routes add each turn and the
		/// gold, luxuries and science that trade brings after corruption, tax rates and the city's Marketplace, Bank,
		/// Library and University. Under each city its partners with the trade of each route. Cities with the most
		/// route trade first; the cities without routes are named at the end.
		/// </summary>
		public void ShowTradeRoutesReport(short participantIndex)
		{
			using var _ = this.Processor.Journal.Scope($"DisplayTradeRoutesReport({participantIndex})");

			GameText title = new GameText(0, "TRADE ROUTES");
			List<TradeRouteYield> withRoutes = new List<TradeRouteYield>();
			List<short> withoutRoutes = new List<short>();

			for (short townIndex = 0; townIndex < 0x80; townIndex++)
			{
				City town = this.Owner.World.Towns[townIndex];

				if (town.ConditionMarker == 0xff || town.ParticipantIndex != participantIndex)
				{
					continue;
				}

				TradeRouteYield yield = this.Owner.CityOperations.MeasureTradeRoutes(townIndex);

				if (yield.Routes.Count == 0)
				{
					withoutRoutes.Add(townIndex);
				}
				else
				{
					withRoutes.Add(yield);
				}
			}

			withRoutes = withRoutes.OrderByDescending(yield => yield.Trade).ToList();

			void DrawHeaders()
			{
				this.Owner.TextPainter.DrawTextToPrimaryScreen("City", 8, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Routes", 70, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Trade", 124, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Gold", 164, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Lux", 204, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Sci", 240, 26, Hues.Yellow);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("Bld", 280, 26, Hues.Yellow);
			}

			ShowReportPreamble(title, 2);
			DrawHeaders();

			int verticalLocation = RoutesTop;
			int routeCount = 0;
			int totalTrade = 0;
			int totalGold = 0;
			int totalLuxuries = 0;
			int totalScience = 0;

			foreach (TradeRouteYield yield in withRoutes)
			{
				if (verticalLocation + 16 > RoutesPageEnd)
				{
					this.Owner.Conquest.WaitForKeyPressOrMouseClick();

					DrawReportPreamble(title, 2);
					DrawHeaders();

					verticalLocation = RoutesTop;
				}

				City town = this.Owner.World.Towns[yield.TownIndex];
				bool disorder = (town.ConditionMarker & 1) != 0;

				routeCount += yield.Routes.Count;
				totalTrade += yield.Trade;
				totalGold += yield.Gold;
				totalLuxuries += yield.Luxuries;
				totalScience += yield.Science;

				EmptyMessage()
					.City(yield.TownIndex);
				this.Owner.BlockText.ShrinkTextToWidth(TextBuffer.Address, 60);
				this.Owner.TextPainter.DrawTextToPrimaryScreen(this.Owner.Words.ToString(), 8, verticalLocation, disorder ? Hues.LightRed : Hues.White);

				this.Owner.TextPainter.DrawTextToPrimaryScreen(yield.Routes.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), 84, verticalLocation, Hues.White);
				this.Owner.TextPainter.DrawTextToPrimaryScreen("+" + yield.Trade + "}", 124, verticalLocation, Hues.White);

				if (disorder)
				{
					this.Owner.TextPainter.DrawTextToPrimaryScreen("(Disorder)", 164, verticalLocation, Hues.LightRed);
				}
				else
				{
					this.Owner.TextPainter.DrawTextToPrimaryScreen("+" + yield.Gold + "$", 164, verticalLocation, Hues.Yellow);
					this.Owner.TextPainter.DrawTextToPrimaryScreen("+" + yield.Luxuries + "\\", 204, verticalLocation, Hues.White);
					this.Owner.TextPainter.DrawTextToPrimaryScreen("+" + yield.Science + "~", 240, verticalLocation, Hues.White);
				}

				this.Owner.TextPainter.DrawTextToPrimaryScreen(Buildings(town), 280, verticalLocation, Hues.LightGray);

				GameMessage partners = EmptyMessage();

				foreach (TradeRouteShare route in yield.Routes)
				{
					partners.City(route.PartnerIndex);

					if (this.Owner.World.Towns[route.PartnerIndex].ParticipantIndex != participantIndex)
					{
						partners.Text("*");
					}

					partners.Text(" +" + route.Trade + "}  ");
				}

				this.Owner.BlockText.ShrinkTextToWidth(TextBuffer.Address, 296);
				this.Owner.TextPainter.DrawTextToPrimaryScreen(this.Owner.Words.ToString(), 16, verticalLocation + 8, Hues.LightGreen);

				verticalLocation += 17;
			}

			if (verticalLocation > RoutesFooterStart)
			{
				this.Owner.Conquest.WaitForKeyPressOrMouseClick();

				DrawReportPreamble(title, 2);
				verticalLocation = RoutesTop;
			}

			this.Owner.VideoCard.RenderLine(Screen.Box, 8, (short)(verticalLocation + 1), 312, (short)(verticalLocation + 1), Hues.LightBlue);

			string totals = withRoutes.Count == 0
				? "No city has a trade route yet."
				: "Totals: " + routeCount + " routes, +" + totalTrade + "} = +" + totalGold + "$ +" + totalLuxuries + "\\ +" + totalScience + "~";
			this.Owner.TextPainter.DrawTextToPrimaryScreen(totals, 8, verticalLocation + 4, Hues.Yellow);

			if (withoutRoutes.Count > 0)
			{
				GameMessage names = Message($"No routes ({withoutRoutes.Count}): ");

				for (int index = 0; index < withoutRoutes.Count; index++)
				{
					if (index > 0)
					{
						names.Text(", ");
					}

					names.City(withoutRoutes[index]);
				}

				this.Owner.BlockText.ShrinkTextToWidth(TextBuffer.Address, 304);
				this.Owner.TextPainter.DrawTextToPrimaryScreen(this.Owner.Words.ToString(), 8, verticalLocation + 13, Hues.White);
			}

			this.Owner.TextPainter.DrawTextToPrimaryScreen("}: raw trade. $ \\ ~: after corruption, tax rates,", 8, verticalLocation + 24, Hues.LightGray);
			this.Owner.TextPainter.DrawTextToPrimaryScreen("Market, Bank, Library, University. *: foreign city", 8, verticalLocation + 32, Hues.LightGray);

			FinishReportScreen();
		}

		/// <summary>The city's buildings that multiply route trade: M(arketplace), B(ank), L(ibrary), U(niversity).</summary>
		private static string Buildings(City town)
		{
			string letters = (town.Has(CityStructure.Marketplace) ? "M" : string.Empty) +
				(town.Has(CityStructure.Bank) ? "B" : string.Empty) +
				(town.Has(CityStructure.Library) ? "L" : string.Empty) +
				(town.Has(CityStructure.University) ? "U" : string.Empty);

			return letters.Length == 0 ? "-" : letters;
		}
	}
}
