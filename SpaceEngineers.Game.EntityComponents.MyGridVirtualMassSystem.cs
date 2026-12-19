using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using SpaceEngineers.Game.ModAPI;
using VRage.Game.Components;
using VRageMath;

namespace SpaceEngineers.Game.EntityComponents;

[MyComponentType(typeof(MyGridVirtualMassSystem))]
public class MyGridVirtualMassSystem : MyEntityComponentBase
{
	private readonly HashSet<IMyVirtualMass> m_blocks = new HashSet<IMyVirtualMass>();

	private readonly HashSet<IMyVirtualMass> m_workingBlocks = new HashSet<IMyVirtualMass>();

	private bool m_scheduled;

	private MyCubeGrid Grid => (MyCubeGrid)Entity;

	public override string ComponentTypeDebugString => "MyGridVirtualMassSystem";

	private void Schedule()
	{
		if (!m_scheduled)
		{
			Grid.Schedule(MyCubeGrid.UpdateQueue.BeforeSimulation, Update);
			m_scheduled = true;
		}
	}

	private void DeSchedule()
	{
		Grid.DeSchedule(MyCubeGrid.UpdateQueue.BeforeSimulation, Update);
		m_scheduled = false;
	}

	public override void OnBeforeRemovedFromContainer()
	{
		DeSchedule();
		foreach (MyCubeBlock block in m_blocks)
		{
			block.IsWorkingChanged -= OnIsWorkingChanged;
		}
		m_blocks.Clear();
		m_workingBlocks.Clear();
		base.OnBeforeRemovedFromContainer();
	}

	public void Register(IMyVirtualMass block)
	{
		if (m_blocks.Add(block))
		{
			((MyCubeBlock)block).IsWorkingChanged += OnIsWorkingChanged;
		}
		UpdateWorkingBlock(block);
	}

	public void Unregister(IMyVirtualMass block)
	{
		((MyCubeBlock)block).IsWorkingChanged -= OnIsWorkingChanged;
		m_blocks.Remove(block);
		m_workingBlocks.Remove(block);
		if (m_workingBlocks.Count == 0)
		{
			DeSchedule();
		}
	}

	private void OnIsWorkingChanged(MyCubeBlock block)
	{
		UpdateWorkingBlock((IMyVirtualMass)block);
	}

	private void UpdateWorkingBlock(IMyVirtualMass block)
	{
		if (block.IsWorking)
		{
			m_workingBlocks.Add(block);
		}
		else
		{
			m_workingBlocks.Remove(block);
		}
		if (m_workingBlocks.Count > 0)
		{
			Schedule();
		}
		else
		{
			DeSchedule();
		}
	}

	private void Update()
	{
		if (Grid.MarkedForClose || Grid.IsStatic)
		{
			return;
		}
		Vector3D translation = Grid.WorldMatrix.Translation;
		Vector3 vector = Grid.Physics?.Gravity ?? MyGravityProviderSystem.CalculateNaturalGravityInPoint(translation);
		MyGridPhysics physics = Grid.Physics;
		if (physics == null || !physics.Enabled || physics.IsStatic || vector == Vector3.Zero)
		{
			return;
		}
		foreach (IMyVirtualMass workingBlock in m_workingBlocks)
		{
			if (!workingBlock.MarkedForClose)
			{
				float virtualMass = workingBlock.VirtualMass;
				if (!(virtualMass <= 0f))
				{
					physics.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, vector * virtualMass, workingBlock.WorldMatrix.Translation, null, null, applyImmediately: false);
				}
			}
		}
	}
}
