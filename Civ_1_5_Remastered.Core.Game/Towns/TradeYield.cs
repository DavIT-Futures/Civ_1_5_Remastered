namespace Civ_1_5_Remastered.Core.Game.Towns
{
	/// <summary>Corruption, luxuries, taxes and raw science a city makes from its trade.</summary>
	internal readonly record struct TradeYield(ushort Corruption, ushort Luxuries, ushort Taxes, ushort Science);
}
