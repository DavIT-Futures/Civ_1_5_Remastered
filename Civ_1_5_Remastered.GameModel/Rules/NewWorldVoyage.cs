using System.Drawing;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	/// <summary>
	/// A voyage of the computer's scout ship: one settler from <see cref="Harbour"/> to <see cref="Site"/> on the
	/// landmass <see cref="Continent"/>, dropped from the water at <see cref="Landing"/>.
	/// </summary>
	public readonly record struct NewWorldVoyage(Point Site, Point Landing, Point Harbour, int Continent);
}
