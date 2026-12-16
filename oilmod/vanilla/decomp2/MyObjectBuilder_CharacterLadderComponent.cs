using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Serialization;
using VRage.Utils;

namespace VRage.Game.ObjectBuilders.ComponentSystem;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("VRage.Game.XmlSerializers")]
public class MyObjectBuilder_CharacterLadderComponent : MyObjectBuilder_ComponentBase
{
	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>LadderId<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, long?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in long? value)
		{
			owner.LadderId = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out long? value)
		{
			value = owner.LadderId;
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>LadderInfo<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Character.LadderInfo?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in MyObjectBuilder_Character.LadderInfo? value)
		{
			owner.LadderInfo = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out MyObjectBuilder_Character.LadderInfo? value)
		{
			value = owner.LadderInfo;
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>EnableJetpackOnExit<>Accessor : IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in bool value)
		{
			owner.EnableJetpackOnExit = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out bool value)
		{
			value = owner.EnableJetpackOnExit;
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>RemoveExistingComponentOnNewInsert<>Accessor : VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_ComponentBase<>RemoveExistingComponentOnNewInsert<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_ComponentBase>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_ComponentBase>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_CharacterLadderComponent, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_CharacterLadderComponent owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_CharacterLadderComponent owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_CharacterLadderComponent, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class VRage_Game_ObjectBuilders_ComponentSystem_MyObjectBuilder_CharacterLadderComponent<>Actor : IActivator, IActivator<MyObjectBuilder_CharacterLadderComponent>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_CharacterLadderComponent();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_CharacterLadderComponent CreateInstance()
		{
			return new MyObjectBuilder_CharacterLadderComponent();
		}

		MyObjectBuilder_CharacterLadderComponent IActivator<MyObjectBuilder_CharacterLadderComponent>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	[Serialize(MyObjectFlags.DefaultZero)]
	public long? LadderId;

	[ProtoMember(2)]
	[Serialize(MyObjectFlags.DefaultZero)]
	public MyObjectBuilder_Character.LadderInfo? LadderInfo;

	[ProtoMember(3)]
	public bool EnableJetpackOnExit;
}
