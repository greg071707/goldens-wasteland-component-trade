using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using ProtoBuf;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;

namespace Sandbox.Common.ObjectBuilders;

[ProtoContract]
[MyObjectBuilderDefinition(null, null)]
[XmlSerializerAssembly("SpaceEngineers.ObjectBuilders.XmlSerializers")]
public class MyObjectBuilder_MechanicalConnectionBlock : MyObjectBuilder_FunctionalBlock
{
	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>MasterToSlaveTransform<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyPositionAndOrientation?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyPositionAndOrientation? value)
		{
			owner.MasterToSlaveTransform = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyPositionAndOrientation? value)
		{
			value = owner.MasterToSlaveTransform;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>WeldSpeed<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float value)
		{
			owner.WeldSpeed = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float value)
		{
			value = owner.WeldSpeed;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ForceWeld<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			owner.ForceWeld = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			value = owner.ForceWeld;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>TopBlockId<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, long?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in long? value)
		{
			owner.TopBlockId = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out long? value)
		{
			value = owner.TopBlockId;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>IsWelded<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			owner.IsWelded = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			value = owner.IsWelded;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShareInertiaTensor<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			owner.ShareInertiaTensor = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			value = owner.ShareInertiaTensor;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>SafetyDetach<>Accessor : IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float? value)
		{
			owner.SafetyDetach = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float? value)
		{
			value = owner.SafetyDetach;
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Enabled<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>Enabled<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>TextPanelsNew<>Accessor : VRage_Game_MyObjectBuilder_FunctionalBlock<>TextPanelsNew<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, List<MySerializedTextPanelData>>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in List<MySerializedTextPanelData> value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_FunctionalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out List<MySerializedTextPanelData> value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_FunctionalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>CustomName<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>CustomName<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShowOnHUD<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowOnHUD<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShowInTerminal<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInTerminal<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShowInToolbarConfig<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInToolbarConfig<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShowInInventory<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>ShowInInventory<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>NumberInGrid<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>NumberInGrid<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>IsSurvivalModeForced<>Accessor : VRage_Game_MyObjectBuilder_TerminalBlock<>IsSurvivalModeForced<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, bool>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in bool value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out bool value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_TerminalBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>EntityId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>EntityId<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Name<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Name<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Min<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Min<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableVector3I>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableVector3I value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableVector3I value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>m_orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>m_orientation<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>IntegrityPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>IntegrityPercent<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>BuildPercent<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuildPercent<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>BlockOrientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockOrientation<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableBlockOrientation>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableBlockOrientation value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableBlockOrientation value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ConstructionInventory<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionInventory<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Inventory>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyObjectBuilder_Inventory value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyObjectBuilder_Inventory value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ColorMaskHSV<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ColorMaskHSV<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableVector3>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableVector3 value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableVector3 value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>SkinSubtypeId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SkinSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ConstructionStockpile<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ConstructionStockpile<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_ConstructionStockpile>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyObjectBuilder_ConstructionStockpile value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Owner<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Owner<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>BuiltBy<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BuiltBy<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, long>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in long value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out long value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ShareMode<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ShareMode<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyOwnershipShareModeEnum>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyOwnershipShareModeEnum value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyOwnershipShareModeEnum value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>DeformationRatio<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>DeformationRatio<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>SubBlocks<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>SubBlocks<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MySubBlockId[]>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MySubBlockId[] value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MySubBlockId[] value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>MultiBlockId<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockId<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>MultiBlockDefinition<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockDefinition<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableDefinitionId?>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableDefinitionId? value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableDefinitionId? value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>MultiBlockIndex<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>MultiBlockIndex<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, int>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in int value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out int value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>BlockGeneralDamageModifier<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>BlockGeneralDamageModifier<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, float>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in float value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out float value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>ComponentContainer<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>ComponentContainer<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_ComponentContainer>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyObjectBuilder_ComponentContainer value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>m_subtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>m_subtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_subtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Orientation<>Accessor : VRage_Game_MyObjectBuilder_CubeBlock<>Orientation<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, SerializableQuaternion>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in SerializableQuaternion value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out SerializableQuaternion value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_CubeBlock>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>m_serializableSubtypeId<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>m_serializableSubtypeId<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, MyStringHash>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in MyStringHash value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out MyStringHash value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	protected class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>SubtypeName<>Accessor : VRage_ObjectBuilders_MyObjectBuilder_Base<>SubtypeName<>Accessor, IMemberAccessor<MyObjectBuilder_MechanicalConnectionBlock, string>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Set(ref MyObjectBuilder_MechanicalConnectionBlock owner, in string value)
		{
			/*tail.*/Set(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), in value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public virtual sealed void Get(ref MyObjectBuilder_MechanicalConnectionBlock owner, out string value)
		{
			/*tail.*/Get(ref Unsafe.As<MyObjectBuilder_MechanicalConnectionBlock, MyObjectBuilder_Base>(ref owner), out value);
		}
	}

	private class Sandbox_Common_ObjectBuilders_MyObjectBuilder_MechanicalConnectionBlock<>Actor : IActivator, IActivator<MyObjectBuilder_MechanicalConnectionBlock>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyObjectBuilder_MechanicalConnectionBlock();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyObjectBuilder_MechanicalConnectionBlock CreateInstance()
		{
			return new MyObjectBuilder_MechanicalConnectionBlock();
		}

		MyObjectBuilder_MechanicalConnectionBlock IActivator<MyObjectBuilder_MechanicalConnectionBlock>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	[ProtoMember(1)]
	[Obsolete]
	public MyPositionAndOrientation? MasterToSlaveTransform;

	[ProtoMember(4)]
	[Obsolete]
	[XmlElement(ElementName = "weldSpeed")]
	public float WeldSpeed = 95f;

	[ProtoMember(7)]
	[Obsolete]
	[XmlElement(ElementName = "forceWeld")]
	public bool ForceWeld;

	[ProtoMember(10)]
	public long? TopBlockId;

	[ProtoMember(13)]
	[Obsolete]
	public bool IsWelded;

	[ProtoMember(16, IsRequired = false)]
	public bool ShareInertiaTensor;

	[ProtoMember(19, IsRequired = false)]
	public float? SafetyDetach;

	public override void Remap(IMyRemapHelper remapHelper)
	{
		base.Remap(remapHelper);
		if (TopBlockId.HasValue && TopBlockId != 0)
		{
			TopBlockId = remapHelper.RemapEntityId(TopBlockId.Value);
		}
	}
}
