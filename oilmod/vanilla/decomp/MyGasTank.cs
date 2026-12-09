using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems.Conveyors;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.Graphics;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.ModAPI;
using VRage.Network;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.Entities.Blocks;

[MyCubeBlockType(typeof(MyObjectBuilder_OxygenTank))]
[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyGasTank),
	typeof(Sandbox.ModAPI.Ingame.IMyGasTank)
})]
public class MyGasTank : MyFunctionalBlock, Sandbox.ModAPI.IMyGasTank, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyGasTank, IMyInventoryOwner, Sandbox.Game.Entities.Interfaces.IMyGasTank, IMyConveyorEndpointBlock
{
	protected sealed class OnStockpileModeCallback<>System_Boolean : ICallSite<MyGasTank, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyGasTank @this, in bool newStockpileMode, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnStockpileModeCallback(newStockpileMode);
		}
	}

	protected sealed class OnFilledRatioCallback<>System_Double : ICallSite<MyGasTank, double, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyGasTank @this, in double newFilledRatio, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnFilledRatioCallback(newFilledRatio);
		}
	}

	protected sealed class OnRefillCallback<> : ICallSite<MyGasTank, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyGasTank @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnRefillCallback();
		}
	}

	protected class m_autoRefill<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType autoRefill;
			ISyncType result = (autoRefill = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyGasTank)P_0).m_autoRefill = (Sync<bool, SyncDirection.BothWays>)autoRefill;
			return result;
		}
	}

	private class Sandbox_Game_Entities_Blocks_MyGasTank<>Actor : IActivator, IActivator<MyGasTank>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyGasTank();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyGasTank CreateInstance()
		{
			return new MyGasTank();
		}

		MyGasTank IActivator<MyGasTank>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private const float MAX_FILL_PER_SECOND = 0.05f;

	private static readonly string[] m_emissiveTextureNames = new string[4] { "Emissive0", "Emissive1", "Emissive2", "Emissive3" };

	private readonly Sync<bool, SyncDirection.BothWays> m_autoRefill;

	private readonly MyDefinitionId m_oxygenGasId = new MyDefinitionId(typeof(MyObjectBuilder_GasProperties), "Oxygen");

	private MyMultilineConveyorEndpoint m_conveyorEndpoint;

	private MyParticleEffect m_emptyDamageEffect;

	private double m_filledRatio;

	private bool m_isEmptyDamageEffectStarted;

	private bool m_isStockpiling;

	private float m_leakPercent;

	private double m_oldInLitres;

	private Color m_prevColor = Color.White;

	private int m_prevFillCount = -1;

	private double m_prevSumTotalTransfer;

	private MyResourceSourceComponent m_sourceComp;

	private bool m_syncNeeded;

	private bool IsStockpiling
	{
		get
		{
			return m_isStockpiling;
		}
		set
		{
			SetStockpilingState(value);
		}
	}

	private bool CanStore
	{
		get
		{
			if (((MySession.Static != null && MySession.Static.Settings.EnableOxygen) || BlockDefinition.StoredGasId != m_oxygenGasId) && IsWorking && Enabled)
			{
				return IsFunctional;
			}
			return false;
		}
	}

	private MyResourceSourceComponent SourceComp
	{
		get
		{
			return m_sourceComp;
		}
		set
		{
			if (Components.Contains(typeof(MyResourceSourceComponent)))
			{
				Components.Remove<MyResourceSourceComponent>();
			}
			Components.Add(value);
			m_sourceComp = value;
		}
	}

	public new MyGasTankDefinition BlockDefinition => (MyGasTankDefinition)base.BlockDefinition;

	private float GasOutputPerSecond
	{
		get
		{
			if (!SourceComp.ProductionEnabledByType(BlockDefinition.StoredGasId))
			{
				return 0f;
			}
			return SourceComp.CurrentOutputByType(BlockDefinition.StoredGasId);
		}
	}

	private float GasInputPerSecond => ResourceSink.CurrentInputByType(BlockDefinition.StoredGasId);

	private float GasOutputPerUpdate => GasOutputPerSecond * (1f / 60f);

	private float GasInputPerUpdate => GasInputPerSecond * (1f / 60f);

	public override bool IsTieredUpdateSupported => true;

	public IMyConveyorEndpoint ConveyorEndpoint => m_conveyorEndpoint;

	public bool CanPressurizeRoom => false;

	bool Sandbox.ModAPI.Ingame.IMyGasTank.Stockpile
	{
		get
		{
			return IsStockpiling;
		}
		set
		{
			ChangeStockpileMode(value);
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyGasTank.AutoRefillBottles
	{
		get
		{
			return m_autoRefill;
		}
		set
		{
			m_autoRefill.Value = value;
		}
	}

	public float Capacity => BlockDefinition.Capacity;

	public float GasCapacity => Capacity;

	public double FilledRatio
	{
		get
		{
			return m_filledRatio;
		}
		private set
		{
			if (m_filledRatio != value)
			{
				FilledRatioChanged.InvokeIfNotNull(this, m_filledRatio, value);
			}
			m_filledRatio = value;
		}
	}

	public Action<Sandbox.Game.Entities.Interfaces.IMyGasTank, double, double> FilledRatioChanged { get; set; }

	int IMyInventoryOwner.InventoryCount => InventoryCount;

	long IMyInventoryOwner.EntityId => EntityId;

	bool IMyInventoryOwner.HasInventory => HasInventory;

	bool IMyInventoryOwner.UseConveyorSystem
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public MyGasTank()
	{
		SourceComp = new MyResourceSourceComponent();
		ResourceSink = new MyResourceSinkComponent(2);
		m_autoRefill.ValueChanged += (SyncBase x) =>
		{
			OnAutoRefillChanged();
		};
	}

	public PullInformation GetPullInformation()
	{
		PullInformation pullInformation = new PullInformation
		{
			Inventory = this.GetInventory(),
			OwnerID = OwnerId
		};
		pullInformation.Constraint = pullInformation.Inventory.Constraint;
		return pullInformation;
	}

	public PullInformation GetPushInformation()
	{
		return null;
	}

	public bool AllowSelfPulling()
	{
		return false;
	}

	public void InitializeConveyorEndpoint()
	{
		m_conveyorEndpoint = new MyMultilineConveyorEndpoint(this);
	}

	void Sandbox.ModAPI.IMyGasTank.ChangeFilledRatio(double newFilledRatio, bool updateSync)
	{
		ChangeFilledRatio(newFilledRatio, updateSync);
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_OxygenTank myObjectBuilder_OxygenTank = (MyObjectBuilder_OxygenTank)base.GetObjectBuilderCubeBlock(copy);
		myObjectBuilder_OxygenTank.IsStockpiling = IsStockpiling;
		myObjectBuilder_OxygenTank.FilledRatio = (float)FilledRatio;
		myObjectBuilder_OxygenTank.AutoRefill = m_autoRefill;
		return myObjectBuilder_OxygenTank;
	}

	void Sandbox.ModAPI.Ingame.IMyGasTank.RefillBottles()
	{
		if (IsWorking)
		{
			SendRefillRequest();
		}
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		m_prevColor = Color.White;
		m_prevFillCount = -1;
		UpdateEmissivity();
		SetDetailedInfoDirty();
	}

	public override void SetDamageEffect(bool show)
	{
		if (FilledRatio > 0.0)
		{
			base.SetDamageEffect(show);
		}
		else
		{
			if (Sandbox.Engine.Platform.Game.IsDedicated)
			{
				return;
			}
			if (MyFakes.SHOW_DAMAGE_EFFECTS && !string.IsNullOrEmpty(BlockDefinition.EmptyDamageEffectName))
			{
				if (!show && m_emptyDamageEffect != null)
				{
					m_emptyDamageEffect.Stop(instant: false);
					m_emptyDamageEffect.StopLights();
					if (CubeGrid.Physics != null)
					{
						m_emptyDamageEffect.Velocity = CubeGrid.Physics.LinearVelocity;
					}
					m_emptyDamageEffect.OnDelete -= OnEmptyDamageEffectDeleted;
					m_emptyDamageEffect = null;
				}
				if (show && m_emptyDamageEffect == null && MySandboxGame.Static.EnableDamageEffects)
				{
					string emptyDamageEffectName = BlockDefinition.EmptyDamageEffectName;
					MatrixD matrixD = MatrixD.CreateTranslation(0.85f * PositionComp.LocalVolume.Center);
					MatrixD effectMatrix = ((PositionComp != null) ? (matrixD * PositionComp.LocalMatrixRef) : matrixD);
					Vector3D worldPosition = PositionComp.WorldMatrixRef.Translation;
					if (SlimBlock.ComponentStack.IsBuilt && MyParticlesManager.TryCreateParticleEffect(emptyDamageEffectName, ref effectMatrix, ref worldPosition, Render.ParentIDs[0], out m_emptyDamageEffect))
					{
						m_emptyDamageEffect.UserScale = Model.BoundingBox.Perimeter * 0.018f;
						m_emptyDamageEffect.OnDelete += OnEmptyDamageEffectDeleted;
					}
				}
			}
			if (BlockDefinition.EmptyDamagedSound != null && m_soundEmitter != null)
			{
				if (show)
				{
					m_soundEmitter.PlaySound(BlockDefinition.EmptyDamagedSound, stopPrevious: true);
				}
				else if (m_soundEmitter.SoundId == BlockDefinition.EmptyDamagedSound.SoundId)
				{
					m_soundEmitter.StopSound(forced: false);
				}
			}
		}
	}

	public override void UpdateVisual()
	{
		base.UpdateVisual();
		UpdateEmissivity();
	}

	public override void OnModelChange()
	{
		base.OnModelChange();
		m_prevFillCount = -1;
	}

	public override void OnDestroy()
	{
		base.OnDestroy();
		float num = CalculateGasExplosionDamage((float)FilledRatio * Capacity);
		if (!(num <= 0f))
		{
			double radius = CalculateGasExplosionRadius(FilledRatio * (double)Capacity);
			BoundingSphereD explosionSphere = new BoundingSphereD(PositionComp.GetPosition(), radius);
			MyExplosionInfo explosionInfo = new MyExplosionInfo
			{
				PlayerDamage = 0f,
				Damage = num,
				ExplosionType = MyExplosionTypeEnum.CUSTOM,
				ExplosionSphere = explosionSphere,
				LifespanMiliseconds = 700,
				ParticleScale = 1f,
				OwnerEntity = null,
				ExplosionFlags = (MyExplosionFlags.AFFECT_VOXELS | MyExplosionFlags.APPLY_FORCE_AND_DAMAGE | MyExplosionFlags.CREATE_DECALS | MyExplosionFlags.CREATE_PARTICLE_EFFECT | MyExplosionFlags.CREATE_SHRAPNELS | MyExplosionFlags.APPLY_DEFORMATION | MyExplosionFlags.CREATE_PARTICLE_DEBRIS),
				VoxelCutoutScale = 1f,
				PlaySound = true,
				ApplyForceAndDamage = true,
				KeepAffectedBlocks = true,
				CustomEffect = BlockDefinition.GasExplosionEffect,
				CustomSound = new MySoundPair(BlockDefinition.GasExplosionSound),
				StrengthImpulse = 0.7f
			};
			if (Physics != null)
			{
				explosionInfo.Velocity = Physics.LinearVelocity;
			}
			MyExplosions.AddExplosion(ref explosionInfo);
		}
	}

	public bool IsResourceStorage(MyDefinitionId resourceDefinition)
	{
		return SourceComp.ResourceTypes.Any((MyDefinitionId x) => x == resourceDefinition);
	}

	VRage.Game.ModAPI.Ingame.IMyInventory IMyInventoryOwner.GetInventory(int index)
	{
		return this.GetInventory(index);
	}

	protected override void CreateTerminalControls()
	{
		if (!MyTerminalControlFactory.AreControlsCreated<MyGasTank>())
		{
			base.CreateTerminalControls();
			MyTerminalControlOnOffSwitch<MyGasTank> myTerminalControlOnOffSwitch = new MyTerminalControlOnOffSwitch<MyGasTank>("Stockpile", MySpaceTexts.BlockPropertyTitle_Stockpile, MySpaceTexts.BlockPropertyDescription_Stockpile)
			{
				Getter = (MyGasTank x) => x.IsStockpiling,
				Setter = (MyGasTank x, bool v) =>
				{
					x.ChangeStockpileMode(v);
				}
			};
			myTerminalControlOnOffSwitch.EnableToggleAction();
			myTerminalControlOnOffSwitch.EnableOnOffActions();
			MyTerminalControlFactory.AddControl(myTerminalControlOnOffSwitch);
			MyTerminalControlButton<MyGasTank> myTerminalControlButton = new MyTerminalControlButton<MyGasTank>("Refill", MySpaceTexts.BlockPropertyTitle_Refill, MySpaceTexts.BlockPropertyTitle_Refill, OnRefillButtonPressed)
			{
				Enabled = (MyGasTank x) => x.CanRefill()
			};
			myTerminalControlButton.EnableAction();
			MyTerminalControlFactory.AddControl(myTerminalControlButton);
			MyTerminalControlCheckbox<MyGasTank> myTerminalControlCheckbox = new MyTerminalControlCheckbox<MyGasTank>("Auto-Refill", MySpaceTexts.BlockPropertyTitle_AutoRefill, MySpaceTexts.BlockPropertyTitle_AutoRefill)
			{
				Getter = (MyGasTank x) => x.m_autoRefill,
				Setter = (MyGasTank x, bool v) =>
				{
					x.m_autoRefill.Value = v;
				}
			};
			myTerminalControlCheckbox.EnableAction();
			MyTerminalControlFactory.AddControl(myTerminalControlCheckbox);
		}
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		SyncFlag = true;
		base.Init(objectBuilder, cubeGrid);
		MyObjectBuilder_OxygenTank myObjectBuilder_OxygenTank = (MyObjectBuilder_OxygenTank)objectBuilder;
		InitializeConveyorEndpoint();
		if (Sync.IsServer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.EACH_FRAME_AFTER;
		}
		if (MyFakes.ENABLE_INVENTORY_FIX)
		{
			FixSingleInventory();
			if (this.GetInventory() != null)
			{
				this.GetInventory().Constraint = BlockDefinition.InputInventoryConstraint;
			}
		}
		MyInventory myInventory = this.GetInventory();
		if (myInventory == null)
		{
			myInventory = new MyInventory(BlockDefinition.InventoryMaxVolume, BlockDefinition.InventorySize, MyInventoryFlags.CanReceive);
			myInventory.Constraint = BlockDefinition.InputInventoryConstraint;
			Components.Add((MyInventoryBase)myInventory);
			myInventory.Init(myObjectBuilder_OxygenTank.Inventory);
		}
		myInventory.ContentsChanged += MyGasTank_ContentsChanged;
		m_autoRefill.SetLocalValue(myObjectBuilder_OxygenTank.AutoRefill);
		List<MyResourceSourceInfo> sourceResourceData = new List<MyResourceSourceInfo>
		{
			new MyResourceSourceInfo
			{
				ResourceTypeId = BlockDefinition.StoredGasId,
				DefinedOutput = 0.05f * BlockDefinition.Capacity
			}
		};
		SourceComp.Init(BlockDefinition.ResourceSourceGroup, sourceResourceData);
		SourceComp.OutputChanged += Source_OutputChanged;
		SourceComp.Enabled = Enabled;
		IsStockpiling = myObjectBuilder_OxygenTank.IsStockpiling;
		List<MyResourceSinkInfo> sinkData = new List<MyResourceSinkInfo>
		{
			new MyResourceSinkInfo
			{
				ResourceTypeId = MyResourceDistributorComponent.ElectricityId,
				MaxRequiredInput = BlockDefinition.OperationalPowerConsumption,
				RequiredInputFunc = ComputeRequiredPower
			},
			new MyResourceSinkInfo
			{
				ResourceTypeId = BlockDefinition.StoredGasId,
				MaxRequiredInput = Capacity,
				RequiredInputFunc = ComputeRequiredGas
			}
		};
		ResourceSink.Init(BlockDefinition.ResourceSinkGroup, sinkData, this);
		ResourceSink.IsPoweredChanged += PowerReceiver_IsPoweredChanged;
		ResourceSink.CurrentInputChanged += Sink_CurrentInputChanged;
		float num = myObjectBuilder_OxygenTank.FilledRatio;
		if (IsCreativeModeEnabled && num == 0f)
		{
			num = 0.5f;
		}
		ChangeFilledRatio(MathHelper.Clamp(num, 0f, 1f));
		ResourceSink.Update();
		AddDebugRenderComponent(new MyDebugRenderComponentDrawConveyorEndpoint(m_conveyorEndpoint));
		SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
		IsWorkingChanged += MyOxygenTank_IsWorkingChanged;
		m_leakPercent = BlockDefinition.LeakPercent;
	}

	private void MyGasTank_ContentsChanged(MyInventoryBase obj)
	{
		if ((bool)m_autoRefill && CanRefill())
		{
			RefillBottles();
		}
	}

	private void RefillBottles()
	{
		List<MyPhysicalInventoryItem> items = this.GetInventory().GetItems();
		bool flag = false;
		double num = FilledRatio;
		foreach (MyPhysicalInventoryItem item in items)
		{
			if (num <= 0.0)
			{
				break;
			}
			if (item.Content is MyObjectBuilder_GasContainerObject { GasLevel: not (>=1f) } myObjectBuilder_GasContainerObject)
			{
				MyOxygenContainerDefinition myOxygenContainerDefinition = MyDefinitionManager.Static.GetPhysicalItemDefinition(myObjectBuilder_GasContainerObject) as MyOxygenContainerDefinition;
				float num2 = myObjectBuilder_GasContainerObject.GasLevel * myOxygenContainerDefinition.Capacity * (float)item.Amount;
				float val = (float)(num * (double)Capacity);
				float num3 = Math.Min(myOxygenContainerDefinition.Capacity * (float)item.Amount - num2, val);
				myObjectBuilder_GasContainerObject.GasLevel = Math.Min((num2 + num3) / myOxygenContainerDefinition.Capacity, 1f);
				num = Math.Max(num - (double)(num3 / Capacity), 0.0);
				flag = true;
			}
		}
		if (flag)
		{
			m_syncNeeded = true;
			ChangeFilledRatio(num, Sync.IsServer);
		}
	}

	private static void OnRefillButtonPressed(MyGasTank tank)
	{
		if (tank.IsWorking)
		{
			tank.SendRefillRequest();
		}
	}

	private bool CanRefill()
	{
		if (!CanStore || !ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) || FilledRatio == 0.0)
		{
			return false;
		}
		foreach (MyPhysicalInventoryItem item in this.GetInventory().GetItems())
		{
			if (item.Content is MyObjectBuilder_GasContainerObject { GasLevel: <1f })
			{
				return true;
			}
		}
		return false;
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		if (Sync.IsServer && !MySession.Static.SimplifiedSimulation)
		{
			double totalTransfer = GasInputPerUpdate - GasOutputPerUpdate;
			ExecuteGasTransfer(totalTransfer);
		}
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (!IsFunctional && FilledRatio > 0.0)
		{
			ChangeFilledRatio(Math.Max(0.0, FilledRatio - (double)m_leakPercent), Sync.IsServer);
		}
		if (Sync.IsServer && !MySession.Static.SimplifiedSimulation)
		{
			if (m_prevSumTotalTransfer == 0.0)
			{
				NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
			}
			else
			{
				m_prevSumTotalTransfer = 0.0;
			}
			if (GetTimerEnabledState() && (bool)m_autoRefill && CanRefill())
			{
				RefillBottles();
			}
			if (m_syncNeeded)
			{
				m_syncNeeded = false;
				this.GetInventory().OnContentsChanged();
			}
		}
	}

	public override bool GetTimerEnabledState()
	{
		if (Enabled && IsWorking)
		{
			return !MySession.Static.SimplifiedSimulation;
		}
		return false;
	}

	private void ExecuteGasTransfer(double totalTransfer)
	{
		m_prevSumTotalTransfer += totalTransfer;
		if (totalTransfer != 0.0)
		{
			Transfer(totalTransfer);
			ResourceSink.Update();
			SourceComp.OnProductionEnabledChanged(BlockDefinition.StoredGasId);
		}
	}

	public override void DoUpdateTimerTick()
	{
		base.DoUpdateTimerTick();
		uint framesFromLastTrigger = GetFramesFromLastTrigger();
		double totalTransfer = (GasInputPerSecond - GasOutputPerSecond) * ((float)framesFromLastTrigger / 60f);
		ExecuteGasTransfer(totalTransfer);
	}

	protected override bool CheckIsWorking()
	{
		if (base.CheckIsWorking())
		{
			return ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId);
		}
		return false;
	}

	private float ComputeRequiredPower()
	{
		if ((!MySession.Static.Settings.EnableOxygen && BlockDefinition.StoredGasId == m_oxygenGasId) || !Enabled || !IsFunctional)
		{
			return 0f;
		}
		if (!(SourceComp.CurrentOutputByType(BlockDefinition.StoredGasId) > 0f) && !(ResourceSink.CurrentInputByType(BlockDefinition.StoredGasId) > 0f))
		{
			return BlockDefinition.StandbyPowerConsumption;
		}
		return BlockDefinition.OperationalPowerConsumption;
	}

	private float ComputeRequiredGas()
	{
		if (!CanStore)
		{
			return 0f;
		}
		float num = SourceComp.ProductionToCapacityMultiplierByType(BlockDefinition.StoredGasId);
		double num2 = (1.0 - FilledRatio) * 60.0 * (double)num;
		float num3 = SourceComp.CurrentOutputByType(BlockDefinition.StoredGasId);
		return Math.Min((float)num2 * Capacity + num3, 0.05f * Capacity);
	}

	private void Inventory_ContentsChanged(MyInventoryBase obj)
	{
		RaisePropertiesChanged();
	}

	private void PowerReceiver_IsPoweredChanged()
	{
		MySandboxGame.Static.Invoke(() =>
		{
			if (!Closed)
			{
				UpdateIsWorking();
				UpdateEmissivity();
			}
		}, "MyGasTank::PowerReceiver_IsPoweredChanged");
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		SourceComp.Enabled = CanStore;
		ResourceSink.Update();
		if (IsCreativeModeEnabled)
		{
			SourceComp.SetRemainingCapacityByType(BlockDefinition.StoredGasId, Capacity);
		}
		else
		{
			SourceComp.SetRemainingCapacityByType(BlockDefinition.StoredGasId, (float)(FilledRatio * (double)Capacity));
		}
		CubeGrid?.GridSystems?.ResourceDistributor?.ConveyorSystem_OnPoweredChanged();
		SetDetailedInfoDirty();
		RaisePropertiesChanged();
		UpdateEmissivity();
	}

	private void MyOxygenTank_IsWorkingChanged(MyCubeBlock obj)
	{
		SourceComp.Enabled = CanStore;
		SetStockpilingState(m_isStockpiling);
		UpdateEmissivity();
	}

	protected override void OnEnabledChanged()
	{
		base.OnEnabledChanged();
		SourceComp.Enabled = CanStore;
		ResourceSink.Update();
		UpdateEmissivity();
	}

	private void Source_OutputChanged(MyDefinitionId changedResourceId, float oldOutput, MyResourceSourceComponent source)
	{
		if (!(changedResourceId != BlockDefinition.StoredGasId) && Sync.IsServer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
		}
	}

	private void Sink_CurrentInputChanged(MyDefinitionId resourceTypeId, float oldInput, MyResourceSinkComponent sink)
	{
		if (!(resourceTypeId != BlockDefinition.StoredGasId) && Sync.IsServer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
		}
	}

	private void OnEmptyDamageEffectDeleted(MyParticleEffect effect)
	{
		if (effect == m_emptyDamageEffect)
		{
			SetDamageEffect(show: false);
		}
	}

	public override bool SetEmissiveStateWorking()
	{
		return false;
	}

	public override bool SetEmissiveStateDamaged()
	{
		return false;
	}

	public override bool SetEmissiveStateDisabled()
	{
		return false;
	}

	private void UpdateEmissivity()
	{
		Color color = Color.Red;
		bool flag = true;
		MyEmissiveColorStateResult result;
		if (CanStore)
		{
			if (IsStockpiling)
			{
				color = Color.Yellow;
				if (MyEmissiveColorPresets.LoadPresetState(BlockDefinition.EmissiveColorPreset, MyCubeBlock.m_emissiveNames.Warning, out result))
				{
					color = result.EmissiveColor;
				}
			}
			else if (FilledRatio <= 9.999999747378752E-06)
			{
				color = Color.Yellow;
				if (MyEmissiveColorPresets.LoadPresetState(BlockDefinition.EmissiveColorPreset, MyCubeBlock.m_emissiveNames.Warning, out result))
				{
					color = result.EmissiveColor;
				}
			}
			else
			{
				color = Color.Green;
				if (MyEmissiveColorPresets.LoadPresetState(BlockDefinition.EmissiveColorPreset, MyCubeBlock.m_emissiveNames.Working, out result))
				{
					color = result.EmissiveColor;
				}
			}
		}
		else if (IsFunctional)
		{
			flag = false;
			if (MyEmissiveColorPresets.LoadPresetState(BlockDefinition.EmissiveColorPreset, MyCubeBlock.m_emissiveNames.Disabled, out result))
			{
				color = result.EmissiveColor;
			}
		}
		else if (MyEmissiveColorPresets.LoadPresetState(BlockDefinition.EmissiveColorPreset, MyCubeBlock.m_emissiveNames.Damaged, out result))
		{
			color = result.EmissiveColor;
		}
		SetEmissive(color, flag ? ((float)FilledRatio) : 1f);
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.Append("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(ResourceSink.MaxRequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfo);
		detailedInfo.Append("\n");
		if (!MySession.Static.Settings.EnableOxygen && !(BlockDefinition.StoredGasId != m_oxygenGasId))
		{
			detailedInfo.Append((object?)MyTexts.Get(MySpaceTexts.Oxygen_Disabled));
		}
		else
		{
			detailedInfo.Append(string.Format(MyTexts.GetString(MySpaceTexts.Oxygen_Filled), (FilledRatio * 100.0).ToString("F1"), MyValueFormatter.GetFormatedFloat((int)(FilledRatio * (double)Capacity), 0, ""), MyValueFormatter.GetFormatedFloat(Capacity, 0, "")));
		}
	}

	private void SetEmissive(Color color, float fill)
	{
		int num = (int)(fill * (float)m_emissiveTextureNames.Length);
		if (Render.RenderObjectIDs[0] != uint.MaxValue && (!(color == m_prevColor) || num != m_prevFillCount))
		{
			for (int i = 0; i < m_emissiveTextureNames.Length; i++)
			{
				MyEntity.UpdateNamedEmissiveParts(Render.RenderObjectIDs[0], m_emissiveTextureNames[i], (i < num) ? color : Color.Black, 1f);
			}
			m_prevColor = color;
			m_prevFillCount = num;
		}
	}

	protected override void OnInventoryComponentAdded(MyInventoryBase inventory)
	{
		base.OnInventoryComponentAdded(inventory);
		if (inventory is MyInventory myInventory)
		{
			myInventory.ContentsChanged += Inventory_ContentsChanged;
		}
	}

	protected override void OnInventoryComponentRemoved(MyInventoryBase inventory)
	{
		base.OnInventoryComponentRemoved(inventory);
		if (inventory is MyInventory myInventory)
		{
			myInventory.ContentsChanged -= Inventory_ContentsChanged;
		}
	}

	private void SetStockpilingState(bool newState)
	{
		m_isStockpiling = newState;
		SourceComp.SetProductionEnabledByType(BlockDefinition.StoredGasId, !m_isStockpiling && CanStore);
		ResourceSink.Update();
		RaisePropertiesChanged();
	}

	internal void Transfer(double transferAmount)
	{
		if (transferAmount > 0.0)
		{
			Fill(transferAmount);
		}
		else if (transferAmount < 0.0)
		{
			Drain(0.0 - transferAmount);
		}
	}

	private void Fill(double amount)
	{
		if (amount != 0.0)
		{
			ChangeFilledRatio(Math.Min(1.0, FilledRatio + amount / (double)Capacity), Sync.IsServer);
		}
	}

	private void Drain(double amount)
	{
		if (amount != 0.0)
		{
			ChangeFilledRatio(Math.Max(0.0, FilledRatio - amount / (double)Capacity), Sync.IsServer);
		}
	}

	private bool ChangeFilledRatio(double newFilledRatio, bool updateSync = false)
	{
		double filledRatio = FilledRatio;
		if (filledRatio != newFilledRatio || IsCreativeModeEnabled)
		{
			double num = ((Capacity == 0f) ? 1f : (Capacity / 10000f));
			double num2 = Math.Round(newFilledRatio * (double)Capacity / num, 0);
			if (updateSync && m_oldInLitres != num2)
			{
				m_oldInLitres = Math.Round(newFilledRatio * (double)Capacity / num, 0);
				ChangeFillRatioAmount(newFilledRatio);
				return false;
			}
			FilledRatio = newFilledRatio;
			if (IsCreativeModeEnabled && newFilledRatio > filledRatio)
			{
				SourceComp.SetRemainingCapacityByType(BlockDefinition.StoredGasId, Capacity);
			}
			else
			{
				SourceComp.SetRemainingCapacityByType(BlockDefinition.StoredGasId, (float)(FilledRatio * (double)Capacity));
			}
			ResourceSink.Update();
			UpdateEmissivity();
			SetDetailedInfoDirty();
			RaisePropertiesChanged();
			UpdateDamageEffect();
			return true;
		}
		return false;
	}

	public double GetOxygenLevel()
	{
		return FilledRatio;
	}

	private double CalculateGasExplosionRadius(double volume)
	{
		double num = (double)(0f - BlockDefinition.GasExplosionMaxRadius) * ((double)(BlockDefinition.GasExplosionNeededVolumeToReachMaxRadius / 40f) - volume) / ((double)(BlockDefinition.GasExplosionNeededVolumeToReachMaxRadius / 40f) + volume);
		if (num <= 0.0)
		{
			num = 1.0;
		}
		return num;
	}

	private float CalculateGasExplosionDamage(float volume)
	{
		return volume * BlockDefinition.GasExplosionDamageMultiplier;
	}

	private void UpdateDamageEffect()
	{
		if (IsFunctional)
		{
			m_isEmptyDamageEffectStarted = false;
		}
		else if (FilledRatio <= 0.0 && !m_isEmptyDamageEffectStarted)
		{
			m_isEmptyDamageEffectStarted = true;
			StopDamageEffect();
			SetDamageEffect(show: true);
		}
	}

	private void ChangeStockpileMode(bool newStockpileMode)
	{
		MyMultiplayer.RaiseEvent(this, (MyGasTank x) => x.OnStockpileModeCallback, newStockpileMode);
		UpdateEmissivity();
	}

	[Event(null, 985)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void OnStockpileModeCallback(bool newStockpileMode)
	{
		IsStockpiling = newStockpileMode;
	}

	private void OnAutoRefillChanged()
	{
		if (Sync.IsServer && (bool)m_autoRefill && CanRefill())
		{
			RefillBottles();
		}
	}

	private void ChangeFillRatioAmount(double newFilledRatio)
	{
		MyMultiplayer.RaiseEvent(this, (MyGasTank x) => x.OnFilledRatioCallback, newFilledRatio);
	}

	[Event(null, 1004)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private void OnFilledRatioCallback(double newFilledRatio)
	{
		ChangeFilledRatio(newFilledRatio);
	}

	private void SendRefillRequest()
	{
		MyMultiplayer.RaiseEvent(this, (MyGasTank x) => x.OnRefillCallback);
	}

	[Event(null, 1015)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void OnRefillCallback()
	{
		RefillBottles();
	}
}
