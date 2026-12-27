namespace Civ_1_5_Remastered.Core.Shared.State
{
	/// <summary>
	/// The units of every civilization (<see cref="UnitMemory.TroopTally"/> slots each), kept outside the memory of the
	/// original. The original memory window at <see cref="UnitMemory.Origin"/> (128 units of 8 civilizations) still shows
	/// the first 128 units of every civilization in the original layout, so the saved game reads and writes them as before.
	/// </summary>
	public sealed class UnitRecords : IMemoryOverlay
	{
		public byte[] Content { get; } = new byte[UnitMemory.RecordsLength];

		public int Length => UnitMemory.ParticipantTally * UnitMemory.OriginalParticipantStride;

		public byte Read(int place) => this.Content[Place(place)];

		public void Write(int place, byte value) => this.Content[Place(place)] = value;

		/// <summary>Empties every unit slot (kind 0xff, no stack, no orders).</summary>
		public void WipeAll()
		{
			for (int participantIndex = 0; participantIndex < UnitMemory.ParticipantTally; participantIndex++)
			{
				for (int troopIndex = 0; troopIndex < UnitMemory.TroopTally; troopIndex++)
				{
					Wipe(participantIndex, troopIndex);
				}
			}
		}

		/// <summary>Empties the slots the saved game has no room for (128 and up) of every civilization.</summary>
		public void WipeBeyondOriginal()
		{
			for (int participantIndex = 0; participantIndex < UnitMemory.ParticipantTally; participantIndex++)
			{
				for (int troopIndex = UnitMemory.OriginalTroopTally; troopIndex < UnitMemory.TroopTally; troopIndex++)
				{
					Wipe(participantIndex, troopIndex);
				}
			}
		}

		/// <summary>The unit records of a game, or null before the game set them up.</summary>
		public static UnitRecords? Of(CentralProcessor processor) =>
			processor.Storage.OverlayOf(CentralProcessor.AsLinearAddress(processor.SegmentData.Word, UnitMemory.Origin)) as UnitRecords;

		/// <summary>Copies the records of units 128 and up of every civilization, one civilization after another.</summary>
		public void CopyUpperTo(byte[] target)
		{
			int span = (UnitMemory.TroopTally - UnitMemory.OriginalTroopTally) * UnitMemory.TroopStride;

			for (int participantIndex = 0; participantIndex < UnitMemory.ParticipantTally; participantIndex++)
			{
				System.Array.Copy(this.Content, UnitMemory.Offset(participantIndex, UnitMemory.OriginalTroopTally), target, participantIndex * span, span);
			}
		}

		/// <summary>Takes back the records of units 128 and up, as <see cref="CopyUpperTo"/> gave them.</summary>
		public void CopyUpperFrom(byte[] source)
		{
			int span = (UnitMemory.TroopTally - UnitMemory.OriginalTroopTally) * UnitMemory.TroopStride;

			for (int participantIndex = 0; participantIndex < UnitMemory.ParticipantTally; participantIndex++)
			{
				System.Array.Copy(source, participantIndex * span, this.Content, UnitMemory.Offset(participantIndex, UnitMemory.OriginalTroopTally), span);
			}
		}

		private void Wipe(int participantIndex, int troopIndex)
		{
			int start = UnitMemory.Offset(participantIndex, troopIndex);

			for (int field = 0; field < UnitMemory.TroopStride; field++)
			{
				this.Content[start + field] = 0;
			}

			this.Content[start + UnitMemory.Kind] = 0xff;
			this.Content[start + UnitMemory.TravelHorizontal] = 0xff;
			this.Content[start + UnitMemory.FollowingInStack] = 0xff;
			this.Content[start + UnitMemory.BaseTown] = 0xff;
		}

		private static int Place(int originalPlace)
		{
			int participantIndex = originalPlace / UnitMemory.OriginalParticipantStride;
			int rest = originalPlace % UnitMemory.OriginalParticipantStride;

			return (participantIndex * UnitMemory.ParticipantStride) + rest;
		}
	}
}
