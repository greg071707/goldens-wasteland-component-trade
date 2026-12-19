using System;
using System.Text;
using Havok;
using Sandbox;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Physics;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Localization;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using SpaceEngineers.Game.EntityComponents;
using SpaceEngineers.Game.ModAPI;
using SpaceEngineers.Game.ModAPI.Ingame;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.ModAPI;
using VRage.Utils;
using VRageMath;

namespace SpaceEngineers.Game.Entities.Blocks;

[MyCubeBlockType(typeof(MyObjectBuilder_VirtualMass))]
[MyTerminalInterface(new Type[]
{
	typeof(SpaceEngineers.Game.ModAPI.IMyArtificialMassBlock),
	typeof(SpaceEngineers.Game.ModAPI.Ingame.IMyArtificialMassBlock)
})]
public class MyVirtualMass : MyFunctionalBlock, SpaceEngineers.Game.ModAPI.IMyArtificialMassBlock, SpaceEngineers.Game.ModAPI.IMyVirtualMass, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, SpaceEngineers.Game.ModAPI.Ingame.IMyVirtualMass, SpaceEngineers.Game.ModAPI.Ingame.IMyArtificialMassBlock
{
	private new MyVirtualMassDefinition BlockDefinition => (MyVirtualMassDefinition)base.BlockDefinition;

	float SpaceEngineers.Game.ModAPI.Ingame.IMyVirtualMass.VirtualMass => BlockDefinition.VirtualMass;

	protected override bool CheckIsWorking()
	{
		if (ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId))
		{
			return base.CheckIsWorking();
		}
		return false;
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		ResourceSink = new MyResourceSinkComponent();
		ResourceSink.Init(BlockDefinition.ResourceSinkGroup, BlockDefinition.RequiredPowerInput, CalculateRequiredPowerInput, this);
		base.Init(objectBuilder, cubeGrid);
		ResourceSink.IsPoweredChanged += Receiver_IsPoweredChanged;
		ResourceSink.Update();
		if (Physics != null)
		{
			Physics.Close();
		}
		HkBoxShape hkBoxShape = new HkBoxShape(new Vector3(cubeGrid.GridSize / 3f));
		HkMassProperties value = HkInertiaTensorComputer.ComputeBoxVolumeMassProperties(hkBoxShape.HalfExtents, BlockDefinition.VirtualMass);
		Physics = new MyPhysicsBody(this, RigidBodyFlag.RBF_UNLOCKED_SPEEDS);
		Physics.IsPhantom = false;
		Physics.CreateFromCollisionObject(hkBoxShape, Vector3.Zero, WorldMatrix, value, 25);
		Physics.Enabled = IsWorking && cubeGrid.Physics != null && cubeGrid.Physics.Enabled;
		Physics.RigidBody.Activate();
		hkBoxShape.Base.RemoveReference();
		SetDetailedInfoDirty();
		NeedsWorldMatrix = true;
		SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
	}

	public override void OnBuildSuccess(long builtBy, bool instantBuild)
	{
		ResourceSink.Update();
		UpdatePhysics();
		SetDetailedInfoDirtyDelayed();
		base.OnBuildSuccess(builtBy, instantBuild);
	}

	protected override void OnEnabledChanged()
	{
		ResourceSink.Update();
		if (Physics != null)
		{
			UpdatePhysics();
		}
		SetDetailedInfoDirtyDelayed();
		base.OnEnabledChanged();
	}

	private void SetDetailedInfoDirtyDelayed()
	{
		if (!Closed && !MarkedForClose && !MySession.Static.IsUnloading)
		{
			if ((CubeGrid.NeedsUpdate & MyEntityUpdateEnum.EACH_FRAME) == 0)
			{
				MySandboxGame.Static.Invoke(SetDetailedInfoDirtyDelayed, "Virtual Mass");
			}
			else
			{
				MySandboxGame.Static.Invoke(InvalidateDetailedInfo, "Virtual Mass");
			}
		}
	}

	private void InvalidateDetailedInfo()
	{
		SetDetailedInfoDirty();
		RaisePropertiesChanged();
	}

	private float CalculateRequiredPowerInput()
	{
		if (Enabled && IsFunctional)
		{
			return BlockDefinition.RequiredPowerInput;
		}
		return 0f;
	}

	public override void OnRegisteredToGridSystems()
	{
		base.OnRegisteredToGridSystems();
		if (!CubeGrid.Components.TryGet<MyGridVirtualMassSystem>(out var component))
		{
			component = new MyGridVirtualMassSystem();
			CubeGrid.Components.Add(component);
		}
		component.Register(this);
	}

	public override void OnUnregisteredFromGridSystems()
	{
		if (CubeGrid.Components.TryGet<MyGridVirtualMassSystem>(out var component))
		{
			component.Unregister(this);
		}
		base.OnUnregisteredFromGridSystems();
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		ResourceSink.Update();
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.Append("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CurrentMass));
		detailedInfo.Append(IsWorking ? BlockDefinition.VirtualMass.ToString() : "0");
		detailedInfo.Append(" kg\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_RequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
		detailedInfo.Append("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CurrentInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.CurrentInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
	}

	private void Receiver_IsPoweredChanged()
	{
		UpdateIsWorking();
		UpdatePhysics();
		SetDetailedInfoDirty();
		RaisePropertiesChanged();
	}

	private void UpdatePhysics()
	{
		if (Physics != null)
		{
			Physics.Enabled = IsWorking && CubeGrid.Physics != null && CubeGrid.Physics.Enabled;
			if (IsWorking)
			{
				Physics.RigidBody.Activate();
			}
		}
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		ResourceSink.Update();
	}
}
