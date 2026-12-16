using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;

namespace VRage.Game.ObjectBuilders.Definitions;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("VRage.Game.XmlSerializers")]
public class MyObjectBuilder_CharacterLadderComponentDefinition : MyObjectBuilder_ComponentDefinitionBase
{
	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>ConstraintBreakThreshold<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in float value)
		{
			owner.ConstraintBreakThreshold = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out float value)
		{
			value = owner.ConstraintBreakThreshold;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>GetOnLadderAnimation<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			owner.GetOnLadderAnimation = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			value = owner.GetOnLadderAnimation;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>GetOffLadderAnimation<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			owner.GetOffLadderAnimation = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			value = owner.GetOffLadderAnimation;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>LadderUpAnimation<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			owner.LadderUpAnimation = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			value = owner.LadderUpAnimation;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>LadderDownAnimation<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			owner.LadderDownAnimation = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			value = owner.LadderDownAnimation;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>LadderOutAnimation<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			owner.LadderOutAnimation = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			value = owner.LadderOutAnimation;
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>ComponentType<>Accessor : VRage_Game_MyObjectBuilder_ComponentDefinitionBase<>ComponentType<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_ComponentDefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_ComponentDefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Id<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Id<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, SerializableDefinitionId>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in SerializableDefinitionId value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out SerializableDefinitionId value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>DisplayName<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DisplayName<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Description<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Description<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Icons<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Icons<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Public<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Public<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>AvailableInSurvival<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>AvailableInSurvival<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>DescriptionArgs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DescriptionArgs<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>DLCs<>Accessor : VRage_Game_MyObjectBuilder_DefinitionBase<>DLCs<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_DefinitionBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponentDefinition, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponentDefinition owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponentDefinition, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class VRage_Game_ObjectBuilders_Definitions_MyObjectBuilder_CharacterLadderComponentDefinition<>Actor : IActivator, IActivator<MyObjectBuilder_CharacterLadderComponentDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_CharacterLadderComponentDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_CharacterLadderComponentDefinition CreateInstance()
		{
			return new MyObjectBuilder_CharacterLadderComponentDefinition();
		}

		MyObjectBuilder_CharacterLadderComponentDefinition IActivator<MyObjectBuilder_CharacterLadderComponentDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(4)]
	public float ConstraintBreakThreshold = 200f;

	[ProtoMember(5)]
	public string GetOnLadderAnimation = "GetOnLadder";

	[ProtoMember(6)]
	public string GetOffLadderAnimation = "GetOffLadder";

	[ProtoMember(7)]
	public string LadderUpAnimation = "LadderUp";

	[ProtoMember(8)]
	public string LadderDownAnimation = "LadderDown";

	[ProtoMember(9)]
	public string LadderOutAnimation = "LadderOut";
}
