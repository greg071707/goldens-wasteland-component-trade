using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;

namespace Sandbox.Common.ObjectBuilders;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("SpaceEngineers.ObjectBuilders.XmlSerializers")]
public class MyObjectBuilder_SpaceBall : MyObjectBuilder_FunctionalBlock
{
	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>VirtualMass<>Accessor : IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			owner.VirtualMass = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			value = owner.VirtualMass;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Friction<>Accessor : IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			owner.Friction = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			value = owner.Friction;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Restitution<>Accessor : IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			owner.Restitution = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			value = owner.Restitution;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>EnableBroadcast<>Accessor : IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			owner.EnableBroadcast = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			value = owner.EnableBroadcast;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>TextPanelsNew<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>TextPanelsNew<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, List<MySerializedTextPanelData>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in List<MySerializedTextPanelData> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out List<MySerializedTextPanelData> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>CustomName<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>CustomName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ShowOnHUD<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowOnHUD<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ShowInTerminal<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInTerminal<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ShowInToolbarConfig<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInToolbarConfig<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ShowInInventory<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInInventory<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>NumberInGrid<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>NumberInGrid<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>IsSurvivalModeForced<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>IsSurvivalModeForced<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>EntityId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>EntityId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Name<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Name<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Min<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Min<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>m_orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>m_orientation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>IntegrityPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>IntegrityPercent<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>BuildPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuildPercent<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>BlockOrientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockOrientation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableBlockOrientation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableBlockOrientation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableBlockOrientation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ConstructionInventory<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionInventory<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyObjectBuilder_Inventory>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyObjectBuilder_Inventory value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyObjectBuilder_Inventory value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ColorMaskHSV<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ColorMaskHSV<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>SkinSubtypeId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SkinSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ConstructionStockpile<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionStockpile<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyObjectBuilder_ConstructionStockpile>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Owner<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Owner<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>BuiltBy<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuiltBy<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ShareMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ShareMode<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyOwnershipShareModeEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyOwnershipShareModeEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyOwnershipShareModeEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>SubBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SubBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MySubBlockId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MySubBlockId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MySubBlockId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>MultiBlockId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>MultiBlockDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableDefinitionId? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableDefinitionId? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>MultiBlockIndex<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockIndex<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>BlockGeneralDamageModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockGeneralDamageModifier<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>ComponentContainer<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ComponentContainer<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyObjectBuilder_ComponentContainer>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Orientation<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_SpaceBall, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_SpaceBall owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_SpaceBall owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_SpaceBall, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_MyObjectBuilder_SpaceBall<>Actor : IActivator, IActivator<MyObjectBuilder_SpaceBall>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_SpaceBall();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_SpaceBall CreateInstance()
		{
			return new MyObjectBuilder_SpaceBall();
		}

		MyObjectBuilder_SpaceBall IActivator<MyObjectBuilder_SpaceBall>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	public float VirtualMass = 100f;

	[ProtoMember(4)]
	public float Friction = 0.5f;

	[ProtoMember(7)]
	public float Restitution = 0.5f;

	[ProtoMember(10)]
	public bool EnableBroadcast = true;
}
