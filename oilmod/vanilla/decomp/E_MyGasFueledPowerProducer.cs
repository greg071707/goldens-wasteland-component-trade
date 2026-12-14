using System;
using System.Text;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Components.Interfaces;
using VRage.ModAPI;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace SpaceEngineers.Game.Entities.Blocks;

public abstract class MyGasFueledPowerProducer : MyFueledPowerProducer, IMyGasTank
{
	private MyResourceSinkComponent m_sinkComponent;

	private bool m_needsUpdate;

	public new MyGasFueledPowerProducerDefinition BlockDefinition => (MyGasFueledPowerProducerDefinition)base.BlockDefinition;

	public MyResourceSinkComponent SinkComp
	{
		get
		{
			return m_sinkComponent;
		}
		set
		{
			if (m_sinkComponent != null)
			{
				m_sinkComponent.CurrentInputChanged -= OnFuelInputChanged;
			}
			IMyEntityComponentContainer components = Components;
			m_sinkComponent = value;
			components.Remove<MyResourceSinkComponent>();
			components.Add(value);
			if (m_sinkComponent != null)
			{
				m_sinkComponent.CurrentInputChanged += OnFuelInputChanged;
			}
		}
	}

	public double FilledRatio => Capacity / BlockDefinition.FuelCapacity;

	public Action<IMyGasTank, double, double> FilledRatioChanged { get; set; }

	public float GasCapacity => BlockDefinition.FuelCapacity;

	public override float GetMaxCapacity()
	{
		return GasCapacity;
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		MyGasFueledPowerProducerDefinition.FuelInfo fuel = BlockDefinition.Fuel;
		MyResourceSinkComponent myResourceSinkComponent = new MyResourceSinkComponent();
		myResourceSinkComponent.Init(BlockDefinition.ResourceSinkGroup, new MyResourceSinkInfo
		{
			ResourceTypeId = fuel.FuelId,
			MaxRequiredInput = fuel.Ratio * BlockDefinition.FuelProductionToCapacityMultiplier * 2f
		}, this);
		SinkComp = myResourceSinkComponent;
		base.Init(objectBuilder, cubeGrid);
		SourceComp.OutputChanged += OnElectricityOutputChanged;
		MarkForUpdate();
	}

	protected override void ComponentStack_IsFunctionalChanged()
	{
		base.ComponentStack_IsFunctionalChanged();
		MarkForUpdate();
		MyDefinitionId hydrogenId = MyResourceDistributorComponent.HydrogenId;
		CubeGrid.GridSystems.ResourceDistributor?.SetDataDirty(hydrogenId);
	}

	protected override void OnCapacityChanged(SyncBase obj)
	{
		float num = m_previousCapacity / BlockDefinition.FuelCapacity;
		base.OnCapacityChanged(obj);
		FilledRatioChanged.InvokeIfNotNull(this, num, FilledRatio);
	}

	protected override void OnStartWorking()
	{
		base.OnStartWorking();
		MarkForUpdate();
	}

	protected override void OnEnabledChanged()
	{
		base.OnEnabledChanged();
		if (Enabled)
		{
			MarkForUpdate();
		}
		CheckEmissiveState();
	}

	protected override void OnStopWorking()
	{
		base.OnStopWorking();
		if (!Enabled || !IsFunctional)
		{
			foreach (MyDefinitionId acceptedResource in SinkComp.AcceptedResources)
			{
				SinkComp.SetRequiredInputByType(acceptedResource, 0f);
			}
		}
		DisableUpdate();
		CheckEmissiveState();
	}

	private void OnFuelInputChanged(MyDefinitionId resourceTypeId, float oldInput, MyResourceSinkComponent sink)
	{
		MarkForUpdate();
	}

	private void OnElectricityOutputChanged(MyDefinitionId resourceTypeId, float oldInput, MyResourceSourceComponent source)
	{
		MarkForUpdate();
	}

