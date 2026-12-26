using System;
using System.Collections.Generic;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	public static class UnitUpgradeRules
	{
		public const int MinimumCost = 30;

		public const int NoSuccessor = -1;

		/// <summary>The farthest a unit may stand from its own city, in tiles, and still be upgraded.</summary>
		public const int MaximumCityDistance = 3;

		/// <summary>Percent added to the price for every tile between the unit and its nearest own city.</summary>
		public const int SurchargePercentPerTile = 20;

		public const int OutOfReach = -1;

		private static readonly Dictionary<int, int> Successors = new Dictionary<int, int>
		{
			[1] = UnitKinds.Phalanx,
			[UnitKinds.Phalanx] = UnitKinds.Pikemen,
			[UnitKinds.Pikemen] = UnitKinds.Musketeers,
			[3] = 4,
			[4] = 5,
			[5] = 12,
			[6] = 10,
			[10] = 7,
			[7] = 11,
			[8] = 9,
			[9] = 13,
			[ShipRules.Trireme] = ShipRules.Sail,
			[ShipRules.Sail] = ShipRules.Transport,
			[ShipRules.Frigate] = ShipRules.Ironclad,
			[ShipRules.Ironclad] = ShipRules.Cruiser,
			[ShipRules.Cruiser] = ShipRules.Battleship,
		};

		public static int Successor(int kind) => Successors.GetValueOrDefault(kind, NoSuccessor);

		/// <summary>
		/// The last kind along the chain of upgrades that is <paramref name="available"/>, every kind before it included:
		/// a Phalanx of a civilization with Gunpowder becomes Musketeers at once, not Pikemen first.
		/// </summary>
		public static int FurthestSuccessor(int kind, Func<int, bool> available)
		{
			int furthest = NoSuccessor;

			for (int successor = Successor(kind); successor != NoSuccessor && available(successor); successor = Successor(successor))
			{
				furthest = successor;
			}

			return furthest;
		}

		/// <summary>Gold for an upgrade, from the prices of both kinds in shields.</summary>
		public static int Cost(int formerShields, int successorShields)
		{
			int missingShields = Math.Max(0, successorShields - formerShields);

			return Math.Max(MinimumCost, (missingShields * missingShields / 20) + (2 * missingShields));
		}

		/// <summary>Gold for an upgrade <paramref name="cityDistance"/> tiles away from the nearest own city (0 = in the city).</summary>
		public static int Cost(int formerShields, int successorShields, int cityDistance)
		{
			int cost = Cost(formerShields, successorShields);

			return cost + (cost * SurchargePercentPerTile * Math.Max(0, cityDistance) / 100);
		}

		/// <summary>Tiles a unit has to move to reach a tile: the longer of both steps, the map wraps east to west.</summary>
		public static int TileDistance(int firstHorizontal, int firstVertical, int secondHorizontal, int secondVertical)
		{
			int horizontalStep = Math.Abs(firstHorizontal - secondHorizontal) % MapRules.Width;

			if (horizontalStep > MapRules.Width / 2)
			{
				horizontalStep = MapRules.Width - horizontalStep;
			}

			return Math.Max(horizontalStep, Math.Abs(firstVertical - secondVertical));
		}

		/// <summary>
		/// Tiles to the nearest own city, or <see cref="OutOfReach"/> when none is within <see cref="MaximumCityDistance"/>.
		/// </summary>
		public static int CityDistance(int horizontal, int vertical, IEnumerable<(int Horizontal, int Vertical)> ownCities)
		{
			int nearest = OutOfReach;

			foreach ((int cityHorizontal, int cityVertical) in ownCities)
			{
				int distance = TileDistance(horizontal, vertical, cityHorizontal, cityVertical);

				if (distance <= MaximumCityDistance && (nearest == OutOfReach || distance < nearest))
				{
					nearest = distance;
				}
			}

			return nearest;
		}

		public static bool ComputerUpgrades(int gold, int cost) => gold >= 2 * cost;
	}
}
