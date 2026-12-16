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
public class MyObjectBuilder_Ladder2 : MyObjectBuilder_CubeBlock
{
	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>EntityId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>EntityId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>Name<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Name<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>Min<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Min<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>m_orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>m_orientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>IntegrityPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>IntegrityPercent<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>BuildPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuildPercent<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>BlockOrientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockOrientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableBlockOrientation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableBlockOrientation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableBlockOrientation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>ConstructionInventory<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionInventory<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyObjectBuilder_Inventory>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyObjectBuilder_Inventory value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyObjectBuilder_Inventory value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>ColorMaskHSV<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ColorMaskHSV<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>SkinSubtypeId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SkinSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>ConstructionStockpile<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionStockpile<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyObjectBuilder_ConstructionStockpile>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>Owner<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Owner<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>BuiltBy<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuiltBy<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>ShareMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ShareMode<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyOwnershipShareModeEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyOwnershipShareModeEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyOwnershipShareModeEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>SubBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SubBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MySubBlockId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MySubBlockId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MySubBlockId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>MultiBlockId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>MultiBlockDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableDefinitionId? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableDefinitionId? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>MultiBlockIndex<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockIndex<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>BlockGeneralDamageModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockGeneralDamageModifier<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>ComponentContainer<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ComponentContainer<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyObjectBuilder_ComponentContainer>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>Orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Orientation<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_Ladder2, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_Ladder2 owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_Ladder2 owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_Ladder2, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_MyObjectBuilder_Ladder2<>Actor : IActivator, IActivator<MyObjectBuilder_Ladder2>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_Ladder2();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_Ladder2 CreateInstance()
		{
			return new MyObjectBuilder_Ladder2();
		}

		MyObjectBuilder_Ladder2 IActivator<MyObjectBuilder_Ladder2>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}
}
