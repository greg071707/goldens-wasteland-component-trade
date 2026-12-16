using System;
using System.Collections.Generic;
using Havok;
using Sandbox.Definitions;
using Sandbox.Engine.Physics;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Groups;
using VRage.Network;
using VRageMath;

namespace Sandbox.Game.EntityComponents;

internal class MyThrusterBlockThrustComponent : MyEntityThrustComponent
{
	private class Sandbox_Game_EntityComponents_MyThrusterBlockThrustComponent<>Actor : IActivator, IActivator<MyThrusterBlockThrustComponent>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyThrusterBlockThrustComponent();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyThrusterBlockThrustComponent CreateInstance()
		{
			return new MyThrusterBlockThrustComponent();
		}

		MyThrusterBlockThrustComponent IActivator<MyThrusterBlockThrustComponent>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private const float GRAVITY_EPSILON = 0.001f;

	private MyEntity m_relativeDampeningEntity;

	private bool m_scheduled;

	private new MyCubeGrid Entity => base.Entity as MyCubeGrid;

	private MyCubeGrid CubeGrid => Entity;

	/// <inheritdoc />
	public override void OnAddedToContainer()
	{
		base.OnAddedToContainer();
		Entity.PositionComp.OnPositionChanged += PositionCompOnPositionChanged;
		Entity.OnDeschedule += Entity_OnDeschedule;
	}

	/// <inheritdoc />
	public override void OnBeforeRemovedFromContainer()
	{
		Entity.PositionComp.OnPositionChanged -= PositionCompOnPositionChanged;
		Entity.OnDeschedule -= Entity_OnDeschedule;
		DeSchedule();
		base.OnBeforeRemovedFromContainer();
		foreach (FuelTypeData item in m_dataByFuelType)
		{
			foreach (HashSet<MyEntity> value in item.ThrustsByDirection.Values)
			{
				foreach (MyEntity item2 in value)
				{
					if (!(item2 is MyThrust myThrust))
					{
						return;
					}
					myThrust.SlimBlock.ComponentStack.IsFunctionalChanged -= ComponentStack_IsFunctionalChanged;
					myThrust.ThrustOverrideChanged -= MyThrust_ThrustOverrideChanged;
					myThrust.EnabledChanged -= thrust_EnabledChanged;
				}
			}
		}
	}

	private void PositionCompOnPositionChanged(MyPositionComponentBase obj)
	{
		if (DampenersEnabled && !m_scheduled && ThrustCount > 0)
		{
			Schedule();
		}
	}

	private void Schedule()
	{
		if (!m_scheduled && Entity != null)
		{
			Entity.Schedule(MyCubeGrid.UpdateQueue.BeforeSimulation, UpdateBeforeSimulation, 6, parallel: true);
			m_scheduled = true;
		}
	}

	private void DeSchedule()
	{
		if (m_scheduled && Entity != null)
		{
			Entity.DeSchedule(MyCubeGrid.UpdateQueue.BeforeSimulation, UpdateBeforeSimulation);
		}
	}

	private void Entity_OnDeschedule()
	{
		m_scheduled = false;
	}

	/// <inheritdoc />
	protected override void OnControlTrustChanged()
	{
		MarkDirty();
	}

	private void UpdateBeforeSimulation()
	{
		if (CubeGrid != null)
		{
			if (CubeGrid.Physics != null && !Sync.IsServer && CubeGrid.Physics.LinearVelocity.LengthSquared() < 1E-05f && CubeGrid.Physics.LastLinearVelocity.LengthSquared() >= 1E-05f)
			{
				MarkDirty();
			}
			UpdateBeforeSimulation(updateDampeners: true, m_relativeDampeningEntity);
		}
	}

	/// <inheritdoc />
	public override void UpdateBeforeSimulation(bool updateDampeners, MyEntity relativeDampeningEntity)
	{
		base.UpdateBeforeSimulation(updateDampeners, relativeDampeningEntity);
		if (FinalThrust == Vector3.Zero && m_relativeDampeningEntity == null && Container != null)
		{
			DeSchedule();
		}
	}

