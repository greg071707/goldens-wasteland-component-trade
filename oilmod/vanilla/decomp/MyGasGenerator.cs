using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems.Conveyors;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.ModAPI;
using VRage.Network;
using VRage.Sync;
using VRage.Utils;

namespace Sandbox.Game.Entities.Blocks;

[MyCubeBlockType(typeof(MyObjectBuilder_OxygenGenerator))]
[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyGasGenerator),
	typeof(Sandbox.ModAPI.Ingame.IMyGasGenerator)
})]
public class MyGasGenerator : MyFunctionalBlock, IMyConveyorEndpointBlock, Sandbox.ModAPI.IMyGasGenerator, Sandbox.ModAPI.Ingame.IMyGasGenerator, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, IMyInventoryOwner, IMyEventProxy, IMyEventOwner
{
	protected sealed class OnRefillCallback<> : ICallSite<MyGasGenerator, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyGasGenerator @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnRefillCallback();
		}
	}

	protected class m_useConveyorSystem<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType useConveyorSystem;
			ISyncType result = (useConveyorSystem = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyGasGenerator)P_0).m_useConveyorSystem = (Sync<bool, SyncDirection.BothWays>)useConveyorSystem;
			return result;
		}
	}

	protected class m_autoRefill<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType autoRefill;
			ISyncType result = (autoRefill = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyGasGenerator)P_0).m_autoRefill = (Sync<bool, SyncDirection.BothWays>)autoRefill;
			return result;
		}
	}

	protected class m_automaticallyPullBottles<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType automaticallyPullBottles;
			ISyncType result = (automaticallyPullBottles = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyGasGenerator)P_0).m_automaticallyPullBottles = (Sync<bool, SyncDirection.BothWays>)automaticallyPullBottles;
			return result;
		}
	}

	private class Sandbox_Game_Entities_Blocks_MyGasGenerator<>Actor : IActivator, IActivator<MyGasGenerator>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyGasGenerator();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyGasGenerator CreateInstance()
		{
			return new MyGasGenerator();
		}

		MyGasGenerator IActivator<MyGasGenerator>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private static readonly int NUMBER_PULLS_BOTTLES = 3;

	private float m_productionCapacityMultiplier = 1f;

	private float m_powerConsumptionMultiplier = 1f;

	private Dictionary<MyDefinitionId, double> m_gasOutputAggregate = new Dictionary<MyDefinitionId, double>();

	private bool m_gasOutputChanged;

	private float m_actualCheckFillValue;

	private float m_iceAmount;

	private bool m_anyBottleForRefill;

	private int m_numberOfPullsForBottles = NUMBER_PULLS_BOTTLES;

	private readonly Sync<bool, SyncDirection.BothWays> m_useConveyorSystem;

	private readonly Sync<bool, SyncDirection.BothWays> m_autoRefill;

	private readonly Sync<bool, SyncDirection.BothWays> m_automaticallyPullBottles;

	private bool m_isProducing;

	private MyInventoryConstraint m_oreConstraint;

	private MyInventoryConstraint m_containersConstraint;

	private MyMultilineConveyorEndpoint m_conveyorEndpoint;

	private MyResourceSourceComponent m_sourceComp;

	private new MyOxygenGeneratorDefinition BlockDefinition => (MyOxygenGeneratorDefinition)base.BlockDefinition;

	public IMyConveyorEndpoint ConveyorEndpoint => m_conveyorEndpoint;

	public bool UseConveyorSystem
	{
		get
		{
			return m_useConveyorSystem;
		}
		set
		{
			m_useConveyorSystem.Value = value;
		}
	}

	public bool CanProduce
	{
		get
		{
			if (((MySession.Static != null && MySession.Static.Settings.EnableOxygen) || !BlockDefinition.IsOxygenOnly) && ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) && IsWorking && Enabled)
			{
				return IsFunctional;
			}
			return false;
		}
	}

	public bool AutoRefill
	{
		get
		{
			return m_autoRefill;
		}
		set
		{
			m_autoRefill.Value = value;
		}
	}

	public bool AutomaticallyPullBottles
	{
		get
		{
			return m_automaticallyPullBottles;
		}
		set
		{
			m_automaticallyPullBottles.Value = value;
		}
	}

	public bool IsProducing
	{
		get
		{
			if (m_isProducing && CanProduce)
			{
				return GetIsProducing();
			}
			return false;
		}
	}

	public MyResourceSourceComponent SourceComp
	{
		get
		{
			return m_sourceComp;
		}
		set
		{
			if (Components.Contains(typeof(MyResourceSourceComponent)))
			{
				Components.Remove<MyResourceSourceComponent>();
			}
			Components.Add(value);
			m_sourceComp = value;
		}
	}

	public override bool IsTieredUpdateSupported => true;

	float Sandbox.ModAPI.IMyGasGenerator.ProductionCapacityMultiplier
	{
		get
		{
			return m_productionCapacityMultiplier;
		}
		set
		{
			m_productionCapacityMultiplier = value;
			if (m_productionCapacityMultiplier < 0.01f)
			{
				m_productionCapacityMultiplier = 0.01f;
			}
		}
	}

	float Sandbox.ModAPI.IMyGasGenerator.PowerConsumptionMultiplier
	{
		get
		{
			return m_powerConsumptionMultiplier;
		}
		set
		{
			m_powerConsumptionMultiplier = value;
			if (m_powerConsumptionMultiplier < 0.01f)
			{
				m_powerConsumptionMultiplier = 0.01f;
			}
			if (ResourceSink != null)
			{
				ResourceSink.SetMaxRequiredInputByType(MyResourceDistributorComponent.ElectricityId, BlockDefinition.OperationalPowerConsumption * m_powerConsumptionMultiplier);
				ResourceSink.Update();
			}
		}
	}

	int IMyInventoryOwner.InventoryCount => InventoryCount;

	long IMyInventoryOwner.EntityId => EntityId;

	bool IMyInventoryOwner.HasInventory => HasInventory;

	bool IMyInventoryOwner.UseConveyorSystem
	{
		get
		{
			return UseConveyorSystem;
		}
		set
		{
			UseConveyorSystem = value;
		}
	}

	public MyGasGenerator()
	{
		SourceComp = new MyResourceSourceComponent(2);
		ResourceSink = new MyResourceSinkComponent();
	}

	protected override void CreateTerminalControls()
	{
		if (!MyTerminalControlFactory.AreControlsCreated<MyGasGenerator>())
		{
			base.CreateTerminalControls();
			MyTerminalControlOnOffSwitch<MyGasGenerator> myTerminalControlOnOffSwitch = new MyTerminalControlOnOffSwitch<MyGasGenerator>("UseConveyor", MySpaceTexts.Terminal_UseConveyorSystem)
			{
				Getter = (MyGasGenerator x) => x.UseConveyorSystem,
				Setter = (MyGasGenerator x, bool v) =>
				{
					x.UseConveyorSystem = v;
				}
			};
			myTerminalControlOnOffSwitch.EnableToggleAction();
			myTerminalControlOnOffSwitch.Tooltip = MySpaceTexts.Terminal_UseConveyorSystem_Tooltip;
			MyTerminalControlFactory.AddControl(myTerminalControlOnOffSwitch);
			MyTerminalControlButton<MyGasGenerator> myTerminalControlButton = new MyTerminalControlButton<MyGasGenerator>("Refill", MySpaceTexts.BlockPropertyTitle_Refill, MySpaceTexts.BlockPropertyTitle_Refill, OnRefillButtonPressed)
			{
				Enabled = (MyGasGenerator x) => x.CanRefill(),
				Visible = (MyGasGenerator x) => x.BlockDefinition.CanRefillBottles
			};
			myTerminalControlButton.EnableAction();
			MyTerminalControlFactory.AddControl(myTerminalControlButton);
			MyTerminalControlCheckbox<MyGasGenerator> myTerminalControlCheckbox = new MyTerminalControlCheckbox<MyGasGenerator>("Auto-Refill", MySpaceTexts.BlockPropertyTitle_AutoRefill, MySpaceTexts.BlockPropertyTitle_AutoRefill)
			{
				Getter = (MyGasGenerator x) => x.AutoRefill,
				Setter = (MyGasGenerator x, bool v) =>
				{
					x.AutoRefill = v;
				}
			};
			myTerminalControlCheckbox.EnableAction();
			myTerminalControlCheckbox.Visible = (MyGasGenerator x) => x.BlockDefinition.CanRefillBottles;
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox);
			MyTerminalControlCheckbox<MyGasGenerator> myTerminalControlCheckbox2 = new MyTerminalControlCheckbox<MyGasGenerator>("AutomaticallyPullBottles", MySpaceTexts.BlockPropertyTitle_AutomaticallyPullBottles, MySpaceTexts.BlockPropertyTooltip_AutomaticallyPullBottles)
			{
				Getter = (MyGasGenerator x) => x.AutomaticallyPullBottles,
				Setter = (MyGasGenerator x, bool v) =>
				{
					x.AutomaticallyPullBottles = v;
				}
			};
			myTerminalControlCheckbox2.EnableAction();
			myTerminalControlCheckbox2.Visible = (MyGasGenerator x) => x.BlockDefinition.CanRefillBottles;
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox2);
		}
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		SyncFlag = true;
		List<MyResourceSourceInfo> list = new List<MyResourceSourceInfo>();
		foreach (MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo producedGase in BlockDefinition.ProducedGases)
		{
			list.Add(new MyResourceSourceInfo
			{
				ResourceTypeId = producedGase.Id,
				DefinedOutput = BlockDefinition.IceConsumptionPerSecond * producedGase.IceToGasRatio * (IsCreativeModeEnabled ? 10f : 1f),
				ProductionToCapacityMultiplier = 1f
			});
		}
		SourceComp.Init(BlockDefinition.ResourceSourceGroup, list);
		SourceComp.PreciseMode = BlockDefinition.PreciseMode;
		base.Init(objectBuilder, cubeGrid);
		MyObjectBuilder_OxygenGenerator myObjectBuilder_OxygenGenerator = objectBuilder as MyObjectBuilder_OxygenGenerator;
		InitializeConveyorEndpoint();
		m_useConveyorSystem.SetLocalValue(myObjectBuilder_OxygenGenerator.UseConveyorSystem);
		m_automaticallyPullBottles.SetLocalValue(myObjectBuilder_OxygenGenerator.AutomaticallyPullBottles);
		NeedsUpdate |= MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.EACH_FRAME_AFTER;
		MyInventory myInventory = this.GetInventory();
		if (myInventory == null)
		{
			myInventory = new MyInventory(BlockDefinition.InventoryMaxVolume, BlockDefinition.InventorySize, MyInventoryFlags.CanReceive);
			myInventory.Constraint = BlockDefinition.InputInventoryConstraint;
			Components.Add((MyInventoryBase)myInventory);
		}
		else
		{
			myInventory.Constraint = BlockDefinition.InputInventoryConstraint;
		}
		ResetActualCheckFillValue(myInventory);
		m_oreConstraint = new MyInventoryConstraint(myInventory.Constraint.Description, myInventory.Constraint.Icon, myInventory.Constraint.IsWhitelist);
		m_containersConstraint = new MyInventoryConstraint(myInventory.Constraint.Description, myInventory.Constraint.Icon, myInventory.Constraint.IsWhitelist);
		foreach (MyDefinitionId constrainedId in myInventory.Constraint.ConstrainedIds)
		{
			if (constrainedId.TypeId == typeof(MyObjectBuilder_Ore))
			{
				m_oreConstraint.Add(constrainedId);
			}
			else if (constrainedId.TypeId == typeof(MyObjectBuilder_GasContainerObject) || constrainedId.TypeId == typeof(MyObjectBuilder_OxygenContainerObject))
			{
				m_containersConstraint.Add(constrainedId);
			}
		}
		if (MyFakes.ENABLE_INVENTORY_FIX)
		{
			FixSingleInventory();
		}
		AutoRefill = myObjectBuilder_OxygenGenerator.AutoRefill;
		SourceComp.Enabled = Enabled;
		if (Sync.IsServer)
		{
			SourceComp.OutputChanged += Source_OutputChanged;
		}
		ResourceSink.Init(BlockDefinition.ResourceSinkGroup, new MyResourceSinkInfo
		{
			ResourceTypeId = MyResourceDistributorComponent.ElectricityId,
			MaxRequiredInput = BlockDefinition.OperationalPowerConsumption,
			RequiredInputFunc = ComputeRequiredPower
		}, this);
		ResourceSink.IsPoweredChanged += PowerReceiver_IsPoweredChanged;
		myInventory.Init(myObjectBuilder_OxygenGenerator.Inventory);
		ResourceSink.Update();
		SetDetailedInfoDirty();
		AddDebugRenderComponent(new MyDebugRenderComponentDrawConveyorEndpoint(m_conveyorEndpoint));
		SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
		IsWorkingChanged += MyGasGenerator_IsWorkingChanged;
		CreateUpdateTimer(GetTimerTime(0), MyTimerTypes.Frame10);
		ProcessInventory();
	}

	private void ResetActualCheckFillValue(MyInventory inventory)
	{
		if (BlockDefinition.InventoryFillFactorMin > inventory.VolumeFillFactor)
		{
			m_actualCheckFillValue = BlockDefinition.InventoryFillFactorMax;
		}
		else
		{
			m_actualCheckFillValue = BlockDefinition.InventoryFillFactorMin;
		}
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		if (CubeGrid != null && Sync.IsServer && !MySession.Static.SimplifiedSimulation)
		{
			MyCubeGrid cubeGrid = CubeGrid;
			cubeGrid.OnAnyBlockInventoryChanged = (Action<MyInventoryBase>)Delegate.Combine(cubeGrid.OnAnyBlockInventoryChanged, new Action<MyInventoryBase>(OnAnyBlockInventoryChanged));
		}
	}

	public override void OnRemovedFromScene(object source)
	{
		base.OnRemovedFromScene(source);
		if (CubeGrid != null && Sync.IsServer && !MySession.Static.SimplifiedSimulation)
		{
			MyCubeGrid cubeGrid = CubeGrid;
			cubeGrid.OnAnyBlockInventoryChanged = (Action<MyInventoryBase>)Delegate.Remove(cubeGrid.OnAnyBlockInventoryChanged, new Action<MyInventoryBase>(OnAnyBlockInventoryChanged));
		}
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_OxygenGenerator myObjectBuilder_OxygenGenerator = (MyObjectBuilder_OxygenGenerator)base.GetObjectBuilderCubeBlock(copy);
		myObjectBuilder_OxygenGenerator.UseConveyorSystem = m_useConveyorSystem;
		myObjectBuilder_OxygenGenerator.AutoRefill = AutoRefill;
		myObjectBuilder_OxygenGenerator.AutomaticallyPullBottles = AutomaticallyPullBottles;
		return myObjectBuilder_OxygenGenerator;
	}

	public void RefillBottles()
	{
		MyInventory inventory = this.GetInventory();
		List<MyPhysicalInventoryItem> items = inventory.GetItems();
		foreach (MyDefinitionId resourceType in SourceComp.ResourceTypes)
		{
			MyDefinitionId gasId = resourceType;
			double num = 0.0;
			num = ((!IsCreativeModeEnabled) ? (num + IceToGas(ref gasId, m_iceAmount) * (double)((Sandbox.ModAPI.IMyGasGenerator)this).ProductionCapacityMultiplier) : 3.4028234663852886E+38);
			if (num <= 0.0)
			{
				break;
			}
			double num2 = 0.0;
			foreach (MyPhysicalInventoryItem item in items)
			{
				if (!(item.Content is MyObjectBuilder_GasContainerObject { GasLevel: not (>=1f) } myObjectBuilder_GasContainerObject))
				{
					continue;
				}
				MyOxygenContainerDefinition myOxygenContainerDefinition = MyDefinitionManager.Static.GetPhysicalItemDefinition(myObjectBuilder_GasContainerObject) as MyOxygenContainerDefinition;
				if (!(myOxygenContainerDefinition.StoredGasId != resourceType))
				{
					float num3 = myObjectBuilder_GasContainerObject.GasLevel * myOxygenContainerDefinition.Capacity * (float)item.Amount;
					double num4 = Math.Min(myOxygenContainerDefinition.Capacity - num3, num);
					myObjectBuilder_GasContainerObject.GasLevel = (float)Math.Min(((double)num3 + num4) / (double)myOxygenContainerDefinition.Capacity, 1.0);
					num2 += num4;
					num -= num4;
					if (num <= 0.0)
					{
						break;
					}
				}
			}
			if (num2 > 0.0)
			{
				inventory.OnContentsChanged();
				ConsumeFuel(ref gasId, num2);
			}
		}
	}

	private static void OnRefillButtonPressed(MyGasGenerator generator)
	{
		if (generator.IsWorking)
		{
			generator.SendRefillRequest();
		}
	}

	private bool CanRefill()
	{
		if (CanProduce && m_iceAmount > 0f)
		{
			return m_anyBottleForRefill;
		}
		return false;
	}

	public void InitializeConveyorEndpoint()
	{
		m_conveyorEndpoint = new MyMultilineConveyorEndpoint(this);
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		SetRemainingCapacities();
		ResourceSink.Update();
		SetEmissiveStateWorking();
		CheckProducigState();
		if (MyFakes.ENABLE_OXYGEN_SOUNDS)
		{
			UpdateSounds();
		}
		if (!HasDamageEffect)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
			if (m_isProducing)
			{
				NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
			}
		}
		if (!m_isProducing)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
		}
		if (!Sync.IsServer || IsCreativeModeEnabled || !m_isProducing)
		{
			return;
		}
		foreach (MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo producedGase in BlockDefinition.ProducedGases)
		{
			MyDefinitionId gasId = producedGase.Id;
			double num = GasOutputPerUpdate(ref gasId);
			if (num != 0.0)
			{
				if (!m_gasOutputAggregate.TryGetValue(gasId, out var value))
				{
					m_gasOutputAggregate.Add(gasId, 0.0);
				}
				m_gasOutputAggregate[gasId] = value + num;
				m_gasOutputChanged = true;
			}
		}
	}

	private void CheckProducigState()
	{
		m_isProducing = false;
		foreach (MyDefinitionId resourceType in SourceComp.ResourceTypes)
		{
			m_isProducing |= SourceComp.CurrentOutputByType(resourceType) > 0f;
		}
	}

	private void UpdateSounds()
	{
		if (m_soundEmitter == null || Sandbox.Engine.Platform.Game.IsDedicated || CubeGrid == null || CubeGrid.IsPreview || CubeGrid.Physics == null)
		{
			return;
		}
		if (IsWorking)
		{
			if (m_isProducing)
			{
				if (m_soundEmitter.SoundId != BlockDefinition.GenerateSound.Arcade && m_soundEmitter.SoundId != BlockDefinition.GenerateSound.Realistic)
				{
					m_soundEmitter.PlaySound(BlockDefinition.GenerateSound, stopPrevious: true);
				}
			}
			else if (m_soundEmitter.SoundId != BlockDefinition.IdleSound.Arcade && m_soundEmitter.SoundId != BlockDefinition.IdleSound.Realistic && (m_soundEmitter.SoundId == BlockDefinition.GenerateSound.Arcade || m_soundEmitter.SoundId == BlockDefinition.GenerateSound.Realistic) && m_soundEmitter.Loop)
			{
				m_soundEmitter.StopSound(forced: false);
			}
			if (!m_soundEmitter.IsPlaying)
			{
				m_soundEmitter.PlaySound(BlockDefinition.IdleSound, stopPrevious: true);
			}
		}
		else if (m_soundEmitter.IsPlaying && (BlockDefinition.DamagedSound == null || m_soundEmitter.SoundId != BlockDefinition.DamagedSound.SoundId))
		{
			m_soundEmitter.StopSound(forced: false);
		}
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (Sync.IsServer && !MySession.Static.SimplifiedSimulation)
		{
			if (Enabled && IsWorking && !MySession.Static.SimplifiedSimulation)
			{
				if ((bool)m_useConveyorSystem)
				{
					GetIceFromConveyorSystem();
					if (AutomaticallyPullBottles)
					{
						GetBottlesFromConveyorSystem();
					}
				}
				if (AutoRefill && CanRefill())
				{
					RefillBottles();
				}
			}
			if (!IsCreativeModeEnabled && m_gasOutputChanged)
			{
				foreach (MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo producedGase in BlockDefinition.ProducedGases)
				{
					MyDefinitionId gasTypeId = producedGase.Id;
					if (m_gasOutputAggregate.TryGetValue(gasTypeId, out var value) && value != 0.0)
					{
						ConsumeFuel(ref gasTypeId, value);
						m_gasOutputAggregate[gasTypeId] = 0.0;
					}
				}
				m_gasOutputChanged = false;
			}
		}
		if (HasDamageEffect)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
		}
	}

	private void GetBottlesFromConveyorSystem()
	{
		if (m_numberOfPullsForBottles != 0)
		{
			MyInventory inventory = this.GetInventory();
			if (inventory.VolumeFillFactor < 0.6f && CubeGrid.GridSystems.ConveyorSystem.PullItems(m_containersConstraint, 2, this, inventory) == 0)
			{
				m_numberOfPullsForBottles--;
			}
		}
	}

	private void OnAnyBlockInventoryChanged(MyInventoryBase inv)
	{
		if (inv != null && inv.Entity != this)
		{
			m_numberOfPullsForBottles = NUMBER_PULLS_BOTTLES;
		}
	}

	protected override bool CheckIsWorking()
	{
		if (base.CheckIsWorking())
		{
			return ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId);
		}
		return false;
	}

	private float ComputeRequiredPower()
	{
		if ((!MySession.Static.Settings.EnableOxygen && BlockDefinition.IsOxygenOnly) || !Enabled || !IsFunctional)
		{
			return 0f;
		}
		return (GetIsProducing() ? BlockDefinition.OperationalPowerConsumption : BlockDefinition.StandbyPowerConsumption) * m_powerConsumptionMultiplier;
	}

	private bool GetIsProducing()
	{
		bool flag = false;
		foreach (MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo producedGase in BlockDefinition.ProducedGases)
		{
			flag = flag || (SourceComp.CurrentOutputByType(producedGase.Id) > 0f && (MySession.Static.Settings.EnableOxygen || producedGase.Id != MyOxygenGeneratorDefinition.OxygenGasId));
		}
		return flag;
	}

	private void SetRemainingCapacities()
	{
		foreach (MyDefinitionId resourceType in SourceComp.ResourceTypes)
		{
			MyDefinitionId gasId = resourceType;
			m_sourceComp.SetRemainingCapacityByType(resourceType, (float)IceToGas(ref gasId, m_iceAmount));
		}
		if (MySession.Static != null && !MySession.Static.Settings.EnableOxygen)
		{
			m_sourceComp.SetMaxOutputByType(MyOxygenGeneratorDefinition.OxygenGasId, 0f);
		}
	}

	private void ProcessInventory()
	{
		m_iceAmount = 0f;
		if (IsCreativeModeEnabled)
		{
			m_iceAmount = 10000f;
		}
		MyInventory inventory = this.GetInventory();
		if (inventory.ItemCount == 0)
		{
			m_anyBottleForRefill = false;
			return;
		}
		List<MyPhysicalInventoryItem> items = inventory.GetItems();
		m_anyBottleForRefill = false;
		MyFixedPoint myFixedPoint = 0;
		foreach (MyPhysicalInventoryItem item in items)
		{
			if (item.Content is MyObjectBuilder_GasContainerObject myObjectBuilder_GasContainerObject)
			{
				if (myObjectBuilder_GasContainerObject.GasLevel < 1f)
				{
					m_anyBottleForRefill = true;
				}
			}
			else
			{
				myFixedPoint += item.Amount;
			}
		}
		m_iceAmount = (float)myFixedPoint;
	}

	private void OnInventoryContentsChanged(MyInventoryBase obj)
	{
		ProcessInventory();
		SetRemainingCapacities();
		RaisePropertiesChanged();
		if (m_iceAmount > 0f)
		{
			EnableUpdateAfter();
		}
	}

	private void EnableUpdateAfter()
	{
		if ((NeedsUpdate & MyEntityUpdateEnum.EACH_FRAME) == 0)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
		}
	}

	private void MyGasGenerator_IsWorkingChanged(MyCubeBlock obj)
	{
		MySandboxGame.Static.Invoke(() =>
		{
			if (!Closed)
			{
				SourceComp.Enabled = CanProduce;
				SetEmissiveStateWorking();
				EnableUpdateAfter();
			}
		}, "MyGasGenerator_IsWorkingChanged");
	}

	private void PowerReceiver_IsPoweredChanged()
	{
		UpdateIsWorking();
		EnableUpdateAfter();
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		SourceComp.Enabled = CanProduce;
		ResourceSink.Update();
		if (CubeGrid.GridSystems.ResourceDistributor != null)
		{
			CubeGrid.GridSystems.ResourceDistributor.ConveyorSystem_OnPoweredChanged();
		}
		EnableUpdateAfter();
	}

	protected override void OnEnabledChanged()
	{
		base.OnEnabledChanged();
		SourceComp.Enabled = CanProduce;
		ResourceSink.Update();
		EnableUpdateAfter();
	}

	private void Source_OutputChanged(MyDefinitionId changedResourceId, float oldOutput, MyResourceSourceComponent source)
	{
		if (!BlockDefinition.ProducedGases.TrueForAll((MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo info) => info.Id != changedResourceId))
		{
			EnableUpdateAfter();
		}
	}

	protected override void Closing()
	{
		base.Closing();
		if (m_soundEmitter != null)
		{
			m_soundEmitter.StopSound(forced: true);
		}
	}

	public override void UpdateVisual()
	{
		base.UpdateVisual();
		SetEmissiveStateWorking();
	}

	public override bool SetEmissiveStateWorking()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			return false;
		}
		if (CanProduce)
		{
			MyInventory inventory = this.GetInventory();
			if (inventory == null)
			{
				return false;
			}
			if (!inventory.FindItem((MyPhysicalInventoryItem item) => !(item.Content is MyObjectBuilder_GasContainerObject)).HasValue)
			{
				return SetEmissiveState(MyCubeBlock.m_emissiveNames.Warning, Render.RenderObjectIDs[0]);
			}
			if (m_isProducing)
			{
				return SetEmissiveState(MyCubeBlock.m_emissiveNames.Alternative, Render.RenderObjectIDs[0]);
			}
			return SetEmissiveState(MyCubeBlock.m_emissiveNames.Working, Render.RenderObjectIDs[0]);
		}
		return false;
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.Append("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.MaxRequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
		foreach (MyOxygenGeneratorDefinition.MyGasGeneratorResourceInfo producedGase in BlockDefinition.ProducedGases)
		{
			detailedInfo.Append("\n");
			if (producedGase.Id == MyResourceDistributorComponent.OxygenId && !MySession.Static.Settings.EnableOxygen)
			{
				detailedInfo.Append((object?)MyTexts.Get(MySpaceTexts.BlockPropertyProperties_OxygenDisabled));
				continue;
			}
			string formatedDouble = MyValueFormatter.GetFormatedDouble(SourceComp.MaxOutputUnlimitedByCapacity(producedGase.Id) * m_productionCapacityMultiplier * 60f, 0);
			MyStringId blockPropertyProperties_MaxResourceOutput = MySpaceTexts.BlockPropertyProperties_MaxResourceOutput;
			object[] array = new object[2];
			MyDefinitionId id = producedGase.Id;
			array[0] = id.SubtypeName;
			array[1] = formatedDouble;
			detailedInfo.AppendFormat(blockPropertyProperties_MaxResourceOutput, array);
		}
	}

	public override void OnModelChange()
	{
		base.OnModelChange();
		CheckEmissiveState(force: true);
	}

	public void SetInventory(MyInventory inventory, int index)
	{
		throw new NotImplementedException("TODO Dusan inventory sync");
	}

	protected override void OnInventoryComponentAdded(MyInventoryBase inventory)
	{
		base.OnInventoryComponentAdded(inventory);
		if (inventory is MyInventory myInventory)
		{
			myInventory.ContentsChanged += OnInventoryContentsChanged;
		}
	}

	protected override void OnInventoryComponentRemoved(MyInventoryBase inventory)
	{
		base.OnInventoryComponentRemoved(inventory);
		if (inventory is MyInventory myInventory)
		{
			myInventory.ContentsChanged -= OnInventoryContentsChanged;
		}
	}

	private void GetIceFromConveyorSystem()
	{
		MyInventory inventory = this.GetInventory();
		if (inventory == null)
		{
			return;
		}
		if (m_actualCheckFillValue > inventory.VolumeFillFactor)
		{
			foreach (MyDefinitionId constrainedId in m_oreConstraint.ConstrainedIds)
			{
				float num = BlockDefinition.IceConsumptionPerSecond * 60f * BlockDefinition.FuelPullAmountFromConveyorInMinutes;
				CubeGrid.GridSystems.ConveyorSystem.PullItem(constrainedId, (MyFixedPoint)num, this, inventory, remove: false, calcImmediately: false);
			}
			if (m_actualCheckFillValue == BlockDefinition.InventoryFillFactorMin)
			{
				m_actualCheckFillValue = BlockDefinition.InventoryFillFactorMax;
			}
		}
		else if (m_actualCheckFillValue == BlockDefinition.InventoryFillFactorMax)
		{
			m_actualCheckFillValue = BlockDefinition.InventoryFillFactorMin;
		}
	}

	private void ConsumeFuel(ref MyDefinitionId gasTypeId, double gasAmount)
	{
		if (gasAmount <= 0.0 || !Sync.IsServer || IsCreativeModeEnabled)
		{
			return;
		}
		double num = GasToIce(ref gasTypeId, gasAmount);
		if (num <= 0.0)
		{
			return;
		}
		MyInventory inventory = this.GetInventory();
		if (inventory == null)
		{
			return;
		}
		List<MyPhysicalInventoryItem> items = inventory.GetItems();
		if (items.Count <= 0)
		{
			return;
		}
		int num2 = 0;
		while (num2 < items.Count)
		{
			MyPhysicalInventoryItem myPhysicalInventoryItem = items[num2];
			if (myPhysicalInventoryItem.Content is MyObjectBuilder_GasContainerObject)
			{
				num2++;
				continue;
			}
			if (num < (double)(float)myPhysicalInventoryItem.Amount)
			{
				MyFixedPoint value = MyFixedPoint.Max((MyFixedPoint)num, MyFixedPoint.SmallestPossibleValue);
				inventory.RemoveItems(myPhysicalInventoryItem.ItemId, value);
				break;
			}
			num -= (double)(float)myPhysicalInventoryItem.Amount;
			inventory.RemoveItems(myPhysicalInventoryItem.ItemId);
			num2++;
			if (!(num <= 0.0))
			{
				continue;
			}
			break;
		}
	}

	private double GasOutputPerSecond(ref MyDefinitionId gasId)
	{
		Sandbox.ModAPI.IMyGasGenerator myGasGenerator;
		if ((myGasGenerator = this) != null)
		{
			return SourceComp.CurrentOutputByType(gasId) * myGasGenerator.ProductionCapacityMultiplier;
		}
		return 0.0;
	}

	private double GasOutputPerUpdate(ref MyDefinitionId gasId)
	{
		return GasOutputPerSecond(ref gasId) * 0.01666666753590107;
	}

	private double IceToGas(ref MyDefinitionId gasId, double iceAmount)
	{
		return iceAmount * IceToGasRatio(ref gasId);
	}

	private double GasToIce(ref MyDefinitionId gasId, double gasAmount)
	{
		return gasAmount / IceToGasRatio(ref gasId);
	}

	private double IceToGasRatio(ref MyDefinitionId gasId)
	{
		return SourceComp.DefinedOutputByType(gasId) / BlockDefinition.IceConsumptionPerSecond;
	}

	public void SendRefillRequest()
	{
		MyMultiplayer.RaiseEvent(this, (MyGasGenerator x) => x.OnRefillCallback);
	}

	[Event(null, 929)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void OnRefillCallback()
	{
		RefillBottles();
	}

	VRage.Game.ModAPI.Ingame.IMyInventory IMyInventoryOwner.GetInventory(int index)
	{
		return this.GetInventory(index);
	}

	public PullInformation GetPullInformation()
	{
		PullInformation pullInformation = new PullInformation
		{
			Inventory = this.GetInventory(),
			OwnerID = OwnerId
		};
		pullInformation.Constraint = pullInformation.Inventory.Constraint;
		return pullInformation;
	}

	public PullInformation GetPushInformation()
	{
		return null;
	}

	public bool AllowSelfPulling()
	{
		return false;
	}
}
