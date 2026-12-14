using System;
using System.Runtime.CompilerServices;
using System.Text;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens.ViewModels;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using SpaceEngineers.Game.Definitions;
using SpaceEngineers.Game.EntityComponents.Blocks;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Sync;
using VRage.Utils;
using VRageMath;

namespace SpaceEngineers.Game.EntityComponents.GameLogic;

[MyComponentType(typeof(MyFarmPlotLogic), typeof(Sandbox.ModAPI.IMyFarmPlotLogic), typeof(Sandbox.ModAPI.Ingame.IMyFarmPlotLogic))]
[MyEntityDependencyType(typeof(Sandbox.ModAPI.IMyFunctionalBlock))]
[MyComponentBuilder(typeof(MyObjectBuilder_FarmPlotLogic), true)]
public class MyFarmPlotLogic : MyUpdatingEntityComponent, Sandbox.ModAPI.IMyFarmPlotLogic, Sandbox.ModAPI.Ingame.IMyFarmPlotLogic, IMyFarmPlotLogicViewModel
{
	private enum CauseOfDeath
	{
		None,
		LowWater,
		TemperatureExposure,
		FarmPlotDamaged
	}

	private enum SubModelType
	{
		None,
		DeadPlant,
		GrowthStage
	}

	[Serializable]
	private struct SubModelInfo : IEquatable<SubModelInfo>
	{
		protected class SpaceEngineers_Game_EntityComponents_GameLogic_MyFarmPlotLogic<>SubModelInfo<>Type<>Accessor : IMemberAccessor<SubModelInfo, SubModelType>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref SubModelInfo owner, in SubModelType value)
			{
				owner.Type = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref SubModelInfo owner, out SubModelType value)
			{
				value = owner.Type;
			}
		}

		protected class SpaceEngineers_Game_EntityComponents_GameLogic_MyFarmPlotLogic<>SubModelInfo<>GrowthStageIndex<>Accessor : IMemberAccessor<SubModelInfo, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref SubModelInfo owner, in int value)
			{
				owner.GrowthStageIndex = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref SubModelInfo owner, out int value)
			{
				value = owner.GrowthStageIndex;
			}
		}

		public SubModelType Type;

		public int GrowthStageIndex;

		public bool Equals(SubModelInfo other)
		{
			if (Type == other.Type)
			{
				return GrowthStageIndex == other.GrowthStageIndex;
			}
			return false;
		}
	}

	protected sealed class PlantSeed_Server<>VRage_ObjectBuilders_SerializableDefinitionId : ICallSite<MyFarmPlotLogic, SerializableDefinitionId, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in SerializableDefinitionId itemDefinitionId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PlantSeed_Server(itemDefinitionId);
		}
	}

	protected sealed class PlantSeed_Server<>System_UInt32 : ICallSite<MyFarmPlotLogic, uint, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in uint itemId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PlantSeed_Server(itemId);
		}
	}

	protected sealed class PlantSeed_Result<>System_Boolean : ICallSite<MyFarmPlotLogic, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in bool success, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PlantSeed_Result(success);
		}
	}

	protected sealed class HarvestIntoPlayersInventory_Server<>System_Boolean : ICallSite<MyFarmPlotLogic, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in bool removeDeadPlant, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.HarvestIntoPlayersInventory_Server(removeDeadPlant);
		}
	}

	protected sealed class Harvest_Result<>System_Boolean#System_Int32 : ICallSite<MyFarmPlotLogic, bool, int, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in bool success, in int amount, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.Harvest_Result(success, amount);
		}
	}

	protected sealed class PlayHarvestSoundAndEffect<> : ICallSite<MyFarmPlotLogic, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PlayHarvestSoundAndEffect();
		}
	}

	protected sealed class ClearFarmPlot<>System_Boolean : ICallSite<MyFarmPlotLogic, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in bool playSoundAndEffect, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ClearFarmPlot(playSoundAndEffect);
		}
	}

	protected sealed class UpdateDetailedInfoLimitedBroadcast<> : ICallSite<MyFarmPlotLogic, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyFarmPlotLogic @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.UpdateDetailedInfoLimitedBroadcast();
		}
	}

	protected class m_causeOfDeathSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType causeOfDeathSync;
			ISyncType result = (causeOfDeathSync = new Sync<CauseOfDeath, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_causeOfDeathSync = (Sync<CauseOfDeath, SyncDirection.FromServer>)causeOfDeathSync;
			return result;
		}
	}

	protected class m_currentCropTypeSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentCropTypeSync;
			ISyncType result = (currentCropTypeSync = new Sync<string, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_currentCropTypeSync = (Sync<string, SyncDirection.FromServer>)currentCropTypeSync;
			return result;
		}
	}

	protected class m_growthProgressSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType growthProgressSync;
			ISyncType result = (growthProgressSync = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_growthProgressSync = (Sync<float, SyncDirection.FromServer>)growthProgressSync;
			return result;
		}
	}

	protected class m_growTimeSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType growTimeSync;
			ISyncType result = (growTimeSync = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_growTimeSync = (Sync<float, SyncDirection.FromServer>)growTimeSync;
			return result;
		}
	}

	protected class m_isPlantPlantedSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isPlantPlantedSync;
			ISyncType result = (isPlantPlantedSync = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_isPlantPlantedSync = (Sync<bool, SyncDirection.FromServer>)isPlantPlantedSync;
			return result;
		}
	}

	protected class m_subModelInfoSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType subModelInfoSync;
			ISyncType result = (subModelInfoSync = new Sync<SubModelInfo, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_subModelInfoSync = (Sync<SubModelInfo, SyncDirection.FromServer>)subModelInfoSync;
			return result;
		}
	}

	protected class m_outputItemAmountFromRangeSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType outputItemAmountFromRangeSync;
			ISyncType result = (outputItemAmountFromRangeSync = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_outputItemAmountFromRangeSync = (Sync<int, SyncDirection.FromServer>)outputItemAmountFromRangeSync;
			return result;
		}
	}

	protected class m_plantHealthSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType plantHealthSync;
			ISyncType result = (plantHealthSync = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_plantHealthSync = (Sync<float, SyncDirection.FromServer>)plantHealthSync;
			return result;
		}
	}

	protected class m_plantWaterConsumptionPerFrameSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType plantWaterConsumptionPerFrameSync;
			ISyncType result = (plantWaterConsumptionPerFrameSync = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_plantWaterConsumptionPerFrameSync = (Sync<float, SyncDirection.FromServer>)plantWaterConsumptionPerFrameSync;
			return result;
		}
	}

	protected class m_plantedSeedDefinitionIdSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType plantedSeedDefinitionIdSync;
			ISyncType result = (plantedSeedDefinitionIdSync = new Sync<string, SyncDirection.FromServer>(P_1, P_2));
			((MyFarmPlotLogic)P_0).m_plantedSeedDefinitionIdSync = (Sync<string, SyncDirection.FromServer>)plantedSeedDefinitionIdSync;
			return result;
		}
	}

	private readonly Sync<CauseOfDeath, SyncDirection.FromServer> m_causeOfDeathSync;

	private readonly Sync<string, SyncDirection.FromServer> m_currentCropTypeSync;

	private readonly Sync<float, SyncDirection.FromServer> m_growthProgressSync;

	private readonly Sync<float, SyncDirection.FromServer> m_growTimeSync;

	private readonly Sync<bool, SyncDirection.FromServer> m_isPlantPlantedSync;

	private readonly Sync<SubModelInfo, SyncDirection.FromServer> m_subModelInfoSync;

	private readonly Sync<int, SyncDirection.FromServer> m_outputItemAmountFromRangeSync;

	private readonly Sync<float, SyncDirection.FromServer> m_plantHealthSync;

	private readonly Sync<float, SyncDirection.FromServer> m_plantWaterConsumptionPerFrameSync;

	private readonly Sync<string, SyncDirection.FromServer> m_plantedSeedDefinitionIdSync;

	private MyFarmPlotLogicDefinition m_componentDefinition;

	private int m_currentGrowthStageIndex;

	private MyObjectBuilder_FarmPlotLogic m_deserializedBuilder;

	private MySeedItemDefinition m_plantedSeed;

	private float m_plantGrowthTimeRemainingInFrames;

	private MyResourceSinkComponent m_resourceSinkComponent;

	private Sandbox.ModAPI.IMyResourceStorageComponent m_resourceStorageComponent;

	private MySubModelComponent m_subModelComponent;

	private float WaterConsumptionPerFrame => m_componentDefinition.PlantWaterConsumptionPerMinute / 3600f * (float)AmountOfSeedsRequired;

	private float PlantGrowthTimeInFrames
	{
		get
		{
			if (m_componentDefinition != null)
			{
				return m_componentDefinition.PlantGrowthMinutes * 3600f * SeedGrowthTimeMultiplier;
			}
			return 0f;
		}
	}

	private float SeedGrowthTimeMultiplier => m_plantedSeed?.GrowthTimeMultiplier ?? 1f;

	private MyFunctionalBlock FunctionalBlock => Entity as MyFunctionalBlock;

	public override string ComponentTypeDebugString => "MyFarmPlotLogic";

	public bool IsAlive => m_plantHealthSync.Value > 0f;

	public bool IsPlantFullyGrown => m_growthProgressSync.Value == 100f;

	public bool IsPlantPlanted => m_plantedSeed != null;

	public bool IsHarvestable
	{
		get
		{
			if (IsPlantPlanted)
			{
				if (!IsPlantFullyGrown)
				{
					return !IsAlive;
				}
				return true;
			}
			return false;
		}
	}

	public MyDefinitionId OutputItem => m_plantedSeed?.OutputItemDefinitionId ?? default(SerializableDefinitionId);

	private string OutputItemName
	{
		get
		{
			if (!IsPlantPlanted)
			{
				return "";
			}
			return MyDefinitionManager.Static.GetDefinition(OutputItem).DisplayNameText;
		}
	}

	public int OutputItemAmount
	{
		get
		{
			if (!IsPlantPlanted)
			{
				return 0;
			}
			return ((m_plantHealthSync.Value == 100f) ? m_outputItemAmountFromRangeSync.Value : m_plantedSeed.MinimumOutput) * m_componentDefinition.SeedsRequired;
		}
	}

	public int AmountOfSeedsRequired => m_componentDefinition.SeedsRequired;

	private float PlantDamageWithoutWaterPerFrame => m_componentDefinition.DamagePerMinuteWithoutWater / 3600f;

	private float HealthLossPerFrameInExtremeTemp => m_componentDefinition.HealthLossPerThreeSecondsInExtremeTemp / 180f;

	public event Action<bool> OnPlantResult;

	public event Action<bool> OnHarvestResult;

	public MyFarmPlotLogic()
	{
		m_currentCropTypeSync.SetLocalValue("");
		m_plantedSeedDefinitionIdSync.SetLocalValue("");
	}

	public override void Init(MyComponentDefinitionBase definition)
	{
		base.Init(definition);
		m_componentDefinition = definition as MyFarmPlotLogicDefinition;
	}

	public override void OnAddedToContainer()
	{
		base.OnAddedToContainer();
		Container.TryGet<MySubModelComponent>(out m_subModelComponent);
		Container.TryGet<MyResourceSinkComponent>(out m_resourceSinkComponent);
		Container.TryGet<Sandbox.ModAPI.IMyResourceStorageComponent>(out m_resourceStorageComponent);
		if (m_deserializedBuilder != null)
		{
			bool flag = false;
			if (m_deserializedBuilder.PlantedSeedDefinitionId.HasValue)
			{
				flag = TrySetPlantSeed(m_deserializedBuilder.PlantedSeedDefinitionId.Value);
			}
			if (flag)
			{
				m_plantGrowthTimeRemainingInFrames = m_deserializedBuilder.PlantGrowthTimeRemainingInFrames;
				m_currentGrowthStageIndex = m_deserializedBuilder.CurrentGrowthStageIndex;
				if (Sync.IsServer)
				{
					m_currentCropTypeSync.Value = OutputItemName;
					m_isPlantPlantedSync.Value = true;
					m_outputItemAmountFromRangeSync.Value = m_deserializedBuilder.OutputItemAmountFromRange;
					m_plantHealthSync.Value = m_deserializedBuilder.PlantHealth;
					m_causeOfDeathSync.Value = (CauseOfDeath)m_deserializedBuilder.CauseOfDeath;
					m_growTimeSync.Value = m_deserializedBuilder.GrowTime;
					m_growthProgressSync.Value = (1f - m_plantGrowthTimeRemainingInFrames / PlantGrowthTimeInFrames) * 100f;
					m_plantedSeedDefinitionIdSync.Value = m_plantedSeed.Id.ToString();
				}
			}
		}
		MyResourceSinkInfo sinkData = new MyResourceSinkInfo
		{
			ResourceTypeId = MyResourceDistributorComponent.ElectricityId,
			MaxRequiredInput = m_componentDefinition.PowerConsumption,
			RequiredInputFunc = ComputeRequiredElectricityInput
		};
		if (m_resourceSinkComponent.AcceptedResources.Count == 0)
		{
			m_resourceSinkComponent.Init(m_componentDefinition.ResourceSinkGroup, sinkData, FunctionalBlock);
		}
		else
		{
			m_resourceSinkComponent.AddType(ref sinkData);
		}
		m_resourceSinkComponent.IsPoweredChanged += ResourceSinkComponent_OnIsPoweredChanged;
		m_resourceSinkComponent.Update();
		FunctionalBlock.EnabledChanged += FunctionalBlock_OnEnabledChanged;
		MyComponentStack componentStack = FunctionalBlock.SlimBlock.ComponentStack;
		componentStack.BuildIntegrityChanged = (Action<MyComponentStack, float, float>)Delegate.Combine(componentStack.BuildIntegrityChanged, new Action<MyComponentStack, float, float>(ComponentStack_OnBuildIntegrityChanged));
		FunctionalBlock.SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_OnIsFunctionalChanged;
		FunctionalBlock.GetIsWorking += FunctionalBlock_OnGetIsWorking;
		if (!Sync.IsDedicated)
		{
			MyFunctionalBlock functionalBlock = FunctionalBlock;
			functionalBlock.OnDetailedInfoUpdate = (Action<StringBuilder>)Delegate.Combine(functionalBlock.OnDetailedInfoUpdate, new Action<StringBuilder>(OnDetailedInfoUpdate));
		}
		FunctionalBlock.SetDetailedInfoDirty();
		if (Sync.IsServer)
		{
			Sandbox.ModAPI.IMyResourceStorageComponent resourceStorageComponent = m_resourceStorageComponent;
			resourceStorageComponent.FilledRatioChanged = (Action<Sandbox.ModAPI.IMyResourceStorageComponent, double, double>)Delegate.Combine(resourceStorageComponent.FilledRatioChanged, new Action<Sandbox.ModAPI.IMyResourceStorageComponent, double, double>(ResourceStorageComponent_OnFilledRatioChanged));
		}
		m_subModelInfoSync.ValueChanged += SubModelInfoSync_ValueChanged;
		m_plantedSeedDefinitionIdSync.ValueChanged += PlantedSeedDefinitionIdSync_OnValueChanged;
	}

	private void PlantedSeedDefinitionIdSync_OnValueChanged(SyncBase sync)
	{
		if (!Sync.IsDedicated)
		{
			if (string.IsNullOrWhiteSpace(m_plantedSeedDefinitionIdSync.Value))
			{
				m_plantedSeed = null;
			}
			else
			{
				TrySetPlantSeed(MyDefinitionId.Parse(m_plantedSeedDefinitionIdSync.Value));
			}
		}
	}

	private void SubModelInfoSync_ValueChanged(SyncBase obj)
	{
		if (m_subModelInfoSync.Value.Type == SubModelType.None)
		{
			m_subModelComponent.SetModel("");
		}
		else
		{
			if (m_plantedSeed == null)
			{
				return;
			}
			switch (m_subModelInfoSync.Value.Type)
			{
			case SubModelType.DeadPlant:
				m_subModelComponent.SetModel(m_plantedSeed.DeadPlantModelPath.String);
				break;
			case SubModelType.GrowthStage:
				if (m_subModelInfoSync.Value.GrowthStageIndex < m_plantedSeed.GrowthStages.Count && m_subModelInfoSync.Value.GrowthStageIndex >= 0)
				{
					m_subModelComponent.SetModel(m_plantedSeed.GrowthStages[m_subModelInfoSync.Value.GrowthStageIndex].ModelPath);
				}
				break;
			}
		}
	}

	public override void OnAddedToScene()
	{
		if (m_plantHealthSync.Value > 0f && m_plantedSeed != null)
		{
			if (Sync.IsServer)
			{
				m_isPlantPlantedSync.Value = true;
				NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
				m_subModelInfoSync.Value = new SubModelInfo
				{
					Type = SubModelType.GrowthStage,
					GrowthStageIndex = m_currentGrowthStageIndex
				};
			}
		}
		else if (m_plantedSeed != null && Sync.IsServer)
		{
			m_subModelInfoSync.Value = new SubModelInfo
			{
				Type = SubModelType.DeadPlant
			};
		}
		if (!Sync.IsDedicated)
		{
			if (!IsPlantPlanted)
			{
				m_subModelComponent.ClearModel(clearRotation: true);
			}
			FunctionalBlock.UpdateVisual();
		}
	}

	public override void OnBeforeRemovedFromContainer()
	{
		base.OnBeforeRemovedFromContainer();
		m_resourceSinkComponent.IsPoweredChanged -= ResourceSinkComponent_OnIsPoweredChanged;
		FunctionalBlock.EnabledChanged -= FunctionalBlock_OnEnabledChanged;
		MyComponentStack componentStack = FunctionalBlock.SlimBlock.ComponentStack;
		componentStack.BuildIntegrityChanged = (Action<MyComponentStack, float, float>)Delegate.Remove(componentStack.BuildIntegrityChanged, new Action<MyComponentStack, float, float>(ComponentStack_OnBuildIntegrityChanged));
		FunctionalBlock.SlimBlock.ComponentStack.IsFunctionalChanged -= ComponentStack_OnIsFunctionalChanged;
		FunctionalBlock.GetIsWorking -= FunctionalBlock_OnGetIsWorking;
		MyFunctionalBlock functionalBlock = FunctionalBlock;
		functionalBlock.OnDetailedInfoUpdate = (Action<StringBuilder>)Delegate.Remove(functionalBlock.OnDetailedInfoUpdate, new Action<StringBuilder>(OnDetailedInfoUpdate));
		Sandbox.ModAPI.IMyResourceStorageComponent resourceStorageComponent = m_resourceStorageComponent;
		resourceStorageComponent.FilledRatioChanged = (Action<Sandbox.ModAPI.IMyResourceStorageComponent, double, double>)Delegate.Remove(resourceStorageComponent.FilledRatioChanged, new Action<Sandbox.ModAPI.IMyResourceStorageComponent, double, double>(ResourceStorageComponent_OnFilledRatioChanged));
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (!Sync.IsServer)
		{
			return;
		}
		if (m_plantHealthSync.Value <= 0f)
		{
			NeedsUpdate &= ~MyEntityUpdateEnum.EACH_100TH_FRAME;
			m_subModelInfoSync.Value = new SubModelInfo
			{
				Type = SubModelType.DeadPlant
			};
			return;
		}
		MyTemperatureLevel myTemperatureLevel = MySectorWeatherComponent.TemperatureToLevel(GetTemperatureAtPlot());
		float num = WaterConsumptionPerFrame * m_plantedSeed.WaterConsumptionMultiplier;
		if (IsPlantFullyGrown)
		{
			num *= m_plantedSeed.FullyGrownWaterConsumptionMultiplier;
		}
		m_plantWaterConsumptionPerFrameSync.Value = num;
		double num2 = Math.Min(m_resourceStorageComponent.FilledRatio * (double)m_resourceStorageComponent.ResourceCapacity, num * 100f);
		double newFilledRatio = Math.Max(0.0, m_resourceStorageComponent.FilledRatio - num2 / (double)m_resourceStorageComponent.ResourceCapacity);
		m_resourceStorageComponent.ChangeFilledRatio(newFilledRatio, Sync.IsServer);
		bool flag = num2 != 0.0;
		if (!flag)
		{
			m_plantHealthSync.Value = Math.Max(0f, m_plantHealthSync.Value - PlantDamageWithoutWaterPerFrame * 100f);
			if (m_plantHealthSync.Value <= 0f)
			{
				m_causeOfDeathSync.Value = CauseOfDeath.LowWater;
			}
		}
		if (myTemperatureLevel == MyTemperatureLevel.ExtremeFreeze || myTemperatureLevel == MyTemperatureLevel.ExtremeHot)
		{
			m_plantHealthSync.Value = Math.Max(0f, m_plantHealthSync.Value - 100f * HealthLossPerFrameInExtremeTemp);
			if (m_plantHealthSync.Value <= 0f)
			{
				m_causeOfDeathSync.Value = CauseOfDeath.TemperatureExposure;
			}
		}
		else if ((m_plantHealthSync.Value != 100f) & flag)
		{
			float num3 = m_plantedSeed.HealthRecoveryRate / 3600f;
			float val = m_plantHealthSync.Value + 100f * num3;
			m_plantHealthSync.Value = Math.Min(100f, val);
		}
		if (!IsPlantFullyGrown & flag)
		{
			int currentModelIndex = GetCurrentModelIndex();
			m_plantGrowthTimeRemainingInFrames -= 100f;
			m_plantGrowthTimeRemainingInFrames = Math.Max(m_plantGrowthTimeRemainingInFrames, 0f);
			int currentModelIndex2 = GetCurrentModelIndex();
			m_growthProgressSync.Value = (1f - m_plantGrowthTimeRemainingInFrames / PlantGrowthTimeInFrames) * 100f;
			if (IsPlantFullyGrown)
			{
				m_outputItemAmountFromRangeSync.Value = MyRandom.Instance.Next(m_plantedSeed.MinimumOutput, m_plantedSeed.MaximumOutput);
				m_growTimeSync.Value += (100f - Math.Abs(m_plantGrowthTimeRemainingInFrames)) / 60f;
			}
			if (currentModelIndex != currentModelIndex2)
			{
				m_currentGrowthStageIndex = currentModelIndex2;
				m_subModelInfoSync.Value = new SubModelInfo
				{
					Type = SubModelType.GrowthStage,
					GrowthStageIndex = currentModelIndex2
				};
			}
		}
		if (m_plantHealthSync.Value > 0f && !IsPlantFullyGrown)
		{
			m_growTimeSync.Value += 1.6666666f;
		}
		OnDetailedInfoChanged();
	}

	private bool TrySetPlantSeed(MyDefinitionId definitionId)
	{
		if (MyDefinitionManager.Static.TryGetDefinition<MySeedItemDefinition>(definitionId, out var definition))
		{
			m_plantedSeed = definition;
			return true;
		}
		MyLog.Default.Warning($"Farm plot seed definition not found: {definitionId}. Plant will not be used.");
		return false;
	}

	private float GetTemperatureAtPlot()
	{
		Vector3D position = Entity.GetPosition();
		float temperatureInPoint = MySectorWeatherComponent.GetTemperatureInPoint(position);
		MyCubeGrid cubeGrid = FunctionalBlock.CubeGrid;
		if (cubeGrid?.GridSystems?.GasSystem == null)
		{
			return temperatureInPoint;
		}
		Vector3I gridPosition = cubeGrid.WorldToGridInteger(position);
		MyOxygenRoom oxygenRoomForCubeGridPosition = cubeGrid.GridSystems.GasSystem.GetOxygenRoomForCubeGridPosition(ref gridPosition);
		if (oxygenRoomForCubeGridPosition == null || !oxygenRoomForCubeGridPosition.IsAirtight)
		{
			return temperatureInPoint;
		}
		float amount = oxygenRoomForCubeGridPosition.OxygenLevel(cubeGrid.GridSize);
		return MathHelper.Lerp(temperatureInPoint, 0.5f, amount);
	}

	public void RequestRemovePlant(bool playEffects = true)
	{
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.ClearFarmPlot, playEffects);
	}

	public bool PlantSeed(MyDefinitionId seedItemDefinitionId)
	{
		if (!Sync.IsServer)
		{
			return false;
		}
		return PlantSeed_Internal(AmountOfSeedsRequired, seedItemDefinitionId);
	}

	public void RequestPlantSeed(IMyInventoryItem inventoryItem)
	{
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlantSeed_Server, inventoryItem.ItemId);
	}

	[Event(null, 412)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void PlantSeed_Server(SerializableDefinitionId itemDefinitionId)
	{
		EndpointId sender = MyEventContext.Current.Sender;
		MyInventory myInventory = MySession.Static.Players.GetPlayer(sender.Value)?.Character?.GetInventory();
		MyFixedPoint? amount = myInventory?.GetItemAmount(itemDefinitionId);
		if (!PlantSeed_Internal(amount, itemDefinitionId))
		{
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlantSeed_Result, arg2: false, sender);
			return;
		}
		myInventory?.RemoveItemsOfType(AmountOfSeedsRequired, itemDefinitionId);
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlantSeed_Result, arg2: true, sender);
	}

	[Event(null, 433)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void PlantSeed_Server(uint itemId)
	{
		EndpointId sender = MyEventContext.Current.Sender;
		MyInventory myInventory = MySession.Static.Players.GetPlayer(sender.Value)?.Character?.GetInventory();
		MyPhysicalInventoryItem? myPhysicalInventoryItem = myInventory?.GetItemByID(itemId);
		if (!PlantSeed_Internal(myPhysicalInventoryItem?.Amount, myPhysicalInventoryItem?.Content.GetId()))
		{
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlantSeed_Result, arg2: false, sender);
			return;
		}
		myInventory?.RemoveItems(itemId, AmountOfSeedsRequired);
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlantSeed_Result, arg2: true, sender);
	}

	private bool PlantSeed_Internal(MyFixedPoint? amount, MyDefinitionId? itemDefinitionId)
	{
		if (!Sync.IsServer || !itemDefinitionId.HasValue || !amount.HasValue || IsPlantPlanted)
		{
			return false;
		}
		if (!(MyDefinitionManager.Static.GetDefinition(itemDefinitionId.Value) is MySeedItemDefinition mySeedItemDefinition))
		{
			return false;
		}
		bool num = amount >= AmountOfSeedsRequired;
		bool flag = m_componentDefinition.WhitelistedSeeds != null && !m_componentDefinition.WhitelistedSeeds.Contains<SerializableDefinitionId>(mySeedItemDefinition.Id);
		if ((!num || !FunctionalBlock.IsFunctional) | flag)
		{
			return false;
		}
		m_plantedSeed = mySeedItemDefinition;
		m_plantedSeedDefinitionIdSync.Value = mySeedItemDefinition.Id.ToString();
		m_currentCropTypeSync.Value = OutputItemName;
		m_plantGrowthTimeRemainingInFrames = PlantGrowthTimeInFrames;
		m_subModelInfoSync.Value = new SubModelInfo
		{
			Type = SubModelType.GrowthStage,
			GrowthStageIndex = 0
		};
		m_plantHealthSync.Value = 100f;
		m_causeOfDeathSync.Value = CauseOfDeath.None;
		m_growthProgressSync.Value = 0f;
		m_growTimeSync.Value = 0f;
		m_isPlantPlantedSync.Value = true;
		NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
		return true;
	}

	[Event(null, 487)]
	[Reliable]
	[Client]
	private void PlantSeed_Result(bool success)
	{
		OnPlantResult?.Invoke(success);
	}

	public bool Harvest(IMyInventory inventory, bool removeDeadPlant)
	{
		if (!Sync.IsServer)
		{
			return false;
		}
		if (!IsAlive)
		{
			if (removeDeadPlant)
			{
				RemovePlant();
			}
			return true;
		}
		if (!IsPlantFullyGrown)
		{
			return false;
		}
		MyObjectBuilder_PhysicalObject myObjectBuilder_PhysicalObject = MyObjectBuilderSerializerKeen.CreateNewObject(OutputItem) as MyObjectBuilder_PhysicalObject;
		if (inventory.CanAddItemAmount(new MyPhysicalInventoryItem(OutputItemAmount, myObjectBuilder_PhysicalObject), OutputItemAmount))
		{
			inventory.AddItems(OutputItemAmount, myObjectBuilder_PhysicalObject);
			if (inventory.Owner is MyCubeBlock myCubeBlock)
			{
				ulong playerId = MySession.Static.Players.TryGetSteamId(myCubeBlock.OwnerId);
				CountHarvestedByCollectorIntoAnalytics(playerId, OutputItemAmount);
			}
			RemovePlant();
			return true;
		}
		return false;
	}

	public void RequestPlantSeed(MyDefinitionId seedItemDefinitionId)
	{
		MyMultiplayer.RaiseEvent(this, (Func<MyFarmPlotLogic, Action<SerializableDefinitionId>>)((MyFarmPlotLogic x) => x.PlantSeed_Server), (SerializableDefinitionId)seedItemDefinitionId, default(EndpointId));
	}

	public bool IsSeedItemWhitelisted(IMyInventoryItem item)
	{
		if (!(MyDefinitionManager.Static.GetDefinition(item.Content.GetId()) is MySeedItemDefinition mySeedItemDefinition))
		{
			return false;
		}
		if (m_componentDefinition.WhitelistedSeeds != null)
		{
			return m_componentDefinition.WhitelistedSeeds.Contains<SerializableDefinitionId>(mySeedItemDefinition.Id);
		}
		return true;
	}

	public void RequestHarvest(bool removeDeadPlant)
	{
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.HarvestIntoPlayersInventory_Server, removeDeadPlant);
	}

	[Event(null, 545)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void HarvestIntoPlayersInventory_Server(bool removeDeadPlant)
	{
		EndpointId sender = MyEventContext.Current.Sender;
		MyPlayer player = MySession.Static.Players.GetPlayer(sender.Value);
		if ((IsPlantPlanted && !IsAlive) & removeDeadPlant)
		{
			RemovePlant();
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.Harvest_Result, arg2: true, 0, sender);
			return;
		}
		if (player?.Character == null || !IsPlantFullyGrown || !IsAlive || !FunctionalBlock.IsFunctional)
		{
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.Harvest_Result, arg2: false, 0, sender);
			return;
		}
		MyInventory inventory = player.Character.GetInventory();
		MyObjectBuilder_PhysicalObject myObjectBuilder_PhysicalObject = MyObjectBuilderSerializerKeen.CreateNewObject(OutputItem) as MyObjectBuilder_PhysicalObject;
		if (((IMyInventory)inventory).CanAddItemAmount((IMyInventoryItem)new MyPhysicalInventoryItem(OutputItemAmount, myObjectBuilder_PhysicalObject), (MyFixedPoint)OutputItemAmount))
		{
			inventory.AddItems(OutputItemAmount, myObjectBuilder_PhysicalObject);
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.Harvest_Result, arg2: true, OutputItemAmount, sender);
			CountHarvestedIntoAnalytics(sender.Value, OutputItemAmount);
			RemovePlant();
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.Harvest_Result, arg2: false, 0, sender);
		}
	}

	[Event(null, 579)]
	[Reliable]
	[Client]
	private void Harvest_Result(bool success, int amount)
	{
		OnHarvestResult?.Invoke(success);
		MySession.Static.NumberHarvests++;
	}

	private void CountHarvestedIntoAnalytics(ulong playerId, int amount)
	{
		if (MySession.Static.NumberHarvestedItems.ContainsKey(playerId))
		{
			MySession.Static.NumberHarvestedItems[playerId] += amount;
		}
		else
		{
			MySession.Static.NumberHarvestedItems.Add(playerId, amount);
		}
	}

	private void CountHarvestedByCollectorIntoAnalytics(ulong playerId, int amount)
	{
		if (MySession.Static.NumberCollectorHarvestedItems.ContainsKey(playerId))
		{
			MySession.Static.NumberCollectorHarvestedItems[playerId] += amount;
		}
		else
		{
			MySession.Static.NumberCollectorHarvestedItems.Add(playerId, amount);
		}
	}

	public string GetDetailedInfoWithoutRequiredInput()
	{
		StringBuilder stringBuilder = new StringBuilder();
		UpdateDetailedInfo(stringBuilder, includeRequiredInput: false);
		return stringBuilder.ToString();
	}

	public bool RemovePlant(bool playSoundAndEffect = true)
	{
		if (!Sync.IsServer || !IsPlantPlanted)
		{
			return false;
		}
		ClearFarmPlot(playSoundAndEffect);
		return true;
	}

	[Event(null, 626)]
	[Reliable]
	[Broadcast]
	[Server]
	private void PlayHarvestSoundAndEffect()
	{
		if (Sync.IsDedicated)
		{
			return;
		}
		if (m_componentDefinition.ItemGatherSound != null && FunctionalBlock.SoundEmitter != null)
		{
			FunctionalBlock.SoundEmitter.PlaySound(m_componentDefinition.ItemGatherSound, stopPrevious: true);
		}
		string text = m_componentDefinition.ItemGatherParticleEffect.ToString();
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		MatrixD effectMatrix = (m_subModelComponent.SubModelOffset.HasValue ? m_subModelComponent.SubModelOffset.Value : Matrix.Identity) * FunctionalBlock.PositionComp.LocalMatrixRef;
		effectMatrix.Translation += effectMatrix.Up * m_componentDefinition.ParticleEffectUpPositionShift;
		Vector3D worldPosition = FunctionalBlock.PositionComp.WorldMatrixRef.Translation;
		if (MyParticlesManager.TryCreateParticleEffect(text, ref effectMatrix, ref worldPosition, FunctionalBlock.Render.ParentIDs[0], out var effect))
		{
			float num = m_componentDefinition.ParticleEffectScaling;
			if (m_componentDefinition.ScaleParticleEffectByModelSize)
			{
				num *= m_subModelComponent.ModelBoundingBox.Perimeter;
			}
			effect.UserScale = num;
		}
	}

	[Event(null, 653)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void ClearFarmPlot(bool playSoundAndEffect)
	{
		if (!IsPlantPlanted)
		{
			return;
		}
		m_plantedSeed = null;
		m_currentCropTypeSync.Value = "";
		m_plantGrowthTimeRemainingInFrames = 0f;
		m_subModelInfoSync.Value = new SubModelInfo
		{
			Type = SubModelType.None
		};
		m_plantHealthSync.Value = 0f;
		m_causeOfDeathSync.Value = CauseOfDeath.None;
		m_growthProgressSync.Value = 0f;
		m_growTimeSync.Value = 0f;
		m_isPlantPlantedSync.Value = false;
		m_currentGrowthStageIndex = 0;
		m_plantedSeedDefinitionIdSync.Value = "";
		NeedsUpdate &= ~MyEntityUpdateEnum.EACH_100TH_FRAME;
		if (playSoundAndEffect)
		{
			MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.PlayHarvestSoundAndEffect);
		}
	}

	private void OnDetailedInfoChanged()
	{
		MyMultiplayer.RaiseEvent(this, (MyFarmPlotLogic x) => x.UpdateDetailedInfoLimitedBroadcast);
	}

	[Event(null, 681)]
	[Reliable]
	[ServerInvoked]
	[BroadcastTerminalInfo]
	private void UpdateDetailedInfoLimitedBroadcast()
	{
		UpdateDetailedInfo();
	}

	private void UpdateDetailedInfo()
	{
		if (!Sync.IsDedicated)
		{
			FunctionalBlock.ClearDetailedInfo();
			UpdateDetailedInfo(FunctionalBlock.DetailedInfo);
			FunctionalBlock.RaisePropertiesChanged();
		}
	}

	private void OnDetailedInfoUpdate(StringBuilder info)
	{
		UpdateDetailedInfo(info);
	}

	private void UpdateDetailedInfo(StringBuilder detailedInfoBuilder, bool includeRequiredInput = true)
	{
		detailedInfoBuilder.Clear();
		if (includeRequiredInput)
		{
			detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
			MyValueFormatter.AppendWorkInBestUnit(m_resourceSinkComponent.MaxRequiredInputByType(MyResourceDistributorComponent.ElectricityId), detailedInfoBuilder);
			detailedInfoBuilder.Append("\n");
			detailedInfoBuilder.Append("\n");
		}
		detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CurrentCropType));
		detailedInfoBuilder.Append(string.IsNullOrWhiteSpace(m_currentCropTypeSync.Value) ? "None" : m_currentCropTypeSync.Value);
		detailedInfoBuilder.Append("\n");
		if (m_isPlantPlantedSync.Value && m_plantHealthSync.Value > 0f)
		{
			detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_GrowthProgress));
			detailedInfoBuilder.Append(MyValueFormatter.GetFormatedFloat(m_growthProgressSync.Value, 2));
			detailedInfoBuilder.Append("%\n");
		}
		if (m_isPlantPlantedSync.Value)
		{
			detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_GrowTime));
			MyValueFormatter.AppendTimeExact(MathHelper.RoundToInt(m_growTimeSync.Value), detailedInfoBuilder);
			detailedInfoBuilder.Append("\n");
		}
		if (m_isPlantPlantedSync.Value)
		{
			detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CropHealth));
			detailedInfoBuilder.Append(MyValueFormatter.GetFormatedFloat(m_plantHealthSync.Value, 2));
			detailedInfoBuilder.Append("%\n");
		}
		detailedInfoBuilder.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertyProperties_WaterLevel));
		if (m_resourceStorageComponent.FilledRatio == 0.0)
		{
			detailedInfoBuilder.Append((object?)MyTexts.Get(MySpaceTexts.BlockPropertyProperties_WaterLevel_Empty));
		}
		else if (m_resourceStorageComponent.FilledRatio < 0.5)
		{
			detailedInfoBuilder.Append((object?)MyTexts.Get(MySpaceTexts.BlockPropertyProperties_WaterLevel_Low));
		}
		else
		{
			detailedInfoBuilder.Append((object?)MyTexts.Get(MySpaceTexts.BlockPropertyProperties_WaterLevel_High));
		}
		detailedInfoBuilder.Append("\n");
		if (m_isPlantPlantedSync.Value && m_plantHealthSync.Value > 0f)
		{
			float num = m_plantWaterConsumptionPerFrameSync.Value * 3600f;
			detailedInfoBuilder.AppendFormat(MySpaceTexts.BlockPropertyProperties_WaterUsage, MyValueFormatter.GetFormatedFloat(num, 1));
			detailedInfoBuilder.Append("\n");
		}
		if (m_isPlantPlantedSync.Value && m_plantHealthSync.Value <= 0f && m_causeOfDeathSync.Value != CauseOfDeath.None)
		{
			StringBuilder arg = new StringBuilder();
			switch (m_causeOfDeathSync.Value)
			{
			case CauseOfDeath.LowWater:
				arg = MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CauseOfDeath_LowWater);
				break;
			case CauseOfDeath.TemperatureExposure:
				arg = MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CauseOfDeath_Exposure);
				break;
			case CauseOfDeath.FarmPlotDamaged:
				arg = MyTexts.Get(MySpaceTexts.BlockPropertyProperties_CauseOfDeath_Damaged);
				break;
			}
			detailedInfoBuilder.Append("\n");
			detailedInfoBuilder.AppendFormat(MySpaceTexts.BlockPropertyProperties_CauseOfDeath, arg);
			detailedInfoBuilder.Append("\n");
		}
	}

	private int GetCurrentModelIndex()
	{
		float num = (1f - m_plantGrowthTimeRemainingInFrames / PlantGrowthTimeInFrames) * 100f;
		GrowthStage growthStage = m_plantedSeed.GrowthStages[m_currentGrowthStageIndex];
		if (num < growthStage.MaxCompletionPercentage)
		{
			return m_currentGrowthStageIndex;
		}
		for (int i = m_currentGrowthStageIndex + 1; i < m_plantedSeed.GrowthStages.Count; i++)
		{
			GrowthStage growthStage2 = m_plantedSeed.GrowthStages[i];
			if (num <= growthStage2.MaxCompletionPercentage)
			{
				return i;
			}
		}
		return m_plantedSeed.GrowthStages.Count - 1;
	}

	private bool FunctionalBlock_OnGetIsWorking()
	{
		return m_resourceSinkComponent.IsPoweredByType(MyResourceDistributorComponent.ElectricityId);
	}

	private void ComponentStack_OnBuildIntegrityChanged(MyComponentStack myComponentStack, float oldIntegrity, float integrity)
	{
		KillPlantIfBlockNotFunctional();
	}

	private void ComponentStack_OnIsFunctionalChanged()
	{
		KillPlantIfBlockNotFunctional();
	}

	private void KillPlantIfBlockNotFunctional()
	{
		if (!FunctionalBlock.IsFunctional && m_plantedSeed != null)
		{
			if (Sync.IsServer)
			{
				m_plantHealthSync.Value = 0f;
				m_causeOfDeathSync.Value = CauseOfDeath.FarmPlotDamaged;
				m_subModelInfoSync.Value = new SubModelInfo
				{
					Type = SubModelType.DeadPlant
				};
				if (!FunctionalBlock.IsBuilt)
				{
					RemovePlant(playSoundAndEffect: false);
				}
			}
			m_plantGrowthTimeRemainingInFrames = 0f;
		}
		UpdateState();
	}

	private void FunctionalBlock_OnEnabledChanged(MyTerminalBlock block)
	{
		UpdateState();
	}

	private void UpdateState()
	{
		if (m_plantedSeed != null && FunctionalBlock.IsWorking && Sync.IsServer)
		{
			NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
		}
		m_resourceSinkComponent.Update();
	}

	private void ResourceSinkComponent_OnIsPoweredChanged()
	{
		FunctionalBlock.UpdateIsWorking();
		m_resourceSinkComponent.Update();
	}

	private float ComputeRequiredElectricityInput()
	{
		if (!FunctionalBlock.Enabled || !FunctionalBlock.IsFunctional)
		{
			return 0f;
		}
		return m_componentDefinition.PowerConsumption;
	}

	public override MyObjectBuilder_ComponentBase Serialize(bool copy = false)
	{
		MyObjectBuilder_FarmPlotLogic myObjectBuilder_FarmPlotLogic = base.Serialize(copy) as MyObjectBuilder_FarmPlotLogic;
		if (m_plantedSeed != null)
		{
			myObjectBuilder_FarmPlotLogic.PlantGrowthTimeRemainingInFrames = m_plantGrowthTimeRemainingInFrames;
			myObjectBuilder_FarmPlotLogic.PlantedSeedDefinitionId = m_plantedSeed.Id;
			myObjectBuilder_FarmPlotLogic.PlantHealth = m_plantHealthSync.Value;
			myObjectBuilder_FarmPlotLogic.CauseOfDeath = (int)m_causeOfDeathSync.Value;
			myObjectBuilder_FarmPlotLogic.GrowTime = m_growTimeSync.Value;
			myObjectBuilder_FarmPlotLogic.CurrentGrowthStageIndex = m_currentGrowthStageIndex;
			myObjectBuilder_FarmPlotLogic.OutputItemAmountFromRange = m_outputItemAmountFromRangeSync.Value;
		}
		return myObjectBuilder_FarmPlotLogic;
	}

	private void ResourceStorageComponent_OnFilledRatioChanged(Sandbox.ModAPI.IMyResourceStorageComponent component, double oldValue, double newValue)
	{
		OnDetailedInfoChanged();
	}

	public override void Deserialize(MyObjectBuilder_ComponentBase builder)
	{
		base.Deserialize(builder);
		m_deserializedBuilder = builder as MyObjectBuilder_FarmPlotLogic;
	}

	public override bool IsSerialized()
	{
		return true;
	}
}
