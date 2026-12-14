using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using SpaceEngineers.Game.EntityComponents.Renders;
using VRage.Game.Entity;
using VRage.Utils;
using VRageMath;
using VRageRender.Import;

namespace SpaceEngineers.Game.Entities.Blocks;

[MyCubeBlockType(typeof(MyObjectBuilder_HydrogenEngine))]
public class MyHydrogenEngine : MyGasFueledPowerProducer
{
	private class MyRotatingSubpartSubpart : MyCustomRenderEntitySubpart<MyRenderComponentHydrogenEngine.MyRotatingSubpartRenderComponent>
	{
	}

	private class MyPistonSubpart : MyCustomRenderEntitySubpart<MyRenderComponentHydrogenEngine.MyPistonRenderComponent>
	{
	}

	private bool m_renderAnimationEnabled = true;

	private List<MyPistonSubpart> m_pistons = new List<MyPistonSubpart>();

	private List<MyRotatingSubpartSubpart> m_rotatingSubparts = new List<MyRotatingSubpartSubpart>();

	public new MyHydrogenEngineDefinition BlockDefinition => (MyHydrogenEngineDefinition)base.BlockDefinition;

	public new MyRenderComponentHydrogenEngine Render => (MyRenderComponentHydrogenEngine)base.Render;

	protected override void OnStopWorking()
	{
		base.OnStopWorking();
		UpdateVisuals();
	}

	protected override void OnStartWorking()
	{
		base.OnStartWorking();
		UpdateVisuals();
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (!Sync.IsDedicated)
		{
			bool flag = Vector3D.DistanceSquared(MySector.MainCamera.Position, PositionComp.GetPosition()) < (double)BlockDefinition.AnimationVisibilityDistanceSq;
			if (flag != m_renderAnimationEnabled)
			{
				m_renderAnimationEnabled = flag;
				UpdateVisuals();
			}
		}
	}

	private void UpdateVisuals()
	{
		float speed = 0f;
		try
		{
			if (m_renderAnimationEnabled && IsWorking)
			{
				speed = BlockDefinition.AnimationSpeed;
			}
			foreach (MyPistonSubpart piston in m_pistons)
			{
				piston.Render?.SetSpeed(speed);
			}
			foreach (MyRotatingSubpartSubpart rotatingSubpart in m_rotatingSubparts)
			{
				rotatingSubpart.Render?.SetSpeed(speed);
			}
		}
		catch (InvalidCastException)
		{
			MyLog.Default.WriteLineAndConsole($"this.SlimBlock.BlockDefinition == null:{SlimBlock.BlockDefinition == null} type:{SlimBlock.BlockDefinition?.GetType()}");
			foreach (MyPistonSubpart piston2 in m_pistons)
			{
				MyLog.Default.WriteLineAndConsole($"((MyEntitySubpart)piston).Render == null==null? {((MyEntity)piston2).Render == null} type={((MyEntity)piston2).Render?.GetType()}");
			}
			foreach (MyRotatingSubpartSubpart rotatingSubpart2 in m_rotatingSubparts)
			{
				MyLog.Default.WriteLineAndConsole($"((MyEntitySubpart)rotatingSubpart).Render == null==null? {((MyEntity)rotatingSubpart2).Render == null} type={((MyEntity)rotatingSubpart2).Render?.GetType()}");
			}
			throw;
		}
	}

	protected override string GetDefaultEmissiveParts(byte index)
	{
		if (index != 0)
		{
			return null;
		}
		return "Emissive2";
	}

	public override void InitComponents()
	{
		base.Render = new MyRenderComponentHydrogenEngine();
		base.InitComponents();
	}

	public override void RefreshModels(string modelPath, string modelCollisionPath)
	{
		m_pistons.Clear();
		m_rotatingSubparts.Clear();
		base.RefreshModels(modelPath, modelCollisionPath);
		UpdateVisuals();
	}

	protected override MyEntitySubpart InstantiateSubpart(MyModelDummy subpartDummy, ref MyEntitySubpart.Data data)
	{
		string name = data.Name;
		if (name.Contains("Piston"))
		{
			MyPistonSubpart myPistonSubpart = new MyPistonSubpart();
			float animationOffset = 0f;
			float[] pistonAnimationOffsets = BlockDefinition.PistonAnimationOffsets;
			if (pistonAnimationOffsets != null && pistonAnimationOffsets.Length != 0)
			{
				animationOffset = pistonAnimationOffsets[m_pistons.Count % pistonAnimationOffsets.Length];
			}
			myPistonSubpart.Render.AnimationOffset = animationOffset;
			m_pistons.Add(myPistonSubpart);
			return myPistonSubpart;
		}
		if (name.Contains("Propeller") || name.Contains("Camshaft"))
		{
			MyRotatingSubpartSubpart myRotatingSubpartSubpart = new MyRotatingSubpartSubpart();
			m_rotatingSubparts.Add(myRotatingSubpartSubpart);
			return myRotatingSubpartSubpart;
		}
		return base.InstantiateSubpart(subpartDummy, ref data);
	}
}
