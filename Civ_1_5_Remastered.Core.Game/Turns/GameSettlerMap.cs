using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Game.Turns
{
	internal sealed class GameSettlerMap : ISettlerMap
	{
		private readonly IGameEngine owner;
		private readonly GameTables tables;

		public GameSettlerMap(IGameEngine owner, GameTables tables)
		{
			this.owner = owner;
			this.tables = tables;
		}

		/// <summary>
		/// Tiles automated settlers keep away from: the land of the cities of other civilizations (see
		/// <see cref="SettlerPlanner.ForeignLand"/>) and the tiles around our cities that foreign units stand on.
		/// </summary>
		public static HashSet<Point> ForeignLand(IGameEngine owner, short participantIndex)
		{
			List<Point> own = new List<Point>();
			List<Point> foreign = new List<Point>();

			foreach (City town in owner.World.Towns)
			{
				if (town.ConditionMarker != 0xff)
				{
					(town.ParticipantIndex == participantIndex ? own : foreign).Add(town.Place);
				}
			}

			HashSet<Point> land = SettlerPlanner.ForeignLand(own, foreign);

			// Tiles around our cities taken by foreign units: the city screen marks them with a red frame.
			foreach (Point city in own)
			{
				foreach (Point tile in SettlerPlanner.CityArea(city))
				{
					ushort holder = owner.MapOperations.ObtainTileOwner(tile.X, tile.Y);

					if (holder != 0xffff && holder != (ushort)participantIndex)
					{
						land.Add(tile);
					}
				}
			}

			return land;
		}

		public int Terrain(int horizontalLocation, int verticalLocation) => this.owner.MapOperations.ObtainTerrainType(horizontalLocation, verticalLocation);

		public int Improvements(int horizontalLocation, int verticalLocation) => this.owner.MapOperations.ObtainTileImprovements(horizontalLocation, verticalLocation);

		public int Continent(int horizontalLocation, int verticalLocation) => this.owner.MapOperations.ObtainContinentIdentifier(horizontalLocation, verticalLocation);

		public bool HasSpecialResource(int horizontalLocation, int verticalLocation) =>
			this.owner.MapOperations.ContainsSpecialResource(horizontalLocation, verticalLocation) != 0;

		public bool HasWater(int horizontalLocation, int verticalLocation) => this.owner.TurnLogic.CheckCoastalTile(horizontalLocation, verticalLocation) != 0;

		public int IrrigationEffect(int terrain) => (short)this.tables.TerrainImprovementWord(terrain, TerrainImprovementTable.Irrigation);

		public int MiningEffect(int terrain) => (short)this.tables.TerrainImprovementWord(terrain, TerrainImprovementTable.Mining);
	}
}
