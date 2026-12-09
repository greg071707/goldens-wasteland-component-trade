using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders.Definitions.SessionComponents;
using VRage.Network;
using VRage.ObjectBuilder;
using VRage.ObjectBuilders;
using VRage.Serialization;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Common.ObjectBuilders.Definitions;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("SpaceEngineers.ObjectBuilders.XmlSerializers")]
public class MyObjectBuilder_OxygenGeneratorDefinition : MyObjectBuilder_ProductionBlockDefinition
{
	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IceConsumptionPerSecond<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			owner.IceConsumptionPerSecond = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			value = owner.IceConsumptionPerSecond;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IdleSound<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			owner.IdleSound = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			value = owner.IdleSound;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>GenerateSound<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			owner.GenerateSound = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			value = owner.GenerateSound;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ResourceSourceGroup<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			owner.ResourceSourceGroup = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			value = owner.ResourceSourceGroup;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ProducedGases<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, List<MyObjectBuilder_GasGeneratorResourceInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in List<MyObjectBuilder_GasGeneratorResourceInfo> value)
		{
			owner.ProducedGases = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out List<MyObjectBuilder_GasGeneratorResourceInfo> value)
		{
			value = owner.ProducedGases;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>InventoryFillFactorMin<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			owner.InventoryFillFactorMin = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			value = owner.InventoryFillFactorMin;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>InventoryFillFactorMax<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			owner.InventoryFillFactorMax = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			value = owner.InventoryFillFactorMax;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>FuelPullAmountFromConveyorInMinutes<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			owner.FuelPullAmountFromConveyorInMinutes = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			value = owner.FuelPullAmountFromConveyorInMinutes;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>CanRefillBottles<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			owner.CanRefillBottles = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			value = owner.CanRefillBottles;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PreciseMode<>Accessor : IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			owner.PreciseMode = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			value = owner.PreciseMode;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>InventoryMaxVolume<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>InventoryMaxVolume<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>InventorySize<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>InventorySize<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, Vector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in Vector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out Vector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ResourceSinkGroup<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>ResourceSinkGroup<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>StandbyPowerConsumption<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>StandbyPowerConsumption<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>OperationalPowerConsumption<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>OperationalPowerConsumption<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BlueprintClasses<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>BlueprintClasses<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IgnoredBlueprintClassesIcons<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>IgnoredBlueprintClassesIcons<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AllowSelfPulling<>Accessor : VRage_Game_MyObjectBuilder_ProductionBlockDefinition<>AllowSelfPulling<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_ProductionBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ScreenAreas<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlockDefinition<>ScreenAreas<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, List<ScreenArea>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in List<ScreenArea> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out List<ScreenArea> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>VoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>VoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, VoxelPlacementOverride?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in VoxelPlacementOverride? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out VoxelPlacementOverride? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>SingleBlockGridVoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SingleBlockGridVoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, VoxelPlacementSettings?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in VoxelPlacementSettings? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out VoxelPlacementSettings? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>SilenceableByShipSoundSystem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SilenceableByShipSoundSystem<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>CubeSize<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeSize<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyCubeSize>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyCubeSize value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyCubeSize value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BlockTopology<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockTopology<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyBlockTopology>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyBlockTopology value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyBlockTopology value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Size<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Size<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ModelOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ModelOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>CubeDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, PatternDefinition>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in PatternDefinition value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out PatternDefinition value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Components<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Components<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, CubeBlockComponent[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in CubeBlockComponent[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out CubeBlockComponent[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Effects<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Effects<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, CubeBlockEffectBase[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in CubeBlockEffectBase[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out CubeBlockEffectBase[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>CriticalComponent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CriticalComponent<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, CriticalPart>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in CriticalPart value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out CriticalPart value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MountPoints<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MountPoints<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MountPoint[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MountPoint[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MountPoint[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Variants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Variants<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, Variant[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in Variant[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out Variant[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>EntityComponents<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EntityComponents<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, EntityComponentDefinition[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in EntityComponentDefinition[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out EntityComponentDefinition[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PhysicsOption<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PhysicsOption<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyPhysicsOption>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyPhysicsOption value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyPhysicsOption value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BuildProgressModels<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressModels<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, List<BuildProgressModel>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in List<BuildProgressModel> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out List<BuildProgressModel> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BlockPairName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockPairName<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Center<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Center<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MirroringX<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringX<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MirroringY<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringY<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MirroringZ<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringZ<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>EdgeType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EdgeType<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BuildTimeSeconds<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildTimeSeconds<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DisassembleRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DisassembleRatio<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AutorotateMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AutorotateMode<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyAutorotateMode>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyAutorotateMode value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyAutorotateMode value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MirroringBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringBlock<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>UseModelIntersection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseModelIntersection<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PrimarySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PrimarySound<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>ActionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ActionSound<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BuildType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildType<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BuildMaterial<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>NavigationDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NavigationDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>GuiVisible<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GuiVisible<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BlockVariants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockVariants<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Direction<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Direction<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyBlockDirection>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyBlockDirection value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyBlockDirection value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Rotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Rotation<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyBlockRotation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyBlockRotation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyBlockRotation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>GeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>GeneratedBlockType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlockType<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Mirrored<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Mirrored<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamageEffectId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectId<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DestroyEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffect<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DestroySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroySound<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Skeleton<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Skeleton<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, List<BoneInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in List<BoneInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out List<BoneInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>RandomRotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>RandomRotation<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IsAirTight<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsAirTight<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IsStandAlone<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsStandAlone<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>HasPhysics<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>HasPhysics<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>UseNeighbourOxygenRooms<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseNeighbourOxygenRooms<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Points<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Points<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MaxIntegrity<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MaxIntegrity<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamagedSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamagedSound<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>EmissiveColorPreset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EmissiveColorPreset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>GeneralDamageMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneralDamageMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamageEffectName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectName<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>UsesDeformation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UsesDeformation<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DestroyEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PCU<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PCU<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PlaceDecals<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PlaceDecals<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DepressurizationEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DepressurizationEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>TieredUpdateTimes<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TieredUpdateTimes<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MySerializableList<uint>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MySerializableList<uint> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MySerializableList<uint> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>TargetingGroups<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TargetingGroups<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PriorityModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PriorityModifier<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>NotWorkingPriorityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NotWorkingPriorityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamageMultiplierExplosion<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageMultiplierExplosion<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamageThreshold<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageThreshold<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DetonateChance<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DetonateChance<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AmmoExplosionEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionEffect<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AmmoExplosionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionSound<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DamageEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AimingOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AimingOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MirroringCenter<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringCenter<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DestroyEffectScale<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectScale<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>EnableUseObjectSimpleTargeting<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EnableUseObjectSimpleTargeting<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>MechanicalTopInitialPlacementOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MechanicalTopInitialPlacementOffset<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>WheelPlacementCollider<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>WheelPlacementCollider<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, WheelPlacementColliderSettings>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in WheelPlacementColliderSettings value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out WheelPlacementColliderSettings value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AllowInteractionThroughBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AllowInteractionThroughBlock<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>UseVanillaPlacementDetection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseVanillaPlacementDetection<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>NewsletterSubscriptionNeeded<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NewsletterSubscriptionNeeded<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>YesNoToolbarBackground<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarBackground<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>YesNoToolbarYesTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarYesTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>YesNoToolbarNoTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarNoTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>IsInventoryItem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsInventoryItem<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Repairable<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Repairable<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Model<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Model<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>PhysicalMaterial<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>PhysicalMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Mass<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Mass<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>UseInstanceRender<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>UseInstanceRender<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_OxygenGeneratorDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_OxygenGeneratorDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_OxygenGeneratorDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_OxygenGeneratorDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_OxygenGeneratorDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_OxygenGeneratorDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_OxygenGeneratorDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_OxygenGeneratorDefinition CreateInstance()
		{
			return new MyObjectBuilder_OxygenGeneratorDefinition();
		}

		MyObjectBuilder_OxygenGeneratorDefinition IActivator<MyObjectBuilder_OxygenGeneratorDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(7)]
	public float IceConsumptionPerSecond;

	[ProtoMember(10)]
	public string IdleSound;

	[ProtoMember(13)]
	public string GenerateSound;

	[ProtoMember(16)]
	public string ResourceSourceGroup;

	[ProtoMember(19)]
	[XmlArrayItem("GasInfo")]
	public List<MyObjectBuilder_GasGeneratorResourceInfo> ProducedGases;

	[ProtoMember(22)]
	public float InventoryFillFactorMin = 0.55f;

	[ProtoMember(25)]
	public float InventoryFillFactorMax = 0.6f;

	[ProtoMember(28)]
	public float FuelPullAmountFromConveyorInMinutes = 1f;

	[ProtoMember(30)]
	[VRage.Serialization.Nullable]
	[DefaultValue(true)]
	public bool CanRefillBottles = true;

	[ProtoMember(35)]
	[VRage.Serialization.Nullable]
	[DefaultValue(false)]
	public bool PreciseMode;
}