	protected override void UpdateThrusts(bool enableDampeners, Vector3 dampeningVelocity)
	{
		base.UpdateThrusts(enableDampeners, dampeningVelocity);
		MyCubeGrid cubeGrid = CubeGrid;
		if (cubeGrid == null)
		{
			return;
		}
		MyGridPhysics physics = cubeGrid.Physics;
		if (physics == null || physics.IsStatic || !physics.Enabled)
		{
			return;
		}
		Vector3 vector = FinalThrust;
		if (!(vector.LengthSquared() > 0.0001f))
		{
			return;
		}
		MyGridPhysicalGroupData.GroupSharedPxProperties groupSharedProperties = MyGridPhysicalGroupData.GetGroupSharedProperties(cubeGrid);
		float? maxSpeed = null;
		if (groupSharedProperties.GridCount == 1)
		{
			maxSpeed = MyGridPhysics.GetShipMaxLinearVelocity(cubeGrid.GridSizeEnum);
		}
		else
		{
			MyCubeGrid root = MyGridPhysicalHierarchy.Static.GetRoot(cubeGrid);
			MyGridPhysics physics2 = root.Physics;
			if (physics2 != null && !physics2.IsStatic)
			{
				Vector3D vector3D = Vector3D.TransformNormal(vector, cubeGrid.WorldMatrix);
				Vector3 linearVelocity = physics2.LinearVelocity;
				Vector3D vector3D2 = linearVelocity + vector3D * 0.01666666753590107 / groupSharedProperties.Mass;
				float shipMaxLinearVelocity = MyGridPhysics.GetShipMaxLinearVelocity(root.GridSizeEnum);
				if (vector3D2.LengthSquared() > (double)(shipMaxLinearVelocity * shipMaxLinearVelocity))
				{
					float num = Vector3.Dot(vector3D, linearVelocity) / linearVelocity.LengthSquared();
					if (num > 0f)
					{
						Vector3 vector2 = num * linearVelocity;
						vector3D -= vector2;
						vector = Vector3D.TransformNormal(vector3D, cubeGrid.PositionComp.WorldMatrixNormalizedInv);
					}
				}
			}
		}
		physics.AddForce(position: (groupSharedProperties.ReferenceGrid != cubeGrid) ? Vector3D.Transform(groupSharedProperties.CoMWorld, cubeGrid.PositionComp.WorldMatrixNormalizedInv) : ((Vector3D)groupSharedProperties.PxProperties.CenterOfMass), type: MyPhysicsForceType.ADD_BODY_FORCE_AND_BODY_TORQUE, force: vector, torque: null, maxSpeed: maxSpeed, applyImmediately: false, activeOnly: true);
	}

	public override void Register(MyEntity entity, Vector3I forwardVector, Func<bool> onRegisteredCallback)
	{
		if (entity is MyThrust)
		{
			m_thrustEntitiesPending.Enqueue(new MyTuple<MyEntity, Vector3I, Func<bool>>(entity, forwardVector, onRegisteredCallback));
			Schedule();
		}
	}

	protected override bool RegisterLazy(MyEntity entity, Vector3I forwardVector, Func<bool> onRegisteredCallback)
	{
		base.RegisterLazy(entity, forwardVector, onRegisteredCallback);
		base.Register(entity, forwardVector, onRegisteredCallback);
		MyThrust myThrust = entity as MyThrust;
		MyDefinitionId fuelType = FuelType(entity);
		m_lastFuelTypeData.EnergyDensity = myThrust.FuelDefinition.EnergyDensity;
		m_lastFuelTypeData.Efficiency = myThrust.BlockDefinition.FuelConverter.Efficiency;
		m_lastSink.SetMaxRequiredInputByType(fuelType, m_lastSink.MaxRequiredInputByType(fuelType) + PowerAmountToFuel(ref fuelType, myThrust.MaxPowerConsumption, m_lastGroup));
		myThrust.EnabledChanged += thrust_EnabledChanged;
		myThrust.ThrustOverrideChanged += MyThrust_ThrustOverrideChanged;
		myThrust.SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
		SlowdownFactor = Math.Max(myThrust.BlockDefinition.SlowdownFactor, SlowdownFactor);
		onRegisteredCallback?.Invoke();
		return true;
	}

