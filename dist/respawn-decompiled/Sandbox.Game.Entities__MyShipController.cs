using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.Electricity;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Replication.ClientStates;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.Weapons;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Components.Interfaces;
using VRage.Game.Definitions;
using VRage.Game.Entity;
using VRage.Game.Gui;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Interfaces;
using VRage.Game.ObjectBuilders.Components;
using VRage.Groups;
using VRage.Input;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Serialization;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.Entities;

[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyShipController),
	typeof(Sandbox.ModAPI.Ingame.IMyShipController)
})]
public class MyShipController : MyTerminalBlock, IMyControllableEntity, VRage.Game.ModAPI.Interfaces.IMyControllableEntity, IMyRechargeSocketOwner, Sandbox.ModAPI.IMyShipController, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyTerminalBlock, Sandbox.ModAPI.Ingame.IMyShipController, IMyTargetingCapableBlock, IMyShootOrigin, IMyPilotable, IMyShipControl, IMyWheelControllableEntity, IMyToolbarOwner
{
	protected sealed class SyncMoveIndicator_003C_003EVRageMath_Vector3 : ICallSite<MyShipController, Vector3, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in Vector3 moveIndicator, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SyncMoveIndicator(moveIndicator);
		}
	}

	protected sealed class sync_ControlledEntity_Used_003C_003E : ICallSite<MyShipController, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.sync_ControlledEntity_Used();
		}
	}

	protected sealed class OnSwitchHelmet_003C_003E : ICallSite<MyShipController, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchHelmet();
		}
	}

	protected sealed class SwitchToWeaponMessage_003C_003ESystem_Nullable_00601_003CVRage_ObjectBuilders_SerializableDefinitionId_003E_0023VRage_ObjectBuilders_MyObjectBuilder_EntityBase_0023System_Int64 : ICallSite<MyShipController, SerializableDefinitionId?, MyObjectBuilder_EntityBase, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in SerializableDefinitionId? weapon, in MyObjectBuilder_EntityBase weaponObjectBuilder, in long weaponEntityId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SwitchToWeaponMessage(weapon, weaponObjectBuilder, weaponEntityId);
		}
	}

	protected sealed class OnSwitchToWeaponFailure_003C_003ESystem_Nullable_00601_003CVRage_ObjectBuilders_SerializableDefinitionId_003E_0023VRage_ObjectBuilders_MyObjectBuilder_EntityBase_0023System_Int64 : ICallSite<MyShipController, SerializableDefinitionId?, MyObjectBuilder_EntityBase, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in SerializableDefinitionId? weapon, in MyObjectBuilder_EntityBase weaponObjectBuilder, in long weaponEntityId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchToWeaponFailure(weapon, weaponObjectBuilder, weaponEntityId);
		}
	}

	protected sealed class OnSwitchToWeaponSuccess_003C_003ESystem_Nullable_00601_003CVRage_ObjectBuilders_SerializableDefinitionId_003E_0023VRage_ObjectBuilders_MyObjectBuilder_EntityBase_0023System_Int64 : ICallSite<MyShipController, SerializableDefinitionId?, MyObjectBuilder_EntityBase, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in SerializableDefinitionId? weapon, in MyObjectBuilder_EntityBase weaponObjectBuilder, in long weaponEntityId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchToWeaponSuccess(weapon, weaponObjectBuilder, weaponEntityId);
		}
	}

	protected sealed class OnSwitchAmmoMagazineRequest_003C_003E : ICallSite<MyShipController, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchAmmoMagazineRequest();
		}
	}

	protected sealed class OnSwitchAmmoMagazineSuccess_003C_003E : ICallSite<MyShipController, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchAmmoMagazineSuccess();
		}
	}

	protected sealed class ShootBeginCallback_003C_003EVRage_Game_ModAPI_MyShootActionEnum : ICallSite<MyShipController, MyShootActionEnum, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in MyShootActionEnum action, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShootBeginCallback(action);
		}
	}

	protected sealed class ShootEndCallback_003C_003EVRage_Game_ModAPI_MyShootActionEnum : ICallSite<MyShipController, MyShootActionEnum, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in MyShootActionEnum action, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShootEndCallback(action);
		}
	}

	protected sealed class SendToolbarItemRemoved_003C_003ESystem_Int32_0023System_Boolean_0023System_Int32 : ICallSite<MyShipController, int, bool, int, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in int index, in bool isGamepad, in int toolbarIndex, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SendToolbarItemRemoved(index, isGamepad, toolbarIndex);
		}
	}

	protected sealed class SendToolbarItemChanged_003C_003EVRage_Game_MyObjectBuilder_ToolbarItem_0023System_Int32_0023System_Boolean_0023System_Int32 : ICallSite<MyShipController, MyObjectBuilder_ToolbarItem, int, bool, int, DBNull, DBNull>
	{
		public sealed void Invoke(in MyShipController @this, in MyObjectBuilder_ToolbarItem sentItem, in int index, in bool isGamepad, in int toolbarIndex, in DBNull arg5, in DBNull arg6)
		{
			@this.SendToolbarItemChanged(sentItem, index, isGamepad, toolbarIndex);
		}
	}

	protected class m_clientState_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType clientState;
			ISyncType result = (clientState = new Sync<MyCockpitMoveState?, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_clientState = (Sync<MyCockpitMoveState?, SyncDirection.BothWays>)clientState;
			return result;
		}
	}

	protected class m_controlGyros_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType controlGyros;
			ISyncType result = (controlGyros = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_controlGyros = (Sync<bool, SyncDirection.BothWays>)controlGyros;
			return result;
		}
	}

	protected class m_controlThrusters_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType controlThrusters;
			ISyncType result = (controlThrusters = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_controlThrusters = (Sync<bool, SyncDirection.BothWays>)controlThrusters;
			return result;
		}
	}

	protected class m_controlWheels_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType controlWheels;
			ISyncType result = (controlWheels = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_controlWheels = (Sync<bool, SyncDirection.BothWays>)controlWheels;
			return result;
		}
	}

	protected class m_horizonIndicatorEnabled_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType horizonIndicatorEnabled;
			ISyncType result = (horizonIndicatorEnabled = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_horizonIndicatorEnabled = (Sync<bool, SyncDirection.BothWays>)horizonIndicatorEnabled;
			return result;
		}
	}

	protected class m_isMainCockpit_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isMainCockpit;
			ISyncType result = (isMainCockpit = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_isMainCockpit = (Sync<bool, SyncDirection.BothWays>)isMainCockpit;
			return result;
		}
	}

	protected class m_occupiedAt_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType occupiedAt;
			ISyncType result = (occupiedAt = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyShipController)P_0).m_occupiedAt = (Sync<int, SyncDirection.FromServer>)occupiedAt;
			return result;
		}
	}

	protected class m_isTargetLockingEnabled_003C_003ESyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isTargetLockingEnabled;
			ISyncType result = (isTargetLockingEnabled = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyShipController)P_0).m_isTargetLockingEnabled = (Sync<bool, SyncDirection.BothWays>)isTargetLockingEnabled;
			return result;
		}
	}

	private class Sandbox_Game_Entities_MyShipController_003C_003EActor : IActivator, IActivator<MyShipController>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyShipController();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyShipController CreateInstance()
		{
			return new MyShipController();
		}

		MyShipController IActivator<MyShipController>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private const float ROLL_CONTROL_MULTIPLIER = 0.2f;

	private readonly Sync<MyCockpitMoveState?, SyncDirection.BothWays> m_clientState;

	private readonly Sync<bool, SyncDirection.BothWays> m_controlGyros;

	private readonly CachingList<MyGroupControlSystem> m_controlSystems = new CachingList<MyGroupControlSystem>();

	private readonly Sync<bool, SyncDirection.BothWays> m_controlThrusters;

	private readonly Sync<bool, SyncDirection.BothWays> m_controlWheels;

	private readonly Sync<bool, SyncDirection.BothWays> m_horizonIndicatorEnabled;

	private readonly Sync<bool, SyncDirection.BothWays> m_isMainCockpit;

	private readonly Sync<int, SyncDirection.FromServer> m_occupiedAt;

	private readonly bool[] m_isShooting;

	private readonly Sync<bool, SyncDirection.BothWays> m_isTargetLockingEnabled;

	public bool BuildingMode;

	protected MySoundPair m_getInCockpitSound = MySoundPair.Empty;

	protected MyGridGyroSystem m_gridGyroSystem;

	public MyGridSelectionSystem GridSelectionSystem;

	[Obsolete]
	public readonly bool hasPower;

	protected MySoundPair m_baseIdleSound;

	private MyToolbar m_buildToolbar;

	private MyDlcDefinition m_dlcNotificationDisplayed;

	protected bool m_enableBuilderCockpit;

	protected bool m_enableFirstPerson;

	protected bool m_enableShipControl = true;

	private bool m_forcedFps;

	protected Vector3 m_headLocalPosition;

	private bool m_isLeaveNotificationVisible;

	private bool m_joystickLastUsed;

	private Vector3 m_lastMoveIndicator;

	protected MyCharacter m_lastPilot;

	private bool m_mainCockpitOverwritten;

	private MyHudNotification m_noControlNotification;

	private MyHudNotification m_notificationLeave;

	private MyHudNotification m_notificationTerminal;

	private MyHudNotification m_noWeaponNotification;

	private MyHudNotification m_outOfAmmoNotification;

	private MyCasterComponent m_raycaster;

	protected MyRechargeSocket m_rechargeSocket;

	private MyDefinitionId? m_selectedGunId;

	protected bool m_singleWeaponMode;

	private int m_switchWeaponCounter;

	private bool m_syncing;

	private MyToolbar m_toolbar;

	protected MyEntity3DSoundEmitter m_useSoundEmitter;

	private MyHudNotification m_weaponNotWorkingNotification;

	private MyHudNotification m_weaponSelectedNotification;

	public MyCharacter.MyTargetData TargetData;

	protected MySoundPair GetInCockpitSound => m_getInCockpitSound;

	protected MySoundPair GetOutOfCockpitSound { get; private set; } = MySoundPair.Empty;

	public MyGridGyroSystem GridGyroSystem => m_gridGyroSystem;

	public MyGridReflectorLightSystem GridReflectorLights { get; private set; }

	public MyResourceDistributorComponent GridResourceDistributor => CubeGrid?.GridSystems.ResourceDistributor;

	public MyGridWheelSystem GridWheels => CubeGrid?.GridSystems.WheelSystem;

	public MyEntityThrustComponent EntityThrustComponent => CubeGrid?.Components.Get<MyEntityThrustComponent>();

	protected virtual MyStringId LeaveNotificationHintText => MySpaceTexts.NotificationHintLeaveCockpit;

	public bool EnableShipControl => m_enableShipControl;

	public bool PlayDefaultUseSound => m_getInCockpitSound == MySoundPair.Empty;

	private Vector3 MoveIndicator { get; set; }

	private Vector2 RotationIndicator { get; set; }

	private float RollIndicator { get; set; }

	public MyToolbar OnLockedToolbar { get; private set; }

	int IMyToolbarOwner.ToolbarCount => 3;

	IMyToolbar Sandbox.ModAPI.IMyShipController.Toolbar => m_toolbar;

	IMyToolbar Sandbox.ModAPI.IMyShipController.BuildToolbar => m_buildToolbar;

	IMyToolbar Sandbox.ModAPI.IMyShipController.TargetLockToolbar => OnLockedToolbar;

	private bool IsWaitingForWeaponSwitch => m_switchWeaponCounter != 0;

	public bool HasWheels
	{
		get
		{
			if (ControlWheels)
			{
				return GridWheels.WheelCount > 0;
			}
			return false;
		}
	}

	public virtual ControllerPriority Priority => ControllerPriority.Primary;

	public bool NeedsPerFrameUpdate
	{
		get
		{
			if (CubeGrid.GridSystems.ControlSystem != null)
			{
				return CubeGrid.GridSystems.ControlSystem.GetShipController()?.ControllableEntity == this;
			}
			return false;
		}
	}

	public virtual bool ForceFirstPersonCamera
	{
		get
		{
			if (m_forcedFps)
			{
				return m_enableFirstPerson;
			}
			return false;
		}
		set
		{
			if (m_forcedFps != value)
			{
				m_forcedFps = value;
				UpdateCameraAfterChange(resetHeadLocalAngle: false);
			}
		}
	}

	public virtual bool EnableFirstPersonView
	{
		get
		{
			return m_enableFirstPerson;
		}
		set
		{
			m_enableFirstPerson = value;
		}
	}

	public MySlimBlock RaycasterHitBlock => m_raycaster?.HitBlock;

	public MyEntity IsUsing => null;

	public new MyShipControllerDefinition BlockDefinition => base.BlockDefinition as MyShipControllerDefinition;

	public bool ControlThrusters
	{
		get
		{
			return m_controlThrusters;
		}
		private set
		{
			m_controlThrusters.Value = value;
		}
	}

	public bool ControlWheels
	{
		get
		{
			return m_controlWheels;
		}
		private set
		{
			m_controlWheels.Value = value;
		}
	}

	public bool ControlGyros
	{
		get
		{
			return m_controlGyros;
		}
		set
		{
			m_controlGyros.Value = value;
		}
	}

	public bool SingleWeaponMode
	{
		get
		{
			return m_singleWeaponMode;
		}
		set
		{
			if (m_singleWeaponMode != value)
			{
				m_singleWeaponMode = value;
				if (m_selectedGunId.HasValue)
				{
					SwitchToWeapon(m_selectedGunId.Value);
				}
				else
				{
					SwitchToWeapon(null);
				}
			}
		}
	}

	public bool IsMainCockpit
	{
		get
		{
			return m_isMainCockpit;
		}
		private set
		{
			m_isMainCockpit.Value = value;
		}
	}

	public bool IsTargetLockingEnabledValue
	{
		get
		{
			return m_isTargetLockingEnabled;
		}
		set
		{
			m_isTargetLockingEnabled.Value = value;
		}
	}

	public bool HorizonIndicatorEnabled
	{
		get
		{
			if ((bool)m_horizonIndicatorEnabled)
			{
				return CanHaveHorizon();
			}
			return false;
		}
		protected set
		{
			m_horizonIndicatorEnabled.Value = value;
		}
	}

	public MyToolbar Toolbar
	{
		get
		{
			if (!BuildingMode)
			{
				return m_toolbar;
			}
			return m_buildToolbar;
		}
	}

	public bool IsAutopilotControlled
	{
		get
		{
			IMyShipControl shipController = CubeGrid.GridSystems.ControlSystem.GetShipController();
			if (shipController == null)
			{
				return false;
			}
			return shipController.Priority == ControllerPriority.AutoPilot;
		}
	}

	public bool PrimaryLookaround => !m_enableShipControl;

	public MyEntity Entity => this;

	public MyControllerInfo ControllerInfo { get; } = new MyControllerInfo();

	public virtual MyToolbarType ToolbarType
	{
		get
		{
			if (!m_enableShipControl)
			{
				return MyToolbarType.Seat;
			}
			return MyToolbarType.Ship;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ForceFirstPersonCamera
	{
		get
		{
			return ForceFirstPersonCamera;
		}
		set
		{
			ForceFirstPersonCamera = value;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledThrusts => false;

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledDamping
	{
		get
		{
			if (EntityThrustComponent != null)
			{
				return EntityThrustComponent.DampenersEnabled;
			}
			return false;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledLights
	{
		get
		{
			if (GridReflectorLights == null)
			{
				MyLog.Default.WriteLine("Grid reflector lights are null.");
				return false;
			}
			return GridReflectorLights.ReflectorsEnabled == MyMultipleEnabledEnum.AllEnabled;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledLeadingGears
	{
		get
		{
			MyMultipleEnabledEnum locked = CubeGrid.GridSystems.LandingSystem.Locked;
			if (locked != MyMultipleEnabledEnum.Mixed)
			{
				return locked == MyMultipleEnabledEnum.AllEnabled;
			}
			return true;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledReactors => CubeGrid.IsPowerSwitchOn;

	bool IMyControllableEntity.EnabledBroadcasting => false;

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledHelmet => false;

	public virtual float HeadLocalXAngle { get; set; }

	public virtual float HeadLocalYAngle { get; set; }

	public MyStringId ControlContext => MyControllerHelper.GetParentedContext(auxContext: MyCubeBuilder.Static.IsActivated ? MySpaceBindingCreator.AX_BUILD : (MySessionComponentVoxelHand.Static.Enabled ? MySpaceBindingCreator.AX_VOXEL : ((!MyClipboardComponent.Static.IsActive) ? MySpaceBindingCreator.AX_ACTIONS : MySpaceBindingCreator.AX_CLIPBOARD)), controlContext: MySpaceBindingCreator.CX_SPACESHIP);

	public MyEntity RelativeDampeningEntity
	{
		get
		{
			return CubeGrid.GridSystems.ControlSystem.RelativeDampeningEntity;
		}
		set
		{
			CubeGrid.GridSystems.ControlSystem.RelativeDampeningEntity = value;
		}
	}

	public virtual MyCharacter Pilot => null;

	public virtual bool CanHavePreviousControlledEntity => false;

	public virtual IMyControllableEntity PreviousControlledEntity
	{
		get
		{
			return null;
		}
		protected set
		{
		}
	}

	public virtual bool CanHavePreviousCameraEntity => false;

	public virtual VRage.ModAPI.IMyEntity GetPreviousCameraEntity => null;

	MyRechargeSocket IMyRechargeSocketOwner.RechargeSocket => m_rechargeSocket;

	public MyGroups<MyCubeGrid, MyGridPhysicalGroupData> ControlGroup => MyCubeGridGroups.Static.Physical;

	public MyEntity TopGrid => Parent;

	MyCharacter IMyShipControl.Pilot => Pilot;

	MyCubeGrid IMyShipControl.CubeGrid => CubeGrid;

	ControllerPriority IMyShipControl.Priority => Priority;

	MyGridWheelSystem IMyShipControl.GridWheels => GridWheels;

	IMyControllableEntity IMyShipControl.ControllableEntity => this;

	bool IMyShipControl.ControlThrusters => ControlThrusters;

	MyEntity IMyShipControl.Entity => Entity;

	MyControllerInfo IMyShipControl.ControllerInfo => ControllerInfo;

	int IMyShipControl.OccupiedAt => m_occupiedAt;

	public override Vector3D LocationForHudMarker => base.LocationForHudMarker + 0.65 * (double)CubeGrid.GridSize * (double)BlockDefinition.Size.Y * PositionComp.WorldMatrixRef.Up;

	bool Sandbox.ModAPI.Ingame.IMyShipController.IsMainCockpit
	{
		get
		{
			return IsMainCockpit;
		}
		set
		{
			if (IsMainCockpitFree() && CanBeMainCockpit())
			{
				IsMainCockpit = value;
			}
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.IsUnderControl => ControllerInfo.Controller != null;

	bool Sandbox.ModAPI.Ingame.IMyShipController.ControlWheels
	{
		get
		{
			return ControlWheels;
		}
		set
		{
			if (m_enableShipControl && GridWheels.WheelCount > 0 && IsMainCockpitFree())
			{
				ControlWheels = value;
			}
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.ControlThrusters
	{
		get
		{
			return ControlThrusters;
		}
		set
		{
			if (m_enableShipControl && IsMainCockpitFree())
			{
				ControlThrusters = value;
			}
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.HandBrake
	{
		get
		{
			return CubeGrid.GridSystems.WheelSystem.HandBrake;
		}
		set
		{
			if (m_enableShipControl && GridWheels.WheelCount > 0 && IsMainCockpitFree() && CubeGrid.GridSystems.WheelSystem.HandBrake != value)
			{
				SwitchHandbrake();
			}
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.DampenersOverride
	{
		get
		{
			if (EntityThrustComponent != null)
			{
				return EntityThrustComponent.DampenersEnabled;
			}
			return false;
		}
		set
		{
			if (m_enableShipControl)
			{
				CubeGrid.EnableDampingInternal(value, updateProxy: true);
			}
		}
	}

	Vector3D Sandbox.ModAPI.Ingame.IMyShipController.CenterOfMass => CubeGrid.Physics.CenterOfMassWorld;

	public bool IsDefault3rdView => BlockDefinition.IsDefault3rdView;

	public Vector3D ShootOrigin
	{
		get
		{
			if (!CanActiveToolShoot())
			{
				return PositionComp.WorldMatrixRef.Translation;
			}
			return GetActiveToolPosition();
		}
	}

	public MyDefinitionBase GetAmmoDefinition => GetSelectedAmmoDefinitionFromCubeBlock();

	public float MaxShootRange
	{
		get
		{
			MyAmmoDefinition selectedAmmoDefinitionFromCubeBlock = GetSelectedAmmoDefinitionFromCubeBlock();
			if (selectedAmmoDefinitionFromCubeBlock != null)
			{
				return selectedAmmoDefinitionFromCubeBlock.MaxTrajectory;
			}
			MyTargetFocusComponent myTargetFocusComponent;
			if ((myTargetFocusComponent = Pilot?.TargetFocusComp) != null)
			{
				return (float)myTargetFocusComponent.FocusSearchMaxDistance;
			}
			return 0f;
		}
	}

	public bool? AreBreaksOn => CubeGrid?.GridSystems?.WheelSystem?.Brake;

	public IMyControllableEntity PreviousController => null;

	public bool CanSwitchLandingGears => true;

	VRage.ModAPI.IMyEntity VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Entity => Entity;

	public float RelativeDampeningDistance
	{
		get
		{
			return CubeGrid?.EntityThrustComponent?.RelativeDampeningDistance ?? MyEntityThrustComponent.MAX_DISTANCE_RELATIVE_DAMPENING;
		}
		set
		{
			if (CubeGrid?.EntityThrustComponent != null)
			{
				CubeGrid.EntityThrustComponent.RelativeDampeningDistance = value;
			}
		}
	}

	VRage.ModAPI.IMyEntity VRage.Game.ModAPI.Interfaces.IMyControllableEntity.RelativeDampeningTarget
	{
		get
		{
			return RelativeDampeningEntity;
		}
		set
		{
			RelativeDampeningEntity = value as MyEntity;
		}
	}

	public Vector3 LastMotionIndicator { get; set; }

	public Vector3 LastRotationIndicator { get; set; }

	IMyControllerInfo VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ControllerInfo => ControllerInfo;

	bool Sandbox.ModAPI.Ingame.IMyShipController.CanControlShip => EnableShipControl;

	bool Sandbox.ModAPI.Ingame.IMyShipController.HasWheels => GridWheels.WheelCount > 0;

	bool Sandbox.ModAPI.Ingame.IMyShipController.ShowHorizonIndicator
	{
		get
		{
			return HorizonIndicatorEnabled;
		}
		set
		{
			if (CanHaveHorizon())
			{
				HorizonIndicatorEnabled = value;
			}
		}
	}

	Vector3 Sandbox.ModAPI.Ingame.IMyShipController.MoveIndicator => MoveIndicator;

	Vector2 Sandbox.ModAPI.Ingame.IMyShipController.RotationIndicator => RotationIndicator;

	float Sandbox.ModAPI.Ingame.IMyShipController.RollIndicator => RollIndicator;

	bool Sandbox.ModAPI.IMyShipController.HasFirstPersonCamera => EnableFirstPersonView;

	IMyCharacter Sandbox.ModAPI.IMyShipController.Pilot => Pilot;

	IMyCharacter Sandbox.ModAPI.IMyShipController.LastPilot => m_lastPilot;

	bool Sandbox.ModAPI.IMyShipController.IsShooting => IsShooting();

	private MyToolbar GetExposedToolbar(int toolbarIndex)
	{
		return toolbarIndex switch
		{
			0 => m_toolbar, 
			1 => m_buildToolbar, 
			2 => OnLockedToolbar, 
			_ => null, 
		};
	}

	MyToolbar IMyToolbarOwner.GetToolbar(int toolbarIndex)
	{
		return GetExposedToolbar(toolbarIndex);
	}

	public MyShipController()
	{
		m_isShooting = new bool[(uint)(MyEnum<MyShootActionEnum>.Range.Max + 1)];
		ControllerInfo.ControlAcquired += OnControlAcquired;
		ControllerInfo.ControlReleased += OnControlReleased;
		GridSelectionSystem = new MyGridSelectionSystem(this);
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			m_useSoundEmitter = new MyEntity3DSoundEmitter(this, useStaticList: true);
		}
		m_isMainCockpit.ValueChanged += (SyncBase x) =>
		{
			MainCockpitChanged();
		};
		m_clientState.ValueChanged += ClientStateOnValueChanged;
		m_occupiedAt.ValueChanged += OccupiedAtChanged;
		m_isTargetLockingEnabled.ValueChanged += OnTargetLockingEnabledChanged;
	}

	public void UseFinished()
	{
	}

	public void PickUpFinished()
	{
	}

	public void SwitchWalk()
	{
	}

	public void Sprint(bool enabled)
	{
	}

	public void SwitchBroadcasting()
	{
		if (!m_enableShipControl)
		{
			return;
		}
		if (CubeGrid.GridSystems.RadioSystem.AntennasBroadcasterEnabled == MyMultipleEnabledEnum.AllDisabled)
		{
			CubeGrid.GridSystems.RadioSystem.AntennasBroadcasterEnabled = MyMultipleEnabledEnum.AllEnabled;
			MyGuiAudio.PlaySound(MyGuiSounds.HudAntennaOn);
			return;
		}
		CubeGrid.GridSystems.RadioSystem.AntennasBroadcasterEnabled = MyMultipleEnabledEnum.AllDisabled;
		if (CubeGrid.GridSystems.RadioSystem.AntennasBroadcasterEnabled != MyMultipleEnabledEnum.NoObjects)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudAntennaOff);
		}
	}

	public void SwitchReactorsLocal()
	{
		if ((CubeGrid.MainCockpit != null && !IsMainCockpit) || !m_enableShipControl)
		{
			return;
		}
		CubeGrid.SwitchPower();
		MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Group obj = MyCubeGridGroups.Static.Mechanical.GetGroup(CubeGrid);
		if (obj != null)
		{
			foreach (MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Node node in obj.Nodes)
			{
				if (node.NodeData.IsPowerSwitchOn != CubeGrid.IsPowerSwitchOn)
				{
					node.NodeData.SwitchPower();
				}
			}
		}
		if (CubeGrid.IsPowerSwitchOn)
		{
			CubeGrid.ChangePowerProducerState(MyMultipleEnabledEnum.AllEnabled, localGridOnly: true);
		}
		else
		{
			CubeGrid.ChangePowerProducerState(MyMultipleEnabledEnum.AllDisabled, localGridOnly: true);
		}
		if (!Sync.IsServer)
		{
			CubeGrid.ActivatePhysics();
		}
	}

	public bool CanSwitchToWeapon(MyDefinitionId? weapon)
	{
		if (!weapon.HasValue)
		{
			return true;
		}
		if (CubeGrid.GridSystems.WeaponSystem.GetGun(weapon.Value) == null)
		{
			return false;
		}
		return true;
	}

	public void SwitchToWeapon(MyDefinitionId weapon)
	{
		if (m_enableShipControl)
		{
			SwitchToWeaponInternal(weapon, updateSync: true);
		}
	}

	public void SwitchToWeapon(MyToolbarItemWeapon weapon)
	{
		if (m_enableShipControl)
		{
			SwitchToWeaponInternal(weapon?.Definition.Id, updateSync: true);
		}
	}

	public void BeginShoot(MyShootActionEnum action)
	{
		if (!IsWaitingForWeaponSwitch)
		{
			if (MySessionComponentReplay.Static.IsEntityBeingRecorded(CubeGrid.EntityId))
			{
				PerFrameData data = new PerFrameData
				{
					ShootData = new ShootData
					{
						Begin = true,
						ShootAction = (byte)action
					}
				};
				MySessionComponentReplay.Static.ProvideEntityRecordData(CubeGrid.EntityId, data);
			}
			GridSelectionSystem.CanShoot(action, out var status, out var FailedGun, out var _, out var _);
			if (status != MyGunStatusEnum.OK)
			{
				ShowShootNotification(status, FailedGun);
			}
			BeginShootSync(action);
		}
	}

	public void EndShoot(MyShootActionEnum action)
	{
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(CubeGrid.EntityId))
		{
			PerFrameData data = new PerFrameData
			{
				ShootData = new ShootData
				{
					Begin = false,
					ShootAction = (byte)action
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(CubeGrid.EntityId, data);
		}
		if (BuildingMode)
		{
			Pilot?.EndShoot(action);
		}
		EndShootSync(action);
	}

	public void OnBeginShoot(MyShootActionEnum action)
	{
		if (!GridSelectionSystem.CanShoot(action, out var status, out var FailedGun, out var failedWeapons, out var totalWeapons) && status != MyGunStatusEnum.OK && status != MyGunStatusEnum.Reloading)
		{
			ShootBeginFailed(action, status, FailedGun);
			return;
		}
		GridSelectionSystem.BeginShoot(action);
		if (failedWeapons == totalWeapons && failedWeapons > 0 && status == MyGunStatusEnum.Reloading)
		{
			ShootBeginFailed(action, MyGunStatusEnum.Reloading, FailedGun);
		}
	}

	public void OnEndShoot(MyShootActionEnum action)
	{
		GridSelectionSystem.EndShoot(action);
	}

	MatrixD VRage.Game.ModAPI.Interfaces.IMyControllableEntity.GetHeadMatrix(bool includeY, bool includeX, bool forceHeadAnim, bool forceHeadBone)
	{
		return GetHeadMatrix(includeY, includeX, forceHeadAnim);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.MoveAndRotate(Vector3 moveIndicator, Vector2 rotationIndicator, float rollIndicator)
	{
		MoveAndRotate(moveIndicator, rotationIndicator, rollIndicator);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.MoveAndRotateStopped()
	{
		MoveAndRotateStopped();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Use()
	{
		Use();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.UseContinues()
	{
		UseContinues();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.PickUp()
	{
		PickUp();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.PickUpContinues()
	{
		PickUpContinues();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Jump(Vector3 moveIndicator)
	{
		Jump(moveIndicator);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Up()
	{
		Up();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Crouch()
	{
		Crouch();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Down()
	{
		Down();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ShowInventory()
	{
		ShowInventory();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ShowTerminal()
	{
		ShowTerminal();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ShowRemoteAccessMenu()
	{
		ShowRemoteAccessMenu();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchThrusts()
	{
		SwitchThrusts();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchDamping()
	{
		SwitchDamping();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchLights()
	{
		SwitchLights();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchLandingGears()
	{
		SwitchLandingGears();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchHandbrake()
	{
		SwitchHandbrake();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchReactors()
	{
		SwitchReactors();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchHelmet()
	{
		if (Pilot != null && (Sync.IsServer || MySession.Static.LocalCharacter == Pilot))
		{
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.OnSwitchHelmet);
		}
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Die()
	{
		Die();
	}

	void IMyControllableEntity.SwitchAmmoMagazine()
	{
		if (m_enableShipControl && GridSelectionSystem.CanSwitchAmmoMagazine())
		{
			SwitchAmmoMagazineInternal(sync: true);
		}
	}

	bool IMyControllableEntity.CanSwitchAmmoMagazine()
	{
		if (m_selectedGunId.HasValue)
		{
			return GridSelectionSystem.CanSwitchAmmoMagazine();
		}
		return false;
	}

	public MyEntityCameraSettings GetCameraEntitySettings()
	{
		return null;
	}

	public bool ShouldEndShootingOnPause(MyShootActionEnum action)
	{
		return true;
	}

	public virtual void CleanControls()
	{
	}

	void IMyShipControl.SetOccupiedAt(int occupiedAt)
	{
		if (Sync.IsServer)
		{
			m_occupiedAt.Value = occupiedAt;
		}
	}

	bool IMyShipControl.HasPriorityOver(IMyShipControl first, IMyShipControl second)
	{
		if (first.Priority < second.Priority)
		{
			return true;
		}
		if (first.Priority > second.Priority)
		{
			return false;
		}
		MyGridPhysics physics = first.CubeGrid.Physics;
		MyGridPhysics physics2 = second.CubeGrid.Physics;
		if (physics == null && physics2 == null)
		{
			if (first.CubeGrid.BlocksCount != second.CubeGrid.BlocksCount)
			{
				return first.CubeGrid.BlocksCount > second.CubeGrid.BlocksCount;
			}
			return first.OccupiedAt < second.OccupiedAt;
		}
		if (physics != null && physics2 != null && physics.Shape.MassProperties.HasValue && physics2.Shape.MassProperties.HasValue)
		{
			float mass = physics.Shape.MassProperties.Value.Mass;
			float mass2 = physics2.Shape.MassProperties.Value.Mass;
			if (mass != mass2)
			{
				return mass > mass2;
			}
			if (first.CubeGrid.BlocksCount != second.CubeGrid.BlocksCount)
			{
				return first.CubeGrid.BlocksCount > second.CubeGrid.BlocksCount;
			}
			return first.OccupiedAt < second.OccupiedAt;
		}
		return physics == null;
	}

	void IMyShipControl.UpdateControls()
	{
		UpdateControls();
	}

	void IMyShipControl.ClearMovementControl()
	{
		ClearMovementControl();
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_ShipController myObjectBuilder_ShipController = (MyObjectBuilder_ShipController)base.GetObjectBuilderCubeBlock(copy);
		myObjectBuilder_ShipController.SelectedGunId = m_selectedGunId;
		myObjectBuilder_ShipController.UseSingleWeaponMode = m_singleWeaponMode;
		myObjectBuilder_ShipController.ControlThrusters = m_controlThrusters;
		myObjectBuilder_ShipController.ControlWheels = m_controlWheels;
		myObjectBuilder_ShipController.ControlGyros = m_controlGyros;
		myObjectBuilder_ShipController.Toolbar = m_toolbar.GetObjectBuilder();
		myObjectBuilder_ShipController.BuildToolbar = m_buildToolbar.GetObjectBuilder();
		myObjectBuilder_ShipController.OnLockedToolbar = OnLockedToolbar.GetObjectBuilder();
		myObjectBuilder_ShipController.IsMainCockpit = m_isMainCockpit;
		myObjectBuilder_ShipController.HorizonIndicatorEnabled = HorizonIndicatorEnabled;
		myObjectBuilder_ShipController.IsTargetLockingEnabled = m_isTargetLockingEnabled;
		myObjectBuilder_ShipController.OccupiedAt = m_occupiedAt;
		return myObjectBuilder_ShipController;
	}

	public override MatrixD GetViewMatrix()
	{
		MatrixD matrix = GetHeadMatrix(!ForceFirstPersonCamera, !ForceFirstPersonCamera);
		MatrixD.Invert(ref matrix, out var result);
		return result;
	}

	public override void OnAddedToScene(object source)
	{
		Render.NearFlag = false;
		base.OnAddedToScene(source);
		MyPlayerCollection.UpdateControl(CubeGrid);
	}

	public override void OnRemovedFromScene(object source)
	{
		m_controlSystems.ApplyChanges();
		base.OnRemovedFromScene(source);
	}

	public override void OnRegisteredToGridSystems()
	{
		m_gridGyroSystem = CubeGrid.GridSystems.GyroSystem;
		GridReflectorLights = CubeGrid.GridSystems.ReflectorLightSystem;
		CubeGrid.AddedToLogicalGroup += CubeGrid_AddedToLogicalGroup;
		CubeGrid.RemovedFromLogicalGroup += CubeGrid_RemovedFromLogicalGroup;
		SetWeaponSystem(CubeGrid.GridSystems.WeaponSystem);
		base.OnRegisteredToGridSystems();
	}

	public override void OnUnregisteredFromGridSystems()
	{
		if (EntityThrustComponent != null)
		{
			ClearMovementControl();
		}
		CubeGrid.AddedToLogicalGroup -= CubeGrid_AddedToLogicalGroup;
		CubeGrid.RemovedFromLogicalGroup -= CubeGrid_RemovedFromLogicalGroup;
		CubeGrid_RemovedFromLogicalGroup();
		m_gridGyroSystem = null;
		GridReflectorLights = null;
		base.OnUnregisteredFromGridSystems();
	}

	public override void UpdateVisual()
	{
		if (Render.NearFlag)
		{
			Render.ColorMaskHsv = SlimBlock.ColorMaskHSV;
		}
		else
		{
			base.UpdateVisual();
		}
	}

	public bool IsTargetLockingEnabled()
	{
		return IsTargetLockingEnabledValue;
	}

	public virtual void SetLockedTarget(VRage.Game.ModAPI.IMyCubeGrid target)
	{
		if (target != null)
		{
			MyShipControllerDefinition blockDefinition = BlockDefinition;
			if (blockDefinition != null && blockDefinition.TargetLockingEnabled)
			{
				TargetData = new MyCharacter.MyTargetData
				{
					TargetId = target.EntityId,
					IsTargetLocked = true,
					LockingProgress = 1f,
					ControlledBlockId = EntityId
				};
				return;
			}
		}
		TargetData = MyCharacter.MyTargetData.EmptyTargetData;
	}

	public void SetLockedTarget(IMyCharacter target)
	{
		if (target != null)
		{
			MyShipControllerDefinition blockDefinition = BlockDefinition;
			if (blockDefinition != null && blockDefinition.TargetLockingEnabled)
			{
				TargetData = new MyCharacter.MyTargetData
				{
					TargetId = target.EntityId,
					IsTargetLocked = true,
					LockingProgress = 1f,
					ControlledBlockId = EntityId
				};
				return;
			}
		}
		TargetData = MyCharacter.MyTargetData.EmptyTargetData;
	}

	public MatrixD GetWorldMatrix()
	{
		return PositionComp.WorldMatrixRef;
	}

	public bool CanActiveToolShoot()
	{
		if (Toolbar?.SelectedItem is MyToolbarItemWeapon { AmmoCount: >=0 })
		{
			return true;
		}
		if (GridSelectionSystem.CurrentGuns.Count > 0)
		{
			foreach (IMyGunObject<MyDeviceBase> currentGun in GridSelectionSystem.CurrentGuns)
			{
				if (currentGun.EnabledInWorldRules && currentGun.IsTargetLockingCapable && currentGun.GetTotalAmmunitionAmount() > 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool IsShipToolSelected()
	{
		if (GridSelectionSystem.CurrentGuns.Count > 0)
		{
			foreach (IMyGunObject<MyDeviceBase> currentGun in GridSelectionSystem.CurrentGuns)
			{
				if (currentGun is MyCubeBlock myCubeBlock && !(myCubeBlock.BlockDefinition is MyShipToolDefinition))
				{
					return false;
				}
			}
			return true;
		}
		return false;
	}

	public Vector3D GetActiveToolPosition()
	{
		if (Toolbar?.SelectedItem != null && GridSelectionSystem?.WeaponSystem != null && Toolbar?.SelectedItem is MyToolbarItemWeapon myToolbarItemWeapon && GridSelectionSystem.WeaponSystem.HasGunsOfId(myToolbarItemWeapon.Definition.Id))
		{
			HashSet<IMyGunObject<MyDeviceBase>> gunsById = GridSelectionSystem.WeaponSystem.GetGunsById(myToolbarItemWeapon.Definition.Id);
			Vector3D zero = Vector3D.Zero;
			foreach (IMyGunObject<MyDeviceBase> item in gunsById)
			{
				zero += item.GetMuzzlePosition();
			}
			return zero / gunsById.Count;
		}
		return PositionComp.WorldMatrixRef.Translation;
	}

	public void WheelJump(bool controlPressed)
	{
		if (ControllerInfo.Controller != null)
		{
			WheelJumpFromOtherBlock(controlPressed);
		}
	}

	public bool TryEnableBrakes(bool enable)
	{
		if (!MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT)
		{
			return false;
		}
		if (GridWheels == null || !ControlWheels)
		{
			return false;
		}
		if (!EnableShipControl || (!IsMainCockpit && CubeGrid.HasMainCockpit()))
		{
			return false;
		}
		CubeGrid.GridSystems.WheelSystem.Brake = enable;
		return true;
	}

	protected bool IsShooting(MyShootActionEnum action)
	{
		return m_isShooting[(uint)action];
	}

	public bool IsShooting()
	{
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum myShootActionEnum in values)
		{
			if (m_isShooting[(uint)myShootActionEnum])
			{
				return true;
			}
		}
		return false;
	}

	private void OccupiedAtChanged(SyncBase obj)
	{
		if (ControllerInfo.Controller != null)
		{
			CubeGrid?.GridSystems?.ControlSystem?.ScheduleControlUpdate();
		}
	}

	private void ClientStateOnValueChanged(SyncBase obj)
	{
		if (!Sync.IsServer || MyEventContext.Current.IsLocallyInvoked || (Pilot != null && Pilot.GetPlayerId(out var playerId) && playerId.SteamId == MyEventContext.Current.Sender.Value))
		{
			if (m_clientState.Value.HasValue)
			{
				MyCockpitMoveState value = m_clientState.Value.Value;
				MoveAndRotate(value.Move, value.Rotation, value.Roll);
			}
			else
			{
				MoveAndRotate(Vector3.Zero, Vector2.Zero, 0f);
			}
		}
	}

	protected override void CreateTerminalControls()
	{
		if (!MyTerminalControlFactory.AreControlsCreated<MyShipController>())
		{
			base.CreateTerminalControls();
			InitControlsStatic();
		}
	}

	private static void InitControlsStatic()
	{
		if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT)
		{
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox = new MyTerminalControlCheckbox<MyShipController>("ControlThrusters", MySpaceTexts.TerminalControlPanel_Cockpit_ControlThrusters, MySpaceTexts.TerminalControlPanel_Cockpit_ControlThrusters)
			{
				Getter = (MyShipController x) => x.ControlThrusters,
				Setter = (MyShipController x, bool v) =>
				{
					x.ControlThrusters = v;
				},
				Visible = (MyShipController x) => x.m_enableShipControl,
				Enabled = (MyShipController x) => x.IsMainCockpitFree()
			};
			MyTerminalAction<MyShipController> myTerminalAction = myTerminalControlCheckbox.EnableAction();
			if (myTerminalAction != null)
			{
				myTerminalAction.Enabled = (MyShipController x) => x.m_enableShipControl;
			}
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox);
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox2 = new MyTerminalControlCheckbox<MyShipController>("ControlWheels", MySpaceTexts.TerminalControlPanel_Cockpit_ControlWheels, MySpaceTexts.TerminalControlPanel_Cockpit_ControlWheels)
			{
				Getter = (MyShipController x) => x.ControlWheels,
				Setter = (MyShipController x, bool v) =>
				{
					x.ControlWheels = v;
				},
				Visible = (MyShipController x) => x.m_enableShipControl,
				Enabled = (MyShipController x) => x.GridWheels.WheelCount > 0 && x.IsMainCockpitFree()
			};
			myTerminalAction = myTerminalControlCheckbox2.EnableAction();
			if (myTerminalAction != null)
			{
				myTerminalAction.Enabled = (MyShipController x) => x.m_enableShipControl;
			}
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox2);
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox3 = new MyTerminalControlCheckbox<MyShipController>("ControlGyros", MySpaceTexts.TerminalControlPanel_Cockpit_ControlGyros, MySpaceTexts.TerminalControlPanel_Cockpit_ControlGyros_Tooltip)
			{
				Getter = (MyShipController x) => x.ControlGyros,
				Setter = (MyShipController x, bool v) =>
				{
					x.ControlGyros = v;
				},
				Visible = (MyShipController x) => x.m_enableShipControl,
				Enabled = (MyShipController x) => x.IsMainCockpitFree()
			};
			myTerminalAction = myTerminalControlCheckbox3.EnableAction();
			if (myTerminalAction != null)
			{
				myTerminalAction.Enabled = (MyShipController x) => x.m_enableShipControl;
			}
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox3);
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox4 = new MyTerminalControlCheckbox<MyShipController>("HandBrake", MySpaceTexts.TerminalControlPanel_Cockpit_Handbrake, MySpaceTexts.ControlMenuItemLabel_Handbrake)
			{
				Getter = (MyShipController x) => x.CubeGrid.GridSystems.WheelSystem.IsParked,
				Setter = (MyShipController x, bool v) =>
				{
					x.SetHandbrake(v);
				},
				Visible = (MyShipController x) => x.m_enableShipControl,
				Enabled = (MyShipController x) => x.GridWheels.WheelCount > 0 && x.IsMainCockpitFree()
			};
			myTerminalAction = myTerminalControlCheckbox4.EnableAction();
			if (myTerminalAction != null)
			{
				myTerminalAction.Action = (MyShipController x) =>
				{
					x.SwitchHandbrake();
				};
				myTerminalAction.Enabled = (MyShipController x) => x.m_enableShipControl;
				myTerminalAction.Callable = (MyShipController x) => x.m_enableShipControl;
			}
			myTerminalControlCheckbox4.EnableOnOffActions((MyShipController x) => x.m_enableShipControl);
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox4);
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox5 = new MyTerminalControlCheckbox<MyShipController>("Park", MySpaceTexts.TerminalControlPanel_Cockpit_Park, MySpaceTexts.ControlMenuItemLabel_Park)
			{
				Getter = (MyShipController x) => x.CubeGrid.IsParked,
				Setter = (MyShipController x, bool v) =>
				{
					x.SetParkedStatus(v);
				},
				Visible = (MyShipController x) => x.m_enableShipControl,
				Enabled = (MyShipController x) => x.GridWheels.WheelCount > 0 && x.IsMainCockpitFree()
			};
			myTerminalAction = myTerminalControlCheckbox5.EnableAction();
			if (myTerminalAction != null)
			{
				myTerminalAction.Action = (MyShipController x) =>
				{
					x.SwitchParkedStatus();
				};
				myTerminalAction.Enabled = (MyShipController x) => x.m_enableShipControl;
				myTerminalAction.Callable = (MyShipController x) => x.m_enableShipControl;
			}
			myTerminalControlCheckbox5.EnableOnOffActions((MyShipController x) => x.m_enableShipControl);
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox5);
		}
		if (MyFakes.ENABLE_DAMPENERS_OVERRIDE)
		{
			MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox6 = new MyTerminalControlCheckbox<MyShipController>("DampenersOverride", MySpaceTexts.ControlName_InertialDampeners, MySpaceTexts.ControlName_InertialDampeners)
			{
				Getter = (MyShipController x) => x.EntityThrustComponent != null && x.EntityThrustComponent.DampenersEnabled,
				Setter = (MyShipController x, bool v) =>
				{
					x.CubeGrid.EnableDampingInternal(v, updateProxy: true);
				},
				Visible = (MyShipController x) => x.m_enableShipControl
			};
			MyTerminalAction<MyShipController> myTerminalAction2 = myTerminalControlCheckbox6.EnableAction();
			if (myTerminalAction2 != null)
			{
				myTerminalAction2.Enabled = (MyShipController x) => x.m_enableShipControl;
				myTerminalAction2.Callable = (MyShipController x) => x.m_enableShipControl;
			}
			myTerminalControlCheckbox6.EnableOnOffActions((MyShipController x) => x.m_enableShipControl);
			myTerminalControlCheckbox6.Enabled = (MyShipController x) => x.IsMainCockpitFree();
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox6);
		}
		MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox7 = new MyTerminalControlCheckbox<MyShipController>("HorizonIndicator", MySpaceTexts.TerminalControlPanel_Cockpit_HorizonIndicator, MySpaceTexts.TerminalControlPanel_Cockpit_HorizonIndicator)
		{
			Getter = (MyShipController x) => x.HorizonIndicatorEnabled,
			Setter = (MyShipController x, bool v) =>
			{
				x.HorizonIndicatorEnabled = v;
			},
			Enabled = (MyShipController x) => true,
			Visible = (MyShipController x) => x.CanHaveHorizon()
		};
		myTerminalControlCheckbox7.EnableAction().Enabled = (MyShipController x) => x.CanHaveHorizon();
		MyTerminalControlFactory.AddControl(myTerminalControlCheckbox7);
		MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox8 = new MyTerminalControlCheckbox<MyShipController>("MainCockpit", MySpaceTexts.TerminalControlPanel_Cockpit_MainCockpit, MySpaceTexts.TerminalControlPanel_Cockpit_MainCockpit)
		{
			Getter = (MyShipController x) => x.IsMainCockpit,
			Setter = (MyShipController x, bool v) =>
			{
				x.IsMainCockpit = v;
			},
			Enabled = (MyShipController x) => x.IsMainCockpitFree(),
			Visible = (MyShipController x) => x.CanBeMainCockpit()
		};
		myTerminalControlCheckbox8.EnableAction().Enabled = (MyShipController x) => x.CanBeMainCockpit();
		MyTerminalControlFactory.AddControl(myTerminalControlCheckbox8);
		MyTerminalControlCheckbox<MyShipController> myTerminalControlCheckbox9 = new MyTerminalControlCheckbox<MyShipController>("TargetLocking", MySpaceTexts.TerminalControlPanel_Cockpit_EnableTargetLocking, MySpaceTexts.TerminalControlPanel_Cockpit_EnableTargetLocking)
		{
			Getter = (MyShipController x) => x.IsTargetLockingEnabledValue,
			Setter = (MyShipController x, bool v) =>
			{
				x.IsTargetLockingEnabledValue = v;
			},
			Enabled = (MyShipController x) => true,
			Visible = (MyShipController x) => x is MyCockpit && x.BlockDefinition.TargetLockingEnabled
		};
		myTerminalControlCheckbox9.EnableAction().Enabled = (MyShipController x) => x is MyCockpit && x.BlockDefinition.TargetLockingEnabled;
		MyTerminalControlFactory.AddControl(myTerminalControlCheckbox9);
		MyTerminalControlFactory.AddControl(new MyTerminalControlButton<MyShipController>("OpenToolbar", MySpaceTexts.BlockPropertyTitle_CockpitOnLockedToolbarOpen, MySpaceTexts.BlockPropertyTitle_CockpitOnLockedToolbarOpen, (MyShipController self) =>
		{
			if (MyGuiScreenToolbarConfigBase.Static == null)
			{
				MyToolbarComponent.CurrentToolbar = self.OnLockedToolbar;
				MyGuiScreenBase myGuiScreenBase = MyGuiSandbox.CreateScreen(MyPerGameSettings.GUI.ToolbarConfigScreen, 0, self, null);
				MyToolbarComponent.AutoUpdate = false;
				myGuiScreenBase.Closed += (MyGuiScreenBase source, bool isUnloading) =>
				{
					MyToolbarComponent.AutoUpdate = true;
				};
				MyGuiSandbox.AddScreen(myGuiScreenBase);
			}
		})
		{
			Tooltip = MySpaceTexts.BlockPropertyTooltip_CockpitOnLockedToolbarOpen,
			Visible = (MyShipController x) => x.m_enableShipControl
		});
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		SyncFlag = true;
		base.Init(objectBuilder, cubeGrid);
		MyDefinitionManager.Static.GetCubeBlockDefinition(objectBuilder.GetId());
		m_enableFirstPerson = BlockDefinition.EnableFirstPerson || !MySession.Static.Settings.Enable3rdPersonView;
		m_enableShipControl = BlockDefinition.EnableShipControl;
		m_enableBuilderCockpit = BlockDefinition.EnableBuilderCockpit;
		m_rechargeSocket = new MyRechargeSocket();
		MyObjectBuilder_ShipController myObjectBuilder_ShipController = (MyObjectBuilder_ShipController)objectBuilder;
		m_selectedGunId = myObjectBuilder_ShipController.SelectedGunId;
		m_controlThrusters.SetLocalValue(myObjectBuilder_ShipController.ControlThrusters);
		m_controlWheels.SetLocalValue(myObjectBuilder_ShipController.ControlWheels);
		m_controlGyros.SetLocalValue(myObjectBuilder_ShipController.ControlGyros);
		m_isTargetLockingEnabled.SetLocalValue(myObjectBuilder_ShipController.IsTargetLockingEnabled && BlockDefinition.TargetLockingEnabled);
		m_occupiedAt.SetLocalValue(myObjectBuilder_ShipController.OccupiedAt);
		if (myObjectBuilder_ShipController.IsMainCockpit)
		{
			m_isMainCockpit.SetLocalValue(newValue: true);
		}
		m_horizonIndicatorEnabled.SetLocalValue(myObjectBuilder_ShipController.HorizonIndicatorEnabled);
		m_toolbar = new MyToolbar(ToolbarType);
		m_toolbar.Init(myObjectBuilder_ShipController.Toolbar, this);
		m_toolbar.ItemChanged += Toolbar_ItemChanged;
		m_toolbar.CanShowYesNoBackgrounds = false;
		m_buildToolbar = new MyToolbar(MyToolbarType.BuildCockpit);
		m_buildToolbar.Init(myObjectBuilder_ShipController.BuildToolbar, this);
		m_buildToolbar.ItemChanged += Toolbar_ItemChanged;
		m_buildToolbar.CanShowYesNoBackgrounds = false;
		OnLockedToolbar = new MyToolbar(MyToolbarType.ButtonPanel, 2, 10);
		OnLockedToolbar.Init(myObjectBuilder_ShipController.OnLockedToolbar, this);
		OnLockedToolbar.DrawNumbers = false;
		OnLockedToolbar.ItemChanged += Toolbar_ItemChanged;
		Components.Add(new MyToolbarProviderComponent(this));
		SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
		NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
		m_baseIdleSound = BlockDefinition.PrimarySound;
		CubeGrid.OnGridSplit += CubeGrid_OnGridSplit;
		Components.ComponentAdded += OnComponentAdded;
		Components.ComponentRemoved += OnComponentRemoved;
		if (!string.IsNullOrEmpty(BlockDefinition.GetInSound))
		{
			m_getInCockpitSound = new MySoundPair(BlockDefinition.GetInSound);
		}
		if (!string.IsNullOrEmpty(BlockDefinition.GetOutSound))
		{
			GetOutOfCockpitSound = new MySoundPair(BlockDefinition.GetOutSound);
		}
		m_controlThrusters.ValueChanged += m_controlThrusters_ValueChanged;
	}

	private void m_controlThrusters_ValueChanged(SyncBase obj)
	{
		if (EntityThrustComponent != null && Sync.Players.HasExtendedControl(this, CubeGrid))
		{
			EntityThrustComponent.Enabled = m_controlThrusters;
		}
	}

	protected virtual void ComponentStack_IsFunctionalChanged()
	{
	}

	public virtual MatrixD GetHeadMatrix(bool includeY, bool includeX = true, bool forceBoneMatrix = false, bool forceHeadBone = false)
	{
		return PositionComp.WorldMatrixRef;
	}

	public void MoveAndRotate(Vector3 moveIndicator, Vector2 rotationIndicator, float rollIndicator)
	{
		MoveIndicator = moveIndicator;
		RotationIndicator = rotationIndicator;
		RollIndicator = rollIndicator;
		MyGroupControlSystem controlSystem = CubeGrid.GridSystems.ControlSystem;
		if (controlSystem == null || controlSystem.GetShipController()?.ControllableEntity != this)
		{
			if (MoveIndicator == Vector3.Zero && RotationIndicator == Vector2.Zero && RollIndicator == 0f)
			{
				m_clientState.Value = null;
				return;
			}
			m_clientState.Value = new MyCockpitMoveState
			{
				Move = MoveIndicator,
				Rotation = RotationIndicator,
				Roll = RollIndicator
			};
		}
	}

	public void WheelJumpFromOtherBlock(bool controlPressed)
	{
		if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && GridWheels != null && ControlWheels && m_enableShipControl && IsControllingCockpit())
		{
			CubeGrid.GridSystems.WheelSystem.UpdateJumpControlState(controlPressed, sync: true);
		}
	}

	public void MoveAndRotate()
	{
		if (Closed)
		{
			return;
		}
		MyGroupControlSystem controlSystem = CubeGrid.GridSystems.ControlSystem;
		if (controlSystem == null || (controlSystem.GetShipController() != null && controlSystem.GetShipController().ControllableEntity != this))
		{
			return;
		}
		LastMotionIndicator = MoveIndicator;
		LastRotationIndicator = new Vector3(RotationIndicator, RollIndicator);
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(CubeGrid.EntityId))
		{
			PerFrameData data = new PerFrameData
			{
				MovementData = new MovementData
				{
					MoveVector = MoveIndicator,
					RotateVector = new SerializableVector3(RotationIndicator.X, RotationIndicator.Y, RollIndicator)
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(CubeGrid.EntityId, data);
		}
		if (m_enableShipControl && MoveIndicator == Vector3.Zero && RotationIndicator == Vector2.Zero && RollIndicator == 0f)
		{
			ClearMovementControl();
		}
		else
		{
			if ((!IsMainCockpit && CubeGrid.HasMainCockpit() && !m_mainCockpitOverwritten) || (EntityThrustComponent == null && m_gridGyroSystem == null && GridWheels == null) || GridResourceDistributor == null)
			{
				return;
			}
			MyPlayer controllingPlayer = Sync.Players.GetControllingPlayer(CubeGrid);
			MyPlayer myPlayer = ControllerInfo.Controller?.Player;
			if ((!Sync.Players.HasExtendedControl(this, CubeGrid) && !MySessionComponentReplay.Static.IsEntityBeingReplayed(CubeGrid.EntityId) && (Pilot == null || controllingPlayer == null || controllingPlayer.Character != Pilot) && (Pilot == null || myPlayer == null || myPlayer.Character != Pilot)) || !m_enableShipControl)
			{
				return;
			}
			if (!CubeGrid.Physics.RigidBody.IsActive)
			{
				CubeGrid.ActivatePhysics();
			}
			MyEntityThrustComponent entityThrustComponent = EntityThrustComponent;
			if (CubeGrid.GridSystems.ResourceDistributor.ResourceState != MyResourceStateEnum.NoPower)
			{
				Orientation.GetMatrix(out var result);
				if (entityThrustComponent != null)
				{
					entityThrustComponent.Enabled = m_controlThrusters;
					Vector3 vector = Vector3.Transform(MoveIndicator, result);
					entityThrustComponent.ControlThrust += vector;
				}
				if (m_gridGyroSystem != null && (bool)m_controlGyros)
				{
					Vector2 vector2 = RotationIndicator / 20f;
					vector2 = Vector2.ClampToSphere(vector2, 1f);
					float num = RollIndicator * 0.2f;
					Vector3 vector3 = Vector3.Transform(new Vector3(0f - vector2.X, 0f - vector2.Y, 0f - num), result);
					Vector3.ClampToSphere(vector3, 1f);
					m_gridGyroSystem.ControlTorque = vector3;
				}
				if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && GridWheels != null && ControlWheels)
				{
					GridWheels.AngularVelocity = MoveIndicator;
				}
			}
		}
	}

	public void MoveAndRotateStopped()
	{
		ClearMovementControl();
	}

	public void ClearMovementControl()
	{
		if (Pilot == null)
		{
			MyCharacter lastPilot = m_lastPilot;
			if (lastPilot == null || lastPilot.StatComp?.HealthRatio != 0f)
			{
				return;
			}
		}
		else
		{
			if (!Pilot.GetPlayerId(out var playerId))
			{
				return;
			}
			IMyControllableEntity myControllableEntity = MySession.Static.Players.GetPlayerById(playerId)?.Controller.ControlledEntity;
			if (myControllableEntity == null || (myControllableEntity != this && (!(myControllableEntity is IMyWheelControllableEntity myWheelControllableEntity) || myWheelControllableEntity.PreviousController != this)))
			{
				return;
			}
		}
		MoveIndicator = Vector3.Zero;
		RotationIndicator = Vector2.Zero;
		RollIndicator = 0f;
		if (m_enableShipControl)
		{
			MyEntityThrustComponent entityThrustComponent = EntityThrustComponent;
			if (entityThrustComponent != null && !entityThrustComponent.AutopilotEnabled)
			{
				entityThrustComponent.ControlThrust = Vector3.Zero;
			}
			if (m_gridGyroSystem != null && !m_gridGyroSystem.AutopilotEnabled)
			{
				m_gridGyroSystem.ControlTorque = Vector3.Zero;
			}
			if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && GridWheels != null)
			{
				GridWheels.AngularVelocity = Vector3.Zero;
			}
		}
	}

	public override void UpdatingStopped()
	{
		base.UpdatingStopped();
		ClearMovementControl();
	}

	public void UpdateControls()
	{
		MoveAndRotate();
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		if (CubeGrid.GridSystems.ControlSystem != null && (CubeGrid.GridSystems.ControlSystem.GetShipController()?.ControllableEntity == this || CubeGrid.ControlledFromTurret))
		{
			if (EntityThrustComponent != null && !EntityThrustComponent.AutopilotEnabled)
			{
				EntityThrustComponent.ControlThrust = Vector3.Zero;
			}
			if (m_gridGyroSystem != null && !m_gridGyroSystem.AutopilotEnabled)
			{
				m_gridGyroSystem.ControlTorque = Vector3.Zero;
			}
			if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && GridWheels != null)
			{
				GridWheels.AngularVelocity = Vector3.Zero;
			}
		}
		if (ControllerInfo.Controller != null && MySession.Static.LocalHumanPlayer != null && ControllerInfo.Controller == MySession.Static.LocalHumanPlayer.Controller)
		{
			MyEntityController controller = CubeGrid.GridSystems.ControlSystem.GetController();
			if (controller == ControllerInfo.Controller)
			{
				if (m_noControlNotification != null)
				{
					MyHud.Notifications.Remove(m_noControlNotification);
					m_noControlNotification = null;
				}
			}
			else if (m_noControlNotification == null && EnableShipControl)
			{
				if (controller == null && CubeGrid.GridSystems.ControlSystem.GetShipController() != null)
				{
					if (CubeGrid.GridSystems.ControlSystem.GetShipController().Priority == ControllerPriority.AutoPilot)
					{
						m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControlAutoPilot, 0);
					}
					else
					{
						m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControlLowerPriority, 0);
					}
				}
				else if (CubeGrid.HasMainCockpit() && !CubeGrid.IsMainCockpit(this))
				{
					m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControlNotMain);
				}
				else if (controller?.ControlledEntity is MyCubeBlock && !CubeGrid.CubeBlocks.Contains((controller.ControlledEntity as MyCubeBlock).SlimBlock))
				{
					m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControlOtherShip, 0);
				}
				else if (CubeGrid.IsStatic)
				{
					m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControlStation, 0);
				}
				else
				{
					m_noControlNotification = new MyHudNotification(MySpaceTexts.Notification_NoControl, 0, "Red");
				}
				MyHud.Notifications.Add(m_noControlNotification);
			}
		}
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum action in values)
		{
			if (IsShooting(action))
			{
				Shoot(action);
			}
		}
		if (CanBeMainCockpit())
		{
			if (CubeGrid.HasMainCockpit() && !CubeGrid.IsMainCockpit(this))
			{
				DetailedInfo.Clear();
				DetailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MainCockpit));
				DetailedInfo.Append(": " + CubeGrid.MainCockpit.CustomName);
			}
			else
			{
				DetailedInfo.Clear();
			}
		}
		HandleBuildingMode();
		if (m_isLeaveNotificationVisible)
		{
			if (MyInput.Static?.IsJoystickLastUsed != m_joystickLastUsed)
			{
				RefreshControlNotifications();
				MyGuiScreenHudSpace.Static?.MarkerRender?.TargetIndicatorRender?.UpdateTargetLockNotification(forceUpdate: true);
			}
			m_joystickLastUsed = MyInput.Static.IsJoystickLastUsed;
		}
	}

	public override void UpdateAfterSimulation10()
	{
		base.UpdateAfterSimulation10();
		if (Sync.MultiplayerActive && Sync.IsServer && m_lastMoveIndicator != MoveIndicator)
		{
			MyControllerInfo controllerInfo = ControllerInfo;
			if (controllerInfo != null)
			{
				MyEntityController controller = controllerInfo.Controller;
				if (controller != null)
				{
					MyPlayer player = controller.Player;
					if (player != null)
					{
						_ = player.Id;
						if (true)
						{
							MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.SyncMoveIndicator, MoveIndicator, new EndpointId(ControllerInfo.Controller.Player.Id.SteamId));
						}
					}
				}
			}
		}
		m_lastMoveIndicator = MoveIndicator;
	}

	[Event(null, 1838)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[BroadcastExcept]
	private void SyncMoveIndicator(Vector3 moveIndicator)
	{
		MoveIndicator = moveIndicator;
	}

	private void HandleBuildingMode()
	{
		if (MySandboxGame.Config.ExperimentalMode && ((BuildingMode && !MySession.Static.IsCameraControlledObject()) || (MyInput.Static.IsNewKeyPressed(MyKeys.G) && MyInput.Static.IsAnyCtrlKeyPressed() && !MyInput.Static.IsAnyMousePressed() && m_enableBuilderCockpit && CanBeMainCockpit() && MySession.Static.IsCameraControlledObject() && MySession.Static.ControlledEntity == this)))
		{
			BuildingMode = !BuildingMode;
			MyGuiAudio.PlaySound(MyGuiSounds.HudUse);
			Toolbar.Unselect();
			if (BuildingMode)
			{
				MyHud.Crosshair.ChangeDefaultSprite(MyHudTexturesEnum.Target_enemy, 0.01f);
				MyCubeBuilder.Static.Activate();
			}
			else
			{
				MyHud.Crosshair.ResetToDefault();
				MyCubeBuilder.Static.Deactivate();
			}
		}
	}

	public override void UpdateBeforeSimulation100()
	{
		if (m_useSoundEmitter != null)
		{
			m_useSoundEmitter.Update();
			UpdateSoundState();
		}
		base.UpdateBeforeSimulation100();
	}

	public static bool HasPriorityOver(MyShipController first, MyShipController second)
	{
		return ((IMyShipControl)first).HasPriorityOver((IMyShipControl)first, (IMyShipControl)second);
	}

	public void RefreshControlNotifications()
	{
		RemoveControlNotifications();
		string text = "[" + MyInput.Static.GetGameControl(MyControlsSpace.USE).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]";
		m_notificationLeave = new MyHudNotification(LeaveNotificationHintText, 0);
		if (!MyInput.Static.IsJoystickConnected() || !MyInput.Static.IsJoystickLastUsed)
		{
			m_notificationLeave.SetTextFormatArguments(text, DisplayNameText);
		}
		else
		{
			m_notificationLeave.SetTextFormatArguments(MyControllerHelper.GetCodeForControl(MySpaceBindingCreator.CX_SPACESHIP, MyControlsSpace.USE), DisplayNameText);
		}
		m_notificationLeave.Level = MyNotificationLevel.Control;
		string text2 = "[" + MyInput.Static.GetGameControl(MyControlsSpace.TERMINAL).GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) + "]";
		if (!MyInput.Static.IsJoystickConnected() || !MyInput.Static.IsJoystickLastUsed)
		{
			m_notificationTerminal = new MyHudNotification(MySpaceTexts.NotificationHintOpenShipControlPanel, 0);
			m_notificationTerminal.SetTextFormatArguments(text2);
			m_notificationTerminal.Level = MyNotificationLevel.Control;
		}
		else
		{
			m_notificationTerminal = null;
		}
		MyHud.Notifications.Add(m_notificationLeave);
		if (m_notificationTerminal != null)
		{
			MyHud.Notifications.Add(m_notificationTerminal);
		}
		m_isLeaveNotificationVisible = true;
	}

	public void RemoveControlNotifications()
	{
		if (m_notificationLeave != null)
		{
			MyHud.Notifications.Remove(m_notificationLeave);
		}
		if (m_notificationTerminal != null)
		{
			MyHud.Notifications.Remove(m_notificationTerminal);
		}
		m_isLeaveNotificationVisible = false;
	}

	private void RefreshDlcNotification()
	{
		if (m_dlcNotificationDisplayed == null)
		{
			MySessionComponentDLC component = MySession.Static.GetComponent<MySessionComponentDLC>();
			MyDlcDefinition firstMissingDefinitionDLC = component.GetFirstMissingDefinitionDLC(BlockDefinition, Sync.MyId);
			if (firstMissingDefinitionDLC != null)
			{
				component.PushUsedUnownedDLC(firstMissingDefinitionDLC);
				m_dlcNotificationDisplayed = firstMissingDefinitionDLC;
			}
		}
	}

	private void RemoveDlcNotification()
	{
		if (m_dlcNotificationDisplayed != null)
		{
			MySession.Static.GetComponent<MySessionComponentDLC>().PopUsedUnownedDLC(m_dlcNotificationDisplayed);
			m_dlcNotificationDisplayed = null;
		}
	}

	private void OnComponentAdded(Type arg1, IMyEntityComponentBase arg2)
	{
		if (!(arg1 != typeof(MyCasterComponent)))
		{
			m_raycaster = arg2 as MyCasterComponent;
			PositionComp.OnPositionChanged += OnPositionChanged;
			OnPositionChanged(PositionComp);
		}
	}

	private void OnComponentRemoved(Type componentType, IMyEntityComponentBase component)
	{
		if (componentType == typeof(MyCasterComponent))
		{
			m_raycaster = null;
		}
		if (component is MyPositionComponentBase myPositionComponentBase)
		{
			myPositionComponentBase.OnPositionChanged -= OnPositionChanged;
		}
	}

	private void OnPositionChanged(MyPositionComponentBase obj)
	{
		MatrixD newTransform = obj.WorldMatrixRef;
		Vector3D translation = Vector3D.Transform(BlockDefinition.RaycastOffset, newTransform);
		newTransform.Translation = translation;
		m_raycaster?.OnWorldPosChanged(ref newTransform);
	}

	protected virtual void OnControlAcquired_UpdateCamera()
	{
	}

	protected virtual bool IsCameraController()
	{
		return false;
	}

	private void OnControlEntityChanged(IMyControllableEntity oldControl, IMyControllableEntity newControl)
	{
		if (m_enableShipControl && oldControl?.Entity != null && newControl?.Entity != null && CubeGrid.IsMainCockpit(oldControl.Entity as MyTerminalBlock))
		{
			MyEntity myEntity = oldControl.Entity.Parent ?? oldControl.Entity;
			MyEntity myEntity2 = newControl.Entity.Parent ?? newControl.Entity;
			if (myEntity.EntityId == myEntity2.EntityId)
			{
				CubeGrid.GridSystems?.ControlSystem?.AddControllerBlock(this);
				GridSelectionSystem.OnControlAcquired();
				m_mainCockpitOverwritten = true;
			}
		}
	}

	protected void OnControlAcquired(MyEntityController controller)
	{
		((IMyShipControl)this).SetOccupiedAt(MySession.Static.GameplayFrameCounter);
		controller.ControlledEntityChanged += OnControlEntityChanged;
		if (MySession.Static.LocalHumanPlayer == controller.Player || Sync.IsServer)
		{
			if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()) && CubeGrid.GridSystems.ControlSystem != null && (CubeGrid.GridSystems.ControlSystem.GetShipController()?.ControllableEntity == this || CubeGrid.GridSystems.ControlSystem.GetShipController() == null))
			{
				GridWheels.InitControl(controller.ControlledEntity as MyEntity);
			}
			if (MySession.Static.CameraController is MyEntity && IsCameraController() && MySession.Static.LocalHumanPlayer == controller.Player && !MySession.Static.GetComponent<MySessionComponentCutscenes>().IsCutsceneRunning)
			{
				MySession.Static.SetCameraController(MyCameraControllerEnum.Entity, this);
			}
			GridResourceDistributor?.ConveyorSystem_OnPoweredChanged();
			EntityThrustComponent?.MarkDirty();
			Static_CameraAttachedToChanged(null, null);
			if (MySession.Static.LocalHumanPlayer == controller.Player)
			{
				if (MySession.Static.Settings.RespawnShipDelete && CubeGrid.IsRespawnGrid)
				{
					MyHud.Notifications.Add(MyNotificationSingletons.RespawnShipWarning);
				}
				RefreshControlNotifications();
				RefreshDlcNotification();
				if (IsCameraController())
				{
					OnControlAcquired_UpdateCamera();
				}
				MyHud.HideAll();
				MyHud.Crosshair.ResetToDefault();
				MyHud.SinkGroupInfo.Visible = true;
				MyHud.GravityIndicator.Entity = this;
				MyHud.GravityIndicator.Show(null);
				MyHud.OreMarkers.Visible = true;
				MyHud.LargeTurretTargets.Visible = true;
			}
		}
		else
		{
			UpdateHudMarker();
		}
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			if (CubeGrid.GridSystems?.ControlSystem != null)
			{
				CubeGrid.GridSystems.ControlSystem.AddControllerBlock(this);
			}
			GridSelectionSystem.OnControlAcquired();
		}
		if (BuildingMode && MySession.Static.ControlledEntity is MyRemoteControl)
		{
			BuildingMode = false;
		}
		if (BuildingMode)
		{
			MyHud.Crosshair.ChangeDefaultSprite(MyHudTexturesEnum.Target_enemy, 0.01f);
		}
		else if (controller.Player == MySession.Static.LocalHumanPlayer)
		{
			MyHud.Crosshair.ResetToDefault();
		}
		MyEntityThrustComponent entityThrustComponent = EntityThrustComponent;
		if (controller == Sync.Players.GetEntityController(CubeGrid) && entityThrustComponent != null)
		{
			entityThrustComponent.Enabled = m_controlThrusters;
		}
		NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
		if (Sync.IsServer || controller.Player == MySession.Static.LocalHumanPlayer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME;
		}
	}

	protected virtual void OnControlReleased_UpdateCamera()
	{
	}

	protected virtual void OnControlReleased(MyEntityController controller)
	{
		controller.ControlledEntityChanged -= OnControlEntityChanged;
		m_mainCockpitOverwritten = false;
		MyEntityThrustComponent entityThrustComponent = EntityThrustComponent;
		if (Sync.Players.GetEntityController(this) == controller && entityThrustComponent != null)
		{
			entityThrustComponent.Enabled = true;
		}
		if ((MySession.Static.LocalHumanPlayer == controller.Player || Sync.IsServer) && entityThrustComponent != null)
		{
			ClearMovementControl();
		}
		if (MySession.Static.LocalHumanPlayer == controller.Player)
		{
			OnControlReleased_UpdateCamera();
			ForceFirstPersonCamera = false;
			if (MyGuiScreenGamePlay.Static != null)
			{
				Static_CameraAttachedToChanged(null, null);
			}
			MyHud.Notifications.Remove(MyNotificationSingletons.RespawnShipWarning);
			RemoveControlNotifications();
			RemoveDlcNotification();
			MyHud.GravityIndicator.Hide();
			MyHud.Crosshair.HideDefaultSprite();
			MyHud.Crosshair.Recenter();
			MyHud.LargeTurretTargets.Visible = false;
			MyHud.Notifications.Remove(m_noControlNotification);
			m_noControlNotification = null;
		}
		else if (!MyFakes.ENABLE_RADIO_HUD)
		{
			MyHud.LocationMarkers.UnregisterMarker(this);
		}
		if (IsShooting())
		{
			EndShootAll();
		}
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			if (GridSelectionSystem != null)
			{
				GridSelectionSystem.OnControlReleased();
			}
			if (CubeGrid.GridSystems.ControlSystem != null)
			{
				CubeGrid.GridSystems.ControlSystem.RemoveControllerBlock(this);
			}
		}
		if (MyFakes.ENABLE_WHEEL_CONTROLS_IN_COCKPIT && m_enableShipControl && IsControllingCockpit())
		{
			GridWheels.ReleaseControl(controller.ControlledEntity as MyEntity);
		}
		m_clientState.Value = null;
	}

	public virtual void ForceReleaseControl()
	{
	}

	private void UpdateHudMarker()
	{
		if (!MyFakes.ENABLE_RADIO_HUD)
		{
			MyHud.LocationMarkers.RegisterMarker(this, new MyHudEntityParams
			{
				FlagsEnum = MyHudIndicatorFlagsEnum.SHOW_TEXT,
				Text = new StringBuilder(ControllerInfo.Controller.Player.Identity.DisplayPlatformName),
				ShouldDraw = MyHud.CheckShowPlayerNamesOnHud
			});
		}
	}

	protected virtual bool ShouldSit()
	{
		return !m_enableShipControl;
	}

	private void Static_CameraAttachedToChanged(IMyCameraController oldController, IMyCameraController newController)
	{
		if (MySession.Static.ControlledEntity == this && newController != MyThirdPersonSpectator.Static && newController != this)
		{
			EndShootAll();
		}
		UpdateCameraAfterChange();
	}

	protected virtual void UpdateCameraAfterChange(bool resetHeadLocalAngle = true)
	{
	}

	public void Shoot(MyShootActionEnum action)
	{
		if (m_enableShipControl && !IsWaitingForWeaponSwitch && GridSelectionSystem.CanShoot(action, out var _, out var _, out var _, out var _))
		{
			GridSelectionSystem.Shoot(action);
		}
	}

	public void Zoom(bool newKeyPress)
	{
	}

	public void Use()
	{
		if (GetOutOfCockpitSound == MySoundPair.Empty)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudUse);
		}
		RaiseControlledEntityUsed();
	}

	public void PlayUseSound(bool getIn)
	{
		if (m_useSoundEmitter != null)
		{
			m_useSoundEmitter.VolumeMultiplier = 1f;
			if (getIn)
			{
				m_useSoundEmitter.PlaySound(m_getInCockpitSound, stopPrevious: false, skipIntro: false, MySession.Static.LocalCharacter != null && Pilot == MySession.Static.LocalCharacter);
			}
			else
			{
				m_useSoundEmitter.PlaySound(GetOutOfCockpitSound, stopPrevious: false, skipIntro: false, MySession.Static.LocalCharacter != null && m_lastPilot == MySession.Static.LocalCharacter);
			}
		}
	}

	public void RaiseControlledEntityUsed()
	{
		MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.sync_ControlledEntity_Used);
	}

	public void UseContinues()
	{
	}

	public void PickUp()
	{
	}

	public void PickUpContinues()
	{
	}

	public void Crouch()
	{
	}

	public void Jump(Vector3 moveIndicator)
	{
	}

	public void Up()
	{
	}

	public void Down()
	{
	}

	public virtual void ShowInventory()
	{
	}

	public virtual void ShowTerminal()
	{
	}

	public virtual void ShowRemoteAccessMenu()
	{
	}

	public void SwitchDamping()
	{
		if (m_enableShipControl && EntityThrustComponent != null)
		{
			CubeGrid.EnableDampingInternal(!EntityThrustComponent.DampenersEnabled, updateProxy: true);
			if (!EntityThrustComponent.DampenersEnabled)
			{
				RelativeDampeningEntity = null;
			}
		}
	}

	public virtual void SwitchThrusts()
	{
	}

	public void Die()
	{
	}

	public void SwitchLights()
	{
		if (m_enableShipControl)
		{
			if (GridReflectorLights.ReflectorsEnabled == MyMultipleEnabledEnum.AllDisabled)
			{
				GridReflectorLights.ReflectorsEnabled = MyMultipleEnabledEnum.AllEnabled;
			}
			else
			{
				GridReflectorLights.ReflectorsEnabled = MyMultipleEnabledEnum.AllDisabled;
			}
		}
	}

	public void SwitchHandbrake()
	{
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			MyMultiplayer.RaiseEvent(CubeGrid, (MyCubeGrid x) => x.ToggleHandbrakeRequest);
		}
	}

	public void SwitchParkedStatus()
	{
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			if (CubeGrid.IsParked)
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudBrakeOff);
			}
			else
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudBrakeOn);
			}
			MyMultiplayer.RaiseEvent(CubeGrid, (MyCubeGrid x) => x.ToggleParkStateRequest);
		}
	}

	public void SetHandbrake(bool enable)
	{
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			MyMultiplayer.RaiseEvent(CubeGrid, (MyCubeGrid x) => x.SetHandbrakeRequest, enable);
		}
	}

	public void SetParkedStatus(bool park)
	{
		if (m_enableShipControl && (IsMainCockpit || !CubeGrid.HasMainCockpit()))
		{
			if (CubeGrid.IsParked != park)
			{
				MyGuiAudio.PlaySound(park ? MyGuiSounds.HudBrakeOn : MyGuiSounds.HudBrakeOff);
			}
			MyMultiplayer.RaiseEvent(CubeGrid, (MyCubeGrid x) => x.SetParkStateRequest, park);
		}
	}

	public void SwitchLandingGears()
	{
		SwitchParkedStatus();
	}

	public void SwitchReactors()
	{
		if ((CubeGrid.MainCockpit != null && !IsMainCockpit) || !m_enableShipControl)
		{
			return;
		}
		CubeGrid.SwitchPower();
		MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Group obj = MyCubeGridGroups.Static.Logical.GetGroup(CubeGrid);
		if (obj != null)
		{
			foreach (MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Node node in obj.Nodes)
			{
				if (node.NodeData.IsPowerSwitchOn != CubeGrid.IsPowerSwitchOn)
				{
					node.NodeData.SwitchPower();
				}
			}
		}
		if (CubeGrid.IsPowerSwitchOn)
		{
			CubeGrid.ChangePowerProducerState(MyMultipleEnabledEnum.AllEnabled);
		}
		else
		{
			CubeGrid.ChangePowerProducerState(MyMultipleEnabledEnum.AllDisabled);
		}
		if (!Sync.IsServer)
		{
			CubeGrid.ActivatePhysics();
		}
	}

	public void DrawHud(IMyCameraController camera, long playerId)
	{
		if (camera is MySpectatorCameraController || camera is MyCameraBlock)
		{
			MyHud.Crosshair.Recenter();
			return;
		}
		if (GridSelectionSystem != null)
		{
			GridSelectionSystem.DrawHud(camera, playerId);
		}
		Vector3D worldPosition = PositionComp.GetPosition() + 1000.0 * PositionComp.WorldMatrixRef.Forward;
		Vector2 target = Vector2.Zero;
		if (MyHudCrosshair.GetProjectedVector(worldPosition, ref target))
		{
			MyHud.Crosshair.ChangePosition(target);
		}
		if (m_raycaster == null)
		{
			return;
		}
		MySlimBlock mySlimBlock = m_raycaster.HitBlock;
		if (mySlimBlock == null)
		{
			MyWelder.ProjectionRaycastData projectionRaycastData = FindProjectedBlock();
			if (projectionRaycastData.raycastResult == BuildCheckResult.OK)
			{
				mySlimBlock = projectionRaycastData.hitCube;
			}
		}
		if (mySlimBlock != null)
		{
			if (mySlimBlock.CubeGrid.Projector == null)
			{
				MySlimBlock.SetBlockComponents(MyHud.BlockInfo, mySlimBlock);
				MyHud.BlockInfo.BlockIntegrity = mySlimBlock.Integrity / mySlimBlock.MaxIntegrity;
			}
			else
			{
				MySlimBlock.SetBlockComponents(MyHud.BlockInfo, mySlimBlock.BlockDefinition);
				MyHud.BlockInfo.BlockIntegrity = 0.01f;
				MyHud.BlockInfo.MissingComponentIndex = 0;
			}
			MyHud.BlockInfo.DefinitionId = mySlimBlock.BlockDefinition.Id;
			MyHud.BlockInfo.BlockName = mySlimBlock.BlockDefinition.DisplayNameText;
			MyHud.BlockInfo.PCUCost = mySlimBlock.BlockDefinition.PCU;
			MyHud.BlockInfo.BlockIcons = mySlimBlock.BlockDefinition.Icons;
			MyHud.BlockInfo.CriticalIntegrity = mySlimBlock.BlockDefinition.CriticalIntegrityRatio;
			MyHud.BlockInfo.CriticalComponentIndex = mySlimBlock.BlockDefinition.CriticalGroup;
			MyHud.BlockInfo.OwnershipIntegrity = mySlimBlock.BlockDefinition.OwnershipIntegrityRatio;
			MyHud.BlockInfo.BlockBuiltBy = mySlimBlock.BuiltBy;
			MyHud.BlockInfo.GridSize = mySlimBlock.CubeGrid.GridSizeEnum;
		}
		else
		{
			MyHud.BlockInfo.DefinitionId = default;
			MyHud.BlockInfo.MissingComponentIndex = -1;
			MyHud.BlockInfo.BlockName = m_raycaster.Caster.DrillDefinition.DisplayNameText;
			MyHud.BlockInfo.SetContextHelp(m_raycaster.Caster.DrillDefinition);
			MyHud.BlockInfo.PCUCost = 0;
			MyHud.BlockInfo.BlockIcons = m_raycaster.Caster.DrillDefinition.Icons;
			MyHud.BlockInfo.BlockIntegrity = 1f;
			MyHud.BlockInfo.CriticalIntegrity = 0f;
			MyHud.BlockInfo.CriticalComponentIndex = 0;
			MyHud.BlockInfo.OwnershipIntegrity = 0f;
			MyHud.BlockInfo.BlockBuiltBy = 0L;
			MyHud.BlockInfo.GridSize = MyCubeSize.Small;
			MyHud.BlockInfo.Components.Clear();
		}
	}

	public virtual bool IsLargeShip()
	{
		return true;
	}

	private void SwitchToWeaponInternal(MyDefinitionId? weapon, bool updateSync)
	{
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(CubeGrid.EntityId))
		{
			PerFrameData data = new PerFrameData
			{
				SwitchWeaponData = new SwitchWeaponData
				{
					WeaponDefinition = weapon
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(CubeGrid.EntityId, data);
		}
		if (updateSync)
		{
			RequestSwitchToWeapon(weapon, null, 0L);
			return;
		}
		StopCurrentWeaponShooting();
		if (weapon.HasValue)
		{
			SwitchToWeaponInternal(weapon);
			((Type)weapon.Value.TypeId).Name.Split(new char[1] { '_' });
		}
		else
		{
			m_selectedGunId = null;
			GridSelectionSystem.SwitchTo(null);
		}
	}

	private void SwitchToWeaponInternal(MyDefinitionId? gunId)
	{
		GridSelectionSystem.SwitchTo(gunId, m_singleWeaponMode);
		m_selectedGunId = gunId;
		if (ControllerInfo.IsLocallyHumanControlled())
		{
			if (m_weaponSelectedNotification == null)
			{
				m_weaponSelectedNotification = new MyHudNotification(MyCommonTexts.NotificationSwitchedToWeapon);
			}
			m_weaponSelectedNotification.SetTextFormatArguments(MyDefinitionManager.Static.GetDefinition(m_selectedGunId.Value).DisplayNameText);
			if (m_weaponSelectedNotification.Alive)
			{
				MyHud.Notifications.Update(m_weaponSelectedNotification);
				m_weaponSelectedNotification.ResetAliveTime();
			}
			else
			{
				MyHud.Notifications.Add(m_weaponSelectedNotification);
			}
		}
	}

	private void SwitchAmmoMagazineInternal(bool sync)
	{
		if (sync)
		{
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.OnSwitchAmmoMagazineRequest);
		}
		else if (m_enableShipControl && !IsWaitingForWeaponSwitch)
		{
			GridSelectionSystem.SwitchAmmoMagazine();
		}
	}

	private void SwitchAmmoMagazineSuccess()
	{
		if (GridSelectionSystem.CanSwitchAmmoMagazine())
		{
			SwitchAmmoMagazineInternal(sync: false);
		}
	}

	private void ShowShootNotification(MyGunStatusEnum status, IMyGunObject<MyDeviceBase> weapon)
	{
		if (!ControllerInfo.IsLocallyHumanControlled())
		{
			return;
		}
		switch (status)
		{
		case MyGunStatusEnum.NotSelected:
			if (m_noWeaponNotification == null)
			{
				m_noWeaponNotification = new MyHudNotification(MyCommonTexts.NotificationNoWeaponSelected, 2000, "Red");
				MyHud.Notifications.Add(m_noWeaponNotification);
			}
			MyHud.Notifications.Add(m_noWeaponNotification);
			break;
		case MyGunStatusEnum.OutOfAmmo:
			if (m_outOfAmmoNotification == null)
			{
				m_outOfAmmoNotification = new MyHudNotification(MyCommonTexts.OutOfAmmo, 2000, "Red");
			}
			if (weapon is MyCubeBlock)
			{
				m_outOfAmmoNotification.SetTextFormatArguments((weapon as MyCubeBlock).DisplayNameText);
			}
			MyHud.Notifications.Add(m_outOfAmmoNotification);
			break;
		case MyGunStatusEnum.NotFunctional:
			if (m_weaponNotWorkingNotification == null)
			{
				m_weaponNotWorkingNotification = new MyHudNotification(MyCommonTexts.NotificationWeaponNotWorking, 2000, "Red");
			}
			if (weapon is MyCubeBlock)
			{
				m_weaponNotWorkingNotification.SetTextFormatArguments((weapon as MyCubeBlock).DisplayNameText);
			}
			MyHud.Notifications.Add(m_weaponNotWorkingNotification);
			break;
		case MyGunStatusEnum.Disabled:
		case MyGunStatusEnum.Failed:
			break;
		}
	}

	private void CubeGrid_RemovedFromLogicalGroup()
	{
		GridSelectionSystem.WeaponSystem = null;
		GridSelectionSystem.SwitchTo(null);
	}

	private void CubeGrid_AddedToLogicalGroup(MyGridLogicalGroupData obj)
	{
		SetWeaponSystem(obj.WeaponSystem);
	}

	public void SetWeaponSystem(MyGridWeaponSystem weaponSystem)
	{
		GridSelectionSystem.WeaponSystem = weaponSystem;
		GridSelectionSystem.SwitchTo(m_selectedGunId, m_singleWeaponMode);
	}

	[Event(null, 2631)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	protected void sync_ControlledEntity_Used()
	{
		OnControlledEntity_Used();
		if (GetOutOfCockpitSound != MySoundPair.Empty)
		{
			PlayUseSound(getIn: false);
		}
	}

	[Event(null, 2639)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void OnSwitchHelmet()
	{
		Pilot?.OxygenComponent?.SwitchHelmet();
	}

	protected virtual void OnControlledEntity_Used()
	{
	}

	private void SwitchToWeaponSuccess(MyDefinitionId? weapon, MyObjectBuilder_Base weaponObjectBuilder, long weaponEntityId)
	{
		SwitchToWeaponInternal(weapon, updateSync: false);
	}

	protected void EndShootAll()
	{
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum action in values)
		{
			if (IsShooting(action))
			{
				EndShoot(action);
			}
		}
	}

	private void StopCurrentWeaponShooting()
	{
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum action in values)
		{
			if (IsShooting(action))
			{
				GridSelectionSystem.EndShoot(action);
			}
		}
	}

	private void ShootBeginFailed(MyShootActionEnum action, MyGunStatusEnum status, IMyGunObject<MyDeviceBase> failedGun)
	{
		if (failedGun != null)
		{
			failedGun.BeginFailReaction(action, status);
			if (MySession.Static.ControlledEntity != null && CubeGrid == ((MyEntity)MySession.Static.ControlledEntity).GetTopMostParent())
			{
				failedGun.BeginFailReactionLocal(action, status);
			}
		}
	}

	protected override void Closing()
	{
		if (MyFakes.ENABLE_NEW_SOUNDS)
		{
			StopLoopSound();
		}
		IsMainCockpit = false;
		if (!CubeGrid.MarkedForClose)
		{
			CubeGrid.OnGridSplit -= CubeGrid_OnGridSplit;
		}
		if (m_useSoundEmitter != null)
		{
			m_useSoundEmitter.StopSound(forced: true);
			m_useSoundEmitter = null;
		}
		base.Closing();
	}

	protected virtual void UpdateSoundState()
	{
	}

	protected virtual void StartLoopSound()
	{
	}

	protected virtual void StopLoopSound()
	{
	}

	public void RemoveUsers(bool local)
	{
		if (local)
		{
			RemoveLocal();
		}
		else
		{
			RaiseControlledEntityUsed();
		}
	}

	protected virtual void RemoveLocal()
	{
	}

	internal void SwitchWeaponMode()
	{
		SingleWeaponMode = !SingleWeaponMode;
	}

	private void MainCockpitChanged()
	{
		if ((bool)m_isMainCockpit)
		{
			CubeGrid.SetMainCockpit(this);
		}
		else if (CubeGrid.IsMainCockpit(this))
		{
			CubeGrid.SetMainCockpit(null);
		}
	}

	protected virtual bool CanBeMainCockpit()
	{
		return false;
	}

	protected virtual bool CanHaveHorizon()
	{
		return BlockDefinition.EnableShipControl;
	}

	protected bool IsMainCockpitFree()
	{
		if (CubeGrid.HasMainCockpit())
		{
			return CubeGrid.IsMainCockpit(this);
		}
		return true;
	}

	protected bool IsControllingCockpit()
	{
		if (!IsMainCockpitFree())
		{
			return m_mainCockpitOverwritten;
		}
		return true;
	}

	private void CubeGrid_OnGridSplit(MyCubeGrid grid1, MyCubeGrid grid2)
	{
		CheckGridCockpit(grid1);
		CheckGridCockpit(grid2);
	}

	private bool HasCockpit(MyCubeGrid grid)
	{
		return grid.CubeBlocks.Contains(SlimBlock);
	}

	private void CheckGridCockpit(MyCubeGrid grid)
	{
		if (!HasCockpit(grid) && grid.IsMainCockpit(this) && CubeGrid != grid)
		{
			grid.SetMainCockpit(null);
		}
	}

	private void RequestSwitchToWeapon(MyDefinitionId? weapon, MyObjectBuilder_EntityBase weaponObjectBuilder, long weaponEntityId)
	{
		if (!Sync.IsServer)
		{
			m_switchWeaponCounter++;
		}
		SerializableDefinitionId? arg = weapon;
		MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.SwitchToWeaponMessage, arg, weaponObjectBuilder, weaponEntityId);
	}

	[Event(null, 2804)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void SwitchToWeaponMessage(SerializableDefinitionId? weapon, [Serialize(MyObjectFlags.DefaultZero | MyObjectFlags.Dynamic, DynamicSerializerType = typeof(MyObjectBuilderDynamicSerializer))] MyObjectBuilder_EntityBase weaponObjectBuilder, long weaponEntityId)
	{
		if (!CanSwitchToWeapon(weapon))
		{
			if (MyEventContext.Current.IsLocallyInvoked)
			{
				OnSwitchToWeaponFailure(weapon, weaponObjectBuilder, weaponEntityId);
				return;
			}
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.OnSwitchToWeaponFailure, weapon, weaponObjectBuilder, weaponEntityId, MyEventContext.Current.Sender);
			return;
		}
		if (weaponObjectBuilder != null && weaponObjectBuilder.EntityId == 0L)
		{
			weaponObjectBuilder = (MyObjectBuilder_EntityBase)weaponObjectBuilder.Clone();
			weaponObjectBuilder.EntityId = ((weaponEntityId == 0L) ? MyEntityIdentifier.AllocateId() : weaponEntityId);
		}
		OnSwitchToWeaponSuccess(weapon, weaponObjectBuilder, weaponEntityId);
		MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.OnSwitchToWeaponSuccess, weapon, weaponObjectBuilder, weaponEntityId);
	}

	[Event(null, 2831)]
	[Reliable]
	[Client]
	private void OnSwitchToWeaponFailure(SerializableDefinitionId? weapon, [Serialize(MyObjectFlags.DefaultZero | MyObjectFlags.Dynamic, DynamicSerializerType = typeof(MyObjectBuilderDynamicSerializer))] MyObjectBuilder_EntityBase weaponObjectBuilder, long weaponEntityId)
	{
		if (!Sync.IsServer)
		{
			m_switchWeaponCounter--;
		}
	}

	[Event(null, 2840)]
	[Reliable]
	[Broadcast]
	private void OnSwitchToWeaponSuccess(SerializableDefinitionId? weapon, [Serialize(MyObjectFlags.DefaultZero | MyObjectFlags.Dynamic, DynamicSerializerType = typeof(MyObjectBuilderDynamicSerializer))] MyObjectBuilder_EntityBase weaponObjectBuilder, long weaponEntityId)
	{
		if (!Sync.IsServer && m_switchWeaponCounter > 0)
		{
			m_switchWeaponCounter--;
		}
		SwitchToWeaponSuccess(weapon, weaponObjectBuilder, weaponEntityId);
	}

	[Event(null, 2856)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void OnSwitchAmmoMagazineRequest()
	{
		if (((IMyControllableEntity)this).CanSwitchAmmoMagazine())
		{
			SwitchAmmoMagazineSuccess();
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.OnSwitchAmmoMagazineSuccess);
		}
	}

	[Event(null, 2868)]
	[Reliable]
	[Broadcast]
	private void OnSwitchAmmoMagazineSuccess()
	{
		SwitchAmmoMagazineSuccess();
	}

	public void BeginShootSync(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		StartShooting(action);
		MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.ShootBeginCallback, action);
		if (MyFakes.SIMULATE_QUICK_TRIGGER)
		{
			EndShootInternal(action);
		}
	}

	[Event(null, 2884)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[BroadcastExcept]
	private void ShootBeginCallback(MyShootActionEnum action)
	{
		if (!Sync.IsServer || !MyEventContext.Current.IsLocallyInvoked)
		{
			StartShooting(action);
		}
	}

	private void StartShooting(MyShootActionEnum action)
	{
		m_isShooting[(uint)action] = true;
		OnBeginShoot(action);
	}

	private void StopShooting(MyShootActionEnum action)
	{
		m_isShooting[(uint)action] = false;
		OnEndShoot(action);
	}

	public void EndShootSync(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		if (!MyFakes.SIMULATE_QUICK_TRIGGER)
		{
			EndShootInternal(action);
		}
	}

	private void EndShootInternal(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.ShootEndCallback, action);
		StopShooting(action);
	}

	[Event(null, 2921)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[BroadcastExcept]
	private void ShootEndCallback(MyShootActionEnum action)
	{
		if (!Sync.IsServer || !MyEventContext.Current.IsLocallyInvoked)
		{
			StopShooting(action);
		}
	}

	private void Toolbar_ItemChanged(MyToolbar self, MyToolbar.IndexArgs index, bool isGamepad)
	{
		if (m_syncing || index.Batched)
		{
			return;
		}
		MyToolbarItem myToolbarItem = (isGamepad ? self.GetItemAtLinearIndexGamepad(index.ItemIndex) : self.GetItemAtIndex(index.ItemIndex));
		if (myToolbarItem != null)
		{
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.SendToolbarItemChanged, myToolbarItem.GetObjectBuilder(), index.ItemIndex, isGamepad, GetToolbarIndex(self));
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyShipController x) => x.SendToolbarItemRemoved, index.ItemIndex, isGamepad, GetToolbarIndex(self));
		}
	}

	private MyToolbar GetToolbarByIndex(int toolbarIndex)
	{
		return toolbarIndex switch
		{
			0 => Toolbar, 
			1 => m_buildToolbar, 
			2 => OnLockedToolbar, 
			_ => null, 
		};
	}

	private int GetToolbarIndex(MyToolbar toolbar)
	{
		if (toolbar == Toolbar)
		{
			return 0;
		}
		if (toolbar == m_buildToolbar)
		{
			return 1;
		}
		if (toolbar == OnLockedToolbar)
		{
			return 2;
		}
		return 0;
	}

	[Event(null, 2984)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void SendToolbarItemRemoved(int index, bool isGamepad, int toolbarIndex)
	{
		MyToolbar toolbarByIndex = GetToolbarByIndex(toolbarIndex);
		m_syncing = true;
		toolbarByIndex.SetItemAtIndex(index, null, isGamepad);
		m_syncing = false;
	}

	[Event(null, 2993)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void SendToolbarItemChanged([DynamicObjectBuilder(false)] MyObjectBuilder_ToolbarItem sentItem, int index, bool isGamepad, int toolbarIndex)
	{
		MyToolbar toolbarByIndex = GetToolbarByIndex(toolbarIndex);
		m_syncing = true;
		MyToolbarItem item = null;
		if (sentItem != null)
		{
			item = MyToolbarItemFactory.CreateToolbarItem(sentItem);
		}
		toolbarByIndex.SetItemAtIndex(index, item, isGamepad);
		m_syncing = false;
	}

	public MyGridClientState GetNetState()
	{
		return new MyGridClientState
		{
			Move = MoveIndicator,
			Rotation = RotationIndicator,
			Roll = RollIndicator
		};
	}

	public void SetNetState(MyGridClientState netState)
	{
		MoveAndRotate(netState.Move, netState.Rotation, netState.Roll);
	}

	public void RemoveControlSystem(MyGroupControlSystem controlSystem)
	{
		m_controlSystems.Remove(controlSystem);
	}

	public void AddControlSystem(MyGroupControlSystem controlSystem)
	{
		m_controlSystems.Add(controlSystem);
	}

	public MyWelder.ProjectionRaycastData FindProjectedBlock()
	{
		if (m_raycaster != null)
		{
			return MyWelder.FindProjectedBlock(m_raycaster, 2f);
		}
		return new MyWelder.ProjectionRaycastData
		{
			raycastResult = BuildCheckResult.NotFound
		};
	}

	private MyAmmoDefinition GetSelectedAmmoDefinitionFromCubeBlock()
	{
		if (Toolbar?.SelectedItem != null && GridSelectionSystem?.WeaponSystem != null && Toolbar?.SelectedItem is MyToolbarItemWeapon myToolbarItemWeapon && GridSelectionSystem.WeaponSystem.HasGunsOfId(myToolbarItemWeapon.Definition.Id) && GridSelectionSystem.WeaponSystem.GetGun(myToolbarItemWeapon.Definition.Id)?.GunBase is MyGunBase { CurrentAmmoMagazineDefinition: not null } myGunBase)
		{
			return MyDefinitionManager.Static.GetAmmoDefinition(myGunBase.CurrentAmmoMagazineDefinition.AmmoDefinitionId);
		}
		return null;
	}

	private void OnTargetLockingEnabledChanged(SyncBase obj)
	{
		if (!m_isTargetLockingEnabled)
		{
			SetLockedTarget((VRage.Game.ModAPI.IMyCubeGrid)null);
		}
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.DrawHud(IMyCameraController camera, long playerId)
	{
		if (camera != null)
		{
			DrawHud(camera, playerId);
		}
	}

	public Vector3D GetNaturalGravity()
	{
		return MyGravityProviderSystem.CalculateNaturalGravityInPoint(WorldMatrix.Translation);
	}

	public Vector3D GetArtificialGravity()
	{
		return MyGravityProviderSystem.CalculateArtificialGravityInPoint(WorldMatrix.Translation);
	}

	public Vector3D GetTotalGravity()
	{
		return MyGravityProviderSystem.CalculateTotalGravityInPoint(WorldMatrix.Translation);
	}

	double Sandbox.ModAPI.Ingame.IMyShipController.GetShipSpeed()
	{
		MyPhysicsComponentBase myPhysicsComponentBase = ((Parent != null) ? Parent.Physics : null);
		return ((myPhysicsComponentBase == null) ? Vector3D.Zero : new Vector3D(myPhysicsComponentBase.LinearVelocity)).Length();
	}

	MyShipVelocities Sandbox.ModAPI.Ingame.IMyShipController.GetShipVelocities()
	{
		MyPhysicsComponentBase myPhysicsComponentBase = ((Parent != null) ? Parent.Physics : null);
		Vector3D linearVelocity = ((myPhysicsComponentBase == null) ? Vector3D.Zero : new Vector3D(myPhysicsComponentBase.LinearVelocity));
		Vector3D angularVelocity = ((myPhysicsComponentBase == null) ? Vector3D.Zero : new Vector3D(myPhysicsComponentBase.AngularVelocity));
		return new MyShipVelocities(linearVelocity, angularVelocity);
	}

	public MyShipMass CalculateShipMass()
	{
		float currentMass = CubeGrid.GetCurrentMass(out var baseMass, out var physicalMass);
		return new MyShipMass(baseMass, currentMass, physicalMass);
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.TryGetPlanetElevation(MyPlanetElevation detail, out double elevation)
	{
		if (!MyGravityProviderSystem.IsPositionInNaturalGravity(PositionComp.GetPosition()))
		{
			elevation = double.PositiveInfinity;
			return false;
		}
		BoundingBoxD box = PositionComp.WorldAABB;
		MyPlanet closestPlanet = MyGamePruningStructure.GetClosestPlanet(ref box);
		if (closestPlanet == null)
		{
			elevation = double.PositiveInfinity;
			return false;
		}
		switch (detail)
		{
		case MyPlanetElevation.Sealevel:
			elevation = (box.Center - closestPlanet.PositionComp.GetPosition()).Length() - (double)closestPlanet.AverageRadius;
			return true;
		case MyPlanetElevation.Surface:
		{
			Vector3D globalPos = CubeGrid.Physics.CenterOfMassWorld;
			Vector3D closestSurfacePointGlobal = closestPlanet.GetClosestSurfacePointGlobal(ref globalPos);
			elevation = Vector3D.Distance(closestSurfacePointGlobal, globalPos);
			return true;
		}
		default:
			throw new ArgumentOutOfRangeException("detail", detail, null);
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyShipController.TryGetPlanetPosition(out Vector3D position)
	{
		if (!MyGravityProviderSystem.IsPositionInNaturalGravity(PositionComp.GetPosition()))
		{
			position = Vector3D.Zero;
			return false;
		}
		BoundingBoxD box = PositionComp.WorldAABB;
		MyPlanet closestPlanet = MyGamePruningStructure.GetClosestPlanet(ref box);
		if (closestPlanet == null)
		{
			position = Vector3D.Zero;
			return false;
		}
		position = closestPlanet.PositionComp.GetPosition();
		return true;
	}
}
