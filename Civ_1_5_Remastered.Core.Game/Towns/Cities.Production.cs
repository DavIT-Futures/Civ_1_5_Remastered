namespace Civ_1_5_Remastered.Core.Game.Towns
{
	public partial class Cities
	{
		private ProductionStep ProduceInCity(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;

			ushort surplus = (ushort)(CityTurn.Food - ((ushort)((short)this.round.SettlerFood * (short)CityTurn.Settlers)) - (ushort)(town.TrueExtent * 2));
			town.GrainTally += (short)surplus;

			this.round.Value = (ushort)(CityTurn.Shields - CityTurn.UnitUpkeep);

			if ((town.ConditionMarker & 1) != 0)
			{
				this.round.Value = 0;
			}

			if (SpecialProjects.IsSpecialProject(town.PresentMakingIndex))
			{
				return ProductionStep.NotEnough;
			}

			town.MaterialsTally += (short)this.round.Value;

			if (town.PresentMakingIndex < 0)
			{
				return ProductionStep.Improvement;
			}

			short cost = (short)Tables.UnitCost(town.PresentMakingIndex, (short)this.round.CostFactor);

			if (town.PresentMakingIndex == ComputerExpansion.SettlersKind)
			{
				cost = (short)SettlerCatchUp.Cost(cost, ComputerExpansion.CatchesUp(this.Owner, owner));
			}

			if (cost > town.MaterialsTally)
			{
				return ProductionStep.NotEnough;
			}

			if (town.PresentMakingIndex == 0 && town.TrueExtent == 1 && this.Owner.World.HardnessTier == 0)
			{
				return ProductionStep.SettlersWait;
			}

			town.MaterialsTally -= cost;
			this.round.NewUnit = 0xffff;

			if (owner == this.Owner.World.PersonParticipantIndex || town.PresentMakingIndex != 0x1a)
			{
				this.round.NewUnit = this.Owner.UnitOperations.CreateUnit(owner, town.PresentMakingIndex, town.Place.X, town.Place.Y);
			}

			// The "first built" mark of a unit kind shares the table of technologies; an extra kind would mark a technology
			// and its replay entry would be unreadable to the original game, so extra kinds have neither.
			if (!ExtraUnitKinds.Contains(town.PresentMakingIndex) && (this.Owner.World.ScienceLeadingFoundVia[town.PresentMakingIndex] & 8) == 0)
			{
				this.Owner.UnitOperations.AttachReplayContent(6, (byte)CityTurn.Owner, (byte)town.PresentMakingIndex);
				this.Owner.World.ScienceLeadingFoundVia[town.PresentMakingIndex] |= 8;
			}

			if (town.Has(CityStructure.Barracks) && this.round.NewUnit != 0xffff)
			{
				short troopIndex = (short)this.round.NewUnit;
				this.troops.Assign(owner, troopIndex, UnitMemory.Status, (byte)(this.troops.Pull(owner, troopIndex, UnitMemory.Status) | 0x20));
			}

			// A Military Academy (remastered): a military unit starts as an elite unit, with full elite hit points.
			if (town.Has(CityStructure.MilitaryAcademy) && this.round.NewUnit != 0xffff &&
				Tables.UnitKindWord(town.PresentMakingIndex, UnitKindTable.AssaultPower) != 0)
			{
				short troopIndex = (short)this.round.NewUnit;
				this.troops.Assign(owner, troopIndex, UnitMemory.Status,
					(byte)(this.troops.Pull(owner, troopIndex, UnitMemory.Status) | (byte)UnitStatus.Veteran));
				this.Owner.World.Vitals.Assign(owner, troopIndex, town.PresentMakingIndex, 0, true);
			}

			if (this.round.NewUnit == 0xffff)
			{
				return ProductionStep.UnitBuilt;
			}

			if (town.PresentMakingIndex != 0)
			{
				return ProductionStep.UnitBuilt;
			}

			if (town.TrueExtent <= 1 && this.Owner.World.Participants[owner].TownTally <= 1)
			{
				return ProductionStep.UnitBuilt;
			}

			// A computer civilization catching up keeps its citizens: the city does not shrink for its settlers.
			if (ComputerExpansion.CatchesUp(this.Owner, owner))
			{
				return ProductionStep.UnitBuilt;
			}

			sbyte size = town.TrueExtent;
			town.TrueExtent--;

			if (size != 1)
			{
				return ProductionStep.UnitBuilt;
			}

			this.Owner.Advisors.FinalizeProduction(townIndex, (ushort)(short)town.Place.X, (ushort)(short)town.Place.Y);
			this.round.NewUnit = this.Owner.UnitOperations.CreateUnit(owner, town.PresentMakingIndex, town.Place.X, town.Place.Y);
			this.Owner.NewGameWizard.DestroyCivilization((short)CityTurn.Owner, 0);
			this.Owner.Startup.ShowMouseCursor();

			return ProductionStep.CityLost;
		}

		private void FinishUnitOfCity(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;
			short person = this.Owner.World.PersonParticipantIndex;

			if (owner == person || this.round.NewUnit == 0xffff)
			{
				town.MaterialsTally = 0;
				sbyte finished = town.PresentMakingIndex;
				bool queued = owner == person && this.round.NewUnit != 0xffff && AdvanceProductionQueue(townIndex);

				if (this.round.NewUnit == 0xffff || (finished != 0 && UnitKinds.IsMilitary(finished)))
				{
					return;
				}

				CityTurn.Again = (ushort)(queued ? 0 : 1);
				EmptyMessage()
					.City(townIndex)
					.Text(" builds ");
				this.Owner.Words.Append(Tables.UnitName(finished));
				this.Owner.Words.Append(".\n");

				if (queued)
				{
					this.Owner.Words.Append("Next: " + ProductionName(town.PresentMakingIndex) + ".\n");
				}

				Screen.DialogStyle = 3;
				this.Owner.TurnHooks.ShowDialog(TextBuffer.Address, 80, 80);
				return;
			}

			if (town.PresentMakingIndex == 0x1b)
			{
				this.round.Found = 0xffff;
				this.round.Best = 0xffff;

				for (ushort otherIndex = 0; otherIndex < 0x80; otherIndex++)
				{
					this.round.OtherCity = otherIndex;
					City other = this.Owner.World.Towns[otherIndex];

					if (other.ParticipantIndex == owner || other.ConditionMarker == 0xff || other.ParticipantIndex == person ||
						other.RootCommerce <= (short)this.round.Best)
					{
						continue;
					}

					this.round.Best = (ushort)other.RootCommerce;
					this.round.Found = this.round.OtherCity;
				}

				this.round.OtherCity = 0x80;
				this.Owner.Conquest.FoundTradeRoute(owner, (short)this.round.NewUnit, (short)this.round.Found);
			}

			if (town.PresentMakingIndex == 0x1a)
			{
				SendDiplomat(townIndex);
			}

			if (town.PresentMakingIndex == 0x19)
			{
				if (this.Owner.World.Participants[owner].LiveTroops[25] == 1)
				{
					this.Owner.World.Participants[person].TouchParticipantTimeLeft = -1;
				}
			}

			this.Owner.Computer.PickNewCityProduction(townIndex);
		}

		private void SendDiplomat(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;

			this.round.Found = 0xffff;
			this.round.Best = 0x7fff;
			this.round.Selected = 0;

			for (ushort otherIndex = 0; otherIndex < 0x80; otherIndex++)
			{
				this.round.OtherCity = otherIndex;
				City other = this.Owner.World.Towns[otherIndex];

				if (other.ParticipantIndex != this.Owner.World.PersonParticipantIndex || other.ConditionMarker == 0xff)
				{
					continue;
				}

				this.round.Value = this.Owner.Helpers.FindNearestUnit(owner, (short)this.round.NewUnit, other.Place.X, other.Place.Y);

				Search.FoundDistance = (ushort)this.Owner.Runtime.AbsoluteValue((short)((ushort)(Search.FoundDistance - 3)));

				if ((other.ConditionMarker & 0x20) != 0)
				{
					Search.FoundDistance = 3;
				}

				short best = (short)this.round.Best;
				short distance = (short)Search.FoundDistance;

				if (best < distance)
				{
					continue;
				}

				if (best == distance)
				{
					this.round.Selected = (ushort)(this.round.Selected + 1);

					if (this.Owner.Runtime.Dice.DrawInteger(this.round.Selected) != 0)
					{
						continue;
					}
				}

				short troopIndex = (short)this.round.Value;

				if (this.Owner.MapOperations.ObtainTerrainType(this.troops.PullSigned(owner, troopIndex, UnitMemory.Horizontal), this.troops.PullSigned(owner, troopIndex, UnitMemory.Vertical)) == MapRules.OceanTerrain)
				{
					continue;
				}

				this.round.Continent = this.Owner.MapOperations.ObtainContinentIdentifier(this.troops.PullSigned(owner, troopIndex, UnitMemory.Horizontal), this.troops.PullSigned(owner, troopIndex, UnitMemory.Vertical));
				if (this.Owner.MapOperations.ObtainContinentIdentifier(other.Place.X, other.Place.Y) != this.round.Continent)
				{
					continue;
				}

				if (this.round.Best == Search.FoundDistance)
				{
					this.round.Selected = 1;
				}
				else
				{
					this.round.Best = Search.FoundDistance;
				}

				this.round.Found = this.round.Value;
				this.round.Target = this.round.OtherCity;
			}

			this.round.OtherCity = 0x80;

			if ((short)this.round.Best <= 3)
			{
				if ((this.Owner.World.Participants[owner].Relations[this.Owner.World.PersonParticipantIndex] & 2) == 0)
				{
					short fromIndex = (short)this.round.Found;
					this.round.NewUnit = this.Owner.UnitOperations.CreateUnit(owner, 0x1a,
						this.troops.PullSigned(owner, fromIndex, UnitMemory.Horizontal), this.troops.PullSigned(owner, fromIndex, UnitMemory.Vertical));

					if (this.round.NewUnit != 0xffff)
					{
						short troopIndex = (short)this.round.NewUnit;
						City target = this.Owner.World.Towns[this.round.Target];
						this.troops.Assign(owner, troopIndex, UnitMemory.TravelHorizontal, (byte)(sbyte)target.Place.X);
						this.troops.Assign(owner, troopIndex, UnitMemory.TravelVertical, (byte)(sbyte)target.Place.Y);
					}

					return;
				}
			}

			town.MaterialsTally += (short)Tables.UnitCost(town.PresentMakingIndex, (short)this.round.CostFactor);
		}

		private bool CompleteImprovement(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			if (SpecialProjects.IsSpecialProject(town.PresentMakingIndex))
			{
				return false;
			}

			short owner = (short)CityTurn.Owner;

			if ((short)((short)Tables.BuildingWordAt((ushort)(-town.PresentMakingIndex * 0x1e), BuildingTable.Price) *
				(short)this.round.CostFactor) > town.MaterialsTally)
			{
				return false;
			}

			this.round.Value = (ushort)-town.PresentMakingIndex;
			short built = (short)this.round.Value;

			if (BuildingKinds.IsWonder(built))
			{
				if (this.Owner.World.MarvelTownIndex[built - 24] != -1)
				{
					this.round.Value = 0xffff;
				}
				else
				{
					this.Owner.World.MarvelTownIndex[built - 24] = townIndex;
					this.Owner.UnitOperations.AttachReplayContent(10, (byte)CityTurn.Owner, (byte)(built - 0x18));
				}
			}
			else if (TestImprovement(townIndex, built))
			{
				this.round.Value = 0xffff;
			}

			if (this.round.Value == 0xffff)
			{
				return false;
			}

			if (built == 0x29)
			{
				Message("Sensors report a\nNUCLEAR WEAPONS test\nnear ")
					.City(townIndex)
					.Text("!\n");
				this.Owner.Services.PerformSound(0x24, 0);
				this.Owner.Paper.ShowNewspaper(-1);
				this.Owner.Services.PerformSound(1, 0);
			}

			if (built < 0x16 || BuildingKinds.IsExtra(built))
			{
				uint mask = 1u << BuildingKinds.StructureBit(built);
				town.StructureMarkersLow |= (ushort)mask;
				town.StructureMarkersHigh |= (ushort)(mask >> 16);
			}

			town.MaterialsTally -= (short)((short)Tables.BuildingWord(-town.PresentMakingIndex, BuildingTable.Price) *
				(short)this.round.CostFactor);

			bool humanPlayed = this.Owner.World.IsHuman(owner);

			if (!humanPlayed && BuildingKinds.IsImprovement(built))
			{
				if (built == 1)
				{
					town.PresentMakingIndex = -2;
				}

				town.PresentMakingIndex = (sbyte)(byte)this.Owner.Advisors.PickCityProduction(owner, townIndex);

				StartMakingUnit(town, owner);

				return true;
			}

			bool queued = owner == this.Owner.World.PersonParticipantIndex && AdvanceProductionQueue(townIndex);

			if (humanPlayed)
			{
				CityTurn.Again = (ushort)(queued ? 0 : 1);
			}
			else
			{
				this.Owner.World.ChartSight[town.Place.X, town.Place.Y] = -1;
			}

			EmptyMessage()
				.City(townIndex)
				.Text(" builds\n");
			this.Owner.Words.Append(Tables.BuildingName(built));
			this.Owner.Words.Append(".\n");

			if (queued)
			{
				this.Owner.Words.Append("Next: " + ProductionName(town.PresentMakingIndex) + ".\n");
			}

			bool screen = false;

			if (owner == this.Owner.World.PersonParticipantIndex && (this.Owner.World.SessionPreferenceMarkers & 8) != 0 &&
				(built <= 0x15 || BuildingKinds.IsWonder(built)))
			{
				if ((town.ConditionMarker & 0x10) == 0 && built != 1)
				{
					screen = this.Owner.Startup.AskForDisk(1, 0) != 0;
				}
			}

			if (screen)
			{
				this.Owner.CityScene.ShowCityScreen(townIndex, (short)this.round.Value);
			}
			else
			{
				this.Owner.Paper.ShowNewspaper(townIndex);
			}

			town.MaterialsTally = 0;
			return true;
		}

		private bool TestImprovement(short townIndex, short improvement)
		{
			City town = this.Owner.World.Towns[townIndex];
			uint mask = 1u << BuildingKinds.StructureBit(improvement);

			return ((mask & town.StructureMarkersLow) | ((mask >> 16) & town.StructureMarkersHigh)) != 0;
		}

		private void BuildSpaceshipPart(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;
			short person = this.Owner.World.PersonParticipantIndex;
			short part = (short)this.round.Value;

			if (part < 0x16 || part > 0x18 || (this.Owner.World.StarshipMarkers & (1 << (owner & 0xff))) != 0)
			{
				return;
			}

			if (owner == person)
			{
				this.Owner.RocketScreen.AttachSpaceshipPart(owner, (ushort)(part - 22));
				return;
			}

			this.round.Best = this.Owner.RocketScreen.ComputeSpaceshipSuccess(owner, (short)((ushort)(part - 0x16)));

			if (this.round.Best != 0 && part < 0x18)
			{
				ushort refund = (ushort)((short)Tables.BuildingWordAt((ushort)(part * 0x1e), BuildingTable.Price) * (short)this.round.CostFactor);
				town.MaterialsTally += (short)refund;

				if (town.PresentMakingIndex <= -0x16 && town.PresentMakingIndex >= -0x18)
				{
					town.PresentMakingIndex = (sbyte)(byte)((byte)-part - 1);
				}

				this.round.Best = (ushort)(this.round.Best - 1);
			}

			bool launch;
			short success = (short)this.round.Best;

			if ((this.Owner.World.StarshipMarkers & (1 << (owner & 0xff))) != 0 || this.Owner.World.ComputerStarshipVictoryRatio < 40 || success != 0)
			{
				launch = success != 0;
			}
			else if (this.Owner.Advisors.PlayerKnowsTechnology(person, 0x28) == 0)
			{
				launch = false;
			}
			else if (this.Owner.World.ComputerStarshipVictoryRatio > 75)
			{
				launch = true;
			}
			else
			{
				Player ahead = this.Owner.World.Participants[person];
				Player computer = this.Owner.World.Participants[owner];

				if (ahead.Standing > computer.Standing)
				{
					launch = true;
				}
				else
				{
					launch = false;
					bool decided = false;

					if ((this.Owner.World.StarshipMarkers & (1 << (person & 0xff))) != 0)
					{
						short computerArrives = (short)(ushort)(computer.StarshipArrivalSeason - this.Owner.World.Season);
						short humanArrives = (short)(ushort)(ahead.StarshipArrivalSeason - this.Owner.World.Season);

						if (computerArrives <= humanArrives)
						{
							launch = true;
							decided = true;
						}
					}

					if (!decided)
					{
						launch = ((ushort)this.Owner.World.StarshipMarkers & (ushort)(1 << (byte)(((person & 0xff) + 8) & 0xff))) != 0 &&
							this.Owner.World.Participants[this.Owner.World.LiveRealms].Gold > 1000;
					}
				}
			}

			if (launch)
			{
				this.Owner.RocketScreen.FireSpaceship(owner);
			}
		}

		private void ApplyImprovement(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;
			short person = this.Owner.World.PersonParticipantIndex;
			short built = (short)this.round.Value;

			if (built == 1)
			{
				for (ushort otherIndex = 0; otherIndex < 0x80; otherIndex++)
				{
					this.round.OtherCity = otherIndex;
					City other = this.Owner.World.Towns[otherIndex];

					if (other.ParticipantIndex == owner)
					{
						other.StructureMarkersLow &= 0xfffe;
						other.StructureMarkersHigh &= 0xffff;
					}
				}

				this.round.OtherCity = 0x80;

				bool told = owner == person;

				if (!told)
				{
					told = (this.Owner.World.Participants[person].Relations[owner] & 0x40) != 0;
				}

				if (told)
				{
					this.Owner.Words.Clear();

					if (owner != person)
					{
						Message("Diplomats report:\n")
							.Style(1);
					}

					this.Owner.Words.Append(Tables.CivilizationNameAt((ushort)(owner << 1)));
					this.Owner.Words.Append(" capital\nmoved to ");
					this.Owner.Conquest.ObtainCityLabel(townIndex);
					this.Owner.Words.Append(".\n");
					Screen.DialogStyle = 5;
					this.Owner.TurnHooks.ShowDialog(TextBuffer.Address, 80, 80);

					this.Owner.World.Participants[owner].HorizontalBegin = (short)town.Place.X;
					town.StructureMarkersLow |= 1;
					town.StructureMarkersHigh |= 0;
				}
			}

			if (built == 0x26)
			{
				this.Owner.Startup.ShowMouseCursorFully();
				this.Owner.Advisors.UncoverTechnology(owner, 0);
				this.Owner.Advisors.UncoverTechnology(owner, 0);
				this.Owner.Startup.HideMouseCursorToSavedLevel();
			}

			if (built != 0x2b || owner != person)
			{
				return;
			}

			for (ushort otherIndex = 0; otherIndex < 0x80; otherIndex++)
			{
				this.round.OtherCity = otherIndex;
				City other = this.Owner.World.Towns[otherIndex];

				if (other.ConditionMarker == 0xff || other.ParticipantIndex == owner)
				{
					continue;
				}

				other.ShownExtent = other.TrueExtent;

				this.Owner.World.ChartSight[other.Place.X, other.Place.Y] |= (sbyte)(byte)(1 << (owner & 0x1f));
				this.Owner.MapOperations.KeepKnownTileImprovements(other.Place.X, other.Place.Y);
			}

			this.round.OtherCity = 0x80;
		}

		private void AdviseHumanProduction(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			short owner = (short)CityTurn.Owner;

			if (owner != this.Owner.World.PersonParticipantIndex)
			{
				return;
			}

			if ((town.ConditionMarker & 0x10) == 0)
			{
				return;
			}

			if (SpecialProjects.IsSpecialProject(town.PresentMakingIndex))
			{
				return;
			}

			if (town.MaterialsTally != 0 && (town.PresentMakingIndex >= 0 || this.round.Value != 0xffff))
			{
				return;
			}

			this.round.Value = this.Owner.Advisors.PickCityProduction(owner, townIndex);
			DrawingBox.TypefaceIndex = 2;

			if (this.round.Value == 0x63)
			{
				town.ConditionMarker &= 0xef;
				return;
			}

			CityTurn.Again = 0;

			StopMakingUnit(town, owner);
			town.PresentMakingIndex = (sbyte)(byte)this.round.Value;
			StartMakingUnit(town, owner);
		}

		private void BuyForComputerCity(short townIndex)
		{
			City town = this.Owner.World.Towns[townIndex];
			if (SpecialProjects.IsSpecialProject(town.PresentMakingIndex))
			{
				return;
			}

			short owner = (short)CityTurn.Owner;
			Player player = this.Owner.World.Participants[owner];

			if ((town.ConditionMarker & 0x10) != 0)
			{
				this.Owner.Computer.PickNewCityProduction(townIndex);
			}

			this.round.Amount = 0;

			ushort continent = this.Owner.MapOperations.ObtainContinentIdentifier((short)this.round.Horizontal, (short)this.round.Vertical);
			this.round.Approach = continent >= this.Owner.World.Participants.Length ? (ushort)0 : (ushort)this.Owner.World.Participants[continent].Landmasses[owner].Approach;
			ushort approach = this.round.Approach;

			if ((approach == 1 || approach == 2 || approach == 5) && this.round.Value != 0)
			{
				if (town.PresentMakingIndex >= 0)
				{
					if (Tables.UnitKindWord(town.PresentMakingIndex, UnitKindTable.TroopGroup) == approach)
					{
						this.round.Amount = (ushort)(player.ClassicGold / 64);
					}
				}
			}

			if (((ushort)this.Owner.World.StarshipMarkers & (ushort)(1 << (byte)(((this.Owner.World.PersonParticipantIndex & 0xff) + 8) & 0xff))) != 0)
			{
				if (-town.PresentMakingIndex >= 0x16 && -town.PresentMakingIndex <= 0x18)
				{
					this.round.Amount = (ushort)(player.ClassicGold / 128);
				}
			}

			if ((town.ConditionMarker & 1) != 0 && town.PresentMakingIndex < 0 && town.MaterialsTally != 0)
			{
				this.round.Amount = (ushort)this.Owner.Helpers.ClampValue(
					((short)Tables.BuildingWord(-town.PresentMakingIndex, BuildingTable.Price) * (short)this.round.CostFactor) -
						town.MaterialsTally,
					0, player.ClassicGold / 8);
			}

			bool unowned = (ushort)(this.Owner.MapOperations.ObtainTileOwner((short)this.round.Horizontal, (short)this.round.Vertical) + 1) == 0;

			if ((unowned || (town.ConditionMarker & 0x10) != 0) && town.PresentMakingIndex >= 0 && town.MaterialsTally != 0)
			{
				BuyShortfall(townIndex, player.Gold / 3);
			}

			if (town.PresentMakingIndex == -1 && town.MaterialsTally != 0)
			{
				BuyShortfall(townIndex, player.Gold / 3);
			}

			if (town.ConditionMarker == 0x19)
			{
				if (player.LiveTroops[25] == 0)
				{
					if (town.MaterialsTally != 0)
					{
						BuyShortfall(townIndex, player.Gold / 4);
					}
				}
			}

			if (player.ClassicGold > 2000)
			{
				this.round.Amount = (ushort)(this.round.Amount + ((ushort)(player.ClassicGold / 512)));
			}

			town.MaterialsTally += (short)this.round.Amount;
			player.Gold -= (short)((ushort)(this.round.Amount << 1));
			town.ConditionMarker &= 0xef;
		}

		private void BuyShortfall(short townIndex, int limit)
		{
			City town = this.Owner.World.Towns[townIndex];

			this.round.Amount = (ushort)this.Owner.Helpers.ClampValue(
				Tables.UnitCost(town.PresentMakingIndex, (short)this.round.CostFactor) - town.MaterialsTally,
				0, limit);
		}
	}
}
