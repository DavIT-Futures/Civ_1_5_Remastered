using System;
using System.Collections.Generic;
using System.Drawing;
using Civ_1_5_Remastered.GameModel.State;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	/// <summary>Decides where automated settlers work. Pure logic, independent of the game engine.</summary>
	public static class SettlerPlanner
	{
		public const int Desert = 0;
		public const int Plains = 1;
		public const int Grassland = 2;
		public const int Forest = 3;
		public const int Hills = 4;
		public const int Mountains = 5;
		public const int Swamp = 8;
		public const int Jungle = 9;
		public const int River = 11;

		public const int CityBit = 0x01;
		public const int IrrigationBit = 0x02;
		public const int MineBit = 0x04;
		public const int RoadBit = 0x08;
		public const int RailroadBit = 0x10;
		public const int PollutionBit = 0x40;

		private const int PollutionPriority = 100;
		private const int TerrainPriority = 60;
		private const int ConnectRoadPriority = 50;
		private const int ConnectRailPriority = 40;
		private const int RoadPriority = 30;
		private const int ImproveRailPriority = 20;
		private const int RoadsFirstBonus = 30;
		private const int DistancePenalty = 3;
		private const int ImpassableCost = 1000;

		public static SettlerWork DesiredWork(SettlerAutomation mode, ISettlerMap map, int horizontalLocation, int verticalLocation,
			bool knowsBridge, bool knowsRailroad, bool onConnectionPath)
		{
			int terrain = map.Terrain(horizontalLocation, verticalLocation);
			int improvements = map.Improvements(horizontalLocation, verticalLocation);

			if (terrain == MapRules.OceanTerrain)
			{
				return SettlerWork.None;
			}

			bool improve = mode is SettlerAutomation.ImproveAll or SettlerAutomation.ImproveKeepExisting;

			if ((improvements & PollutionBit) != 0 && (improve || mode == SettlerAutomation.CleanPollution))
			{
				return SettlerWork.CleanPollution;
			}

			if (mode == SettlerAutomation.ConnectCities)
			{
				return onConnectionPath ? RoadOrRailroad(terrain, improvements, knowsBridge, knowsRailroad) : SettlerWork.None;
			}

			if (improve && (improvements & (CityBit | RoadBit)) == 0 && terrain is Grassland or Plains)
			{
				// Food tiles: road first (quick and +1 trade), irrigation afterwards.
				return SettlerWork.Road;
			}

			if (improve && (improvements & CityBit) == 0)
			{
				SettlerWork wanted = WantedTerrainWork(map, terrain, horizontalLocation, verticalLocation);
				bool developed = (improvements & (IrrigationBit | MineBit)) != 0;
				bool done = (wanted == SettlerWork.Irrigate && (improvements & IrrigationBit) != 0) ||
					(wanted == SettlerWork.Mine && (improvements & MineBit) != 0);

				if (wanted != SettlerWork.None && !done && (mode == SettlerAutomation.ImproveAll || !developed))
				{
					return wanted;
				}
			}

			if (mode == SettlerAutomation.RoadsAndRailroads)
			{
				return RoadsAndRailroadsWork(map, terrain, improvements, horizontalLocation, verticalLocation, knowsRailroad);
			}

			if ((mode == SettlerAutomation.RoadsOnly || improve) && (improvements & RoadBit) == 0 &&
				(GainsFromRoad(terrain) || (terrain == Swamp && map.HasSpecialResource(horizontalLocation, verticalLocation))))
			{
				return SettlerWork.Road;
			}

			// Railroads last: they take longest, so roads and irrigation come first.
			if (improve && knowsRailroad && (improvements & (RoadBit | RailroadBit | CityBit)) == RoadBit)
			{
				return SettlerWork.Railroad;
			}

			return SettlerWork.None;
		}

		public static int Priority(SettlerWork work, SettlerAutomation mode) => work switch
		{
			SettlerWork.CleanPollution => PollutionPriority,
			SettlerWork.Irrigate or SettlerWork.Mine => TerrainPriority,
			SettlerWork.Road => mode is SettlerAutomation.ConnectCities or SettlerAutomation.RoadsOnly or SettlerAutomation.RoadsAndRailroads ? ConnectRoadPriority : RoadPriority,
			SettlerWork.Railroad => mode is SettlerAutomation.ImproveAll or SettlerAutomation.ImproveKeepExisting ? ImproveRailPriority : ConnectRailPriority,
			_ => 0,
		};

		/// <summary>
		/// A settler standing on grassland, plains, desert or a river (once bridges are known) without a road
		/// builds the road first: it takes very little time there and the settler is already on the spot.
		/// </summary>
		public static bool QuickRoadHere(SettlerAutomation mode, ISettlerMap map, Point settler, bool knowsBridge)
		{
			if (mode is not (SettlerAutomation.RoadsOnly or SettlerAutomation.RoadsAndRailroads or SettlerAutomation.ImproveAll or
				SettlerAutomation.ImproveKeepExisting or SettlerAutomation.ConnectCities))
			{
				return false;
			}

			int improvements = map.Improvements(settler.X, settler.Y);

			if ((improvements & (RoadBit | CityBit)) != 0)
			{
				return false;
			}

			int terrain = map.Terrain(settler.X, settler.Y);

			return terrain is Grassland or Plains or Desert || (terrain == River && knowsBridge);
		}

		/// <summary>Grassland and river tiles that yield a shield: the others of their kind yield none.</summary>
		public static bool HasGrasslandShield(int horizontalLocation, int verticalLocation) =>
			(((7 * horizontalLocation) + (11 * verticalLocation)) & 2) == 0;

		/// <summary>
		/// Order in which improving settlers develop the land around a city: grassland with a shield first,
		/// then plains, then grassland without a shield, then everything else.
		/// </summary>
		public static int TileBonus(SettlerAutomation mode, ISettlerMap map, Point tile)
		{
			if (mode is not (SettlerAutomation.ImproveAll or SettlerAutomation.ImproveKeepExisting))
			{
				return 0;
			}

			return map.Terrain(tile.X, tile.Y) switch
			{
				Grassland => HasGrasslandShield(tile.X, tile.Y) ? 15 : 5,
				Plains => 10,
				_ => 0,
			};
		}

		/// <summary>Tiles of the 21-tile working area of a city.</summary>
		public static IEnumerable<Point> CityArea(Point city)
		{
			for (int vertical = -2; vertical <= 2; vertical++)
			{
				for (int horizontal = -2; horizontal <= 2; horizontal++)
				{
					if (Math.Abs(horizontal) == 2 && Math.Abs(vertical) == 2)
					{
						continue;
					}

					int row = city.Y + vertical;

					if (row < 0 || row >= MapRules.Height)
					{
						continue;
					}

					yield return new Point(Wrap(city.X + horizontal), row);
				}
			}
		}

		/// <summary>
		/// Land of foreign cities, where automated settlers neither go nor work: the city tiles themselves and
		/// the tiles of their working area. A tile that lies in the area of both one of our cities and a foreign
		/// city counts as ours only when our city is strictly nearer.
		/// </summary>
		public static HashSet<Point> ForeignLand(IReadOnlyList<Point> ownCities, IReadOnlyList<Point> foreignCities)
		{
			HashSet<Point> land = new HashSet<Point>();

			foreach (Point foreign in foreignCities)
			{
				land.Add(foreign);

				foreach (Point tile in CityArea(foreign))
				{
					int foreignDistance = Distance(tile, foreign);
					bool ours = false;

					foreach (Point own in ownCities)
					{
						if (Distance(tile, own) < foreignDistance)
						{
							ours = true;
							break;
						}
					}

					if (!ours)
					{
						land.Add(tile);
					}
				}
			}

			return land;
		}

		public static int Distance(Point first, Point second)
		{
			int horizontal = Math.Abs(first.X - second.X);
			horizontal = Math.Min(horizontal, MapRules.Width - horizontal);

			return Math.Max(horizontal, Math.Abs(first.Y - second.Y));
		}

		/// <summary>
		/// Picks the tile an automated settler should work on next.
		/// </summary>
		/// <returns>The tile and the work to do there, or <c>null</c> when there is nothing left to do.</returns>
		public static (Point Tile, SettlerWork Work)? Plan(SettlerAutomation mode, ISettlerMap map, Point settler, IReadOnlyList<Point> cities,
			ICollection<Point> reserved, bool knowsBridge, bool knowsRailroad, ICollection<Point>? connectionPath = null,
			ICollection<Point>? foreignLand = null)
		{
			int continent = map.Continent(settler.X, settler.Y);
			HashSet<Point> candidates = new HashSet<Point>();

			if (mode == SettlerAutomation.ConnectCities)
			{
				foreach (Point tile in connectionPath ?? ConnectionPath(map, cities, continent, knowsBridge, knowsRailroad))
				{
					candidates.Add(tile);
				}
			}
			else
			{
				foreach (Point city in cities)
				{
					if (map.Continent(city.X, city.Y) != continent)
					{
						continue;
					}

					foreach (Point tile in CityArea(city))
					{
						candidates.Add(tile);
					}
				}
			}

			if (foreignLand != null)
			{
				candidates.ExceptWith(foreignLand);
			}

			if (candidates.Contains(settler) && QuickRoadHere(mode, map, settler, knowsBridge) &&
				DesiredWork(mode, map, settler.X, settler.Y, knowsBridge, knowsRailroad, mode == SettlerAutomation.ConnectCities) != SettlerWork.CleanPollution)
			{
				return (settler, SettlerWork.Road);
			}

			List<(Point Tile, SettlerWork Work, int Score, int Distance)> choices = new List<(Point Tile, SettlerWork Work, int Score, int Distance)>();

			foreach (Point tile in candidates)
			{
				if (map.Continent(tile.X, tile.Y) != continent || (tile != settler && reserved.Contains(tile)))
				{
					continue;
				}

				SettlerWork work = DesiredWork(mode, map, tile.X, tile.Y, knowsBridge, knowsRailroad, mode == SettlerAutomation.ConnectCities);

				if (work == SettlerWork.None)
				{
					continue;
				}

				int distance = Distance(settler, tile);
				choices.Add((tile, work, Priority(work, mode) + TileBonus(mode, map, tile) - (DistancePenalty * distance), distance));
			}

			// Best score first, the nearer tile among equal scores.
			choices.Sort((first, second) => first.Score != second.Score ? second.Score.CompareTo(first.Score) : first.Distance.CompareTo(second.Distance));

			foreach ((Point tile, SettlerWork work, int _, int _) in choices)
			{
				if (foreignLand == null || foreignLand.Count == 0 || ReachableAvoiding(map, settler, tile, foreignLand))
				{
					return (tile, work);
				}
			}

			return null;
		}

		/// <summary>
		/// Whether a settler can walk over land from <paramref name="start"/> to <paramref name="goal"/>
		/// without stepping on any of the <paramref name="avoided"/> tiles (the land of foreign cities).
		/// </summary>
		public static bool ReachableAvoiding(ISettlerMap map, Point start, Point goal, ICollection<Point> avoided)
		{
			if (start == goal)
			{
				return true;
			}

			int StepCost(Point from, Point to) =>
				(to != goal && avoided.Contains(to)) || map.Terrain(to.X, to.Y) == MapRules.OceanTerrain ? GotoPathfinder.Impassable : 1;

			return GotoPathfinder.FindRoute(start, goal, StepCost).Count > 0;
		}

		/// <summary>
		/// Picks the next work of a computer settler that develops the land of its civilization: irrigation,
		/// mines and roads on the tiles around its cities (as "improve everything") and the roads (later railroads)
		/// that connect those cities. Nearby work comes first; <paramref name="roadsFirst"/> favours the roads
		/// between cities, so that some settlers keep building them while others farm.
		/// </summary>
		/// <returns>The tile and the work to do there, or <c>null</c> when there is nothing to do on this continent.</returns>
		public static (Point Tile, SettlerWork Work)? PlanComputer(ISettlerMap map, Point settler, IReadOnlyList<Point> cities,
			ICollection<Point> reserved, bool knowsBridge, bool knowsRailroad, IEnumerable<Point> connectionPath, bool roadsFirst)
		{
			Dictionary<Point, (SettlerWork Work, int Priority)> candidates = ComputerCandidates(map, map.Continent(settler.X, settler.Y), cities,
				knowsBridge, knowsRailroad, connectionPath, roadsFirst);

			if (candidates.TryGetValue(settler, out (SettlerWork Work, int Priority) here) && here.Work != SettlerWork.CleanPollution &&
				QuickRoadHere(SettlerAutomation.ImproveAll, map, settler, knowsBridge))
			{
				return (settler, SettlerWork.Road);
			}

			(Point Tile, SettlerWork Work)? best = null;
			int bestScore = int.MinValue;
			int bestDistance = int.MaxValue;

			foreach (KeyValuePair<Point, (SettlerWork Work, int Priority)> candidate in candidates)
			{
				Point tile = candidate.Key;

				if (tile != settler && reserved.Contains(tile))
				{
					continue;
				}

				int distance = Distance(settler, tile);
				int score = candidate.Value.Priority - (DistancePenalty * distance);

				if (score > bestScore || (score == bestScore && distance < bestDistance))
				{
					best = (tile, candidate.Value.Work);
					bestScore = score;
					bestDistance = distance;
				}
			}

			return best;
		}

		/// <summary>Tiles of the city's land (the city itself not counted) with irrigation or a mine.</summary>
		public static int DevelopedTiles(ISettlerMap map, Point city)
		{
			int developed = 0;

			foreach (Point tile in CityArea(city))
			{
				int improvements = map.Improvements(tile.X, tile.Y);
				int work = improvements & (IrrigationBit | MineBit);

				// Both bits together mark a fortress, not farmland.
				if ((improvements & CityBit) == 0 && (work == IrrigationBit || work == MineBit))
				{
					developed++;
				}
			}

			return developed;
		}

		/// <summary>How many tiles around the city still wait for a computer settler.</summary>
		public static int ComputerWorkAround(ISettlerMap map, Point city, bool knowsBridge, bool knowsRailroad) =>
			ComputerCandidates(map, map.Continent(city.X, city.Y), new[] { city }, knowsBridge, knowsRailroad, Array.Empty<Point>(), false).Count;

		/// <summary>
		/// Tiles of the road network that links the cities of one continent: a minimum spanning tree
		/// of the cities, each edge following the cheapest land route (existing roads and rails are preferred).
		/// </summary>
		public static List<Point> ConnectionPath(ISettlerMap map, IReadOnlyList<Point> cities, int continent, bool knowsBridge, bool knowsRailroad)
		{
			List<Point> local = new List<Point>();

			foreach (Point city in cities)
			{
				if (map.Continent(city.X, city.Y) == continent)
				{
					local.Add(city);
				}
			}

			List<Point> path = new List<Point>();

			if (local.Count < 2)
			{
				return path;
			}

			bool[] joined = new bool[local.Count];
			joined[0] = true;

			for (int added = 1; added < local.Count; added++)
			{
				int from = -1;
				int to = -1;
				int shortest = int.MaxValue;

				for (int first = 0; first < local.Count; first++)
				{
					if (!joined[first])
					{
						continue;
					}

					for (int second = 0; second < local.Count; second++)
					{
						if (joined[second])
						{
							continue;
						}

						int distance = Distance(local[first], local[second]);

						if (distance < shortest)
						{
							shortest = distance;
							from = first;
							to = second;
						}
					}
				}

				joined[to] = true;

				foreach (Point tile in FindRoute(map, local[from], local[to], continent, knowsBridge))
				{
					path.Add(tile);
				}
			}

			return path;
		}

		/// <summary>Cheapest land route between two tiles (A*), both ends included; empty when there is none.</summary>
		public static List<Point> FindRoute(ISettlerMap map, Point start, Point goal, int continent, bool knowsBridge)
		{
			Dictionary<Point, int> cost = new Dictionary<Point, int> { [start] = 0 };
			Dictionary<Point, Point> previous = new Dictionary<Point, Point>();
			PriorityQueue<Point, int> open = new PriorityQueue<Point, int>();
			open.Enqueue(start, 0);

			while (open.TryDequeue(out Point current, out _))
			{
				if (current == goal)
				{
					break;
				}

				for (int vertical = -1; vertical <= 1; vertical++)
				{
					for (int horizontal = -1; horizontal <= 1; horizontal++)
					{
						if (horizontal == 0 && vertical == 0)
						{
							continue;
						}

						int row = current.Y + vertical;

						if (row < 0 || row >= MapRules.Height)
						{
							continue;
						}

						Point next = new Point(Wrap(current.X + horizontal), row);

						if (map.Continent(next.X, next.Y) != continent)
						{
							continue;
						}

						int step = StepCost(map, next, knowsBridge);

						if (step >= ImpassableCost)
						{
							continue;
						}

						int total = cost[current] + step;

						if (!cost.TryGetValue(next, out int known) || total < known)
						{
							cost[next] = total;
							previous[next] = current;
							open.Enqueue(next, total + (2 * Distance(next, goal)));
						}
					}
				}
			}

			List<Point> route = new List<Point>();

			if (!cost.ContainsKey(goal))
			{
				return route;
			}

			for (Point tile = goal; ; tile = previous[tile])
			{
				route.Add(tile);

				if (tile == start)
				{
					break;
				}
			}

			route.Reverse();
			return route;
		}

		private static Dictionary<Point, (SettlerWork Work, int Priority)> ComputerCandidates(ISettlerMap map, int continent, IReadOnlyList<Point> cities,
			bool knowsBridge, bool knowsRailroad, IEnumerable<Point> connectionPath, bool roadsFirst)
		{
			Dictionary<Point, (SettlerWork Work, int Priority)> candidates = new Dictionary<Point, (SettlerWork Work, int Priority)>();

			foreach (Point city in cities)
			{
				if (map.Continent(city.X, city.Y) != continent)
				{
					continue;
				}

				foreach (Point tile in CityArea(city))
				{
					if (map.Continent(tile.X, tile.Y) != continent || (map.Improvements(tile.X, tile.Y) & CityBit) != 0)
					{
						continue;
					}

					SettlerWork work = DesiredWork(SettlerAutomation.ImproveAll, map, tile.X, tile.Y, knowsBridge, knowsRailroad, false);

					// Computer settlers lay railroads only on the routes between their cities.
					if (work != SettlerWork.None && work != SettlerWork.Railroad)
					{
						candidates[tile] = (work, Priority(work, SettlerAutomation.ImproveAll) + TileBonus(SettlerAutomation.ImproveAll, map, tile));
					}
				}
			}

			foreach (Point tile in connectionPath)
			{
				if (map.Continent(tile.X, tile.Y) != continent || (map.Improvements(tile.X, tile.Y) & CityBit) != 0)
				{
					continue;
				}

				SettlerWork work = DesiredWork(SettlerAutomation.ConnectCities, map, tile.X, tile.Y, knowsBridge, knowsRailroad, true);

				if (work == SettlerWork.None)
				{
					continue;
				}

				int priority = Priority(work, SettlerAutomation.ConnectCities) + (roadsFirst ? RoadsFirstBonus : 0);

				if (!candidates.TryGetValue(tile, out (SettlerWork Work, int Priority) known) || known.Priority < priority)
				{
					candidates[tile] = (work, priority);
				}
			}

			return candidates;
		}

		/// <summary>
		/// "Roads and railroads only": a road on every tile that gains trade from it (and on swamp with oil),
		/// then, once Railroad is known, a railroad on every tile around the cities that has a road.
		/// Irrigation, mines and pollution are left alone.
		/// </summary>
		private static SettlerWork RoadsAndRailroadsWork(ISettlerMap map, int terrain, int improvements, int horizontalLocation, int verticalLocation,
			bool knowsRailroad)
		{
			if ((improvements & CityBit) != 0)
			{
				return SettlerWork.None;
			}

			if ((improvements & RoadBit) == 0)
			{
				return GainsFromRoad(terrain) || (terrain == Swamp && map.HasSpecialResource(horizontalLocation, verticalLocation))
					? SettlerWork.Road
					: SettlerWork.None;
			}

			return knowsRailroad && (improvements & RailroadBit) == 0 ? SettlerWork.Railroad : SettlerWork.None;
		}

		private static SettlerWork RoadOrRailroad(int terrain, int improvements, bool knowsBridge, bool knowsRailroad)
		{
			if (terrain == River && !knowsBridge)
			{
				return SettlerWork.None;
			}

			if ((improvements & RoadBit) == 0)
			{
				return SettlerWork.Road;
			}

			if (knowsRailroad && (improvements & RailroadBit) == 0 && (improvements & CityBit) == 0)
			{
				return SettlerWork.Railroad;
			}

			return SettlerWork.None;
		}

		private static SettlerWork WantedTerrainWork(ISettlerMap map, int terrain, int horizontalLocation, int verticalLocation)
		{
			int irrigation = map.IrrigationEffect(terrain);
			int mining = map.MiningEffect(terrain);

			if (terrain is Jungle or Swamp)
			{
				bool special = map.HasSpecialResource(horizontalLocation, verticalLocation);

				if (terrain == Jungle && special)
				{
					// Gems: turn the jungle into forest first, the bonus becomes game (more shields).
					return mining >= 0 ? SettlerWork.Mine : SettlerWork.None;
				}

				// A swamp with oil keeps its bonus and only gets a road; otherwise drain into grassland.
				return !special && irrigation >= 0 ? SettlerWork.Irrigate : SettlerWork.None;
			}

			bool canMine = mining <= -2;
			bool canIrrigate = irrigation <= -2 && (irrigation != -2 || map.HasWater(horizontalLocation, verticalLocation));

			if (canMine && terrain is Hills or Mountains)
			{
				return SettlerWork.Mine;
			}

			if (canIrrigate)
			{
				return SettlerWork.Irrigate;
			}

			if (canMine && terrain == Desert)
			{
				return SettlerWork.Mine;
			}

			return SettlerWork.None;
		}

		private static bool GainsFromRoad(int terrain) => terrain is Desert or Plains or Grassland;

		private static int StepCost(ISettlerMap map, Point tile, bool knowsBridge)
		{
			int terrain = map.Terrain(tile.X, tile.Y);

			if (terrain == MapRules.OceanTerrain)
			{
				return ImpassableCost;
			}

			if (terrain == River && !knowsBridge)
			{
				return 40;
			}

			int improvements = map.Improvements(tile.X, tile.Y);

			if ((improvements & RailroadBit) != 0 || (improvements & CityBit) != 0)
			{
				return 1;
			}

			if ((improvements & RoadBit) != 0)
			{
				return 2;
			}

			return terrain is Desert or Plains or Grassland or River ? 4 : 7;
		}

		private static int Wrap(int horizontalLocation) => ((horizontalLocation % MapRules.Width) + MapRules.Width) % MapRules.Width;
	}
}
