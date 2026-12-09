using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
using VRage.Data;
using VRage.Game;
using VRage.Game.ObjectBuilders.Definitions.SessionComponents;
using VRage.Network;
using VRage.ObjectBuilder;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Common.ObjectBuilders.Definitions;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("SpaceEngineers.ObjectBuilders.XmlSerializers")]
public class MyObjectBuilder_ReactorDefinition : MyObjectBuilder_FueledPowerProducerDefinition
{
	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>InventorySize<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, Vector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in Vector3 value)
		{
			owner.InventorySize = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out Vector3 value)
		{
			value = owner.InventorySize;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>FuelId<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableDefinitionId? value)
		{
			owner.FuelId = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableDefinitionId? value)
		{
			value = owner.FuelId;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>InventoryFillFactorMin<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			owner.InventoryFillFactorMin = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			value = owner.InventoryFillFactorMin;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>InventoryFillFactorMax<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			owner.InventoryFillFactorMax = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			value = owner.InventoryFillFactorMax;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>FuelPullAmountFromConveyorInMinutes<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			owner.FuelPullAmountFromConveyorInMinutes = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			value = owner.FuelPullAmountFromConveyorInMinutes;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>InventoryConstraintIcon<>Accessor : IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			owner.InventoryConstraintIcon = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			value = owner.InventoryConstraintIcon;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>FuelProductionToCapacityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_FueledPowerProducerDefinition<>FuelProductionToCapacityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>FuelInfos<>Accessor : VRage_Game_MyObjectBuilder_FueledPowerProducerDefinition<>FuelInfos<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, List<FuelInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in List<FuelInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out List<FuelInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>ResourceSinkGroup<>Accessor : VRage_Game_MyObjectBuilder_FueledPowerProducerDefinition<>ResourceSinkGroup<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FueledPowerProducerDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>ResourceSourceGroup<>Accessor : VRage_Game_MyObjectBuilder_PowerProducerDefinition<>ResourceSourceGroup<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PowerProducerDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PowerProducerDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MaxPowerOutput<>Accessor : VRage_Game_MyObjectBuilder_PowerProducerDefinition<>MaxPowerOutput<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PowerProducerDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PowerProducerDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>ScreenAreas<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlockDefinition<>ScreenAreas<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, List<ScreenArea>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in List<ScreenArea> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out List<ScreenArea> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>VoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>VoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, VoxelPlacementOverride?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in VoxelPlacementOverride? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out VoxelPlacementOverride? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>SingleBlockGridVoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SingleBlockGridVoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, VoxelPlacementSettings?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in VoxelPlacementSettings? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out VoxelPlacementSettings? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>SilenceableByShipSoundSystem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SilenceableByShipSoundSystem<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>CubeSize<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeSize<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyCubeSize>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyCubeSize value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyCubeSize value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BlockTopology<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockTopology<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyBlockTopology>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyBlockTopology value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyBlockTopology value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Size<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Size<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>ModelOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ModelOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>CubeDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, PatternDefinition>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in PatternDefinition value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out PatternDefinition value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Components<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Components<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, CubeBlockComponent[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in CubeBlockComponent[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out CubeBlockComponent[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Effects<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Effects<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, CubeBlockEffectBase[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in CubeBlockEffectBase[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out CubeBlockEffectBase[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>CriticalComponent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CriticalComponent<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, CriticalPart>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in CriticalPart value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out CriticalPart value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MountPoints<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MountPoints<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MountPoint[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MountPoint[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MountPoint[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Variants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Variants<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, Variant[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in Variant[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out Variant[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>EntityComponents<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EntityComponents<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, EntityComponentDefinition[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in EntityComponentDefinition[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out EntityComponentDefinition[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PhysicsOption<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PhysicsOption<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyPhysicsOption>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyPhysicsOption value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyPhysicsOption value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BuildProgressModels<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressModels<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, List<BuildProgressModel>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in List<BuildProgressModel> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out List<BuildProgressModel> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BlockPairName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockPairName<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Center<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Center<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MirroringX<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringX<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MirroringY<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringY<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MirroringZ<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringZ<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>EdgeType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EdgeType<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BuildTimeSeconds<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildTimeSeconds<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DisassembleRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DisassembleRatio<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AutorotateMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AutorotateMode<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyAutorotateMode>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyAutorotateMode value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyAutorotateMode value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MirroringBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringBlock<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>UseModelIntersection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseModelIntersection<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PrimarySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PrimarySound<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>ActionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ActionSound<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BuildType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildType<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BuildMaterial<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>NavigationDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NavigationDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>GuiVisible<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GuiVisible<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BlockVariants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockVariants<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Direction<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Direction<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyBlockDirection>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyBlockDirection value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyBlockDirection value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Rotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Rotation<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyBlockRotation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyBlockRotation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyBlockRotation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>GeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>GeneratedBlockType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlockType<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Mirrored<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Mirrored<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamageEffectId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectId<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DestroyEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffect<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DestroySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroySound<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Skeleton<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Skeleton<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, List<BoneInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in List<BoneInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out List<BoneInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>RandomRotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>RandomRotation<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>IsAirTight<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsAirTight<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>IsStandAlone<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsStandAlone<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>HasPhysics<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>HasPhysics<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>UseNeighbourOxygenRooms<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseNeighbourOxygenRooms<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Points<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Points<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MaxIntegrity<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MaxIntegrity<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamagedSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamagedSound<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>EmissiveColorPreset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EmissiveColorPreset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>GeneralDamageMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneralDamageMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamageEffectName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectName<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>UsesDeformation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UsesDeformation<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DestroyEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PCU<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PCU<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PlaceDecals<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PlaceDecals<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DepressurizationEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DepressurizationEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>TieredUpdateTimes<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TieredUpdateTimes<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MySerializableList<uint>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MySerializableList<uint> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MySerializableList<uint> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>TargetingGroups<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TargetingGroups<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PriorityModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PriorityModifier<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>NotWorkingPriorityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NotWorkingPriorityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamageMultiplierExplosion<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageMultiplierExplosion<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamageThreshold<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageThreshold<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DetonateChance<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DetonateChance<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AmmoExplosionEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionEffect<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AmmoExplosionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionSound<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DamageEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AimingOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AimingOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MirroringCenter<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringCenter<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DestroyEffectScale<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectScale<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>EnableUseObjectSimpleTargeting<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EnableUseObjectSimpleTargeting<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>MechanicalTopInitialPlacementOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MechanicalTopInitialPlacementOffset<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>WheelPlacementCollider<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>WheelPlacementCollider<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, WheelPlacementColliderSettings>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in WheelPlacementColliderSettings value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out WheelPlacementColliderSettings value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AllowInteractionThroughBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AllowInteractionThroughBlock<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>UseVanillaPlacementDetection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseVanillaPlacementDetection<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>NewsletterSubscriptionNeeded<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NewsletterSubscriptionNeeded<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>YesNoToolbarBackground<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarBackground<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>YesNoToolbarYesTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarYesTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>YesNoToolbarNoTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarNoTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>IsInventoryItem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsInventoryItem<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Repairable<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Repairable<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Model<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Model<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>PhysicalMaterial<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>PhysicalMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Mass<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Mass<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>UseInstanceRender<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>UseInstanceRender<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_ReactorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_ReactorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_ReactorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_ReactorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_ReactorDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_ReactorDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_ReactorDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_ReactorDefinition CreateInstance()
		{
			return new MyObjectBuilder_ReactorDefinition();
		}

		MyObjectBuilder_ReactorDefinition IActivator<MyObjectBuilder_ReactorDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	public Vector3 InventorySize = new Vector3(10f, 10f, 10f);

	[ProtoMember(4)]
	public SerializableDefinitionId? FuelId;

	[ProtoMember(7)]
	public float InventoryFillFactorMin = 0.59f;

	[ProtoMember(10)]
	public float InventoryFillFactorMax = 0.6f;

	[ProtoMember(13)]
	public float FuelPullAmountFromConveyorInMinutes = 1f;

	[ProtoMember(15)]
	[ModdableContentFile(new string[] { "dds", "png" })]
	public string InventoryConstraintIcon = "Textures\\GUI\\Icons\\filter_uranium.dds";
}