	public override void Unregister(MyEntity entity, Vector3I forwardVector)
	{
		base.Unregister(entity, forwardVector);
		if (!(entity is MyThrust myThrust))
		{
			return;
		}
		myThrust.SlimBlock.ComponentStack.IsFunctionalChanged -= ComponentStack_IsFunctionalChanged;
		myThrust.ThrustOverrideChanged -= MyThrust_ThrustOverrideChanged;
		myThrust.EnabledChanged -= thrust_EnabledChanged;
		SlowdownFactor = 0f;
		Vector3I[] intDirections = Base6Directions.IntDirections;
		foreach (Vector3I key in intDirections)
		{
			foreach (FuelTypeData item in m_dataByFuelType)
			{
				foreach (MyEntity item2 in item.ThrustsByDirection[key])
				{
					if (item2 is MyThrust myThrust2)
					{
						SlowdownFactor = Math.Max(myThrust2.BlockDefinition.SlowdownFactor, SlowdownFactor);
					}
				}
			}
			foreach (MyConveyorConnectedGroup connectedGroup in ConnectedGroups)
			{
				foreach (FuelTypeData item3 in connectedGroup.DataByFuelType)
				{
					foreach (MyEntity item4 in item3.ThrustsByDirection[key])
					{
						if (item4 is MyThrust myThrust3)
						{
							SlowdownFactor = Math.Max(myThrust3.BlockDefinition.SlowdownFactor, SlowdownFactor);
						}
					}
				}
			}
		}
	}

	protected override void UpdateThrustStrength(HashSet<MyEntity> thrusters, float thrustForce)
	{
		foreach (MyEntity thruster in thrusters)
		{
			if (!(thruster is MyThrust myThrust))
			{
				continue;
			}
			if (thrustForce == 0f && !IsOverridden(myThrust))
			{
				myThrust.CurrentStrength = 0f;
				continue;
			}
			float num = CalculateForceMultiplier(myThrust, m_lastPlanetaryInfluence, m_lastPlanetaryInfluenceHasAtmosphere);
			MyResourceSinkComponent myResourceSinkComponent = ResourceSink(myThrust);
			if (IsOverridden(myThrust))
			{
				if (MySession.Static.CreativeMode && myThrust.IsWorking)
				{
					myThrust.CurrentStrength = num * myThrust.ThrustOverrideOverForceLen;
				}
				else
				{
					myThrust.CurrentStrength = num * myThrust.ThrustOverride * myResourceSinkComponent.SuppliedRatioByType(myThrust.FuelDefinition.Id) / myThrust.ThrustForce.Length();
				}
			}
			else if (IsUsed(myThrust))
			{
				myThrust.CurrentStrength = num * thrustForce * myResourceSinkComponent.SuppliedRatioByType(myThrust.FuelDefinition.Id);
			}
			else
			{
				myThrust.CurrentStrength = 0f;
			}
		}
	}

	private void MyThrust_ThrustOverrideChanged(MyThrust block, float newValue)
	{
		MarkDirty();
	}

	private void thrust_EnabledChanged(MyTerminalBlock obj)
	{
		if (CubeGrid != null)
		{
			MarkDirty();
			if (CubeGrid.Physics != null && !CubeGrid.Physics.RigidBody.IsActive)
			{
				CubeGrid.ActivatePhysics();
			}
		}
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		if (CubeGrid != null)
		{
			MarkDirty();
			if (CubeGrid.Physics != null && !CubeGrid.Physics.RigidBody.IsActive)
			{
				CubeGrid.ActivatePhysics();
			}
		}
	}

	private static bool IsOverridden(MyThrust thrust)
	{
		if (thrust != null && thrust.IsOverridden && thrust.Enabled && thrust.IsFunctional && (!thrust.CubeGrid.Components.TryGet<MyEntityThrustComponent>(out var component) || !component.AutopilotEnabled))
		{
			return true;
		}
		return false;
	}

	protected override bool RecomputeOverriddenParameters(MyEntity thrustEntity, FuelTypeData fuelData)
	{
		if (!(thrustEntity is MyThrust myThrust))
		{
			return false;
		}
		if (!IsOverridden(myThrust))
		{
			return false;
		}
		Vector3 vector = myThrust.ThrustOverride * -myThrust.ThrustForwardVector * CalculateForceMultiplier(thrustEntity, m_lastPlanetaryInfluence, m_lastPlanetaryInfluenceHasAtmosphere);
		float num = vector.Length() / myThrust.ThrustForce.Length() * myThrust.MaxPowerConsumption;
		if (fuelData.ThrustsByDirection[myThrust.ThrustForwardVector].Contains(thrustEntity))
		{
			fuelData.ThrustOverride += vector;
			fuelData.ThrustOverridePower += num;
		}
		return true;
	}

