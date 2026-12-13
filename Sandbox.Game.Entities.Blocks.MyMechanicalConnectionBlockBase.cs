using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Havok;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Physics;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GUI;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Audio;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders.Private;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.Entities.Blocks;

[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyMechanicalConnectionBlock),
	typeof(Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock)
})]
public abstract class MyMechanicalConnectionBlockBase : MyFunctionalBlock, Sandbox.ModAPI.IMyMechanicalConnectionBlock, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock
{
	[Serializable]
	protected struct State
	{
		protected class Sandbox_Game_Entities_Blocks_MyMechanicalConnectionBlockBase<>State<>TopBlockId<>Accessor : IMemberAccessor<State, long?>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref State owner, in long? value)
			{
				owner.TopBlockId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref State owner, out long? value)
			{
				value = owner.TopBlockId;
			}
		}

		public long? TopBlockId;
	}

	public enum MyTopBlockSize
	{
		Normal,
		Medium,
		Small
	}

	protected sealed class FindAndAttachTopServer<> : ICallSite<MyMechanicalConnectionBlockBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyMechanicalConnectionBlockBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.FindAndAttachTopServer();
		}
	}

	protected sealed class DoRecreateTop<>System_Int64#Sandbox_Game_Entities_Blocks_MyMechanicalConnectionBlockBase<>MyTopBlockSize#System_Boolean : ICallSite<MyMechanicalConnectionBlockBase, long, MyTopBlockSize, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyMechanicalConnectionBlockBase @this, in long builderId, in MyTopBlockSize topSize, in bool instantBuild, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DoRecreateTop(builderId, topSize, instantBuild);
		}
	}

	protected sealed class NotifyTopPartFailed<>Sandbox_Game_World_MySession<>LimitResult : ICallSite<MyMechanicalConnectionBlockBase, MySession.LimitResult, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyMechanicalConnectionBlockBase @this, in MySession.LimitResult result, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.NotifyTopPartFailed(result);
		}
	}

	protected sealed class DetachRequest<> : ICallSite<MyMechanicalConnectionBlockBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyMechanicalConnectionBlockBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DetachRequest();
		}
	}

	protected class m_connectionState<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType connectionState;
			ISyncType result = (connectionState = new Sync<State, SyncDirection.FromServer>(P_1, P_2));
			((MyMechanicalConnectionBlockBase)P_0).m_connectionState = (Sync<State, SyncDirection.FromServer>)connectionState;
			return result;
		}
	}

	protected class m_shareInertiaTensor<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType shareInertiaTensor;
			ISyncType result = (shareInertiaTensor = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyMechanicalConnectionBlockBase)P_0).m_shareInertiaTensor = (Sync<bool, SyncDirection.BothWays>)shareInertiaTensor;
			return result;
		}
	}

	protected class m_safetyDetach<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType safetyDetach;
			ISyncType result = (safetyDetach = new Sync<float, SyncDirection.BothWays>(P_1, P_2));
			((MyMechanicalConnectionBlockBase)P_0).m_safetyDetach = (Sync<float, SyncDirection.BothWays>)safetyDetach;
			return result;
		}
	}

	protected readonly Sync<State, SyncDirection.FromServer> m_connectionState;

	private bool m_stateChangeInProgress;

	private bool m_detachCalledFromTerminal;

	private bool m_attachCalledFromTerminal;

	private Sync<bool, SyncDirection.BothWays> m_shareInertiaTensor;

	private MyAttachableTopBlockBase m_topBlock;

	private bool m_isAttached;

	private readonly Sync<float, SyncDirection.BothWays> m_safetyDetach;

	protected static List<HkBodyCollision> m_penetrations = new List<HkBodyCollision>();

	protected static HashSet<MySlimBlock> m_tmpSet = new HashSet<MySlimBlock>();

	private HkConstraint m_constraint;

	private bool m_needReattach;

	private bool m_updateAttach;

	private int m_lastAttachmentChangeRequestFrame;

	private bool ShareInertiaTensor
	{
		get
		{
			return m_shareInertiaTensor;
		}
		set
		{
			if (MySession.Static.Settings.EnableShareInertiaTensor)
			{
				m_shareInertiaTensor.Value = value;
			}
		}
	}

	public MyCubeGrid TopGrid
	{
		get
		{
			if (TopBlock == null)
			{
				return null;
			}
			return TopBlock.CubeGrid;
		}
	}

	public MyAttachableTopBlockBase TopBlock => m_topBlock;

	protected bool IsAttached
	{
		get
		{
			return m_isAttached;
		}
		private set
		{
			if (m_isAttached != value)
			{
				m_isAttached = value;
				OnAttachedChanged.InvokeIfNotNull(this);
			}
		}
	}

	public float SafetyDetach
	{
		get
		{
			return m_safetyDetach.Value;
		}
		set
		{
			m_safetyDetach.Value = value;
		}
	}

	protected HkConstraint Constraint
	{
		get
		{
			return m_constraint;
		}
		set
		{
			m_constraint = value;
			if (m_constraint == null)
			{
				if (!(this is Sandbox.ModAPI.IMyPistonBase))
				{
					NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
				}
				if (this is Sandbox.ModAPI.IMyMotorSuspension)
				{
					NeedsUpdate &= ~MyEntityUpdateEnum.EACH_100TH_FRAME;
				}
			}
			else if (Sync.IsServer)
			{
				if (this is Sandbox.ModAPI.IMyMotorSuspension)
				{
					NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
				}
				else
				{
					NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
				}
			}
			else
			{
				NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
			}
		}
	}

	public bool NeedReattach
	{
		get
		{
			return m_needReattach;
		}
		private set
		{
			if (m_needReattach != value)
			{
				m_needReattach = value;
				if (SlimBlock != null && CubeGrid != null)
				{
					CubeGrid.MechanicalConnectionBlockAttachUpdateStatusChanged(this);
				}
			}
		}
	}

	public bool UpdateAttach
	{
		get
		{
			return m_updateAttach;
		}
		private set
		{
			if (m_updateAttach != value)
			{
				m_updateAttach = value;
				if (SlimBlock != null && CubeGrid != null)
				{
					CubeGrid.MechanicalConnectionBlockAttachUpdateStatusChanged(this);
				}
			}
		}
	}

	public bool IsWaitingOnAttachUpdate
	{
		get
		{
			if (!NeedReattach)
			{
				return UpdateAttach;
			}
			return true;
		}
	}

	private new MyMechanicalConnectionBlockBaseDefinition BlockDefinition => (MyMechanicalConnectionBlockBaseDefinition)base.BlockDefinition;

	protected virtual string TopGridDisplayName => MyTexts.GetString(MySpaceTexts.CustomShipName_Subgrid);

	protected HkConstraint SafeConstraint
	{
		get
		{
			RefreshConstraint();
			return Constraint;
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.IsAttached => IsAttached;

	bool Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.PendingAttachment
	{
		get
		{
			if (m_connectionState.Value.TopBlockId.HasValue)
			{
				return m_connectionState.Value.TopBlockId.Value == 0;
			}
			return false;
		}
	}

	VRage.Game.ModAPI.IMyCubeGrid Sandbox.ModAPI.IMyMechanicalConnectionBlock.TopGrid => TopGrid;

	Sandbox.ModAPI.IMyAttachableTopBlock Sandbox.ModAPI.IMyMechanicalConnectionBlock.Top => TopBlock;

	VRage.Game.ModAPI.Ingame.IMyCubeGrid Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.TopGrid => TopGrid;

	Sandbox.ModAPI.Ingame.IMyAttachableTopBlock Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.Top => TopBlock;

	protected event Action<MyMechanicalConnectionBlockBase> AttachedEntityChanged;

	public event Action<Sandbox.ModAPI.IMyMechanicalConnectionBlock> OnAttachedChanged;

	public event Action<Sandbox.ModAPI.IMyMechanicalConnectionBlock> OnAttachmentUpdate;

	public MyMechanicalConnectionBlockBase()
	{
		m_connectionState.ValueChanged += (SyncBase o) =>
		{
			OnAttachTargetChanged();
		};
		m_connectionState.Validate = ValidateTopBlockId;
		UpdateAttach = true;
	}

	protected override void CreateTerminalControls()
	{
		if (MyTerminalControlFactory.AreControlsCreated<MyMechanicalConnectionBlockBase>())
		{
			return;
		}
		base.CreateTerminalControls();
		MyTerminalControlSlider<MyMechanicalConnectionBlockBase> myTerminalControlSlider = new MyTerminalControlSlider<MyMechanicalConnectionBlockBase>("SafetyDetach", MySpaceTexts.BlockPropertyTitle_SafetyDetach, MySpaceTexts.BlockPropertyTooltip_SafetyDetach);
		myTerminalControlSlider.Getter = (MyMechanicalConnectionBlockBase x) => x.SafetyDetach;
		myTerminalControlSlider.Setter = (MyMechanicalConnectionBlockBase x, float v) =>
		{
			x.SafetyDetach = (float.IsNaN(v) ? x.BlockDefinition.SafetyDetachMin : MathHelper.Clamp(v, x.BlockDefinition.SafetyDetachMin, x.BlockDefinition.SafetyDetachMax));
		};
		myTerminalControlSlider.DefaultValueGetter = (MyMechanicalConnectionBlockBase x) => 5f;
		myTerminalControlSlider.SetLimits((MyMechanicalConnectionBlockBase x) => x.BlockDefinition.SafetyDetachMin, (MyMechanicalConnectionBlockBase x) => x.BlockDefinition.SafetyDetachMax);
		myTerminalControlSlider.Writer = (MyMechanicalConnectionBlockBase x, StringBuilder result) =>
		{
			MyValueFormatter.AppendDistanceInBestUnit(x.SafetyDetach, result);
		};
		myTerminalControlSlider.Enabled = (MyMechanicalConnectionBlockBase b) => b.IsAttached;
		myTerminalControlSlider.EnableActions();
		MyTerminalControlFactory.AddControl(myTerminalControlSlider);
		if (MySandboxGame.Config.ExperimentalMode)
		{
			MyTerminalControlCheckbox<MyMechanicalConnectionBlockBase> sharedInertiaTensor = new MyTerminalControlCheckbox<MyMechanicalConnectionBlockBase>("ShareInertiaTensor", MySpaceTexts.BlockPropertyTitle_ShareTensor, MySpaceTexts.BlockPropertyTooltip_ShareTensor);
			sharedInertiaTensor.Enabled = (MyMechanicalConnectionBlockBase x) => MySession.Static.Settings.EnableShareInertiaTensor && x.AllowShareInertiaTensor();
			sharedInertiaTensor.Visible = (MyMechanicalConnectionBlockBase x) => MySession.Static.Settings.EnableShareInertiaTensor && x.AllowShareInertiaTensor();
			sharedInertiaTensor.Getter = (MyMechanicalConnectionBlockBase x) => SetTensorUIColor(x, x.ShareInertiaTensor, sharedInertiaTensor);
			sharedInertiaTensor.Setter = (MyMechanicalConnectionBlockBase x, bool v) =>
			{
				x.ShareInertiaTensor = SetTensorUIColor(x, v, sharedInertiaTensor);
			};
			sharedInertiaTensor.EnableAction();
			MyTerminalControlFactory.AddControl(sharedInertiaTensor);
		}
	}

	protected virtual bool AllowShareInertiaTensor()
	{
		return true;
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		UpdateAttach = true;
	}

	private static bool SetTensorUIColor(MyMechanicalConnectionBlockBase block, bool isUnsafeValue, MyTerminalControlCheckbox<MyMechanicalConnectionBlockBase> control)
	{
		if (!Sync.IsDedicated)
		{
			Vector4 colorMask = control.GetGuiControl().ColorMask;
			if (isUnsafeValue)
			{
				colorMask = Color.Red;
			}
			control.GetGuiControl().Elements[0].ColorMask = colorMask;
		}
		return isUnsafeValue;
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		base.Init(objectBuilder, cubeGrid);
		MyObjectBuilder_MechanicalConnectionBlock myObjectBuilder_MechanicalConnectionBlock = objectBuilder as MyObjectBuilder_MechanicalConnectionBlock;
		if (myObjectBuilder_MechanicalConnectionBlock.TopBlockId.HasValue && myObjectBuilder_MechanicalConnectionBlock.TopBlockId.Value != 0L)
		{
			m_connectionState.SetLocalValue(new State
			{
				TopBlockId = myObjectBuilder_MechanicalConnectionBlock.TopBlockId
			});
		}
		if (!MySession.Static.Settings.EnableShareInertiaTensor || !AllowShareInertiaTensor())
		{
			myObjectBuilder_MechanicalConnectionBlock.ShareInertiaTensor = false;
		}
		m_shareInertiaTensor.SetLocalValue(myObjectBuilder_MechanicalConnectionBlock.ShareInertiaTensor);
		m_shareInertiaTensor.ValueChanged += ShareInertiaTensor_ValueChanged;
		m_safetyDetach.ValidateRange(BlockDefinition.SafetyDetachMin, BlockDefinition.SafetyDetachMax);
		float value = BlockDefinition.SafetyDetach;
		if (myObjectBuilder_MechanicalConnectionBlock.SafetyDetach.HasValue)
		{
			value = ((!float.IsNaN(myObjectBuilder_MechanicalConnectionBlock.SafetyDetach.Value)) ? myObjectBuilder_MechanicalConnectionBlock.SafetyDetach.Value : BlockDefinition.SafetyDetachMin);
		}
		m_safetyDetach.SetLocalValue(MathHelper.Clamp(value, BlockDefinition.SafetyDetachMin, BlockDefinition.SafetyDetachMax + 0.1f));
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		if (Sync.IsServer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
		}
	}

	private void ShareInertiaTensor_ValueChanged(SyncBase obj)
	{
		UpdateSharedTensorState();
		OnUnsafeSettingsChanged();
	}

	public override void OnCubeGridChanged(MyCubeGrid oldGrid)
	{
		base.OnCubeGridChanged(oldGrid);
		oldGrid?.BlocksWaitingOnAttachUpdate.Remove(this);
		if (CubeGrid != null)
		{
			CubeGrid.MechanicalConnectionBlockAttachUpdateStatusChanged(this);
		}
	}

	private void UpdateSharedTensorState()
	{
		if (ShareInertiaTensor)
		{
			if (TopGrid != null)
			{
				MySharedTensorsGroups.Link(CubeGrid, TopGrid, this);
			}
		}
		else
		{
			MySharedTensorsGroups.BreakLinkIfExists(CubeGrid, TopGrid, this);
		}
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_MechanicalConnectionBlock obj = base.GetObjectBuilderCubeBlock(copy) as MyObjectBuilder_MechanicalConnectionBlock;
		obj.TopBlockId = m_connectionState.Value.TopBlockId;
		obj.SafetyDetach = SafetyDetach;
		obj.ShareInertiaTensor = ShareInertiaTensor && AllowShareInertiaTensor();
		return obj;
	}

	public override void UpdateOnceBeforeFrame()
	{
		base.UpdateOnceBeforeFrame();
		if (UpdateAttach)
		{
			UpdateAttachState();
		}
		if (NeedReattach)
		{
			Reattach(TopGrid);
		}
		OnUnsafeSettingsChanged();
		bool flag = CubeGrid != null && CubeGrid.IsPreview;
		if ((UpdateAttach || NeedReattach) && !flag)
		{
			NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		}
		if (flag)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		}
	}

	public override void UpdateBeforeSimulation()
	{
		base.UpdateBeforeSimulation();
		CheckSafetyDetach();
	}

	private bool ValidateTopBlockId(State newState)
	{
		if (!newState.TopBlockId.HasValue)
		{
			return true;
		}
		if (newState.TopBlockId == 0)
		{
			return !m_connectionState.Value.TopBlockId.HasValue;
		}
		return false;
	}

	private void OnAttachTargetChanged()
	{
		UpdateAttach = true;
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	protected void CheckSafetyDetach()
	{
		if (Constraint == null)
		{
			if (!(this is Sandbox.ModAPI.IMyPistonBase))
			{
				NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
			}
		}
		else if (Sync.IsServer)
		{
			float safetyDetach = SafetyDetach;
			if (GetConstraintDisplacementSq() > safetyDetach * safetyDetach)
			{
				Detach();
			}
		}
	}

	protected virtual float GetConstraintDisplacementSq()
	{
		Constraint.GetPivotsInWorld(out var pivotA, out var pivotB);
		return (pivotA - pivotB).LengthSquared();
	}

	private void cubeGrid_OnPhysicsChanged(MyEntity obj)
	{
		if (MyEntities.IsClosingAll)
		{
			return;
		}
		cubeGrid_OnPhysicsChanged();
		if (TopGrid == null || CubeGrid == null)
		{
			return;
		}
		if (MyCubeGridGroups.Static.Logical.GetGroup(TopBlock.CubeGrid) != MyCubeGridGroups.Static.Logical.GetGroup(CubeGrid))
		{
			NeedReattach = true;
			NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		}
		else
		{
			if (TopGrid.Physics == null || CubeGrid.Physics == null)
			{
				return;
			}
			if (Constraint != null)
			{
				if ((!(Constraint.RigidBodyA == CubeGrid.Physics.RigidBody) || !(Constraint.RigidBodyB == TopGrid.Physics.RigidBody)) && (!(Constraint.RigidBodyA == TopGrid.Physics.RigidBody) || !(Constraint.RigidBodyB == CubeGrid.Physics.RigidBody)))
				{
					NeedReattach = true;
					NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
				}
			}
			else
			{
				NeedReattach = TopGrid.Physics.RigidBody != CubeGrid.Physics.RigidBody;
				if (NeedReattach)
				{
					NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
				}
			}
		}
	}

	protected virtual void cubeGrid_OnPhysicsChanged()
	{
	}

	protected virtual void CubeGrid_TopGridHkSystemIdChanged(int newId)
	{
	}

	private void TopBlock_OnClosing(MyEntity obj)
	{
		Detach();
	}

	public override void OnUnregisteredFromGridSystems()
	{
		base.OnUnregisteredFromGridSystems();
		if (Sync.IsServer && IsAttached)
		{
			NeedReattach = false;
			State value = m_connectionState.Value;
			Detach();
			m_connectionState.Value = value;
		}
	}

	public override void OnRegisteredToGridSystems()
	{
		base.OnRegisteredToGridSystems();
		UpdateAttach = true;
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	public void RequestUpdateAttach()
	{
		UpdateAttach = true;
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	private void RaiseAttachedEntityChanged()
	{
		AttachedEntityChanged.InvokeIfNotNull(this);
	}

	public virtual void OnTopBlockCubeGridChanged(MyCubeGrid oldGrid)
	{
		MyAttachableTopBlockBase topBlock = TopBlock;
		Detach(oldGrid, updateGroups: true);
		m_connectionState.SetLocalValue(new State
		{
			TopBlockId = topBlock.EntityId
		});
		topBlock.CubeGrid.HasMechanicalTopPenindingReattach = true;
		MarkForReattach();
	}

	protected virtual void Detach(MyCubeGrid topGrid, bool updateGroups)
	{
		if (m_stateChangeInProgress)
		{
			return;
		}
		m_stateChangeInProgress = true;
		if (CubeGrid.Physics != null)
		{
			CubeGrid.Physics.AddDirtyBlock(SlimBlock);
		}
		if (updateGroups && !MyEntities.IsClosingAll)
		{
			NeedReattach = false;
			BreakLinks(topGrid, TopBlock);
			if (Sync.IsServer)
			{
				m_connectionState.Value = new State
				{
					TopBlockId = null
				};
			}
		}
		DisposeConstraint(topGrid);
		if (TopBlock != null)
		{
			TopBlock.Detach(isWelding: false);
		}
		m_topBlock = null;
		IsAttached = false;
		if (!MyEntities.IsClosingAll)
		{
			SetDetailedInfoDirty();
		}
		if (updateGroups && !MyEntities.IsClosingAll)
		{
			RaiseAttachedEntityChanged();
		}
		m_stateChangeInProgress = false;
		if (m_detachCalledFromTerminal && MyGuiScreenTerminal.IsOpen)
		{
			MyGuiScreenTerminal.SelectedEntity = this;
			MyGuiScreenTerminal.InteractedControlCustomId = MyMotorStator.ATTACH_NAME;
		}
		m_detachCalledFromTerminal = false;
	}

	protected virtual void Detach(bool updateGroups = true)
	{
		Detach(TopGrid, updateGroups);
	}

	protected virtual void DisposeConstraint(MyCubeGrid topGrid)
	{
		MySharedTensorsGroups.BreakLinkIfExists(CubeGrid, topGrid, this);
	}

	protected virtual bool CreateConstraint(MyAttachableTopBlockBase top)
	{
		if (CanAttach(top) && CubeGrid.Physics.RigidBody != top.CubeGrid.Physics.RigidBody)
		{
			UpdateSharedTensorState();
			return true;
		}
		return false;
	}

	protected virtual bool Attach(MyAttachableTopBlockBase topBlock, bool updateGroup = true)
	{
		if (m_stateChangeInProgress)
		{
			return false;
		}
		m_stateChangeInProgress = true;
		if (topBlock.CubeGrid.Physics == null)
		{
			m_stateChangeInProgress = false;
			return false;
		}
		if (CubeGrid.Physics == null || !CubeGrid.Physics.Enabled)
		{
			m_stateChangeInProgress = false;
			return false;
		}
		m_topBlock = topBlock;
		TopBlock.Attach(this);
		if (updateGroup)
		{
			CubeGrid.OnPhysicsChanged += cubeGrid_OnPhysicsChanged;
			TopGrid.OnPhysicsChanged += cubeGrid_OnPhysicsChanged;
			TopBlock.OnClosing += TopBlock_OnClosing;
			TopGrid.OnHavokSystemIDChanged += CubeGrid_TopGridHkSystemIdChanged;
			if (CubeGrid != topBlock.CubeGrid)
			{
				OnConstraintAdded(GridLinkTypeEnum.Physical, TopGrid);
				OnConstraintAdded(GridLinkTypeEnum.Logical, TopGrid);
				OnConstraintAdded(GridLinkTypeEnum.Mechanical, TopGrid);
				OnConstraintAdded(GridLinkTypeEnum.Electrical, TopGrid);
				MyGridPhysicalHierarchy.Static.CreateLink(EntityId, CubeGrid, TopGrid);
			}
			RaiseAttachedEntityChanged();
		}
		if (Sync.IsServer)
		{
			m_connectionState.Value = new State
			{
				TopBlockId = TopBlock.EntityId
			};
		}
		IsAttached = true;
		m_stateChangeInProgress = false;
		if (m_attachCalledFromTerminal && MyGuiScreenTerminal.IsOpen)
		{
			MyGuiScreenTerminal.SelectedEntity = this;
			MyGuiScreenTerminal.InteractedControlCustomId = MyMotorStator.DETACH_NAME;
		}
		m_attachCalledFromTerminal = false;
		return true;
	}

	[Event(null, 719)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	protected void FindAndAttachTopServer()
	{
		MyAttachableTopBlockBase myAttachableTopBlockBase = FindMatchingTop();
		if (myAttachableTopBlockBase != null && !CheckIfAlreadyRequestedAttachmentChange())
		{
			TryAttach(myAttachableTopBlockBase);
		}
	}

	private void UpdateAttachState()
	{
		UpdateAttach = false;
		NeedReattach = false;
		if (!m_connectionState.Value.TopBlockId.HasValue)
		{
			if (IsAttached)
			{
				Detach();
			}
		}
		else if (m_connectionState.Value.TopBlockId == 0)
		{
			if (IsAttached)
			{
				Detach();
			}
			if (Sync.IsServer)
			{
				FindAndAttachTopServer();
			}
		}
		else if (TopBlock == null || TopBlock.EntityId != m_connectionState.Value.TopBlockId)
		{
			long value = m_connectionState.Value.TopBlockId.Value;
			if (TopBlock != null)
			{
				Detach();
			}
			if (!MyEntities.TryGetEntityById(value, out MyAttachableTopBlockBase entity, false) || !TryAttach(entity))
			{
				if (Sync.IsServer && (entity == null || entity.MarkedForClose))
				{
					m_connectionState.Value = new State
					{
						TopBlockId = null
					};
				}
				else
				{
					UpdateAttach = true;
					NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
				}
			}
		}
		RefreshConstraint();
		CubeGrid.BlocksWaitingOnAttachUpdate.Remove(this);
		if (TopBlock != null)
		{
			TopBlock.CubeGrid.HasMechanicalTopPenindingReattach = false;
		}
		OnAttachmentUpdate.InvokeIfNotNull(this);
	}

	private bool TryAttach(MyAttachableTopBlockBase top, bool updateGroup = true)
	{
		if (CanAttach(top))
		{
			return Attach(top, updateGroup);
		}
		return false;
	}

	private bool CanAttach(MyAttachableTopBlockBase top)
	{
		if (MarkedForClose || CubeGrid.MarkedForClose)
		{
			return false;
		}
		if (top.MarkedForClose || top.CubeGrid.MarkedForClose)
		{
			return false;
		}
		if (CubeGrid.Physics == null || CubeGrid.Physics.RigidBody == null || !CubeGrid.Physics.RigidBody.InWorld)
		{
			return false;
		}
		if (top.CubeGrid.Physics == null || top.CubeGrid.Physics.RigidBody == null || !top.CubeGrid.Physics.RigidBody.InWorld)
		{
			return false;
		}
		if (top.CubeGrid.Physics.HavokWorld != CubeGrid.Physics.HavokWorld)
		{
			return false;
		}
		return true;
	}

	private bool CanPlaceTop()
	{
		ComputeTopQueryBox(out var pos, out var halfExtents, out var orientation);
		using (MyUtils.ReuseCollection(ref m_penetrations))
		{
			MyPhysics.GetPenetrationsBox(ref halfExtents, ref pos, ref orientation, m_penetrations, 15);
			foreach (HkBodyCollision penetration in m_penetrations)
			{
				VRage.ModAPI.IMyEntity collisionEntity = penetration.GetCollisionEntity();
				if (collisionEntity != null && collisionEntity != CubeGrid && collisionEntity is MyCubeGrid myCubeGrid)
				{
					Vector3D vector3D = TransformPosition(ref pos);
					Vector3I? vector3I = myCubeGrid.RayCastBlocks(vector3D, vector3D + WorldMatrix.Up);
					if (vector3I.HasValue)
					{
						return myCubeGrid.GetCubeBlock(vector3I.Value) == null;
					}
				}
			}
		}
		return true;
	}

	private MyAttachableTopBlockBase FindMatchingTop()
	{
		ComputeTopQueryBox(out var pos, out var halfExtents, out var orientation);
		using (MyUtils.ReuseCollection(ref m_penetrations))
		{
			MyPhysics.GetPenetrationsBox(ref halfExtents, ref pos, ref orientation, m_penetrations, 15);
			foreach (HkBodyCollision penetration in m_penetrations)
			{
				VRage.ModAPI.IMyEntity collisionEntity = penetration.GetCollisionEntity();
				if (collisionEntity != null && collisionEntity != CubeGrid)
				{
					MyAttachableTopBlockBase myAttachableTopBlockBase = FindTopInGrid(collisionEntity, pos);
					if (myAttachableTopBlockBase != null)
					{
						return myAttachableTopBlockBase;
					}
				}
			}
		}
		return null;
	}

	private MyAttachableTopBlockBase FindTopInGrid(VRage.ModAPI.IMyEntity entity, Vector3D pos)
	{
		if (entity is MyCubeGrid myCubeGrid)
		{
			Vector3D vector3D = TransformPosition(ref pos);
			Vector3I? vector3I = myCubeGrid.RayCastBlocks(vector3D, vector3D + WorldMatrix.Up);
			if (vector3I.HasValue)
			{
				MySlimBlock cubeBlock = myCubeGrid.GetCubeBlock(vector3I.Value);
				if (cubeBlock != null && cubeBlock.FatBlock != null)
				{
					return cubeBlock.FatBlock as MyAttachableTopBlockBase;
				}
			}
		}
		return null;
	}

	protected virtual Vector3D TransformPosition(ref Vector3D position)
	{
		return position;
	}

	public abstract void ComputeTopQueryBox(out Vector3D pos, out Vector3 halfExtents, out Quaternion orientation);

	public override void OnRemovedFromScene(object source)
	{
		base.OnRemovedFromScene(source);
		if (IsAttached)
		{
			NeedReattach = false;
			State value = m_connectionState.Value;
			Detach();
			if (Sync.IsServer)
			{
				m_connectionState.Value = value;
			}
		}
		m_shareInertiaTensor.ValueChanged -= ShareInertiaTensor_ValueChanged;
	}

	public override void OnBuildSuccess(long builtBy, bool instantBuild)
	{
		base.OnBuildSuccess(builtBy, instantBuild);
		if (Sync.IsServer)
		{
			CreateTopPartAndAttach(builtBy, MyTopBlockSize.Normal, instantBuild);
		}
	}

	protected void RecreateTop(long? builderId = null, MyTopBlockSize topSize = MyTopBlockSize.Normal, bool instantBuild = false)
	{
		long num = (builderId.HasValue ? builderId.Value : MySession.Static.LocalPlayerId);
		if (IsAttached || !CanPlaceTop())
		{
			if (num == MySession.Static.LocalPlayerId)
			{
				MyHud.Notifications.Add(MyNotificationSingletons.HeadAlreadyExists);
			}
			return;
		}
		MyCubeSize myCubeSize = CubeGrid.GridSizeEnum;
		MyCubeBlockDefinitionGroup myCubeBlockDefinitionGroup = MyDefinitionManager.Static.TryGetDefinitionGroup((topSize == MyTopBlockSize.Medium && myCubeSize == MyCubeSize.Large) ? BlockDefinition.MediumTopPart : BlockDefinition.TopPart);
		if ((topSize == MyTopBlockSize.Small || topSize == MyTopBlockSize.Medium) && myCubeSize == MyCubeSize.Large)
		{
			myCubeSize = MyCubeSize.Small;
		}
		MyCubeBlockDefinition myCubeBlockDefinition = myCubeBlockDefinitionGroup[myCubeSize];
		bool flag = MySession.Static.CreativeToolsEnabled(MySession.Static.Players.TryGetSteamId(num));
		if (MySession.Static.CheckLimitsAndNotify(num, myCubeBlockDefinition.BlockPairName, flag ? myCubeBlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST, 1))
		{
			MyMultiplayer.RaiseEvent(this, (MyMechanicalConnectionBlockBase x) => x.DoRecreateTop, num, topSize, instantBuild);
		}
	}

	[Event(null, 982)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void DoRecreateTop(long builderId, MyTopBlockSize topSize, bool instantBuild)
	{
		if (TopBlock == null)
		{
			CreateTopPartAndAttach(builderId, topSize, instantBuild);
		}
	}

	private void Reattach(MyCubeGrid topGrid)
	{
		NeedReattach = false;
		if (TopBlock == null)
		{
			MyLog.Default.WriteLine("TopBlock null in MechanicalConnection.Reatach");
			UpdateAttach = true;
			NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
			return;
		}
		bool flag = MyCubeGridGroups.Static.Logical.GetGroup(topGrid) != MyCubeGridGroups.Static.Logical.GetGroup(CubeGrid);
		MyAttachableTopBlockBase topBlock = TopBlock;
		Detach(topGrid, flag);
		if (TryAttach(topBlock, flag))
		{
			if (topBlock.CubeGrid.Physics != null)
			{
				topBlock.CubeGrid.Physics.ForceActivate();
			}
			return;
		}
		if (!flag)
		{
			BreakLinks(topGrid, topBlock);
			RaiseAttachedEntityChanged();
		}
		if (Sync.IsServer)
		{
			m_connectionState.Value = new State
			{
				TopBlockId = 0L
			};
		}
	}

	[Event(null, 1030)]
	[Reliable]
	[Client]
	private void NotifyTopPartFailed(MySession.LimitResult result)
	{
		if (result != MySession.LimitResult.Passed)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudUnable);
			MyHud.Notifications.Add(MySession.GetNotificationForLimitResult(result));
		}
	}

	private void BreakLinks(MyCubeGrid topGrid, MyAttachableTopBlockBase topBlock)
	{
		if (CubeGrid != TopGrid)
		{
			OnConstraintRemoved(GridLinkTypeEnum.Physical, topGrid);
			OnConstraintRemoved(GridLinkTypeEnum.Logical, topGrid);
			OnConstraintRemoved(GridLinkTypeEnum.Mechanical, topGrid);
			OnConstraintRemoved(GridLinkTypeEnum.Electrical, topGrid);
			MyGridPhysicalHierarchy.Static.BreakLink(EntityId, CubeGrid, topGrid);
		}
		if (CubeGrid != null)
		{
			CubeGrid.OnPhysicsChanged -= cubeGrid_OnPhysicsChanged;
		}
		if (topGrid != null)
		{
			topGrid.OnPhysicsChanged -= cubeGrid_OnPhysicsChanged;
			topGrid.OnHavokSystemIDChanged -= CubeGrid_TopGridHkSystemIdChanged;
		}
		if (topBlock != null)
		{
			topBlock.OnClosing -= TopBlock_OnClosing;
		}
	}

	private void CreateTopPartAndAttach(long builtBy, MyTopBlockSize topSize, bool instantBuild)
	{
		CreateTopPart(out var topBlock, builtBy, MyDefinitionManager.Static.TryGetDefinitionGroup((topSize == MyTopBlockSize.Medium && CubeGrid.GridSizeEnum == MyCubeSize.Large) ? BlockDefinition.MediumTopPart : BlockDefinition.TopPart), topSize, instantBuild);
		if (topBlock != null)
		{
			Attach(topBlock);
		}
	}

	protected virtual bool CanPlaceRotor(MyAttachableTopBlockBase rotorBlock, long builtBy)
	{
		return true;
	}

	private void RefreshConstraint()
	{
		bool flag = Constraint == null;
		if (Constraint != null && !Constraint.InWorld)
		{
			DisposeConstraint(TopGrid);
			flag = true;
		}
		if (flag && TopBlock != null && m_connectionState.Value.TopBlockId.HasValue)
		{
			CreateConstraint(TopBlock);
			RaisePropertiesChanged();
		}
	}

	private void CreateTopPart(out MyAttachableTopBlockBase topBlock, long builtBy, MyCubeBlockDefinitionGroup topGroup, MyTopBlockSize topSize, bool instantBuild)
	{
		if (topGroup == null)
		{
			topBlock = null;
			return;
		}
		MyCubeSize myCubeSize = CubeGrid.GridSizeEnum;
		if ((topSize == MyTopBlockSize.Small || topSize == MyTopBlockSize.Medium) && myCubeSize == MyCubeSize.Large)
		{
			myCubeSize = MyCubeSize.Small;
		}
		MatrixD topGridMatrix = GetTopGridMatrix();
		MyCubeBlockDefinition myCubeBlockDefinition = topGroup[myCubeSize];
		ulong num = MySession.Static.Players.TryGetSteamId(builtBy);
		bool flag = MySession.Static.CreativeToolsEnabled(num);
		string failedBlockType = string.Empty;
		MySession.LimitResult limitResult = MySession.Static.IsWithinWorldLimits(out failedBlockType, builtBy, myCubeBlockDefinition.BlockPairName, flag ? myCubeBlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST, 1);
		if (limitResult != MySession.LimitResult.Passed)
		{
			MyMultiplayer.RaiseEvent(this, (MyMechanicalConnectionBlockBase x) => x.NotifyTopPartFailed, limitResult, new EndpointId(num));
			topBlock = null;
			return;
		}
		MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = MyCubeGrid.CreateBlockObjectBuilder(myCubeBlockDefinition, Vector3I.Zero, MyBlockOrientation.Identity, MyEntityIdentifier.AllocateId(), BuiltBy, MySession.Static.CreativeMode | instantBuild);
		if (myCubeBlockDefinition.MechanicalTopInitialPlacementOffset.HasValue)
		{
			topGridMatrix.Translation = Vector3D.Transform(myCubeBlockDefinition.MechanicalTopInitialPlacementOffset.Value, topGridMatrix);
		}
		else if (myCubeBlockDefinition.Center != Vector3.Zero)
		{
			topGridMatrix.Translation = Vector3D.Transform(-myCubeBlockDefinition.Center * MyDefinitionManager.Static.GetCubeSize(myCubeSize), topGridMatrix);
		}
		if (myObjectBuilder_CubeBlock is MyObjectBuilder_AttachableTopBlockBase myObjectBuilder_AttachableTopBlockBase)
		{
			myObjectBuilder_AttachableTopBlockBase.YieldLastComponent = false;
		}
		if (myObjectBuilder_CubeBlock is MyObjectBuilder_Wheel myObjectBuilder_Wheel)
		{
			myObjectBuilder_Wheel.YieldLastComponent = false;
		}
		MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_CubeGrid>();
		myObjectBuilder_CubeGrid.GridSizeEnum = myCubeSize;
		myObjectBuilder_CubeGrid.IsStatic = false;
		myObjectBuilder_CubeGrid.DisplayName = TopGridDisplayName;
		myObjectBuilder_CubeGrid.PositionAndOrientation = new MyPositionAndOrientation(topGridMatrix);
		myObjectBuilder_CubeGrid.CubeBlocks.Add(myObjectBuilder_CubeBlock);
		MyCubeGrid myCubeGrid = MyEntityFactory.CreateEntity<MyCubeGrid>(myObjectBuilder_CubeGrid);
		myCubeGrid.Init(myObjectBuilder_CubeGrid);
		topBlock = (MyAttachableTopBlockBase)myCubeGrid.GetCubeBlock(Vector3I.Zero).FatBlock;
		if (!CanPlaceTop(topBlock, builtBy))
		{
			topBlock = null;
			myCubeGrid.Close();
			return;
		}
		MyEntities.Add(myCubeGrid);
		_ = topBlock.CubeGrid.WorldMatrix * MatrixD.Invert(WorldMatrix);
		if (Sync.IsServer)
		{
			m_connectionState.Value = new State
			{
				TopBlockId = topBlock.EntityId
			};
		}
	}

	protected abstract MatrixD GetTopGridMatrix();

	protected virtual bool CanPlaceTop(MyAttachableTopBlockBase topBlock, long builtBy)
	{
		return true;
	}

	public MyStringId GetAttachState()
	{
		if (!m_connectionState.Value.TopBlockId.HasValue)
		{
			return MySpaceTexts.BlockPropertiesText_MotorDetached;
		}
		if (m_connectionState.Value.TopBlockId.Value == 0L)
		{
			return MySpaceTexts.BlockPropertiesText_MotorAttachingAny;
		}
		if (IsAttached)
		{
			return MySpaceTexts.BlockPropertiesText_MotorAttached;
		}
		return MySpaceTexts.BlockPropertiesText_MotorAttachingSpecific;
	}

	protected void CallDetach()
	{
		if (IsAttached)
		{
			m_detachCalledFromTerminal = true;
			MyMultiplayer.RaiseEvent(this, (MyMechanicalConnectionBlockBase x) => x.DetachRequest);
		}
	}

	protected void CallAttach()
	{
		if (!IsAttached)
		{
			m_attachCalledFromTerminal = true;
			MyMultiplayer.RaiseEvent(this, (MyMechanicalConnectionBlockBase x) => x.FindAndAttachTopServer);
		}
	}

	public virtual Vector3? GetConstraintPosition(MyCubeGrid grid, bool opposite = false)
	{
		return null;
	}

	public void MarkForReattach()
	{
		NeedReattach = true;
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	protected override bool HasUnsafeSettingsCollector()
	{
		if (!ShareInertiaTensor)
		{
			return base.HasUnsafeSettingsCollector();
		}
		return true;
	}

	private bool CheckIfAlreadyRequestedAttachmentChange()
	{
		if (MySession.Static.GameplayFrameCounter != m_lastAttachmentChangeRequestFrame)
		{
			m_lastAttachmentChangeRequestFrame = MySession.Static.GameplayFrameCounter;
			return false;
		}
		return true;
	}

	[Event(null, 1254)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	protected void DetachRequest()
	{
		if (!CheckIfAlreadyRequestedAttachmentChange())
		{
			Detach();
		}
	}

	void Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.Attach()
	{
		if (!m_connectionState.Value.TopBlockId.HasValue && !CheckIfAlreadyRequestedAttachmentChange())
		{
			m_connectionState.Value = new State
			{
				TopBlockId = 0L
			};
		}
	}

	void Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock.Detach()
	{
		if (!CheckIfAlreadyRequestedAttachmentChange())
		{
			m_connectionState.Value = new State
			{
				TopBlockId = null
			};
		}
	}

	void Sandbox.ModAPI.IMyMechanicalConnectionBlock.Attach(Sandbox.ModAPI.IMyAttachableTopBlock top, bool updateGroup)
	{
		if (top != null)
		{
			Attach((MyAttachableTopBlockBase)top, updateGroup);
		}
	}
}
