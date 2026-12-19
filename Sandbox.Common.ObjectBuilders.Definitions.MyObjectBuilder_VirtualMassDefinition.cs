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
public class MyObjectBuilder_VirtualMassDefinition : MyObjectBuilder_FunctionalBlockDefinition
{
	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>ResourceSinkGroup<>Accessor : IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			owner.ResourceSinkGroup = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			value = owner.ResourceSinkGroup;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>RequiredPowerInput<>Accessor : IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			owner.RequiredPowerInput = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			value = owner.RequiredPowerInput;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>VirtualMass<>Accessor : IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			owner.VirtualMass = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			value = owner.VirtualMass;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>ScreenAreas<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlockDefinition<>ScreenAreas<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, List<ScreenArea>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in List<ScreenArea> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out List<ScreenArea> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>VoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>VoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, VoxelPlacementOverride?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in VoxelPlacementOverride? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out VoxelPlacementOverride? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>SingleBlockGridVoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SingleBlockGridVoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, VoxelPlacementSettings?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in VoxelPlacementSettings? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out VoxelPlacementSettings? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>SilenceableByShipSoundSystem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SilenceableByShipSoundSystem<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>CubeSize<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeSize<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyCubeSize>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyCubeSize value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyCubeSize value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BlockTopology<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockTopology<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyBlockTopology>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyBlockTopology value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyBlockTopology value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Size<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Size<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>ModelOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ModelOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>CubeDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, PatternDefinition>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in PatternDefinition value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out PatternDefinition value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Components<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Components<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, CubeBlockComponent[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in CubeBlockComponent[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out CubeBlockComponent[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Effects<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Effects<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, CubeBlockEffectBase[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in CubeBlockEffectBase[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out CubeBlockEffectBase[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>CriticalComponent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CriticalComponent<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, CriticalPart>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in CriticalPart value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out CriticalPart value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MountPoints<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MountPoints<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MountPoint[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MountPoint[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MountPoint[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Variants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Variants<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, Variant[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in Variant[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out Variant[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>EntityComponents<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EntityComponents<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, EntityComponentDefinition[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in EntityComponentDefinition[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out EntityComponentDefinition[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PhysicsOption<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PhysicsOption<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyPhysicsOption>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyPhysicsOption value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyPhysicsOption value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BuildProgressModels<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressModels<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, List<BuildProgressModel>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in List<BuildProgressModel> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out List<BuildProgressModel> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BlockPairName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockPairName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Center<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Center<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MirroringX<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringX<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MirroringY<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringY<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MirroringZ<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringZ<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>EdgeType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EdgeType<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BuildTimeSeconds<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildTimeSeconds<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DisassembleRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DisassembleRatio<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AutorotateMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AutorotateMode<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyAutorotateMode>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyAutorotateMode value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyAutorotateMode value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MirroringBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringBlock<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>UseModelIntersection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseModelIntersection<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PrimarySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PrimarySound<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>ActionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ActionSound<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BuildType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildType<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BuildMaterial<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>NavigationDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NavigationDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>GuiVisible<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GuiVisible<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BlockVariants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockVariants<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Direction<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Direction<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyBlockDirection>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyBlockDirection value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyBlockDirection value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Rotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Rotation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyBlockRotation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyBlockRotation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyBlockRotation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>GeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>GeneratedBlockType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlockType<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Mirrored<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Mirrored<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamageEffectId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DestroyEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffect<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DestroySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroySound<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Skeleton<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Skeleton<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, List<BoneInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in List<BoneInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out List<BoneInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>RandomRotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>RandomRotation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>IsAirTight<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsAirTight<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>IsStandAlone<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsStandAlone<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>HasPhysics<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>HasPhysics<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>UseNeighbourOxygenRooms<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseNeighbourOxygenRooms<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Points<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Points<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MaxIntegrity<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MaxIntegrity<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamagedSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamagedSound<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>EmissiveColorPreset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EmissiveColorPreset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>GeneralDamageMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneralDamageMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamageEffectName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>UsesDeformation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UsesDeformation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DestroyEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PCU<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PCU<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PlaceDecals<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PlaceDecals<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DepressurizationEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DepressurizationEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>TieredUpdateTimes<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TieredUpdateTimes<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MySerializableList<uint>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MySerializableList<uint> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MySerializableList<uint> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>TargetingGroups<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TargetingGroups<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PriorityModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PriorityModifier<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>NotWorkingPriorityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NotWorkingPriorityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamageMultiplierExplosion<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageMultiplierExplosion<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamageThreshold<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageThreshold<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DetonateChance<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DetonateChance<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AmmoExplosionEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionEffect<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AmmoExplosionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionSound<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DamageEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AimingOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AimingOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MirroringCenter<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringCenter<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DestroyEffectScale<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectScale<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>EnableUseObjectSimpleTargeting<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EnableUseObjectSimpleTargeting<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>MechanicalTopInitialPlacementOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MechanicalTopInitialPlacementOffset<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>WheelPlacementCollider<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>WheelPlacementCollider<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, WheelPlacementColliderSettings>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in WheelPlacementColliderSettings value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out WheelPlacementColliderSettings value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AllowInteractionThroughBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AllowInteractionThroughBlock<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>UseVanillaPlacementDetection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseVanillaPlacementDetection<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>NewsletterSubscriptionNeeded<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NewsletterSubscriptionNeeded<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>YesNoToolbarBackground<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarBackground<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>YesNoToolbarYesTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarYesTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>YesNoToolbarNoTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarNoTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>IsInventoryItem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsInventoryItem<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Repairable<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Repairable<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Model<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Model<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>PhysicalMaterial<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>PhysicalMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Mass<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Mass<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>UseInstanceRender<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>UseInstanceRender<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMassDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMassDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMassDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMassDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_VirtualMassDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_VirtualMassDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_VirtualMassDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_VirtualMassDefinition CreateInstance()
		{
			return new MyObjectBuilder_VirtualMassDefinition();
		}

		MyObjectBuilder_VirtualMassDefinition IActivator<MyObjectBuilder_VirtualMassDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	public string ResourceSinkGroup;

	[ProtoMember(4)]
	public float RequiredPowerInput;

	[ProtoMember(7)]
	public float VirtualMass;
}
