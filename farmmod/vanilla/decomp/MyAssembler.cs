using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities.Inventory;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.Conveyors;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.Entities.Cube;

[MyCubeBlockType(typeof(MyObjectBuilder_Assembler))]
[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyAssembler),
	typeof(Sandbox.ModAPI.Ingame.IMyAssembler)
})]
public class MyAssembler : MyProductionBlock, Sandbox.ModAPI.IMyAssembler, Sandbox.ModAPI.IMyProductionBlock, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyProductionBlock, Sandbox.ModAPI.Ingame.IMyAssembler, IMyEventProxy, IMyEventOwner
{
	public enum StateEnum
	{
		Ok,
		Disabled,
		NotWorking,
		NotEnoughPower,
		MissingItems,
		InventoryFull
	}

	protected sealed class ModeSwitchCallback<>System_Boolean : ICallSite<MyAssembler, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyAssembler @this, in bool disassembleEnabled, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ModeSwitchCallback(disassembleEnabled);
		}
	}

	protected sealed class ModeSwitchClient<>System_Boolean : ICallSite<MyAssembler, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyAssembler @this, in bool disassembleEnabled, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ModeSwitchClient(disassembleEnabled);
		}
	}

	protected sealed class RepeatEnabledCallback<>System_Boolean#System_Boolean : ICallSite<MyAssembler, bool, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyAssembler @this, in bool disassembleEnabled, in bool repeatEnable, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RepeatEnabledCallback(disassembleEnabled, repeatEnable);
		}
	}

	protected sealed class DisassembleAllCallback<> : ICallSite<MyAssembler, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyAssembler @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DisassembleAllCallback();
		}
	}

	protected class m_currentProgress<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentProgress;
			ISyncType result = (currentProgress = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyAssembler)P_0).m_currentProgress = (Sync<float, SyncDirection.FromServer>)currentProgress;
			return result;
		}
	}

	protected class m_currentItemIndex<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentItemIndex;
			ISyncType result = (currentItemIndex = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyAssembler)P_0).m_currentItemIndex = (Sync<int, SyncDirection.FromServer>)currentItemIndex;
			return result;
		}
	}

	protected class m_currentState<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentState;
			ISyncType result = (currentState = new Sync<StateEnum, SyncDirection.FromServer>(P_1, P_2));
			((MyAssembler)P_0).m_currentState = (Sync<StateEnum, SyncDirection.FromServer>)currentState;
			return result;
		}
	}

	protected class m_slave<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType slave;
			ISyncType result = (slave = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyAssembler)P_0).m_slave = (Sync<bool, SyncDirection.BothWays>)slave;
			return result;
		}
	}

	private class Sandbox_Game_Entities_Cube_MyAssembler<>Actor : IActivator, IActivator<MyAssembler>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyAssembler();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyAssembler CreateInstance()
		{
			return new MyAssembler();
		}

		MyAssembler IActivator<MyAssembler>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private static readonly List<IMyConveyorEndpoint> m_conveyorEndpoints = new List<IMyConveyorEndpoint>();

	private static MyAssembler m_assemblerForPathfinding;

	private static readonly Predicate<IMyConveyorEndpoint> m_vertexPredicate = VertexRules;

	private static readonly Predicate<IMyConveyorEndpoint> m_edgePredicate = EdgeRules;

	private MyAssemblerDefinition m_assemblerDef;

	private readonly Sync<float, SyncDirection.FromServer> m_currentProgress;

	private readonly Sync<int, SyncDirection.FromServer> m_currentItemIndex;

	private readonly Sync<StateEnum, SyncDirection.FromServer> m_currentState;

	private readonly Sync<bool, SyncDirection.BothWays> m_slave;

	private bool m_repeatDisassembleEnabled;

	private bool m_repeatAssembleEnabled;

	private bool m_disassembleEnabled;

	private readonly List<MyEntity> m_inventoryOwners = new List<MyEntity>();

	private List<MyTuple<MyFixedPoint, MyBlueprintDefinitionBase.Item>> m_requiredComponents;

	private const float TIME_IN_ADVANCE = 5f;

	private List<QueueItem> m_otherQueue;

	private List<MyAssembler> m_assemblers = new List<MyAssembler>();

	private MyCubeGrid m_cubeGrid;

	private bool m_inventoryOwnersDirty = true;

	private MyTimeSpan m_lastAnimationUpdate;

	public bool InventoryOwnersDirty
	{
		get
		{
			return m_inventoryOwnersDirty;
		}
		set
		{
			m_inventoryOwnersDirty = value;
		}
	}

	public bool IsSlave
	{
		get
		{
			return m_slave;
		}
		set
		{
			if (!(!SupportsAdvancedFunctions & value))
			{
				m_slave.Value = value && m_assemblerDef.EnableCooperativeMode;
			}
		}
	}

	/// <summary>
	/// Progress of currently built item in % (range 0 to 1).
	/// </summary>
	public float CurrentProgress
	{
		get
		{
			return m_currentProgress;
		}
		set
		{
			m_currentProgress.Value = value;
			if (m_currentProgress.Value.Equals(value))
			{
				OnProgressValueChanged(null);
			}
		}
	}

	public int CurrentItemIndex
	{
		get
		{
			return m_currentItemIndex;
		}
		set
		{
			m_currentItemIndex.Value = value;
		}
	}

	public StateEnum CurrentState
	{
		get
		{
			return m_currentState.Value;
		}
		private set
		{
			m_currentState.Value = value;
		}
	}

	public int CurrentItemIndexServer
	{
		get
		{
			if (!m_currentQueueItem.HasValue)
			{
				return -1;
			}
			return m_queue.FindIndex((QueueItem x) => x.ItemId == m_currentQueueItem.Value.ItemId);
		}
	}

	public override bool IsTieredUpdateSupported => true;

	public bool RepeatEnabled
	{
		get
		{
			if (!m_disassembleEnabled)
			{
				return m_repeatAssembleEnabled;
			}
			return m_repeatDisassembleEnabled;
		}
		private set
		{
			if (!(!SupportsAdvancedFunctions & value))
			{
				if (m_disassembleEnabled)
				{
					SetRepeat(ref m_repeatDisassembleEnabled, value);
				}
				else
				{
					SetRepeat(ref m_repeatAssembleEnabled, value);
				}
			}
		}
	}

	/// <summary>
	/// Disassemble, repeat mode, master-slave mode
	/// </summary>
	public virtual bool SupportsAdvancedFunctions => true;

	public bool DisassembleEnabled
	{
		get
		{
			return m_disassembleEnabled;
		}
		private set
		{
			if (m_disassembleEnabled != value && !(!SupportsAdvancedFunctions & value))
			{
				m_disassembleEnabled = m_assemblerDef.EnableDisassembly & value;
				SwapQueue(ref m_otherQueue);
				RebuildQueueInRepeatDisassembling();
				UpdateInventoryFlags();
				if (Sync.IsServer)
				{
					CurrentState = StateEnum.Ok;
					CurrentProgress = 0f;
				}
				if (CurrentModeChanged != null)
				{
					CurrentModeChanged(this);
				}
				if (CurrentStateChanged != null)
				{
					CurrentStateChanged(this);
				}
			}
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyAssembler.DisassembleEnabled => DisassembleEnabled;

	MyAssemblerMode Sandbox.ModAPI.Ingame.IMyAssembler.Mode
	{
		get
		{
			if (!DisassembleEnabled)
			{
				return MyAssemblerMode.Assembly;
			}
			return MyAssemblerMode.Disassembly;
		}
		set
		{
			RequestDisassembleEnabled(value == MyAssemblerMode.Disassembly);
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyAssembler.CooperativeMode
	{
		get
		{
			return IsSlave;
		}
		set
		{
			IsSlave = value;
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyAssembler.Repeating
	{
		get
		{
			return RepeatEnabled;
		}
		set
		{
			RequestRepeatEnabled(value);
		}
	}

	/// <summary>
	/// Use values between 1 and 10000
	/// </summary>
	public virtual int GUIPriority => (int)MathHelper.Lerp(200f, 500f, 1f - m_assemblerDef.AssemblySpeed);

	public event Action<MyAssembler> CurrentProgressChanged;

	public event Action<MyAssembler> CurrentStateChanged;

	public event Action<MyAssembler> CurrentModeChanged;

	event Action<Sandbox.ModAPI.IMyAssembler> Sandbox.ModAPI.IMyAssembler.CurrentProgressChanged
	{
		add
		{
			CurrentProgressChanged += GetDelegate(value);
		}
		remove
		{
			CurrentProgressChanged -= GetDelegate(value);
		}
	}

	event Action<Sandbox.ModAPI.IMyAssembler> Sandbox.ModAPI.IMyAssembler.CurrentStateChanged
	{
		add
		{
			CurrentStateChanged += GetDelegate(value);
		}
		remove
		{
			CurrentStateChanged -= GetDelegate(value);
		}
	}

	event Action<Sandbox.ModAPI.IMyAssembler> Sandbox.ModAPI.IMyAssembler.CurrentModeChanged
	{
		add
		{
			CurrentModeChanged += GetDelegate(value);
		}
		remove
		{
			CurrentModeChanged -= GetDelegate(value);
		}
	}

	public MyAssembler()
	{
		m_otherQueue = new List<QueueItem>();
		m_slave.ValueChanged += (SyncBase x) =>
		{
			OnSlaveChanged();
		};
		m_currentProgress.ValueChanged += OnProgressValueChanged;
		m_currentState.ValueChanged += OnCurrentStateChanged;
	}

	private void OnCurrentStateChanged(SyncBase obj)
	{
		CurrentStateChanged.InvokeIfNotNull(this);
	}

	private void OnProgressValueChanged(SyncBase obj)
	{
		CurrentProgressChanged.InvokeIfNotNull(this);
		if (!Sync.IsDedicated)
		{
			m_lastAnimationUpdate = MyTimeSpan.FromMilliseconds(MySandboxGame.TotalGamePlayTimeInMilliseconds);
		}
	}

	protected override void CreateTerminalControls()
	{
		if (MyTerminalControlFactory.AreControlsCreated<MyAssembler>())
		{
			return;
		}
		base.CreateTerminalControls();
		MyTerminalControlCheckbox<MyAssembler> myTerminalControlCheckbox = new MyTerminalControlCheckbox<MyAssembler>("slaveMode", MySpaceTexts.Assembler_SlaveMode, MySpaceTexts.Assembler_SlaveMode)
		{
			Enabled = (MyAssembler x) => x.SupportsAdvancedFunctions && x.m_assemblerDef.EnableCooperativeMode
		};
		myTerminalControlCheckbox.Visible = myTerminalControlCheckbox.Enabled;
		myTerminalControlCheckbox.Getter = (MyAssembler x) => x.IsSlave;
		myTerminalControlCheckbox.Setter = (MyAssembler x, bool v) =>
		{
			if (x.RepeatEnabled)
			{
				x.RequestRepeatEnabled(newRepeatEnable: false);
			}
			x.IsSlave = v;
		};
		myTerminalControlCheckbox.EnableAction();
		MyTerminalControlFactory.AddControl(myTerminalControlCheckbox);
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		UpgradeValues.Add("Productivity", 0f);
		UpgradeValues.Add("PowerEfficiency", 1f);
		base.Init(objectBuilder, cubeGrid);
		m_cubeGrid = cubeGrid;
		NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
		m_assemblerDef = BlockDefinition as MyAssemblerDefinition;
		if (InventoryAggregate.InventoryCount > 2)
		{
			FixInputOutputInventories(m_assemblerDef.InputInventoryConstraint, m_assemblerDef.OutputInventoryConstraint);
		}
		InputInventory.Constraint = m_assemblerDef.InputInventoryConstraint;
		OutputInventory.Constraint = m_assemblerDef.OutputInventoryConstraint;
		InputInventory.FilterItemsUsingConstraint();
		MyObjectBuilder_Assembler myObjectBuilder_Assembler = (MyObjectBuilder_Assembler)objectBuilder;
		if (myObjectBuilder_Assembler.OtherQueue != null)
		{
			m_otherQueue.Clear();
			if (m_otherQueue.Capacity < myObjectBuilder_Assembler.OtherQueue.Length)
			{
				m_otherQueue.Capacity = myObjectBuilder_Assembler.OtherQueue.Length;
			}
			for (int i = 0; i < myObjectBuilder_Assembler.OtherQueue.Length; i++)
			{
				MyObjectBuilder_ProductionBlock.QueueItem queueItem = myObjectBuilder_Assembler.OtherQueue[i];
				MyBlueprintDefinitionBase myBlueprintDefinitionBase = MyDefinitionManager.Static.TryGetBlueprintDefinitionByResultId(queueItem.Id);
				if (myBlueprintDefinitionBase != null)
				{
					m_otherQueue.Add(new QueueItem
					{
						Blueprint = myBlueprintDefinitionBase,
						Amount = queueItem.Amount
					});
				}
				else
				{
					MySandboxGame.Log.WriteLine($"No blueprint that produces a single result with Id '{queueItem.Id}'");
				}
			}
		}
		if (Sync.IsServer)
		{
			CurrentProgress = myObjectBuilder_Assembler.CurrentProgress;
		}
		m_disassembleEnabled = myObjectBuilder_Assembler.DisassembleEnabled && m_assemblerDef.EnableDisassembly;
		m_repeatAssembleEnabled = myObjectBuilder_Assembler.RepeatAssembleEnabled;
		m_repeatDisassembleEnabled = myObjectBuilder_Assembler.RepeatDisassembleEnabled;
		m_slave.SetLocalValue(myObjectBuilder_Assembler.SlaveEnabled && m_assemblerDef.EnableCooperativeMode);
		UpdateInventoryFlags();
		m_baseIdleSound = BlockDefinition.PrimarySound;
		m_processSound = BlockDefinition.ActionSound;
		OnUpgradeValuesChanged += () =>
		{
			SetDetailedInfoDirty();
			RaisePropertiesChanged();
		};
		ResourceSink.RequiredInputChanged += PowerReceiver_RequiredInputChanged;
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_Assembler myObjectBuilder_Assembler = (MyObjectBuilder_Assembler)base.GetObjectBuilderCubeBlock(copy);
		myObjectBuilder_Assembler.CurrentProgress = CurrentProgress;
		myObjectBuilder_Assembler.DisassembleEnabled = m_disassembleEnabled;
		myObjectBuilder_Assembler.RepeatAssembleEnabled = m_repeatAssembleEnabled;
		myObjectBuilder_Assembler.RepeatDisassembleEnabled = m_repeatDisassembleEnabled;
		myObjectBuilder_Assembler.SlaveEnabled = m_slave;
		if (m_otherQueue.Count > 0)
		{
			myObjectBuilder_Assembler.OtherQueue = new MyObjectBuilder_ProductionBlock.QueueItem[m_otherQueue.Count];
			for (int i = 0; i < m_otherQueue.Count; i++)
			{
				myObjectBuilder_Assembler.OtherQueue[i] = new MyObjectBuilder_ProductionBlock.QueueItem
				{
					Amount = m_otherQueue[i].Amount,
					Id = m_otherQueue[i].Blueprint.Id
				};
			}
		}
		else
		{
			myObjectBuilder_Assembler.OtherQueue = null;
		}
		return myObjectBuilder_Assembler;
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.AppendFormat("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(GetOperationalPowerConsumption(), detailedInfo);
		detailedInfo.AppendFormat("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_RequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
		if (CurrentState == StateEnum.NotEnoughPower && !IsQueueEmpty)
		{
			detailedInfo.AppendFormat("\n");
			detailedInfo.Append("[color=#FFFF0000]");
			detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.AssemblerState_NotEnoughPower));
			detailedInfo.Append("[/color]");
		}
		detailedInfo.AppendFormat("\n\n");
		detailedInfo.Append(string.Concat(MyTexts.Get(MySpaceTexts.BlockPropertiesText_Productivity_Assembler), " "));
		detailedInfo.Append(((UpgradeValues["Productivity"] + m_assemblerDef.AssemblySpeed) * 100f).ToString("F0"));
		detailedInfo.Append("%\n");
		detailedInfo.Append(string.Concat(MyTexts.Get(MySpaceTexts.BlockPropertiesText_Efficiency), " "));
		detailedInfo.Append((UpgradeValues["PowerEfficiency"] * 100f).ToString("F0"));
		detailedInfo.Append("%\n\n");
		PrintUpgradeModuleInfo(detailedInfo);
	}

	private void PowerReceiver_RequiredInputChanged(MyDefinitionId resourceTypeId, MyResourceSinkComponent receiver, float oldRequirement, float newRequirement)
	{
		SetDetailedInfoDirty();
		RaisePropertiesChanged();
	}

	private static bool VertexRules(IMyConveyorEndpoint vertex)
	{
		if (vertex.CubeBlock is MyAssembler)
		{
			return vertex.CubeBlock != m_assemblerForPathfinding;
		}
		return false;
	}

	private static bool EdgeRules(IMyConveyorEndpoint edge)
	{
		if (edge.CubeBlock.OwnerId == 0L)
		{
			return true;
		}
		return m_assemblerForPathfinding.FriendlyWithBlock(edge.CubeBlock);
	}

	public override void UpdateBeforeSimulation100()
	{
		base.UpdateBeforeSimulation100();
		if (m_inventoryOwnersDirty)
		{
			GetCoveyorInventoryOwners();
		}
	}

	public override void DoUpdateTimerTick()
	{
		base.DoUpdateTimerTick();
		if (IsWorking && Enabled && (bool)m_useConveyorSystem)
		{
			if (DisassembleEnabled)
			{
				UpdateDisassembleMode();
			}
			else
			{
				UpdateAssembleMode();
			}
		}
		uint framesFromLastTrigger = GetFramesFromLastTrigger();
		UpdateProduction(framesFromLastTrigger);
	}

	private void UpdateAssembleMode()
	{
		GetComponentsFromConveyor();
		if (OutputInventory.VolumeFillFactor > 0.75f)
		{
			MyGridConveyorSystem.PushAnyRequest(this, OutputInventory);
		}
	}

	private void GetComponentsFromConveyor()
	{
		if (!(InputInventory.VolumeFillFactor < 0.99f))
		{
			return;
		}
		bool flag = false;
		int num = 0;
		float num2 = 0f;
		do
		{
			using (MyUtils.ReuseCollection(ref m_requiredComponents))
			{
				float num3 = num2;
				QueueItem? queueItem = TryGetQueueItem(num);
				float num4 = 5f - num2;
				if (queueItem.HasValue)
				{
					float num5 = ((MyAssemblerDefinition)BlockDefinition).AssemblySpeed + UpgradeValues["Productivity"];
					float num6 = MySession.Static.AssemblerSpeedMultiplier * num5;
					int num7 = 1;
					if (queueItem.Value.Blueprint.BaseProductionTimeInSeconds / num6 < num4)
					{
						num7 = Math.Min((int)queueItem.Value.Amount, Convert.ToInt32(Math.Ceiling(num4 / (queueItem.Value.Blueprint.BaseProductionTimeInSeconds / num6))));
					}
					num2 += (float)num7 * queueItem.Value.Blueprint.BaseProductionTimeInSeconds / num6;
					if (num2 < 5f)
					{
						flag = true;
					}
					MyFixedPoint myFixedPoint = (MyFixedPoint)(1f / GetEfficiencyMultiplierForBlueprint(queueItem.Value.Blueprint));
					MyBlueprintDefinitionBase.Item[] prerequisites = queueItem.Value.Blueprint.Prerequisites;
					for (int i = 0; i < prerequisites.Length; i++)
					{
						MyBlueprintDefinitionBase.Item item = prerequisites[i];
						MyFixedPoint myFixedPoint2 = item.Amount * myFixedPoint;
						MyFixedPoint myFixedPoint3 = myFixedPoint2 * num7;
						bool flag2 = false;
						for (int j = 0; j < m_requiredComponents.Count; j++)
						{
							MyBlueprintDefinitionBase.Item item2 = m_requiredComponents[j].Item2;
							if (item2.Id == item.Id)
							{
								item2.Amount += myFixedPoint3;
								MyFixedPoint arg = m_requiredComponents[j].Item1 + myFixedPoint2;
								m_requiredComponents[j] = MyTuple.Create(arg, item2);
								flag2 = true;
								break;
							}
						}
						if (!flag2)
						{
							m_requiredComponents.Add(MyTuple.Create(myFixedPoint2, new MyBlueprintDefinitionBase.Item
							{
								Amount = myFixedPoint3,
								Id = item.Id
							}));
						}
					}
				}
				foreach (MyTuple<MyFixedPoint, MyBlueprintDefinitionBase.Item> requiredComponent in m_requiredComponents)
				{
					MyBlueprintDefinitionBase.Item item3 = requiredComponent.Item2;
					MyFixedPoint itemAmount = InputInventory.GetItemAmount(item3.Id);
					MyFixedPoint myFixedPoint4 = item3.Amount - itemAmount;
					if (!(myFixedPoint4 <= 0) && CubeGrid.GridSystems.ConveyorSystem.PullItem(item3.Id, myFixedPoint4, this, InputInventory, remove: false, calcImmediately: false) == 0 && requiredComponent.Item1 > itemAmount)
					{
						flag = true;
						num2 = num3;
					}
				}
				num++;
				if (num >= m_queue.Count || num >= MySession.Static.MaxProductionQueueLength)
				{
					flag = false;
				}
			}
		}
		while (flag);
		if (IsSlave && !RepeatEnabled)
		{
			float num8 = 5f - num2;
			if (num8 > 0f)
			{
				GetItemFromOtherAssemblers(num8);
			}
		}
	}

	private void GetItemFromOtherAssemblers(float remainingTime)
	{
		float num = MySession.Static.AssemblerSpeedMultiplier * (((MyAssemblerDefinition)BlockDefinition).AssemblySpeed + UpgradeValues["Productivity"]);
		MyAssembler masterAssembler = GetMasterAssembler();
		if (masterAssembler == null)
		{
			return;
		}
		if (masterAssembler.m_repeatAssembleEnabled)
		{
			if (m_queue.Count != 0)
			{
				return;
			}
			{
				foreach (QueueItem item in masterAssembler.m_queue)
				{
					if (CanUseBlueprint(item.Blueprint))
					{
						remainingTime -= (float)(item.Blueprint.BaseProductionTimeInSeconds / num * item.Amount);
						InsertQueueItemRequest(m_queue.Count, item.Blueprint, item.Amount);
						if (remainingTime < 0f)
						{
							break;
						}
					}
				}
				return;
			}
		}
		if (masterAssembler.m_queue.Count <= 0)
		{
			return;
		}
		QueueItem? queueItem = masterAssembler.TryGetQueueItem(0);
		if (queueItem.HasValue && queueItem.Value.Amount > 1 && CanUseBlueprint(queueItem.Value.Blueprint))
		{
			int num2 = Math.Min((int)queueItem.Value.Amount - 1, Convert.ToInt32(Math.Ceiling(remainingTime / (queueItem.Value.Blueprint.BaseProductionTimeInSeconds / num))));
			if (num2 > 0)
			{
				masterAssembler.RemoveFirstQueueItemAnnounce(num2, masterAssembler.CurrentProgress);
				InsertQueueItemRequest(m_queue.Count, queueItem.Value.Blueprint, num2);
			}
		}
	}

	private MyAssembler GetMasterAssembler()
	{
		m_conveyorEndpoints.Clear();
		m_assemblerForPathfinding = this;
		MyGridConveyorSystem.FindReachable(ConveyorEndpoint, m_conveyorEndpoints, m_vertexPredicate, m_edgePredicate);
		m_conveyorEndpoints.ShuffleList();
		foreach (IMyConveyorEndpoint conveyorEndpoint in m_conveyorEndpoints)
		{
			if (conveyorEndpoint.CubeBlock is MyAssembler { DisassembleEnabled: false, IsSlave: false } myAssembler && myAssembler.m_queue.Count > 0)
			{
				return myAssembler;
			}
		}
		return null;
	}

	private void UpdateDisassembleMode()
	{
		if (OutputInventory.VolumeFillFactor < 0.99f)
		{
			QueueItem? queueItem = TryGetFirstQueueItem();
			if (queueItem.HasValue && !OutputInventory.ContainItems(queueItem.Value.Amount, queueItem.Value.Blueprint.Results[0].Id))
			{
				CubeGrid.GridSystems.ConveyorSystem.PullItem(queueItem.Value.Blueprint.Results[0].Id, queueItem.Value.Amount, this, OutputInventory, remove: false, calcImmediately: false);
			}
		}
		if (InputInventory.VolumeFillFactor > 0.75f)
		{
			MyGridConveyorSystem.PushAnyRequest(this, InputInventory);
		}
	}

	public void UpdateCurrentState(MyBlueprintDefinitionBase blueprint = null)
	{
		if (!Enabled)
		{
			CurrentState = StateEnum.Disabled;
			IsProducing = false;
			return;
		}
		float num = ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId);
		if ((!ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) || ResourceSink.CurrentInputByType(MyResourceDistributorComponent.ElectricityId) < num) && !ResourceSink.IsPowerAvailable(MyResourceDistributorComponent.ElectricityId, num))
		{
			CurrentState = StateEnum.NotEnoughPower;
			IsProducing = false;
			return;
		}
		if (!IsWorking)
		{
			CurrentState = StateEnum.NotWorking;
			IsProducing = false;
			return;
		}
		if (blueprint == null && IsQueueEmpty)
		{
			CurrentState = StateEnum.Ok;
			IsProducing = false;
			return;
		}
		if (blueprint == null && m_currentQueueItem?.Blueprint != null)
		{
			blueprint = m_currentQueueItem.Value.Blueprint;
		}
		if (blueprint != null)
		{
			CurrentState = CheckInventory(blueprint);
		}
		else
		{
			CurrentState = StateEnum.Ok;
		}
	}

	/// <summary>
	/// Get state of assembler for current blueprint. Doesn't update internal values as UpdateCurrentState, so you can use it anywhere
	/// </summary>
	/// <param name="blueprint">Blueprint for which you want get state</param>
	/// <returns></returns>
	public StateEnum GetCurrentState(MyBlueprintDefinitionBase blueprint = null)
	{
		if (!Enabled)
		{
			return StateEnum.Disabled;
		}
		if (!ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) || (!Sync.IsServer && CurrentState == StateEnum.NotEnoughPower))
		{
			return StateEnum.NotEnoughPower;
		}
		if (!IsWorking)
		{
			return StateEnum.NotWorking;
		}
		if (blueprint == null && IsQueueEmpty)
		{
			return StateEnum.Ok;
		}
		if (blueprint == null && m_currentQueueItem?.Blueprint != null)
		{
			blueprint = m_currentQueueItem.Value.Blueprint;
		}
		if (blueprint != null)
		{
			return CheckInventory(blueprint);
		}
		return CurrentState;
	}

	private void UpdateProduction(uint framesFromLastTrigger, bool forceUpdate = false)
	{
		int num;
		int num2;
		if (IsWorking)
		{
			num = ((!IsQueueEmpty) ? 1 : 0);
			if (num != 0)
			{
				num2 = (int)CheckQueueInventory();
				goto IL_0020;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 0;
		goto IL_0020;
		IL_0020:
		StateEnum stateEnum = (StateEnum)num2;
		float num3 = ((num != 0 && stateEnum == StateEnum.Ok) ? GetOperationalPowerConsumption() : ProductionBlockDefinition.StandbyPowerConsumption);
		if (ResourceSink.RequiredInputByType(MyResourceDistributorComponent.ElectricityId) != num3)
		{
			ResourceSink.SetRequiredInputByType(MyResourceDistributorComponent.ElectricityId, num3);
		}
		UpdateCurrentState();
		if (CurrentState == StateEnum.Disabled || CurrentState == StateEnum.NotEnoughPower || CurrentState == StateEnum.NotWorking)
		{
			return;
		}
		if (stateEnum != StateEnum.Ok)
		{
			CurrentState = stateEnum;
			m_currentQueueItem = null;
			m_currentItemIndex.Value = CurrentItemIndexServer;
			IsProducing = false;
			return;
		}
		int num4 = 0;
		float num5 = 0f;
		if (m_realProductionStart.HasValue)
		{
			num5 = (float)Math.Round((float)(framesFromLastTrigger - m_realProductionStart.Value) * 16.666666f);
			m_realProductionStart = null;
		}
		else
		{
			num5 = (float)Math.Round((float)framesFromLastTrigger * 16.666666f);
		}
		bool flag = false;
		while ((num5 > 0f || (forceUpdate && !flag)) && num4 < m_queue.Count)
		{
			flag = true;
			if (IsQueueEmpty)
			{
				CurrentProgress = 0f;
				IsProducing = false;
				return;
			}
			if (!m_currentQueueItem.HasValue)
			{
				m_currentQueueItem = TryGetQueueItem(num4);
			}
			MyBlueprintDefinitionBase blueprint = m_currentQueueItem.Value.Blueprint;
			CurrentState = CheckInventory(blueprint);
			if (CurrentState != StateEnum.Ok)
			{
				num4++;
				m_currentQueueItem = null;
				continue;
			}
			float num6 = CalculateBlueprintProductionTime(blueprint);
			float num7 = (float)Math.Round((1f - CurrentProgress) * num6);
			if (num5 >= num7)
			{
				if (Sync.IsServer)
				{
					if (DisassembleEnabled)
					{
						FinishDisassembling(blueprint);
					}
					else
					{
						if (RepeatEnabled)
						{
							InsertQueueItemRequest(-1, blueprint);
						}
						FinishAssembling(blueprint);
					}
					m_currentItemIndex.Value = CurrentItemIndexServer;
					RemoveQueueItemRequest(m_queue.IndexOf(m_currentQueueItem.Value), 1);
					m_currentQueueItem = null;
				}
				num5 -= num7;
				CurrentProgress = 0f;
				m_currentQueueItem = null;
			}
			else
			{
				CurrentProgress += num5 / num6;
				num5 = 0f;
			}
		}
		if (CurrentState != StateEnum.Ok || CurrentItemIndexServer != -1)
		{
			m_currentItemIndex.Value = CurrentItemIndexServer;
		}
		IsProducing = IsWorking && !IsQueueEmpty && CurrentState == StateEnum.Ok;
	}

	private float CalculateBlueprintProductionTime(MyBlueprintDefinitionBase currentBlueprint)
	{
		float assemblerSpeedMultiplier = MySession.Static.AssemblerSpeedMultiplier;
		float assemblySpeed = ((MyAssemblerDefinition)BlockDefinition).AssemblySpeed;
		return (float)Math.Round(currentBlueprint.BaseProductionTimeInSeconds * 1000f / (assemblerSpeedMultiplier * (assemblySpeed + UpgradeValues["Productivity"])));
	}

	private void FinishAssembling(MyBlueprintDefinitionBase blueprint)
	{
		MyFixedPoint myFixedPoint = (MyFixedPoint)(1f / GetEfficiencyMultiplierForBlueprint(blueprint));
		for (int i = 0; i < blueprint.Prerequisites.Length; i++)
		{
			MyBlueprintDefinitionBase.Item item = blueprint.Prerequisites[i];
			InputInventory.RemoveItemsOfType(item.Amount * myFixedPoint, item.Id);
		}
		MyBlueprintDefinitionBase.Item[] results = blueprint.Results;
		for (int j = 0; j < results.Length; j++)
		{
			MyBlueprintDefinitionBase.Item item2 = results[j];
			MyObjectBuilderType typeId = item2.Id.TypeId;
			MyDefinitionId id = item2.Id;
			MyObjectBuilder_PhysicalObject myObjectBuilder_PhysicalObject = (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializerKeen.CreateNewObject(typeId, id.SubtypeName);
			OutputInventory.AddItems(item2.Amount, myObjectBuilder_PhysicalObject);
			if (MyVisualScriptLogicProvider.NewItemBuilt != null)
			{
				NewBuiltItemEvent newItemBuilt = MyVisualScriptLogicProvider.NewItemBuilt;
				long entityId = EntityId;
				long entityId2 = CubeGrid.EntityId;
				string name = Name;
				string name2 = CubeGrid.Name;
				string itemTypeName = myObjectBuilder_PhysicalObject.TypeId.ToString();
				string subtypeName = myObjectBuilder_PhysicalObject.SubtypeName;
				MyFixedPoint amount = item2.Amount;
				newItemBuilt(entityId, entityId2, name, name2, itemTypeName, subtypeName, amount.ToIntSafe());
			}
		}
	}

	private void FinishDisassembling(MyBlueprintDefinitionBase blueprint)
	{
		if (RepeatEnabled && Sync.IsServer)
		{
			OutputInventory.ContentsChanged -= OutputInventory_ContentsChanged;
		}
		MyBlueprintDefinitionBase.Item[] results = blueprint.Results;
		for (int i = 0; i < results.Length; i++)
		{
			MyBlueprintDefinitionBase.Item item = results[i];
			OutputInventory.RemoveItemsOfType(item.Amount, item.Id);
		}
		if (RepeatEnabled && Sync.IsServer)
		{
			OutputInventory.ContentsChanged += OutputInventory_ContentsChanged;
		}
		MyFixedPoint myFixedPoint = (MyFixedPoint)(1f / GetEfficiencyMultiplierForBlueprint(blueprint));
		for (int j = 0; j < blueprint.Prerequisites.Length; j++)
		{
			MyBlueprintDefinitionBase.Item item2 = blueprint.Prerequisites[j];
			MyObjectBuilder_PhysicalObject objectBuilder = (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializerKeen.CreateNewObject(item2.Id.TypeId, item2.Id.SubtypeName);
			InputInventory.AddItems(item2.Amount * myFixedPoint, objectBuilder);
		}
	}

	/// <summary>
	/// Inventory state of the first queued item that can be worked on, or of the last one checked when none can.
	/// Ok therefore means the block has work to do and must draw operational rather than standby power.
	/// </summary>
	private StateEnum CheckQueueInventory()
	{
		StateEnum stateEnum = StateEnum.Ok;
		foreach (QueueItem item in m_queue)
		{
			stateEnum = CheckInventory(item.Blueprint);
			if (stateEnum == StateEnum.Ok)
			{
				break;
			}
		}
		return stateEnum;
	}

	private StateEnum CheckInventory(MyBlueprintDefinitionBase blueprint)
	{
		MyFixedPoint amountMultiplier = (MyFixedPoint)(1f / GetEfficiencyMultiplierForBlueprint(blueprint));
		if (DisassembleEnabled)
		{
			if (!CheckInventoryCapacity(InputInventory, blueprint.Prerequisites, amountMultiplier))
			{
				return StateEnum.InventoryFull;
			}
			if (!CheckInventoryContents(OutputInventory, blueprint.Results, 1))
			{
				return StateEnum.MissingItems;
			}
		}
		else
		{
			if (!CheckInventoryCapacity(OutputInventory, blueprint.Results, 1))
			{
				return StateEnum.InventoryFull;
			}
			if (!CheckInventoryContents(InputInventory, blueprint.Prerequisites, amountMultiplier))
			{
				return StateEnum.MissingItems;
			}
		}
		return StateEnum.Ok;
	}

	private bool CheckInventoryCapacity(MyInventory inventory, MyBlueprintDefinitionBase.Item item, MyFixedPoint amountMultiplier)
	{
		return inventory.CanItemsBeAdded(item.Amount * amountMultiplier, item.Id);
	}

	private bool CheckInventoryCapacity(MyInventory inventory, MyBlueprintDefinitionBase.Item[] items, MyFixedPoint amountMultiplier)
	{
		MyFixedPoint myFixedPoint = 0;
		for (int i = 0; i < items.Length; i++)
		{
			MyBlueprintDefinitionBase.Item item = items[i];
			MyPhysicalItemDefinition physicalItemDefinition = MyDefinitionManager.Static.GetPhysicalItemDefinition(item.Id);
			if (physicalItemDefinition != null)
			{
				myFixedPoint += (MyFixedPoint)physicalItemDefinition.Volume * item.Amount * amountMultiplier;
			}
		}
		return inventory.CurrentVolume + myFixedPoint <= inventory.MaxVolume;
	}

	private bool CheckInventoryContents(MyInventory inventory, MyBlueprintDefinitionBase.Item item, MyFixedPoint amountMultiplier)
	{
		return inventory.ContainItems(item.Amount * amountMultiplier, item.Id);
	}

	private bool CheckInventoryContents(MyInventory inventory, MyBlueprintDefinitionBase.Item[] item, MyFixedPoint amountMultiplier)
	{
		for (int i = 0; i < item.Length; i++)
		{
			if (!inventory.ContainItems(item[i].Amount * amountMultiplier, item[i].Id))
			{
				return false;
			}
		}
		return true;
	}

	protected override void OnQueueChanged()
	{
		if (CurrentState == StateEnum.MissingItems && IsQueueEmpty && Sync.IsServer)
		{
			CurrentState = ((!Enabled) ? StateEnum.Disabled : ((!ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId)) ? StateEnum.NotEnoughPower : ((!IsFunctional) ? StateEnum.NotWorking : StateEnum.Ok)));
		}
		IsProducing = IsWorking && !IsQueueEmpty;
		base.OnQueueChanged();
	}

	protected override void RemoveFirstQueueItem(int index, MyFixedPoint amount, float progress = 0f)
	{
		if (Sync.IsServer)
		{
			CurrentProgress = progress;
		}
		if (CurrentItemIndex == index)
		{
			m_currentQueueItem = null;
		}
		base.RemoveFirstQueueItem(index, amount, progress);
	}

	protected override void RemoveQueueItem(int itemIdx)
	{
		if (Sync.IsServer && CurrentItemIndex == itemIdx)
		{
			CurrentProgress = 0f;
			m_currentQueueItem = null;
		}
		base.RemoveQueueItem(itemIdx);
	}

	protected override void InsertQueueItem(int idx, MyBlueprintDefinitionBase blueprint, MyFixedPoint amount)
	{
		if (idx == 0)
		{
			QueueItem? queueItem = TryGetFirstQueueItem();
			if (queueItem.HasValue && queueItem.Value.Blueprint != blueprint && Sync.IsServer)
			{
				CurrentProgress = 0f;
			}
		}
		base.InsertQueueItem(idx, blueprint, amount);
	}

	private void SetRepeat(ref bool currentValue, bool newValue)
	{
		if (currentValue != newValue)
		{
			currentValue = newValue;
			RebuildQueueInRepeatDisassembling();
			if (CurrentModeChanged != null)
			{
				CurrentModeChanged(this);
			}
		}
	}

	private void OnSlaveChanged()
	{
		CurrentModeChanged.InvokeIfNotNull(this);
	}

	private void OutputInventory_ContentsChanged(MyInventoryBase inventory)
	{
		if (DisassembleEnabled && RepeatEnabled && Sync.IsServer)
		{
			RebuildQueueInRepeatDisassembling();
		}
	}

	public void RequestDisassembleEnabled(bool newDisassembleEnabled)
	{
		if (newDisassembleEnabled != DisassembleEnabled)
		{
			MyMultiplayer.RaiseEvent(this, (MyAssembler x) => x.ModeSwitchCallback, newDisassembleEnabled);
		}
	}

	[Event(null, 1077)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void ModeSwitchCallback(bool disassembleEnabled)
	{
		MyMultiplayer.RaiseEvent(this, (MyAssembler x) => x.ModeSwitchClient, disassembleEnabled);
		DisassembleEnabled = disassembleEnabled;
	}

	[Event(null, 1084)]
	[Reliable]
	[Broadcast]
	private void ModeSwitchClient(bool disassembleEnabled)
	{
		DisassembleEnabled = disassembleEnabled;
	}

	public void RequestRepeatEnabled(bool newRepeatEnable)
	{
		if (newRepeatEnable != RepeatEnabled)
		{
			MyMultiplayer.RaiseEvent(this, (MyAssembler x) => x.RepeatEnabledCallback, DisassembleEnabled, newRepeatEnable);
		}
	}

	[Event(null, 1098)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void RepeatEnabledCallback(bool disassembleEnabled, bool repeatEnable)
	{
		RepeatEnabledSuccess(disassembleEnabled, repeatEnable);
	}

	public void RequestDisassembleAll()
	{
		MyMultiplayer.RaiseEvent(this, (MyAssembler x) => x.DisassembleAllCallback);
	}

	[Event(null, 1109)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void DisassembleAllCallback()
	{
		DisassembleAllInOutput();
	}

	private void RepeatEnabledSuccess(bool disassembleMode, bool repeatEnabled)
	{
		if (disassembleMode)
		{
			SetRepeat(ref m_repeatDisassembleEnabled, repeatEnabled);
		}
		else
		{
			SetRepeat(ref m_repeatAssembleEnabled, repeatEnabled);
		}
	}

	private void RebuildQueueInRepeatDisassembling()
	{
		if (DisassembleEnabled && RepeatEnabled)
		{
			RequestDisassembleAll();
		}
	}

	private void UpdateInventoryFlags()
	{
		OutputInventory.SetFlags(DisassembleEnabled ? MyInventoryFlags.CanReceive : MyInventoryFlags.CanSend);
		InputInventory.SetFlags((!DisassembleEnabled) ? MyInventoryFlags.CanReceive : MyInventoryFlags.CanSend);
	}

	private void DisassembleAllInOutput()
	{
		ClearQueue(sendEvent: false);
		List<MyPhysicalInventoryItem> items = OutputInventory.GetItems();
		List<Tuple<MyBlueprintDefinitionBase, MyFixedPoint>> list = new List<Tuple<MyBlueprintDefinitionBase, MyFixedPoint>>();
		bool flag = true;
		foreach (MyPhysicalInventoryItem item4 in items)
		{
			MyBlueprintDefinitionBase myBlueprintDefinitionBase = MyDefinitionManager.Static.TryGetBlueprintDefinitionByResultId(item4.Content.GetId());
			if (myBlueprintDefinitionBase != null)
			{
				Tuple<MyBlueprintDefinitionBase, MyFixedPoint> item = Tuple.Create(myBlueprintDefinitionBase, item4.Amount);
				list.Add(item);
				continue;
			}
			flag = false;
			list.Clear();
			break;
		}
		if (flag)
		{
			foreach (Tuple<MyBlueprintDefinitionBase, MyFixedPoint> item5 in list)
			{
				InsertQueueItemRequest(-1, item5.Item1, item5.Item2);
			}
			return;
		}
		InitializeInventoryCounts(inputInventory: false);
		for (int i = 0; i < m_assemblerDef.BlueprintClasses.Count; i++)
		{
			foreach (MyBlueprintDefinitionBase item6 in m_assemblerDef.BlueprintClasses[i])
			{
				MyFixedPoint myFixedPoint = MyFixedPoint.MaxValue;
				MyBlueprintDefinitionBase.Item[] results = item6.Results;
				MyFixedPoint value;
				for (int j = 0; j < results.Length; j++)
				{
					MyBlueprintDefinitionBase.Item item2 = results[j];
					value = 0;
					MyProductionBlock.m_tmpInventoryCounts.TryGetValue(item2.Id, out value);
					if (value == 0)
					{
						myFixedPoint = 0;
						break;
					}
					myFixedPoint = MyFixedPoint.Min((MyFixedPoint)((double)value / (double)item2.Amount), myFixedPoint);
				}
				if (item6.Atomic)
				{
					myFixedPoint = MyFixedPoint.Floor(myFixedPoint);
				}
				if (!(myFixedPoint > 0))
				{
					continue;
				}
				InsertQueueItemRequest(-1, item6, myFixedPoint);
				results = item6.Results;
				for (int j = 0; j < results.Length; j++)
				{
					MyBlueprintDefinitionBase.Item item3 = results[j];
					MyProductionBlock.m_tmpInventoryCounts.TryGetValue(item3.Id, out value);
					value -= item3.Amount * myFixedPoint;
					if (value == 0)
					{
						MyProductionBlock.m_tmpInventoryCounts.Remove(item3.Id);
					}
					else
					{
						MyProductionBlock.m_tmpInventoryCounts[item3.Id] = value;
					}
				}
			}
		}
		MyProductionBlock.m_tmpInventoryCounts.Clear();
	}

	public void GetCoveyorInventoryOwners()
	{
		m_inventoryOwners.Clear();
		List<IMyConveyorEndpoint> list = new List<IMyConveyorEndpoint>();
		MyGridConveyorSystem.FindReachable(ConveyorEndpoint, list, (IMyConveyorEndpoint vertex) => vertex.CubeBlock != null && FriendlyWithBlock(vertex.CubeBlock) && vertex.CubeBlock.HasInventory);
		foreach (IMyConveyorEndpoint item in list)
		{
			m_inventoryOwners.Add(item.CubeBlock);
		}
		m_inventoryOwnersDirty = false;
	}

	public bool CheckConveyorResources(MyFixedPoint? amount, MyDefinitionId contentId)
	{
		foreach (MyEntity inventoryOwner in m_inventoryOwners)
		{
			if (inventoryOwner == null)
			{
				continue;
			}
			MyEntity myEntity = inventoryOwner;
			if (myEntity == null || !myEntity.HasInventory)
			{
				continue;
			}
			MyInventoryFlags flags = myEntity.GetInventory().GetFlags();
			MyInventoryFlags myInventoryFlags = MyInventoryFlags.CanReceive | MyInventoryFlags.CanSend;
			List<MyInventory> list = new List<MyInventory>();
			for (int i = 0; i < myEntity.InventoryCount; i++)
			{
				list.Add(myEntity.GetInventory(i));
			}
			foreach (MyInventory item in list)
			{
				if (item.ContainItems(amount, contentId) && (flags == myInventoryFlags || flags == MyInventoryFlags.CanSend || myEntity == this))
				{
					return true;
				}
			}
		}
		return false;
	}

	protected override float GetOperationalPowerConsumption()
	{
		return base.GetOperationalPowerConsumption() * (1f + UpgradeValues["Productivity"]) * (1f / UpgradeValues["PowerEfficiency"]);
	}

	protected override void OnInventoryAddedToAggregate(MyInventoryAggregate aggregate, MyInventoryBase inventory)
	{
		base.OnInventoryAddedToAggregate(aggregate, inventory);
		if (inventory == OutputInventory && Sync.IsServer)
		{
			OutputInventory.ContentsChanged += OutputInventory_ContentsChanged;
		}
	}

	protected override void OnBeforeInventoryRemovedFromAggregate(MyInventoryAggregate aggregate, MyInventoryBase inventory)
	{
		base.OnBeforeInventoryRemovedFromAggregate(aggregate, inventory);
		if (inventory == OutputInventory && Sync.IsServer)
		{
			OutputInventory.ContentsChanged -= OutputInventory_ContentsChanged;
		}
	}

	private Action<MyAssembler> GetDelegate(Action<Sandbox.ModAPI.IMyAssembler> value)
	{
		return (Action<MyAssembler>)Delegate.CreateDelegate(typeof(Action<MyAssembler>), value.Target, value.Method);
	}

	public float GetCurrentBlueprintProductionTime()
	{
		if (m_currentItemIndex.Value >= 0 && m_queue.Count > 0)
		{
			return CalculateBlueprintProductionTime(m_queue[m_currentItemIndex].Blueprint);
		}
		return 0f;
	}

	public MyTimeSpan GetLastProgressUpdateTime()
	{
		return m_lastAnimationUpdate;
	}

	public bool IsProductionRunning()
	{
		return m_currentState.Value == StateEnum.Ok;
	}

	public virtual float GetEfficiencyMultiplierForBlueprint(MyBlueprintDefinitionBase blueprint)
	{
		if (BlockDefinition is MyAssemblerDefinition { IgnoreEfficiencyMultiplier: not false } || (blueprint != null && blueprint.IgnoreEfficiencyMultiplier))
		{
			return 1f;
		}
		return MySession.Static.AssemblerEfficiencyMultiplier;
	}

	public override void AddQueueItemRequest(MyBlueprintDefinitionBase blueprint, MyFixedPoint ammount, int idx = -1)
	{
		if (Sync.IsServer && !Sync.IsDedicated)
		{
			UpdateCurrentState(blueprint);
		}
		base.AddQueueItemRequest(blueprint, ammount, idx);
	}
}
