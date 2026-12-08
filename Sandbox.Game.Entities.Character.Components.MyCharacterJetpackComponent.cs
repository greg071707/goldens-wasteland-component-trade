using System;
using Havok;
using Sandbox.Definitions;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Utils;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using VRage.Audio;
using VRage.Game;
using VRage.Game.Components;
using VRage.ModAPI;
using VRage.Network;
using VRageMath;

namespace Sandbox.Game.Entities.Character.Components;

[MyComponentType(typeof(MyCharacterJetpackComponent))]
public class MyCharacterJetpackComponent : MyUpdatingEntityComponent, IMyCharacterComponent
{
	private class Sandbox_Game_Entities_Character_Components_MyCharacterJetpackComponent<>Actor : IActivator, IActivator<MyCharacterJetpackComponent>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyCharacterJetpackComponent();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyCharacterJetpackComponent CreateInstance()
		{
			return new MyCharacterJetpackComponent();
		}

		MyCharacterJetpackComponent IActivator<MyCharacterJetpackComponent>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public const float FuelLowThresholdPlayer = 0.25f;

	public const float FuelCriticalThresholdPlayer = 0.1f;

	public const float MinimumInputRequirement = 1E-06f;

	public const float ROTATION_FACTOR = 0.02f;

	private int m_lastPowerCheckFrame;

	private bool m_isPowered;

	private const float AUTO_ENABLE_JETPACK_INTERVAL = 1f;

	public Action<bool> OnPoweredChanged;

	private MyJetpackThrustComponent ThrustComp => Character.Components.Get<MyJetpackThrustComponent>();

	public MyEntityThrustComponent EntityThrustComponent => ThrustComp;

	public float CurrentAutoEnableDelay { get; set; }

	public float ForceMagnitude { get; private set; }

	public float MinPowerConsumption { get; private set; }

	public float MaxPowerConsumption { get; private set; }

	public Vector3 FinalThrust => ThrustComp.FinalThrust;

	public bool CanDrawThrusts => Character.ActualUpdateFrame >= 2;

	public bool DampenersTurnedOn => ThrustComp.DampenersEnabled;

	public MyGasProperties FuelDefinition { get; private set; }

	public MyFuelConverterInfo FuelConverterDefinition { get; private set; }

	public override string ComponentTypeDebugString => "Character Jetpack Component";

	public MyCharacter Character => (MyCharacter)Entity;

	public bool IsPowered
	{
		get
		{
			int gameplayFrameCounter = MySession.Static.GameplayFrameCounter;
			if (m_lastPowerCheckFrame < gameplayFrameCounter)
			{
				m_lastPowerCheckFrame = gameplayFrameCounter;
				CheckPower();
			}
			return m_isPowered;
		}
	}

	public bool DampenersEnabled
	{
		get
		{
			if (ThrustComp != null)
			{
				return ThrustComp.DampenersEnabled;
			}
			return false;
		}
	}

	public bool Running
	{
		get
		{
			if (TurnedOn && IsPowered)
			{
				return !Character.IsDead;
			}
			return false;
		}
	}

	internal bool UnlimitedPower { get; private set; }

	public bool TurnedOn { get; private set; }

	public float MinPlanetaryInfluence { get; private set; }

	public float MaxPlanetaryInfluence { get; private set; }

	public float EffectivenessAtMaxInfluence { get; private set; }

	public float EffectivenessAtMinInfluence { get; private set; }

	public bool NeedsAtmosphereForInfluence { get; private set; }

	public float ConsumptionFactorPerG { get; private set; }

	public bool IsFlying { get; private set; }

	public MyCharacterJetpackComponent()
	{
		CurrentAutoEnableDelay = 0f;
		TurnedOn = false;
		OnPoweredChanged = (Action<bool>)Delegate.Combine(OnPoweredChanged, new Action<bool>(PowerChangedInternal));
		UpdatingType = MyUpdateOrder.Simulation;
		NeedsUpdate = MyEntityUpdateEnum.EACH_FRAME;
	}

