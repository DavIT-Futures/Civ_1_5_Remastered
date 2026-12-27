using System;
using System.Collections.Generic;
using System.Drawing;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	/// <summary>
	/// Where the computer's scout ship (a Sail) explores and which newly discovered land it colonizes. Pure logic,
	/// independent of the game engine.
	/// </summary>
	/// <remarks>
	/// The scout sails to the nearest water it can reach that lies next to a tile its civilization has never seen.
	/// A "new world" is a landmass the civilization has seen, on which no city stands yet and none of its settlers
	/// walks; the scout fetches one settler from the nearest own harbour and drops it at the best free coastal site.
	/// </remarks>
	public static class SeaScoutPlanner
	{
		/// <summary>Water the ship can reach from <paramref name="start"/>, with the number of steps to every tile.</summary>
		/// <remarks>The start itself may be land (a coastal city): the ship leaves it onto the water around.</remarks>
		public static Dictionary<Point, int> ReachableWater(ICitySiteMap map, Point start, bool wraps)
		{
			Dictionary<Point, int> steps = new Dictionary<Point, int> { [start] = 0 };
			Queue<Point> queue = new Queue<Point>();
			queue.Enqueue(start);

			while (queue.Count > 0)
			{
				Point tile = queue.Dequeue();
				int next = steps[tile] + 1;

				for (int vertical = -1; vertical <= 1; vertical++)
				{
					for (int horizontal = -1; horizontal <= 1; horizontal++)
					{
						if ((horizontal == 0 && vertical == 0) ||
							!MapRules.TryStep(tile.X, tile.Y, horizontal, vertical, wraps, out int column, out int row))
						{
							continue;
						}

						Point neighbour = new Point(column, row);

						if (map.Terrain(column, row) != MapRules.OceanTerrain || steps.ContainsKey(neighbour))
						{
							continue;
						}

						steps[neighbour] = next;
						queue.Enqueue(neighbour);
					}
				}
			}

			return steps;
		}

		/// <summary>
		/// The nearest reachable water (fewest steps, the ship's own tile excluded) next to a tile the civilization has
		/// not seen yet; <c>null</c> when the whole sea around has been explored.
		/// </summary>
		public static Point? Frontier(Func<int, int, bool> seen, IReadOnlyDictionary<Point, int> water, Point ship)
		{
			Point? best = null;
			int fewest = int.MaxValue;

			foreach ((Point tile, int steps) in water)
			{
				if (tile == ship || steps >= fewest || !NextToUnseen(seen, tile))
				{
					continue;
				}

				best = tile;
				fewest = steps;
			}

			return best;
		}

		/// <summary>Whether a tile within one step of <paramref name="tile"/> has not been seen.</summary>
		public static bool NextToUnseen(Func<int, int, bool> seen, Point tile)
		{
			foreach (Point next in CitySitePlanner.Around(tile, 1))
			{
				if (!seen(next.X, next.Y))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// The best free coastal site on a new world: seen land of a landmass not in <paramref name="settled"/>
		/// (landmasses where a city stands or the civilization's settlers walk), next to water the ship reaches, as
		/// close as possible to one of the <paramref name="harbours"/> (own coastal cities next to that water).
		/// </summary>
		/// <returns>The site, the water where the ship drops the settler and the harbour it fetches him from.</returns>
		public static NewWorldVoyage? FindNewWorld(ICitySiteMap map, Func<int, int, bool> seen, IReadOnlyDictionary<Point, int> water,
			ICollection<int> settled, IReadOnlyCollection<Point> cities, IReadOnlyCollection<Point> harbours)
		{
			List<Point> reachableHarbours = new List<Point>();

			foreach (Point harbour in harbours)
			{
				if (Landing(water, harbour, harbour) != null)
				{
					reachableHarbours.Add(harbour);
				}
			}

			if (reachableHarbours.Count == 0)
			{
				return null;
			}

			NewWorldVoyage? best = null;
			int bestScore = int.MinValue;

			for (int row = 0; row < MapRules.Height; row++)
			{
				for (int column = 0; column < MapRules.Width; column++)
				{
					Point tile = new Point(column, row);

					if (map.Terrain(column, row) == MapRules.OceanTerrain || !seen(column, row) || settled.Contains(map.Continent(column, row)) ||
						!CitySitePlanner.IsValidSite(map, tile, cities))
					{
						continue;
					}

					Point harbour = Nearest(reachableHarbours, tile);
					Point? landing = Landing(water, tile, harbour);

					if (landing == null)
					{
						continue;
					}

					int score = CitySitePlanner.SiteScore(map, tile) - (4 * CitySitePlanner.Distance(harbour, tile));

					if (score > bestScore)
					{
						bestScore = score;
						best = new NewWorldVoyage(tile, landing.Value, harbour, map.Continent(column, row));
					}
				}
			}

			return best;
		}

		/// <summary>
		/// The ship's next tile on the shortest way over water to <paramref name="target"/> (water or a coastal city),
		/// avoiding <paramref name="blocked"/> tiles (foreign units); <c>null</c> when no way is open.
		/// </summary>
		public static Point? NextStep(ICitySiteMap map, Point ship, Point target, bool wraps, Func<Point, bool> blocked)
		{
			Dictionary<Point, int> toTarget = ReachableWater(map, target, wraps);
			Point? best = null;
			int fewest = int.MaxValue;

			for (int vertical = -1; vertical <= 1; vertical++)
			{
				for (int horizontal = -1; horizontal <= 1; horizontal++)
				{
					if ((horizontal == 0 && vertical == 0) ||
						!MapRules.TryStep(ship.X, ship.Y, horizontal, vertical, wraps, out int column, out int row))
					{
						continue;
					}

					Point next = new Point(column, row);

					if (toTarget.TryGetValue(next, out int steps) && steps < fewest && !blocked(next))
					{
						best = next;
						fewest = steps;
					}
				}
			}

			return best;
		}

		/// <summary>Reachable water next to <paramref name="tile"/>, the one nearest <paramref name="towards"/>.</summary>
		public static Point? Landing(IReadOnlyDictionary<Point, int> water, Point tile, Point towards)
		{
			Point? best = null;

			foreach (Point next in CitySitePlanner.Around(tile, 1))
			{
				if (next != tile && water.ContainsKey(next) &&
					(best == null || CitySitePlanner.Distance(next, towards) < CitySitePlanner.Distance(best.Value, towards)))
				{
					best = next;
				}
			}

			return best;
		}

		private static Point Nearest(List<Point> places, Point tile)
		{
			Point nearest = places[0];

			foreach (Point place in places)
			{
				if (CitySitePlanner.Distance(place, tile) < CitySitePlanner.Distance(nearest, tile))
				{
					nearest = place;
				}
			}

			return nearest;
		}
	}
}
