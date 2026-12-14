using System;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Game.Entities;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.ObjectBuilders;
using VRage.Utils;

namespace SpaceEngineers.Game.EntityComponents.GameLogic;

[MyDefinitionType(typeof(MyObjectBuilder_FarmPlotLogicDefinition), null)]
public class MyFarmPlotLogicDefinition : MyComponentDefinitionBase
{
	public float PowerConsumption { get; private set; }

	public int SeedsRequired { get; private set; }

	public SerializableDefinitionId[] WhitelistedSeeds { get; private set; }

	public float PlantGrowthMinutes { get; private set; }

	public float PlantWaterConsumptionPerMinute { get; private set; }

	public MySoundPair ItemGatherSound { get; private set; }

	public MyMovementAnimationMapping ItemGatherCharacterAnimation { get; private set; }

	public MyStringHash ItemGatherParticleEffect { get; private set; }

	public MyStringHash ResourceSinkGroup { get; private set; }

	public SerializableDefinitionId ConsumedResourceId { get; private set; }

	public float DamagePerMinuteWithoutWater { get; private set; }

	public float HealthLossPerThreeSecondsInExtremeTemp { get; private set; }

	public float ParticleEffectScaling { get; private set; }

	public float ParticleEffectUpPositionShift { get; private set; }

	public bool ScaleParticleEffectByModelSize { get; private set; }

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_FarmPlotLogicDefinition myObjectBuilder_FarmPlotLogicDefinition = (MyObjectBuilder_FarmPlotLogicDefinition)builder;
		PowerConsumption = Math.Max(myObjectBuilder_FarmPlotLogicDefinition.PowerConsumption, 0f);
		SeedsRequired = Math.Max(1, myObjectBuilder_FarmPlotLogicDefinition.SeedsRequired);
		WhitelistedSeeds = myObjectBuilder_FarmPlotLogicDefinition.WhitelistedSeeds;
		PlantGrowthMinutes = Math.Max(myObjectBuilder_FarmPlotLogicDefinition.PlantGrowthMinutes, 0.1f);
		PlantWaterConsumptionPerMinute = Math.Max(myObjectBuilder_FarmPlotLogicDefinition.PlantWaterConsumptionPerMinute, 0f);
		ItemGatherSound = new MySoundPair(myObjectBuilder_FarmPlotLogicDefinition.ItemGatherSound);
		ItemGatherCharacterAnimation = myObjectBuilder_FarmPlotLogicDefinition.ItemGatherCharacterAnimation;
		ItemGatherParticleEffect = MyStringHash.GetOrCompute(myObjectBuilder_FarmPlotLogicDefinition.ItemGatherParticleEffect);
		ResourceSinkGroup = MyStringHash.GetOrCompute(myObjectBuilder_FarmPlotLogicDefinition.ResourceSinkGroup);
		ConsumedResourceId = myObjectBuilder_FarmPlotLogicDefinition.ConsumedResourceId;
		DamagePerMinuteWithoutWater = myObjectBuilder_FarmPlotLogicDefinition.DamagePerMinuteWithoutWater;
		HealthLossPerThreeSecondsInExtremeTemp = myObjectBuilder_FarmPlotLogicDefinition.HealthLossPerThreeSecondsInExtremeTemp;
		ParticleEffectScaling = myObjectBuilder_FarmPlotLogicDefinition.ParticleEffectScaling;
		ParticleEffectUpPositionShift = myObjectBuilder_FarmPlotLogicDefinition.ParticleEffectUpPositionShift;
		ScaleParticleEffectByModelSize = myObjectBuilder_FarmPlotLogicDefinition.ScaleParticleEffectByModelSize;
	}
}
