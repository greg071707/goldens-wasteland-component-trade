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
public class MyObjectBuilder_SpaceBallDefinition : MyObjectBuilder_FunctionalBlockDefinition
{
	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MaxVirtualMass<>Accessor : IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			owner.MaxVirtualMass = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			value = owner.MaxVirtualMass;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>ScreenAreas<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlockDefinition<>ScreenAreas<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, List<ScreenArea>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in List<ScreenArea> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out List<ScreenArea> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_FunctionalBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>VoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>VoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, VoxelPlacementOverride?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in VoxelPlacementOverride? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out VoxelPlacementOverride? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>SingleBlockGridVoxelPlacement<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SingleBlockGridVoxelPlacement<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, VoxelPlacementSettings?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in VoxelPlacementSettings? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out VoxelPlacementSettings? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>SilenceableByShipSoundSystem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SilenceableByShipSoundSystem<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>CubeSize<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeSize<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyCubeSize>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyCubeSize value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyCubeSize value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BlockTopology<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockTopology<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyBlockTopology>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyBlockTopology value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyBlockTopology value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Size<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Size<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>ModelOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ModelOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>CubeDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CubeDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, PatternDefinition>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in PatternDefinition value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out PatternDefinition value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Components<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Components<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, CubeBlockComponent[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in CubeBlockComponent[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out CubeBlockComponent[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Effects<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Effects<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, CubeBlockEffectBase[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in CubeBlockEffectBase[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out CubeBlockEffectBase[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>CriticalComponent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>CriticalComponent<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, CriticalPart>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in CriticalPart value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out CriticalPart value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MountPoints<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MountPoints<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MountPoint[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MountPoint[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MountPoint[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Variants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Variants<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, Variant[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in Variant[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out Variant[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>EntityComponents<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EntityComponents<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, EntityComponentDefinition[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in EntityComponentDefinition[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out EntityComponentDefinition[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PhysicsOption<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PhysicsOption<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyPhysicsOption>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyPhysicsOption value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyPhysicsOption value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BuildProgressModels<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressModels<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, List<BuildProgressModel>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in List<BuildProgressModel> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out List<BuildProgressModel> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BlockPairName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockPairName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Center<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Center<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MirroringX<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringX<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MirroringY<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringY<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MirroringZ<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringZ<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MySymmetryAxisEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MySymmetryAxisEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MySymmetryAxisEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>EdgeType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EdgeType<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BuildTimeSeconds<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildTimeSeconds<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DisassembleRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DisassembleRatio<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AutorotateMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AutorotateMode<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyAutorotateMode>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyAutorotateMode value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyAutorotateMode value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MirroringBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringBlock<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>UseModelIntersection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseModelIntersection<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PrimarySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PrimarySound<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>ActionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>ActionSound<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BuildType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildType<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BuildMaterial<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>NavigationDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NavigationDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>GuiVisible<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GuiVisible<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BlockVariants<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BlockVariants<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Direction<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Direction<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyBlockDirection>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyBlockDirection value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyBlockDirection value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Rotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Rotation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyBlockRotation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyBlockRotation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyBlockRotation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>GeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableDefinitionId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableDefinitionId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableDefinitionId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>GeneratedBlockType<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneratedBlockType<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Mirrored<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Mirrored<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamageEffectId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DestroyEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffect<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DestroySound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroySound<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Skeleton<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Skeleton<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, List<BoneInfo>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in List<BoneInfo> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out List<BoneInfo> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>RandomRotation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>RandomRotation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>IsAirTight<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsAirTight<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>IsStandAlone<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsStandAlone<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>HasPhysics<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>HasPhysics<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>UseNeighbourOxygenRooms<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseNeighbourOxygenRooms<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Points<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Points<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MaxIntegrity<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MaxIntegrity<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>BuildProgressToPlaceGeneratedBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamagedSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamagedSound<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>EmissiveColorPreset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EmissiveColorPreset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>GeneralDamageMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>GeneralDamageMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamageEffectName<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>UsesDeformation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UsesDeformation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DestroyEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PCU<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PCU<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PlaceDecals<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PlaceDecals<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DepressurizationEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DepressurizationEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>TieredUpdateTimes<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TieredUpdateTimes<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MySerializableList<uint>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MySerializableList<uint> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MySerializableList<uint> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>TargetingGroups<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>TargetingGroups<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PriorityModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>PriorityModifier<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>NotWorkingPriorityMultiplier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NotWorkingPriorityMultiplier<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamageMultiplierExplosion<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageMultiplierExplosion<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamageThreshold<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageThreshold<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DetonateChance<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DetonateChance<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AmmoExplosionEffect<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionEffect<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AmmoExplosionSound<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AmmoExplosionSound<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DamageEffectOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DamageEffectOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AimingOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AimingOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, Vector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in Vector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out Vector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MirroringCenter<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MirroringCenter<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3I?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3I? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3I? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DestroyEffectScale<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>DestroyEffectScale<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>EnableUseObjectSimpleTargeting<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>EnableUseObjectSimpleTargeting<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>MechanicalTopInitialPlacementOffset<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>MechanicalTopInitialPlacementOffset<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableVector3?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableVector3? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableVector3? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>WheelPlacementCollider<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>WheelPlacementCollider<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, WheelPlacementColliderSettings>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in WheelPlacementColliderSettings value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out WheelPlacementColliderSettings value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AllowInteractionThroughBlock<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>AllowInteractionThroughBlock<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>UseVanillaPlacementDetection<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>UseVanillaPlacementDetection<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>NewsletterSubscriptionNeeded<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>NewsletterSubscriptionNeeded<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>SimpleUpdateVisualOnSkinChange<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>YesNoToolbarBackground<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarBackground<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>YesNoToolbarYesTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarYesTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>YesNoToolbarNoTooltip<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>YesNoToolbarNoTooltip<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>IsInventoryItem<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>IsInventoryItem<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Repairable<>Accessor : VRage_Game_MyObjectBuilder_CubeBlockDefinition<>Repairable<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_CubeBlockDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Model<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Model<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>PhysicalMaterial<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>PhysicalMaterial<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Mass<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>Mass<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>UseInstanceRender<>Accessor : VRage_Game_MyObjectBuilder_PhysicalModelDefinition<>UseInstanceRender<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_PhysicalModelDefinition>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBallDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBallDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBallDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBallDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_Definitions_MyObjectBuilder_SpaceBallDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_SpaceBallDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_SpaceBallDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_SpaceBallDefinition CreateInstance()
		{
			return new MyObjectBuilder_SpaceBallDefinition();
		}

		MyObjectBuilder_SpaceBallDefinition IActivator<MyObjectBuilder_SpaceBallDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	public float MaxVirtualMass;
}
