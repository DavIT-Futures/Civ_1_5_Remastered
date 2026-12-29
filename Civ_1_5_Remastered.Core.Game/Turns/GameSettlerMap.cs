using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Game.Turns
{
	internal sealed class GameSettlerMap : ISettlerMap
	{
		private const ushort NoTerritory = 0xffff;

		private readonly IGameEngine owner;
		private readonly GameTables tables;

		public GameSettlerMap(IGameEngine owner, GameTables tables)
		{
			this.owner = owner;
			this.tables = tables;
		}

		/// <summary>
		/// Tiles automated settlers keep away from: the territory of other civilizations, the land nearer to
		/// their cities than to ours (see <see cref="SettlerPlanner.ForeignLand"/>) and the tiles around our
		/// cities that foreign units stand on.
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

			HashSet<Point> land = new HashSet<Point>();

			// The game's own territory map: the civilization whose city works or last worked each tile. Entering
			// a developed tile of a civilization at peace asks whether to break the treaty.
			for (int row = 0; row < MapRules.Height; row++)
			{
				for (int column = 0; column < MapRules.Width; column++)
				{
					ushort holder = Territory(owner, column, row);

					if (holder != NoTerritory && holder != (ushort)participantIndex)
					{
						land.Add(new Point(column, row));
					}
				}
			}

			// Tiles nearer to a foreign city than to ours, unless the territory map gives them to us.
			foreach (Point tile in SettlerPlanner.ForeignLand(own, foreign))
			{
				if (Territory(owner, tile.X, tile.Y) != (ushort)participantIndex)
				{
					land.Add(tile);
				}
			}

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

		/// <summary>Owner of the tile on the territory map (1 to 7), or <see cref="NoTerritory"/>.</summary>
		private static ushort Territory(IGameEngine owner, int horizontalLocation, int verticalLocation)
		{
			ushort holder = owner.VideoCard.ObtainDot(2, horizontalLocation + 80, verticalLocation);

			return holder == 0 || holder >= 8 ? NoTerritory : holder;
		}
	}
}
