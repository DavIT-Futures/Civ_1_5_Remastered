using System.Drawing;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	/// <summary>A computer settler on its way to a city site, as <see cref="SettlerProgress"/> watches it.</summary>
	internal sealed class SettlerJourney
	{
		public SettlerJourney(Point site, int distance, Point place, int round)
		{
			this.Site = site;
			this.Nearest = distance;
			this.Nearer = round;
			this.Place = place;
			this.Moved = round;
			this.Seen = round;
		}

		public Point Site { get; }

		public int Nearest { get; set; }

		public int Nearer { get; set; }

		public Point Place { get; set; }

		public int Moved { get; set; }

		public int Seen { get; set; }
	}
}
