namespace Civ_1_5_Remastered.GameModel.State
{
	public class Player
	{
		public Player()
		{
			for (int index = 0; index < this.Relations.Length; index++)
			{
				this.Relations[index] = 0;
			}

			for (int index = 0; index < this.Landmasses.Length; index++)
			{
				this.Landmasses[index] = new PlayerContinent();
			}

			for (int index = 0; index < this.FoundScienceMarkers.Length; index++)
			{
				this.FoundScienceMarkers[index] = 0;
			}

			for (int index = 0; index < this.ScienceObtainedSince.Length; index++)
			{
				this.ScienceObtainedSince[index] = 0;
			}

			for (int index = 0; index < this.LiveTroops.Length; index++)
			{
				this.LiveTroops[index] = 0;
			}

			for (int index = 0; index < this.TroopsRuined.Length; index++)
			{
				this.TroopsRuined[index] = 0;
			}

			for (int index = 0; index < this.Troops.Length; index++)
			{
				this.Troops[index] = new Unit();
			}

			for (int index = 0; index < this.TroopsInsideMaking.Length; index++)
			{
				this.TroopsInsideMaking[index] = 0;
			}

			for (int index = 0; index < this.MissingTroops.Length; index++)
			{
				this.MissingTroops[index] = 0;
			}

			for (int index = 0; index < this.TacticalSites.Length; index++)
			{
				this.TacticalSites[index] = new StrategicLocation();
			}

			for (int index = 0; index < this.StarshipContent.Length; index++)
			{
				this.StarshipContent[index] = 0;
			}
		}

		public string Label { get; set; } = string.Empty;
		public short ChiefVisuals { get; set; } = 0;
		/// <summary>
		/// The treasury. The original game keeps it as a 16-bit value capped at 30000; the remaster has no cap.
		/// The saved game (.SVE) holds at most <see cref="ClassicGoldLimit"/>, the extras file (.EXT) the whole sum.
		/// </summary>
		public int Gold { get; set; } = 0;

		/// <summary>The largest treasury of the original game.</summary>
		public const int ClassicGoldLimit = 30000;

		/// <summary>
		/// The treasury as the original game could hold it (at most 30000): for the formulas of the original
		/// (bribes, inciting a revolt, tribute, plunder, computer purchases) that were made for that range and
		/// compute on 16 bits, and for the saved game.
		/// </summary>
		public short ClassicGold => (short)System.Math.Clamp(this.Gold, short.MinValue, ClassicGoldLimit);

		public short RegimeKind { get; set; } = 0;
		public short LevyRatio { get; set; } = 0;
		public short MartialMight { get; set; } = 0;
		public short TouchParticipantTimeLeft { get; set; } = 0;
		public short HorizontalBegin { get; set; } = 0;
		public short TownTally { get; set; } = 0;
		public short GrandTownExtent { get; set; } = 0;
		public short SoilTally { get; set; } = 0;
		public ushort[] Relations { get; set; } = new ushort[8];
		public PlayerContinent[] Landmasses { get; set; } = new PlayerContinent[16];
		public short Standing { get; set; } = 0;
		public short RunningSagaStanding { get; set; } = 0;
		public short Tally { get; set; } = 0;

		public short ResearchLevyRatio { get; set; } = 0;

		public short InquiryHeadway { get; set; } = 0;
		public short FoundScienceTally { get; set; } = 0;
		public short PresentInquiryIndex { get; set; } = 0;
		public short ComingScienceTally { get; set; } = 0;
		public ushort[] FoundScienceMarkers { get; set; } = new ushort[5];
		public short[] ScienceObtainedSince { get; set; } = new short[72];

		public short TroopTally { get; set; } = 0;

		public short ColonistTally { get; set; } = 0;
		public short[] LiveTroops { get; set; } = new short[Rules.UnitKinds.Count];
		public short[] TroopsRuined { get; set; } = new short[8];
		public Unit[] Troops { get; set; } = new Unit[256];
		public short[] TroopsInsideMaking { get; set; } = new short[Rules.UnitKinds.Count];
		public short[] MissingTroops { get; set; } = new short[Rules.UnitKinds.Count];

		public StrategicLocation[] TacticalSites { get; set; } = new StrategicLocation[16];

		public sbyte[] StarshipContent { get; set; } = new sbyte[180];

		public short StarshipInhabitants { get; set; } = 0;
		public short StarshipArrivalSeason { get; set; } = 0;
		public short StarshipLiftoffSeason { get; set; } = 0;
		public short StarshipVictoryRatio { get; set; } = 0;

		public void StopMaking(sbyte kind)
		{
			if (kind >= 0)
			{
				this.TroopsInsideMaking[kind]--;
			}
		}

		public void StartMaking(sbyte kind)
		{
			if (kind >= 0)
			{
				this.TroopsInsideMaking[kind]++;
			}
		}
	}
}
