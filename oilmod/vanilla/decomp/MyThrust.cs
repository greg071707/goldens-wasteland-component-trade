using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Havok;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.Conveyors;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens.Terminal.Controls;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using Sandbox.RenderDirect.ActorComponents;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Components.Interfaces;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Interfaces;
using VRage.Game.Models;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.ModAPI;
using VRage.Network;
using VRage.Sync;
using VRage.Utils;
using VRageMath;
using VRageRender.Import;

namespace Sandbox.Game.Entities;

[MyCubeBlockType(typeof(MyObjectBuilder_Thrust))]
[MyTerminalInterface(new Type[]
{
	typeof(Sandbox.ModAPI.IMyThrust),
	typeof(Sandbox.ModAPI.Ingame.IMyThrust)
})]
public class MyThrust : MyFunctionalBlock, Sandbox.ModAPI.IMyThrust, Sandbox.ModAPI.Ingame.IMyThrust, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, IMyConveyorEndpointBlock
{
	protected class m_thrustOverride<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType thrustOverride;
			ISyncType result = (thrustOverride = new Sync<float, SyncDirection.BothWays>(P_1, P_2));
			((MyThrust)P_0).m_thrustOverride = (Sync<float, SyncDirection.BothWays>)thrustOverride;
			return result;
		}
	}

	private class Sandbox_Game_Entities_MyThrust<>Actor : IActivator, IActivator<MyThrust>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyThrust();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyThrust CreateInstance()
		{
			return new MyThrust();
		}

		MyThrust IActivator<MyThrust>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private static readonly uint TIMER_NORMAL_IN_FRAMES = 100u;

	private static readonly uint TIMER_TIER1_PLAYER_IN_FRAMES = 3600u;

	private static readonly uint TIMER_TIER1_DOUBLE_IN_FRAMES = 0u;

	private static readonly string NO_DAMAGE_DUMMY_NAME_END = "_nodamage";

	private float m_targetingTimeInFrames = TIMER_NORMAL_IN_FRAMES;

	private int m_update10TurnOffCounter;

	private bool m_damageAsyncRunning;

	private Vector3D m_particleLocalOffset = Vector3D.Zero;

	private MyParticleEffect m_landingEffect;

	private static int m_maxNumberLandingEffects = 10;

	private static int m_landingEffectCount = 0;

	private MyPhysics.HitInfo? m_lastHitInfo;

	private MyEntityThrustComponent m_thrustComponent;

	public float ThrustLengthRand;

	private float m_maxBillboardDistanceSquared;

	private bool m_propellerActive;

	private MyEntity m_propellerEntity;

	private bool m_flamesCalculate;

	private bool m_propellerCalculate;

	private float m_propellerMaxDistance;

	private static readonly ConcurrentDictionary<string, List<MyThrustFlameAnimator.FlameInfo>> m_flameCache = new ConcurrentDictionary<string, List<MyThrustFlameAnimator.FlameInfo>>();

	private ListReader<MyThrustFlameAnimator.FlameInfo> m_flames;

	private const int FRAME_DELAY = 100;

	private readonly List<HkBodyCollision> m_flameCollisionsList = new List<HkBodyCollision>();

	private float m_currentStrength;

	private bool m_renderNeedsUpdate;

	/// <summary>
	/// Overridden thrust percentage in range [0, 100]
	/// </summary>
	private readonly Sync<float, SyncDirection.BothWays> m_thrustOverride;

	private MyStringId m_flameLengthMaterialId;

	private MyStringId m_flamePointMaterialId;

	private static HashSet<HkShape> m_blockSet = new HashSet<HkShape>();

	private static List<VRage.ModAPI.IMyEntity> m_alreadyDamagedEntities = new List<VRage.ModAPI.IMyEntity>();

	private float m_thrustMultiplier = 1f;

	private float m_powerConsumptionMultiplier = 1f;

	private MyMultilineConveyorEndpoint m_conveyorEndpoint;

	public new MyThrustDefinition BlockDefinition { get; private set; }

	public new MyRenderComponentThrust Render
	{
		get
		{
			return base.Render as MyRenderComponentThrust;
		}
		set
		{
			base.Render = value;
		}
	}

	public MyFuelConverterInfo FuelConverterDefinition { get; private set; }

	public MyFlareDefinition Flares { get; private set; }

	public MyGasProperties FuelDefinition { get; private set; }

	public MyEntity Propeller => m_propellerEntity;

	/// <summary>
	/// Thrust force direction is opposite to thrust forward vector orientation
	/// </summary>
	public Vector3 ThrustForce => -ThrustForwardVector * (BlockDefinition.ForceMagnitude * m_thrustMultiplier);

	public float ThrustForceLength => BlockDefinition.ForceMagnitude * m_thrustMultiplier;

	/// <summary>
	/// Overridden thrust in Newtons
	/// </summary>
	public float ThrustOverride
	{
		get
		{
			return (float)m_thrustOverride * m_thrustMultiplier * BlockDefinition.ForceMagnitude * 0.01f;
		}
		set
		{
			float num = value / (m_thrustMultiplier * BlockDefinition.ForceMagnitude * 0.01f);
			if (float.IsInfinity(num) || float.IsNaN(num))
			{
				num = 0f;
			}
			m_thrustOverride.Value = MathHelper.Clamp(num, 0f, 100f);
		}
	}

	/// <summary>
	/// Returns ThrustOverride / ThrustForceLength. No division is actually needed after fraction simplification.
	/// </summary>
	public float ThrustOverrideOverForceLen => (float)m_thrustOverride * 0.01f;

	/// <summary>
	/// Whether this thrust is overriden.
	/// </summary>
	public bool IsOverridden => m_thrustOverride.Value > 0f;

	public Vector3I ThrustForwardVector => Base6Directions.GetIntVector(Orientation.Forward);

	public bool IsPowered
	{
		get
		{
			if (m_thrustComponent != null)
			{
				return m_thrustComponent.IsThrustPoweredByType(this, ref FuelDefinition.Id);
			}
			return false;
		}
	}

	public float MaxPowerConsumption => BlockDefinition.MaxPowerConsumption * m_powerConsumptionMultiplier;

	public float MinPowerConsumption => BlockDefinition.MinPowerConsumption * m_powerConsumptionMultiplier;

	private float MaxFuelConsumption => MaxPowerConsumption / (FuelDefinition.EnergyDensity * BlockDefinition.FuelConverter.Efficiency * 1000f);

	public float CurrentStrength
	{
		get
		{
			return m_currentStrength;
		}
		set
		{
			if (m_currentStrength != value)
			{
				float num = (float)Math.Round(((Sandbox.ModAPI.Ingame.IMyThrust)this).CurrentThrustPercentage, 1);
				m_currentStrength = value;
				InvokeRenderUpdate();
				float num2 = (float)Math.Round(((Sandbox.ModAPI.Ingame.IMyThrust)this).CurrentThrustPercentage, 1);
				if (num != num2)
				{
					ThrustChanged.InvokeIfNotNull(this, num, num2);
				}
			}
		}
	}

	public ListReader<MyThrustFlameAnimator.FlameInfo> Flames => m_flames;

	public int FlameGlareIndex { get; private set; }

	public MyStringId FlameLengthMaterial => m_flameLengthMaterialId;

	public MyStringId FlamePointMaterial => m_flamePointMaterialId;

	public float FlameDamageLengthScale => BlockDefinition.FlameDamageLengthScale;

	public override bool IsTieredUpdateSupported => true;

	public Vector3I GridThrustDirection
	{
		get
		{
			MyShipController myShipController = MySession.Static.ControlledEntity as MyShipController;
			if (myShipController == null)
			{
				myShipController = CubeGrid.GridSystems.ControlSystem.GetShipController()?.ControllableEntity as MyShipController;
			}
			if (myShipController != null)
			{
				myShipController.Orientation.GetQuaternion(out var result);
				return Vector3I.Transform(ThrustForwardVector, Quaternion.Inverse(result));
			}
			return Vector3I.Zero;
		}
	}

	float Sandbox.ModAPI.Ingame.IMyThrust.ThrustOverride
	{
		get
		{
			return ThrustOverride;
		}
		set
		{
			ThrustOverride = value;
		}
	}

	float Sandbox.ModAPI.Ingame.IMyThrust.ThrustOverridePercentage
	{
		get
		{
			return (float)m_thrustOverride / 100f;
		}
		set
		{
			m_thrustOverride.Value = MathHelper.Clamp(value, 0f, 1f) * 100f;
		}
	}

	float Sandbox.ModAPI.IMyThrust.ThrustMultiplier
	{
		get
		{
			return m_thrustMultiplier;
		}
		set
		{
			m_thrustMultiplier = value;
			if (m_thrustMultiplier < 0.01f)
			{
				m_thrustMultiplier = 0.01f;
			}
			if (m_thrustComponent != null)
			{
				m_thrustComponent.MarkDirty();
			}
		}
	}

	float Sandbox.ModAPI.IMyThrust.PowerConsumptionMultiplier
	{
		get
		{
			return m_powerConsumptionMultiplier;
		}
		set
		{
			m_powerConsumptionMultiplier = value;
			if (m_powerConsumptionMultiplier < 0.01f)
			{
				m_powerConsumptionMultiplier = 0.01f;
			}
			if (m_thrustComponent != null)
			{
				m_thrustComponent.MarkDirty();
			}
			SetDetailedInfoDirty();
			RaisePropertiesChanged();
		}
	}

	float Sandbox.ModAPI.Ingame.IMyThrust.MaxThrust => BlockDefinition.ForceMagnitude * m_thrustMultiplier;

	float Sandbox.ModAPI.Ingame.IMyThrust.MaxEffectiveThrust
	{
		get
		{
			if (m_thrustComponent == null)
			{
				return 0f;
			}
			return BlockDefinition.ForceMagnitude * m_thrustMultiplier * m_thrustComponent.GetLastThrustMultiplier(this);
		}
	}

	float Sandbox.ModAPI.Ingame.IMyThrust.CurrentThrust => CurrentStrength * BlockDefinition.ForceMagnitude * m_thrustMultiplier;

	float Sandbox.ModAPI.Ingame.IMyThrust.CurrentThrustPercentage => (float)Math.Round(((Sandbox.ModAPI.Ingame.IMyThrust)this).CurrentThrust / ((Sandbox.ModAPI.Ingame.IMyThrust)this).MaxThrust, 3) * 100f;

	Vector3I Sandbox.ModAPI.Ingame.IMyThrust.GridThrustDirection => GridThrustDirection;

	public IMyConveyorEndpoint ConveyorEndpoint => m_conveyorEndpoint;

	public event Action<MyThrust, float> ThrustOverrideChanged;

	public event Action<Sandbox.ModAPI.IMyThrust, float, float> ThrustChanged;

	event Action<Sandbox.ModAPI.IMyThrust, float> Sandbox.ModAPI.IMyThrust.ThrustOverrideChanged
	{
		add
		{
			ThrustOverrideChanged += GetDelegate(value);
		}
		remove
		{
			ThrustOverrideChanged -= GetDelegate(value);
		}
	}

	protected override bool CheckIsWorking()
	{
		if (IsPowered)
		{
			return base.CheckIsWorking();
		}
		return false;
	}

	public static void RandomizeFlameProperties(float strength, float flameScale, ref float thrustRadiusRand, ref float thrustLengthRand)
	{
		thrustRadiusRand = MyUtils.GetRandomFloat(0.9f, 1.1f);
	}

	public MyThrust()
	{
		AddDebugRenderComponent(new MyDebugRenderComponentThrust(this));
		m_thrustOverride.ValueChanged += (SyncBase x) =>
		{
			ThrustOverrideValueChanged();
		};
	}

	public override void InitComponents()
	{
		if (Render == null)
		{
			Render = new MyRenderComponentThrust();
		}
		base.InitComponents();
	}

	protected override void OnEnabledChanged()
	{
		base.OnEnabledChanged();
		if (Enabled)
		{
			m_thrustComponent?.ResourceSink(this)?.ClearAllData();
		}
	}

	protected override void CreateTerminalControls()
	{
		if (MyTerminalControlFactory.AreControlsCreated<MyThrust>())
		{
			return;
		}
		base.CreateTerminalControls();
		float threshold = 1f;
		MyTerminalControlSlider<MyThrust> myTerminalControlSlider = new MyTerminalControlSlider<MyThrust>("Override", MySpaceTexts.BlockPropertyTitle_ThrustOverride, MySpaceTexts.BlockPropertyDescription_ThrustOverride, isAutoscaleEnabled: true, isAutoEllipsisEnabled: true);
		myTerminalControlSlider.Getter = (MyThrust x) => (float)x.m_thrustOverride * x.BlockDefinition.ForceMagnitude * 0.01f;
		myTerminalControlSlider.Setter = (MyThrust x, float v) =>
		{
			x.m_thrustOverride.Value = ((v <= threshold) ? 0f : (v / x.BlockDefinition.ForceMagnitude * 100f));
			x.RaisePropertiesChanged();
		};
		myTerminalControlSlider.DefaultValue = 0f;
		myTerminalControlSlider.SetLimits((MyThrust x) => 0f, (MyThrust x) => x.BlockDefinition.ForceMagnitude);
		myTerminalControlSlider.EnableActions();
		myTerminalControlSlider.Writer = (MyThrust x, StringBuilder result) =>
		{
			if (x.ThrustOverride < 1f)
			{
				result.Append((object?)MyTexts.Get(MyCommonTexts.Disabled));
			}
			else
			{
				MyValueFormatter.AppendForceInBestUnit((x.m_thrustComponent != null) ? (x.ThrustOverride * x.m_thrustComponent.GetLastThrustMultiplier(x)) : 0f, result);
			}
		};
		MyTerminalControlFactory.AddControl(myTerminalControlSlider);
		MyTerminalControlFactory.AddAction(new MyTerminalAction<MyThrust>("SetOverride", MyTexts.Get(MySpaceTexts.BlockActionTitle_SetOverridePercentage), OnSetOverrideApplied, null, MyTerminalActionIcons.SET_VALUE)
		{
			DoUserParameterRequestWithItem = (IUserCustomizableTerminalAction item, Action<bool> action) =>
			{
				MyGuiSandbox.ShowSetValueActionDialog(item, action, 0f, 100f, 0f, "Ovr: {0}%", MySpaceTexts.BlockActionTitle_SetOverridePercentage);
			},
			ParameterDefinitions = { TerminalActionParameter.Get(string.Empty) }
		});
	}

	private static void OnSetOverrideApplied(MyThrust block, ListReader<TerminalActionParameter> parameters)
	{
		TerminalActionParameter terminalActionParameter = parameters.FirstOrDefault();
		if (!terminalActionParameter.IsEmpty && (terminalActionParameter.TypeCode == TypeCode.Single || terminalActionParameter.TypeCode == TypeCode.Double))
		{
			float num = MathHelper.Clamp((float)terminalActionParameter.Value, 0f, 100f);
			if (float.IsInfinity(num) || float.IsNaN(num))
			{
				num = 0f;
			}
			block.m_thrustOverride.Value = num;
		}
	}

	private void ThrustOverrideValueChanged()
	{
		ThrustOverrideChanged.InvokeIfNotNull(this, ThrustOverride);
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_Thrust myObjectBuilder_Thrust = (MyObjectBuilder_Thrust)base.GetObjectBuilderCubeBlock(copy);
		myObjectBuilder_Thrust.ThrustOverride = ThrustOverride;
		return myObjectBuilder_Thrust;
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		if (!cubeGrid.Components.TryGet<MyEntityThrustComponent>(out var component))
		{
			component = new MyThrusterBlockThrustComponent();
			component.Init();
			cubeGrid.Components.Add(component);
		}
		m_thrustComponent = component;
		BlockDefinition = (MyThrustDefinition)base.BlockDefinition;
		MyDefinitionId defId = default;
		if (!BlockDefinition.FuelConverter.FuelId.IsNull())
		{
			defId = BlockDefinition.FuelConverter.FuelId;
		}
		m_flameLengthMaterialId = MyStringId.GetOrCompute(BlockDefinition.FlameLengthMaterial);
		m_flamePointMaterialId = MyStringId.GetOrCompute(BlockDefinition.FlamePointMaterial);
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
		base.Init(objectBuilder, cubeGrid);
		NeedsWorldMatrix = false;
		InvalidateOnMove = false;
		m_thrustOverride.ValidateRange(0f, 100f);
		MyObjectBuilder_Thrust myObjectBuilder_Thrust = (MyObjectBuilder_Thrust)objectBuilder;
		m_thrustOverride.SetLocalValue(MathHelper.Clamp(myObjectBuilder_Thrust.ThrustOverride, 0f, BlockDefinition.ForceMagnitude) * 100f / BlockDefinition.ForceMagnitude);
		NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
		MyDefinitionId id = new MyDefinitionId(typeof(MyObjectBuilder_FlareDefinition), BlockDefinition.FlameFlare);
		MyFlareDefinition myFlareDefinition = MyDefinitionManager.Static.GetDefinition(id) as MyFlareDefinition;
		Flares = myFlareDefinition ?? new MyFlareDefinition();
		m_maxBillboardDistanceSquared = BlockDefinition.FlameVisibilityDistance * BlockDefinition.FlameVisibilityDistance;
		SetDetailedInfoDirty();
		RaisePropertiesChanged();
		FuelConverterDefinition = ((!MyFakes.ENABLE_HYDROGEN_FUEL) ? new MyFuelConverterInfo
		{
			Efficiency = 1f
		} : BlockDefinition.FuelConverter);
		SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
		IsWorkingChanged += CubeBlock_OnWorkingChanged;
		CreateUpdateTimer(GetTimerTime(0), MyTimerTypes.Frame100);
	}

	protected override void Components_ComponentAdded(Type t, IMyEntityComponentBase c)
	{
		base.Components_ComponentAdded(t, c);
		if (typeof(MyRenderComponentBase).IsAssignableFrom(t))
		{
			NeedsRenderUpdate();
		}
	}

	protected override void Components_ComponentRemoved(Type t, IMyEntityComponentBase c)
	{
		base.Components_ComponentRemoved(t, c);
		if (typeof(MyRenderComponentBase).IsAssignableFrom(t))
		{
			NeedsRenderUpdate();
		}
	}

	protected override MyEntitySubpart InstantiateSubpart(MyModelDummy subpartDummy, ref MyEntitySubpart.Data data)
	{
		MyEntitySubpart myEntitySubpart;
		if (InstantiateSubpartOverrideFunc == null)
		{
			myEntitySubpart = new MyRenderComponentThrust.PropellerSubpart();
		}
		else
		{
			myEntitySubpart = base.InstantiateSubpart(subpartDummy, ref data);
			myEntitySubpart.Render = new MyRenderComponentThrust.MyPropellerRenderComponent();
		}
		myEntitySubpart.NeedsWorldMatrix = false;
		return myEntitySubpart;
	}

	private bool LoadPropeller()
	{
		if (BlockDefinition.PropellerUse && BlockDefinition.PropellerEntity != null && Subparts.TryGetValue(BlockDefinition.PropellerEntity, out var value))
		{
			m_propellerEntity = value;
			m_propellerMaxDistance = BlockDefinition.PropellerMaxDistance * BlockDefinition.PropellerMaxDistance;
			return true;
		}
		return false;
	}

	public override void OnCubeGridChanged(MyCubeGrid oldGrid)
	{
		base.OnCubeGridChanged(oldGrid);
		InvokeRenderUpdate();
	}

	/// <summary>
	/// Dispatches batched thrust updates over multiple frames
	/// </summary>
	private void InvokeRenderUpdate()
	{
		if (!m_renderNeedsUpdate && !Sandbox.Engine.Platform.Game.IsDedicated)
		{
			NeedsRenderUpdate();
		}
	}

	private void NeedsRenderUpdate()
	{
		m_renderNeedsUpdate = true;
		NeedsUpdate |= MyEntityUpdateEnum.EACH_10TH_FRAME;
	}

	private void RenderUpdate()
	{
		MyRenderComponentThrust render = Render;
		if (render != null)
		{
			MyThrustDefinition blockDefinition = BlockDefinition;
			float currentStrength = m_currentStrength;
			render.UpdateFlameProperties(m_flamesCalculate && IsPowered, currentStrength);
			if (m_propellerActive)
			{
				float num = 0f;
				if (m_propellerCalculate)
				{
					num = ((currentStrength > 0f) ? blockDefinition.PropellerFullSpeed : blockDefinition.PropellerIdleSpeed);
				}
				render.UpdatePropellerSpeed(num * ((float)Math.PI * 2f) * -1f);
			}
		}
		m_renderNeedsUpdate = false;
	}

	public override void OnRegisteredToGridSystems()
	{
		base.OnRegisteredToGridSystems();
		if (!CubeGrid.Components.TryGet<MyEntityThrustComponent>(out var component))
		{
			component = new MyThrusterBlockThrustComponent();
			component.Init();
			CubeGrid.Components.Add(component);
		}
		m_thrustComponent = component;
		if (IsFunctional)
		{
			m_thrustComponent.Register(this, ThrustForwardVector, OnRegisteredToThrustComponent);
		}
		m_thrustComponent.DampenersEnabled = CubeGrid.DampenersEnabled;
	}

	public void ClearThrustComponent()
	{
		m_thrustComponent = null;
	}

	private bool OnRegisteredToThrustComponent()
	{
		MyResourceSinkComponent myResourceSinkComponent = m_thrustComponent.ResourceSink(this);
		myResourceSinkComponent.IsPoweredChanged += Sink_IsPoweredChanged;
		myResourceSinkComponent.Update();
		return true;
	}

	public override void OnUnregisteredFromGridSystems()
	{
		base.OnUnregisteredFromGridSystems();
		if (!CubeGrid.MarkedForClose && m_thrustComponent != null)
		{
			m_thrustComponent.ResourceSink(this).IsPoweredChanged -= Sink_IsPoweredChanged;
			if (m_thrustComponent.IsRegistered(this, ThrustForwardVector))
			{
				m_thrustComponent.Unregister(this, ThrustForwardVector);
			}
		}
	}

	public override void OnModelChange()
	{
		base.OnModelChange();
		LoadDummies();
	}

	public void Sink_IsPoweredChanged()
	{
		UpdateIsWorking();
		RenderUpdate();
	}

	public void CubeBlock_OnWorkingChanged(MyCubeBlock block)
	{
		if (m_landingEffect != null)
		{
			m_landingEffect.Stop(instant: false);
			m_landingEffect = null;
			m_landingEffectCount--;
		}
		bool flag = false;
		if (IsWorking)
		{
			flag = UpdateRenderDistance();
		}
		else
		{
			flag = m_flamesCalculate || m_propellerCalculate;
			m_flamesCalculate = false;
			m_propellerCalculate = false;
			CurrentStrength = 0f;
		}
		if (flag)
		{
			InvokeRenderUpdate();
		}
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		if (IsFunctional && (m_thrustComponent == null || !m_thrustComponent.IsRegistered(this, ThrustForwardVector)))
		{
			OnRegisteredToGridSystems();
		}
		else if (!IsFunctional && m_thrustComponent != null && m_thrustComponent.IsRegistered(this, ThrustForwardVector))
		{
			OnUnregisteredFromGridSystems();
		}
		if (CubeGrid.GridSystems.ResourceDistributor != null)
		{
			CubeGrid.GridSystems.ResourceDistributor.ConveyorSystem_OnPoweredChanged();
		}
	}

	private void LoadDummies()
	{
		MyModel model = Model;
		m_flames = m_flameCache.GetOrAdd(model.AssetName, model, (MyModel m, string _) =>
		{
			List<MyThrustFlameAnimator.FlameInfo> list = new List<MyThrustFlameAnimator.FlameInfo>();
			foreach (KeyValuePair<string, MyModelDummy> item in m.Dummies.OrderBy((KeyValuePair<string, MyModelDummy> s) => s.Key))
			{
				if (item.Key.StartsWith("thruster_flame", StringComparison.InvariantCultureIgnoreCase))
				{
					string text = item.Key.ToLower();
					list.Add(new MyThrustFlameAnimator.FlameInfo
					{
						Position = item.Value.Matrix.Translation,
						Direction = Vector3.Normalize(item.Value.Matrix.Forward),
						Radius = Math.Max(item.Value.Matrix.Scale.X, item.Value.Matrix.Scale.Y) * 0.5f,
						HasDamage = !text.EndsWith(NO_DAMAGE_DUMMY_NAME_END)
					});
					if (text.EndsWith("_glare"))
					{
						FlameGlareIndex = list.Count - 1;
					}
				}
			}
			return list;
		});
		if (BlockDefinition != null)
		{
			m_propellerActive = LoadPropeller();
		}
		Render?.UpdateFlameAnimatorData();
	}

	protected override void Closing()
	{
		if (m_landingEffect != null)
		{
			m_landingEffect.Stop(instant: false);
			m_landingEffect = null;
			m_landingEffectCount--;
		}
		base.Closing();
	}

	public override void GetTerminalName(StringBuilder result)
	{
		string directionString = GetDirectionString();
		if (directionString == null)
		{
			base.GetTerminalName(result);
		}
		else
		{
			result.Append(DisplayNameText).Append(" (").Append(directionString)
				.Append(") ");
		}
	}

	private void UpdateThrusterLenght()
	{
		if (!MySandboxGame.IsPaused)
		{
			ThrustLengthRand = CurrentStrength * 10f * MyUtils.GetRandomFloat(0.6f, 1f) * BlockDefinition.FlameLengthScale;
		}
	}

	public override void UpdateAfterSimulation10()
	{
		m_update10TurnOffCounter--;
		if (m_renderNeedsUpdate)
		{
			RenderUpdate();
		}
		else if (m_update10TurnOffCounter <= 0)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.EACH_10TH_FRAME;
			m_update10TurnOffCounter = 3;
		}
		UpdateThrusterLenght();
		base.UpdateAfterSimulation10();
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		ThrustParticlesPositionUpdate();
	}

	public override void UpdateBeforeSimulation100()
	{
		base.UpdateBeforeSimulation100();
		ThrustParticles();
	}

	private void ThrustParticles()
	{
		if (!IsWorking || Sync.IsDedicated)
		{
			return;
		}
		GetLocalMatrix(out var localMatrix);
		Vector3 translation = localMatrix.Translation;
		_ = CubeGrid.GridScale;
		foreach (MyThrustFlameAnimator.FlameInfo flame in Flames)
		{
			Vector3D normal = Vector3D.TransformNormal(flame.Direction, (MatrixD)localMatrix);
			Vector3D position = Vector3D.TransformNormal(flame.Position, (MatrixD)localMatrix) + translation;
			position = Vector3D.Transform(position, CubeGrid.WorldMatrix);
			normal = Vector3D.TransformNormal(normal, CubeGrid.WorldMatrix);
			m_lastHitInfo = ((ThrustLengthRand <= 1E-05f) ? ((MyPhysics.HitInfo?)null) : MyPhysics.CastRay(position, position + normal * ThrustLengthRand * 2.5 * flame.Radius, 15));
			MyEntity myEntity = (m_lastHitInfo.HasValue ? (m_lastHitInfo.Value.HkHitInfo.GetHitEntity() as MyEntity) : null);
			bool flag = false;
			string effectName = "Landing_Jet_Ground";
			if (myEntity != null)
			{
				if (myEntity is MyVoxelPhysics || myEntity is MyVoxelMap)
				{
					flag = true;
					effectName = "Landing_Jet_Ground";
					MyVoxelBase myVoxelBase = null;
					if (myEntity is MyVoxelPhysics)
					{
						myVoxelBase = (myEntity as MyVoxelPhysics).RootVoxel;
						effectName = "Landing_Jet_Ground";
					}
					else
					{
						myVoxelBase = myEntity as MyVoxelMap;
						effectName = "Landing_Jet_Ground_Dust";
					}
					Vector3D worldPosition = m_lastHitInfo.Value.Position;
					MyVoxelMaterialDefinition materialAt = myVoxelBase.GetMaterialAt(ref worldPosition);
					if (materialAt != null && !string.IsNullOrEmpty(materialAt.LandingEffect))
					{
						effectName = materialAt.LandingEffect;
					}
				}
				else if (myEntity.GetTopMostParent() is MyCubeGrid && myEntity.GetTopMostParent() != GetTopMostParent())
				{
					flag = true;
					effectName = ((CubeGrid.GridSizeEnum != MyCubeSize.Large) ? "Landing_Jet_Grid_Small" : "Landing_Jet_Grid_Large");
				}
			}
			if (!flag)
			{
				if (m_landingEffect != null)
				{
					m_landingEffect.Stop(instant: false);
					m_landingEffect = null;
					m_landingEffectCount--;
					NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
				}
			}
			else if (m_landingEffect == null)
			{
				MatrixD effectMatrix = MatrixD.CreateFromTransformScale(Quaternion.CreateFromForwardUp(-m_lastHitInfo.Value.HkHitInfo.Normal, Vector3.CalculatePerpendicularVector(m_lastHitInfo.Value.HkHitInfo.Normal)), m_lastHitInfo.Value.Position, Vector3D.One);
				Vector3D worldPosition2 = effectMatrix.Translation;
				if (m_landingEffectCount < m_maxNumberLandingEffects && MyParticlesManager.TryCreateParticleEffect(effectName, ref effectMatrix, ref worldPosition2, uint.MaxValue, out m_landingEffect))
				{
					m_landingEffectCount++;
					m_landingEffect.UserScale = CubeGrid.GridSize;
					if (!Sandbox.Engine.Platform.Game.IsDedicated)
					{
						NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
					}
				}
			}
			else if (m_lastHitInfo.HasValue)
			{
				m_particleLocalOffset = Vector3D.Transform(m_lastHitInfo.Value.Position, PositionComp.WorldMatrixInvScaled);
			}
		}
	}

	private void ThrustParticlesPositionUpdate()
	{
		if (m_landingEffect != null)
		{
			Vector3D trans = Vector3D.Transform(m_particleLocalOffset, WorldMatrix);
			m_landingEffect.SetTranslation(ref trans);
		}
	}

	private void ThrustDamageAsync(uint dmgTimeMultiplier)
	{
		if (m_damageAsyncRunning || m_flames.Count <= 0 || !MySession.Static.ThrusterDamage || !IsWorking || !CubeGrid.InScene || CubeGrid.Physics == null || !CubeGrid.Physics.Enabled || !Sync.IsServer || (CurrentStrength == 0f && !MyFakes.INACTIVE_THRUSTER_DMG) || !MyFakes.INACTIVE_THRUSTER_DMG)
		{
			return;
		}
		m_damageAsyncRunning = true;
		foreach (MyThrustFlameAnimator.FlameInfo flame in m_flames)
		{
			if (flame.HasDamage)
			{
				MatrixD matrixWorld = WorldMatrix;
				LineD damageCapsuleLine = GetDamageCapsuleLine(flame, ref matrixWorld);
				ThrustDamageShapeCast(damageCapsuleLine, flame, m_flameCollisionsList);
				ThrustDamageDealDamage(flame, m_flameCollisionsList, dmgTimeMultiplier);
			}
		}
		m_damageAsyncRunning = false;
	}

	/// <summary>
	/// Find entities colliding with the flame.
	/// Shapecast is done as a task on parallel thread.
	/// </summary>
	private void ThrustDamageShapeCast(LineD damageLine, MyThrustFlameAnimator.FlameInfo flameInfo, List<HkBodyCollision> outFlameCollisionsList)
	{
		HkShape shape = ((damageLine.Length == 0.0) ? ((HkShape)new HkSphereShape(flameInfo.Radius * BlockDefinition.FlameDamageLengthScale)) : ((HkShape)new HkCapsuleShape(Vector3.Zero, damageLine.To - damageLine.From, flameInfo.Radius * BlockDefinition.FlameDamageLengthScale)));
		MyPhysics.GetPenetrationsShape(shape, ref damageLine.From, ref Quaternion.Identity, outFlameCollisionsList, 15);
		shape.RemoveReference();
	}

	/// <summary>
	/// Deal the damage to the colliding entities (given through parameter).
	/// Damage dealing is done on the update thread.
	/// </summary>
	private void ThrustDamageDealDamage(MyThrustFlameAnimator.FlameInfo flameInfo, List<HkBodyCollision> flameCollisionsList, uint dmgTimeMultiplier)
	{
		using (MyUtils.ReuseCollection(ref m_blockSet))
		{
			using (MyUtils.ReuseCollection(ref m_alreadyDamagedEntities))
			{
				foreach (HkBodyCollision flameCollisions in flameCollisionsList)
				{
					if (flameCollisions.GetCollisionEntity() is MyCubeGrid myCubeGrid)
					{
						m_blockSet.Add(myCubeGrid.Physics.RigidBody.GetShape().GetContainer().GetShape(flameCollisions.ShapeKey));
					}
				}
				foreach (HkBodyCollision flameCollisions2 in flameCollisionsList)
				{
					VRage.ModAPI.IMyEntity myEntity = flameCollisions2.GetCollisionEntity();
					if (myEntity == null || myEntity.Equals(this))
					{
						continue;
					}
					if (!(myEntity is MyCharacter))
					{
						myEntity = myEntity.GetTopMostParent();
					}
					if (m_alreadyDamagedEntities.Contains(myEntity))
					{
						continue;
					}
					m_alreadyDamagedEntities.Add(myEntity);
					if (myEntity is IMyDestroyableObject)
					{
						(myEntity as IMyDestroyableObject).DoDamage(flameInfo.Radius * BlockDefinition.FlameDamage * (float)dmgTimeMultiplier, MyDamageType.Thruster, sync: true, null, EntityId, 0L);
					}
					else if (myEntity is MyCubeGrid)
					{
						MyCubeGrid myCubeGrid2 = myEntity as MyCubeGrid;
						if (myCubeGrid2.BlocksDestructionEnabled && !myCubeGrid2.IsPreview)
						{
							MatrixD matrixWorld = WorldMatrix;
							LineD damageCapsuleLine = GetDamageCapsuleLine(flameInfo, ref matrixWorld);
							DamageGrid(flameInfo, damageCapsuleLine, myCubeGrid2, m_blockSet, dmgTimeMultiplier);
						}
					}
				}
			}
		}
		flameCollisionsList.Clear();
	}

	private void DamageGrid(MyThrustFlameAnimator.FlameInfo flameInfo, LineD l, MyCubeGrid grid, HashSet<HkShape> shapes, uint dmgTimeMultiplier)
	{
		float num = flameInfo.Radius * BlockDefinition.FlameDamageLengthScale;
		Vector3 vector = new Vector3(num, num, l.Length * 0.5);
		MatrixD boxTransform = WorldMatrix;
		boxTransform.Translation = (l.To - l.From) * 0.5 + l.From;
		BoundingBoxD box = new BoundingBoxD(-vector, vector);
		new MyOrientedBoundingBoxD(box, boxTransform);
		List<MySlimBlock> list = new List<MySlimBlock>();
		grid.GetBlocksIntersectingOBB(in box, in boxTransform, list);
		foreach (MySlimBlock item in list)
		{
			if (item == SlimBlock || item == null || (CubeGrid.GridSizeEnum != MyCubeSize.Large && !((double)item.BlockDefinition.DeformationRatio > 0.25)))
			{
				continue;
			}
			List<HkShape> shapesFromPosition = item.CubeGrid.GetShapesFromPosition(item.Min);
			if (shapesFromPosition == null)
			{
				continue;
			}
			foreach (HkShape item2 in shapesFromPosition)
			{
				if (shapes.Contains(item2))
				{
					item.DoDamage((float)dmgTimeMultiplier * BlockDefinition.FlameDamage, MyDamageType.Thruster, sync: true, null, EntityId, 0L);
				}
			}
		}
	}

	public LineD GetDamageCapsuleLine(MyThrustFlameAnimator.FlameInfo info, ref MatrixD matrixWorld)
	{
		Vector3D vector3D = Vector3D.Transform(info.Position, matrixWorld);
		Vector3D vector3D2 = Vector3.TransformNormal(info.Direction, matrixWorld);
		float num = ThrustLengthRand * info.Radius * 0.5f;
		num *= BlockDefinition.FlameDamageLengthScale;
		if (num > info.Radius)
		{
			return new LineD(vector3D, vector3D + vector3D2 * (2f * num - info.Radius), 2f * num - info.Radius);
		}
		LineD result = new LineD(vector3D + vector3D2 * num, vector3D + vector3D2 * num, 0.0);
		result.Direction = vector3D2;
		return result;
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		UpdateThrusterLenght();
		UpdateIsWorking();
		if (IsWorking)
		{
			UpdateSoundState();
			if (UpdateRenderDistance())
			{
				RenderUpdate();
			}
		}
	}

	private bool UpdateRenderDistance()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			return false;
		}
		bool result = false;
		double num = Vector3D.DistanceSquared(MySector.MainCamera.Position, PositionComp.GetPosition());
		bool flag = num < (double)m_maxBillboardDistanceSquared;
		if (flag != m_flamesCalculate)
		{
			result = true;
			m_flamesCalculate = flag;
		}
		if (m_propellerActive)
		{
			bool flag2 = num < (double)m_propellerMaxDistance;
			if (flag2 != m_propellerCalculate)
			{
				result = true;
				m_propellerCalculate = flag2;
			}
		}
		return result;
	}

	private void UpdateSoundState()
	{
		if (m_soundEmitter == null)
		{
			return;
		}
		if (CurrentStrength > 0.1f)
		{
			if (!m_soundEmitter.IsPlaying)
			{
				m_soundEmitter.PlaySound(BlockDefinition.PrimarySound, stopPrevious: true);
			}
		}
		else if (m_soundEmitter.IsPlaying)
		{
			m_soundEmitter.StopSound(forced: false);
		}
		if (m_soundEmitter.Sound != null && m_soundEmitter.Sound.IsPlaying)
		{
			float semitones = 8f * (CurrentStrength - 0.5f * MyConstants.MAX_THRUST) / MyConstants.MAX_THRUST;
			m_soundEmitter.Sound.FrequencyRatio = MyAudio.Static.SemitonesToFrequencyRatio(semitones);
		}
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.AppendFormat("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		if (FuelDefinition.Id.SubtypeName == "Electricity")
		{
			MyValueFormatter.AppendWorkInBestUnit(MaxPowerConsumption, detailedInfo);
		}
		else
		{
			MyValueFormatter.AppendVolumeInBestUnit(MaxFuelConsumption, detailedInfo);
		}
		detailedInfo.AppendFormat("\n");
	}

	private string GetDirectionString()
	{
		Vector3I gridThrustDirection = GridThrustDirection;
		if (gridThrustDirection != Vector3I.Zero)
		{
			if (gridThrustDirection.X == 1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Left);
			}
			if (gridThrustDirection.X == -1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Right);
			}
			if (gridThrustDirection.Y == 1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Down);
			}
			if (gridThrustDirection.Y == -1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Up);
			}
			if (gridThrustDirection.Z == 1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Forward);
			}
			if (gridThrustDirection.Z == -1)
			{
				return MyTexts.GetString(MyCommonTexts.Thrust_Back);
			}
		}
		return null;
	}

	public static Action<MyThrust, float> GetDelegate(Action<Sandbox.ModAPI.IMyThrust, float> value)
	{
		return (Action<MyThrust, float>)Delegate.CreateDelegate(typeof(Action<MyThrust, float>), value.Target, value.Method);
	}

	public void InitializeConveyorEndpoint()
	{
		m_conveyorEndpoint = new MyMultilineConveyorEndpoint(this);
	}

	public override void DoUpdateTimerTick()
	{
		base.DoUpdateTimerTick();
		uint framesFromLastTrigger = GetFramesFromLastTrigger();
		ThrustDamageAsync(framesFromLastTrigger);
	}

	public override bool GetTimerEnabledState()
	{
		if (Enabled)
		{
			return IsWorking;
		}
		return false;
	}

	protected override void TiersChanged()
	{
		MyUpdateTiersPlayerPresence playerPresenceTier = CubeGrid.PlayerPresenceTier;
		MyUpdateTiersGridPresence gridPresenceTier = CubeGrid.GridPresenceTier;
		switch (playerPresenceTier)
		{
		case MyUpdateTiersPlayerPresence.Normal:
			ChangeTimerTick(GetTimerTime(0));
			return;
		case MyUpdateTiersPlayerPresence.Tier1:
		case MyUpdateTiersPlayerPresence.Tier2:
			switch (gridPresenceTier)
			{
			case MyUpdateTiersGridPresence.Normal:
				ChangeTimerTick(GetTimerTime(1));
				return;
			case MyUpdateTiersGridPresence.Tier1:
				ChangeTimerTick(GetTimerTime(2));
				return;
			}
			break;
		}
		ChangeTimerTick(GetTimerTime(0));
	}

	protected override uint GetDefaultTimeForUpdateTimer(int index)
	{
		return index switch
		{
			0 => TIMER_NORMAL_IN_FRAMES, 
			1 => TIMER_TIER1_PLAYER_IN_FRAMES, 
			2 => TIMER_TIER1_DOUBLE_IN_FRAMES, 
			_ => 0u, 
		};
	}

	public PullInformation GetPullInformation()
	{
		return null;
	}

	public PullInformation GetPushInformation()
	{
		return null;
	}

	public bool AllowSelfPulling()
	{
		return false;
	}
}
