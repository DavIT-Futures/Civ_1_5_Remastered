namespace Civ_1_5_Remastered.GameModel.State
{
	public enum CityStructure
	{
		Palace = 0,
		Barracks = 1,
		Granary = 2,
		Temple = 3,
		Marketplace = 4,
		Library = 5,
		Courthouse = 6,
		CityWalls = 7,
		Aqueduct = 8,
		Bank = 9,
		Cathedral = 10,
		University = 11,
		MassTransit = 12,
		Colosseum = 13,
		Factory = 14,
		ManufacturingPlant = 15,
		StrategicDefense = 16,
		RecyclingCenter = 17,
		PowerPlant = 18,
		HydroPlant = 19,
		NuclearPlant = 20,

		/// <summary>The remaster's Stockade (improvement 46, see Rules.BuildingKinds), on the first free city bit.</summary>
		Stockade = 24,

		/// <summary>The remaster's Military Academy (improvement 47), on the next free city bit.</summary>
		MilitaryAcademy = 25,
	}
}
