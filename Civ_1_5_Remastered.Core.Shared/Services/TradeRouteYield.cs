using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Shared.Services
{
	/// <summary>
	/// What the trade routes of one city bring each turn: the trade itself (before corruption), and the gold, luxuries
	/// and science it turns into once corruption, the tax rates, Marketplace, Bank, Library, University and wonders are
	/// counted (the city's yield with its routes minus its yield without them).
	/// </summary>
	public sealed record TradeRouteYield(short TownIndex, IReadOnlyList<TradeRouteShare> Routes, int Gold, int Luxuries, int Science)
	{
		public int Trade
		{
			get
			{
				int sum = 0;

				foreach (TradeRouteShare route in this.Routes)
				{
					sum += route.Trade;
				}

				return sum;
			}
		}
	}
}
