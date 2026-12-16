using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;

namespace Sandbox.Common.ObjectBuilders;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("SpaceEngineers.ObjectBuilders.XmlSerializers")]
public class MyObjectBuilder_Ladder : MyObjectBuilder_CubeBlock
{
	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>EntityId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>EntityId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>Name<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Name<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>Min<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Min<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>m_orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>m_orientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>IntegrityPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>IntegrityPercent<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>BuildPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuildPercent<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>BlockOrientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockOrientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableBlockOrientation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableBlockOrientation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableBlockOrientation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>ConstructionInventory<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionInventory<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyObjectBuilder_Inventory>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyObjectBuilder_Inventory value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyObjectBuilder_Inventory value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>ColorMaskHSV<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ColorMaskHSV<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>SkinSubtypeId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SkinSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>ConstructionStockpile<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionStockpile<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyObjectBuilder_ConstructionStockpile>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>Owner<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Owner<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>BuiltBy<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuiltBy<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>ShareMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ShareMode<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyOwnershipShareModeEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyOwnershipShareModeEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyOwnershipShareModeEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>SubBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SubBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MySubBlockId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MySubBlockId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MySubBlockId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>MultiBlockId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>MultiBlockDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableDefinitionId? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableDefinitionId? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>MultiBlockIndex<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockIndex<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>BlockGeneralDamageModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockGeneralDamageModifier<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>ComponentContainer<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ComponentContainer<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyObjectBuilder_ComponentContainer>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>Orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Orientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder<>Actor : IActivator, IActivator<MyObjectBuilder_Ladder>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_Ladder();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_Ladder CreateInstance()
		{
			return new MyObjectBuilder_Ladder();
		}

		MyObjectBuilder_Ladder IActivator<MyObjectBuilder_Ladder>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}
}
