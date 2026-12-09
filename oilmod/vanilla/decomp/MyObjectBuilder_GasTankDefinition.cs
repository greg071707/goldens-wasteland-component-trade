using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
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
public class MyObjectBuilder_GasTankDefinition : MyObjectBuilder_ProductionBlockDefinition
{
	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Capacity<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			owner.Capacity = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			value = owner.Capacity;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>StoredGasId<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableDefinitionId value)
		{
			owner.StoredGasId = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableDefinitionId value)
		{
			value = owner.StoredGasId;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>ResourceSourceGroup<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			owner.ResourceSourceGroup = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			value = owner.ResourceSourceGroup;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>LeakPercent<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			owner.LeakPercent = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			value = owner.LeakPercent;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GasExplosionMaxRadius<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			owner.GasExplosionMaxRadius = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			value = owner.GasExplosionMaxRadius;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GasExplosionNeededVolumeToReachMaxRadius<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			owner.GasExplosionNeededVolumeToReachMaxRadius = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			value = owner.GasExplosionNeededVolumeToReachMaxRadius;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GasExplosionDamageMultiplier<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			owner.GasExplosionDamageMultiplier = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			value = owner.GasExplosionDamageMultiplier;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GasExplosionSound<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			owner.GasExplosionSound = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			value = owner.GasExplosionSound;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GasExplosionEffect<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			owner.GasExplosionEffect = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			value = owner.GasExplosionEffect;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EmptyDamageEffectName<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			owner.EmptyDamageEffectName = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			value = owner.EmptyDamageEffectName;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EmptyDamagedSound<>Accessor : IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			owner.EmptyDamagedSound = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			value = owner.EmptyDamagedSound;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>InventoryMaxVolume<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>InventoryMaxVolume<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>InventorySize<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>InventorySize<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, Vector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in Vector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out Vector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>ResourceSinkGroup<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>ResourceSinkGroup<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>StandbyPowerConsumption<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>StandbyPowerConsumption<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>OperationalPowerConsumption<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>OperationalPowerConsumption<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BlueprintClasses<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>BlueprintClasses<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>IgnoredBlueprintClassesIcons<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>IgnoredBlueprintClassesIcons<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AllowSelfPulling<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>AllowSelfPulling<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>ScreenAreas<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlockDefinition<>ScreenAreas<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, List<ScreenArea>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in List<ScreenArea> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out List<ScreenArea> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>VoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>VoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, VoxelPlacementOverride?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in VoxelPlacementOverride? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out VoxelPlacementOverride? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>SingleBlockGridVoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SingleBlockGridVoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, VoxelPlacementSettings?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in VoxelPlacementSettings? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out VoxelPlacementSettings? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>SilenceableByShipSoundSystem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SilenceableByShipSoundSystem<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>CubeSize<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeSize<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyCubeSize>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyCubeSize value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyCubeSize value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BlockTopology<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockTopology<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyBlockTopology>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyBlockTopology value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyBlockTopology value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Size<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Size<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>ModelOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ModelOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>CubeDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, PatternDefinition>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in PatternDefinition value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out PatternDefinition value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Components<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Components<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, CubeBlockComponent[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in CubeBlockComponent[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out CubeBlockComponent[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Effects<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Effects<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, CubeBlockEffectBase[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in CubeBlockEffectBase[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out CubeBlockEffectBase[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>CriticalComponent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CriticalComponent<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, CriticalPart>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in CriticalPart value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out CriticalPart value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MountPoints<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MountPoints<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MountPoint[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MountPoint[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MountPoint[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Variants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Variants<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, Variant[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in Variant[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out Variant[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EntityComponents<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EntityComponents<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, EntityComponentDefinition[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in EntityComponentDefinition[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out EntityComponentDefinition[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PhysicsOption<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PhysicsOption<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyPhysicsOption>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyPhysicsOption value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyPhysicsOption value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BuildProgressModels<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressModels<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, List<BuildProgressModel>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in List<BuildProgressModel> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out List<BuildProgressModel> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BlockPairName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockPairName<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Center<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Center<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MirroringX<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringX<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MirroringY<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringY<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MirroringZ<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringZ<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EdgeType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EdgeType<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BuildTimeSeconds<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildTimeSeconds<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DisassembleRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DisassembleRatio<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AutorotateMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AutorotateMode<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyAutorotateMode>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyAutorotateMode value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyAutorotateMode value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MirroringBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringBlock<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>UseModelIntersection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseModelIntersection<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PrimarySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PrimarySound<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>ActionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ActionSound<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BuildType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildType<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BuildMaterial<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>NavigationDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NavigationDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GuiVisible<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GuiVisible<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BlockVariants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockVariants<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Direction<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Direction<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyBlockDirection>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyBlockDirection value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyBlockDirection value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Rotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Rotation<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyBlockRotation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyBlockRotation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyBlockRotation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GeneratedBlockType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlockType<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Mirrored<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Mirrored<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamageEffectId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectId<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DestroyEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffect<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DestroySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroySound<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Skeleton<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Skeleton<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, List<BoneInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in List<BoneInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out List<BoneInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>RandomRotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>RandomRotation<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>IsAirTight<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsAirTight<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>IsStandAlone<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsStandAlone<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>HasPhysics<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>HasPhysics<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>UseNeighbourOxygenRooms<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseNeighbourOxygenRooms<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Points<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Points<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MaxIntegrity<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MaxIntegrity<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamagedSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamagedSound<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EmissiveColorPreset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EmissiveColorPreset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>GeneralDamageMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneralDamageMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamageEffectName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectName<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>UsesDeformation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UsesDeformation<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DestroyEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PCU<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PCU<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PlaceDecals<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PlaceDecals<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DepressurizationEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DepressurizationEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>TieredUpdateTimes<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TieredUpdateTimes<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MySerializableList<uint>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MySerializableList<uint> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MySerializableList<uint> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>TargetingGroups<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TargetingGroups<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PriorityModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PriorityModifier<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>NotWorkingPriorityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NotWorkingPriorityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamageMultiplierExplosion<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageMultiplierExplosion<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamageThreshold<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageThreshold<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DetonateChance<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DetonateChance<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AmmoExplosionEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionEffect<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AmmoExplosionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionSound<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DamageEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AimingOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AimingOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MirroringCenter<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringCenter<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DestroyEffectScale<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectScale<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>EnableUseObjectSimpleTargeting<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EnableUseObjectSimpleTargeting<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>MechanicalTopInitialPlacementOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MechanicalTopInitialPlacementOffset<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>WheelPlacementCollider<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>WheelPlacementCollider<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, WheelPlacementColliderSettings>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in WheelPlacementColliderSettings value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out WheelPlacementColliderSettings value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AllowInteractionThroughBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AllowInteractionThroughBlock<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>UseVanillaPlacementDetection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseVanillaPlacementDetection<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>NewsletterSubscriptionNeeded<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NewsletterSubscriptionNeeded<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>YesNoToolbarBackground<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarBackground<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>YesNoToolbarYesTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarYesTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>YesNoToolbarNoTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarNoTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>IsInventoryItem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsInventoryItem<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Repairable<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Repairable<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Model<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Model<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>PhysicalMaterial<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>PhysicalMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Mass<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Mass<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>UseInstanceRender<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>UseInstanceRender<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_GasTankDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_GasTankDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_GasTankDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_GasTankDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_GasTankDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_GasTankDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_GasTankDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_GasTankDefinition CreateInstance()
		{
			return new MyObjectBuilder_GasTankDefinition();
		}

		MyObjectBuilder_GasTankDefinition IActivator<MyObjectBuilder_GasTankDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	public float Capacity;

	[ProtoMember(4)]
	public SerializableDefinitionId StoredGasId;

	[ProtoMember(7)]
	public string ResourceSourceGroup;

	[ProtoMember(9)]
	public float LeakPercent = 1f;

	[ProtoMember(13)]
	public float GasExplosionMaxRadius;

	[ProtoMember(15)]
	public float GasExplosionNeededVolumeToReachMaxRadius;

	[ProtoMember(17)]
	public float GasExplosionDamageMultiplier;

	[ProtoMember(20)]
	public string GasExplosionSound;

	[ProtoMember(23)]
	public string GasExplosionEffect;

	[ProtoMember(25)]
	public string EmptyDamageEffectName = "Damage_HeavyMech_Damaged";

	[ProtoMember(27)]
	public string EmptyDamagedSound = "ParticleWeapExpl";
}
