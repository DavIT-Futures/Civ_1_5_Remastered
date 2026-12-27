namespace Civ_1_5_Remastered.Core.Game.Opponents
{
	/// <summary>
	/// The live game map for the sea scout, with the terrain read once per turn: the scout's searches over all the
	/// water of the map ask for it tens of thousands of times.
	/// </summary>
	internal sealed class GameSeaChart : ICitySiteMap
	{
		private static GameSeaChart? current;

		private readonly GameCitySiteMap map;
		private readonly int[,] terrains = new int[MapRules.Width, MapRules.Height];
		private readonly IGameEngine owner;
		private readonly int round;

		private GameSeaChart(IGameEngine owner)
		{
			this.owner = owner;
			this.round = owner.World.RoundTally;
			this.map = new GameCitySiteMap(owner);

			for (int column = 0; column < MapRules.Width; column++)
			{
				for (int row = 0; row < MapRules.Height; row++)
				{
					this.terrains[column, row] = this.map.Terrain(column, row);
				}
			}
		}

		/// <summary>The chart of this turn.</summary>
		public static GameSeaChart Of(IGameEngine owner)
		{
			if (current == null || current.owner != owner || current.round != owner.World.RoundTally)
			{
				current = new GameSeaChart(owner);
			}

			return current;
		}

		public int Terrain(int horizontalLocation, int verticalLocation) => this.terrains[horizontalLocation, verticalLocation];

		public int Continent(int horizontalLocation, int verticalLocation) => this.map.Continent(horizontalLocation, verticalLocation);

		public int LandMassSize(int horizontalLocation, int verticalLocation) => this.map.LandMassSize(horizontalLocation, verticalLocation);

		public int SiteValue(int horizontalLocation, int verticalLocation) => this.map.SiteValue(horizontalLocation, verticalLocation);

		public bool HasSpecialResource(int horizontalLocation, int verticalLocation) => this.map.HasSpecialResource(horizontalLocation, verticalLocation);

		public (int Food, int Shields, int Trade) TerrainYield(int terrain) => this.map.TerrainYield(terrain);
	}
}
