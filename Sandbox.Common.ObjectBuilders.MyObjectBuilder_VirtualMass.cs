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
public class MyObjectBuilder_VirtualMass : MyObjectBuilder_FunctionalBlock
{
	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>TextPanelsNew<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>TextPanelsNew<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, List<MySerializedTextPanelData>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in List<MySerializedTextPanelData> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out List<MySerializedTextPanelData> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>CustomName<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>CustomName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ShowOnHUD<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowOnHUD<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ShowInTerminal<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInTerminal<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ShowInToolbarConfig<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInToolbarConfig<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ShowInInventory<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInInventory<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>NumberInGrid<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>NumberInGrid<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>IsSurvivalModeForced<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>IsSurvivalModeForced<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>EntityId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>EntityId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Name<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Name<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Min<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Min<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>m_orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>m_orientation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>IntegrityPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>IntegrityPercent<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>BuildPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuildPercent<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>BlockOrientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockOrientation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableBlockOrientation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableBlockOrientation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableBlockOrientation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ConstructionInventory<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionInventory<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyObjectBuilder_Inventory>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyObjectBuilder_Inventory value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyObjectBuilder_Inventory value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ColorMaskHSV<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ColorMaskHSV<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>SkinSubtypeId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SkinSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ConstructionStockpile<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionStockpile<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyObjectBuilder_ConstructionStockpile>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Owner<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Owner<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>BuiltBy<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuiltBy<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ShareMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ShareMode<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyOwnershipShareModeEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyOwnershipShareModeEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyOwnershipShareModeEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>SubBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SubBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MySubBlockId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MySubBlockId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MySubBlockId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>MultiBlockId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>MultiBlockDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableDefinitionId? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableDefinitionId? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>MultiBlockIndex<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockIndex<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>BlockGeneralDamageModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockGeneralDamageModifier<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>ComponentContainer<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ComponentContainer<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyObjectBuilder_ComponentContainer>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Orientation<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_VirtualMass, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_VirtualMass owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_VirtualMass owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_VirtualMass, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_MyObjectBuilder_VirtualMass<>Actor : IActivator, IActivator<MyObjectBuilder_VirtualMass>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_VirtualMass();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_VirtualMass CreateInstance()
		{
			return new MyObjectBuilder_VirtualMass();
		}

		MyObjectBuilder_VirtualMass IActivator<MyObjectBuilder_VirtualMass>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}
}