	private void PowerChangedInternal(bool obj)
	{
		if (!m_isPowered && TurnedOn)
		{
			TurnOnJetpack(newState: false);
		}
	}

	public virtual void Init(MyObjectBuilder_Character characterBuilder)
	{
		if (characterBuilder != null)
		{
			CurrentAutoEnableDelay = characterBuilder.AutoenableJetpackDelay;
			if (ThrustComp != null)
			{
				Character.Components.Remove<MyJetpackThrustComponent>();
			}
			MyObjectBuilder_ThrustDefinition thrustProperties = Character.Definition.Jetpack.ThrustProperties;
			FuelConverterDefinition = null;
			FuelConverterDefinition = ((!MyFakes.ENABLE_HYDROGEN_FUEL) ? new MyFuelConverterInfo
			{
				Efficiency = 1f
			} : Character.Definition.Jetpack.ThrustProperties.FuelConverter);
			MyDefinitionId defId = default;
			if (!FuelConverterDefinition.FuelId.IsNull())
			{
				defId = thrustProperties.FuelConverter.FuelId;
			}
			MyGasProperties definition = null;
			if (MyFakes.ENABLE_HYDROGEN_FUEL)
			{
				MyDefinitionManager.Static.TryGetDefinition<MyGasProperties>(defId, out definition);
			}
			FuelDefinition = definition ?? new MyGasProperties
			{
				Id = MyResourceDistributorComponent.ElectricityId,
				EnergyDensity = 1f
			};
			ForceMagnitude = thrustProperties.ForceMagnitude;
			MinPowerConsumption = thrustProperties.MinPowerConsumption;
			MaxPowerConsumption = thrustProperties.MaxPowerConsumption;
			MinPlanetaryInfluence = thrustProperties.MinPlanetaryInfluence;
			MaxPlanetaryInfluence = thrustProperties.MaxPlanetaryInfluence;
			EffectivenessAtMinInfluence = thrustProperties.EffectivenessAtMinInfluence;
			EffectivenessAtMaxInfluence = thrustProperties.EffectivenessAtMaxInfluence;
			NeedsAtmosphereForInfluence = thrustProperties.NeedsAtmosphereForInfluence;
			ConsumptionFactorPerG = thrustProperties.ConsumptionFactorPerG;
			UnlimitedPower = Character.Definition.Jetpack.UnlimitedPower;
			MyJetpackThrustComponent myJetpackThrustComponent = new MyJetpackThrustComponent();
			myJetpackThrustComponent.Init();
			Character.Components.Add(myJetpackThrustComponent);
			myJetpackThrustComponent.DampenersEnabled = characterBuilder.DampenersEnabled;
			Vector3I[] intDirections = Base6Directions.IntDirections;
			foreach (Vector3I forwardVector in intDirections)
			{
				myJetpackThrustComponent.Register(Character, forwardVector);
			}
			myJetpackThrustComponent.ResourceSink(Character).TemporaryConnectedEntity = Character;
			Character.SuitRechargeDistributor.AddSink(myJetpackThrustComponent.ResourceSink(Character));
			TurnOnJetpack(characterBuilder.JetpackEnabled, fromInit: true, fromLoad: true);
		}
	}

	public virtual void GetObjectBuilder(MyObjectBuilder_Character characterBuilder)
	{
		characterBuilder.DampenersEnabled = DampenersTurnedOn;
		bool jetpackEnabled = TurnedOn;
		if (MySession.Static.ControlledEntity is MyCockpit)
		{
			jetpackEnabled = (MySession.Static.ControlledEntity as MyCockpit).PilotJetpackEnabledBackup;
		}
		characterBuilder.JetpackEnabled = jetpackEnabled;
		characterBuilder.AutoenableJetpackDelay = CurrentAutoEnableDelay;
	}

	public override void OnBeforeRemovedFromContainer()
	{
		base.OnBeforeRemovedFromContainer();
		if (!Entity.MarkedForClose)
		{
			Character.SuitRechargeDistributor.RemoveSink(ThrustComp.ResourceSink(Character), resetSinkInput: true, Entity.MarkedForClose);
		}
	}

