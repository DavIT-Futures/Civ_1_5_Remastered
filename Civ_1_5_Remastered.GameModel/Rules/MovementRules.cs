using System;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	public static class MovementRules
	{
		public const int WorldWidth = 80;
		public const int WorldHeight = 50;

		public static readonly (sbyte DeltaHorizontal, sbyte DeltaVertical)[] DirectionVectors = new (sbyte, sbyte)[]
		{
			(0, 0),
			(0, -1),
			(1, -1),
			(1, 0),
			(1, 1),
			(0, 1),
			(-1, 1),
			(-1, 0),
			(-1, -1)
		};

		/// <summary>
		/// Calculates additional sea movement points granted by naval world wonders.
		/// </summary>
		/// <param name="lighthouse">Whether the Great Lighthouse wonder is active.</param>
		/// <param name="magellan">Whether Magellan's Expedition wonder is active.</param>
		/// <returns>Bonus sea movement points.</returns>
		public static int SeaWonderMoves(bool lighthouse, bool magellan) => (lighthouse ? 1 : 0) + (magellan ? 1 : 0);

		/// <summary>
		/// Whether a unit of a kind is held by the zone of control of foreign units: every military unit, the extra kinds
		/// such as the Pikemen included. Only the Diplomat and the Caravan pass (before, the rule ended at the Diplomat,
		/// kind 26, and the extra kinds after it passed freely).
		/// </summary>
		/// <param name="kind">Unit kind.</param>
		/// <returns>True when the unit may not step from one tile next to a foreign unit to another.</returns>
		public static bool ObeysZoneOfControl(int kind) => UnitKinds.IsMilitary(kind);

		/// <summary>
		/// Remaster change: a human player's Caravan on a road or railroad keeps its GoTo order when it meets a foreign
		/// unit (or one comes next to it) and goes on; in the original game every unit stopped there.
		/// </summary>
		/// <param name="kind">Unit kind.</param>
		/// <param name="improvements">Improvements of the tile the unit stands on.</param>
		/// <returns>True when the GoTo order is kept.</returns>
		public static bool KeepsGotoNextToForeignUnits(int kind, int improvements) =>
			kind == UnitKinds.Caravan && (improvements & (RoadBit | RailroadRules.RailroadBit)) != 0;

		/// <summary>The road bit of the tile improvements.</summary>
		public const int RoadBit = 0x8;

		/// <summary>
		/// Wraps a horizontal map coordinate across the cylindrical world boundary.
		/// </summary>
		/// <param name="horizontal">Raw horizontal coordinate.</param>
		/// <returns>Normalized coordinate within [0, WorldWidth).</returns>
		public static int WrapHorizontal(int horizontal)
		{
			if (horizontal < 0)
			{
				return horizontal + WorldWidth;
			}

			if (horizontal >= WorldWidth)
			{
				return horizontal - WorldWidth;
			}

			return horizontal;
		}

		/// <summary>
		/// Checks whether any adjacent tile contains a unit belonging to a foreign player.
		/// </summary>
		/// <param name="horizontalLocation">Origin horizontal tile coordinate.</param>
		/// <param name="verticalLocation">Origin vertical tile coordinate.</param>
		/// <param name="participantIndex">Active player index.</param>
		/// <param name="getTileOwner">Accessor delegate resolving tile occupant ownership.</param>
		/// <returns><c>true</c> if a foreign unit is adjacent; otherwise, <c>false</c>.</returns>
		public static bool HasAdjacentForeignUnit(int horizontalLocation, int verticalLocation, short participantIndex, Func<int, int, int> getTileOwner)
		{
			for (int direction = 1; direction <= 8; direction++)
			{
				int horizontal = WrapHorizontal(horizontalLocation + DirectionVectors[direction].DeltaHorizontal);
				int vertical = verticalLocation + DirectionVectors[direction].DeltaVertical;

				int owner = getTileOwner(horizontal, vertical);
				if (owner != -1 && owner != 0xffff && owner != participantIndex)
				{
					return true;
				}
			}

			return false;
		}
	}
}
