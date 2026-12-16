using System;
using Havok;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Utils;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.Models;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.Input;
using VRage.Network;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.Entities.Character.Components;

[MyComponentType(typeof(MyCharacterLadderComponent))]
[MyComponentBuilder(typeof(MyObjectBuilder_CharacterLadderComponent), true)]
public class MyCharacterLadderComponent : MyUpdatingEntityComponent, IMyCharacterComponent
{
	protected sealed class GetOnLadder_Request<>System_Int64 : ICallSite<MyCharacterLadderComponent, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacterLadderComponent @this, in long ladderId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.GetOnLadder_Request(ladderId);
		}
	}

	protected sealed class GetOnLadder_Failed<> : ICallSite<MyCharacterLadderComponent, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacterLadderComponent @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.GetOnLadder_Failed();
		}
	}

	protected sealed class GetOnLadder_Implementation<>System_Int64#System_Boolean#System_Nullable`1<VRage_Game_MyObjectBuilder_Character<>LadderInfo> : ICallSite<MyCharacterLadderComponent, long, bool, MyObjectBuilder_Character.LadderInfo?, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacterLadderComponent @this, in long ladderId, in bool resetPosition, in MyObjectBuilder_Character.LadderInfo? newLadderInfo, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.GetOnLadder_Implementation(ladderId, resetPosition, newLadderInfo);
		}
	}

	protected sealed class GetOffLadder_Implementation<> : ICallSite<MyCharacterLadderComponent, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacterLadderComponent @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.GetOffLadder_Implementation();
		}
	}

	private class Sandbox_Game_Entities_Character_Components_MyCharacterLadderComponent<>Actor : IActivator, IActivator<MyCharacterLadderComponent>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyCharacterLadderComponent();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyCharacterLadderComponent CreateInstance()
		{
			return new MyCharacterLadderComponent();
		}

		MyCharacterLadderComponent IActivator<MyCharacterLadderComponent>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private const float GET_ON_DISTANCE_TOLERANCE_FACTOR = 3f;

	private MatrixD m_baseMatrix;

	private HkBreakableConstraintData m_constraintBreakableData;

	private HkFixedConstraintData m_constraintData;

	private HkConstraint m_constraintInstance;

	private int m_currentLadderStep;

	private MyCharacterLadderComponentDefinition m_definition;

	private bool m_enableJetpackOnExit;

	private MyHudNotification m_ladderBlockedNotification;

	private long? m_ladderIdInit;

	private Vector3 m_ladderIncrementToBase;

	private Vector3 m_ladderIncrementToBaseServer;

	private MyObjectBuilder_Character.LadderInfo? m_ladderInfoInit;

	private MyHudNotification m_ladderJumpOffNotification;

	private MyHudNotification m_ladderOffNotification;

	private MyHudNotification m_ladderUpDownNotification;

	private bool m_needReconnectLadder;

	private MyCubeGrid m_oldLadderGrid;

	private float m_stepIncrement;

	private int m_stepsPerAnimation;

	internal bool IsOnLadder => Ladder != null;

	internal MyLadder Ladder { get; private set; }

	public override string ComponentTypeDebugString => "MyCharacterLadderComponent";

	public Vector3 LadderIncrementToBase => m_ladderIncrementToBase;

	public MyCharacter Character => (MyCharacter)Entity;

	public override void Init(MyComponentDefinitionBase definition)
	{
		base.Init(definition);
		m_definition = definition as MyCharacterLadderComponentDefinition;
	}

	public override void OnBeforeRemovedFromContainer()
	{
		if (IsOnLadder)
		{
			ChangeLadder(null);
		}
		base.OnBeforeRemovedFromContainer();
	}

	public void OnCharacterDead()
	{
		if (IsOnLadder)
		{
			GetOffLadder_Implementation();
		}
	}

	public void SetLadderIncrementToBaseServer(Vector3 value)
	{
		m_ladderIncrementToBaseServer = value;
	}

	public MatrixD GetLadderWorldMatrix()
	{
		if (Ladder == null)
		{
			return MatrixD.Identity;
		}
		return m_baseMatrix * Ladder.WorldMatrix;
	}

	public void ReadLadderDataFromObjectBuilder(MyObjectBuilder_Character objectBuilder)
	{
		if (!m_ladderIdInit.HasValue && objectBuilder != null && objectBuilder.UsingLadder.HasValue)
		{
			m_ladderIdInit = objectBuilder.UsingLadder;
			m_ladderInfoInit = objectBuilder.UsingLadderInfo;
		}
	}

	public override void OnAddedToContainer()
	{
		base.OnAddedToContainer();
		NeedsUpdateBeforeSimulation = true;
		NeedsUpdateAfterSimulation = true;
	}

	public override void Deserialize(MyObjectBuilder_ComponentBase objectBuilder)
	{
		base.Deserialize(objectBuilder);
		if (objectBuilder is MyObjectBuilder_CharacterLadderComponent myObjectBuilder_CharacterLadderComponent)
		{
			m_ladderIdInit = myObjectBuilder_CharacterLadderComponent.LadderId;
			m_ladderInfoInit = myObjectBuilder_CharacterLadderComponent.LadderInfo;
			m_enableJetpackOnExit = myObjectBuilder_CharacterLadderComponent.EnableJetpackOnExit;
		}
	}

	public override MyObjectBuilder_ComponentBase Serialize(bool copy = false)
	{
		MyObjectBuilder_CharacterLadderComponent myObjectBuilder_CharacterLadderComponent;
		if ((myObjectBuilder_CharacterLadderComponent = base.Serialize(copy) as MyObjectBuilder_CharacterLadderComponent) == null)
		{
			myObjectBuilder_CharacterLadderComponent = new MyObjectBuilder_CharacterLadderComponent();
		}
		if (IsOnLadder)
		{
			myObjectBuilder_CharacterLadderComponent.LadderId = Ladder.EntityId;
			myObjectBuilder_CharacterLadderComponent.LadderInfo = new MyObjectBuilder_Character.LadderInfo
			{
				BaseMatrix = new MyPositionAndOrientation(m_baseMatrix),
				IncrementToBase = m_ladderIncrementToBase,
				EnableJetpackOnExit = m_enableJetpackOnExit
			};
		}
		else
		{
			myObjectBuilder_CharacterLadderComponent.LadderId = null;
			myObjectBuilder_CharacterLadderComponent.LadderInfo = null;
		}
		myObjectBuilder_CharacterLadderComponent.EnableJetpackOnExit = m_enableJetpackOnExit;
		return myObjectBuilder_CharacterLadderComponent;
	}

	public override void UpdateBeforeSimulation()
	{
		if (m_ladderIdInit.HasValue && m_definition != null && Character.Physics != null && MyEntities.TryGetEntityById(m_ladderIdInit.Value, out MyLadder entity, false))
		{
			GetOnLadder_Implementation(entity.EntityId, resetPosition: false, m_ladderInfoInit);
			m_ladderIdInit = null;
			m_ladderInfoInit = null;
		}
		if (m_needReconnectLadder)
		{
			m_needReconnectLadder = false;
			ReconnectConstraint(m_oldLadderGrid, Ladder?.CubeGrid);
			m_oldLadderGrid = null;
		}
		if (!m_ladderIdInit.HasValue && !m_needReconnectLadder)
		{
			UpdatingType &= ~MyUpdateOrder.BeforeSimulation;
		}
	}

	public override void UpdateAfterSimulation()
	{
		UpdateLadder();
	}

	public void GetOnLadder(MyLadder ladder)
	{
		if (Character.ResponsibleForUpdate(Sync.Clients.LocalClient))
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacterLadderComponent x) => x.GetOnLadder_Request, ladder.EntityId);
		}
	}

	internal void GetOffLadder()
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacterLadderComponent x) => x.GetOffLadder_Implementation);
	}

	public Vector3 ProceedLadderMovement(Vector3 moveIndicator)
	{
		return ProceedLadderMovementInternal(moveIndicator);
	}

	[Event(null, 205)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	private void GetOnLadder_Request(long ladderId)
	{
		if (!Sync.IsServer || !MyEntities.TryGetEntityById(ladderId, out MyLadder entity, false))
		{
			return;
		}
		float num = MyConstants.DEFAULT_INTERACTIVE_DISTANCE * 3f;
		if (entity.PositionComp.WorldAABB.DistanceSquared(Character.PositionComp.GetPosition()) > (double)(num * num))
		{
			return;
		}
		MatrixD worldMatrix = entity.PositionComp.WorldMatrixRef;
		if (!Character.CanPlaceCharacter(ref worldMatrix, useCharacterCenter: true, checkCharacters: true, Character))
		{
			ulong value = MyEventContext.Current.Sender.Value;
			MyMultiplayer.RaiseEvent(this, (MyCharacterLadderComponent x) => x.GetOnLadder_Failed, new EndpointId(value));
		}
		else
		{
			MyMultiplayer.RaiseEvent<MyCharacterLadderComponent, long, bool, MyObjectBuilder_Character.LadderInfo?>(this, (MyCharacterLadderComponent x) => x.GetOnLadder_Implementation, entity.EntityId, arg3: true, null);
		}
	}

	[Event(null, 229)]
	[Reliable]
	[Client]
	private void GetOnLadder_Failed()
	{
		if (m_ladderBlockedNotification == null && Character == MySession.Static.LocalCharacter)
		{
			m_ladderBlockedNotification = new MyHudNotification(MySpaceTexts.NotificationHintLadderBlocked, 2500, "Red");
		}
		MyHud.Notifications.Add(m_ladderBlockedNotification);
	}

	[Event(null, 238)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private void GetOnLadder_Implementation(long ladderId, bool resetPosition = true, MyObjectBuilder_Character.LadderInfo? newLadderInfo = null)
	{
		if (MyEntities.TryGetEntityById(ladderId, out MyLadder entity, false) && !IsOnLadder)
		{
			if (!Character.IsClientPredicted)
			{
				Character.ForceDisablePrediction = false;
				Character.UpdatePredictionFlag();
			}
			Character.MoveIndicator = Vector3.Zero;
			ChangeLadder(entity, resetPosition, newLadderInfo);
			Character.StopFalling();
			Character.SwitchToWeapon(null, null, sync: false);
			if (Character.JetpackComp != null)
			{
				m_enableJetpackOnExit = Character.JetpackComp.TurnedOn || (newLadderInfo.HasValue && newLadderInfo.Value.EnableJetpackOnExit);
				Character.JetpackComp.TurnOnJetpack(newState: false);
			}
			Character.SetCurrentMovementState(MyCharacterMovementEnum.Ladder);
			Character.Physics.CharacterProxy?.EnableLadderState(enable: true);
			Character.UpdateNearFlag();
			Character.Physics.ClearSpeed();
			Character.Physics.LinearVelocity = entity.CubeGrid.Physics.GetVelocityAtPoint(Character.WorldMatrix.Translation);
			m_currentLadderStep = 0;
			m_stepsPerAnimation = 59;
			m_stepIncrement = 2f * entity.DistanceBetweenPoles / (float)m_stepsPerAnimation;
			Character.StopUpperAnimation(0f);
			Character.TriggerCharacterAnimationEvent(m_definition.GetOnLadderAnimation, sync: false);
			if (Character.Physics.CharacterProxy != null)
			{
				Character.Physics.CharacterProxy.AtLadder = true;
			}
			UpdateLadderNotifications();
		}
	}

	[Event(null, 292)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	internal void GetOffLadder_Implementation()
	{
		if (!IsOnLadder || Character.Physics == null || Character.IsDead)
		{
			return;
		}
		MyLadder ladder = Ladder;
		ChangeLadder(null);
		UpdateLadderNotifications();
		if (Character.Physics.CharacterProxy != null)
		{
			Character.Physics.CharacterProxy.AtLadder = false;
			Character.Physics.CharacterProxy.EnableLadderState(enable: false);
		}
		m_currentLadderStep = 0;
		Character.TriggerCharacterAnimationEvent(m_definition.GetOffLadderAnimation, sync: false);
		if (Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderOut)
		{
			Character.SetCurrentJumpTime(0.2f);
			Character.Stand();
		}
		else
		{
			Character.StartFalling();
		}
		Vector3 linearVelocity = ladder.Parent.Physics.LinearVelocity;
		Character.Physics.LinearVelocity = linearVelocity;
		if (m_enableJetpackOnExit)
		{
			if (ladder.Parent.Physics.LinearVelocity.LengthSquared() > 100f)
			{
				Character.SetRelativeDampening(ladder.Parent);
			}
			else
			{
				Character.JetpackComp?.TurnOnJetpack(newState: true);
			}
		}
	}

	private void AddLadderConstraint(MyCubeGrid ladderGrid)
	{
		MyCharacterProxy characterProxy = Character.Physics.CharacterProxy;
		if (characterProxy != null)
		{
			characterProxy.GetHitRigidBody().UpdateMotionType(HkMotionType.Dynamic);
			m_constraintData = new HkFixedConstraintData();
			if (Sync.IsServer)
			{
				m_constraintBreakableData = new HkBreakableConstraintData(m_constraintData);
				m_constraintBreakableData.ReapplyVelocityOnBreak = false;
				m_constraintBreakableData.RemoveFromWorldOnBrake = false;
				m_constraintBreakableData.Threshold = m_definition.ConstraintBreakThreshold;
			}
			else if (m_constraintBreakableData != null)
			{
				m_constraintBreakableData = null;
			}
			m_constraintInstance = new HkConstraint(ladderGrid.Physics.RigidBody, characterProxy.GetHitRigidBody(), (HkConstraintData)(((object)m_constraintBreakableData) ?? ((object)m_constraintData)));
			ladderGrid.Physics.AddConstraint(m_constraintInstance);
			m_constraintInstance.SetVirtualMassInverse(Vector4.Zero, Vector4.One);
		}
	}

	private void CloseLadderConstraint(MyCubeGrid ladderGrid)
	{
		if (Character.Physics.CharacterProxy != null)
		{
			if (m_constraintInstance != null && ladderGrid != null)
			{
				ladderGrid.Physics?.RemoveConstraint(m_constraintInstance);
				m_constraintInstance.Dispose();
				m_constraintInstance = null;
			}
			if (m_constraintBreakableData != null)
			{
				m_constraintData.Dispose();
				m_constraintBreakableData = null;
			}
			m_constraintData = null;
		}
	}

	private void ReconnectConstraint(MyCubeGrid oldLadderGrid, MyCubeGrid newLadderGrid)
	{
		CloseLadderConstraint(oldLadderGrid);
		if (newLadderGrid != null)
		{
			AddLadderConstraint(newLadderGrid);
			if (Character.Physics?.CharacterProxy != null && m_constraintInstance != null)
			{
				SetCharacterLadderConstraint(Character.PositionComp.WorldMatrixRef);
			}
		}
	}

	private void UpdateLadderNotifications()
	{
		if (Character != MySession.Static.LocalCharacter)
		{
			return;
		}
		MyStringId context = MySession.Static.ControlledEntity?.ControlContext ?? MySpaceBindingCreator.CX_BASE;
		if (IsOnLadder)
		{
			if (m_ladderOffNotification == null)
			{
				m_ladderOffNotification = new MyHudNotification(MySpaceTexts.NotificationHintPressToGetDownFromLadder, 0, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 0, MyNotificationLevel.Control);
				if (!MyInput.Static.IsJoystickConnected() || !MyInput.Static.IsJoystickLastUsed)
				{
					m_ladderOffNotification.SetTextFormatArguments("[" + MyInput.Static.GetGameControl(MyControlsSpace.USE).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]");
				}
				else
				{
					m_ladderOffNotification.SetTextFormatArguments(MyControllerHelper.GetCodeForControl(context, MyControlsSpace.USE));
				}
				MyHud.Notifications.Add(m_ladderOffNotification);
			}
			if (m_ladderUpDownNotification == null)
			{
				m_ladderUpDownNotification = new MyHudNotification(MySpaceTexts.NotificationHintPressToClimbUpDown, 0, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 0, MyNotificationLevel.Control);
				if (!MyInput.Static.IsJoystickConnected() || !MyInput.Static.IsJoystickLastUsed)
				{
					m_ladderUpDownNotification.SetTextFormatArguments("[" + MyInput.Static.GetGameControl(MyControlsSpace.FORWARD).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]", "[" + MyInput.Static.GetGameControl(MyControlsSpace.BACKWARD).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]");
				}
				else
				{
					m_ladderUpDownNotification.SetTextFormatArguments(MyControllerHelper.GetCodeForControl(context, MyControlsSpace.FORWARD), MyControllerHelper.GetCodeForControl(context, MyControlsSpace.BACKWARD));
				}
				MyHud.Notifications.Add(m_ladderUpDownNotification);
			}
			if (m_ladderJumpOffNotification == null)
			{
				m_ladderJumpOffNotification = new MyHudNotification(MySpaceTexts.NotificationHintPressToJumpOffLadder, 0, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 0, MyNotificationLevel.Control);
				if (!MyInput.Static.IsJoystickConnected() || !MyInput.Static.IsJoystickLastUsed)
				{
					m_ladderJumpOffNotification.SetTextFormatArguments("[" + MyInput.Static.GetGameControl(MyControlsSpace.JUMP).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]");
				}
				else
				{
					m_ladderJumpOffNotification.SetTextFormatArguments(MyControllerHelper.GetCodeForControl(context, MyControlsSpace.JUMP));
				}
				MyHud.Notifications.Add(m_ladderJumpOffNotification);
			}
		}
		else
		{
			if (m_ladderOffNotification != null)
			{
				MyHud.Notifications.Remove(m_ladderOffNotification);
				m_ladderOffNotification = null;
			}
			if (m_ladderUpDownNotification != null)
			{
				MyHud.Notifications.Remove(m_ladderUpDownNotification);
				m_ladderUpDownNotification = null;
			}
			if (m_ladderJumpOffNotification != null)
			{
				MyHud.Notifications.Remove(m_ladderJumpOffNotification);
				m_ladderJumpOffNotification = null;
			}
		}
	}

	private void StartStep(bool forceStartAnimation)
	{
		if ((m_currentLadderStep == 0) | forceStartAnimation)
		{
			string eventName = ((Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderUp) ? m_definition.LadderUpAnimation : m_definition.LadderDownAnimation);
			Character.TriggerCharacterAnimationEvent(eventName, sync: false);
		}
		if (m_currentLadderStep == 0)
		{
			m_currentLadderStep = m_stepsPerAnimation;
		}
	}

	private void UpdateLadder()
	{
		if (!IsOnLadder || Ladder.MarkedForClose || m_needReconnectLadder)
		{
			return;
		}
		if (Sync.IsServer && m_constraintInstance != null && m_constraintBreakableData != null && m_constraintBreakableData.getIsBroken(m_constraintInstance))
		{
			GetOffLadder();
		}
		if (m_currentLadderStep > 0)
		{
			Vector3D translation = Character.PositionComp.WorldMatrixRef.Translation;
			float num = m_stepIncrement;
			if (Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderDown)
			{
				num = 0f - num;
			}
			if (Character.Physics.CharacterProxy == null && Vector3.Distance(m_ladderIncrementToBase, m_ladderIncrementToBaseServer) > 0.13f)
			{
				m_ladderIncrementToBase = m_ladderIncrementToBaseServer;
			}
			m_ladderIncrementToBase.Y += num;
			Vector3 movementDelta = Character.WorldMatrix.Up * num;
			MyLadder myLadder = CheckBottomLadder(translation, ref movementDelta, out var isHit);
			MyLadder myLadder2 = CheckTopLadder(translation, ref movementDelta, out isHit);
			if ((Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderUp && myLadder2 != null) || (Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderDown && myLadder != null) || Character.Physics.CharacterProxy == null || Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderOut)
			{
				MyLadder myLadder3 = CheckMiddleLadder(translation + Character.WorldMatrix.Up * 0.10000000149011612, ref movementDelta);
				MyLadder myLadder4 = CheckMiddleLadder(translation - Character.WorldMatrix.Up * 0.10000000149011612, ref movementDelta);
				if (myLadder3 == myLadder4 && myLadder4 != Ladder && myLadder4 != null)
				{
					ChangeLadder(myLadder4);
				}
				if (Character.Physics.CharacterProxy != null && m_currentLadderStep < 20 && Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderOut)
				{
					Vector3 vector = new Vector3(0f, 0.001f, 0.025f);
					m_ladderIncrementToBase.Y += vector.Y - num;
					m_ladderIncrementToBase.Z += vector.Z;
				}
				MatrixD characterLadderConstraint = m_baseMatrix * Ladder.WorldMatrix;
				characterLadderConstraint.Translation += Character.WorldMatrix.Up * m_ladderIncrementToBase.Y;
				characterLadderConstraint.Translation += Character.WorldMatrix.Forward * m_ladderIncrementToBase.Z;
				if (Character.Physics.CharacterProxy != null && m_constraintInstance != null)
				{
					SetCharacterLadderConstraint(characterLadderConstraint);
				}
			}
			m_currentLadderStep--;
			if (m_currentLadderStep == 0)
			{
				if (Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderUp || Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderDown)
				{
					Character.SetCurrentMovementState(MyCharacterMovementEnum.Ladder);
				}
				else if (Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderOut && Sync.IsServer)
				{
					Vector3 linearVelocity = Ladder.Parent.Physics.LinearVelocity;
					Vector3 position = Ladder.StopMatrix.Translation;
					if (Vector3.Dot(Character.WorldMatrix.Up, Ladder.PositionComp.WorldMatrixRef.Up) < 0f)
					{
						position = new Vector3(position.X, 0f - position.Y, position.Z);
					}
					Vector3D pos = Vector3D.Transform(position, Ladder.WorldMatrix) - Character.WorldMatrix.Up * 0.20000000298023224;
					GetOffLadder();
					Character.PositionComp.SetPosition(pos);
					if (Vector3.IsZero(Character.Gravity))
					{
						Character.Physics.LinearVelocity = linearVelocity + Character.WorldMatrix.Down * 0.5;
					}
				}
			}
		}
		if (Character.Physics.CharacterProxy == null && m_constraintInstance == null)
		{
			MatrixD worldMatrix = m_baseMatrix * Ladder.WorldMatrix;
			worldMatrix.Translation += Character.WorldMatrix.Up * m_ladderIncrementToBase.Y;
			worldMatrix.Translation += Character.WorldMatrix.Forward * m_ladderIncrementToBase.Z;
			Character.PositionComp.SetWorldMatrix(ref worldMatrix);
		}
	}

	private Vector3 ProceedLadderMovementInternal(Vector3 moveIndicator)
	{
		Vector3D position = Character.PositionComp.GetPosition();
		if (Character.Physics.CharacterProxy == null)
		{
			MatrixD matrixD = m_baseMatrix * Ladder.WorldMatrix;
			matrixD.Translation += Character.WorldMatrix.Up * m_ladderIncrementToBase.Y;
			matrixD.Translation += Character.WorldMatrix.Forward * m_ladderIncrementToBase.Z;
			position = matrixD.Translation;
		}
		Vector3 movementDelta = Vector3.Zero;
		if (moveIndicator.Z != 0f && m_currentLadderStep == 0)
		{
			if (moveIndicator.Z < 0f)
			{
				movementDelta = Character.WorldMatrix.Up * m_stepIncrement * m_stepsPerAnimation;
			}
			if (moveIndicator.Z > 0f)
			{
				movementDelta = Character.WorldMatrix.Down * m_stepIncrement * m_stepsPerAnimation;
			}
			MyLadder myLadder = CheckTopLadder(position, ref movementDelta, out var isHit);
			MyLadder myLadder2 = CheckBottomLadder(position, ref movementDelta, out var isHit2);
			bool flag = false;
			bool forceStartAnimation = false;
			MyCharacterMovementEnum currentMovementState = Character.GetCurrentMovementState();
			if (moveIndicator.Z < 0f)
			{
				flag = myLadder?.IsFunctional ?? false;
				if (flag && Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderDown)
				{
					m_currentLadderStep = m_stepsPerAnimation - m_currentLadderStep;
					forceStartAnimation = m_currentLadderStep > m_stepsPerAnimation / 2;
				}
				currentMovementState = MyCharacterMovementEnum.LadderUp;
			}
			if (moveIndicator.Z > 0f)
			{
				flag = myLadder2?.IsFunctional ?? false;
				if (flag && Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderUp)
				{
					m_currentLadderStep = m_stepsPerAnimation - m_currentLadderStep;
					forceStartAnimation = m_currentLadderStep > m_stepsPerAnimation / 2;
				}
				currentMovementState = MyCharacterMovementEnum.LadderDown;
			}
			if (flag)
			{
				Character.SetCurrentMovementState(currentMovementState);
				StartStep(forceStartAnimation);
			}
			else if (Character.Physics.CharacterProxy != null)
			{
				if (moveIndicator.Z < 0f && !isHit)
				{
					if (Character.GetCurrentMovementState() != MyCharacterMovementEnum.LadderOut)
					{
						m_currentLadderStep = 2 * m_stepsPerAnimation + 50;
						Character.SetCurrentMovementState(MyCharacterMovementEnum.LadderOut);
						Character.TriggerCharacterAnimationEvent(m_definition.LadderOutAnimation, sync: false);
					}
					else
					{
						Character.SetCurrentMovementState(MyCharacterMovementEnum.Ladder);
					}
				}
				else if (moveIndicator.Z > 0f && !isHit2)
				{
					if (Sync.IsServer)
					{
						GetOffLadder();
					}
				}
				else
				{
					Character.SetCurrentMovementState(MyCharacterMovementEnum.Ladder);
				}
			}
			else if (m_currentLadderStep == 0 && !isHit)
			{
				m_currentLadderStep = 2 * m_stepsPerAnimation + 50;
			}
		}
		return moveIndicator;
	}

	private MyLadder CheckTopLadder(Vector3D position, ref Vector3 movementDelta, out bool isHit)
	{
		Vector3D from = position + movementDelta + Character.WorldMatrix.Up * 1.75 - Character.WorldMatrix.Forward * 0.20000000298023224;
		Vector3D to = from + Character.WorldMatrix.Up * 0.4000000059604645 + Character.WorldMatrix.Forward * 1.5;
		return FindLadder(ref from, ref to, out isHit);
	}

	private MyLadder CheckBottomLadder(Vector3D position, ref Vector3 movementDelta, out bool isHit)
	{
		Vector3D from = position + Character.WorldMatrix.Up * 0.20000000298023224 + movementDelta - Character.WorldMatrix.Forward * 0.20000000298023224;
		Vector3D to = from + Character.WorldMatrix.Down * 0.4000000059604645 + Character.WorldMatrix.Forward * 1.5;
		return FindLadder(ref from, ref to, out isHit);
	}

	private MyLadder CheckMiddleLadder(Vector3D position, ref Vector3 movementDelta)
	{
		Vector3D from = position + movementDelta + Character.WorldMatrix.Up * 0.800000011920929 - Character.WorldMatrix.Forward * 0.20000000298023224;
		Vector3D to = from + Character.WorldMatrix.Forward * 1.5;
		return FindLadder(ref from, ref to);
	}

	private MyLadder FindLadder(ref Vector3D from, ref Vector3D to)
	{
		bool isHit;
		return FindLadder(ref from, ref to, out isHit);
	}

	private MyLadder FindLadder(ref Vector3D from, ref Vector3D to, out bool isHit)
	{
		isHit = false;
		LineD line = new LineD(from, to);
		MyIntersectionResultLineTriangleEx? intersectionWithLine = MyEntities.GetIntersectionWithLine(ref line, Character, null, ignoreChildren: false, ignoreFloatingObjects: false);
		MyLadder myLadder = null;
		if (intersectionWithLine.HasValue)
		{
			isHit = true;
			if (intersectionWithLine.Value.Entity is MyCubeGrid)
			{
				if (((intersectionWithLine.Value.UserObject as MyCube)?.CubeBlock)?.FatBlock is MyLadder myLadder2)
				{
					myLadder = myLadder2;
				}
			}
			else if (intersectionWithLine.Value.Entity is MyLadder myLadder3)
			{
				myLadder = myLadder3;
			}
		}
		if (myLadder == null)
		{
			return null;
		}
		if (Ladder != null)
		{
			if (myLadder == Ladder)
			{
				return myLadder;
			}
			if (myLadder.GetTopMostParent() != Ladder.GetTopMostParent())
			{
				return myLadder;
			}
			if (myLadder.Orientation.Forward != Ladder.Orientation.Forward)
			{
				return null;
			}
		}
		return myLadder;
	}

	private void ChangeLadder(MyLadder newLadder, bool resetPosition = false, MyObjectBuilder_Character.LadderInfo? newLadderInfo = null)
	{
		if (newLadder == Ladder)
		{
			return;
		}
		MyLadder ladder = Ladder;
		bool flag = true;
		if (ladder != null)
		{
			if (newLadder != null)
			{
				flag = ladder.CubeGrid != newLadder.CubeGrid;
			}
			ladder.IsWorkingChanged -= MyLadder_IsWorkingChanged;
			ladder.CubeGridChanged -= Ladder_OnCubeGridChanged;
			ladder.OnClose -= Ladder_OnClose;
		}
		if (ladder != null && newLadder != null)
		{
			m_baseMatrix = m_baseMatrix * ladder.PositionComp.WorldMatrixRef * newLadder.PositionComp.WorldMatrixNormalizedInv;
		}
		Ladder = newLadder;
		if (newLadder != null)
		{
			newLadder.IsWorkingChanged += MyLadder_IsWorkingChanged;
			newLadder.CubeGridChanged += Ladder_OnCubeGridChanged;
			newLadder.OnClose += Ladder_OnClose;
		}
		if (flag && Character.Physics != null)
		{
			ReconnectConstraint(ladder?.CubeGrid, newLadder?.CubeGrid);
			if (newLadder != null)
			{
				PutCharacterOnLadder(newLadder, resetPosition, newLadderInfo);
			}
		}
	}

	private void MyLadder_IsWorkingChanged(MyCubeBlock block)
	{
		if (Sync.IsServer && !block.IsWorking)
		{
			GetOffLadder();
		}
	}

	private void Ladder_OnCubeGridChanged(IMyCubeGrid oldGrid)
	{
		m_needReconnectLadder = true;
		m_oldLadderGrid = oldGrid as MyCubeGrid;
		NeedsUpdateBeforeSimulation = true;
	}

	private void Ladder_OnClose(MyEntity obj)
	{
		if (obj == Ladder)
		{
			GetOffLadder_Implementation();
		}
	}

	private void PutCharacterOnLadder(MyLadder ladder, bool resetPosition, MyObjectBuilder_Character.LadderInfo? newLadderInfo = null)
	{
		if (!newLadderInfo.HasValue)
		{
			Vector3 vector = (Character.WorldMatrix * ladder.PositionComp.WorldMatrixInvScaled).Translation;
			MatrixD matrixD = MatrixD.Normalize(ladder.StartMatrix) * MatrixD.CreateRotationY(3.1415929794311523);
			float num = Vector3.Dot(Character.WorldMatrix.Up, ladder.PositionComp.WorldMatrixRef.Up);
			float num2 = ladder.StartMatrix.Translation.Y;
			if (num < 0f)
			{
				matrixD *= MatrixD.CreateRotationZ(3.1415929794311523);
				num2 = 0f - num2;
			}
			matrixD.Translation = new Vector3D(ladder.StartMatrix.Translation.X, resetPosition ? num2 : vector.Y, ladder.StartMatrix.Translation.Z);
			float num3 = (float)matrixD.Translation.Y;
			float num4 = m_stepIncrement * (float)m_currentLadderStep;
			if (num < 0f)
			{
				num4 *= -1f;
			}
			float num5 = num2 + ((Character.GetCurrentMovementState() == MyCharacterMovementEnum.LadderUp) ? (0f - num4) : num4);
			float num6 = (float)(int)((num3 - num5) / ladder.DistanceBetweenPoles) * ladder.DistanceBetweenPoles + num5;
			matrixD.Translation = new Vector3(matrixD.Translation.X, num6, matrixD.Translation.Z);
			if (num < 0f)
			{
				num6 *= -1f;
			}
			m_ladderIncrementToBase = Vector3.Zero;
			m_ladderIncrementToBase.Y = num6;
			MatrixD worldMatrix = matrixD * ladder.WorldMatrix;
			if (Character.Physics.CharacterProxy != null)
			{
				Character.Physics.CharacterProxy.ImmediateSetWorldTransform = true;
			}
			matrixD.Translation = new Vector3D(matrixD.Translation.X, 0.0, matrixD.Translation.Z);
			m_baseMatrix = matrixD;
			Character.PositionComp.SetWorldMatrix(ref worldMatrix);
		}
		else
		{
			m_baseMatrix = MatrixD.CreateWorld(newLadderInfo.Value.BaseMatrix.Position, newLadderInfo.Value.BaseMatrix.Forward, newLadderInfo.Value.BaseMatrix.Up);
			m_ladderIncrementToBase = newLadderInfo.Value.IncrementToBase;
		}
		if (Character.Physics.CharacterProxy != null)
		{
			SetCharacterLadderConstraint(Character.PositionComp.WorldMatrixRef);
			Character.Physics.CharacterProxy.ImmediateSetWorldTransform = false;
		}
	}

	private void SetCharacterLadderConstraint(MatrixD characterMatrix)
	{
		characterMatrix.Translation = Character.Physics.WorldToCluster(characterMatrix.Translation) + Vector3D.TransformNormal(Character.Physics.Center, characterMatrix);
		Matrix matrix = Matrix.Invert(Ladder.Parent.Physics.RigidBody.GetRigidBodyMatrix());
		Matrix matrix2 = Matrix.Invert(characterMatrix);
		Matrix matrix3 = Matrix.CreateWorld(characterMatrix.Translation);
		matrix = matrix3 * matrix;
		matrix2 = matrix3 * matrix2;
		m_constraintData.SetInBodySpaceInternal(ref matrix, ref matrix2);
	}

	public override bool IsSerialized()
	{
		return true;
	}
}