	public override void UpdateSimulate()
	{
		ThrustComp?.UpdateBeforeSimulation(Sync.IsServer || Character == MySession.Static.LocalCharacter, Character.RelativeDampeningEntity);
		Character.UpdateMovement();
	}

	public void OnCharacterDead()
	{
		TurnOnJetpack(newState: false);
	}

	public void TurnOnJetpack(bool newState, bool fromInit = false, bool fromLoad = false)
	{
		MyEntityController controller = Character.ControllerInfo.Controller;
		newState = newState && MySession.Static.Settings.EnableJetpack;
		newState = newState && Character.Definition.Jetpack != null;
		newState = newState && (!MySession.Static.SurvivalMode || MyFakes.ENABLE_JETPACK_IN_SURVIVAL || controller == null || MySession.Static.CreativeToolsEnabled(controller.Player.Id.SteamId));
		bool flag = TurnedOn != newState;
		TurnedOn = newState;
		ThrustComp.Enabled = newState;
		ThrustComp.ControlThrust = Vector3.Zero;
		ThrustComp.MarkDirty();
		ThrustComp.UpdateBeforeSimulation(updateDampeners: true, Character.RelativeDampeningEntity);
		if (!ThrustComp.Enabled)
		{
			ThrustComp.SetRequiredFuelInput(ref FuelDefinition.Id, 1E-06f, null);
		}
		ThrustComp.ResourceSink(Character).Update();
		if (!Character.ControllerInfo.IsLocallyControlled() && !fromInit && !Sync.IsServer)
		{
			return;
		}
		MyCharacterMovementEnum currentMovementState = Character.GetCurrentMovementState();
		if (currentMovementState == MyCharacterMovementEnum.Sitting)
		{
			return;
		}
		if (TurnedOn)
		{
			Character.StopFalling();
		}
		bool flag2 = false;
		bool flag3 = newState;
		if ((!IsPowered & flag3) && ((Character.ControllerInfo.Controller != null && !MySession.Static.CreativeToolsEnabled(Character.ControllerInfo.Controller.Player.Id.SteamId)) || (MySession.Static.LocalCharacter != Character && !Sync.IsServer)))
		{
			flag3 = false;
			flag2 = true;
		}
		if (flag3)
		{
			if (Character.IsOnLadder)
			{
				Character.GetOffLadder();
			}
			Character.UsingEntity = null;
		}
		if (flag && !Character.IsDead)
		{
			Character.UpdateCharacterPhysics();
		}
		if (((MySession.Static.ControlledEntity == Character) & flag) && !fromLoad && flag2)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudUnable);
			TurnedOn = false;
			ThrustComp.Enabled = false;
			ThrustComp.ControlThrust = Vector3.Zero;
			ThrustComp.MarkDirty();
			ThrustComp.UpdateBeforeSimulation(updateDampeners: true, Character.RelativeDampeningEntity);
			ThrustComp.SetRequiredFuelInput(ref FuelDefinition.Id, 1E-06f, null);
			ThrustComp.ResourceSink(Character).Update();
		}
		MyCharacterProxy characterProxy = Character.Physics.CharacterProxy;
		if (characterProxy != null)
		{
			MatrixD worldMatrix = Character.WorldMatrix;
			characterProxy.SetForwardAndUp(worldMatrix.Forward, worldMatrix.Up);
			characterProxy.EnableFlyingState(Running);
			if (currentMovementState != MyCharacterMovementEnum.Died && !Character.IsOnLadder)
			{
				if (!Running && (characterProxy.GetState() == HkCharacterStateType.HK_CHARACTER_IN_AIR || characterProxy.GetState() == (HkCharacterStateType)5))
				{
					Character.StartFalling();
				}
				else if (currentMovementState != MyCharacterMovementEnum.Standing && !newState)
				{
					Character.PlayCharacterAnimation("Idle", MyBlendOption.Immediate, MyFrameOption.Loop, 0.2f);
					Character.SetCurrentMovementState(MyCharacterMovementEnum.Standing);
					currentMovementState = Character.GetCurrentMovementState();
				}
			}
			if (Running && currentMovementState != MyCharacterMovementEnum.Died)
			{
				Character.PlayCharacterAnimation("Jetpack", MyBlendOption.Immediate, MyFrameOption.Loop, 0f);
				Character.SetCurrentMovementState(MyCharacterMovementEnum.Flying);
				Character.SetLocalHeadAnimation(0f, 0f, 0.3f);
				characterProxy.PosX = 0f;
				characterProxy.PosY = 0f;
			}
			if (!fromLoad && !newState && Character.Physics.Gravity.LengthSquared() <= 0.1f)
			{
				CurrentAutoEnableDelay = -1f;
			}
		}
		else if (Running && currentMovementState != MyCharacterMovementEnum.Died)
		{
			Character.PlayCharacterAnimation("Jetpack", MyBlendOption.Immediate, MyFrameOption.Loop, 0f);
			Character.SetLocalHeadAnimation(0f, 0f, 0.3f);
		}
	}

	public void UpdateFall()
	{
		if (!(CurrentAutoEnableDelay < 1f))
		{
			ThrustComp.DampenersEnabled = true;
			TurnOnJetpack(newState: true);
			CurrentAutoEnableDelay = -1f;
		}
	}

	public void MoveAndRotate(ref Vector3 moveIndicator, ref Vector2 rotationIndicator, float roll, bool canRotate)
	{
		MyCharacterProxy characterProxy = Character.Physics.CharacterProxy;
		ThrustComp.ControlThrust = Vector3.Zero;
		Character.SwitchAnimation(MyCharacterMovementEnum.Flying);
		Character.SetCurrentMovementState(MyCharacterMovementEnum.Flying);
		IsFlying = moveIndicator.LengthSquared() != 0f;
		HkCharacterStateType hkCharacterStateType = characterProxy?.GetState() ?? HkCharacterStateType.HK_CHARACTER_ON_GROUND;
		if (hkCharacterStateType == HkCharacterStateType.HK_CHARACTER_IN_AIR || hkCharacterStateType == (HkCharacterStateType)5)
		{
			Character.PlayCharacterAnimation("Jetpack", MyBlendOption.Immediate, MyFrameOption.Loop, 0.2f);
			Character.CanJump = true;
		}
		MatrixD worldMatrix = Character.WorldMatrix;
		if (canRotate)
		{
			MatrixD matrixD = MatrixD.Identity;
			MatrixD matrixD2 = MatrixD.Identity;
			MatrixD matrixD3 = MatrixD.Identity;
			if (Math.Abs(rotationIndicator.X) > float.Epsilon)
			{
				if (Character.Definition.VerticalPositionFlyingOnly)
				{
					Character.SetHeadLocalXAngle(Character.HeadLocalXAngle - rotationIndicator.X * Character.RotationSpeed);
				}
				else
				{
					matrixD = MatrixD.CreateFromAxisAngle(worldMatrix.Right, (0f - rotationIndicator.X) * Character.RotationSpeed * 0.02f);
				}
			}
			if (Math.Abs(rotationIndicator.Y) > float.Epsilon)
			{
				matrixD2 = MatrixD.CreateFromAxisAngle(worldMatrix.Up, (0f - rotationIndicator.Y) * Character.RotationSpeed * 0.02f);
			}
			if (!Character.Definition.VerticalPositionFlyingOnly && Math.Abs(roll) > float.Epsilon)
			{
				matrixD3 = MatrixD.CreateFromAxisAngle(worldMatrix.Forward, roll * 0.02f);
			}
			float y = Character.ModelCollision.BoundingBoxSizeHalf.Y;
			Vector3D vector3D = Character.Physics.GetWorldMatrix().Translation + worldMatrix.Up * y;
			MatrixD matrixD4 = matrixD * matrixD2 * matrixD3;
			MatrixD orientation = worldMatrix.GetOrientation();
			orientation *= matrixD4;
			orientation.Translation = vector3D - orientation.Up * y;
			Character.WorldMatrix = orientation;
			Character.ClearShapeContactPoints();
		}
		Vector3 vector = moveIndicator;
		if (Character.Definition.VerticalPositionFlyingOnly)
		{
			float num = Math.Sign(Character.HeadLocalXAngle);
			double num2 = Math.Abs(MathHelper.ToRadians(Character.HeadLocalXAngle));
			double y2 = 1.95;
			double num3 = Math.Pow(num2, y2);
			num3 *= num2 / Math.Pow(MathHelper.ToRadians(89f), y2);
			MatrixD matrix = MatrixD.CreateFromAxisAngle(Vector3D.Right, (double)num * num3);
			vector = Vector3D.Transform(vector, matrix);
		}
		ThrustComp.ControlThrust += vector;
	}

	public bool UpdatePhysicalMovement()
	{
		CheckPower();
		if (!Running)
		{
			return false;
		}
		MyPhysicsBody physics = Character.Physics;
		MyCharacterProxy characterProxy = physics.CharacterProxy;
		if (characterProxy != null && characterProxy.LinearVelocity.Length() < 0.001f)
		{
			characterProxy.LinearVelocity = Vector3.Zero;
		}
		float num = 1f;
		HkRigidBody rigidBody = physics.RigidBody;
		if (rigidBody != null)
		{
			rigidBody.Gravity = Vector3.Zero;
			if (MySession.Static.SurvivalMode || MyFakes.ENABLE_PLANETS_JETPACK_LIMIT_IN_CREATIVE)
			{
				Vector3 vector = num * MyGravityProviderSystem.CalculateNaturalGravityInPoint(Character.PositionComp.WorldAABB.Center);
				if (vector != Vector3.Zero)
				{
					rigidBody.Gravity = vector * MyPerGameSettings.CharacterGravityMultiplier;
				}
			}
			return true;
		}
		if (characterProxy != null)
		{
			characterProxy.Gravity = Vector3.Zero;
			if (MySession.Static.SurvivalMode || MyFakes.ENABLE_PLANETS_JETPACK_LIMIT_IN_CREATIVE)
			{
				Vector3 vector2 = num * MyGravityProviderSystem.CalculateNaturalGravityInPoint(Character.PositionComp.WorldAABB.Center);
				if (vector2 != Vector3.Zero)
				{
					characterProxy.Gravity = vector2 * MyPerGameSettings.CharacterGravityMultiplier;
				}
			}
			return true;
		}
		return false;
	}

	private void CheckPower()
	{
		bool isPowered = m_isPowered;
		m_isPowered = ((MySession.Static.LocalCharacter == Character || Sync.IsServer) && Character.ControllerInfo.Controller != null && MySession.Static.CreativeToolsEnabled(Character.ControllerInfo.Controller.Player.Id.SteamId)) || MySession.Static.CreativeToolsEnabled(Character.ControlSteamId) || UnlimitedPower || (ThrustComp != null && ThrustComp.IsThrustPoweredByType(Character, ref FuelDefinition.Id));
		if (isPowered != m_isPowered)
		{
			OnPoweredChanged.InvokeIfNotNull(m_isPowered);
		}
	}

	public void EnableDampeners(bool enable)
	{
		if (DampenersTurnedOn != enable)
		{
			ThrustComp.DampenersEnabled = enable;
		}
	}

	public void SwitchDamping()
	{
		if (Character.GetCurrentMovementState() != MyCharacterMovementEnum.Died)
		{
			EnableDampeners(!DampenersTurnedOn);
		}
	}

	public void SwitchThrusts()
	{
		if (Character.GetCurrentMovementState() != MyCharacterMovementEnum.Died)
		{
			TurnOnJetpack(!TurnedOn);
		}
	}

	public void ClearMovement()
	{
		ThrustComp.ControlThrust = Vector3.Zero;
	}
}
