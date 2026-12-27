namespace Civ_1_5_Remastered.Core.Shared.State
{
	public sealed class UnitMemory
	{
		public const ushort Origin = 0x81d4;
		public const int TroopStride = 0xc;

		/// <summary>
		/// Unit slots of every civilization. The original had 128; a unit number still fits in one byte (0xff is "none"),
		/// and the last slot is a scratch unit the game never hands out, so a civilization can have 254 units.
		/// </summary>
		public const int TroopTally = 255;

		/// <summary>The last slot, which CreateUnit never hands out: the game draws and routes with it (it was 127).</summary>
		public const int ScratchTroop = TroopTally - 1;

		/// <summary>The unit slots of the original, the ones the saved game (.SVE) and the original memory window hold.</summary>
		public const int OriginalTroopTally = 128;

		/// <summary>The stride of a civilization in the original memory window at <see cref="Origin"/> (128 units).</summary>
		public const int OriginalParticipantStride = OriginalTroopTally * TroopStride;

		public const int ParticipantStride = TroopTally * TroopStride;

		public const int ParticipantTally = 8;

		/// <summary>Bytes of the units of all civilizations.</summary>
		public const int RecordsLength = ParticipantTally * ParticipantStride;

		public const int Status = 0;

		public const int Horizontal = 1;
		public const int Vertical = 2;

		public const int Kind = 3;

		public const int LeftoverSteps = 4;

		public const int UnusualSteps = 5;

		public const int TravelHorizontal = 6;

		public const int TravelVertical = 7;
		public const int TravelHeading = 8;

		public const int ShownToParticipants = 9;

		public const int FollowingInStack = 0xa;

		public const int BaseTown = 0xb;

		private readonly CentralProcessor processor;

		private byte[]? records;

		public UnitMemory(CentralProcessor processor)
		{
			this.processor = processor;
		}

		private byte[]? Records => this.records ??=
			(this.processor.Storage.OverlayOf(CentralProcessor.AsLinearAddress(this.processor.SegmentData.Word, Origin)) as UnitRecords)?.Content;

		/// <summary>
		/// The record of a unit, or 0xffff past the records for a slot that does not exist (such as the 0xffff of a failed
		/// CreateUnit), so that reading it gives 0xff and writing it does nothing.
		/// </summary>
		public static ushort Offset(int participantIndex, int troopIndex)
		{
			if (participantIndex < 0 || participantIndex >= ParticipantTally || troopIndex < 0 || troopIndex >= TroopTally)
			{
				return 0xffff;
			}

			return (ushort)((ParticipantStride * participantIndex) + (TroopStride * troopIndex));
		}

		/// <summary>The next unit slot after a unit, wrapping around (the original masked with 0x7f).</summary>
		public static int Wrap(int troopIndex) => ((troopIndex % TroopTally) + TroopTally) % TroopTally;

		public sbyte PullSigned(int participantIndex, int troopIndex, int offset)
		{
			return (sbyte)Pull(participantIndex, troopIndex, offset);
		}

		public byte Pull(int participantIndex, int troopIndex, int offset)
		{
			return PullAt(Offset(participantIndex, troopIndex), offset);
		}

		public void Assign(int participantIndex, int troopIndex, int offset, byte amount)
		{
			AssignAt(Offset(participantIndex, troopIndex), offset, amount);
		}

		public byte PullAt(int recordOffset, int offset)
		{
			byte[]? records = Records;
			int place = recordOffset + offset;

			return records != null && place < records.Length ? records[place] : (byte)0xff;
		}

		public void AssignAt(int recordOffset, int offset, byte amount)
		{
			byte[]? records = Records;
			int place = recordOffset + offset;

			if (records != null && place < records.Length)
			{
				records[place] = amount;
			}
		}

		public sbyte TroopKind(int participantIndex, int troopIndex)
		{
			return PullSigned(participantIndex, troopIndex, Kind);
		}

		/// <summary>The next unit in the stack, or -1. A unit number is unsigned: units 128 and up are not negative.</summary>
		public short Following(int participantIndex, int troopIndex)
		{
			byte following = Pull(participantIndex, troopIndex, FollowingInStack);

			return following == 0xff ? (short)-1 : following;
		}

		/// <summary>The next unit in the stack of the unit at a record offset, or -1.</summary>
		public short FollowingAt(int recordOffset)
		{
			byte following = PullAt(recordOffset, FollowingInStack);

			return following == 0xff ? (short)-1 : following;
		}

		public void AssignFollowing(int participantIndex, int troopIndex, byte following)
		{
			Assign(participantIndex, troopIndex, FollowingInStack, following);
		}

		public ushort KindField(int participantIndex, int troopIndex, int fieldOffset)
		{
			return UnitKindTable.Field(this.processor, TroopKind(participantIndex, troopIndex), fieldOffset);
		}

		public bool Exists(int participantIndex, int troopIndex)
		{
			return PullSigned(participantIndex, troopIndex, Kind) != -1;
		}

		public bool StandsAt(int participantIndex, int troopIndex, int horizontalLocation, int verticalLocation)
		{
			return PullSigned(participantIndex, troopIndex, Horizontal) == horizontalLocation && PullSigned(participantIndex, troopIndex, Vertical) == verticalLocation;
		}
	}
}
