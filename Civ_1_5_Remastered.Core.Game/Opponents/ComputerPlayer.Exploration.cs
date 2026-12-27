namespace Civ_1_5_Remastered.Core.Game.Opponents
{
	public partial class ComputerPlayer
	{
		/// <summary>
		/// Remastered scout ship of the computer (see <see cref="ComputerExploration"/>): carries the settler of a
		/// voyage to the new world, fetches him from the harbour where he waits, or else explores the sea.
		/// </summary>
		/// <returns>The order, or <c>null</c> to leave the ship to the colony ships and the original behaviour.</returns>
		private ushort? DirectScoutShip(short participantIndex, short troopIndex)
		{
			if (this.look.Kind != ComputerExploration.ScoutKind || !ComputerExploration.Explores(this.Owner, participantIndex) ||
				ComputerExploration.Scout(this.troops, participantIndex) != troopIndex)
			{
				return null;
			}

			GameCitySiteMap map = new GameCitySiteMap(this.Owner);
			Point here = new Point((short)this.look.Horizontal, (short)this.look.Vertical);
			bool atSea = map.Terrain(here.X, here.Y) == MapRules.OceanTerrain;
			System.Collections.Generic.List<short> settlers = ComputerExpansion.UnitsAt(this.troops, participantIndex, here, ComputerExpansion.SettlersKind);
			NewWorldVoyage? voyage = ComputerExploration.Voyage(this.Owner, this.troops, participantIndex);

			if (atSea && settlers.Count > 0)
			{
				if (voyage == null)
				{
					// The new world was taken meanwhile: the colony ships' rules decide where the settlers go.
					return null;
				}

				if (CitySitePlanner.Distance(here, voyage.Value.Site) <= 1)
				{
					foreach (short settler in settlers)
					{
						this.troops.Assign(participantIndex, settler, UnitMemory.Status,
							(byte)(this.troops.Pull(participantIndex, settler, UnitMemory.Status) & ~(int)UnitStatus.Sentry));
					}

					this.troops.Assign(participantIndex, troopIndex, UnitMemory.TravelHorizontal, 0xff);

					return WaitOrder;
				}

				return SailTo(participantIndex, troopIndex, here, voyage.Value.Landing);
			}

			if (voyage != null)
			{
				short settler = ComputerExploration.VoyageSettler(this.Owner, this.troops, participantIndex, voyage.Value);

				if (settler >= 0 && ComputerExploration.Place(this.troops, participantIndex, settler) == voyage.Value.Harbour)
				{
					// Leaving the harbour takes the waiting (unfortified) settler along.
					return SailTo(participantIndex, troopIndex, here, here == voyage.Value.Harbour ? voyage.Value.Landing : voyage.Value.Harbour);
				}
			}

			Point? frontier = SeaScoutPlanner.Frontier(ComputerExploration.SeenBy(this.Owner, participantIndex),
				ComputerExploration.Water(this.Owner, here), here);

			return frontier == null ? null : SailTo(participantIndex, troopIndex, here, frontier.Value);
		}

		/// <summary>
		/// One step of the scout on the shortest way over water (the computer's GoTo loses its way on long voyages),
		/// around foreign units; it waits when the way is closed.
		/// </summary>
		private ushort SailTo(short participantIndex, short troopIndex, Point here, Point target)
		{
			this.troops.Assign(participantIndex, troopIndex, UnitMemory.TravelHorizontal, 0xff);

			Point? next = SeaScoutPlanner.NextStep(GameSeaChart.Of(this.Owner), here, target, ComputerExploration.Wraps(this.Owner),
				tile => this.Owner.MapOperations.ObtainUnitAtTile(tile.X, tile.Y) != 0xffff && Search.FoundPlayer != (ushort)participantIndex);

			ushort direction = next == null ? (ushort)0 : StepTo(here, next.Value);

			return direction == 0 ? WaitOrder : direction;
		}

		/// <summary>
		/// The settler chosen for a voyage to a new world walks to the harbour and waits there, unfortified, for the
		/// scout ship.
		/// </summary>
		/// <returns>The order, or <c>null</c> when these settlers are not the ones the voyage takes.</returns>
		private ushort? PlanNewWorldSettler(short participantIndex, short troopIndex, Point here)
		{
			NewWorldVoyage? voyage = ComputerExploration.Voyage(this.Owner, this.troops, participantIndex);

			if (voyage == null || ComputerExploration.VoyageSettler(this.Owner, this.troops, participantIndex, voyage.Value) != troopIndex)
			{
				return null;
			}

			if (here != voyage.Value.Harbour)
			{
				return Travel(participantIndex, troopIndex, voyage.Value.Harbour);
			}

			this.troops.Assign(participantIndex, troopIndex, UnitMemory.TravelHorizontal, 0xff);
			this.troops.Assign(participantIndex, troopIndex, UnitMemory.Status,
				(byte)(this.troops.Pull(participantIndex, troopIndex, UnitMemory.Status) & ~(int)(UnitStatus.Fortifying | UnitStatus.Fortified | UnitStatus.Sentry)));

			return WaitOrder;
		}
	}
}
