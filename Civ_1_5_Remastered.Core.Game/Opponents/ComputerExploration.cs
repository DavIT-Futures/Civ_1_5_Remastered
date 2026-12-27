using System.Collections.Generic;

namespace Civ_1_5_Remastered.Core.Game.Opponents
{
	/// <summary>
	/// Remastered sea exploration of the computer civilizations (every level): once a civilization knows how to build
	/// a Sail, it keeps at least one Sail as a scout. The scout explores the sea it can reach, and when it has
	/// discovered a new world (a landmass with no city yet) it fetches one settler from the nearest harbour and
	/// takes him there to found a city. See <see cref="SeaScoutPlanner"/>.
	/// </summary>
	internal static class ComputerExploration
	{
		public const int ScoutKind = ShipRules.Sail;

		private static (IGameEngine Owner, short Participant, int Round, NewWorldVoyage? Voyage)? planned;

		/// <summary>Switches the remastered sea exploration off, for measuring it against the original behaviour.</summary>
		public static bool Enabled { get; set; } = true;

		/// <summary>Whether the civilization knows how to build a Sail (Navigation).</summary>
		public static bool Explores(IGameEngine owner, short participantIndex) =>
			Enabled && ComputerExpansion.Controls(owner, participantIndex) &&
			owner.Advisors.PlayerKnowsTechnology(participantIndex, (short)owner.Tables.UnitKindWord(ScoutKind, UnitKindTable.Technology)) != 0;

		/// <summary>Whether the civilization may still build a Sail: it is not made obsolete yet (Magnetism).</summary>
		public static bool MayBuildScout(IGameEngine owner, short participantIndex) =>
			Explores(owner, participantIndex) &&
			owner.Advisors.PlayerKnowsTechnology(participantIndex, (short)owner.Tables.UnitKindWord(ScoutKind, 0xc)) == 0;

		/// <summary>The civilization's scout: its first Sail by unit slot (which a unit keeps all its life), or -1.</summary>
		public static short Scout(UnitMemory troops, short participantIndex)
		{
			for (short troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
			{
				if (troops.Pull(participantIndex, troopIndex, UnitMemory.Kind) == ScoutKind)
				{
					return troopIndex;
				}
			}

			return -1;
		}

		public static Point Place(UnitMemory troops, short participantIndex, short troopIndex) =>
			new Point(troops.PullSigned(participantIndex, troopIndex, UnitMemory.Horizontal), troops.PullSigned(participantIndex, troopIndex, UnitMemory.Vertical));

		public static bool Wraps(IGameEngine owner) => !EuropeMap.Played(owner.World.Extras.World);

		public static System.Func<int, int, bool> SeenBy(IGameEngine owner, short participantIndex) =>
			(horizontalLocation, verticalLocation) =>
				((sbyte)owner.World.ChartSight[horizontalLocation, verticalLocation] & (1 << participantIndex)) != 0;

		/// <summary>The water a ship reaches from <paramref name="from"/>.</summary>
		public static Dictionary<Point, int> Water(IGameEngine owner, Point from) =>
			SeaScoutPlanner.ReachableWater(GameSeaChart.Of(owner), from, Wraps(owner));

		/// <summary>Whether water next to <paramref name="from"/> (a coastal city) still borders unseen tiles.</summary>
		public static bool SeaUnexplored(IGameEngine owner, short participantIndex, Point from) =>
			SeaScoutPlanner.Frontier(SeenBy(owner, participantIndex), Water(owner, from), from) != null;

		/// <summary>
		/// The voyage of the civilization's scout to a new world it has discovered, or <c>null</c> when it has no scout
		/// or has found no free land.
		/// </summary>
		/// <remarks>
		/// Planned once per civilization and turn (the planner scans the whole map): new land seen during the turn
		/// counts from the next one.
		/// </remarks>
		public static NewWorldVoyage? Voyage(IGameEngine owner, UnitMemory troops, short participantIndex)
		{
			if (!Explores(owner, participantIndex))
			{
				return null;
			}

			if (planned is { } last && last.Owner == owner && last.Participant == participantIndex && last.Round == owner.World.RoundTally)
			{
				return last.Voyage;
			}

			NewWorldVoyage? voyage = PlanVoyage(owner, troops, participantIndex);
			planned = (owner, participantIndex, owner.World.RoundTally, voyage);

			return voyage;
		}

		/// <summary>
		/// The one settler the voyage takes: the settler already aboard the scout, else one waiting in the harbour,
		/// else the nearest settler (not a land worker) on the harbour's landmass; -1 when there is none.
		/// </summary>
		public static short VoyageSettler(IGameEngine owner, UnitMemory troops, short participantIndex, NewWorldVoyage voyage)
		{
			short scout = Scout(troops, participantIndex);
			GameCitySiteMap map = new GameCitySiteMap(owner);
			Point ship = Place(troops, participantIndex, scout);

			if (map.Terrain(ship.X, ship.Y) == MapRules.OceanTerrain)
			{
				List<short> aboard = ComputerExpansion.UnitsAt(troops, participantIndex, ship, ComputerExpansion.SettlersKind);

				if (aboard.Count > 0)
				{
					return aboard[0];
				}
			}

			int continent = map.Continent(voyage.Harbour.X, voyage.Harbour.Y);
			short nearest = -1;
			int shortest = int.MaxValue;

			for (short troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
			{
				if (troops.Pull(participantIndex, troopIndex, UnitMemory.Kind) != ComputerExpansion.SettlersKind ||
					ComputerExpansion.IsWorker(owner, troops, participantIndex, troopIndex))
				{
					continue;
				}

				Point place = Place(troops, participantIndex, troopIndex);

				if (map.Terrain(place.X, place.Y) == MapRules.OceanTerrain || map.Continent(place.X, place.Y) != continent)
				{
					continue;
				}

				int distance = CitySitePlanner.Distance(place, voyage.Harbour);

				if (distance < shortest)
				{
					shortest = distance;
					nearest = troopIndex;
				}
			}

			return nearest;
		}

		private static NewWorldVoyage? PlanVoyage(IGameEngine owner, UnitMemory troops, short participantIndex)
		{
			short scout = Scout(troops, participantIndex);

			if (scout < 0)
			{
				return null;
			}

			GameSeaChart map = GameSeaChart.Of(owner);
			HashSet<int> settled = new HashSet<int>();
			List<Point> harbours = new List<Point>();

			foreach (City town in owner.World.Towns)
			{
				if (town.ConditionMarker == 0xff)
				{
					continue;
				}

				settled.Add(map.Continent(town.Place.X, town.Place.Y));

				if (town.ParticipantIndex == participantIndex && (town.ConditionMarker & 2) != 0)
				{
					harbours.Add(town.Place);
				}
			}

			for (short troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
			{
				if (troops.Pull(participantIndex, troopIndex, UnitMemory.Kind) != ComputerExpansion.SettlersKind)
				{
					continue;
				}

				Point place = Place(troops, participantIndex, troopIndex);

				if (map.Terrain(place.X, place.Y) != MapRules.OceanTerrain)
				{
					settled.Add(map.Continent(place.X, place.Y));
				}
			}

			return SeaScoutPlanner.FindNewWorld(map, SeenBy(owner, participantIndex), Water(owner, Place(troops, participantIndex, scout)), settled,
				ComputerExpansion.Cities(owner), harbours);
		}
	}
}