	protected override bool IsUsed(MyEntity thrustEntity)
	{
		if (!(thrustEntity is MyThrust myThrust))
		{
			return false;
		}
		if (myThrust.Enabled && myThrust.IsFunctional)
		{
			return !myThrust.IsOverridden;
		}
		return false;
	}

	protected override float CalculateForceMultiplier(MyEntity thrustEntity, float planetaryInfluence, bool inAtmosphere)
	{
		MyThrust obj = thrustEntity as MyThrust;
		float result = 1f;
		MyThrustDefinition blockDefinition = obj.BlockDefinition;
		if (blockDefinition.NeedsAtmosphereForInfluence && !inAtmosphere)
		{
			result = blockDefinition.EffectivenessAtMinInfluence;
		}
		else if (blockDefinition.MaxPlanetaryInfluence != blockDefinition.MinPlanetaryInfluence)
		{
			float value = (planetaryInfluence - blockDefinition.MinPlanetaryInfluence) * blockDefinition.InvDiffMinMaxPlanetaryInfluence;
			result = MathHelper.Lerp(blockDefinition.EffectivenessAtMinInfluence, blockDefinition.EffectivenessAtMaxInfluence, MathHelper.Clamp(value, 0f, 1f));
		}
		return result;
	}

	protected override float CalculateConsumptionMultiplier(MyEntity thrustEntity, float naturalGravityStrength)
	{
		if (!(thrustEntity is MyThrust myThrust))
		{
			return 1f;
		}
		return 1f + myThrust.BlockDefinition.ConsumptionFactorPerG * (naturalGravityStrength / 9.81f);
	}

	protected override float ForceMagnitude(MyEntity thrustEntity, float planetaryInfluence, bool inAtmosphere)
	{
		if (!(thrustEntity is MyThrust myThrust))
		{
			return 0f;
		}
		float num = ((thrustEntity is IMyThrust) ? (thrustEntity as IMyThrust).ThrustMultiplier : 1f);
		return myThrust.BlockDefinition.ForceMagnitude * num * CalculateForceMultiplier(myThrust, planetaryInfluence, inAtmosphere);
	}

	protected override float MaxPowerConsumption(MyEntity thrustEntity)
	{
		return (thrustEntity as MyThrust).MaxPowerConsumption;
	}

	protected override float MinPowerConsumption(MyEntity thrustEntity)
	{
		return (thrustEntity as MyThrust).MinPowerConsumption;
	}

	protected override MyDefinitionId FuelType(MyEntity thrustEntity)
	{
		MyThrust myThrust = thrustEntity as MyThrust;
		if (myThrust.FuelDefinition == null)
		{
			return MyResourceDistributorComponent.ElectricityId;
		}
		return myThrust.FuelDefinition.Id;
	}

	protected override bool IsThrustEntityType(MyEntity thrustEntity)
	{
		return thrustEntity is MyThrust;
	}

	protected override void AddToGroup(MyEntity thrustEntity, MyConveyorConnectedGroup group)
	{
		if (thrustEntity is MyThrust myThrust)
		{
			group.ResourceSink.IsPoweredChanged += myThrust.Sink_IsPoweredChanged;
		}
	}

	protected override void RemoveFromGroup(MyEntity thrustEntity, MyConveyorConnectedGroup group)
	{
		if (thrustEntity is MyThrust myThrust)
		{
			group.ResourceSink.IsPoweredChanged -= myThrust.Sink_IsPoweredChanged;
		}
	}