	private void MarkForUpdate()
	{
		if (Enabled && !m_needsUpdate)
		{
			m_needsUpdate = true;
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
		}
	}

	private void DisableUpdate()
	{
		if (m_needsUpdate)
		{
			m_needsUpdate = false;
			if (!HasDamageEffect)
			{
				NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
			}
		}
	}

	public override void UpdateBeforeSimulation()
	{
		base.UpdateBeforeSimulation();
		if (!m_needsUpdate)
		{
			return;
		}
		bool isWorking = IsWorking;
		UpdateCapacity();
		bool isWorking2 = IsWorking;
		if (isWorking != isWorking2)
		{
			if (isWorking2)
			{
				OnStartWorking();
			}
			else
			{
				OnStopWorking();
			}
		}
	}

	private void UpdateCapacity()
	{
		MyGasFueledPowerProducerDefinition blockDefinition = BlockDefinition;
		MyDefinitionId fuelId = blockDefinition.Fuel.FuelId;
		float num = SourceComp.CurrentOutput / blockDefinition.FuelProductionToCapacityMultiplier / 60f;
		float num2 = SinkComp.CurrentInputByType(fuelId) / 60f / MyFueledPowerProducer.FUEL_CONSUMPTION_MULTIPLIER;
		if (num2 == 0f && IsCreativeModeEnabled)
		{
			num2 = num + GetFillingOffset();
		}
		bool flag = num2 == 0f && SinkComp.RequiredInputByType(fuelId) > 0f;
		float num3 = num2 - num;
		bool flag2 = num3 != 0f;
		if (flag2)
		{
			if (Sync.IsServer)
			{
				Capacity += num3;
			}
			UpdateDisplay();
		}
		float fillingOffset = GetFillingOffset();
		if (!flag2 && (flag || (fillingOffset == 0f && num == 0f)))
		{
			DisableUpdate();
		}
		float num4 = num + fillingOffset * MyFueledPowerProducer.FUEL_CONSUMPTION_MULTIPLIER;
		SinkComp.SetRequiredInputByType(fuelId, num4 * 60f);
		CheckEmissiveState();
	}

	public override bool SetEmissiveStateWorking()
	{
		MyStringHash state = (IsSupplied ? MyCubeBlock.m_emissiveNames.Working : MyCubeBlock.m_emissiveNames.Warning);
		return SetEmissiveState(state, Render.RenderObjectIDs[0]);
	}

	public override bool SetEmissiveStateDisabled()
	{
		if (Enabled)
		{
			MyStringHash state = (IsSupplied ? MyCubeBlock.m_emissiveNames.Disabled : MyCubeBlock.m_emissiveNames.Warning);
			return SetEmissiveState(state, Render.RenderObjectIDs[0]);
		}
		return SetEmissiveState(MyCubeBlock.m_emissiveNames.Disabled, Render.RenderObjectIDs[0]);
	}

	private float GetFillingOffset()
	{
		if (Enabled && IsFunctional)
		{
			float capacity = Capacity;
			float fuelCapacity = BlockDefinition.FuelCapacity;
			return MathHelper.Clamp(fuelCapacity - capacity, 0f, fuelCapacity / 20f);
		}
		return 0f;
	}

	protected override void UpdateDetailedInfo(StringBuilder sb)
	{
		base.UpdateDetailedInfo(sb);
		float fuelCapacity = BlockDefinition.FuelCapacity;
		float num = Math.Min(Capacity, fuelCapacity);
		float num2 = num / fuelCapacity * 100f;
		sb.Append(string.Format(MyTexts.GetString(MySpaceTexts.Oxygen_Filled), num2.ToString("F1"), num.ToString("0"), fuelCapacity.ToString("0")));
	}

	bool IMyGasTank.IsResourceStorage(MyDefinitionId resourceDefinition)
	{
		foreach (MyDefinitionId acceptedResource in SinkComp.AcceptedResources)
		{
			if (acceptedResource == resourceDefinition)
			{
				return true;
			}
		}
		return false;
	}
}
