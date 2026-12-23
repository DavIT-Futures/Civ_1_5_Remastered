using Civ_1_5_Remastered.Core.Engine.Session;

namespace Civ_1_5_Remastered.Tests.Core.Engine
{
	public class GameFolderCheckTests
	{
		[Fact]
		public void TheSupportedGameProgramPasses()
		{
			if (GameFiles.Folder == null)
			{
				return;
			}

			byte[] executable = File.ReadAllBytes(Path.Combine(GameFiles.Folder, GameFolderCheck.ProgramFileName));

			Assert.True(GameFolderCheck.CheckProgram(executable, out string problem), problem);
			Assert.Equal(GameFolderCheck.SupportedProgramLength, executable.Length);
		}

		[Fact]
		public void AProgramWithoutPackingIsReportedInsteadOfCrashing()
		{
			byte[] plain = new byte[0x40];
			plain[0] = (byte)'M';
			plain[1] = (byte)'Z';
			plain[0x08] = 2;

			Assert.False(GameFolderCheck.CheckProgram(plain, out string problem));
			Assert.Contains("could not be unpacked", problem);
		}

		[Fact]
		public void AFileTooShortToBeAProgramIsReportedInsteadOfCrashing()
		{
			Assert.False(GameFolderCheck.CheckProgram(new byte[4], out string problem));
			Assert.NotEmpty(problem);
		}

		[Fact]
		public void TheMessageForAnotherReleaseNamesTheSupportedOne()
		{
			string program = GameFiles.ScratchFile("CIV.EXE");
			File.WriteAllBytes(program, new byte[1234]);

			string message = GameFolderCheck.DescribeUnsupportedProgram(program, "it could not be unpacked");

			Assert.Contains("1234 bytes", message);
			Assert.Contains(GameFolderCheck.SupportedProgramLength + " bytes", message);
			Assert.Contains(GameFolderCheck.SupportedProgramHash, message);
		}
	}
}