	protected override float CalculateMass()
	{
		MyGroups<MyCubeGrid, MyGridPhysicalDynamicGroupData>.Group obj = MyCubeGridGroups.Static.PhysicalDynamic.GetGroup(Entity);
		_ = Entity.Physics;
		float num = GetGridMass(CubeGrid);
		MyCubeGrid myCubeGrid = null;
		float num2 = 0f;
		if (obj != null)
		{
			float num3 = 0f;
			foreach (MyGroups<MyCubeGrid, MyGridPhysicalDynamicGroupData>.Node node in obj.Nodes)
			{
				MyCubeGrid nodeData = node.NodeData;
				if (nodeData.IsStatic || nodeData.Physics == null || MyFixedGrids.IsRooted(nodeData))
				{
					continue;
				}
				MyEntityThrustComponent myEntityThrustComponent = nodeData.Components.Get<MyEntityThrustComponent>();
				bool num4 = myEntityThrustComponent != null && myEntityThrustComponent.Enabled && myEntityThrustComponent.HasThrust && myEntityThrustComponent.DampenersEnabled;
				float gridMass = GetGridMass(nodeData);
				if (!num4)
				{
					num2 += gridMass;
					continue;
				}
				float residualMassInGravity = GetResidualMassInGravity(nodeData, myEntityThrustComponent, gridMass);
				if (residualMassInGravity > 0f)
				{
					num2 += residualMassInGravity;
					continue;
				}
				float radius = nodeData.PositionComp.LocalVolume.Radius;
				if (radius > num3 || (radius == num3 && (myCubeGrid == null || nodeData.EntityId > myCubeGrid.EntityId)))
				{
					num3 = radius;
					myCubeGrid = nodeData;
				}
			}
		}
		if (myCubeGrid == CubeGrid)
		{
			num += num2;
		}
		return num;
	}

	private static float GetResidualMassInGravity(MyCubeGrid grid, MyEntityThrustComponent thrustComp, float gridMass)
	{
		Vector3 gravity = grid.Physics.Gravity;
		float num = gravity.Length();
		if (num < 0.001f)
		{
			return 0f;
		}
		Matrix matrix = grid.PositionComp.WorldMatrixNormalizedInv.GetOrientation();
		return ComputeResidualMass(Vector3.TransformNormal(-gravity / num, matrix), num, gridMass, thrustComp.TotalMaxPositiveThrust, thrustComp.TotalMaxNegativeThrust);
	}

	/// <summary>
	/// Mass this grid cannot hold against current gravity via its own dampener. Mirrors the
	/// per-axis clamping in ComputeBaseThrust so a subgrid whose thrust axes poorly align with
	/// world-up (or has per-axis headroom above its dampener request) does not get credited
	/// for capacity it will not actually deliver.
	/// Pure function; grid/physics lookups stay in the caller.
	/// </summary>
	/// <param name="upLocal">Unit world-up vector expressed in the grid's local frame.</param>
	/// <param name="gravityMagnitude">|gravity| in m/s².</param>
	/// <param name="gridMass">Grid mass in kg.</param>
	/// <param name="maxPositiveThrust">Per-axis max force along local +X/+Y/+Z in N.</param>
	/// <param name="maxNegativeThrust">Per-axis max force magnitude along local -X/-Y/-Z in N (positive values).</param>
	internal static float ComputeResidualMass(Vector3 upLocal, float gravityMagnitude, float gridMass, Vector3 maxPositiveThrust, Vector3 maxNegativeThrust)
	{
		if (gravityMagnitude < 0.001f)
		{
			return 0f;
		}
		Vector3 vector = upLocal * (gravityMagnitude * gridMass);
		Vector3 vector2 = Vector3.Clamp(vector, -maxNegativeThrust, maxPositiveThrust);
		if (vector2 == vector)
		{
			return 0f;
		}
		return Math.Max(0f, gridMass - Vector3.Dot(vector2, upLocal) / gravityMagnitude);
	}

	private float GetGridMass(MyCubeGrid grid)
	{
		if (!Sync.IsServer)
		{
			if (MyFixedGrids.IsRooted(grid))
			{
				return 0f;
			}
			HkMassProperties? massProperties = grid.Physics.Shape.MassProperties;
			if (massProperties.HasValue)
			{
				return massProperties.Value.Mass;
			}
		}
		return grid.Physics.Mass;
	}

	public override void SetRelativeDampeningEntity(MyEntity entity)
	{
		if (entity != null)
		{
			Schedule();
		}
		else
		{
			MyGridPhysics physics = Entity.Physics;
			if ((physics == null || !physics.IsActive) && ControlThrust == Vector3.Zero && m_totalThrustOverride == Vector3.Zero && !IsDirty)
			{
				DeSchedule();
			}
		}
		m_relativeDampeningEntity = entity;
	}

	/// <inheritdoc />
	public override void MarkDirty(bool recomputePlanetaryInfluence = false)
	{
		base.MarkDirty(recomputePlanetaryInfluence);
		Schedule();
	}
}
