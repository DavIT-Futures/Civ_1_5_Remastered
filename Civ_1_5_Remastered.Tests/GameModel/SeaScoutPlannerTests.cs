using System.Drawing;
using Civ_1_5_Remastered.GameModel.Rules;

namespace Civ_1_5_Remastered.Tests.GameModel
{
	public class SeaScoutPlannerTests
	{
		[Fact]
		public void ReachableWaterStopsAtLandAndStartsFromACoastalCity()
		{
			FakeCitySiteMap map = new FakeCitySiteMap();

			// A wall of land from top to bottom closes the sea west of column 20 (no wrapping on this map).
			map.AddLand(1, 20, 0, 1, MapRules.Height);
			map.AddLand(2, 10, 10, 3, 3);
			Point city = new Point(12, 11);

			Dictionary<Point, int> water = SeaScoutPlanner.ReachableWater(map, city, false);

			Assert.Equal(0, water[city]);
			Assert.Equal(1, water[new Point(13, 11)]);
			Assert.False(water.ContainsKey(new Point(11, 11)));
			Assert.False(water.ContainsKey(new Point(21, 11)));
			Assert.True(water.ContainsKey(new Point(0, 0)));
		}

		[Fact]
		public void ReachableWaterWrapsAroundTheWorld()
		{
			FakeCitySiteMap map = new FakeCitySiteMap();
			map.AddLand(1, 20, 0, 1, MapRules.Height);

			Dictionary<Point, int> water = SeaScoutPlanner.ReachableWater(map, new Point(10, 10), true);

			Assert.True(water.ContainsKey(new Point(21, 10)));
			Assert.Equal(11, water[new Point(MapRules.Width - 1, 10)]);
		}

		[Fact]
		public void FrontierIsTheNearestWaterNextToUnseenTiles()
		{
			FakeCitySiteMap map = new FakeCitySiteMap();
			Point ship = new Point(40, 25);
			Dictionary<Point, int> water = SeaScoutPlanner.ReachableWater(map, ship, true);

			bool Seen(int column, int row) => column < 45;

			Point? frontier = SeaScoutPlanner.Frontier(Seen, water, ship);

			Assert.NotNull(frontier);
			Assert.Equal(44, frontier!.Value.X);
			Assert.Null(SeaScoutPlanner.Frontier((column, row) => true, water, ship));
		}

		[Fact]
		public void NewWorldIsSeenUnsettledLandNearestAHarbour()
		{
			FakeCitySiteMap map = new FakeCitySiteMap();
			map.AddLand(1, 10, 10, 9, 9);
			map.AddLand(2, 30, 12, 8, 8);
			map.AddLand(3, 50, 12, 8, 8);
			Point harbour = new Point(18, 14);
			Point[] cities = { harbour };
			Dictionary<Point, int> water = SeaScoutPlanner.ReachableWater(map, new Point(25, 14), true);

			bool Seen(int column, int row) => column < 40;

			NewWorldVoyage? voyage = SeaScoutPlanner.FindNewWorld(map, Seen, water, new HashSet<int> { 1 }, cities, cities);

			Assert.NotNull(voyage);
			Assert.Equal(2, voyage!.Value.Continent);
			Assert.Equal(harbour, voyage.Value.Harbour);
			Assert.True(CitySitePlanner.Distance(voyage.Value.Site, voyage.Value.Landing) == 1);
			Assert.Equal(MapRules.OceanTerrain, map.Terrain(voyage.Value.Landing.X, voyage.Value.Landing.Y));

			// Once a city stands (or a settler walks) there, the next new world is the unseen one: none yet.
			Assert.Null(SeaScoutPlanner.FindNewWorld(map, Seen, water, new HashSet<int> { 1, 2 }, cities, cities));
			Assert.Equal(3, SeaScoutPlanner.FindNewWorld(map, (column, row) => true, water, new HashSet<int> { 1, 2 }, cities, cities)!.Value.Continent);
		}

		[Fact]
		public void NoNewWorldWithoutAHarbourOnTheScoutsSea()
		{
			FakeCitySiteMap map = new FakeCitySiteMap();
			map.AddLand(1, 10, 10, 9, 9);
			map.AddLand(2, 30, 12, 8, 8);
			Point inland = new Point(14, 14);
			Dictionary<Point, int> water = SeaScoutPlanner.ReachableWater(map, new Point(25, 14), true);

			Assert.Null(SeaScoutPlanner.FindNewWorld(map, (column, row) => true, water, new HashSet<int> { 1 }, new[] { inland }, new[] { inland }));
		}
	}
}
