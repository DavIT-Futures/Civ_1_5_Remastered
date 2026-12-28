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

		/// <summary>The land of the cities of other civilizations, see <see cref="SettlerPlanner.ForeignLand"/>.</summary>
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

			return SettlerPlanner.ForeignLand(own, foreign);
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
