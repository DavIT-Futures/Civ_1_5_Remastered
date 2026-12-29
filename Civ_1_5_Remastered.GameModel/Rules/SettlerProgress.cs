using System.Collections.Generic;
using System.Drawing;

namespace Civ_1_5_Remastered.GameModel.Rules
{
	/// <summary>
	/// Watches computer settlers on their way to a city site. Settlers that stand still for
	/// <see cref="StandStillRounds"/> rounds, or come no nearer to the site for <see cref="NoProgressRounds"/> rounds,
	/// are stuck: hemmed in by the zones of control of foreign units, or the way is closed. The site is then left alone
	/// for <see cref="BlockedRounds"/> rounds, with the sites up to <see cref="BlockedRange"/> tiles around it (the way
	/// there is the same), and the settlers do something else for <see cref="RestRounds"/> rounds: work the land, join a
	/// city. Pure logic, independent of the game engine.
	/// </summary>
	public sealed class SettlerProgress
	{
		public const int StandStillRounds = 1;
		public const int NoProgressRounds = 6;
		public const int BlockedRounds = 20;
		public const int BlockedRange = 3;
		public const int RestRounds = 8;

		private readonly Dictionary<(short Participant, short Troop), SettlerJourney> settlers = new Dictionary<(short Participant, short Troop), SettlerJourney>();
		private readonly Dictionary<(short Participant, Point Site), int> blocked = new Dictionary<(short Participant, Point Site), int>();
		private readonly Dictionary<(short Participant, short Troop), int> resting = new Dictionary<(short Participant, short Troop), int>();

		/// <summary>
		/// Notes that the settlers stand at <paramref name="here"/> on their way to <paramref name="site"/>.
		/// </summary>
		/// <returns><c>true</c> when they are stuck: the site is blocked for the civilization from now on.</returns>
		public bool Report(short participantIndex, short troopIndex, Point here, Point site, int round)
		{
			int distance = CitySitePlanner.Distance(here, site);
			(short, short) key = (participantIndex, troopIndex);

			if (!this.settlers.TryGetValue(key, out SettlerJourney? entry) || entry.Site != site || entry.Seen < round - 1)
			{
				this.settlers[key] = new SettlerJourney(site, distance, here, round);

				return false;
			}

			if (here != entry.Place)
			{
				entry.Place = here;
				entry.Moved = round;
			}

			if (distance < entry.Nearest)
			{
				entry.Nearest = distance;
				entry.Nearer = round;
			}

			entry.Seen = round;

			if (round - entry.Moved < StandStillRounds && round - entry.Nearer < NoProgressRounds)
			{
				return false;
			}

			GiveUp(participantIndex, troopIndex, site, round);

			return true;
		}

		/// <summary>
		/// The settlers cannot go on to <paramref name="site"/> at all (no step out of a zone of control): the site is
		/// blocked and they rest from now on.
		/// </summary>
		public void GiveUp(short participantIndex, short troopIndex, Point site, int round)
		{
			this.blocked[(participantIndex, site)] = round + BlockedRounds;
			this.resting[(participantIndex, troopIndex)] = round + RestRounds;
			this.settlers.Remove((participantIndex, troopIndex));
		}

		/// <summary>
		/// Sites the settlers should not choose: those blocked for the civilization and those its other settlers
		/// are walking to.
		/// </summary>
		public HashSet<Point> Avoided(short participantIndex, short troopIndex, int round)
		{
			HashSet<Point> avoided = new HashSet<Point>();

			foreach (KeyValuePair<(short Participant, Point Site), int> site in this.blocked)
			{
				if (site.Key.Participant == participantIndex && site.Value > round)
				{
					avoided.UnionWith(CitySitePlanner.Around(site.Key.Site, BlockedRange));
				}
			}

			foreach (KeyValuePair<(short Participant, short Troop), SettlerJourney> other in this.settlers)
			{
				if (other.Key.Participant == participantIndex && other.Key.Troop != troopIndex && other.Value.Seen >= round - 1)
				{
					avoided.Add(other.Value.Site);
				}
			}

			return avoided;
		}

		/// <summary>Whether the site, or one up to <see cref="BlockedRange"/> tiles away, is blocked for the civilization.</summary>
		public bool Blocked(short participantIndex, Point site, int round)
		{
			foreach (KeyValuePair<(short Participant, Point Site), int> blockedSite in this.blocked)
			{
				if (blockedSite.Key.Participant == participantIndex && blockedSite.Value > round &&
					CitySitePlanner.Distance(blockedSite.Key.Site, site) <= BlockedRange)
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>Whether the settlers got stuck lately and do other work instead of walking to a site.</summary>
		public bool Resting(short participantIndex, short troopIndex, int round) =>
			this.resting.TryGetValue((participantIndex, troopIndex), out int until) && until > round;
	}
}
