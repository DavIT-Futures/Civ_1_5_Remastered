using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Game.Opponents
{
	/// <summary>
	/// Remastered expansion of the computer civilizations: where settlers found cities, how many cities and settlers
	/// a civilization wants on each difficulty level, and which ship carries colonists to other islands.
	/// </summary>
	/// <remarks>
	/// Every computer civilization chooses city sites with <see cref="CitySitePlanner"/>. From Prince up it also
	/// builds settlers with a high priority until it reaches its city target, and colonizes islands by sea when its
	/// own landmass is full. Chieftain and Warlord keep the original, mild expansion.
	/// </remarks>
	internal static class ComputerExpansion
	{
		public const int SettlersKind = 0;
		public const int SiteRange = 20;
		public const int OverseasRange = 30;
		public const short BridgeTechnology = 0x13;

		/// <summary>How many more developed tiles than citizens a city needs before settlers join it.</summary>
		public const int JoinMargin = 2;

		/// <summary>Settlers join only cities below this size, as the game allows.</summary>
		public const int MaximumJoinSize = 10;

		private const int ExpansionField = 0x32;

		/// <summary>Switches the remastered expansion off, for measuring it against the original behaviour.</summary>
		public static bool Enabled { get; set; } = true;

		/// <summary>Switches the remastered land workers off, for measuring them against the original behaviour.</summary>
		public static bool Workers { get; set; } = true;

		public static bool Controls(IGameEngine owner, short participantIndex) =>
			Enabled && participantIndex > 0 && participantIndex < 8 && !owner.World.IsHuman(participantIndex);

		/// <summary>Prince, King and Emperor: settlers get priority and islands are colonized.</summary>
		public static bool Expands(IGameEngine owner, short participantIndex) =>
			Controls(owner, participantIndex) && owner.World.HardnessTier >= 2;

		public static int CityTarget(IGameEngine owner, short participantIndex)
		{
			int target = owner.World.HardnessTier switch
			{
				2 => 10,
				3 => 16,
				_ => 24,
			};

			short trait = (short)owner.Tables.LeaderWord(owner.World.Participants[participantIndex].ChiefVisuals, ExpansionField);

			return System.Math.Max(4, target + (2 * System.Math.Clamp((int)trait, -2, 2)));
		}

		/// <summary>Whether a computer civilization catches up (see <see cref="SettlerCatchUp"/>), on every level.</summary>
		public static bool CatchesUp(IGameEngine owner, short participantIndex) =>
			Controls(owner, participantIndex) && SettlerCatchUp.Applies(owner.World.Participants[participantIndex].TownTally);

		public static int SettlerLimit(IGameEngine owner, int towns) => owner.World.HardnessTier switch
		{
			2 => 1 + (towns / 4),
			3 => 1 + (towns / 3),
			_ => 2 + (towns / 3),
		};

		/// <summary>
		/// How many settlers of a computer civilization improve the land instead of founding cities: none while it
		/// has fewer than three cities, then one for every three cities.
		/// </summary>
		public static int WorkerTarget(int towns) => !Workers || towns < 3 ? 0 : System.Math.Max(1, towns / 3);

		/// <summary>
		/// Whether the settlers are one of the civilization's land workers: the first <see cref="WorkerTarget"/> of its
		/// settlers (by unit slot, which a unit keeps all its life) work the land, the others found cities.
		/// </summary>
		public static bool IsWorker(IGameEngine owner, UnitMemory troops, short participantIndex, short troopIndex)
		{
			int wanted = WorkerTarget(owner.World.Participants[participantIndex].TownTally);
			int rank = 0;

			for (short other = 0; other < troopIndex && rank < wanted; other++)
			{
				if (troops.Pull(participantIndex, other, UnitMemory.Kind) == SettlersKind)
				{
					rank++;
				}
			}

			return rank < wanted;
		}

		/// <summary>Whether the land around the city still waits for irrigation, mines or roads.</summary>
		public static bool CityNeedsWork(IGameEngine owner, short participantIndex, Point city) =>
			SettlerPlanner.ComputerWorkAround(new GameSettlerMap(owner, owner.Tables), city,
				owner.Advisors.PlayerKnowsTechnology(participantIndex, BridgeTechnology) != 0,
				owner.Advisors.PlayerKnowsTechnology(participantIndex, RailroadRules.RailroadTechnology) != 0) >= 3;

		/// <summary>
		/// Whether settlers with nowhere to found a city may join the city: it is below size 10 and its land has at
		/// least <see cref="JoinMargin"/> more irrigated or mined tiles than the city has citizens to work them.
		/// </summary>
		public static bool ReadyToJoin(IGameEngine owner, City town) =>
			(sbyte)town.TrueExtent < MaximumJoinSize &&
			SettlerPlanner.DevelopedTiles(new GameSettlerMap(owner, owner.Tables), town.Place) >= (sbyte)town.TrueExtent + JoinMargin;

		public static List<Point> Cities(IGameEngine owner)
		{
			List<Point> cities = new List<Point>();

			foreach (City town in owner.World.Towns)
			{
				if (town.ConditionMarker != 0xff)
				{
					cities.Add(town.Place);
				}
			}

			return cities;
		}

		public static List<Point> CitiesOf(IGameEngine owner, short participantIndex)
		{
			List<Point> cities = new List<Point>();

			foreach (City town in owner.World.Towns)
			{
				if (town.ConditionMarker != 0xff && town.ParticipantIndex == participantIndex)
				{
					cities.Add(town.Place);
				}
			}

			return cities;
		}

		/// <summary>Sites already chosen by other settlers or colony ships of the civilization.</summary>
		public static HashSet<Point> Reserved(IGameEngine owner, UnitMemory troops, short participantIndex, short exceptTroop)
		{
			HashSet<Point> reserved = new HashSet<Point>();

			for (short troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
			{
				byte kind = troops.Pull(participantIndex, troopIndex, UnitMemory.Kind);
				byte travel = troops.Pull(participantIndex, troopIndex, UnitMemory.TravelHorizontal);

				if (troopIndex == exceptTroop || kind == 0xff || travel == 0xff)
				{
					continue;
				}

				Point target = new Point(travel, troops.Pull(participantIndex, troopIndex, UnitMemory.TravelVertical));

				if (kind == SettlersKind)
				{
					reserved.Add(target);
				}
				else if (ShipRules.IsCivilianShip(kind))
				{
					foreach (Point near in CitySitePlanner.Around(target, 1))
					{
						reserved.Add(near);
					}
				}
			}

			return reserved;
		}

		public static Point? SiteFrom(IGameEngine owner, UnitMemory troops, short participantIndex, short troopIndex, Point from) =>
			SiteFrom(owner, troops, participantIndex, troopIndex, from, null);

		/// <summary>The best free city site near <paramref name="from"/>, leaving out the <paramref name="avoided"/> sites too.</summary>
		public static Point? SiteFrom(IGameEngine owner, UnitMemory troops, short participantIndex, short troopIndex, Point from, IEnumerable<Point>? avoided)
		{
			HashSet<Point> reserved = Reserved(owner, troops, participantIndex, troopIndex);

			if (avoided != null)
			{
				reserved.UnionWith(avoided);
			}

			return CitySitePlanner.FindSite(new GameCitySiteMap(owner), from, Cities(owner), reserved, SiteRange, CitiesOf(owner, participantIndex));
		}

		public static Point? OverseasSiteFrom(IGameEngine owner, UnitMemory troops, short participantIndex, short troopIndex, Point harbour, int homeContinent) =>
			CitySitePlanner.FindOverseasSite(new GameCitySiteMap(owner), harbour, homeContinent, Cities(owner),
				Reserved(owner, troops, participantIndex, troopIndex), OverseasRange);

		/// <summary>The best civilian ship the civilization can build to carry colonists, or -1.</summary>
		public static int ColonyShipKind(IGameEngine owner, short participantIndex)
		{
			foreach (int kind in new[] { ShipRules.Transport, ShipRules.Sail, ShipRules.Trireme })
			{
				if (owner.Advisors.PlayerKnowsTechnology(participantIndex, (short)owner.Tables.UnitKindWord(kind, UnitKindTable.Technology)) != 0 &&
					owner.Advisors.PlayerKnowsTechnology(participantIndex, (short)owner.Tables.UnitKindWord(kind, 0xc)) == 0)
				{
					return kind;
				}
			}

			return -1;
		}

		/// <summary>Civilian ships of the civilization afloat (not those still being built).</summary>
		public static int CivilianShipsAfloat(IGameEngine owner, short participantIndex)
		{
			Player player = owner.World.Participants[participantIndex];

			return player.LiveTroops[ShipRules.Trireme] + player.LiveTroops[ShipRules.Sail] + player.LiveTroops[ShipRules.Transport];
		}

		public static int CivilianShips(IGameEngine owner, short participantIndex)
		{
			Player player = owner.World.Participants[participantIndex];
			int ships = 0;

			foreach (int kind in new[] { ShipRules.Trireme, ShipRules.Sail, ShipRules.Transport })
			{
				ships += player.LiveTroops[kind] + player.TroopsInsideMaking[kind];
			}

			return ships;
		}

		public static List<short> UnitsAt(UnitMemory troops, short participantIndex, Point place, int kind)
		{
			List<short> found = new List<short>();

			for (short troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
			{
				byte present = troops.Pull(participantIndex, troopIndex, UnitMemory.Kind);

				if (present != 0xff && (kind < 0 || present == kind) &&
					troops.PullSigned(participantIndex, troopIndex, UnitMemory.Horizontal) == place.X &&
					troops.PullSigned(participantIndex, troopIndex, UnitMemory.Vertical) == place.Y)
				{
					found.Add(troopIndex);
				}
			}

			return found;
		}

		public static bool HasDefender(IGameEngine owner, UnitMemory troops, short participantIndex, Point city)
		{
			foreach (short troopIndex in UnitsAt(troops, participantIndex, city, -1))
			{
				sbyte kind = troops.TroopKind(participantIndex, troopIndex);

				if (kind != SettlersKind && owner.Tables.UnitKindWord(kind, UnitKindTable.LandGroup) == UnitKindTable.LandUnits &&
					owner.Tables.UnitKindWord(kind, UnitKindTable.GuardPower) > 0)
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>Nearest own coastal city on the given landmass (or anywhere when <paramref name="continent"/> is -1).</summary>
		public static short NearestHarbour(IGameEngine owner, short participantIndex, Point from, int continent)
		{
			short nearest = -1;
			int shortest = int.MaxValue;

			for (short townIndex = 0; townIndex < owner.World.Towns.Length; townIndex++)
			{
				City town = owner.World.Towns[townIndex];

				if (town.ConditionMarker == 0xff || town.ParticipantIndex != participantIndex || (town.ConditionMarker & 2) == 0 ||
					(continent >= 0 && owner.MapOperations.Chart.Continent(town.Place.X, town.Place.Y) != continent))
				{
					continue;
				}

				int distance = CitySitePlanner.Distance(from, town.Place);

				if (distance < shortest)
				{
					shortest = distance;
					nearest = townIndex;
				}
			}

			return nearest;
		}
	}
}
