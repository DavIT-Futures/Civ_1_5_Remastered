namespace Civ_1_5_Remastered.Core.Shared.Services
{
	/// <summary>One trade route of a city: the partner city and the trade it adds each turn.</summary>
	public readonly record struct TradeRouteShare(short PartnerIndex, short Trade);
}
