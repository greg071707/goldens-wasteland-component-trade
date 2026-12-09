using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities.Inventory;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders.Private;
using VRage.Utils;

namespace Sandbox.Game.Entities.Cube;

[MyCubeBlockType(typeof(MyObjectBuilder_Refinery))]
[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyRefinery),
	typeof(Sandbox.ModAPI.Ingame.IMyRefinery)
})]
public class MyRefinery : MyProductionBlock, Sandbox.ModAPI.IMyRefinery, Sandbox.ModAPI.IMyProductionBlock, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyProductionBlock, Sandbox.ModAPI.Ingame.IMyRefinery
{
	private class Sandbox_Game_Entities_Cube_MyRefinery<>Actor : IActivator, IActivator<MyRefinery>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyRefinery();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyRefinery CreateInstance()
		{
			return new MyRefinery();
		}

		MyRefinery IActivator<MyRefinery>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private MyRefineryDefinition m_refineryDef;

	private bool m_queueNeedsRebuild;

	private bool m_processingLock;

	private float m_actualCheckFillValue;

	private readonly List<KeyValuePair<int, MyBlueprintDefinitionBase>> m_tmpSortedBlueprints = new List<KeyValuePair<int, MyBlueprintDefinitionBase>>();

	public override bool IsTieredUpdateSupported => true;

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		UpgradeValues.Add("Productivity", 0f);
		UpgradeValues.Add("Effectiveness", 1f);
		UpgradeValues.Add("PowerEfficiency", 1f);
		base.Init(objectBuilder, cubeGrid);
		m_refineryDef = BlockDefinition as MyRefineryDefinition;
		if (InventoryAggregate.InventoryCount > 2)
		{
			FixInputOutputInventories(m_refineryDef.InputInventoryConstraint, m_refineryDef.OutputInventoryConstraint);
		}
		InputInventory.Constraint = m_refineryDef.InputInventoryConstraint;
		InputInventory.FilterItemsUsingConstraint();
		ResetActualCheckFillValue(InputInventory);
		OutputInventory.Constraint = m_refineryDef.OutputInventoryConstraint;
		OutputInventory.FilterItemsUsingConstraint();
		m_queueNeedsRebuild = true;
		m_baseIdleSound = BlockDefinition.PrimarySound;
		m_processSound = BlockDefinition.ActionSound;
		ResourceSink.RequiredInputChanged += PowerReceiver_RequiredInputChanged;
		ResourceSink.IsPoweredChanged += ResourceSink_IsPoweredChanged;
		OnUpgradeValuesChanged += () =>
		{
			SetDetailedInfoDirty();
			RaisePropertiesChanged();
		};
		SetDetailedInfoDirty();
		NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
	}

	private void ResourceSink_IsPoweredChanged()
	{
		UpdateIsWorking();
	}

	private void ResetActualCheckFillValue(MyInventory inventory)
	{
		if (m_refineryDef.InventoryFillFactorMin > inventory.VolumeFillFactor)
		{
			m_actualCheckFillValue = m_refineryDef.InventoryFillFactorMax;
		}
		else
		{
			m_actualCheckFillValue = m_refineryDef.InventoryFillFactorMin;
		}
	}

	protected override void OnBeforeInventoryRemovedFromAggregate(MyInventoryAggregate aggregate, MyInventoryBase inventory)
	{
		if (inventory == InputInventory)
		{
			InputInventory.ContentsChanged += inventory_OnContentsChanged;
		}
		else if (inventory == OutputInventory)
		{
			OutputInventory.ContentsChanged += inventory_OnContentsChanged;
		}
		base.OnBeforeInventoryRemovedFromAggregate(aggregate, inventory);
	}

	protected override void OnInventoryAddedToAggregate(MyInventoryAggregate aggregate, MyInventoryBase inventory)
	{
		base.OnInventoryAddedToAggregate(aggregate, inventory);
		if (inventory == InputInventory)
		{
			InputInventory.ContentsChanged += inventory_OnContentsChanged;
		}
		else if (inventory == OutputInventory)
		{
			OutputInventory.ContentsChanged += inventory_OnContentsChanged;
		}
	}

	/// <summary>
	/// This timer triggers only on the server, check other conditions in UpdateTimer method of MyProductionBlock class
	/// </summary>
	public override void DoUpdateTimerTick()
	{
		base.DoUpdateTimerTick();
		GetOreFromConveyorSystem();
		uint framesFromLastTrigger = GetFramesFromLastTrigger();
		UpdateProduction(framesFromLastTrigger);
		if ((bool)m_useConveyorSystem && OutputInventory.VolumeFillFactor > 0.75f)
		{
			MyGridConveyorSystem.PushAnyRequest(this, OutputInventory);
		}
	}

	private void GetOreFromConveyorSystem()
	{
		if (!m_useConveyorSystem || !IsWorking || !Enabled)
		{
			return;
		}
		MyInventory inputInventory = InputInventory;
		if (inputInventory == null)
		{
			return;
		}
		if (m_actualCheckFillValue > inputInventory.VolumeFillFactor)
		{
			MyFixedPoint? myFixedPoint = m_refineryDef.OreAmountPerPullRequest;
			if (!myFixedPoint.HasValue)
			{
				myFixedPoint = MyFixedPoint.MaxValue;
			}
			CubeGrid.GridSystems.ConveyorSystem.PullItems(inputInventory.Constraint, myFixedPoint.Value, this, inputInventory);
			if (m_actualCheckFillValue == m_refineryDef.InventoryFillFactorMin)
			{
				m_actualCheckFillValue = m_refineryDef.InventoryFillFactorMax;
			}
		}
		else if (m_actualCheckFillValue == m_refineryDef.InventoryFillFactorMax)
		{
			m_actualCheckFillValue = m_refineryDef.InventoryFillFactorMin;
		}
	}

	private void PowerReceiver_RequiredInputChanged(MyDefinitionId resourceTypeId, MyResourceSinkComponent receiver, float oldRequirement, float newRequirement)
	{
		SetDetailedInfoDirty();
	}

	private void inventory_OnContentsChanged(MyInventoryBase inv)
	{
		if (!m_processingLock && Sync.IsServer)
		{
			m_queueNeedsRebuild = true;
		}
	}

	private void RebuildQueue()
	{
		m_queueNeedsRebuild = false;
		ClearQueue(sendEvent: false);
		m_tmpSortedBlueprints.Clear();
		MyPhysicalInventoryItem[] array = InputInventory.GetItems().ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			for (int j = 0; j < m_refineryDef.BlueprintClasses.Count; j++)
			{
				foreach (MyBlueprintDefinitionBase item2 in m_refineryDef.BlueprintClasses[j])
				{
					bool flag = false;
					MyDefinitionId other = new MyDefinitionId(array[i].Content.TypeId, array[i].Content.SubtypeId);
					for (int k = 0; k < item2.Prerequisites.Length; k++)
					{
						if (item2.Prerequisites[k].Id.Equals(other))
						{
							flag = true;
							break;
						}
					}
					if (flag)
					{
						m_tmpSortedBlueprints.Add(new KeyValuePair<int, MyBlueprintDefinitionBase>(i, item2));
						break;
					}
				}
			}
		}
		for (int l = 0; l < m_tmpSortedBlueprints.Count; l++)
		{
			MyBlueprintDefinitionBase value = m_tmpSortedBlueprints[l].Value;
			MyFixedPoint myFixedPoint = MyFixedPoint.MaxValue;
			MyBlueprintDefinitionBase.Item[] prerequisites = value.Prerequisites;
			for (int m = 0; m < prerequisites.Length; m++)
			{
				MyBlueprintDefinitionBase.Item item = prerequisites[m];
				MyFixedPoint amount = array[l].Amount;
				if (amount == 0)
				{
					myFixedPoint = 0;
					break;
				}
				myFixedPoint = MyFixedPoint.Min(amount * (1f / (float)item.Amount), myFixedPoint);
			}
			if (value.Atomic)
			{
				myFixedPoint = MyFixedPoint.Floor(myFixedPoint);
			}
			if (myFixedPoint > 0 && myFixedPoint != MyFixedPoint.MaxValue)
			{
				InsertQueueItemRequest(-1, value, myFixedPoint);
			}
		}
		m_tmpSortedBlueprints.Clear();
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.AppendFormat("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(GetOperationalPowerConsumption(), detailedInfo);
		detailedInfo.AppendFormat("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_RequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
		detailedInfo.AppendFormat("\n\n");
		detailedInfo.Append(string.Concat(MyTexts.Get(MySpaceTexts.BlockPropertiesText_Productivity), " "));
		detailedInfo.Append(((UpgradeValues["Productivity"] + m_refineryDef.RefineSpeed) * 100f).ToString("F0"));
		detailedInfo.Append("%\n");
		detailedInfo.Append(string.Concat(MyTexts.Get(MySpaceTexts.BlockPropertiesText_Effectiveness), " "));
		detailedInfo.Append((UpgradeValues["Effectiveness"] * m_refineryDef.MaterialEfficiency * 100f).ToString("F0"));
		detailedInfo.Append("%\n");
		detailedInfo.Append(string.Concat(MyTexts.Get(MySpaceTexts.BlockPropertiesText_Efficiency), " "));
		detailedInfo.Append((UpgradeValues["PowerEfficiency"] * 100f).ToString("F0"));
		detailedInfo.Append("%\n\n");
		PrintUpgradeModuleInfo(detailedInfo);
	}

	private void UpdateProduction(uint framesFromLastTrigger)
	{
		int timeDelta = (int)(framesFromLastTrigger * 16);
		if (m_queueNeedsRebuild && Sync.IsServer)
		{
			RebuildQueue();
		}
		bool flag = IsWorking && !IsQueueEmpty && !OutputInventory.IsFull;
		float num = 0f;
		num = ((!flag) ? ProductionBlockDefinition.StandbyPowerConsumption : GetOperationalPowerConsumption());
		if (ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId) != num)
		{
			ResourceSink.SetRequiredInputByType(MyResourceDistributorComponent.ElectricityId, num);
		}
		if ((!ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) || ResourceSink.CurrentInputByType(MyResourceDistributorComponent.ElectricityId) < num) && !ResourceSink.IsPowerAvailable(MyResourceDistributorComponent.ElectricityId, num))
		{
			flag = false;
		}
		IsProducing = flag;
		if (IsProducing)
		{
			ProcessQueueItems(timeDelta);
		}
	}

	private void ProcessQueueItems(int timeDelta)
	{
		m_processingLock = true;
		if (Sync.IsServer)
		{
			while (!IsQueueEmpty && timeDelta > 0)
			{
				QueueItem value = TryGetFirstQueueItem().Value;
				MyFixedPoint myFixedPoint = (MyFixedPoint)((float)timeDelta * (m_refineryDef.RefineSpeed + UpgradeValues["Productivity"]) * MySession.Static.RefinerySpeedMultiplier / (value.Blueprint.BaseProductionTimeInSeconds * 1000f));
				MyBlueprintDefinitionBase.Item[] prerequisites = value.Blueprint.Prerequisites;
				for (int i = 0; i < prerequisites.Length; i++)
				{
					MyBlueprintDefinitionBase.Item item = prerequisites[i];
					MyFixedPoint itemAmount = InputInventory.GetItemAmount(item.Id);
					MyFixedPoint myFixedPoint2 = myFixedPoint * item.Amount;
					if (itemAmount < myFixedPoint2)
					{
						myFixedPoint = itemAmount * (1f / (float)item.Amount);
					}
				}
				if (myFixedPoint == 0)
				{
					m_queueNeedsRebuild = true;
					break;
				}
				timeDelta -= Math.Max(1, (int)((float)myFixedPoint * value.Blueprint.BaseProductionTimeInSeconds / m_refineryDef.RefineSpeed * 1000f));
				if (timeDelta < 0)
				{
					timeDelta = 0;
				}
				ChangeRequirementsToResults(value.Blueprint, myFixedPoint);
			}
		}
		IsProducing = !IsQueueEmpty;
		m_processingLock = false;
	}

	private void ChangeRequirementsToResults(MyBlueprintDefinitionBase queueItem, MyFixedPoint blueprintAmount)
	{
		if (m_refineryDef == null)
		{
			MyLog.Default.WriteLine("m_refineryDef shouldn't be null!!!" + this);
		}
		else
		{
			if (!Sync.IsServer || MySession.Static == null || queueItem == null || queueItem.Prerequisites == null || OutputInventory == null || InputInventory == null || queueItem.Results == null || m_refineryDef == null)
			{
				return;
			}
			if (!MySession.Static.CreativeMode)
			{
				blueprintAmount = MyFixedPoint.Min(OutputInventory.ComputeAmountThatFits(queueItem), blueprintAmount);
			}
			if (blueprintAmount == 0)
			{
				return;
			}
			MyBlueprintDefinitionBase.Item[] prerequisites = queueItem.Prerequisites;
			for (int i = 0; i < prerequisites.Length; i++)
			{
				MyBlueprintDefinitionBase.Item item = prerequisites[i];
				if (!(MyObjectBuilderSerializerKeen.CreateNewObject(item.Id) is MyObjectBuilder_PhysicalObject objectBuilder))
				{
					MyLog.Default.WriteLine("obPrerequisite shouldn't be null!!! " + this);
					continue;
				}
				float num = (float)blueprintAmount * (float)item.Amount;
				InputInventory.RemoveItemsOfType((MyFixedPoint)num, objectBuilder, spawn: false, onlyWhole: false);
				MyFixedPoint itemAmount = InputInventory.GetItemAmount(item.Id);
				if (itemAmount < (MyFixedPoint)0.01f)
				{
					InputInventory.RemoveItemsOfType(itemAmount, item.Id);
				}
			}
			prerequisites = queueItem.Results;
			for (int i = 0; i < prerequisites.Length; i++)
			{
				MyBlueprintDefinitionBase.Item item2 = prerequisites[i];
				if (!(MyObjectBuilderSerializerKeen.CreateNewObject(item2.Id) is MyObjectBuilder_PhysicalObject objectBuilder2))
				{
					MyLog.Default.WriteLine("obResult shouldn't be null!!! " + this);
					continue;
				}
				float num2 = (float)item2.Amount * m_refineryDef.MaterialEfficiency * UpgradeValues["Effectiveness"];
				MyFixedPoint amount = (MyFixedPoint)((float)blueprintAmount * num2);
				OutputInventory.AddItems(amount, objectBuilder2);
			}
			RemoveFirstQueueItemAnnounce(blueprintAmount);
		}
	}

	protected override float GetOperationalPowerConsumption()
	{
		return base.GetOperationalPowerConsumption() * (1f + UpgradeValues["Productivity"]) * (1f / UpgradeValues["PowerEfficiency"]);
	}
}
