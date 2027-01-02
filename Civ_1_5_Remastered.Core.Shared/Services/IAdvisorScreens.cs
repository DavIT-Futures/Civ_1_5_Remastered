namespace Civ_1_5_Remastered.Core.Shared.Services
{
	public interface IAdvisorScreens
	{
		void ShowReportPreamble(GameText title, ushort style);

		void DrawReportPreamble(GameText title, ushort style);

		void FinishReportScreen();

		void ShowScienceReport(short participantIndex);

		void DrawUnitCountsChart(short participantIndex);

		void DrawPlayerComparisonChart(short participantIndex);

		void ShowTradeReport(short participantIndex);

		/// <summary>The remaster's Trade Routes report: each city's routes and what they bring per turn.</summary>
		void ShowTradeRoutesReport(short participantIndex);

		void ShowMilitaryReport();

		void ShowIntelligenceReport(short participantIndex);

		void ShowAttitudeReport(short participantIndex);

		void ShowWarReport(short participantIndex);

		void AffixProductionCount(short count, short total);

		void ShowCityStatusReport(short participantIndex);
	}
}
