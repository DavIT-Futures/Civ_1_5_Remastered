using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Game.Towns
{
	/// <summary>Filled while Cities.MeasureTradeRoutes runs a city: its routes and what they bring.</summary>
	internal sealed class RouteMeasure(short townIndex)
	{
		public short TownIndex { get; } = townIndex;

		public List<TradeRouteShare> Routes { get; } = new List<TradeRouteShare>();

		public int Gold { get; set; }

		public int Luxuries { get; set; }

		public int Science { get; set; }
	}
}
