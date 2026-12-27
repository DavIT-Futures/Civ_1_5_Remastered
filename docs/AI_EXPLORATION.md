# AI sea exploration

Status: **implemented and measured**.

Every computer civilization (every difficulty level) that knows **Navigation** keeps at least one **Sail** as its
scout. The scout explores the sea, and every new world it discovers gets one settler.

Implementation: `GameModel/Rules/SeaScoutPlanner.cs` (pure, tested), `Core.Game/Opponents/ComputerExploration.cs`
(scout, voyage, chosen settler), `ComputerPlayer.Exploration.cs` (the scout's moves and the voyage settler),
`ResearchOffice.Expansion.cs` (`ChooseExplorationProduction`), `GameSeaChart.cs` (terrain read once per turn).

## Rules

- **Scout**: the civilization's first Sail by unit slot. While it has no Sail and the sea next to a coastal city with
  a defender still borders unseen tiles, that city builds one (until Magnetism makes the Sail obsolete).
- **Exploring**: the scout sails to the nearest water it can reach (fewest steps, breadth-first search over water)
  next to a tile the civilization has never seen (`ChartSight`). It steps itself along the shortest way, around
  foreign units, because the computer's GoTo loses its way on long voyages.
- **New world**: a seen landmass on which no city stands and no settler of the civilization walks, with a free coastal
  city site next to water the scout reaches. The best site (site score minus 4 per tile from the nearest own harbour
  on that water) is chosen once per turn.
- **Voyage**: one settler is chosen (the one aboard the scout, else the nearest non-worker settler on the harbour's
  landmass) and waits in the harbour; the scout fetches him, sails to the water next to the site and wakes him; he
  steps ashore and founds the city. Then the scout explores on. When no settler can go, the harbour builds one.
- With nothing left to explore and no voyage, the Sail is left to the colony ships and the original behaviour.

## Measurement

`CIV_SIMULATE_NO_EXPLORATION=1` switches the exploration off in `ProbeSimulation`, which now also prints Sails,
landmasses with cities and the share of the map seen per civilization.

CIVIL16 (Emperor), rounds 207 -> 267:

| | Landmasses with cities (civ 1 / 2 / 5) | Map seen (civ 1 / 2 / 5 / 6) |
|---|---|---|
| Original | 2 / 2 / 1 | 27% / 7% / 9% / 8% |
| Exploration | 3 / 2 / 2 | 32% / 14% / 25% / 20% |

Three voyages landed a settler in those 60 rounds, each founding a city on a new landmass.
