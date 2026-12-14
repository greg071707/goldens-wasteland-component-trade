using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Havok;
using ParallelTasks;
using ProtoBuf;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Engine.Voxels;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.CoordinateSystem;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Replication;
using Sandbox.Game.Replication.ClientStates;
using Sandbox.Game.Screens;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.Compression;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Components.Interfaces;
using VRage.Game.Entity;
using VRage.Game.Entity.EntityComponents;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Interfaces;
using VRage.Game.Models;
using VRage.Game.ObjectBuilders.Components;
using VRage.Game.ObjectBuilders.Definitions.SessionComponents;
using VRage.GameServices;
using VRage.Groups;
using VRage.Library.Collections;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Plugins;
using VRage.Private;
using VRage.Profiler;
using VRage.Serialization;
using VRage.Sync;
using VRage.Utils;
using VRage.Voxels;
using VRageMath;
using VRageMath.PackedVector;
using VRageRender;
using VRageRender.Messages;

namespace Sandbox.Game.Entities;

[StaticEventOwner]
[MyEntityType(typeof(MyObjectBuilder_CubeGrid), true)]
public class MyCubeGrid : MyEntity, IMyGridConnectivityTest, IMyEventProxy, IMyEventOwner, IMySyncedEntity, IMyShootOrigin, IMyParallelUpdateable, VRage.ModAPI.IMyEntity, VRage.Game.ModAPI.Ingame.IMyEntity, VRage.Game.ModAPI.IMyCubeGrid, VRage.Game.ModAPI.Ingame.IMyCubeGrid
{
	private class MyDelayedRazeBatch
	{
		public Vector3I Pos;

		public Vector3UByte Size;

		public HashSet<MyCockpit> Occupied;

		public MyDelayedRazeBatch(Vector3I pos, Vector3UByte size)
		{
			Pos = pos;
			Size = size;
		}
	}

	public enum HandbrakeToggleResult
	{
		RELEASED = 1,
		ENGAGED_SUCCESSFULLY,
		FAILED_TO_ENGAGE
	}

	public enum MyTestDisconnectsReason
	{
		NoReason,
		BlockRemoved,
		SplitBlock
	}

	internal enum MyTestDynamicReason
	{
		NoReason,
		GridCopied,
		GridSplit,
		GridSplitByBlock,
		ConvertToShip
	}

	private struct DeformationPostponedItem
	{
		public Vector3I Position;

		public Vector3I Min;

		public Vector3I Max;
	}

	public enum GridQueryAccuracy
	{
		Cube,
		AirtightSimple,
		Model
	}

	[Serializable]
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public struct MyBlockBuildArea
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>DefinitionId<>Accessor : IMemberAccessor<MyBlockBuildArea, DefinitionIdBlit>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in DefinitionIdBlit value)
			{
				owner.DefinitionId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out DefinitionIdBlit value)
			{
				value = owner.DefinitionId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>ColorMaskHSV<>Accessor : IMemberAccessor<MyBlockBuildArea, uint>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in uint value)
			{
				owner.ColorMaskHSV = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out uint value)
			{
				value = owner.ColorMaskHSV;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>PosInGrid<>Accessor : IMemberAccessor<MyBlockBuildArea, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Vector3I value)
			{
				owner.PosInGrid = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Vector3I value)
			{
				value = owner.PosInGrid;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>BlockMin<>Accessor : IMemberAccessor<MyBlockBuildArea, Vector3B>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Vector3B value)
			{
				owner.BlockMin = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Vector3B value)
			{
				value = owner.BlockMin;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>BlockMax<>Accessor : IMemberAccessor<MyBlockBuildArea, Vector3B>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Vector3B value)
			{
				owner.BlockMax = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Vector3B value)
			{
				value = owner.BlockMax;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>BuildAreaSize<>Accessor : IMemberAccessor<MyBlockBuildArea, Vector3UByte>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Vector3UByte value)
			{
				owner.BuildAreaSize = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Vector3UByte value)
			{
				value = owner.BuildAreaSize;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>StepDelta<>Accessor : IMemberAccessor<MyBlockBuildArea, Vector3B>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Vector3B value)
			{
				owner.StepDelta = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Vector3B value)
			{
				value = owner.StepDelta;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>OrientationForward<>Accessor : IMemberAccessor<MyBlockBuildArea, Base6Directions.Direction>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Base6Directions.Direction value)
			{
				owner.OrientationForward = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Base6Directions.Direction value)
			{
				value = owner.OrientationForward;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>OrientationUp<>Accessor : IMemberAccessor<MyBlockBuildArea, Base6Directions.Direction>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in Base6Directions.Direction value)
			{
				owner.OrientationUp = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out Base6Directions.Direction value)
			{
				value = owner.OrientationUp;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea<>SkinId<>Accessor : IMemberAccessor<MyBlockBuildArea, MyStringHash>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockBuildArea owner, in MyStringHash value)
			{
				owner.SkinId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockBuildArea owner, out MyStringHash value)
			{
				value = owner.SkinId;
			}
		}

		public DefinitionIdBlit DefinitionId;

		public uint ColorMaskHSV;

		public Vector3I PosInGrid;

		public Vector3B BlockMin;

		public Vector3B BlockMax;

		public Vector3UByte BuildAreaSize;

		public Vector3B StepDelta;

		public Base6Directions.Direction OrientationForward;

		public Base6Directions.Direction OrientationUp;

		public MyStringHash SkinId;
	}

	[ProtoContract]
	public struct MyBlockLocation(MyDefinitionId blockDefinition, Vector3I min, Vector3I max, Vector3I center, Quaternion orientation, long entityId, long owner)
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>Min<>Accessor : IMemberAccessor<MyBlockLocation, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in Vector3I value)
			{
				owner.Min = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out Vector3I value)
			{
				value = owner.Min;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>Max<>Accessor : IMemberAccessor<MyBlockLocation, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in Vector3I value)
			{
				owner.Max = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out Vector3I value)
			{
				value = owner.Max;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>CenterPos<>Accessor : IMemberAccessor<MyBlockLocation, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in Vector3I value)
			{
				owner.CenterPos = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out Vector3I value)
			{
				value = owner.CenterPos;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>Orientation<>Accessor : IMemberAccessor<MyBlockLocation, MyBlockOrientation>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in MyBlockOrientation value)
			{
				owner.Orientation = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out MyBlockOrientation value)
			{
				value = owner.Orientation;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>EntityId<>Accessor : IMemberAccessor<MyBlockLocation, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in long value)
			{
				owner.EntityId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out long value)
			{
				value = owner.EntityId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>BlockDefinition<>Accessor : IMemberAccessor<MyBlockLocation, DefinitionIdBlit>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in DefinitionIdBlit value)
			{
				owner.BlockDefinition = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out DefinitionIdBlit value)
			{
				value = owner.BlockDefinition;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>Owner<>Accessor : IMemberAccessor<MyBlockLocation, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockLocation owner, in long value)
			{
				owner.Owner = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockLocation owner, out long value)
			{
				value = owner.Owner;
			}
		}

		private class Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation<>Actor : IActivator, IActivator<MyBlockLocation>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(MyBlockLocation);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed MyBlockLocation CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (MyBlockLocation)(object)default(MyBlockLocation);
			}

			MyBlockLocation IActivator<MyBlockLocation>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(1)]
		public Vector3I Min = min;

		[ProtoMember(4)]
		public Vector3I Max = max;

		[ProtoMember(7)]
		public Vector3I CenterPos = center;

		[ProtoMember(10)]
		public MyBlockOrientation Orientation = new MyBlockOrientation(ref orientation);

		[ProtoMember(13)]
		public long EntityId = entityId;

		[ProtoMember(16)]
		public DefinitionIdBlit BlockDefinition = blockDefinition;

		[ProtoMember(19)]
		public long Owner = owner;
	}

	[ProtoContract]
	public struct BlockPositionId
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>BlockPositionId<>Position<>Accessor : IMemberAccessor<BlockPositionId, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref BlockPositionId owner, in Vector3I value)
			{
				owner.Position = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref BlockPositionId owner, out Vector3I value)
			{
				value = owner.Position;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>BlockPositionId<>CompoundId<>Accessor : IMemberAccessor<BlockPositionId, uint>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref BlockPositionId owner, in uint value)
			{
				owner.CompoundId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref BlockPositionId owner, out uint value)
			{
				value = owner.CompoundId;
			}
		}

		private class Sandbox_Game_Entities_MyCubeGrid<>BlockPositionId<>Actor : IActivator, IActivator<BlockPositionId>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(BlockPositionId);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed BlockPositionId CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (BlockPositionId)(object)default(BlockPositionId);
			}

			BlockPositionId IActivator<BlockPositionId>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(22)]
		public Vector3I Position;

		[ProtoMember(25)]
		public uint CompoundId;
	}

	[ProtoContract]
	public struct MyBlockVisuals(uint colorMaskHsv, MyStringHash skinId, bool applyColor = true, bool applySkin = true)
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals<>ColorMaskHSV<>Accessor : IMemberAccessor<MyBlockVisuals, uint>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockVisuals owner, in uint value)
			{
				owner.ColorMaskHSV = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockVisuals owner, out uint value)
			{
				value = owner.ColorMaskHSV;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals<>SkinId<>Accessor : IMemberAccessor<MyBlockVisuals, MyStringHash>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockVisuals owner, in MyStringHash value)
			{
				owner.SkinId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockVisuals owner, out MyStringHash value)
			{
				value = owner.SkinId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals<>ApplyColor<>Accessor : IMemberAccessor<MyBlockVisuals, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockVisuals owner, in bool value)
			{
				owner.ApplyColor = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockVisuals owner, out bool value)
			{
				value = owner.ApplyColor;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals<>ApplySkin<>Accessor : IMemberAccessor<MyBlockVisuals, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyBlockVisuals owner, in bool value)
			{
				owner.ApplySkin = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyBlockVisuals owner, out bool value)
			{
				value = owner.ApplySkin;
			}
		}

		private class Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals<>Actor : IActivator, IActivator<MyBlockVisuals>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(MyBlockVisuals);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed MyBlockVisuals CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (MyBlockVisuals)(object)default(MyBlockVisuals);
			}

			MyBlockVisuals IActivator<MyBlockVisuals>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(28)]
		public uint ColorMaskHSV = colorMaskHsv;

		[ProtoMember(31)]
		public MyStringHash SkinId = skinId;

		[ProtoMember(33)]
		public bool ApplyColor = applyColor;

		[ProtoMember(35)]
		public bool ApplySkin = applySkin;
	}

	private enum NeighborOffsetIndex
	{
		XUP,
		XDOWN,
		YUP,
		YDOWN,
		ZUP,
		ZDOWN,
		XUP_YUP,
		XUP_YDOWN,
		XDOWN_YUP,
		XDOWN_YDOWN,
		YUP_ZUP,
		YUP_ZDOWN,
		YDOWN_ZUP,
		YDOWN_ZDOWN,
		XUP_ZUP,
		XUP_ZDOWN,
		XDOWN_ZUP,
		XDOWN_ZDOWN,
		XUP_YUP_ZUP,
		XUP_YUP_ZDOWN,
		XUP_YDOWN_ZUP,
		XUP_YDOWN_ZDOWN,
		XDOWN_YUP_ZUP,
		XDOWN_YUP_ZDOWN,
		XDOWN_YDOWN_ZUP,
		XDOWN_YDOWN_ZDOWN
	}

	private struct MyNeighbourCachedBlock
	{
		public Vector3I Position;

		public MyCubeBlockDefinition BlockDefinition;

		public MyBlockOrientation Orientation;

		public override int GetHashCode()
		{
			return Position.GetHashCode();
		}
	}

	public class BlockTypeCounter
	{
		private Dictionary<MyDefinitionId, int> m_countById = new Dictionary<MyDefinitionId, int>(MyDefinitionId.Comparer);

		internal int GetNextNumber(MyDefinitionId blockType)
		{
			int value = 0;
			m_countById.TryGetValue(blockType, out value);
			value++;
			m_countById[blockType] = value;
			return value;
		}
	}

	private class PasteGridData : WorkData
	{
		private List<MyObjectBuilder_CubeGrid> m_gridObjectBuilders;

		private bool m_detectDisconnects;

		private Vector3 m_objectVelocity;

		private bool m_instantBuild;

		private List<MyCubeGrid> m_pastedGrids;

		private bool m_canPlaceGrid;

		private List<VRage.ModAPI.IMyEntity> m_resultIDs;

		private bool m_removeScripts;

		public readonly EndpointId SenderEndpointId;

		public readonly bool IsLocallyInvoked;

		private List<ulong> m_clientsideDLCs;

		public Vector3D? m_offset;

		public Action<bool, List<MyCubeGrid>> OnPasteFinished;

		public bool SkipDlcAndSkinChecks;

		public PasteGridData(List<MyObjectBuilder_CubeGrid> entities, bool detectDisconnects, Vector3 objectVelocity, bool instantBuild, bool shouldRemoveScripts, EndpointId senderEndpointId, bool isLocallyInvoked, Vector3D? offset, List<ulong> clientsideDLCs = null)
		{
			m_gridObjectBuilders = new List<MyObjectBuilder_CubeGrid>(entities);
			m_detectDisconnects = detectDisconnects;
			m_objectVelocity = objectVelocity;
			m_instantBuild = instantBuild;
			SenderEndpointId = senderEndpointId;
			IsLocallyInvoked = isLocallyInvoked;
			m_removeScripts = shouldRemoveScripts;
			m_offset = offset;
			m_clientsideDLCs = clientsideDLCs;
		}

		public void TryPasteGrid()
		{
			bool flag = MyEventContext.Current.IsLocallyInvoked || MySession.Static.HasPlayerCreativeRights(SenderEndpointId.Value);
			if (MySession.Static.SurvivalMode && !flag)
			{
				return;
			}
			for (int i = 0; i < m_gridObjectBuilders.Count; i++)
			{
				m_gridObjectBuilders[i] = (MyObjectBuilder_CubeGrid)m_gridObjectBuilders[i].Clone();
			}
			MyEntities.RemapObjectBuilderCollection(m_gridObjectBuilders);
			MySessionComponentDLC component = MySession.Static.GetComponent<MySessionComponentDLC>();
			MySessionComponentGameInventory component2 = MySession.Static.GetComponent<MySessionComponentGameInventory>();
			int num = -1;
			List<int> list = new List<int>();
			foreach (MyObjectBuilder_CubeGrid gridObjectBuilder in m_gridObjectBuilders)
			{
				num++;
				int num2 = 0;
				while (num2 < gridObjectBuilder.CubeBlocks.Count)
				{
					MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = gridObjectBuilder.CubeBlocks[num2];
					if (m_removeScripts && myObjectBuilder_CubeBlock is MyObjectBuilder_MyProgrammableBlock myObjectBuilder_MyProgrammableBlock)
					{
						myObjectBuilder_MyProgrammableBlock.Program = null;
					}
					if (!SkipDlcAndSkinChecks)
					{
						myObjectBuilder_CubeBlock.SkinSubtypeId = component2.ValidateItem(MyStringHash.GetOrCompute(myObjectBuilder_CubeBlock.SkinSubtypeId), SenderEndpointId.Value).String;
						bool flag2 = component2.HasItemWithDefinitionCheck(myObjectBuilder_CubeBlock.SubtypeId, SenderEndpointId.Value, MyGameInventoryItemSlot.Block);
						MyDefinitionBase definition = MyDefinitionManager.Static.GetDefinition(new MyDefinitionId(myObjectBuilder_CubeBlock.TypeId, myObjectBuilder_CubeBlock.SubtypeId));
						bool flag3 = component.HasDefinitionDLC(new MyDefinitionId(myObjectBuilder_CubeBlock.TypeId, myObjectBuilder_CubeBlock.SubtypeId), SenderEndpointId.Value);
						bool flag4 = component.ContainsRequiredDLC(definition, m_clientsideDLCs);
						if (!(flag3 & flag4 & flag2))
						{
							gridObjectBuilder.CubeBlocks.RemoveAt(num2);
							continue;
						}
					}
					num2++;
				}
				if (gridObjectBuilder.CubeBlocks.Count == 0)
				{
					list.Add(num);
				}
			}
			if (list.Count > 0)
			{
				for (int num3 = list.Count - 1; num3 >= 0; num3--)
				{
					m_gridObjectBuilders.RemoveAt(list[num3]);
				}
			}
			if (m_gridObjectBuilders.Count == 0)
			{
				if (MyEventContext.Current.IsLocallyInvoked)
				{
					ShowMessageGridsRemovedWhilePastingInternal();
					return;
				}
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => ShowMessageGridsRemovedWhilePasting, SenderEndpointId);
				return;
			}
			m_pastedGrids = new List<MyCubeGrid>();
			MyEntityIdentifier.InEntityCreationBlock = true;
			MyEntityIdentifier.LazyInitPerThreadStorage(2048);
			m_canPlaceGrid = true;
			foreach (MyObjectBuilder_CubeGrid gridObjectBuilder2 in m_gridObjectBuilders)
			{
				MySandboxGame.Log.WriteLine("CreateCompressedMsg: Type: " + gridObjectBuilder2.GetType().Name.ToString() + "  Name: " + gridObjectBuilder2.Name + "  EntityID: " + gridObjectBuilder2.EntityId.ToString("X8"));
				if (MyEntities.CreateFromObjectBuilder(gridObjectBuilder2, fadeIn: false) is MyCubeGrid myCubeGrid)
				{
					m_pastedGrids.Add(myCubeGrid);
					m_canPlaceGrid &= TestPastedGridPlacement(myCubeGrid, testPhysics: false);
					if (!m_canPlaceGrid)
					{
						break;
					}
					long inventoryEntityId = 0L;
					if (m_instantBuild & flag)
					{
						ChangeOwnership(inventoryEntityId, myCubeGrid);
					}
					MySandboxGame.Log.WriteLine("Status: Exists(" + MyEntities.EntityExists(gridObjectBuilder2.EntityId) + ") InScene(" + ((gridObjectBuilder2.PersistentFlags & MyPersistentEntityFlags2.InScene) == MyPersistentEntityFlags2.InScene) + ")");
				}
			}
			m_resultIDs = new List<VRage.ModAPI.IMyEntity>();
			MyEntityIdentifier.GetPerThreadEntities(m_resultIDs);
			MyEntityIdentifier.ClearPerThreadEntities();
			MyEntityIdentifier.InEntityCreationBlock = false;
		}

		private bool TestPastedGridPlacement(MyCubeGrid grid, bool testPhysics)
		{
			MyGridPlacementSettings settings = MyClipboardComponent.ClipboardDefinition.PastingSettings.GetGridPlacementSettings(grid.GridSizeEnum, grid.IsStatic);
			return TestPlacementArea(grid, grid.IsStatic, ref settings, grid.PositionComp.LocalAABB, !grid.IsStatic, null, testVoxel: true, testPhysics);
		}

		public void Callback()
		{
			if (!IsLocallyInvoked)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => SendHudNotificationAfterPaste, SenderEndpointId);
			}
			else if (!Sandbox.Engine.Platform.Game.IsDedicated)
			{
				MyHud.PopRotatingWheelVisible();
			}
			if (m_canPlaceGrid)
			{
				foreach (MyCubeGrid pastedGrid in m_pastedGrids)
				{
					m_canPlaceGrid &= TestPastedGridPlacement(pastedGrid, testPhysics: true);
					if (!m_canPlaceGrid)
					{
						break;
					}
				}
			}
			if (m_offset.HasValue && m_pastedGrids != null)
			{
				foreach (MyCubeGrid pastedGrid2 in m_pastedGrids)
				{
					MatrixD worldMatrix = pastedGrid2.WorldMatrix;
					worldMatrix.Translation += m_offset.Value;
					pastedGrid2.WorldMatrix = worldMatrix;
				}
			}
			if (m_canPlaceGrid && m_pastedGrids.Count > 0)
			{
				foreach (VRage.ModAPI.IMyEntity resultID in m_resultIDs)
				{
					MyEntityIdentifier.TryGetEntity(resultID.EntityId, out var entity);
					if (entity == null)
					{
						MyEntityIdentifier.AddEntityWithId(resultID);
					}
				}
				AfterPaste(m_pastedGrids, m_objectVelocity, m_detectDisconnects);
				OnPasteFinished.InvokeIfNotNull(arg1: true, m_pastedGrids);
				return;
			}
			if (m_pastedGrids != null)
			{
				foreach (MyCubeGrid pastedGrid3 in m_pastedGrids)
				{
					foreach (MySlimBlock block in pastedGrid3.GetBlocks())
					{
						block.RemoveAuthorship();
					}
					pastedGrid3.Close();
				}
			}
			if (!IsLocallyInvoked)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => ShowPasteFailedOperation, SenderEndpointId);
			}
			OnPasteFinished.InvokeIfNotNull(arg1: false, null);
		}
	}

	[Serializable]
	public struct RelativeOffset
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>RelativeOffset<>Use<>Accessor : IMemberAccessor<RelativeOffset, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RelativeOffset owner, in bool value)
			{
				owner.Use = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RelativeOffset owner, out bool value)
			{
				value = owner.Use;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>RelativeOffset<>RelativeToEntity<>Accessor : IMemberAccessor<RelativeOffset, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RelativeOffset owner, in bool value)
			{
				owner.RelativeToEntity = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RelativeOffset owner, out bool value)
			{
				value = owner.RelativeToEntity;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>RelativeOffset<>SpawnerId<>Accessor : IMemberAccessor<RelativeOffset, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RelativeOffset owner, in long value)
			{
				owner.SpawnerId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RelativeOffset owner, out long value)
			{
				value = owner.SpawnerId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>RelativeOffset<>OriginalSpawnPoint<>Accessor : IMemberAccessor<RelativeOffset, Vector3D>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RelativeOffset owner, in Vector3D value)
			{
				owner.OriginalSpawnPoint = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RelativeOffset owner, out Vector3D value)
			{
				value = owner.OriginalSpawnPoint;
			}
		}

		public bool Use;

		public bool RelativeToEntity;

		public long SpawnerId;

		public Vector3D OriginalSpawnPoint;
	}

	[Serializable]
	public struct MyPasteGridParameters(List<MyObjectBuilder_CubeGrid> entities, bool detectDisconnects, Vector3 objectVelocity, bool instantBuild, RelativeOffset offset, List<ulong> clientsideDLCs)
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>Entities<>Accessor : IMemberAccessor<MyPasteGridParameters, List<MyObjectBuilder_CubeGrid>>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in List<MyObjectBuilder_CubeGrid> value)
			{
				owner.Entities = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out List<MyObjectBuilder_CubeGrid> value)
			{
				value = owner.Entities;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>ClientsideDLCs<>Accessor : IMemberAccessor<MyPasteGridParameters, List<ulong>>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in List<ulong> value)
			{
				owner.ClientsideDLCs = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out List<ulong> value)
			{
				value = owner.ClientsideDLCs;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>DetectDisconnects<>Accessor : IMemberAccessor<MyPasteGridParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in bool value)
			{
				owner.DetectDisconnects = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out bool value)
			{
				value = owner.DetectDisconnects;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>InstantBuild<>Accessor : IMemberAccessor<MyPasteGridParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in bool value)
			{
				owner.InstantBuild = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out bool value)
			{
				value = owner.InstantBuild;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>ObjectVelocity<>Accessor : IMemberAccessor<MyPasteGridParameters, Vector3>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in Vector3 value)
			{
				owner.ObjectVelocity = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out Vector3 value)
			{
				value = owner.ObjectVelocity;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>Offset<>Accessor : IMemberAccessor<MyPasteGridParameters, RelativeOffset>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in RelativeOffset value)
			{
				owner.Offset = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out RelativeOffset value)
			{
				value = owner.Offset;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>OnPasteFinished<>Accessor : IMemberAccessor<MyPasteGridParameters, Action<bool, List<MyCubeGrid>>>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in Action<bool, List<MyCubeGrid>> value)
			{
				owner.OnPasteFinished = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out Action<bool, List<MyCubeGrid>> value)
			{
				value = owner.OnPasteFinished;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters<>SkipDlcAndSkinChecks<>Accessor : IMemberAccessor<MyPasteGridParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyPasteGridParameters owner, in bool value)
			{
				owner.SkipDlcAndSkinChecks = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyPasteGridParameters owner, out bool value)
			{
				value = owner.SkipDlcAndSkinChecks;
			}
		}

		[Serialize(MyObjectFlags.DefaultZero)]
		public List<MyObjectBuilder_CubeGrid> Entities = entities;

		[Serialize(MyObjectFlags.DefaultZero)]
		public List<ulong> ClientsideDLCs = clientsideDLCs;

		public bool DetectDisconnects = detectDisconnects;

		public bool InstantBuild = instantBuild;

		public Vector3 ObjectVelocity = objectVelocity;

		public RelativeOffset Offset = offset;

		[NoSerialize]
		public Action<bool, List<MyCubeGrid>> OnPasteFinished = null;

		public bool SkipDlcAndSkinChecks = false;
	}

	[ProtoContract]
	public struct MySingleOwnershipRequest
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>BlockId<>Accessor : IMemberAccessor<MySingleOwnershipRequest, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in long value)
			{
				owner.BlockId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out long value)
			{
				value = owner.BlockId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>Owner<>Accessor : IMemberAccessor<MySingleOwnershipRequest, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in long value)
			{
				owner.Owner = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out long value)
			{
				value = owner.Owner;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>Sender<>Accessor : IMemberAccessor<MySingleOwnershipRequest, ulong>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in ulong value)
			{
				owner.Sender = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out ulong value)
			{
				value = owner.Sender;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>BatchGuid<>Accessor : IMemberAccessor<MySingleOwnershipRequest, Guid>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in Guid value)
			{
				owner.BatchGuid = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out Guid value)
			{
				value = owner.BatchGuid;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>GridId<>Accessor : IMemberAccessor<MySingleOwnershipRequest, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in long value)
			{
				owner.GridId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out long value)
			{
				value = owner.GridId;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>ShareMode<>Accessor : IMemberAccessor<MySingleOwnershipRequest, MyOwnershipShareModeEnum>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MySingleOwnershipRequest owner, in MyOwnershipShareModeEnum value)
			{
				owner.ShareMode = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MySingleOwnershipRequest owner, out MyOwnershipShareModeEnum value)
			{
				value = owner.ShareMode;
			}
		}

		private class Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest<>Actor : IActivator, IActivator<MySingleOwnershipRequest>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(MySingleOwnershipRequest);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed MySingleOwnershipRequest CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (MySingleOwnershipRequest)(object)default(MySingleOwnershipRequest);
			}

			MySingleOwnershipRequest IActivator<MySingleOwnershipRequest>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(28)]
		public long BlockId;

		[ProtoMember(31)]
		public long Owner;

		[ProtoMember(50)]
		public ulong Sender;

		[ProtoMember(55)]
		public Guid BatchGuid;

		[ProtoMember(60)]
		public long GridId;

		[ProtoMember(65)]
		public MyOwnershipShareModeEnum ShareMode;
	}

	[ProtoContract]
	public struct LocationIdentity
	{
		protected class Sandbox_Game_Entities_MyCubeGrid<>LocationIdentity<>Location<>Accessor : IMemberAccessor<LocationIdentity, Vector3I>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref LocationIdentity owner, in Vector3I value)
			{
				owner.Location = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref LocationIdentity owner, out Vector3I value)
			{
				value = owner.Location;
			}
		}

		protected class Sandbox_Game_Entities_MyCubeGrid<>LocationIdentity<>Id<>Accessor : IMemberAccessor<LocationIdentity, ushort>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref LocationIdentity owner, in ushort value)
			{
				owner.Id = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref LocationIdentity owner, out ushort value)
			{
				value = owner.Id;
			}
		}

		private class Sandbox_Game_Entities_MyCubeGrid<>LocationIdentity<>Actor : IActivator, IActivator<LocationIdentity>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(LocationIdentity);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed LocationIdentity CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (LocationIdentity)(object)default(LocationIdentity);
			}

			LocationIdentity IActivator<LocationIdentity>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(34)]
		public Vector3I Location;

		[ProtoMember(37)]
		public ushort Id;
	}

	public class MyCubeGridHitInfo
	{
		public MyIntersectionResultLineTriangleEx Triangle;

		public Vector3I Position;

		public int CubePartIndex = -1;

		public void Reset()
		{
			Triangle = default;
			Position = default;
			CubePartIndex = -1;
		}
	}

	private class AreaConnectivityTest : IMyGridConnectivityTest
	{
		private readonly Dictionary<Vector3I, Vector3I> m_lookup = new Dictionary<Vector3I, Vector3I>();

		private MyBlockOrientation m_orientation;

		private MyCubeBlockDefinition m_definition;

		private Vector3I m_posInGrid;

		private Vector3I m_blockMin;

		private Vector3I m_blockMax;

		private Vector3I m_stepDelta;

		public void Initialize(ref MyBlockBuildArea area, MyCubeBlockDefinition definition)
		{
			m_definition = definition;
			m_orientation = new MyBlockOrientation(area.OrientationForward, area.OrientationUp);
			m_posInGrid = area.PosInGrid;
			m_blockMin = area.BlockMin;
			m_blockMax = area.BlockMax;
			m_stepDelta = area.StepDelta;
			m_lookup.Clear();
		}

		public void AddBlock(Vector3UByte offset)
		{
			Vector3I vector3I = m_posInGrid + offset * m_stepDelta;
			Vector3I vector3I2 = default;
			vector3I2.X = m_blockMin.X;
			while (vector3I2.X <= m_blockMax.X)
			{
				vector3I2.Y = m_blockMin.Y;
				while (vector3I2.Y <= m_blockMax.Y)
				{
					vector3I2.Z = m_blockMin.Z;
					while (vector3I2.Z <= m_blockMax.Z)
					{
						m_lookup.Add(vector3I + vector3I2, vector3I);
						vector3I2.Z++;
					}
					vector3I2.Y++;
				}
				vector3I2.X++;
			}
		}

		public void GetConnectedBlocks(Vector3I minI, Vector3I maxI, Dictionary<Vector3I, ConnectivityResult> outOverlappedCubeBlocks)
		{
			Vector3I key = default;
			key.X = minI.X;
			while (key.X <= maxI.X)
			{
				key.Y = minI.Y;
				while (key.Y <= maxI.Y)
				{
					key.Z = minI.Z;
					while (key.Z <= maxI.Z)
					{
						if (m_lookup.TryGetValue(key, out var value) && !outOverlappedCubeBlocks.ContainsKey(value))
						{
							outOverlappedCubeBlocks.Add(value, new ConnectivityResult
							{
								Definition = m_definition,
								FatBlock = null,
								Position = value,
								Orientation = m_orientation
							});
						}
						key.Z++;
					}
					key.Y++;
				}
				key.X++;
			}
		}
	}

	private struct TriangleWithMaterial
	{
		public MyTriangleVertexIndices triangle;

		public MyTriangleVertexIndices uvIndices;

		public string material;
	}

	public enum UpdateQueue : byte
	{
		Invalid = 0,
		BeforeSimulation = 1,
		OnceBeforeSimulation = 2,
		AfterSimulation = 3,
		OnceAfterSimulation = 4,
		QueueCount = OnceAfterSimulation
	}

	[DebuggerDisplay("{DebuggerDisplay}")]
	internal struct Update(Action callback, int priority, bool parallel)
	{
		public Action Callback = callback;

		public int Priority = priority;

		public bool Parallel = parallel;

		public static readonly Update Empty = new Update(null, int.MaxValue, parallel: false);

		public bool Removed => Callback == null;

		private string DebuggerDisplay
		{
			get
			{
				if (!Removed)
				{
					return string.Format("{0} ({1}) {2}", DebugFormatMethodName(Callback.Method), Priority, Parallel ? "P" : "");
				}
				return "Removed";
			}
		}

		public void SetRemoved()
		{
			Callback = null;
		}
	}

	private struct QueuedUpdateChange
	{
		public Action Callback;

		public int Priority;

		public UpdateQueue Queue;

		public MyCubeGrid Grid;

		public bool Parallel;

		public bool Add;

		public static QueuedUpdateChange MakeAdd(Action callback, int priority, UpdateQueue queue, MyCubeGrid grid, bool parallel)
		{
			return new QueuedUpdateChange
			{
				Callback = callback,
				Priority = priority,
				Queue = queue,
				Grid = grid,
				Parallel = parallel,
				Add = true
			};
		}

		public static QueuedUpdateChange MakeRemove(Action callback, UpdateQueue queue, MyCubeGrid grid)
		{
			return new QueuedUpdateChange
			{
				Callback = callback,
				Queue = queue,
				Grid = grid,
				Add = false
			};
		}
	}

	public struct DebugUpdateRecord
	{
		private sealed class MethodQueueEqualityComparer : IEqualityComparer<DebugUpdateRecord>
		{
			public bool Equals(DebugUpdateRecord x, DebugUpdateRecord y)
			{
				if (object.Equals(x.Method, y.Method))
				{
					return x.Queue == y.Queue;
				}
				return false;
			}

			public int GetHashCode(DebugUpdateRecord obj)
			{
				return (((obj.Method != null) ? obj.Method.GetHashCode() : 0) * 397) ^ (int)obj.Queue;
			}
		}

		public MethodInfo Method;

		public UpdateQueue Queue;

		public int Priority;

		public static IEqualityComparer<DebugUpdateRecord> Comparer { get; } = new MethodQueueEqualityComparer();

		public DebugUpdateRecord(MethodInfo method, UpdateQueue queue, int priority)
		{
			Method = method;
			Queue = queue;
			Priority = priority;
		}

		internal DebugUpdateRecord(in Update update, UpdateQueue queue)
		{
			Method = update.Callback.Method;
			Priority = update.Priority;
			Queue = queue;
		}

		public override string ToString()
		{
			return $"{Queue}: {DebugFormatMethodName(Method)} ({Priority})";
		}
	}

	public struct DebugUpdateStats
	{
		public Queue<int> Calls = new Queue<int>();

		public int LastFrame => Calls.First();

		public DebugUpdateStats(int frame)
		{
			Calls.Enqueue(frame);
		}

		public override string ToString()
		{
			return $"{LastFrame}, {Calls.Count}";
		}
	}

	protected sealed class OnGridChangedRPC<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnGridChangedRPC();
		}
	}

	protected sealed class CreateSplit_Implementation<>System_Collections_Generic_List`1<VRageMath_Vector3I>#System_Int64 : ICallSite<MyCubeGrid, List<Vector3I>, long, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> blocks, in long newEntityId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.CreateSplit_Implementation(blocks, newEntityId);
		}
	}

	protected sealed class CreateSplits_Implementation<>System_Collections_Generic_List`1<VRageMath_Vector3I>#System_Collections_Generic_List`1<Sandbox_Game_Entities_Cube_MyDisconnectHelper<>Group> : ICallSite<MyCubeGrid, List<Vector3I>, List<MyDisconnectHelper.Group>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> blocks, in List<MyDisconnectHelper.Group> groups, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.CreateSplits_Implementation(blocks, groups);
		}
	}

	protected sealed class ShowMessageGridsRemovedWhilePasting<> : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			ShowMessageGridsRemovedWhilePasting();
		}
	}

	protected sealed class UpdateTimeOnClients<>System_Int32 : ICallSite<MyCubeGrid, int, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in int secondsRemaining, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.UpdateTimeOnClients(secondsRemaining);
		}
	}

	protected sealed class RemovedBlocks<>System_Collections_Generic_List`1<VRageMath_Vector3I>#System_Collections_Generic_List`1<VRageMath_Vector3I>#System_Collections_Generic_List`1<VRageMath_Vector3I> : ICallSite<MyCubeGrid, List<Vector3I>, List<Vector3I>, List<Vector3I>, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> destroyLocations, in List<Vector3I> DestructionDeformationLocation, in List<Vector3I> LocationsWithoutGenerator, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RemovedBlocks(destroyLocations, DestructionDeformationLocation, LocationsWithoutGenerator);
		}
	}

	protected sealed class RemovedBlocksWithIds<>System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>BlockPositionId>#System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>BlockPositionId> : ICallSite<MyCubeGrid, List<BlockPositionId>, List<BlockPositionId>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<BlockPositionId> destroyBlockWithIdQueueWithoutGenerators, in List<BlockPositionId> removeBlockWithIdQueueWithoutGenerators, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RemovedBlocksWithIds(destroyBlockWithIdQueueWithoutGenerators, removeBlockWithIdQueueWithoutGenerators);
		}
	}

	protected sealed class RemoveBlocksBuiltByIDs<>System_Collections_Generic_List`1<System_Int64> : ICallSite<MyCubeGrid, List<long>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<long> identityIDs, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RemoveBlocksBuiltByIDs(identityIDs);
		}
	}

	protected sealed class TransferBlocksBuiltByID<>System_Int64#System_Int64 : ICallSite<MyCubeGrid, long, long, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long oldAuthor, in long newAuthor, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.TransferBlocksBuiltByID(oldAuthor, newAuthor);
		}
	}

	protected sealed class BuildBlockSucess<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation#VRage_Game_MyObjectBuilder_CubeBlock#System_Int64#System_Boolean#System_Int64 : ICallSite<MyCubeGrid, MyBlockVisuals, MyBlockLocation, MyObjectBuilder_CubeBlock, long, bool, long>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockVisuals visuals, in MyBlockLocation location, in MyObjectBuilder_CubeBlock blockObjectBuilder, in long builderEntityId, in bool instantBuild, in long ownerId)
		{
			@this.BuildBlockSucess(visuals, location, blockObjectBuilder, builderEntityId, instantBuild, ownerId);
		}
	}

	protected sealed class BuildBlocksRequest<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Collections_Generic_HashSet`1<Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation>#System_Int64#System_Boolean#System_Int64 : ICallSite<MyCubeGrid, MyBlockVisuals, HashSet<MyBlockLocation>, long, bool, long, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockVisuals visuals, in HashSet<MyBlockLocation> locations, in long builderEntityId, in bool instantBuild, in long ownerId, in DBNull arg6)
		{
			@this.BuildBlocksRequest(visuals, locations, builderEntityId, instantBuild, ownerId);
		}
	}

	protected sealed class BuildBlocksFailedNotify<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.BuildBlocksFailedNotify();
		}
	}

	protected sealed class BuildBlocksClient<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Collections_Generic_HashSet`1<Sandbox_Game_Entities_MyCubeGrid<>MyBlockLocation>#System_Int64#System_Boolean#System_Int64 : ICallSite<MyCubeGrid, MyBlockVisuals, HashSet<MyBlockLocation>, long, bool, long, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockVisuals visuals, in HashSet<MyBlockLocation> locations, in long builderEntityId, in bool instantBuild, in long ownerId, in DBNull arg6)
		{
			@this.BuildBlocksClient(visuals, locations, builderEntityId, instantBuild, ownerId);
		}
	}

	protected sealed class BuildBlocksAreaRequest<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea#System_Int64#System_Boolean#System_Int64#System_UInt64#System_String : ICallSite<MyCubeGrid, MyBlockBuildArea, long, bool, long, ulong, string>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockBuildArea area, in long builderEntityId, in bool instantBuild, in long ownerId, in ulong placingPlayer, in string localizedDisplayNameBase)
		{
			@this.BuildBlocksAreaRequest(area, builderEntityId, instantBuild, ownerId, placingPlayer, localizedDisplayNameBase);
		}
	}

	protected sealed class BuildBlocksAreaClient<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockBuildArea#System_Int32#System_Collections_Generic_HashSet`1<VRageMath_Vector3UByte>#System_Int64#System_Boolean#System_Int64 : ICallSite<MyCubeGrid, MyBlockBuildArea, int, HashSet<Vector3UByte>, long, bool, long>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockBuildArea area, in int entityIdSeed, in HashSet<Vector3UByte> failList, in long builderEntityId, in bool isAdmin, in long ownerId)
		{
			@this.BuildBlocksAreaClient(area, entityIdSeed, failList, builderEntityId, isAdmin, ownerId);
		}
	}

	protected sealed class RazeBlocksAreaRequest<>VRageMath_Vector3I#VRageMath_Vector3UByte#System_Int64#System_UInt64 : ICallSite<MyCubeGrid, Vector3I, Vector3UByte, long, ulong, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I pos, in Vector3UByte size, in long builderEntityId, in ulong placingPlayer, in DBNull arg5, in DBNull arg6)
		{
			@this.RazeBlocksAreaRequest(pos, size, builderEntityId, placingPlayer);
		}
	}

	protected sealed class RazeBlocksAreaSuccess<>VRageMath_Vector3I#VRageMath_Vector3UByte#System_Collections_Generic_HashSet`1<VRageMath_Vector3UByte> : ICallSite<MyCubeGrid, Vector3I, Vector3UByte, HashSet<Vector3UByte>, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I pos, in Vector3UByte size, in HashSet<Vector3UByte> resultFailList, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RazeBlocksAreaSuccess(pos, size, resultFailList);
		}
	}

	protected sealed class RazeBlocksRequest<>System_Collections_Generic_List`1<VRageMath_Vector3I>#System_Int64#System_UInt64 : ICallSite<MyCubeGrid, List<Vector3I>, long, ulong, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> locations, in long builderEntityId, in ulong user, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RazeBlocksRequest(locations, builderEntityId, user);
		}
	}

	protected sealed class RazeBlocksClient<>System_Collections_Generic_List`1<VRageMath_Vector3I> : ICallSite<MyCubeGrid, List<Vector3I>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> locations, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RazeBlocksClient(locations);
		}
	}

	protected sealed class ColorGridFriendlyRequest<>VRageMath_Vector3#System_Boolean : ICallSite<MyCubeGrid, Vector3, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3 newHSV, in bool playSound, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ColorGridFriendlyRequest(newHSV, playSound);
		}
	}

	protected sealed class OnColorGridFriendly<>VRageMath_Vector3#System_Boolean : ICallSite<MyCubeGrid, Vector3, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3 newHSV, in bool playSound, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnColorGridFriendly(newHSV, playSound);
		}
	}

	protected sealed class OnColorGridBlockFailed<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnColorGridBlockFailed();
		}
	}

	protected sealed class ColorBlockRequest<>VRageMath_Vector3I#VRageMath_Vector3I#VRageMath_Vector3#System_Boolean : ICallSite<MyCubeGrid, Vector3I, Vector3I, Vector3, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I min, in Vector3I max, in Vector3 newHSV, in bool playSound, in DBNull arg5, in DBNull arg6)
		{
			@this.ColorBlockRequest(min, max, newHSV, playSound);
		}
	}

	protected sealed class OnColorBlock<>VRageMath_Vector3I#VRageMath_Vector3I#VRageMath_Vector3#System_Boolean : ICallSite<MyCubeGrid, Vector3I, Vector3I, Vector3, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I min, in Vector3I max, in Vector3 newHSV, in bool playSound, in DBNull arg5, in DBNull arg6)
		{
			@this.OnColorBlock(min, max, newHSV, playSound);
		}
	}

	protected sealed class SkinGridFriendlyRequest<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Boolean : ICallSite<MyCubeGrid, MyBlockVisuals, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockVisuals visuals, in bool playSound, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SkinGridFriendlyRequest(visuals, playSound);
		}
	}

	protected sealed class OnSkinGridFriendly<>Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Boolean : ICallSite<MyCubeGrid, MyBlockVisuals, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyBlockVisuals visuals, in bool playSound, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSkinGridFriendly(visuals, playSound);
		}
	}

	protected sealed class SkinBlockRequest<>VRageMath_Vector3I#VRageMath_Vector3I#Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Boolean : ICallSite<MyCubeGrid, Vector3I, Vector3I, MyBlockVisuals, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I min, in Vector3I max, in MyBlockVisuals visuals, in bool playSound, in DBNull arg5, in DBNull arg6)
		{
			@this.SkinBlockRequest(min, max, visuals, playSound);
		}
	}

	protected sealed class OnSkinBlock<>VRageMath_Vector3I#VRageMath_Vector3I#Sandbox_Game_Entities_MyCubeGrid<>MyBlockVisuals#System_Boolean : ICallSite<MyCubeGrid, Vector3I, Vector3I, MyBlockVisuals, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I min, in Vector3I max, in MyBlockVisuals visuals, in bool playSound, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSkinBlock(min, max, visuals, playSound);
		}
	}

	protected sealed class OnConvertToDynamic<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnConvertToDynamic();
		}
	}

	protected sealed class ConvertToStatic<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ConvertToStatic();
		}
	}

	protected sealed class BlockIntegrityChanged<>VRageMath_Vector3I#System_Single#System_Single#VRage_Game_ModAPI_MyIntegrityChangeEnum#System_Int64 : ICallSite<MyCubeGrid, Vector3I, float, float, MyIntegrityChangeEnum, long, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I pos, in float buildIntegrity, in float integrity, in MyIntegrityChangeEnum integrityChangeType, in long grinderOwner, in DBNull arg6)
		{
			@this.BlockIntegrityChanged(pos, buildIntegrity, integrity, integrityChangeType, grinderOwner);
		}
	}

	protected sealed class BlockStockpileChanged<>VRageMath_Vector3I#System_Collections_Generic_List`1<Sandbox_Game_Entities_MyStockpileItem> : ICallSite<MyCubeGrid, Vector3I, List<MyStockpileItem>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I pos, in List<MyStockpileItem> items, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.BlockStockpileChanged(pos, items);
		}
	}

	protected sealed class PasteBlocksToGridServer_Implementation<>System_Collections_Generic_List`1<VRage_Game_MyObjectBuilder_CubeGrid>#System_Int64#System_Boolean#System_Collections_Generic_List`1<System_UInt64> : ICallSite<MyCubeGrid, List<MyObjectBuilder_CubeGrid>, long, bool, List<ulong>, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<MyObjectBuilder_CubeGrid> gridsToMerge, in long inventoryEntityId, in bool instantBuild, in List<ulong> clientDLCIDs, in DBNull arg5, in DBNull arg6)
		{
			@this.PasteBlocksToGridServer_Implementation(gridsToMerge, inventoryEntityId, instantBuild, clientDLCIDs);
		}
	}

	protected sealed class PasteBlocksToGridClient_Implementation<>VRage_Game_MyObjectBuilder_CubeGrid#VRageMath_MatrixI : ICallSite<MyCubeGrid, MyObjectBuilder_CubeGrid, MatrixI, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyObjectBuilder_CubeGrid gridToMerge, in MatrixI mergeTransform, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PasteBlocksToGridClient_Implementation(gridToMerge, mergeTransform);
		}
	}

	protected sealed class StationClosingDenied<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.StationClosingDenied();
		}
	}

	protected sealed class OnGridClosedRequest<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnGridClosedRequest();
		}
	}

	protected sealed class TryPasteGrid_Implementation<>Sandbox_Game_Entities_MyCubeGrid<>MyPasteGridParameters : ICallSite<IMyEventOwner, MyPasteGridParameters, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in MyPasteGridParameters parameters, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			TryPasteGrid_Implementation(parameters);
		}
	}

	protected sealed class ShowPasteFailedOperation<> : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			ShowPasteFailedOperation();
		}
	}

	protected sealed class SendHudNotificationAfterPaste<> : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SendHudNotificationAfterPaste();
		}
	}

	protected sealed class OnBonesReceived<>System_Int32#System_Collections_Generic_List`1<System_Byte> : ICallSite<MyCubeGrid, int, List<byte>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in int segmentsCount, in List<byte> boneByteList, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnBonesReceived(segmentsCount, boneByteList);
		}
	}

	protected sealed class OnBonesMultiplied<>VRageMath_Vector3I#System_Single : ICallSite<MyCubeGrid, Vector3I, float, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I blockLocation, in float multiplier, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnBonesMultiplied(blockLocation, multiplier);
		}
	}

	protected sealed class RelfectorStateRecived<>VRage_MyMultipleEnabledEnum : ICallSite<MyCubeGrid, MyMultipleEnabledEnum, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyMultipleEnabledEnum value, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RelfectorStateRecived(value);
		}
	}

	protected sealed class OnStockpileFillRequest<>VRageMath_Vector3I#System_Int64#System_Byte : ICallSite<MyCubeGrid, Vector3I, long, byte, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I blockPosition, in long ownerEntityId, in byte inventoryIndex, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnStockpileFillRequest(blockPosition, ownerEntityId, inventoryIndex);
		}
	}

	protected sealed class OnPowerProducerStateRequest<>VRage_MyMultipleEnabledEnum#System_Boolean : ICallSite<MyCubeGrid, MyMultipleEnabledEnum, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyMultipleEnabledEnum enabledState, in bool localGridOnly, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnPowerProducerStateRequest(enabledState, localGridOnly);
		}
	}

	protected sealed class OnConvertedToShipRequest<>Sandbox_Game_Entities_MyCubeGrid<>MyTestDynamicReason : ICallSite<MyCubeGrid, MyTestDynamicReason, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in MyTestDynamicReason reason, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnConvertedToShipRequest(reason);
		}
	}

	protected sealed class OnConvertToShipFailed<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnConvertToShipFailed();
		}
	}

	protected sealed class OnConvertedToStationRequest<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnConvertedToStationRequest();
		}
	}

	protected sealed class OnChangeOwnerRequest<>System_Int64#System_Int64#VRage_Game_MyOwnershipShareModeEnum : ICallSite<MyCubeGrid, long, long, MyOwnershipShareModeEnum, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long blockId, in long owner, in MyOwnershipShareModeEnum shareMode, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnChangeOwnerRequest(blockId, owner, shareMode);
		}
	}

	protected sealed class OnChangeOwner<>System_Int64#System_Int64#VRage_Game_MyOwnershipShareModeEnum : ICallSite<MyCubeGrid, long, long, MyOwnershipShareModeEnum, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long blockId, in long owner, in MyOwnershipShareModeEnum shareMode, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnChangeOwner(blockId, owner, shareMode);
		}
	}

	protected sealed class ToggleHandbrakeRequest<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ToggleHandbrakeRequest();
		}
	}

	protected sealed class SetHandbrakeRequest<>System_Boolean : ICallSite<MyCubeGrid, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in bool enable, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SetHandbrakeRequest(enable);
		}
	}

	protected sealed class ReceiveHandbrakeRequestResult<>Sandbox_Game_Entities_MyCubeGrid<>HandbrakeToggleResult#System_String : ICallSite<MyCubeGrid, HandbrakeToggleResult, string, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in HandbrakeToggleResult result, in string message, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ReceiveHandbrakeRequestResult(result, message);
		}
	}

	protected sealed class ToggleParkStateRequest<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ToggleParkStateRequest();
		}
	}

	protected sealed class SetParkStateRequest<>System_Boolean : ICallSite<MyCubeGrid, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in bool park, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SetParkStateRequest(park);
		}
	}

	protected sealed class ReceiveParkRequestResult<>Sandbox_Game_Entities_MyCubeGrid<>HandbrakeToggleResult#System_String : ICallSite<MyCubeGrid, HandbrakeToggleResult, string, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in HandbrakeToggleResult result, in string message, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ReceiveParkRequestResult(result, message);
		}
	}

	protected sealed class OnChangeGridOwner<>System_Int64#VRage_Game_MyOwnershipShareModeEnum : ICallSite<MyCubeGrid, long, MyOwnershipShareModeEnum, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long playerId, in MyOwnershipShareModeEnum shareMode, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnChangeGridOwner(playerId, shareMode);
		}
	}

	protected sealed class OnRemoveSplit<>System_Collections_Generic_List`1<VRageMath_Vector3I> : ICallSite<MyCubeGrid, List<Vector3I>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in List<Vector3I> removedBlocks, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnRemoveSplit(removedBlocks);
		}
	}

	protected sealed class OnChangeDisplayNameRequest<>System_String : ICallSite<MyCubeGrid, string, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in string displayName, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnChangeDisplayNameRequest(displayName);
		}
	}

	protected sealed class OnModifyGroupSuccess<>System_String#System_Collections_Generic_List`1<System_Int64> : ICallSite<MyCubeGrid, string, List<long>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in string name, in List<long> blocks, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnModifyGroupSuccess(name, blocks);
		}
	}

	protected sealed class OnChangeShareRequest<>VRage_Game_MyOwnershipShareModeEnum#System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest> : ICallSite<IMyEventOwner, MyOwnershipShareModeEnum, List<MySingleOwnershipRequest>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in MyOwnershipShareModeEnum shareMode, in List<MySingleOwnershipRequest> requests, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnChangeShareRequest(shareMode, requests);
		}
	}

	protected sealed class AddChangeOwnersRequestServerside<>VRage_Game_MyOwnershipShareModeEnum#System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest> : ICallSite<IMyEventOwner, MyOwnershipShareModeEnum, List<MySingleOwnershipRequest>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in MyOwnershipShareModeEnum shareMode, in List<MySingleOwnershipRequest> requests, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			AddChangeOwnersRequestServerside(shareMode, requests);
		}
	}

	protected sealed class OnChangeShareModeSuccess<>VRage_Game_MyOwnershipShareModeEnum#System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest> : ICallSite<IMyEventOwner, MyOwnershipShareModeEnum, List<MySingleOwnershipRequest>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in MyOwnershipShareModeEnum shareMode, in List<MySingleOwnershipRequest> requests, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnChangeShareModeSuccess(shareMode, requests);
		}
	}

	protected sealed class RemoveAllOwnershipChangeRequests<>System_Collections_Generic_List`1<System_Int64> : ICallSite<IMyEventOwner, List<long>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in List<long> blockIds, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RemoveAllOwnershipChangeRequests(blockIds);
		}
	}

	protected sealed class RemoveSpecificOwnershipChangeRequests<>System_Collections_Generic_List`1<System_Int64>#System_Collections_Generic_List`1<System_Guid> : ICallSite<IMyEventOwner, List<long>, List<Guid>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in List<long> blockIds, in List<Guid> batches, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RemoveSpecificOwnershipChangeRequests(blockIds, batches);
		}
	}

	protected sealed class OnChangeOwnersRequestConfirmation<>System_Guid#System_Int64#System_Boolean : ICallSite<IMyEventOwner, Guid, long, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in Guid requestBatchGuid, in long gridId, in bool confirmation, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnChangeOwnersRequestConfirmation(requestBatchGuid, gridId, confirmation);
		}
	}

	protected sealed class CancelPendingTransferRequestsServerSide<>System_Guid#System_Int64#System_Int64 : ICallSite<IMyEventOwner, Guid, long, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in Guid requestBatchGuid, in long gridId, in long ownerId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			CancelPendingTransferRequestsServerSide(requestBatchGuid, gridId, ownerId);
		}
	}

	protected sealed class CancelPendingTransferRequests<>System_Guid#System_Int64#System_Int64 : ICallSite<IMyEventOwner, Guid, long, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in Guid requestBatchGuid, in long gridId, in long owner, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			CancelPendingTransferRequests(requestBatchGuid, gridId, owner);
		}
	}

	protected sealed class CancelPendingTransferRequests<>System_Guid#System_Int64#System_UInt64 : ICallSite<IMyEventOwner, Guid, long, ulong, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in Guid requestBatchGuid, in long gridId, in ulong sender, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			CancelPendingTransferRequests(requestBatchGuid, gridId, sender);
		}
	}

	protected sealed class AddChangeOwnersRequestClientside<>System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest> : ICallSite<IMyEventOwner, List<MySingleOwnershipRequest>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in List<MySingleOwnershipRequest> requests, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			AddChangeOwnersRequestClientside(requests);
		}
	}

	protected sealed class RemoveOwnershipChangeRequests<>System_UInt64#System_Int64 : ICallSite<IMyEventOwner, ulong, long, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in ulong senderId, in long ownerId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RemoveOwnershipChangeRequests(senderId, ownerId);
		}
	}

	protected sealed class OnChangeOwnersSuccess<>System_Collections_Generic_List`1<Sandbox_Game_Entities_MyCubeGrid<>MySingleOwnershipRequest> : ICallSite<IMyEventOwner, List<MySingleOwnershipRequest>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in List<MySingleOwnershipRequest> requests, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnChangeOwnersSuccess(requests);
		}
	}

	protected sealed class OnLogHierarchy<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnLogHierarchy();
		}
	}

	protected sealed class DepressurizeEffect<>VRageMath_Vector3I#VRageMath_Vector3I : ICallSite<MyCubeGrid, Vector3I, Vector3I, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3I from, in Vector3I to, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DepressurizeEffect(from, to);
		}
	}

	protected sealed class InvokeJumpInternal<>System_Boolean : ICallSite<MyCubeGrid, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in bool initiate, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.InvokeJumpInternal(initiate);
		}
	}

	protected sealed class OnAbortJump<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnAbortJump();
		}
	}

	protected sealed class OnJumpRequested<>VRageMath_Vector3D#System_Int64#System_Single#System_Nullable`1<System_Int64> : ICallSite<MyCubeGrid, Vector3D, long, float, long?, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3D jumpTarget, in long userId, in float jumpDriveDelay, in long? driveEntityId, in DBNull arg5, in DBNull arg6)
		{
			@this.OnJumpRequested(jumpTarget, userId, jumpDriveDelay, driveEntityId);
		}
	}

	protected sealed class OnJumpSuccess<>VRageMath_Vector3D#System_Int64#System_Single#System_Nullable`1<System_Int64> : ICallSite<MyCubeGrid, Vector3D, long, float, long?, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in Vector3D jumpTarget, in long userId, in float jumpDriveDelay, in long? driveEntityId, in DBNull arg5, in DBNull arg6)
		{
			@this.OnJumpSuccess(jumpTarget, userId, jumpDriveDelay, driveEntityId);
		}
	}

	protected sealed class PlayParticleBroadcast<>System_String#System_Boolean : ICallSite<MyCubeGrid, string, bool, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in string particleName, in bool smoke, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.PlayParticleBroadcast(particleName, smoke);
		}
	}

	protected sealed class RemoveContainerDropComponent<>System_Int64 : ICallSite<MyCubeGrid, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long blockId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RemoveContainerDropComponent(blockId);
		}
	}

	protected sealed class StopSmoke<> : ICallSite<MyCubeGrid, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.StopSmoke();
		}
	}

	protected sealed class ContainerOpened<>System_Int64 : ICallSite<MyCubeGrid, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long entityId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ContainerOpened(entityId);
		}
	}

	protected sealed class CompetetiveContainerOpened<>System_Int64#System_Int32#VRageMath_Color : ICallSite<MyCubeGrid, long, int, Color, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long entityId, in int time, in Color color, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.CompetetiveContainerOpened(entityId, time, color);
		}
	}

	protected sealed class MergeGrid_MergeClient<>System_Int64#VRage_SerializableVector3I#VRageMath_Base6Directions<>Direction#VRageMath_Base6Directions<>Direction#VRageMath_Vector3I : ICallSite<MyCubeGrid, long, SerializableVector3I, Base6Directions.Direction, Base6Directions.Direction, Vector3I, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long gridId, in SerializableVector3I gridOffset, in Base6Directions.Direction gridForward, in Base6Directions.Direction gridUp, in Vector3I mergingBlockPos, in DBNull arg6)
		{
			@this.MergeGrid_MergeClient(gridId, gridOffset, gridForward, gridUp, mergingBlockPos);
		}
	}

	protected sealed class MergeGrid_MergeBlockClient<>System_Int64#VRage_SerializableVector3I#VRageMath_Base6Directions<>Direction#VRageMath_Base6Directions<>Direction : ICallSite<MyCubeGrid, long, SerializableVector3I, Base6Directions.Direction, Base6Directions.Direction, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCubeGrid @this, in long gridId, in SerializableVector3I gridOffset, in Base6Directions.Direction gridForward, in Base6Directions.Direction gridUp, in DBNull arg5, in DBNull arg6)
		{
			@this.MergeGrid_MergeBlockClient(gridId, gridOffset, gridForward, gridUp);
		}
	}

	protected class m_isSolarOccluded<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isSolarOccluded;
			ISyncType result = (isSolarOccluded = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_isSolarOccluded = (Sync<bool, SyncDirection.FromServer>)isSolarOccluded;
			return result;
		}
	}

	protected class m_isElectricityDisrupted<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isElectricityDisrupted;
			ISyncType result = (isElectricityDisrupted = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_isElectricityDisrupted = (Sync<bool, SyncDirection.FromServer>)isElectricityDisrupted;
			return result;
		}
	}

	protected class m_empImmunitySeconds<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType empImmunitySeconds;
			ISyncType result = (empImmunitySeconds = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_empImmunitySeconds = (Sync<int, SyncDirection.FromServer>)empImmunitySeconds;
			return result;
		}
	}

	protected class m_handBrakeSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType handBrakeSync;
			ISyncType result = (handBrakeSync = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_handBrakeSync = (Sync<bool, SyncDirection.BothWays>)handBrakeSync;
			return result;
		}
	}

	protected class m_dampenersEnabled<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType dampenersEnabled;
			ISyncType result = (dampenersEnabled = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_dampenersEnabled = (Sync<bool, SyncDirection.BothWays>)dampenersEnabled;
			return result;
		}
	}

	protected class m_markedAsTrash<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType markedAsTrash;
			ISyncType result = (markedAsTrash = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_markedAsTrash = (Sync<bool, SyncDirection.FromServer>)markedAsTrash;
			return result;
		}
	}

	protected class m_isNpcSpawnedGrid<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isNpcSpawnedGrid;
			ISyncType result = (isNpcSpawnedGrid = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_isNpcSpawnedGrid = (Sync<bool, SyncDirection.FromServer>)isNpcSpawnedGrid;
			return result;
		}
	}

	protected class m_isPowerSwitchOn<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isPowerSwitchOn;
			ISyncType result = (isPowerSwitchOn = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_isPowerSwitchOn = (Sync<bool, SyncDirection.BothWays>)isPowerSwitchOn;
			return result;
		}
	}

	protected class GridGeneralDamageModifier<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType gridGeneralDamageModifier;
			ISyncType result = (gridGeneralDamageModifier = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).GridGeneralDamageModifier = (Sync<float, SyncDirection.FromServer>)gridGeneralDamageModifier;
			return result;
		}
	}

	protected class m_isRespawnGrid<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isRespawnGrid;
			ISyncType result = (isRespawnGrid = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_isRespawnGrid = (Sync<bool, SyncDirection.BothWays>)isRespawnGrid;
			return result;
		}
	}

	protected class m_destructibleBlocks<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType destructibleBlocks;
			ISyncType result = (destructibleBlocks = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_destructibleBlocks = (Sync<bool, SyncDirection.BothWays>)destructibleBlocks;
			return result;
		}
	}

	protected class m_immune<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType immune;
			ISyncType result = (immune = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).m_immune = (Sync<bool, SyncDirection.FromServer>)immune;
			return result;
		}
	}

	protected class m_editable<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType editable;
			ISyncType result = (editable = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyCubeGrid)P_0).m_editable = (Sync<bool, SyncDirection.BothWays>)editable;
			return result;
		}
	}

	protected class ForceLockMotors<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType forceLockMotors;
			ISyncType result = (forceLockMotors = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).ForceLockMotors = (Sync<bool, SyncDirection.FromServer>)forceLockMotors;
			return result;
		}
	}

	protected class MassSyncProperty<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType massSyncProperty;
			ISyncType result = (massSyncProperty = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyCubeGrid)P_0).MassSyncProperty = (Sync<float, SyncDirection.FromServer>)massSyncProperty;
			return result;
		}
	}

	private class Sandbox_Game_Entities_MyCubeGrid<>Actor : IActivator, IActivator<MyCubeGrid>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyCubeGrid();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyCubeGrid CreateInstance()
		{
			return new MyCubeGrid();
		}

		MyCubeGrid IActivator<MyCubeGrid>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public static WorkPriority WorkPriority;

	private static readonly int BLOCK_LIMIT_FOR_LARGE_DESTRUCTION;

	private static readonly int TRASH_HIGHLIGHT;

	private const float PASTE_GRIDS_SPEED_REDUCTION_FOR_SAFETY = 10f;

	private static MyCubeGridHitInfo m_hitInfoTmp;

	private static HashSet<MyBlockLocation> m_tmpBuildList;

	private static List<Vector3I> m_tmpPositionListReceive;

	private static List<Vector3I> m_tmpPositionListSend;

	private List<Vector3I> m_removeBlockQueue = new List<Vector3I>();

	private List<Vector3I> m_destroyBlockQueue = new List<Vector3I>();

	private List<Vector3I> m_destructionDeformationQueue = new List<Vector3I>();

	private List<BlockPositionId> m_destroyBlockWithIdQueue = new List<BlockPositionId>();

	private List<BlockPositionId> m_removeBlockWithIdQueue = new List<BlockPositionId>();

	[ThreadStatic]
	private static List<byte> m_boneByteList;

	private List<long> m_tmpBlockIdList = new List<long>();

	private HashSet<MyCubeBlock> m_inventoryBlocks = new HashSet<MyCubeBlock>();

	private HashSet<MyCubeBlock> m_unsafeBlocks = new HashSet<MyCubeBlock>();

	private HashSet<MyDecoy> m_decoys;

	private bool m_isRazeBatchDelayed;

	private MyDelayedRazeBatch m_delayedRazeBatch;

	public HashSet<MyCockpit> m_occupiedBlocks = new HashSet<MyCockpit>();

	private Vector3 m_gravity = Vector3.Zero;

	public bool HasMechanicalTopPenindingReattach;

	public HashSet<MyMechanicalConnectionBlockBase> BlocksWaitingOnAttachUpdate = new HashSet<MyMechanicalConnectionBlockBase>();

	private readonly Sync<bool, SyncDirection.FromServer> m_isSolarOccluded;

	private readonly Sync<bool, SyncDirection.FromServer> m_isElectricityDisrupted;

	private readonly Sync<int, SyncDirection.FromServer> m_empImmunitySeconds;

	private readonly Sync<bool, SyncDirection.BothWays> m_handBrakeSync;

	private readonly Sync<bool, SyncDirection.BothWays> m_dampenersEnabled;

	private static List<MyObjectBuilder_CubeGrid> m_recievedGrids;

	public bool IsAccessibleForProgrammableBlock = true;

	private bool m_largeDestroyInProgress;

	private readonly Sync<bool, SyncDirection.FromServer> m_markedAsTrash;

	private int m_trashHighlightCounter;

	private static MySoundPair m_explosionSound;

	private int m_lockedByCount;

	private readonly Sync<bool, SyncDirection.FromServer> m_isNpcSpawnedGrid;

	public long LastSelectedProductionBlockId;

	internal Action<MyInventoryBase> OnAnyBlockInventoryChanged;

	private MyUpdateTiersGridPresence m_gridPresenceTier;

	private MyUpdateTiersPlayerPresence m_playerPresenceTier;

	private float m_totalBoneDisplacement;

	private static float m_precalculatedCornerBonesDisplacementDistance;

	internal MyVoxelSegmentation BonesToSend = new MyVoxelSegmentation();

	private MyVoxelSegmentation m_bonesToSendSecond = new MyVoxelSegmentation();

	private int m_bonesSendCounter;

	private MyDirtyRegion m_dirtyRegion = new MyDirtyRegion();

	private MyDirtyRegion m_dirtyRegionParallel = new MyDirtyRegion();

	private MyCubeSize m_gridSizeEnum;

	private Vector3I m_min = Vector3I.MaxValue;

	private Vector3I m_max = Vector3I.MinValue;

	private readonly ConcurrentDictionary<Vector3I, MyCube> m_cubes = new ConcurrentDictionary<Vector3I, MyCube>(Vector3I.Comparer);

	private readonly FastResourceLock m_cubeLock = new FastResourceLock();

	private bool m_canHavePhysics = true;

	private readonly HashSet<MySlimBlock> m_cubeBlocks = new HashSet<MySlimBlock>();

	private MyConcurrentList<MyCubeBlock> m_fatBlocks = new MyConcurrentList<MyCubeBlock>(100);

	private MyLocalityGrouping m_explosions = new MyLocalityGrouping(MyLocalityGrouping.GroupingMode.Overlaps);

	private Dictionary<Vector3, int> m_colorStatistics = new Dictionary<Vector3, int>();

	private int m_PCU;

	private MyParticleEffect m_smokeParticle;

	private readonly int HUD_NOTIFICATION_TIMEOUT = 5000;

	private int m_lastTimeDisplayedPaintFail;

	private Sync<bool, SyncDirection.BothWays> m_isPowerSwitchOn;

	private HashSet<MyCubeBlock> m_processedBlocks = new HashSet<MyCubeBlock>();

	private ConcurrentCachingHashSet<MyCubeBlock> m_blocksForDraw = new ConcurrentCachingHashSet<MyCubeBlock>();

	private List<MyCubeGrid> m_tmpGrids = new List<MyCubeGrid>();

	private readonly List<MyPhysicsBody> m_tmpReinsertBodies = new List<MyPhysicsBody>();

	private MyTestDisconnectsReason m_disconnectsDirty;

	private bool m_blocksForDamageApplicationDirty;

	private bool m_boundsDirty;

	private int m_lastUpdatedDirtyBounds;

	private HashSet<MySlimBlock> m_blocksForDamageApplication = new HashSet<MySlimBlock>();

	private List<MySlimBlock> m_blocksForDamageApplicationCopy = new List<MySlimBlock>();

	private bool m_updatingDirty;

	private int m_resolvingSplits;

	private HashSet<Vector3UByte> m_tmpBuildFailList = new HashSet<Vector3UByte>();

	private List<Vector3UByte> m_tmpBuildOffsets = new List<Vector3UByte>();

	private List<MySlimBlock> m_tmpBuildSuccessBlocks = new List<MySlimBlock>();

	private MyCubeGridRenderData m_renderData;

	private bool m_hasCubeGridRender;

	private static List<Vector3I> m_tmpBlockPositions;

	[ThreadStatic]
	private static List<MySlimBlock> m_tmpBlockListReceive;

	[ThreadStatic]
	private static List<MyCockpit> m_tmpOccupiedCockpitsPerThread;

	[ThreadStatic]
	private static List<MyObjectBuilder_BlockGroup> m_tmpBlockGroupsPerThread;

	[ThreadStatic]
	private static List<MyCubeGrid> m_tmpGroupNodes;

	public bool CloseGrid;

	public bool HasShipSoundEvents;

	public int NumberOfReactors;

	public int NpcClaimSecondsRemaining = -1;

	public long NpcClaimSecondsRemainingUpdateTime;

	public long NpcClaimSecondsRemainingUpdateRequestTime;

	public readonly Sync<float, SyncDirection.FromServer> GridGeneralDamageModifier;

	internal MyGridSkeleton Skeleton;

	public readonly BlockTypeCounter BlockCounter = new BlockTypeCounter();

	public Dictionary<MyObjectBuilderType, int> BlocksCounters = new Dictionary<MyObjectBuilderType, int>();

	private const float m_gizmoMaxDistanceFromCamera = 100f;

	private const float m_gizmoDrawLineScale = 0.002f;

	private bool m_isStatic;

	private float m_speed;

	public Vector3I? XSymmetryPlane;

	public Vector3I? YSymmetryPlane;

	public Vector3I? ZSymmetryPlane;

	public bool XSymmetryOdd;

	public bool YSymmetryOdd;

	public bool ZSymmetryOdd;

	private readonly Sync<bool, SyncDirection.BothWays> m_isRespawnGrid;

	public int m_playedTime;

	public bool ControlledFromTurret;

	private readonly Sync<bool, SyncDirection.BothWays> m_destructibleBlocks;

	private readonly Sync<bool, SyncDirection.FromServer> m_immune;

	private Sync<bool, SyncDirection.BothWays> m_editable;

	internal readonly List<MyBlockGroup> BlockGroups = new List<MyBlockGroup>();

	internal MyCubeGridOwnershipManager m_ownershipManager;

	public MyProjectorBase Projector;

	public Dictionary<long, int> IdentityAuthorshipBlockCount = new Dictionary<long, int>();

	public readonly Sync<bool, SyncDirection.FromServer> ForceLockMotors;

	public readonly Sync<float, SyncDirection.FromServer> MassSyncProperty;

	private bool m_isMarkedForEarlyDeactivation;

	public bool BeingCreatedInSplit;

	public Action<bool> GridPresenceUpdate;

	public bool CreatePhysics;

	public bool InternalInitFinished;

	private static readonly HashSet<MyResourceSinkComponent> m_tmpSinks;

	private static List<LocationIdentity> m_tmpLocationsAndIdsSend;

	private static List<Tuple<Vector3I, ushort>> m_tmpLocationsAndIdsReceive;

	private MyTestDynamicReason m_testDynamic;

	public MyTerminalBlock MainCockpit;

	public MyTerminalBlock MainRemoteControl;

	private float PREDICTION_SWITCH_TIME = 5f;

	private int PREDICTION_SWITCH_MIN_COUNTER = 30;

	private bool m_inventoryMassDirty;

	private bool m_dirtyRegionScheduled;

	private static List<MyVoxelBase> m_overlappingVoxelsTmp;

	private static HashSet<MyVoxelBase> m_rootVoxelsToCutTmp;

	private static ConcurrentQueue<MyTuple<int, MyVoxelBase, Vector3I, Vector3I>> m_notificationQueue;

	private int m_standAloneBlockCount;

	private List<DeformationPostponedItem> m_deformationPostponed = new List<DeformationPostponedItem>();

	private static MyConcurrentPool<List<DeformationPostponedItem>> m_postponedListsPool;

	private Action m_OnUpdateDirtyCompleted;

	private Action m_UpdateDirtyInternal;

	private bool m_bonesSending;

	private WorkData m_workData = new WorkData();

	[ThreadStatic]
	private static HashSet<MyEntity> m_tmpQueryCubeBlocks;

	[ThreadStatic]
	private static HashSet<MySlimBlock> m_tmpQuerySlimBlocks;

	private static readonly Vector3I[] m_tmpBlockSurroundingOffsets;

	private MyHudNotification m_inertiaDampenersNotification;

	private MyGridClientState m_lastNetState;

	private List<long> m_targetingList = new List<long>();

	private bool m_targetingListIsWhitelist;

	private bool m_usesTargetingList;

	private Action m_convertToShipResult;

	private long m_closestParentId;

	private bool m_isClientPredicted;

	private bool m_forceDisablePrediction;

	private bool m_allowPrediction = true;

	private Action m_pendingGridReleases;

	private Action<MatrixD> m_updateMergingGrids;

	private const float GRID_PLACING_AREA_FIX_VALUE = 0.11f;

	private const string EXPORT_DIRECTORY = "ExportedModels";

	private const string SOURCE_DIRECTORY = "SourceModels";

	private static readonly List<MyObjectBuilder_CubeGrid[]> m_prefabs;

	[ThreadStatic]
	private static List<MyEntity> m_tmpResultListPerThread;

	private static readonly List<MyVoxelBase> m_tmpVoxelList;

	private static int materialID;

	private static Vector2 tumbnailMultiplier;

	private static float m_maxDimensionPreviousRow;

	private static Vector3D m_newPositionForPlacedObject;

	private const int m_numRowsForPlacedObjects = 4;

	private static List<MyLineSegmentOverlapResult<MyEntity>> m_lineOverlapList;

	[ThreadStatic]
	private static List<HkBodyCollision> m_physicsBoxQueryListPerThread;

	[ThreadStatic]
	private static List<HkBodyCollision> m_physicsBoxQueryListPerThread2;

	[ThreadStatic]
	private static Dictionary<Vector3I, MySlimBlock> m_tmpCubeSet;

	private readonly MyDisconnectHelper m_disconnectHelper = new MyDisconnectHelper();

	private static readonly List<NeighborOffsetIndex> m_neighborOffsetIndices;

	private static readonly List<float> m_neighborDistances;

	private static readonly List<Vector3I> m_neighborOffsets;

	[ThreadStatic]
	private static MyRandom m_deformationRng;

	[ThreadStatic]
	private static List<Vector3I> m_cacheRayCastCellsPerThread;

	[ThreadStatic]
	private static Dictionary<Vector3I, ConnectivityResult> m_cacheNeighborBlocksPerThread;

	[ThreadStatic]
	private static List<MyCubeBlockDefinition.MountPoint> m_cacheMountPointsAPerThread;

	[ThreadStatic]
	private static List<MyCubeBlockDefinition.MountPoint> m_cacheMountPointsBPerThread;

	private static readonly MyComponentList m_buildComponents;

	[ThreadStatic]
	private static List<MyPhysics.HitInfo> m_tmpHitListPerThread;

	private static readonly HashSet<Vector3UByte> m_tmpAreaMountpointPass;

	private static readonly AreaConnectivityTest m_areaOverlapTest;

	private static readonly HashSet<Tuple<MySlimBlock, ushort?>> m_tmpBlocksInMultiBlock;

	private static readonly List<MySlimBlock> m_tmpSlimBlocks;

	[ThreadStatic]
	private static List<int> m_tmpMultiBlockIndicesPerThread;

	private static readonly Type m_gridSystemsType;

	private static readonly List<Vector3I> m_tmpLocations;

	[ThreadStatic]
	private static Ref<HkBoxShape> m_lastQueryBoxPerThread;

	[ThreadStatic]
	private static MatrixD m_lastQueryTransform;

	private const double ROTATION_PRECISION = 0.0010000000474974513;

	private static readonly List<QueuedUpdateChange> m_pendingAddedUpdates;

	private readonly List<Update>[] m_updateQueues = new List<Update>[4];

	private int m_totalQueuedParallelUpdates;

	private int m_totalQueuedSynchronousUpdatesBefore;

	private int m_totalQueuedSynchronousUpdatesAfter;

	private MyParallelUpdateFlags m_previousUpdateFlags;

	private UpdateQueue m_updateInProgress;

	private bool m_hasDelayedUpdate;

	public const int OnLockToolbarPosition = 0;

	public const int OnUnLockToolbarPosition = 1;

	private static readonly ConcurrentDictionary<MethodInfo, string> m_methodNames;

	public static int DebugUpdateHistoryDuration;

	public HashSet<MyCubeBlock> Inventories => m_inventoryBlocks;

	public HashSetReader<MyCubeBlock> UnsafeBlocks => m_unsafeBlocks;

	public HashSetReader<MyDecoy> Decoys => m_decoys;

	public HashSetReader<MyCockpit> OccupiedBlocks => m_occupiedBlocks;

	public Vector3 NaturalGravity => m_gravity;

	public bool HasMechanicalBlocksWaitingOnAttachUpdate
	{
		get
		{
			if (!HasMechanicalTopPenindingReattach)
			{
				return BlocksWaitingOnAttachUpdate.Count > 0;
			}
			return true;
		}
	}

	public SyncType SyncType { get; set; }

	internal float IntegrityMass { get; set; }

	public int LockedByCount
	{
		get
		{
			return m_lockedByCount;
		}
		private set
		{
			m_lockedByCount = value;
		}
	}

	public int RvoAgentId { get; set; }

	public bool IsNpcSpawnedGrid
	{
		get
		{
			return m_isNpcSpawnedGrid.Value;
		}
		set
		{
			if (m_isNpcSpawnedGrid.Value != value)
			{
				m_isNpcSpawnedGrid.Value = value;
			}
		}
	}

	public bool IsPowerSwitchOn => m_isPowerSwitchOn.Value;

	public bool IsParked
	{
		get
		{
			if (!GridSystems.WheelSystem.IsParked && !GridSystems.LandingSystem.IsParked)
			{
				return GridSystems.ConveyorSystem.IsParked;
			}
			return true;
		}
	}

	public bool IsSmokeParticleActive
	{
		get
		{
			if (m_smokeParticle != null)
			{
				return !m_smokeParticle.IsStopped;
			}
			return false;
		}
	}

	public int NumberOfGridColors => m_colorStatistics.Count;

	public ConcurrentCachingHashSet<Vector3I> DirtyBlocks
	{
		get
		{
			m_dirtyRegion.Cubes.ApplyChanges();
			return m_dirtyRegion.Cubes;
		}
	}

	public MyCubeGridRenderData RenderData => m_renderData;

	public bool HasCubeGridRender => m_hasCubeGridRender;

	public ConcurrentCachingHashSet<MyCubeBlock> BlocksForDraw => m_blocksForDraw;

	public bool IsSplit { get; set; }

	private static List<MyCockpit> m_tmpOccupiedCockpits => MyUtils.Init(ref m_tmpOccupiedCockpitsPerThread);

	private static List<MyObjectBuilder_BlockGroup> m_tmpBlockGroups => MyUtils.Init(ref m_tmpBlockGroupsPerThread);

	public MyCubeGridSystems GridSystems { get; private set; }

	public bool IsStatic
	{
		get
		{
			return m_isStatic;
		}
		private set
		{
			if (m_isStatic != value)
			{
				m_isStatic = value;
				if (m_isStatic)
				{
					Speed = 0f;
				}
				NotifyIsStaticChanged(m_isStatic);
			}
		}
	}

	public bool DampenersEnabled => m_dampenersEnabled;

	public bool MarkedAsTrash => m_markedAsTrash;

	public bool IsUnsupportedStation { get; private set; }

	public float GridSize { get; private set; }

	public float GridScale { get; private set; }

	public float GridSizeHalf { get; private set; }

	public Vector3 GridSizeHalfVector { get; private set; }

	public float GridSizeQuarter { get; private set; }

	public Vector3 GridSizeQuarterVector { get; private set; }

	public Vector3 LinearVelocity
	{
		get
		{
			if (IsStatic)
			{
				return Vector3.Zero;
			}
			if (Physics != null)
			{
				return Physics.LinearVelocityUnsafe;
			}
			return Vector3.Zero;
		}
	}

	public float Speed
	{
		get
		{
			return m_speed;
		}
		private set
		{
			float num = (float)Math.Round(value, 2);
			if (m_speed != num)
			{
				m_speed = num;
				SpeedChanged.InvokeIfNotNull(this);
			}
		}
	}

	public float GridSizeR { get; private set; }

	public Vector3I Min => m_min;

	public Vector3I Max => m_max;

	public bool IsRespawnGrid
	{
		get
		{
			return m_isRespawnGrid;
		}
		set
		{
			m_isRespawnGrid.Value = value;
		}
	}

	public bool InitFromClipboard { get; set; }

	public bool DestructibleBlocks
	{
		get
		{
			return m_destructibleBlocks;
		}
		set
		{
			m_destructibleBlocks.Value = value;
		}
	}

	public bool Immune
	{
		get
		{
			return m_immune;
		}
		set
		{
			m_immune.Value = value;
		}
	}

	public bool Editable
	{
		get
		{
			return m_editable;
		}
		set
		{
			m_editable.Value = value;
		}
	}

	public bool BlocksDestructionEnabled
	{
		get
		{
			if (MySession.Static.Settings.DestructibleBlocks)
			{
				if ((bool)m_destructibleBlocks)
				{
					return !m_immune;
				}
				return false;
			}
			return false;
		}
	}

	public List<long> SmallOwners
	{
		get
		{
			if (m_ownershipManager != null && m_ownershipManager.NeedRecalculateOwners)
			{
				m_ownershipManager.RecalculateOwnersThreadSafe();
			}
			if (m_ownershipManager == null)
			{
				return null;
			}
			return m_ownershipManager.SmallOwners;
		}
	}

	public List<long> BigOwners
	{
		get
		{
			if (m_ownershipManager == null)
			{
				return null;
			}
			if (m_ownershipManager.NeedRecalculateOwners)
			{
				m_ownershipManager.RecalculateOwnersThreadSafe();
			}
			List<long> bigOwners = m_ownershipManager.BigOwners;
			if (bigOwners.Count == 0)
			{
				if (!MyEntities.IsAsyncUpdateInProgress && Thread.CurrentThread != MySandboxGame.Static.UpdateThread)
				{
					return bigOwners;
				}
				MyCubeGrid parent = MyGridPhysicalHierarchy.Static.GetParent(this);
				if (parent != null)
				{
					MyEntity entityConnectingToParent = MyGridPhysicalHierarchy.Static.GetEntityConnectingToParent(this);
					bool flag = entityConnectingToParent is IMyLandingGear;
					bool flag2 = entityConnectingToParent is IMyShipConnector;
					if (entityConnectingToParent != null && !flag && !flag2)
					{
						bigOwners = parent.BigOwners;
					}
				}
			}
			return bigOwners;
		}
	}

	internal Dictionary<long, int> FunctionalBlocksByOwner => m_ownershipManager?.PlayerOwnedValidBlocks;

	public MyCubeSize GridSizeEnum
	{
		get
		{
			return m_gridSizeEnum;
		}
		set
		{
			m_gridSizeEnum = value;
			GridSize = MyDefinitionManager.Static.GetCubeSize(value);
			GridSizeHalf = GridSize / 2f;
			GridSizeHalfVector = new Vector3(GridSizeHalf);
			GridSizeQuarter = GridSize / 4f;
			GridSizeQuarterVector = new Vector3(GridSizeQuarter);
			GridSizeR = 1f / GridSize;
		}
	}

	public new MyGridPhysics Physics
	{
		get
		{
			return (MyGridPhysics)base.Physics;
		}
		set
		{
			base.Physics = value;
		}
	}

	public int ShapeCount
	{
		get
		{
			if (Physics == null)
			{
				return 0;
			}
			return Physics.Shape.ShapeCount;
		}
	}

	public MyEntityThrustComponent EntityThrustComponent => Components.Get<MyEntityThrustComponent>();

	public bool IsMarkedForEarlyDeactivation
	{
		get
		{
			return m_isMarkedForEarlyDeactivation;
		}
		set
		{
			if (m_isMarkedForEarlyDeactivation != value)
			{
				m_isMarkedForEarlyDeactivation = value;
				if (Sync.IsServer)
				{
					Schedule(UpdateQueue.OnceAfterSimulation, CheckEarlyDeactivation, 3);
				}
			}
		}
	}

	public bool IsBlockTrasferInProgress { get; private set; }

	public bool IsBlockAreaChange { get; private set; }

	public bool IsGenerated { get; internal set; }

	public MyUpdateTiersGridPresence GridPresenceTier
	{
		get
		{
			return m_gridPresenceTier;
		}
		set
		{
			if (m_gridPresenceTier != value)
			{
				m_gridPresenceTier = value;
				GridPresenceTierChanged.InvokeIfNotNull(this);
			}
		}
	}

	public MyUpdateTiersPlayerPresence PlayerPresenceTier
	{
		get
		{
			return m_playerPresenceTier;
		}
		set
		{
			if (m_playerPresenceTier != value)
			{
				m_playerPresenceTier = value;
				PlayerPresenceTierChanged.InvokeIfNotNull(this);
			}
		}
	}

	public float Mass
	{
		get
		{
			if (Physics == null)
			{
				return 0f;
			}
			if (!Sync.IsServer && IsStatic && Physics != null && Physics.Shape != null)
			{
				if (!Physics.Shape.MassProperties.HasValue)
				{
					return 0f;
				}
				return Physics.Shape.MassProperties.Value.Mass;
			}
			return Physics.Mass;
		}
	}

	public static int GridCounter { get; private set; }

	public int BlocksCount => m_cubeBlocks.Count;

	public int BlocksPCU
	{
		get
		{
			return m_PCU;
		}
		set
		{
			m_PCU = value;
		}
	}

	public HashSet<MySlimBlock> CubeBlocks => m_cubeBlocks;

	internal MyTestDynamicReason TestDynamic
	{
		get
		{
			return m_testDynamic;
		}
		set
		{
			if (m_testDynamic != value)
			{
				m_testDynamic = value;
				if (Sync.IsServer)
				{
					Schedule(UpdateQueue.OnceAfterSimulation, CheckConvertToDynamic, 4);
				}
			}
		}
	}

	internal MyRenderComponentCubeGrid CubeGridRender
	{
		get
		{
			return (MyRenderComponentCubeGrid)Render;
		}
		set
		{
			Render = value;
		}
	}

	public long LocalCoordSystem { get; set; }

	public bool IsSolarOccluded => m_isSolarOccluded;

	public bool IsElectricityDisrupted => m_isElectricityDisrupted;

	public int EmpImmunitySeconds => m_empImmunitySeconds;

	internal bool NeedsPerFrameDraw
	{
		get
		{
			if (!MyFakes.OPTIMIZE_GRID_UPDATES)
			{
				return true;
			}
			int num = (int)(0u | (IsDirty() ? 1u : 0u) | ((ShowCenterOfMass || ShowGridPivot || ShowSenzorGizmos || ShowGravityGizmos || ShowAntennaGizmos) ? 1u : 0u)) | ((MyFakes.ENABLE_GRID_SYSTEM_UPDATE && GridSystems.NeedsPerFrameDraw) ? 1 : 0);
			BlocksForDraw.ApplyChanges();
			return (byte)((uint)num | ((BlocksForDraw.Count > 0) ? 1u : 0u) | (MarkedAsTrash ? 1u : 0u)) != 0;
		}
	}

	public override bool IsTransparentForJumpDrive => false;

	public bool IsLargeDestroyInProgress
	{
		get
		{
			if (m_destroyBlockQueue.Count <= BLOCK_LIMIT_FOR_LARGE_DESTRUCTION)
			{
				return m_largeDestroyInProgress;
			}
			return true;
		}
	}

	public bool UsesTargetingList => m_usesTargetingList;

	public long ClosestParentId
	{
		get
		{
			return m_closestParentId;
		}
		set
		{
			if (m_closestParentId != value)
			{
				if (MyEntities.TryGetEntityById(m_closestParentId, out MyCubeGrid entity, true))
				{
					MyGridPhysicalHierarchy.Static.RemoveNonGridNode(entity, this);
				}
				if (MyEntities.TryGetEntityById(value, out entity, false))
				{
					m_closestParentId = value;
					MyGridPhysicalHierarchy.Static.AddNonGridNode(entity, this);
				}
				else
				{
					m_closestParentId = 0L;
				}
			}
		}
	}

	public bool IsClientPredicted
	{
		get
		{
			return m_isClientPredicted;
		}
		private set
		{
			if (m_isClientPredicted != value)
			{
				m_isClientPredicted = value;
				if (!Sync.IsServer)
				{
					Schedule(UpdateQueue.OnceAfterSimulation, ClientPredictionStaticCheck, 5);
				}
			}
		}
	}

	public bool IsClientPredictedWheel { get; private set; }

	public bool IsClientPredictedCar { get; private set; }

	public bool ForceDisablePrediction
	{
		get
		{
			return m_forceDisablePrediction;
		}
		set
		{
			if (m_forceDisablePrediction != value)
			{
				m_forceDisablePrediction = value;
				CheckPredictionFlagScheduling();
			}
		}
	}

	public bool AllowPrediction
	{
		get
		{
			return m_allowPrediction;
		}
		set
		{
			if (m_allowPrediction != value)
			{
				m_allowPrediction = value;
				CheckPredictionFlagScheduling();
			}
		}
	}

	public int TrashHighlightCounter => m_trashHighlightCounter;

	public Vector3D ShootOrigin
	{
		get
		{
			if (MainCockpit != null)
			{
				return MainCockpit.WorldMatrix.Translation;
			}
			return MyGridPhysicalGroupData.GetGroupSharedProperties(this).CoMWorld;
		}
	}

	public MyDefinitionBase GetAmmoDefinition
	{
		get
		{
			foreach (MyCockpit occupiedBlock in OccupiedBlocks)
			{
				MyShipController current;
				if ((current = occupiedBlock) != null)
				{
					return current.GetAmmoDefinition;
				}
			}
			return null;
		}
	}

	public float MaxShootRange
	{
		get
		{
			if (GetAmmoDefinition is MyAmmoDefinition myAmmoDefinition)
			{
				return myAmmoDefinition.MaxTrajectory;
			}
			return 0f;
		}
	}

	private static List<MyEntity> m_tmpResultList => MyUtils.Init(ref m_tmpResultListPerThread);

	public static bool ShowSenzorGizmos { get; set; }

	public static bool ShowGravityGizmos { get; set; }

	public static bool ShowAntennaGizmos { get; set; }

	public static bool ShowCenterOfMass { get; set; }

	public static bool ShowAiInfo { get; set; }

	public static bool ShowGridPivot { get; set; }

	private static List<HkBodyCollision> m_physicsBoxQueryList => MyUtils.Init(ref m_physicsBoxQueryListPerThread);

	private static List<HkBodyCollision> m_physicsBoxQueryList2 => MyUtils.Init(ref m_physicsBoxQueryListPerThread2);

	private static List<Vector3I> m_cacheRayCastCells => MyUtils.Init(ref m_cacheRayCastCellsPerThread);

	private static Dictionary<Vector3I, ConnectivityResult> m_cacheNeighborBlocks => MyUtils.Init(ref m_cacheNeighborBlocksPerThread);

	private static List<MyCubeBlockDefinition.MountPoint> m_cacheMountPointsA => MyUtils.Init(ref m_cacheMountPointsAPerThread);

	private static List<MyCubeBlockDefinition.MountPoint> m_cacheMountPointsB => MyUtils.Init(ref m_cacheMountPointsBPerThread);

	private static List<MyPhysics.HitInfo> m_tmpHitList => MyUtils.Init(ref m_tmpHitListPerThread);

	private static List<int> m_tmpMultiBlockIndices => MyUtils.Init(ref m_tmpMultiBlockIndicesPerThread);

	private static Ref<HkBoxShape> m_lastQueryBox
	{
		get
		{
			if (m_lastQueryBoxPerThread == null)
			{
				m_lastQueryBoxPerThread = new Ref<HkBoxShape>();
				m_lastQueryBoxPerThread.Value = new HkBoxShape(Vector3.One);
			}
			return m_lastQueryBoxPerThread;
		}
	}

	public IEnumerable<KeyValuePair<DebugUpdateRecord, DebugUpdateStats>> LastUpdates
	{
		get
		{
			throw new InvalidOperationException("Feature only available in DEBUG builds.");
		}
	}

	public override MyGameLogicComponent GameLogic
	{
		get
		{
			return base.GameLogic;
		}
		set
		{
			if (value != null && value.EntityUpdate)
			{
				Schedule(UpdateQueue.BeforeSimulation, value.UpdateBeforeSimulation);
				Schedule(UpdateQueue.AfterSimulation, value.UpdateAfterSimulation);
			}
			else if (GameLogic != null)
			{
				DeSchedule(UpdateQueue.BeforeSimulation, GameLogic.UpdateBeforeSimulation);
				DeSchedule(UpdateQueue.AfterSimulation, GameLogic.UpdateAfterSimulation);
			}
			base.GameLogic = value;
		}
	}

	public MyParallelUpdateFlags UpdateFlags
	{
		get
		{
			MyParallelUpdateFlags myParallelUpdateFlags = NeedsUpdate.GetParallel();
			if (m_totalQueuedParallelUpdates > 0)
			{
				myParallelUpdateFlags |= MyParallelUpdateFlags.EACH_FRAME_PARALLEL;
			}
			return myParallelUpdateFlags;
		}
	}

	string VRage.Game.ModAPI.Ingame.IMyCubeGrid.CustomName
	{
		get
		{
			return DisplayName;
		}
		set
		{
			if (IsAccessibleForProgrammableBlock)
			{
				ChangeDisplayNameRequest(value);
			}
		}
	}

	string VRage.Game.ModAPI.IMyCubeGrid.CustomName
	{
		get
		{
			return DisplayName;
		}
		set
		{
			ChangeDisplayNameRequest(value);
		}
	}

	List<long> VRage.Game.ModAPI.IMyCubeGrid.BigOwners => BigOwners;

	List<long> VRage.Game.ModAPI.IMyCubeGrid.SmallOwners => SmallOwners;

	bool VRage.Game.ModAPI.IMyCubeGrid.IsRespawnGrid
	{
		get
		{
			return IsRespawnGrid;
		}
		set
		{
			IsRespawnGrid = value;
		}
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.IsStatic
	{
		get
		{
			return IsStatic;
		}
		set
		{
			if (value)
			{
				RequestConversionToStation();
			}
			else
			{
				RequestConversionToShip(null);
			}
		}
	}

	Vector3I? VRage.Game.ModAPI.IMyCubeGrid.XSymmetryPlane
	{
		get
		{
			return XSymmetryPlane;
		}
		set
		{
			XSymmetryPlane = value;
		}
	}

	Vector3I? VRage.Game.ModAPI.IMyCubeGrid.YSymmetryPlane
	{
		get
		{
			return YSymmetryPlane;
		}
		set
		{
			YSymmetryPlane = value;
		}
	}

	Vector3I? VRage.Game.ModAPI.IMyCubeGrid.ZSymmetryPlane
	{
		get
		{
			return ZSymmetryPlane;
		}
		set
		{
			ZSymmetryPlane = value;
		}
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.XSymmetryOdd
	{
		get
		{
			return XSymmetryOdd;
		}
		set
		{
			XSymmetryOdd = value;
		}
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.YSymmetryOdd
	{
		get
		{
			return YSymmetryOdd;
		}
		set
		{
			YSymmetryOdd = value;
		}
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.ZSymmetryOdd
	{
		get
		{
			return ZSymmetryOdd;
		}
		set
		{
			ZSymmetryOdd = value;
		}
	}

	MyUpdateTiersGridPresence VRage.Game.ModAPI.IMyCubeGrid.GridPresenceTier => GridPresenceTier;

	MyUpdateTiersPlayerPresence VRage.Game.ModAPI.IMyCubeGrid.PlayerPresenceTier => PlayerPresenceTier;

	IMyResourceDistributorComponent VRage.Game.ModAPI.IMyCubeGrid.ResourceDistributor => GridSystems.ResourceDistributor;

	public IMyGridConveyorSystem ConveyorSystem => GridSystems.ConveyorSystem;

	IMyGridWeaponSystem VRage.Game.ModAPI.IMyCubeGrid.WeaponSystem => GridSystems.WeaponSystem;

	IMyGridControlSystem VRage.Game.ModAPI.IMyCubeGrid.ControlSystem => GridSystems.ControlSystem;

	IMyGridJumpDriveSystem VRage.Game.ModAPI.IMyCubeGrid.JumpSystem => GridSystems.JumpSystem;

	IMyGridGasSystem VRage.Game.ModAPI.IMyCubeGrid.GasSystem => GridSystems.GasSystem ?? null;

	public event Action<SyncBase> SyncPropertyChanged
	{
		add
		{
			SyncType.PropertyChanged += value;
		}
		remove
		{
			SyncType.PropertyChanged -= value;
		}
	}

	public event Action<MyCubeGrid, Vector3I, Vector3I> OnMinMaxChanged;

	public event Action<MyCubeGrid> OnSolarOccludedChanged;

	public event Action<bool> PowerSwitchChanged;

	public event Action<VRage.Game.ModAPI.IMyCubeGrid> SpeedChanged;

	public event Action<MyCubeGrid> GridPresenceTierChanged;

	public event Action<MyCubeGrid> PlayerPresenceTierChanged;

	public event Action<VRage.Game.ModAPI.IMyCubeGrid> OnNaturalGravityChanged;

	public event Action<MySlimBlock> OnBlockAdded;

	public static event Action<MySlimBlock> OnBlockAddedGlobally;

	public static event Action<MySlimBlock> OnBlockRemovedGlobally;

	public static event Action<MyCubeGrid, MyCubeGrid> OnBlocksChangeFinishedGlobally;

	public event Action<MyCubeBlock> OnFatBlockAdded;

	public event Action<MySlimBlock> OnBlockRemoved;

	public event Action<MyCubeBlock> OnFatBlockRemoved;

	public event Action<MySlimBlock> OnBlockIntegrityChanged;

	public event Action<MySlimBlock> OnBlockClosed;

	public event Action<MyCubeBlock> OnFatBlockClosed;

	public event Action<MyCubeGrid> OnMassPropertiesChanged;

	public event Action<MyCubeGrid> OnMaxThrustChanged;

	public event Action<MyCubeGrid> OnDynamicNPCGridOrSubgridShooting;

	public static event Action<MyCubeGrid> OnSplitGridCreated;

	public event Action<MyCubeGrid> OnBlockOwnershipChanged;

	[Obsolete("Use OnStaticChanged")]
	public event Action<bool> OnIsStaticChanged;

	public event Action<MyCubeGrid, bool> OnStaticChanged;

	public event Action<MyCubeGrid, MyCubeGrid> OnGridSplit;

	public event Action<MyCubeGrid, MyCubeGrid> OnGridMerge;

	public event Action<MyCubeGrid> OnGridMarkedDirty;

	public event Action<MyCubeGrid> OnHierarchyUpdated;

	internal event Action<MyGridLogicalGroupData> AddedToLogicalGroup;

	internal event Action RemovedFromLogicalGroup;

	public event Action<int> OnHavokSystemIDChanged;

	public event Action<MyCubeGrid> OnNameChanged;

	public event Action<MyCubeGrid> OnGridChanged;

	public event Action<MyCubeGrid, GridLinkTypeEnum> OnConnectionChanged;

	public event Action<MyCubeGrid, GridLinkTypeEnum> OnConnectionChangeCompleted;

	public event Action<VRage.Game.ModAPI.IMySlimBlock, float, MyHitInfo?, long> OnGridBlockDamaged;

	public event Action<IMyCharacter> OnTargetLocked;

	public event Action OnTargetLockLost;

	public event Action OnDeschedule;

	event Action<VRage.Game.ModAPI.IMySlimBlock> VRage.Game.ModAPI.IMyCubeGrid.OnBlockAdded
	{
		add
		{
			OnBlockAdded += GetDelegate(value);
		}
		remove
		{
			OnBlockAdded -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMySlimBlock> VRage.Game.ModAPI.IMyCubeGrid.OnBlockRemoved
	{
		add
		{
			OnBlockRemoved += GetDelegate(value);
		}
		remove
		{
			OnBlockRemoved -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.OnBlockOwnershipChanged
	{
		add
		{
			OnBlockOwnershipChanged += GetDelegate(value);
		}
		remove
		{
			OnBlockOwnershipChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.OnGridChanged
	{
		add
		{
			OnGridChanged += GetDelegate(value);
		}
		remove
		{
			OnGridChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid, VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.OnGridSplit
	{
		add
		{
			OnGridSplit += GetDelegate(value);
		}
		remove
		{
			OnGridSplit -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid, bool> VRage.Game.ModAPI.IMyCubeGrid.OnIsStaticChanged
	{
		add
		{
			OnStaticChanged += GetDelegate(value);
		}
		remove
		{
			OnStaticChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMySlimBlock> VRage.Game.ModAPI.IMyCubeGrid.OnBlockIntegrityChanged
	{
		add
		{
			OnBlockIntegrityChanged += GetDelegate(value);
		}
		remove
		{
			OnBlockIntegrityChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.GridPresenceTierChanged
	{
		add
		{
			GridPresenceTierChanged += GetDelegate(value);
		}
		remove
		{
			GridPresenceTierChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.PlayerPresenceTierChanged
	{
		add
		{
			PlayerPresenceTierChanged += GetDelegate(value);
		}
		remove
		{
			PlayerPresenceTierChanged -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid, VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.OnGridMerge
	{
		add
		{
			OnGridMerge += GetDelegate(value);
		}
		remove
		{
			OnGridMerge -= GetDelegate(value);
		}
	}

	event Action<VRage.Game.ModAPI.IMyCubeGrid> VRage.Game.ModAPI.IMyCubeGrid.OnMaxThrustChanged
	{
		add
		{
			OnMaxThrustChanged += GetDelegate(value);
		}
		remove
		{
			OnMaxThrustChanged -= GetDelegate(value);
		}
	}

	static MyCubeGrid()
	{
		WorkPriority = WorkPriority.VeryHigh;
		BLOCK_LIMIT_FOR_LARGE_DESTRUCTION = 3;
		TRASH_HIGHLIGHT = 300;
		m_tmpBuildList = new HashSet<MyBlockLocation>();
		m_tmpPositionListReceive = new List<Vector3I>();
		m_tmpPositionListSend = new List<Vector3I>();
		m_recievedGrids = new List<MyObjectBuilder_CubeGrid>();
		m_explosionSound = new MySoundPair("WepSmallWarheadExpl", useLog: false);
		m_precalculatedCornerBonesDisplacementDistance = 0f;
		m_tmpBlockPositions = new List<Vector3I>();
		m_tmpSinks = new HashSet<MyResourceSinkComponent>();
		m_tmpLocationsAndIdsSend = new List<LocationIdentity>();
		m_tmpLocationsAndIdsReceive = new List<Tuple<Vector3I, ushort>>();
		m_notificationQueue = new ConcurrentQueue<MyTuple<int, MyVoxelBase, Vector3I, Vector3I>>();
		m_postponedListsPool = new MyConcurrentPool<List<DeformationPostponedItem>>();
		m_tmpBlockSurroundingOffsets = new Vector3I[27]
		{
			new Vector3I(0, 0, 0),
			new Vector3I(1, 0, 0),
			new Vector3I(-1, 0, 0),
			new Vector3I(0, 0, 1),
			new Vector3I(0, 0, -1),
			new Vector3I(1, 0, 1),
			new Vector3I(-1, 0, 1),
			new Vector3I(1, 0, -1),
			new Vector3I(-1, 0, -1),
			new Vector3I(0, 1, 0),
			new Vector3I(1, 1, 0),
			new Vector3I(-1, 1, 0),
			new Vector3I(0, 1, 1),
			new Vector3I(0, 1, -1),
			new Vector3I(1, 1, 1),
			new Vector3I(-1, 1, 1),
			new Vector3I(1, 1, -1),
			new Vector3I(-1, 1, -1),
			new Vector3I(0, -1, 0),
			new Vector3I(1, -1, 0),
			new Vector3I(-1, -1, 0),
			new Vector3I(0, -1, 1),
			new Vector3I(0, -1, -1),
			new Vector3I(1, -1, 1),
			new Vector3I(-1, -1, 1),
			new Vector3I(1, -1, -1),
			new Vector3I(-1, -1, -1)
		};
		m_prefabs = new List<MyObjectBuilder_CubeGrid[]>();
		m_tmpVoxelList = new List<MyVoxelBase>();
		materialID = 0;
		tumbnailMultiplier = default;
		m_maxDimensionPreviousRow = 0f;
		m_newPositionForPlacedObject = new Vector3D(0.0, 0.0, 0.0);
		m_lineOverlapList = new List<MyLineSegmentOverlapResult<MyEntity>>();
		m_neighborOffsetIndices = new List<NeighborOffsetIndex>(26);
		m_neighborDistances = new List<float>(26);
		m_neighborOffsets = new List<Vector3I>(26);
		m_buildComponents = new MyComponentList();
		m_tmpAreaMountpointPass = new HashSet<Vector3UByte>();
		m_areaOverlapTest = new AreaConnectivityTest();
		m_tmpBlocksInMultiBlock = new HashSet<Tuple<MySlimBlock, ushort?>>();
		m_tmpSlimBlocks = new List<MySlimBlock>();
		m_gridSystemsType = ChooseGridSystemsType();
		m_tmpLocations = new List<Vector3I>();
		m_pendingAddedUpdates = new List<QueuedUpdateChange>();
		m_methodNames = new ConcurrentDictionary<MethodInfo, string>();
		DebugUpdateHistoryDuration = 120;
		for (int i = 0; i < 26; i++)
		{
			m_neighborOffsetIndices.Add((NeighborOffsetIndex)i);
			m_neighborDistances.Add(0f);
			m_neighborOffsets.Add(new Vector3I(0, 0, 0));
		}
		m_neighborOffsets[0] = new Vector3I(1, 0, 0);
		m_neighborOffsets[1] = new Vector3I(-1, 0, 0);
		m_neighborOffsets[2] = new Vector3I(0, 1, 0);
		m_neighborOffsets[3] = new Vector3I(0, -1, 0);
		m_neighborOffsets[4] = new Vector3I(0, 0, 1);
		m_neighborOffsets[5] = new Vector3I(0, 0, -1);
		m_neighborOffsets[6] = new Vector3I(1, 1, 0);
		m_neighborOffsets[7] = new Vector3I(1, -1, 0);
		m_neighborOffsets[8] = new Vector3I(-1, 1, 0);
		m_neighborOffsets[9] = new Vector3I(-1, -1, 0);
		m_neighborOffsets[10] = new Vector3I(0, 1, 1);
		m_neighborOffsets[11] = new Vector3I(0, 1, -1);
		m_neighborOffsets[12] = new Vector3I(0, -1, 1);
		m_neighborOffsets[13] = new Vector3I(0, -1, -1);
		m_neighborOffsets[14] = new Vector3I(1, 0, 1);
		m_neighborOffsets[15] = new Vector3I(1, 0, -1);
		m_neighborOffsets[16] = new Vector3I(-1, 0, 1);
		m_neighborOffsets[17] = new Vector3I(-1, 0, -1);
		m_neighborOffsets[18] = new Vector3I(1, 1, 1);
		m_neighborOffsets[19] = new Vector3I(1, 1, -1);
		m_neighborOffsets[20] = new Vector3I(1, -1, 1);
		m_neighborOffsets[21] = new Vector3I(1, -1, -1);
		m_neighborOffsets[22] = new Vector3I(-1, 1, 1);
		m_neighborOffsets[23] = new Vector3I(-1, 1, -1);
		m_neighborOffsets[24] = new Vector3I(-1, -1, 1);
		m_neighborOffsets[25] = new Vector3I(-1, -1, -1);
		GridCounter = 0;
	}

	public bool SwitchPower()
	{
		m_isPowerSwitchOn.Value = !m_isPowerSwitchOn.Value;
		MyDefinitionId typeId = MyResourceDistributorComponent.ElectricityId;
		GridSystems.ResourceDistributor.SetDataDirty(typeId);
		GridSystems.ResourceDistributor.RecomputeResourceDistribution(ref typeId);
		return m_isPowerSwitchOn;
	}

	internal static bool IsFactionMemberOfBigOwner(List<long> bigOwners, long identityId)
	{
		IMyFaction myFaction = MySession.Static.Factions.TryGetPlayerFaction(identityId);
		if (myFaction == null)
		{
			return false;
		}
		foreach (long bigOwner in bigOwners)
		{
			if (myFaction == MySession.Static.Factions.TryGetPlayerFaction(bigOwner))
			{
				return true;
			}
		}
		return false;
	}

	internal void NotifyMassPropertiesChanged()
	{
		OnMassPropertiesChanged.InvokeIfNotNull(this);
	}

	internal void NotifyBlockAdded(MySlimBlock block)
	{
		IntegrityMass += block.IntegrityMass;
		OnBlockAdded.InvokeIfNotNull(block);
		if (block.FatBlock != null)
		{
			OnFatBlockAdded.InvokeIfNotNull(block.FatBlock);
		}
		GridSystems.OnBlockAdded(block);
		if (InScene && !IsBlockTrasferInProgress && !IsBlockAreaChange)
		{
			OnBlockAddedGlobally.InvokeIfNotNull(block);
		}
	}

	internal static void Unload()
	{
		OnBlockAddedGlobally = null;
		OnBlockRemovedGlobally = null;
		OnBlocksChangeFinishedGlobally = null;
	}

	internal void NotifyBlockRemoved(MySlimBlock block)
	{
		IntegrityMass -= block.IntegrityMass;
		OnBlockRemoved.InvokeIfNotNull(block);
		if (block.FatBlock != null)
		{
			OnFatBlockRemoved.InvokeIfNotNull(block.FatBlock);
		}
		if (!MyEntities.IsClosingAll && MyVisualScriptLogicProvider.BlockDestroyed != null)
		{
			MyVisualScriptLogicProvider.BlockDestroyed((block.FatBlock != null) ? block.FatBlock.Name : string.Empty, Name, block.BlockDefinition.Id.TypeId.ToString(), block.BlockDefinition.Id.SubtypeName);
		}
		MyCubeGrids.NotifyBlockDestroyed(this, block);
		GridSystems.OnBlockRemoved(block);
		if (!MyEntities.IsClosingAll && !IsBlockTrasferInProgress && !MarkedForClose && !IsBlockAreaChange)
		{
			OnBlockRemovedGlobally.InvokeIfNotNull(block);
		}
	}

	internal void NotifyBlockClosed(MySlimBlock block)
	{
		OnBlockClosed.InvokeIfNotNull(block);
		if (block.FatBlock != null)
		{
			OnFatBlockClosed.InvokeIfNotNull(block.FatBlock);
		}
	}

	internal void NotifyBlockIntegrityChanged(MySlimBlock block, bool handWelded)
	{
		OnBlockIntegrityChanged.InvokeIfNotNull(block);
		if (MyVisualScriptLogicProvider.BlockIntegrityChanged != null)
		{
			MyVisualScriptLogicProvider.BlockIntegrityChanged((block.FatBlock != null) ? block.FatBlock.Name : string.Empty, Name, block.BlockDefinition.Id.TypeId.ToString(), block.BlockDefinition.Id.SubtypeName);
		}
		if (block.IsFullIntegrity)
		{
			MyCubeGrids.NotifyBlockFinished(this, block, handWelded);
		}
	}

	internal void NotifyBlockOwnershipChange()
	{
		if (OnBlockOwnershipChanged != null)
		{
			OnBlockOwnershipChanged(this);
		}
		GridSystems.OnBlockOwnershipChanged(this);
	}

	internal void NotifyIsStaticChanged(bool newIsStatic)
	{
		if (OnIsStaticChanged != null)
		{
			OnIsStaticChanged(newIsStatic);
		}
		if (OnStaticChanged != null)
		{
			OnStaticChanged(this, newIsStatic);
		}
	}

	public void RaiseGridChanged()
	{
		OnGridChanged.InvokeIfNotNull(this);
	}

	public void OnTerminalOpened()
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnGridChangedRPC);
	}

	[Event(null, 989)]
	[Reliable]
	[Server(ValidationType.Access)]
	private void OnGridChangedRPC()
	{
		RaiseGridChanged();
	}

	public bool HasMainCockpit()
	{
		return MainCockpit != null;
	}

	public bool IsMainCockpit(MyTerminalBlock cockpit)
	{
		return MainCockpit == cockpit;
	}

	public void SetMainCockpit(MyTerminalBlock cockpit)
	{
		MainCockpit = cockpit;
	}

	public bool HasMainRemoteControl()
	{
		return MainRemoteControl != null;
	}

	public bool IsMainRemoteControl(MyTerminalBlock remoteControl)
	{
		return MainRemoteControl == remoteControl;
	}

	public void SetMainRemoteControl(MyTerminalBlock remoteControl)
	{
		MainRemoteControl = remoteControl;
	}

	public void SetElectricityDisrupted(bool disrupted)
	{
		if (Sync.IsServer)
		{
			m_isElectricityDisrupted.Value = disrupted;
		}
	}

	public void SetEmpImmunitySeconds(int seconds)
	{
		if (Sync.IsServer)
		{
			m_empImmunitySeconds.Value = seconds;
		}
	}

	private void ElectricityDisruptedChanged()
	{
		MyCubeGridGroups.Static.Logical.GetGroup(this)?.GroupData.RefreshElectricityDisruption();
	}

	public int GetFatBlockCount<T>() where T : MyCubeBlock
	{
		int num = 0;
		foreach (MyCubeBlock fatBlock in GetFatBlocks())
		{
			if (fatBlock is T)
			{
				num++;
			}
		}
		return num;
	}

	public MyCubeGrid()
		: this(MyCubeSize.Large)
	{
		GridScale = 1f;
		Render = new MyRenderComponentCubeGrid();
		Render.NeedsDraw = true;
		IsUnsupportedStation = false;
		Hierarchy.QueryAABBImpl = QueryAABB;
		Hierarchy.QuerySphereImpl = QuerySphere;
		Hierarchy.QueryLineImpl = QueryLine;
		Components.Add(new MyGridTargeting());
		MyBlocksPruningStructureComponent myBlocksPruningStructureComponent = new MyBlocksPruningStructureComponent();
		myBlocksPruningStructureComponent.RegisterComponentTypeOwner<IMyHazardSource>();
		Components.Add(myBlocksPruningStructureComponent);
		SyncType = SyncHelpers.Compose(this);
		m_handBrakeSync.ValueChanged += (SyncBase x) =>
		{
			HandBrakeChanged();
		};
		m_dampenersEnabled.ValueChanged += (SyncBase x) =>
		{
			DampenersEnabledChanged();
		};
		m_contactPoint.ValueChanged += (SyncBase x) =>
		{
			OnContactPointChanged();
		};
		m_markedAsTrash.ValueChanged += (SyncBase x) =>
		{
			MarkedAsTrashChanged();
		};
		m_isElectricityDisrupted.ValueChanged += (SyncBase x) =>
		{
			ElectricityDisruptedChanged();
		};
		m_UpdateDirtyInternal = UpdateDirtyInternal;
		m_OnUpdateDirtyCompleted = OnUpdateDirtyCompleted;
	}

	private MyCubeGrid(MyCubeSize gridSize)
	{
		GridScale = 1f;
		GridSizeEnum = gridSize;
		GridSize = MyDefinitionManager.Static.GetCubeSize(gridSize);
		GridSizeHalf = GridSize / 2f;
		GridSizeHalfVector = new Vector3(GridSizeHalf);
		GridSizeQuarter = GridSize / 4f;
		GridSizeQuarterVector = new Vector3(GridSizeQuarter);
		GridSizeR = 1f / GridSize;
		NeedsUpdate = MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		Skeleton = new MyGridSkeleton();
		GridCounter++;
		AddDebugRenderComponent(new MyDebugRenderComponentCubeGrid(this));
		if (MyFakes.ASSERT_CHANGES_IN_SIMULATION)
		{
			OnPhysicsChanged += (MyEntity e) =>
			{
			};
			OnGridSplit += (MyCubeGrid g1, MyCubeGrid g2) =>
			{
			};
		}
	}

	private void M_IsPowerSwitchOn_ValueChanged(SyncBase obj)
	{
		PowerSwitchChanged?.Invoke(m_isPowerSwitchOn);
	}

	private void CreateSystems()
	{
		GridSystems = (MyCubeGridSystems)Activator.CreateInstance(m_gridSystemsType, this);
	}

	public override void Init(MyObjectBuilder_EntityBase objectBuilder)
	{
		InitInternal(objectBuilder, rebuildGrid: true);
		m_isSolarOccluded.SetLocalValue(newValue: true);
		m_isSolarOccluded.ValueChanged += IsSolarOccludedOnValueChanged;
	}

	private void IsSolarOccludedOnValueChanged(SyncBase obj)
	{
		OnSolarOccludedChanged?.InvokeIfNotNull(this);
	}

	[Conditional("DEBUG")]
	private void AssertNonPublicBlock(MyObjectBuilder_CubeBlock block)
	{
		UpgradeCubeBlock(block, out var _);
	}

	[Conditional("DEBUG")]
	private void AssertNonPublicBlocks(MyObjectBuilder_CubeGrid builder)
	{
		foreach (MyObjectBuilder_CubeBlock cubeBlock in builder.CubeBlocks)
		{
			_ = cubeBlock;
		}
	}

	private bool RemoveNonPublicBlock(MyObjectBuilder_CubeBlock block)
	{
		UpgradeCubeBlock(block, out var blockDefinition);
		if (blockDefinition != null && !blockDefinition.Public)
		{
			return true;
		}
		return false;
	}

	private void RemoveNonPublicBlocks(MyObjectBuilder_CubeGrid builder)
	{
		builder.CubeBlocks.RemoveAll((MyObjectBuilder_CubeBlock s) => RemoveNonPublicBlock(s));
	}

	private void InitInternal(MyObjectBuilder_EntityBase objectBuilder, bool rebuildGrid)
	{
		List<MyDefinitionId> list = new List<MyDefinitionId>();
		SyncFlag = true;
		MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = objectBuilder as MyObjectBuilder_CubeGrid;
		if (myObjectBuilder_CubeGrid != null)
		{
			GridSizeEnum = myObjectBuilder_CubeGrid.GridSizeEnum;
		}
		if (Sync.IsServer)
		{
			m_isNpcSpawnedGrid.ValueChanged += IsNpcSpawnedGrid_ValueChanged;
		}
		GridScale = MyDefinitionManager.Static.GetCubeSize(GridSizeEnum) / MyDefinitionManager.Static.GetCubeSizeOriginal(GridSizeEnum);
		base.Init(objectBuilder);
		Init(null, null, null, null);
		if (myObjectBuilder_CubeGrid != null)
		{
			m_destructibleBlocks.SetLocalValue(myObjectBuilder_CubeGrid.DestructibleBlocks);
			m_immune.SetLocalValue(myObjectBuilder_CubeGrid.Immune);
		}
		m_destructibleBlocks.Validate = ValidateModerator;
		m_editable.Validate = ValidateModerator;
		m_isRespawnGrid.Validate = ValidateModerator;
		_ = MyFakes.ASSERT_NON_PUBLIC_BLOCKS;
		if (MyFakes.REMOVE_NON_PUBLIC_BLOCKS)
		{
			RemoveNonPublicBlocks(myObjectBuilder_CubeGrid);
		}
		GridGeneralDamageModifier.SetLocalValue(1f);
		CreateSystems();
		if (myObjectBuilder_CubeGrid != null)
		{
			IsStatic = myObjectBuilder_CubeGrid.IsStatic;
			IsUnsupportedStation = myObjectBuilder_CubeGrid.IsUnsupportedStation;
			CreatePhysics = myObjectBuilder_CubeGrid.CreatePhysics;
			GridSizeEnum = myObjectBuilder_CubeGrid.GridSizeEnum;
			Editable = myObjectBuilder_CubeGrid.Editable;
			m_isPowerSwitchOn.Value = myObjectBuilder_CubeGrid.IsPowered;
			m_isPowerSwitchOn.ValueChanged += M_IsPowerSwitchOn_ValueChanged;
			m_handBrakeSync.Value = myObjectBuilder_CubeGrid.Handbrake;
			m_isNpcSpawnedGrid.SetLocalValue(myObjectBuilder_CubeGrid.IsNpcSpawnedGrid);
			GridSystems.BeforeBlockDeserialization(myObjectBuilder_CubeGrid);
			m_cubes.Clear();
			m_cubeBlocks.Clear();
			m_fatBlocks.Clear();
			m_inventoryBlocks.Clear();
			if (myObjectBuilder_CubeGrid.DisplayName == null)
			{
				DisplayName = MakeCustomName();
			}
			else
			{
				DisplayName = myObjectBuilder_CubeGrid.DisplayName;
			}
			m_tmpOccupiedCockpits.Clear();
			if (Sync.IsServer)
			{
				GridPresenceTier = myObjectBuilder_CubeGrid.GridPresenceTier;
				if (Sync.IsDedicated)
				{
					PlayerPresenceTier = myObjectBuilder_CubeGrid.PlayerPresenceTier;
				}
				else
				{
					PlayerPresenceTier = MyUpdateTiersPlayerPresence.Normal;
				}
			}
			else
			{
				GridPresenceTier = MyUpdateTiersGridPresence.Normal;
				PlayerPresenceTier = MyUpdateTiersPlayerPresence.Normal;
			}
			bool flag = false;
			for (int i = 0; i < myObjectBuilder_CubeGrid.CubeBlocks.Count; i++)
			{
				MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = myObjectBuilder_CubeGrid.CubeBlocks[i];
				if ((myObjectBuilder_CubeBlock.IntegrityPercent < 1f / 65535f || myObjectBuilder_CubeBlock.IntegrityPercent > 1f) && Sync.IsServer)
				{
					myObjectBuilder_CubeBlock.IntegrityPercent = MathHelper.Clamp(myObjectBuilder_CubeBlock.IntegrityPercent, 1f / 65535f, 1f);
				}
				MySlimBlock mySlimBlock = AddBlock(myObjectBuilder_CubeBlock, testMerge: false);
				if (mySlimBlock == null)
				{
					continue;
				}
				if (!list.Contains(mySlimBlock.BlockDefinition.Id))
				{
					list.Add(mySlimBlock.BlockDefinition.Id);
				}
				if (mySlimBlock.FatBlock is MyCockpit)
				{
					MyCockpit myCockpit = mySlimBlock.FatBlock as MyCockpit;
					if (myCockpit.Pilot != null)
					{
						m_tmpOccupiedCockpits.Add(myCockpit);
					}
				}
				if (Sync.IsServer && !flag && m_isNpcSpawnedGrid.Value && MySession.Static.Players.IdentityIsNpc(mySlimBlock.BuiltBy))
				{
					flag = true;
				}
			}
			if (Sync.IsServer && !flag && m_isNpcSpawnedGrid.Value)
			{
				m_isNpcSpawnedGrid.Value = false;
			}
			GridSystems.AfterBlockDeserialization();
			if (myObjectBuilder_CubeGrid.Skeleton != null)
			{
				Skeleton.Deserialize(myObjectBuilder_CubeGrid.Skeleton, GridSize, GridSize);
			}
			RenderData.SetBasePositionHint(Min * GridSize - GridSize);
			if (rebuildGrid)
			{
				RebuildGrid();
			}
			foreach (MyObjectBuilder_BlockGroup blockGroup in myObjectBuilder_CubeGrid.BlockGroups)
			{
				AddGroup(blockGroup);
			}
			if (Physics != null)
			{
				Vector3 vector = myObjectBuilder_CubeGrid.LinearVelocity;
				Vector3 vector2 = myObjectBuilder_CubeGrid.AngularVelocity;
				Vector3.ClampToSphere(ref vector, Physics.GetMaxRelaxedLinearVelocity());
				Vector3.ClampToSphere(ref vector2, Physics.GetMaxRelaxedAngularVelocity());
				Physics.LinearVelocity = vector;
				Physics.AngularVelocity = vector2;
				SetInventoryMassDirty();
			}
			XSymmetryPlane = myObjectBuilder_CubeGrid.XMirroxPlane;
			YSymmetryPlane = myObjectBuilder_CubeGrid.YMirroxPlane;
			ZSymmetryPlane = myObjectBuilder_CubeGrid.ZMirroxPlane;
			XSymmetryOdd = myObjectBuilder_CubeGrid.XMirroxOdd;
			YSymmetryOdd = myObjectBuilder_CubeGrid.YMirroxOdd;
			ZSymmetryOdd = myObjectBuilder_CubeGrid.ZMirroxOdd;
			GridSystems.Init(myObjectBuilder_CubeGrid);
			if (MyFakes.ENABLE_TERMINAL_PROPERTIES)
			{
				m_ownershipManager = new MyCubeGridOwnershipManager();
				m_ownershipManager.Init(this);
			}
			if (Hierarchy != null)
			{
				Hierarchy.OnChildRemoved += Hierarchy_OnChildRemoved;
			}
		}
		ScheduleDirtyRegion();
		Render.CastShadows = true;
		Render.NeedsResolveCastShadow = false;
		foreach (MyCockpit tmpOccupiedCockpit in m_tmpOccupiedCockpits)
		{
			tmpOccupiedCockpit.GiveControlToPilot();
		}
		m_tmpOccupiedCockpits.Clear();
		m_isRespawnGrid.SetLocalValue(myObjectBuilder_CubeGrid.IsRespawnGrid);
		m_playedTime = myObjectBuilder_CubeGrid.playedTime;
		GridGeneralDamageModifier.SetLocalValue(myObjectBuilder_CubeGrid.GridGeneralDamageModifier);
		LocalCoordSystem = myObjectBuilder_CubeGrid.LocalCoordSys;
		m_dampenersEnabled.SetLocalValue(myObjectBuilder_CubeGrid.DampenersEnabled);
		if (myObjectBuilder_CubeGrid.TargetingTargets != null)
		{
			m_targetingList = myObjectBuilder_CubeGrid.TargetingTargets;
		}
		m_targetingListIsWhitelist = myObjectBuilder_CubeGrid.TargetingWhitelist;
		m_usesTargetingList = m_targetingList.Count > 0 || m_targetingListIsWhitelist;
		if (myObjectBuilder_CubeGrid.TargetingTargets != null)
		{
			m_targetingList = myObjectBuilder_CubeGrid.TargetingTargets;
		}
		m_targetingListIsWhitelist = myObjectBuilder_CubeGrid.TargetingWhitelist;
		m_usesTargetingList = m_targetingList.Count > 0 || m_targetingListIsWhitelist;
		if (Sync.IsServer && myObjectBuilder_CubeGrid.IsNpcSpawnedGrid && myObjectBuilder_CubeGrid.NPCGridClaimElapsed.HasValue)
		{
			MySession.Static.NPCGridClaimSystem.RequestSetFramesElapsed(EntityId, myObjectBuilder_CubeGrid.NPCGridClaimElapsed);
		}
		if (BlocksPCU > 10000)
		{
			MyLog.Default.WriteLine($"Initialized large grid {DisplayName} {BlocksPCU} PCU");
		}
		InternalInitFinished = true;
	}

	private bool ValidateModerator(bool newvalue)
	{
		if (MyEventContext.Current.Sender.Value == 0L)
		{
			return true;
		}
		if (MySession.Static.GetUserPromoteLevel(MyEventContext.Current.Sender.Value) >= MyPromoteLevel.Moderator)
		{
			return true;
		}
		return false;
	}

	private void IsNpcSpawnedGrid_ValueChanged(SyncBase obj)
	{
		if ((bool)m_isNpcSpawnedGrid)
		{
			MySession.Static.NPCGridClaimSystem.RequestRegisterGrid(EntityId);
		}
		else
		{
			MySession.Static.NPCGridClaimSystem.RequestUnregisterGrid(EntityId);
		}
	}

	public void RemoveNPCBlocks()
	{
		if (!Sync.IsServer)
		{
			return;
		}
		List<long> list = new List<long>();
		List<long> list2 = new List<long>();
		foreach (MySlimBlock cubeBlock in CubeBlocks)
		{
			if (!list.Contains(cubeBlock.BuiltBy) && !list2.Contains(cubeBlock.BuiltBy))
			{
				if (MySession.Static.Players.IdentityIsNpc(cubeBlock.BuiltBy))
				{
					list.Add(cubeBlock.BuiltBy);
				}
				else
				{
					list2.Add(cubeBlock.BuiltBy);
				}
			}
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RemoveBlocksBuiltByIDs, list);
	}

	private void Hierarchy_OnChildRemoved(VRage.ModAPI.IMyEntity obj)
	{
		m_fatBlocks.Remove(obj as MyCubeBlock);
	}

	public void SetSolarOcclusion(bool isOccluded)
	{
		if (Sync.IsServer)
		{
			m_isSolarOccluded.Value = isOccluded;
		}
	}

	private static MyCubeGrid CreateGridForSplit(MyCubeGrid originalGrid, long newEntityId)
	{
		if (!(MyObjectBuilderSerializerKeen.CreateNewObject(typeof(MyObjectBuilder_CubeGrid)) is MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid))
		{
			MyLog.Default.WriteLine("CreateForSplit builder shouldn't be null! Original Grid info: " + originalGrid.ToString());
			return null;
		}
		myObjectBuilder_CubeGrid.EntityId = newEntityId;
		myObjectBuilder_CubeGrid.GridSizeEnum = originalGrid.GridSizeEnum;
		myObjectBuilder_CubeGrid.IsStatic = originalGrid.IsStatic;
		myObjectBuilder_CubeGrid.PersistentFlags = originalGrid.Render.PersistentFlags;
		myObjectBuilder_CubeGrid.PositionAndOrientation = new MyPositionAndOrientation(originalGrid.WorldMatrix);
		myObjectBuilder_CubeGrid.DampenersEnabled = originalGrid.m_dampenersEnabled;
		myObjectBuilder_CubeGrid.IsPowered = originalGrid.m_isPowerSwitchOn;
		myObjectBuilder_CubeGrid.IsUnsupportedStation = originalGrid.IsUnsupportedStation;
		myObjectBuilder_CubeGrid.GridPresenceTier = originalGrid.GridPresenceTier;
		myObjectBuilder_CubeGrid.PlayerPresenceTier = originalGrid.PlayerPresenceTier;
		myObjectBuilder_CubeGrid.IsNpcSpawnedGrid = originalGrid.IsNpcSpawnedGrid;
		if (myObjectBuilder_CubeGrid.IsNpcSpawnedGrid)
		{
			myObjectBuilder_CubeGrid.NPCGridClaimElapsed = MySession.Static.NPCGridClaimSystem?.GetFramesElapsed(originalGrid.EntityId) ?? 0;
		}
		if (!(MyEntities.CreateFromObjectBuilderNoinit(myObjectBuilder_CubeGrid) is MyCubeGrid myCubeGrid))
		{
			return null;
		}
		myCubeGrid.InitInternal(myObjectBuilder_CubeGrid, rebuildGrid: false);
		OnSplitGridCreated.InvokeIfNotNull(myCubeGrid);
		return myCubeGrid;
	}

	public static void RemoveSplit(MyCubeGrid originalGrid, List<MySlimBlock> blocks, int offset, int count, bool sync = true)
	{
		for (int i = offset; i < offset + count; i++)
		{
			if (blocks.Count <= i)
			{
				continue;
			}
			MySlimBlock mySlimBlock = blocks[i];
			if (mySlimBlock != null)
			{
				if (mySlimBlock.FatBlock != null)
				{
					originalGrid.Hierarchy.RemoveChild(mySlimBlock.FatBlock);
				}
				originalGrid.RemoveBlockInternal(mySlimBlock, close: true, markDirtyDisconnects: false);
				originalGrid.Physics.AddDirtyBlock(mySlimBlock);
			}
		}
		originalGrid.RemoveEmptyBlockGroups();
		if (sync && Sync.IsServer)
		{
			originalGrid.AnnounceRemoveSplit(blocks);
		}
	}

	public MyCubeGrid SplitByPlane(PlaneD plane)
	{
		m_tmpSlimBlocks.Clear();
		MyCubeGrid result = null;
		PlaneD plane2 = PlaneD.Transform(plane, PositionComp.WorldMatrixNormalizedInv);
		foreach (MySlimBlock block in GetBlocks())
		{
			BoundingBoxD boundingBoxD = new BoundingBoxD(block.Min * GridSize, block.Max * GridSize);
			boundingBoxD.Inflate(GridSize / 2f);
			if (boundingBoxD.Intersects(plane2) == PlaneIntersectionType.Back)
			{
				m_tmpSlimBlocks.Add(block);
			}
		}
		if (m_tmpSlimBlocks.Count != 0)
		{
			result = CreateSplit(this, m_tmpSlimBlocks, sync: true, 0L);
			m_tmpSlimBlocks.Clear();
		}
		return result;
	}

	public static MyCubeGrid CreateSplit(MyCubeGrid originalGrid, List<MySlimBlock> blocks, bool sync = true, long newEntityId = 0L)
	{
		MyCubeGrid myCubeGrid = CreateGridForSplit(originalGrid, newEntityId);
		if (myCubeGrid == null)
		{
			return null;
		}
		Vector3D centerOfMassWorld = originalGrid.Physics.CenterOfMassWorld;
		MyEntities.Add(myCubeGrid);
		MoveBlocks(originalGrid, myCubeGrid, blocks, 0, blocks.Count);
		myCubeGrid.RebuildGrid();
		if (!myCubeGrid.IsStatic)
		{
			myCubeGrid.Physics.UpdateMass();
		}
		if (originalGrid.IsStatic)
		{
			myCubeGrid.TestDynamic = MyTestDynamicReason.GridSplit;
			originalGrid.TestDynamic = MyTestDynamicReason.GridSplit;
		}
		myCubeGrid.Physics.AngularVelocity = originalGrid.Physics.AngularVelocity;
		myCubeGrid.Physics.LinearVelocity = originalGrid.Physics.GetVelocityAtPoint(myCubeGrid.Physics.CenterOfMassWorld);
		originalGrid.UpdatePhysicsShape();
		if (!originalGrid.IsStatic)
		{
			originalGrid.Physics.UpdateMass();
		}
		Vector3 vector = Vector3.Cross(originalGrid.Physics.AngularVelocity, originalGrid.Physics.CenterOfMassWorld - centerOfMassWorld);
		originalGrid.Physics.LinearVelocity = originalGrid.Physics.LinearVelocity + vector;
		if (originalGrid.OnGridSplit != null)
		{
			originalGrid.OnGridSplit(originalGrid, myCubeGrid);
		}
		if (sync)
		{
			if (!Sync.IsServer)
			{
				return myCubeGrid;
			}
			m_tmpBlockPositions.Clear();
			foreach (MySlimBlock block in blocks)
			{
				m_tmpBlockPositions.Add(block.Position);
			}
			MyMultiplayer.RemoveForClientIfIncomplete(originalGrid);
			MyMultiplayer.RaiseEvent(originalGrid, (MyCubeGrid x) => x.CreateSplit_Implementation, m_tmpBlockPositions, myCubeGrid.EntityId);
		}
		return myCubeGrid;
	}

	[Event(null, 1715)]
	[Reliable]
	[Broadcast]
	public void CreateSplit_Implementation(List<Vector3I> blocks, long newEntityId)
	{
		using (MyUtils.ReuseCollection(ref m_tmpBlockListReceive))
		{
			foreach (Vector3I block in blocks)
			{
				MySlimBlock cubeBlock = GetCubeBlock(block);
				if (cubeBlock == null)
				{
					MySandboxGame.Log.WriteLine("Block was null when trying to create a grid split. Desync?");
				}
				else
				{
					m_tmpBlockListReceive.Add(cubeBlock);
				}
			}
			CreateSplit(this, m_tmpBlockListReceive, sync: false, newEntityId);
		}
	}

	public static void CreateSplits(MyCubeGrid originalGrid, List<MySlimBlock> splitBlocks, List<MyDisconnectHelper.Group> groups, MyTestDisconnectsReason reason, bool sync = true)
	{
		if (originalGrid == null || originalGrid.Physics == null || groups == null || splitBlocks == null)
		{
			return;
		}
		Vector3D centerOfMassWorld = originalGrid.Physics.CenterOfMassWorld;
		try
		{
			for (int i = 0; i < groups.Count; i++)
			{
				MyDisconnectHelper.Group group = groups[i];
				CreateSplitForGroup(originalGrid, splitBlocks, ref group);
				groups[i] = group;
			}
			originalGrid.UpdatePhysicsShape();
			foreach (MyCubeGrid tmpGrid in originalGrid.m_tmpGrids)
			{
				tmpGrid.RebuildGrid();
				if (originalGrid.IsStatic && !MySession.Static.Settings.StationVoxelSupport)
				{
					tmpGrid.TestDynamic = ((reason == MyTestDisconnectsReason.SplitBlock) ? MyTestDynamicReason.GridSplitByBlock : MyTestDynamicReason.GridSplit);
					originalGrid.TestDynamic = ((reason == MyTestDisconnectsReason.SplitBlock) ? MyTestDynamicReason.GridSplitByBlock : MyTestDynamicReason.GridSplit);
				}
				tmpGrid.Physics.AngularVelocity = originalGrid.Physics.AngularVelocity;
				tmpGrid.Physics.LinearVelocity = originalGrid.Physics.GetVelocityAtPoint(tmpGrid.Physics.CenterOfMassWorld);
				Interlocked.Increment(ref originalGrid.m_resolvingSplits);
				tmpGrid.UpdateDirty(() =>
				{
					Interlocked.Decrement(ref originalGrid.m_resolvingSplits);
				});
				tmpGrid.UpdateGravity();
			}
			Vector3 vector = Vector3.Cross(originalGrid.Physics.AngularVelocity, originalGrid.Physics.CenterOfMassWorld - centerOfMassWorld);
			originalGrid.Physics.LinearVelocity = originalGrid.Physics.LinearVelocity + vector;
			Action<MyCubeGrid, MyCubeGrid> action = originalGrid.OnGridSplit;
			if (action != null)
			{
				foreach (MyCubeGrid tmpGrid2 in originalGrid.m_tmpGrids)
				{
					action(originalGrid, tmpGrid2);
				}
			}
			foreach (MyCubeGrid tmpGrid3 in originalGrid.m_tmpGrids)
			{
				tmpGrid3.GridSystems.UpdatePower();
				if (tmpGrid3.GridSystems.ResourceDistributor != null)
				{
					tmpGrid3.GridSystems.ResourceDistributor.MarkForUpdate();
				}
			}
			if (!sync || !Sync.IsServer)
			{
				return;
			}
			MyMultiplayer.RemoveForClientIfIncomplete(originalGrid);
			m_tmpBlockPositions.Clear();
			foreach (MySlimBlock splitBlock in splitBlocks)
			{
				m_tmpBlockPositions.Add(splitBlock.Position);
			}
			foreach (MyCubeGrid tmpGrid4 in originalGrid.m_tmpGrids)
			{
				tmpGrid4.IsSplit = true;
				MyMultiplayer.ReplicateImmediatelly(MyExternalReplicable.FindByObject(tmpGrid4), MyExternalReplicable.FindByObject(originalGrid));
				tmpGrid4.IsSplit = false;
			}
			MyMultiplayer.RaiseEvent(originalGrid, (MyCubeGrid x) => x.CreateSplits_Implementation, m_tmpBlockPositions, groups);
		}
		finally
		{
			originalGrid.m_tmpGrids.Clear();
			originalGrid.GridSystems.ResourceDistributor?.UpdateBeforeSimulation();
		}
	}

	[Event(null, 1845)]
	[Reliable]
	[Broadcast]
	public void CreateSplits_Implementation(List<Vector3I> blocks, List<MyDisconnectHelper.Group> groups)
	{
		if (MarkedForClose)
		{
			return;
		}
		using (MyUtils.ReuseCollection(ref m_tmpBlockListReceive))
		{
			for (int i = 0; i < groups.Count; i++)
			{
				MyDisconnectHelper.Group value = groups[i];
				int num = value.BlockCount;
				for (int j = value.FirstBlockIndex; j < value.FirstBlockIndex + value.BlockCount; j++)
				{
					MySlimBlock cubeBlock = GetCubeBlock(blocks[j]);
					if (cubeBlock == null)
					{
						MySandboxGame.Log.WriteLine("Block was null when trying to create a grid split. Desync?");
						num--;
						if (num == 0)
						{
							value.IsValid = false;
						}
					}
					m_tmpBlockListReceive.Add(cubeBlock);
				}
				groups[i] = value;
			}
			CreateSplits(this, m_tmpBlockListReceive, groups, MyTestDisconnectsReason.BlockRemoved, sync: false);
		}
	}

	[Event(null, 1889)]
	[Reliable]
	[Client]
	public static void ShowMessageGridsRemovedWhilePasting()
	{
		ShowMessageGridsRemovedWhilePastingInternal();
	}

	[Event(null, 1895)]
	[Reliable]
	[ServerInvoked]
	[BroadcastTerminalInfo]
	public void UpdateTimeOnClients(int secondsRemaining)
	{
		NpcClaimSecondsRemaining = secondsRemaining;
		NpcClaimSecondsRemainingUpdateTime = MySession.Static.GameplayFrameCounter;
	}

	public static void ShowMessageGridsRemovedWhilePastingInternal()
	{
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.GridsRemovedWhilePasting)));
	}

	private static void CreateSplitForGroup(MyCubeGrid originalGrid, List<MySlimBlock> splitBlocks, ref MyDisconnectHelper.Group group)
	{
		bool flag = false;
		if (MySession.Static.SimplifiedSimulation && group.BlockCount < 10)
		{
			flag = true;
			for (int i = group.FirstBlockIndex; i < group.FirstBlockIndex + group.BlockCount; i++)
			{
				if (splitBlocks[i].FatBlock != null)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			group.IsValid = false;
		}
		else
		{
			if (!originalGrid.IsStatic && Sync.IsServer && group.IsValid)
			{
				int num = 0;
				for (int j = group.FirstBlockIndex; j < group.FirstBlockIndex + group.BlockCount; j++)
				{
					if (MyDisconnectHelper.IsDestroyedInVoxels(splitBlocks[j]))
					{
						num++;
						if ((float)num / (float)group.BlockCount > 0.4f)
						{
							group.IsValid = false;
							break;
						}
					}
				}
			}
			group.IsValid = group.IsValid && CanHavePhysics(splitBlocks, group.FirstBlockIndex, group.BlockCount) && HasStandAloneBlocks(splitBlocks, group.FirstBlockIndex, group.BlockCount);
		}
		if (group.IsValid)
		{
			MyCubeGrid myCubeGrid = CreateGridForSplit(originalGrid, group.EntityId);
			if (myCubeGrid != null)
			{
				myCubeGrid.BeingCreatedInSplit = true;
				originalGrid.m_tmpGrids.Add(myCubeGrid);
				MoveBlocks(originalGrid, myCubeGrid, splitBlocks, group.FirstBlockIndex, group.BlockCount);
				myCubeGrid.SetInventoryMassDirty();
				myCubeGrid.Render.FadeIn = false;
				myCubeGrid.RebuildGrid();
				MyEntities.Add(myCubeGrid);
				group.EntityId = myCubeGrid.EntityId;
				if (myCubeGrid.IsStatic && Sync.IsServer)
				{
					MatrixD tranform = myCubeGrid.WorldMatrix;
					bool flag2 = MyCoordinateSystem.Static.IsLocalCoordSysExist(ref tranform, myCubeGrid.GridSize);
					if (myCubeGrid.GridSizeEnum == MyCubeSize.Large)
					{
						if (flag2)
						{
							MyCoordinateSystem.Static.RegisterCubeGrid(myCubeGrid);
						}
						else
						{
							MyCoordinateSystem.Static.CreateCoordSys(myCubeGrid, MyBlockBuilderBase.CubeBuilderDefinition.BuildingSettings.StaticGridAlignToCenter, sync: true);
						}
					}
				}
				myCubeGrid.BeingCreatedInSplit = false;
			}
			else
			{
				group.IsValid = false;
			}
		}
		if (!group.IsValid)
		{
			RemoveSplit(originalGrid, splitBlocks, group.FirstBlockIndex, group.BlockCount, sync: false);
		}
	}

	private void AddGroup(MyObjectBuilder_BlockGroup groupBuilder)
	{
		if (groupBuilder.Blocks.Count != 0)
		{
			MyBlockGroup myBlockGroup = new MyBlockGroup();
			myBlockGroup.Init(this, groupBuilder);
			BlockGroups.Add(myBlockGroup);
		}
	}

	public override MyObjectBuilder_EntityBase GetObjectBuilder(bool copy = false)
	{
		MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = (MyObjectBuilder_CubeGrid)base.GetObjectBuilder(copy);
		GetObjectBuilderInternal(myObjectBuilder_CubeGrid, copy);
		return myObjectBuilder_CubeGrid;
	}

	private void GetObjectBuilderInternal(MyObjectBuilder_CubeGrid ob, bool copy)
	{
		ob.GridSizeEnum = GridSizeEnum;
		if (ob.Skeleton == null)
		{
			ob.Skeleton = new List<BoneInfo>();
		}
		ob.Skeleton.Clear();
		Skeleton.Serialize(ob.Skeleton, GridSize, this);
		ob.IsStatic = IsStatic;
		ob.IsUnsupportedStation = IsUnsupportedStation;
		ob.Editable = Editable;
		ob.IsPowered = m_isPowerSwitchOn;
		ob.IsNpcSpawnedGrid = IsNpcSpawnedGrid;
		if (ob.IsNpcSpawnedGrid)
		{
			ob.NPCGridClaimElapsed = MySession.Static.NPCGridClaimSystem?.GetFramesElapsed(EntityId);
		}
		ob.CubeBlocks.Clear();
		foreach (MySlimBlock cubeBlock in m_cubeBlocks)
		{
			MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = null;
			myObjectBuilder_CubeBlock = ((!copy) ? cubeBlock.GetObjectBuilder() : cubeBlock.GetCopyObjectBuilder());
			if (myObjectBuilder_CubeBlock != null)
			{
				ob.CubeBlocks.Add(myObjectBuilder_CubeBlock);
			}
		}
		ob.PersistentFlags = Render.PersistentFlags;
		if (Physics != null)
		{
			ob.LinearVelocity = Physics.LinearVelocity;
			ob.AngularVelocity = Physics.AngularVelocity;
		}
		ob.XMirroxPlane = XSymmetryPlane;
		ob.YMirroxPlane = YSymmetryPlane;
		ob.ZMirroxPlane = ZSymmetryPlane;
		ob.XMirroxOdd = XSymmetryOdd;
		ob.YMirroxOdd = YSymmetryOdd;
		ob.ZMirroxOdd = ZSymmetryOdd;
		if (copy)
		{
			ob.Name = null;
		}
		ob.BlockGroups.Clear();
		foreach (MyBlockGroup blockGroup in BlockGroups)
		{
			ob.BlockGroups.Add(blockGroup.GetObjectBuilder());
		}
		ob.DisplayName = DisplayName;
		ob.DestructibleBlocks = DestructibleBlocks;
		ob.Immune = Immune;
		ob.IsRespawnGrid = IsRespawnGrid;
		ob.playedTime = m_playedTime;
		ob.GridGeneralDamageModifier = GridGeneralDamageModifier;
		ob.LocalCoordSys = LocalCoordSystem;
		ob.TargetingWhitelist = m_targetingListIsWhitelist;
		ob.TargetingTargets = m_targetingList;
		ob.GridPresenceTier = GridPresenceTier;
		ob.PlayerPresenceTier = PlayerPresenceTier;
		GridSystems.GetObjectBuilder(ob);
		if (copy)
		{
			GridSystems?.AiBlockSystem?.OnGridCopyFinished(this, ob);
		}
	}

	internal void HavokSystemIDChanged(int id)
	{
		OnHavokSystemIDChanged.InvokeIfNotNull(id);
	}

	private void UpdatePhysicsShape()
	{
		Physics.UpdateShape();
	}

	public List<HkShape> GetShapesFromPosition(Vector3I pos)
	{
		return Physics.GetShapesFromPosition(pos);
	}

	private void UpdateGravity()
	{
		if (!IsStatic && Physics != null && Physics.Enabled)
		{
			if (Physics.DisableGravity <= 0)
			{
				RecalculateGravity();
			}
			else
			{
				Physics.DisableGravity--;
			}
			if (!Physics.RigidBody.Gravity.Equals(m_gravity, 0.01f))
			{
				Physics.Gravity = m_gravity;
				ActivatePhysics();
			}
		}
	}

	public override void UpdateOnceBeforeFrame()
	{
		UpdateGravity();
		base.UpdateOnceBeforeFrame();
		if (MyFakes.ENABLE_GRID_SYSTEM_UPDATE || MyFakes.ENABLE_GRID_SYSTEM_ONCE_BEFORE_FRAME_UPDATE)
		{
			GridSystems.UpdateOnceBeforeFrame();
		}
		ActivatePhysics();
	}

	public void CheckPredictionFlagScheduling()
	{
		IMyShipControl myShipControl = (GridSystems?.ControlSystem?.GetShipController())?.ControllableEntity as IMyShipControl;
		if (!IsStatic && !ForceDisablePrediction && myShipControl?.TopGrid == this)
		{
			Schedule(UpdateQueue.BeforeSimulation, UpdatePredictionFlag, 2, parallel: true);
			return;
		}
		DeSchedule(UpdateQueue.BeforeSimulation, UpdatePredictionFlag);
		UpdatePredictionFlag();
	}

	public void UpdatePredictionFlag()
	{
		if (!InScene)
		{
			return;
		}
		bool flag = false;
		IsClientPredictedCar = false;
		if (!IsStatic && !ForceDisablePrediction && AllowPrediction)
		{
			MyCubeGrid root = MyGridPhysicalHierarchy.Static.GetRoot(this);
			if (root == this)
			{
				if ((!Sync.IsServer && MySession.Static.TopMostControlledEntity == this) || (Sync.IsServer && Sync.Players.GetControllingPlayer(this) != null))
				{
					if (!MyGridPhysicalHierarchy.Static.HasChildren(this) && !MyFixedGrids.IsRooted(this))
					{
						bool flag2 = false;
						foreach (MyShipConnector fatBlock in GetFatBlocks<MyShipConnector>())
						{
							if (fatBlock.InConstraint)
							{
								flag2 = true;
								break;
							}
						}
						if (!flag2)
						{
							flag = true;
							if (Physics.PredictedContactsCounter > PREDICTION_SWITCH_MIN_COUNTER)
							{
								if (Physics.AnyPredictedContactEntities())
								{
									flag = false;
								}
								else if (Physics.PredictedContactLastTime + MyTimeSpan.FromSeconds(PREDICTION_SWITCH_TIME) < MySandboxGame.Static.SimulationTime)
								{
									Physics.PredictedContactsCounter = 0;
								}
							}
						}
					}
					else if (MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_CAR)
					{
						bool car = true;
						MyGridPhysicalHierarchy.Static.ApplyOnChildren(this, (MyCubeGrid child) =>
						{
							if (MyGridPhysicalHierarchy.Static.GetEntityConnectingToParent(child) is MyMotorSuspension)
							{
								child.IsClientPredictedWheel = false;
								foreach (MyCubeBlock fatBlock2 in child.GetFatBlocks())
								{
									if (fatBlock2 is MyWheel)
									{
										child.IsClientPredictedWheel = true;
										break;
									}
								}
								if (!child.IsClientPredictedWheel)
								{
									car = false;
								}
							}
							else
							{
								car = false;
							}
						});
						flag = car;
						IsClientPredictedCar = car;
					}
				}
			}
			else if (root != this)
			{
				flag = root.IsClientPredicted;
			}
		}
		bool flag3 = IsClientPredicted != flag;
		IsClientPredicted = flag;
		if (flag3)
		{
			MyEntities.InvokeLater(Physics.UpdateConstraintsForceDisable);
		}
	}

	public void ClientPredictionStaticCheck()
	{
		if (!Sync.IsServer && Physics != null && !IsStatic && IsClientPredicted == Physics.IsStatic)
		{
			Physics.ConvertToDynamic(GridSizeEnum == MyCubeSize.Large, IsClientPredicted);
			UpdateGravity();
		}
	}

	protected static float GetLineWidthForGizmo(IMyGizmoDrawableObject block, BoundingBox box)
	{
		float num = 100f;
		foreach (Vector3 corner in box.Corners)
		{
			num = (float)Math.Min(num, Math.Abs(MySector.MainCamera.GetDistanceFromPoint(Vector3.Transform(block.GetPositionInGrid() + corner, block.GetWorldMatrix()))));
		}
		Vector3 vector = box.Max - box.Min;
		float num2 = MathHelper.Max(1f, MathHelper.Min(MathHelper.Min(vector.X, vector.Y), vector.Z));
		return num * 0.002f / num2;
	}

	public bool IsGizmoDrawingEnabled()
	{
		if (!ShowSenzorGizmos && !ShowGravityGizmos)
		{
			return ShowAntennaGizmos;
		}
		return true;
	}

	public override void PrepareForDraw()
	{
		base.PrepareForDraw();
		if (IsGizmoDrawingEnabled())
		{
			foreach (MySlimBlock cubeBlock in m_cubeBlocks)
			{
				if (cubeBlock.FatBlock is IMyGizmoDrawableObject)
				{
					DrawObjectGizmo(cubeBlock);
				}
			}
		}
		if (!NeedsPerFrameDraw)
		{
			Render.NeedsDraw = false;
		}
	}

	public void StartReplay()
	{
		Schedule(UpdateQueue.BeforeSimulation, UpdateReplay, 27);
	}

	public void StopReplay()
	{
		DeSchedule(UpdateQueue.BeforeSimulation, UpdateReplay);
	}

	private void UpdateReplay()
	{
		if (MySessionComponentReplay.Static.IsEntityBeingReplayed(EntityId, out var perFrameData))
		{
			if (perFrameData.MovementData.HasValue && !IsStatic && InScene)
			{
				IMyShipControl shipController = GridSystems.ControlSystem.GetShipController();
				if (shipController != null)
				{
					SerializableVector3 moveVector = perFrameData.MovementData.Value.MoveVector;
					Vector2 rotationIndicator = new Vector2(perFrameData.MovementData.Value.RotateVector.X, perFrameData.MovementData.Value.RotateVector.Y);
					float z = perFrameData.MovementData.Value.RotateVector.Z;
					shipController.ControllableEntity.MoveAndRotate(moveVector, rotationIndicator, z);
				}
			}
			if (perFrameData.SwitchWeaponData.HasValue)
			{
				IMyShipControl shipController2 = GridSystems.ControlSystem.GetShipController();
				if (shipController2 != null && perFrameData.SwitchWeaponData.Value.WeaponDefinition.HasValue && !perFrameData.SwitchWeaponData.Value.WeaponDefinition.Value.TypeId.IsNull)
				{
					shipController2.ControllableEntity.SwitchToWeapon(perFrameData.SwitchWeaponData.Value.WeaponDefinition.Value);
				}
			}
			if (perFrameData.ShootData.HasValue)
			{
				IMyShipControl shipController3 = GridSystems.ControlSystem.GetShipController();
				if (shipController3 != null)
				{
					if (perFrameData.ShootData.Value.Begin)
					{
						shipController3.ControllableEntity.BeginShoot((MyShootActionEnum)perFrameData.ShootData.Value.ShootAction);
					}
					else
					{
						shipController3.ControllableEntity.EndShoot((MyShootActionEnum)perFrameData.ShootData.Value.ShootAction);
					}
				}
			}
			if (perFrameData.ControlSwitchesData.HasValue)
			{
				IMyShipControl shipController4 = GridSystems.ControlSystem.GetShipController();
				if (shipController4 != null)
				{
					if (perFrameData.ControlSwitchesData.Value.SwitchDamping)
					{
						shipController4.ControllableEntity.SwitchDamping();
					}
					if (perFrameData.ControlSwitchesData.Value.SwitchLandingGears)
					{
						shipController4.ControllableEntity.SwitchLandingGears();
					}
					if (perFrameData.ControlSwitchesData.Value.SwitchLights)
					{
						shipController4.ControllableEntity.SwitchLights();
					}
					if (perFrameData.ControlSwitchesData.Value.SwitchReactors)
					{
						shipController4.ControllableEntity.SwitchReactors();
					}
					if (perFrameData.ControlSwitchesData.Value.SwitchThrusts)
					{
						shipController4.ControllableEntity.SwitchThrusts();
					}
				}
			}
			if (!perFrameData.UseData.HasValue)
			{
				return;
			}
			IMyShipControl shipController5 = GridSystems.ControlSystem.GetShipController();
			if (shipController5 != null)
			{
				if (perFrameData.UseData.Value.Use)
				{
					shipController5.ControllableEntity.Use();
				}
				else if (perFrameData.UseData.Value.UseContinues)
				{
					shipController5.ControllableEntity.UseContinues();
				}
				else if (perFrameData.UseData.Value.UseFinished)
				{
					shipController5.ControllableEntity.UseFinished();
				}
			}
		}
		else
		{
			DeSchedule(UpdateQueue.BeforeSimulation, UpdateReplay);
		}
	}

	private static void DrawObjectGizmo(MySlimBlock block)
	{
		IMyGizmoDrawableObject myGizmoDrawableObject = block.FatBlock as IMyGizmoDrawableObject;
		if (myGizmoDrawableObject.CanBeDrawn())
		{
			Color color = myGizmoDrawableObject.GetGizmoColor();
			MatrixD worldMatrix = myGizmoDrawableObject.GetWorldMatrix();
			BoundingBox? boundingBox = myGizmoDrawableObject.GetBoundingBox();
			if (boundingBox.HasValue)
			{
				float lineWidthForGizmo = GetLineWidthForGizmo(myGizmoDrawableObject, boundingBox.Value);
				BoundingBoxD localbox = boundingBox.Value;
				MySimpleObjectDraw.DrawTransparentBox(ref worldMatrix, ref localbox, ref color, MySimpleObjectRasterizer.SolidAndWireframe, 1, lineWidthForGizmo);
				return;
			}
			float radius = myGizmoDrawableObject.GetRadius();
			MySector.MainCamera.GetDistanceFromPoint(worldMatrix.Translation);
			float value = (float)((double)radius - MySector.MainCamera.GetDistanceFromPoint(worldMatrix.Translation));
			float lineThickness = 0.002f * Math.Min(100f, Math.Abs(value));
			int customViewProjectionMatrix = -1;
			MySimpleObjectDraw.DrawTransparentSphere(ref worldMatrix, radius, ref color, MySimpleObjectRasterizer.SolidAndWireframe, 20, null, null, lineThickness, customViewProjectionMatrix);
		}
	}

	public override void UpdateBeforeSimulation10()
	{
		MySimpleProfiler.Begin("Grid", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateBeforeSimulation10");
		base.UpdateBeforeSimulation10();
		if (MyFakes.ENABLE_GRID_SYSTEM_UPDATE)
		{
			GridSystems.UpdateBeforeSimulation10();
		}
		MySimpleProfiler.End("UpdateBeforeSimulation10");
	}

	public override void UpdateBeforeSimulation100()
	{
		MySimpleProfiler.Begin("Grid", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateBeforeSimulation100");
		base.UpdateBeforeSimulation100();
		if (MyFakes.ENABLE_GRID_SYSTEM_UPDATE)
		{
			GridSystems.UpdateBeforeSimulation100();
		}
		if (Physics != null)
		{
			Physics.LowSimulationQuality = !MySession.Static.HighSimulationQuality;
		}
		MySimpleProfiler.End("UpdateBeforeSimulation100");
	}

	internal void SetInventoryMassDirty()
	{
		if (!m_inventoryMassDirty)
		{
			m_inventoryMassDirty = true;
			Schedule(UpdateQueue.OnceAfterSimulation, UpdateInventoryMass, 6, parallel: true);
		}
	}

	internal void RaiseInventoryChanged(MyInventoryBase inventory, bool processGroup = true)
	{
		if (!Sync.IsServer)
		{
			return;
		}
		OnAnyBlockInventoryChanged.InvokeIfNotNull(inventory);
		if (!processGroup)
		{
			return;
		}
		MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Group obj = MyCubeGridGroups.Static.Logical.GetGroup(this);
		if (obj == null)
		{
			return;
		}
		foreach (MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Node node in obj.Nodes)
		{
			if (node.NodeData != this && node.NodeData != null)
			{
				node.NodeData.RaiseInventoryChanged(inventory, processGroup: false);
			}
		}
	}

	private void UpdateInventoryMass()
	{
		if (m_inventoryMassDirty)
		{
			m_inventoryMassDirty = false;
			if (Physics != null)
			{
				Physics.Shape.UpdateMassFromInventories(m_inventoryBlocks, Physics);
			}
		}
	}

	public float GetCurrentMass(GridLinkTypeEnum linking = GridLinkTypeEnum.Physical)
	{
		float baseMass;
		float physicalMass;
		return GetCurrentMass(out baseMass, out physicalMass, linking);
	}

	public float GetCurrentMass(out float baseMass, out float physicalMass, GridLinkTypeEnum linking = GridLinkTypeEnum.Physical)
	{
		baseMass = 0f;
		physicalMass = 0f;
		float num = 0f;
		MyGroupsBase<MyCubeGrid> groups = MyCubeGridGroups.Static.GetGroups(linking);
		if (groups != null)
		{
			float blocksInventorySizeMultiplier = MySession.Static.Settings.BlocksInventorySizeMultiplier;
			using (MyUtils.ReuseCollection(ref m_tmpGroupNodes))
			{
				groups.GetGroupNodes(this, m_tmpGroupNodes);
				foreach (MyCubeGrid tmpGroupNode in m_tmpGroupNodes)
				{
					if (tmpGroupNode == null || tmpGroupNode.Physics == null || tmpGroupNode.Physics.Shape == null)
					{
						continue;
					}
					HkMassProperties? massProperties = tmpGroupNode.Physics.Shape.MassProperties;
					HkMassProperties? baseMassProperties = tmpGroupNode.Physics.Shape.BaseMassProperties;
					if (IsStatic || !massProperties.HasValue || !baseMassProperties.HasValue)
					{
						continue;
					}
					float num2 = massProperties.Value.Mass;
					float num3 = baseMassProperties.Value.Mass;
					foreach (MyCockpit occupiedBlock in tmpGroupNode.OccupiedBlocks)
					{
						MyCharacter pilot = occupiedBlock.Pilot;
						if (pilot != null)
						{
							float baseMass2 = pilot.BaseMass;
							float num4 = pilot.CurrentMass - baseMass2;
							num3 += baseMass2;
							num2 += num4 / blocksInventorySizeMultiplier;
						}
					}
					float num5 = (num2 - num3) * blocksInventorySizeMultiplier;
					baseMass += num3;
					num += num3 + num5;
					physicalMass += massProperties.Value.Mass;
				}
			}
		}
		return num;
	}

	public override void UpdateAfterSimulation10()
	{
		base.UpdateAfterSimulation10();
		if (!IsStatic)
		{
			Speed = LinearVelocity.Length();
		}
	}

	public override void UpdateAfterSimulation100()
	{
		MySimpleProfiler.Begin("Grid", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateAfterSimulation100");
		base.UpdateAfterSimulation100();
		UpdateGravity();
		if (MyFakes.ENABLE_BOUNDINGBOX_SHRINKING && m_boundsDirty && MySandboxGame.TotalSimulationTimeInMilliseconds - m_lastUpdatedDirtyBounds > 30000)
		{
			Vector3I min = m_min;
			Vector3I max = m_max;
			RecalcBounds();
			m_boundsDirty = false;
			m_lastUpdatedDirtyBounds = MySandboxGame.TotalSimulationTimeInMilliseconds;
			if (GridSystems.GasSystem != null && (min != m_min || max != m_max))
			{
				GridSystems.GasSystem.OnCubeGridShrinked();
			}
		}
		if (GridSystems.GasSystem != null)
		{
			GridSystems.GasSystem.CheckEnvironmentOxygen();
		}
		if (MyFakes.ENABLE_GRID_SYSTEM_UPDATE)
		{
			GridSystems.UpdateAfterSimulation100();
		}
		MySimpleProfiler.End("UpdateAfterSimulation100");
	}

	internal void MarkForDraw()
	{
		if (Closed || !NeedsPerFrameDraw || Render.NeedsDraw)
		{
			return;
		}
		MySandboxGame.Static.Invoke(() =>
		{
			if (!Closed)
			{
				Render.NeedsDraw = true;
			}
		}, "MarkForDraw()");
	}

	internal void RemoveGroup(MyBlockGroup group)
	{
		BlockGroups.Remove(group);
		GridSystems.RemoveGroup(group);
	}

	internal void RemoveGroupByName(string name)
	{
		MyBlockGroup myBlockGroup = BlockGroups.Find((MyBlockGroup g) => g.Name.CompareTo(name) == 0);
		if (myBlockGroup != null)
		{
			BlockGroups.Remove(myBlockGroup);
			GridSystems.RemoveGroup(myBlockGroup);
		}
	}

	internal void AddGroup(MyBlockGroup group, bool unionSameNameGroups = true)
	{
		foreach (MyBlockGroup blockGroup in BlockGroups)
		{
			if (blockGroup.Name.CompareTo(group.Name) == 0)
			{
				BlockGroups.Remove(blockGroup);
				if (unionSameNameGroups)
				{
					group.Blocks.UnionWith(blockGroup.Blocks);
				}
				break;
			}
		}
		BlockGroups.Add(group);
		GridSystems.AddGroup(group);
	}

	internal void OnAddedToGroup(MyGridLogicalGroupData group)
	{
		GridSystems.OnAddedToGroup(group);
		if (AddedToLogicalGroup != null)
		{
			AddedToLogicalGroup(group);
		}
	}

	internal void OnRemovedFromGroup(MyGridLogicalGroupData group)
	{
		GridSystems.OnRemovedFromGroup(group);
		if (RemovedFromLogicalGroup != null)
		{
			RemovedFromLogicalGroup();
		}
	}

	internal void OnConnectivityChanged(GridLinkTypeEnum type)
	{
		OnConnectionChanged?.Invoke(this, type);
	}

	internal void OnConnectionChangeCompletedTrigger(GridLinkTypeEnum type)
	{
		OnConnectionChangeCompleted.InvokeIfNotNull(this, type);
	}

	public bool IsConnectedTo(MyCubeGrid testGrid, GridLinkTypeEnum type)
	{
		return MyCubeGridGroups.Static.GetGroups(type).HasSameGroup(this, testGrid);
	}

	public List<MyCubeGrid> GetConnectedGrids(GridLinkTypeEnum type, List<MyCubeGrid> list = null)
	{
		if (list == null)
		{
			list = new List<MyCubeGrid>();
		}
		MyCubeGridGroups.Static.GetGroups(type).GetGroupNodes(this, list);
		return list;
	}

	public void GetConnectedGrids(GridLinkTypeEnum type, Action<MyCubeGrid> action)
	{
		MyCubeGridGroups.Static.GetGroups(type).GetGroupNodes(this, action);
	}

	internal void OnAddedToGroup(MyGridPhysicalGroupData groupData)
	{
		GridSystems.OnAddedToGroup(groupData);
	}

	internal void OnRemovedFromGroup(MyGridPhysicalGroupData group)
	{
		GridSystems.OnRemovedFromGroup(group);
	}

	private void TryReduceGroupControl()
	{
		MyEntityController entityController = Sync.Players.GetEntityController(this);
		if (entityController == null || !(entityController.ControlledEntity is MyCockpit))
		{
			return;
		}
		MyCockpit myCockpit = entityController.ControlledEntity as MyCockpit;
		if (myCockpit.CubeGrid != this)
		{
			return;
		}
		MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Group obj = MyCubeGridGroups.Static.Logical.GetGroup(this);
		if (obj == null)
		{
			return;
		}
		foreach (MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Node node in obj.Nodes)
		{
			if (node.NodeData != this)
			{
				if (MySession.Static == null)
				{
					MyLog.Default.WriteLine("MySession.Static was null");
				}
				else if (MySession.Static.SyncLayer == null)
				{
					MyLog.Default.WriteLine("MySession.Static.SyncLayer was null");
				}
				else if (Sync.Clients == null)
				{
					MyLog.Default.WriteLine("Sync.Clients was null");
				}
				Sync.Players.TryReduceControl(myCockpit, node.NodeData);
			}
		}
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		MyCubeGridGroups.Static.AddNode(GridLinkTypeEnum.Logical, this);
		MyCubeGridGroups.Static.AddNode(GridLinkTypeEnum.Physical, this);
		MyCubeGridGroups.Static.AddNode(GridLinkTypeEnum.Mechanical, this);
		MyCubeGridGroups.Static.AddNode(GridLinkTypeEnum.Electrical, this);
		if (!IsPreview)
		{
			MyGridPhysicalHierarchy.Static.AddNode(this);
		}
		if (IsStatic)
		{
			MyFixedGrids.MarkGridRoot(this);
		}
		RecalculateGravity();
		UpdateGravity();
		if (Sync.IsServer)
		{
			IsNpcSpawnedGrid_ValueChanged(null);
		}
	}

	public override void OnRemovedFromScene(object source)
	{
		base.OnRemovedFromScene(source);
		if (!MyEntities.IsClosingAll)
		{
			MyCubeGridGroups.Static.RemoveNode(GridLinkTypeEnum.Physical, this);
			MyCubeGridGroups.Static.RemoveNode(GridLinkTypeEnum.Logical, this);
			MyCubeGridGroups.Static.RemoveNode(GridLinkTypeEnum.Mechanical, this);
			MyCubeGridGroups.Static.RemoveNode(GridLinkTypeEnum.Electrical, this);
		}
		if (!IsPreview)
		{
			MyGridPhysicalHierarchy.Static.RemoveNode(this);
		}
		MyFixedGrids.UnmarkGridRoot(this);
		ReleaseMerginGrids();
		if (m_unsafeBlocks.Count > 0)
		{
			MyUnsafeGridsSessionComponent.UnregisterGrid(this);
		}
	}

	protected override void BeforeDelete()
	{
		SendRemovedBlocks();
		SendRemovedBlocksWithIds();
		RemoveAuthorshipAll();
		m_cubes.Clear();
		m_targetingList.Clear();
		if (MyFakes.ENABLE_NEW_SOUNDS && MySession.Static.Settings.RealisticSound && MyFakes.ENABLE_NEW_SOUNDS_QUICK_UPDATE)
		{
			MyEntity3DSoundEmitter.UpdateEntityEmitters(removeUnused: true, updatePlaying: false, updateNotPlaying: false);
		}
		MyEntities.Remove(this);
		UnregisterBlocksBeforeClose();
		base.BeforeDelete();
		GridCounter--;
		m_cubeBlocks.Clear();
		m_fatBlocks.Clear();
		m_occupiedBlocks.Clear();
	}

	private void UnregisterBlocks(List<MyCubeBlock> cubeBlocks)
	{
		foreach (MyCubeBlock cubeBlock in cubeBlocks)
		{
			GridSystems.UnregisterFromSystems(cubeBlock);
		}
	}

	private void UnregisterBlocksBeforeClose()
	{
		GridSystems.BeforeGridClose();
		UnregisterBlocks(m_fatBlocks.List);
		GridSystems.AfterGridClose();
	}

	public override bool GetIntersectionWithLine(ref LineD line, out MyIntersectionResultLineTriangleEx? tri, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		bool intersectionWithLine = GetIntersectionWithLine(ref line, ref m_hitInfoTmp, flags);
		if (intersectionWithLine)
		{
			tri = m_hitInfoTmp.Triangle;
		}
		else
		{
			tri = null;
		}
		m_hitInfoTmp = null;
		return intersectionWithLine;
	}

	public bool GetIntersectionWithLine(ref LineD line, ref MyCubeGridHitInfo info, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		if (info == null)
		{
			info = new MyCubeGridHitInfo();
		}
		info.Reset();
		if (IsPreview)
		{
			return false;
		}
		if (Projector != null)
		{
			return false;
		}
		RayCastCells(line.From, line.To, m_cacheRayCastCells);
		if (m_cacheRayCastCells.Count == 0)
		{
			return false;
		}
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.ContainsKey(cacheRayCastCell))
			{
				MyCube myCube = m_cubes[cacheRayCastCell];
				GetBlockIntersection(myCube, ref line, flags, out var t, out var cubePartIndex);
				if (t.HasValue)
				{
					info.Position = myCube.CubeBlock.Position;
					info.Triangle = t.Value;
					info.CubePartIndex = cubePartIndex;
					info.Triangle.UserObject = myCube;
					return true;
				}
			}
		}
		return false;
	}

	internal bool GetIntersectionWithLine(ref LineD line, out MyIntersectionResultLineTriangleEx? t, out MySlimBlock slimBlock, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		t = null;
		slimBlock = null;
		RayCastCells(line.From, line.To, m_cacheRayCastCells);
		if (m_cacheRayCastCells.Count == 0)
		{
			return false;
		}
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.ContainsKey(cacheRayCastCell))
			{
				MyCube myCube = m_cubes[cacheRayCastCell];
				GetBlockIntersection(myCube, ref line, flags, out t, out var _);
				if (t.HasValue)
				{
					slimBlock = myCube.CubeBlock;
					break;
				}
			}
		}
		return t.HasValue;
	}

	public override bool GetIntersectionWithSphere(ref BoundingSphereD sphere)
	{
		try
		{
			BoundingBoxD boundingBoxD = new BoundingBoxD(sphere.Center - new Vector3D(sphere.Radius), sphere.Center + new Vector3D(sphere.Radius));
			MatrixD m = MatrixD.Invert(WorldMatrix);
			boundingBoxD = boundingBoxD.TransformFast(ref m);
			Vector3D min = boundingBoxD.Min;
			Vector3D max = boundingBoxD.Max;
			Vector3I value = new Vector3I((int)Math.Round(min.X * (double)GridSizeR), (int)Math.Round(min.Y * (double)GridSizeR), (int)Math.Round(min.Z * (double)GridSizeR));
			Vector3I value2 = new Vector3I((int)Math.Round(max.X * (double)GridSizeR), (int)Math.Round(max.Y * (double)GridSizeR), (int)Math.Round(max.Z * (double)GridSizeR));
			Vector3I vector3I = Vector3I.Min(value, value2);
			Vector3I vector3I2 = Vector3I.Max(value, value2);
			for (int i = vector3I.X; i <= vector3I2.X; i++)
			{
				for (int j = vector3I.Y; j <= vector3I2.Y; j++)
				{
					for (int k = vector3I.Z; k <= vector3I2.Z; k++)
					{
						if (!m_cubes.ContainsKey(new Vector3I(i, j, k)))
						{
							continue;
						}
						MyCube myCube = m_cubes[new Vector3I(i, j, k)];
						if (myCube.CubeBlock.FatBlock == null || myCube.CubeBlock.FatBlock.Model == null)
						{
							if (myCube.CubeBlock.BlockDefinition.CubeDefinition.CubeTopology == MyCubeTopology.Box)
							{
								return true;
							}
							MyCubePart[] parts = myCube.Parts;
							foreach (MyCubePart obj in parts)
							{
								Vector3 center = Vector3D.Transform(matrix: (MatrixD)Matrix.Invert(obj.InstanceData.LocalMatrix * WorldMatrix), position: sphere.Center);
								BoundingSphere localSphere = new BoundingSphere(center, (float)sphere.Radius);
								if (obj.Model.GetTrianglePruningStructure().GetIntersectionWithSphere(ref localSphere))
								{
									return true;
								}
							}
						}
						else
						{
							MatrixD matrix = Matrix.Invert(myCube.CubeBlock.FatBlock.WorldMatrix);
							_ = (BoundingSphereD)new BoundingSphere(Vector3D.Transform(sphere.Center, matrix), (float)sphere.Radius);
							bool intersectionWithSphere = myCube.CubeBlock.FatBlock.Model.GetTrianglePruningStructure().GetIntersectionWithSphere(myCube.CubeBlock.FatBlock, ref sphere);
							if (intersectionWithSphere)
							{
								return intersectionWithSphere;
							}
						}
					}
				}
			}
			return false;
		}
		finally
		{
		}
	}

	public override string ToString()
	{
		string text = (IsStatic ? "S" : "D");
		string text2 = GridSizeEnum.ToString();
		return "Grid_" + text + "_" + text2 + "_" + m_cubeBlocks.Count + " {" + EntityId.ToString("X8") + "}";
	}

	public Vector3I WorldToGridInteger(Vector3D coords)
	{
		return Vector3I.Round(Vector3D.Transform(coords, PositionComp.WorldMatrixNormalizedInv) * GridSizeR);
	}

	public Vector3D WorldToGridScaledLocal(Vector3D coords)
	{
		return Vector3D.Transform(coords, PositionComp.WorldMatrixNormalizedInv) * GridSizeR;
	}

	public static Vector3D GridIntegerToWorld(float gridSize, Vector3I gridCoords, MatrixD worldMatrix)
	{
		return Vector3D.Transform((Vector3D)(Vector3)gridCoords * (double)gridSize, worldMatrix);
	}

	public Vector3D GridIntegerToWorld(Vector3I gridCoords)
	{
		return GridIntegerToWorld(GridSize, gridCoords, WorldMatrix);
	}

	public Vector3D GridIntegerToWorld(Vector3D gridCoords)
	{
		return Vector3D.Transform(gridCoords * GridSize, WorldMatrix);
	}

	public Vector3I LocalToGridInteger(Vector3 localCoords)
	{
		localCoords *= GridSizeR;
		return Vector3I.Round(localCoords);
	}

	public bool CanAddCubes(Vector3I min, Vector3I max)
	{
		Vector3I next = min;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref min, ref max);
		while (vector3I_RangeIterator.IsValid())
		{
			if (m_cubes.ContainsKey(next))
			{
				return false;
			}
			vector3I_RangeIterator.GetNext(out next);
		}
		return true;
	}

	public bool CanAddCube(Vector3I pos, MyBlockOrientation? orientation, MyCubeBlockDefinition definition, bool ignoreSame = false)
	{
		return !CubeExists(pos);
	}

	public void ClearSymmetries()
	{
		XSymmetryPlane = null;
		YSymmetryPlane = null;
		ZSymmetryPlane = null;
	}

	public bool IsTouchingAnyNeighbor(Vector3I min, Vector3I max)
	{
		Vector3I min2 = min;
		min2.X--;
		Vector3I max2 = max;
		max2.X = min2.X;
		if (!CanAddCubes(min2, max2))
		{
			return true;
		}
		Vector3I min3 = min;
		min3.Y--;
		Vector3I max3 = max;
		max3.Y = min3.Y;
		if (!CanAddCubes(min3, max3))
		{
			return true;
		}
		Vector3I min4 = min;
		min4.Z--;
		Vector3I max4 = max;
		max4.Z = min4.Z;
		if (!CanAddCubes(min4, max4))
		{
			return true;
		}
		Vector3I max5 = max;
		max5.X++;
		Vector3I min5 = min;
		min5.X = max5.X;
		if (!CanAddCubes(min5, max5))
		{
			return true;
		}
		Vector3I max6 = max;
		max6.Y++;
		Vector3I min6 = min;
		min6.Y = max6.Y;
		if (!CanAddCubes(min6, max6))
		{
			return true;
		}
		Vector3I max7 = max;
		max7.Z++;
		Vector3I min7 = min;
		min7.Z = max7.Z;
		if (!CanAddCubes(min7, max7))
		{
			return true;
		}
		return false;
	}

	public bool CanPlaceBlock(Vector3I min, Vector3I max, MyBlockOrientation orientation, MyCubeBlockDefinition definition, ulong placingPlayer = 0uL, int? ignoreMultiblockId = null, bool ignoreFracturedPieces = false, bool isProjection = false)
	{
		MyGridPlacementSettings gridSettings = MyBlockBuilderBase.CubeBuilderDefinition.BuildingSettings.GetGridPlacementSettings(GridSizeEnum, IsStatic);
		return CanPlaceBlock(min, max, orientation, definition, ref gridSettings, placingPlayer, ignoreMultiblockId, ignoreFracturedPieces, isProjection);
	}

	public bool CanPlaceBlock(Vector3I min, Vector3I max, MyBlockOrientation orientation, MyCubeBlockDefinition definition, ref MyGridPlacementSettings gridSettings, ulong placingPlayer = 0uL, int? ignoreMultiblockId = null, bool ignoreFracturedPieces = false, bool isProjection = false)
	{
		if (!CanAddCubes(min, max))
		{
			return false;
		}
		return TestPlacementAreaCube(this, ref gridSettings, min, max, orientation, definition, placingPlayer, this, ignoreFracturedPieces, isProjection);
	}

	private bool IsWithinWorldLimits(long ownerID, int blocksToBuild, int pcu, string name)
	{
		string failedBlockType;
		return MySession.Static.IsWithinWorldLimits(out failedBlockType, ownerID, name, pcu, blocksToBuild, BlocksCount) == MySession.LimitResult.Passed;
	}

	public void SetCubeDirty(Vector3I pos)
	{
		m_dirtyRegion.AddCube(pos);
		MySlimBlock cubeBlock = GetCubeBlock(pos);
		if (cubeBlock != null)
		{
			Physics.AddDirtyBlock(cubeBlock);
		}
		ScheduleDirtyRegion();
	}

	public void SetBlockDirty(MySlimBlock cubeBlock)
	{
		Vector3I next = cubeBlock.Min;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref cubeBlock.Min, ref cubeBlock.Max);
		while (vector3I_RangeIterator.IsValid())
		{
			m_dirtyRegion.AddCube(next);
			vector3I_RangeIterator.GetNext(out next);
		}
		ScheduleDirtyRegion();
	}

	private MyObjectBuilder_CubeBlock UpgradeCubeBlock(MyObjectBuilder_CubeBlock block, out MyCubeBlockDefinition blockDefinition)
	{
		MyDefinitionId id = block.GetId();
		if (block is MyObjectBuilder_Ladder)
		{
			MyObjectBuilder_Passage myObjectBuilder_Passage = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_Passage>(block.SubtypeName);
			myObjectBuilder_Passage.BlockOrientation = block.BlockOrientation;
			myObjectBuilder_Passage.BuildPercent = block.BuildPercent;
			myObjectBuilder_Passage.EntityId = block.EntityId;
			myObjectBuilder_Passage.IntegrityPercent = block.IntegrityPercent;
			myObjectBuilder_Passage.Min = block.Min;
			blockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_Passage), block.SubtypeId));
			block = myObjectBuilder_Passage;
			return block;
		}
		MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = block;
		string[] array = new string[7] { "Red", "Yellow", "Blue", "Green", "Black", "White", "Gray" };
		Vector3[] array2 = new Vector3[7]
		{
			MyRenderComponentBase.OldRedToHSV,
			MyRenderComponentBase.OldYellowToHSV,
			MyRenderComponentBase.OldBlueToHSV,
			MyRenderComponentBase.OldGreenToHSV,
			MyRenderComponentBase.OldBlackToHSV,
			MyRenderComponentBase.OldWhiteToHSV,
			MyRenderComponentBase.OldGrayToHSV
		};
		if (!MyDefinitionManager.Static.TryGetCubeBlockDefinition(id, out blockDefinition))
		{
			myObjectBuilder_CubeBlock = FindDefinitionUpgrade(block, out blockDefinition);
			if (myObjectBuilder_CubeBlock == null)
			{
				for (int i = 0; i < array.Length; i++)
				{
					if (id.SubtypeName.EndsWith(array[i], StringComparison.InvariantCultureIgnoreCase))
					{
						string subtypeName = id.SubtypeName.Substring(0, id.SubtypeName.Length - array[i].Length);
						MyDefinitionId defId = new MyDefinitionId(id.TypeId, subtypeName);
						if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(defId, out blockDefinition))
						{
							myObjectBuilder_CubeBlock = block;
							myObjectBuilder_CubeBlock.ColorMaskHSV = array2[i];
							myObjectBuilder_CubeBlock.SubtypeName = subtypeName;
							return myObjectBuilder_CubeBlock;
						}
					}
				}
			}
			if (myObjectBuilder_CubeBlock == null)
			{
				return null;
			}
		}
		return myObjectBuilder_CubeBlock;
	}

	private MySlimBlock AddBlock(MyObjectBuilder_CubeBlock objectBuilder, bool testMerge)
	{
		try
		{
			if (Skeleton == null)
			{
				Skeleton = new MyGridSkeleton();
			}
			objectBuilder = UpgradeCubeBlock(objectBuilder, out var blockDefinition);
			if (objectBuilder == null)
			{
				return null;
			}
			try
			{
				return AddCubeBlock(objectBuilder, testMerge, blockDefinition);
			}
			catch (DuplicateIdException ex)
			{
				string msg = "ERROR while adding cube " + blockDefinition.DisplayNameText.ToString() + ": " + ex.ToString();
				MyLog.Default.WriteLine(msg);
				return null;
			}
		}
		finally
		{
		}
	}

	private MySlimBlock AddCubeBlock(MyObjectBuilder_CubeBlock objectBuilder, bool testMerge, MyCubeBlockDefinition blockDefinition)
	{
		Vector3I min = objectBuilder.Min;
		MySlimBlock.ComputeMax(blockDefinition, objectBuilder.BlockOrientation, ref min, out var max);
		if (!CanAddCubes(min, max))
		{
			return null;
		}
		object obj = MyCubeBlockFactory.CreateCubeBlock(objectBuilder);
		MySlimBlock mySlimBlock = obj as MySlimBlock;
		if (mySlimBlock == null)
		{
			mySlimBlock = new MySlimBlock();
		}
		if (!mySlimBlock.Init(objectBuilder, this, obj as MyCubeBlock))
		{
			return null;
		}
		if (mySlimBlock.FatBlock != null)
		{
			mySlimBlock.FatBlock.Render.FadeIn = Render.FadeIn;
			mySlimBlock.FatBlock.HookMultiplayer();
		}
		mySlimBlock.AddNeighbours();
		BoundsInclude(mySlimBlock);
		if (mySlimBlock.FatBlock != null)
		{
			Hierarchy.AddChild(mySlimBlock.FatBlock);
			GridSystems.RegisterInSystems(mySlimBlock.FatBlock);
			if (mySlimBlock.FatBlock.Render.NeedsDrawFromParent)
			{
				m_blocksForDraw.Add(mySlimBlock.FatBlock);
				mySlimBlock.FatBlock.Render.SetVisibilityUpdates(state: true);
			}
			MyObjectBuilderType typeId = mySlimBlock.BlockDefinition.Id.TypeId;
			if (typeId != typeof(MyObjectBuilder_CubeBlock))
			{
				if (!BlocksCounters.ContainsKey(typeId))
				{
					BlocksCounters.Add(typeId, 0);
				}
				BlocksCounters[typeId]++;
			}
		}
		m_cubeBlocks.Add(mySlimBlock);
		if (mySlimBlock.FatBlock != null)
		{
			m_fatBlocks.Add(mySlimBlock.FatBlock);
		}
		if (!m_colorStatistics.ContainsKey(mySlimBlock.ColorMaskHSV))
		{
			m_colorStatistics.Add(mySlimBlock.ColorMaskHSV, 0);
		}
		m_colorStatistics[mySlimBlock.ColorMaskHSV]++;
		((MyBlockOrientation)objectBuilder.BlockOrientation).GetMatrix(out var result);
		MyCubeGridDefinitions.GetRotatedBlockSize(blockDefinition, ref result, out var _);
		Vector3I normal = blockDefinition.Center;
		Vector3I.TransformNormal(ref normal, ref result, out var _);
		bool flag = true;
		Vector3I pos = mySlimBlock.Min;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref mySlimBlock.Min, ref mySlimBlock.Max);
		while (vector3I_RangeIterator.IsValid())
		{
			flag &= AddCube(mySlimBlock, ref pos, result, blockDefinition);
			vector3I_RangeIterator.GetNext(out pos);
		}
		if (mySlimBlock.BlockDefinition.IsStandAlone)
		{
			m_standAloneBlockCount++;
		}
		if (Physics != null)
		{
			Physics.AddBlock(mySlimBlock);
		}
		FixSkeleton(mySlimBlock);
		mySlimBlock.AddAuthorship();
		if (testMerge)
		{
			MyCubeGrid myCubeGrid = DetectMerge(mySlimBlock);
			if (myCubeGrid != null && myCubeGrid != this)
			{
				mySlimBlock = myCubeGrid.GetCubeBlock(mySlimBlock.Position);
			}
			else
			{
				NotifyBlockAdded(mySlimBlock);
			}
		}
		else
		{
			NotifyBlockAdded(mySlimBlock);
		}
		m_PCU += (mySlimBlock.ComponentStack.IsFunctional ? mySlimBlock.BlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST);
		if (mySlimBlock.FatBlock is MyReactor)
		{
			NumberOfReactors++;
		}
		MarkForDraw();
		return mySlimBlock;
	}

	public void FixSkeleton(MySlimBlock cubeBlock, bool simplePhysicsUpdateOnly = false)
	{
		float maxBoneError = MyGridSkeleton.GetMaxBoneError(GridSize);
		maxBoneError *= maxBoneError;
		Vector3I end = (cubeBlock.Min + Vector3I.One) * 2;
		Vector3I start = cubeBlock.Min * 2;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref start, ref end);
		while (vector3I_RangeIterator.IsValid())
		{
			Vector3 definitionOffsetWithNeighbours = Skeleton.GetDefinitionOffsetWithNeighbours(cubeBlock.Min, start, this);
			if (definitionOffsetWithNeighbours.LengthSquared() < maxBoneError)
			{
				Skeleton.Bones.Remove(start);
			}
			else
			{
				Skeleton.Bones[start] = definitionOffsetWithNeighbours;
			}
			vector3I_RangeIterator.GetNext(out start);
		}
		if (cubeBlock.BlockDefinition.Skeleton == null || cubeBlock.BlockDefinition.Skeleton.Count <= 0 || Physics == null)
		{
			return;
		}
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (simplePhysicsUpdateOnly)
					{
						MySlimBlock cubeBlock2 = GetCubeBlock(new Vector3I(i, j, k));
						if (cubeBlock2 != null && cubeBlock2.FatBlock != null)
						{
							cubeBlock2.FatBlock.RaisePhysicsChanged();
						}
					}
					else
					{
						SetCubeDirty(new Vector3I(i, j, k) + cubeBlock.Min);
					}
				}
			}
		}
		if (cubeBlock.FatBlock != null)
		{
			cubeBlock.FatBlock.RaisePhysicsChanged();
		}
	}

	public void EnqueueDestructionDeformationBlock(Vector3I position)
	{
		if (Sync.IsServer)
		{
			m_destructionDeformationQueue.Add(position);
			ScheduleSendDirtyBlocks();
		}
	}

	public void EnqueueDestroyedBlock(Vector3I position)
	{
		if (Sync.IsServer)
		{
			m_destroyBlockQueue.Add(position);
			ScheduleSendDirtyBlocks();
		}
	}

	public void EnqueueRemovedBlock(Vector3I position)
	{
		if (Sync.IsServer)
		{
			m_removeBlockQueue.Add(position);
			ScheduleSendDirtyBlocks();
		}
	}

	private void ScheduleSendDirtyBlocks()
	{
		if (m_destroyBlockQueue.Count + m_destructionDeformationQueue.Count + m_removeBlockQueue.Count == 1)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, SendRemovedBlocks, 2);
		}
	}

	public void SendRemovedBlocks()
	{
		if (m_destroyBlockQueue.Count > 0 || m_destructionDeformationQueue.Count > 0 || m_removeBlockQueue.Count > 0)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RemovedBlocks, m_destroyBlockQueue, m_destructionDeformationQueue, m_removeBlockQueue);
			m_removeBlockQueue.Clear();
			m_destroyBlockQueue.Clear();
			m_destructionDeformationQueue.Clear();
		}
	}

	[Event(null, 3671)]
	[Reliable]
	[Broadcast]
	private void RemovedBlocks(List<Vector3I> destroyLocations, List<Vector3I> DestructionDeformationLocation, List<Vector3I> LocationsWithoutGenerator)
	{
		if (destroyLocations.Count > 0)
		{
			BlocksDestroyed(destroyLocations);
		}
		if (LocationsWithoutGenerator.Count > 0)
		{
			BlocksRemoved(LocationsWithoutGenerator);
		}
		if (DestructionDeformationLocation.Count > 0)
		{
			BlocksDeformed(DestructionDeformationLocation);
		}
	}

	public void EnqueueRemovedBlockWithId(Vector3I position, ushort? compoundId = null)
	{
		if (Sync.IsServer)
		{
			BlockPositionId item = new BlockPositionId
			{
				Position = position,
				CompoundId = (uint)(((int?)compoundId) ?? (-1))
			};
			m_removeBlockWithIdQueue.Add(item);
			ScheduleSendDirtyBlocksWithIds();
		}
	}

	private void ScheduleSendDirtyBlocksWithIds()
	{
		if (m_destroyBlockQueue.Count + m_destructionDeformationQueue.Count + m_removeBlockQueue.Count == 1)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, SendRemovedBlocksWithIds, 2);
		}
	}

	public void SendRemovedBlocksWithIds()
	{
		if (m_removeBlockWithIdQueue.Count > 0 || m_destroyBlockWithIdQueue.Count > 0)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RemovedBlocksWithIds, m_destroyBlockWithIdQueue, m_removeBlockWithIdQueue);
			m_removeBlockWithIdQueue.Clear();
			m_destroyBlockWithIdQueue.Clear();
		}
	}

	[Event(null, 3721)]
	[Reliable]
	[Broadcast]
	private void RemovedBlocksWithIds(List<BlockPositionId> destroyBlockWithIdQueueWithoutGenerators, List<BlockPositionId> removeBlockWithIdQueueWithoutGenerators)
	{
		if (destroyBlockWithIdQueueWithoutGenerators.Count > 0)
		{
			BlocksWithIdRemoved(destroyBlockWithIdQueueWithoutGenerators);
		}
		if (removeBlockWithIdQueueWithoutGenerators.Count > 0)
		{
			BlocksWithIdRemoved(removeBlockWithIdQueueWithoutGenerators);
		}
	}

	[Event(null, 3737)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void RemoveBlocksBuiltByIDs(List<long> identityIDs)
	{
		foreach (long identityID in identityIDs)
		{
			foreach (MySlimBlock item in FindBlocksBuiltByID(identityID))
			{
				RemoveBlock(item, updatePhysics: true);
			}
		}
	}

	[Event(null, 3752)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void TransferBlocksBuiltByID(long oldAuthor, long newAuthor)
	{
		foreach (MySlimBlock item in FindBlocksBuiltByID(oldAuthor))
		{
			item.TransferAuthorship(newAuthor);
		}
	}

	public void TransferBlocksBuiltByIDClient(long oldAuthor, long newAuthor)
	{
		foreach (MySlimBlock item in FindBlocksBuiltByID(oldAuthor))
		{
			item.TransferAuthorshipClient(newAuthor);
		}
	}

	public void TransferBlockLimitsBuiltByID(long author, MyBlockLimits oldLimits, MyBlockLimits newLimits)
	{
		foreach (MySlimBlock item in FindBlocksBuiltByID(author))
		{
			item.TransferLimits(oldLimits, newLimits);
		}
	}

	public HashSet<MySlimBlock> FindBlocksBuiltByID(long identityID)
	{
		return FindBlocksBuiltByID(identityID, new HashSet<MySlimBlock>());
	}

	public HashSet<MySlimBlock> FindBlocksBuiltByID(long identityID, HashSet<MySlimBlock> builtBlocks)
	{
		foreach (MySlimBlock cubeBlock in m_cubeBlocks)
		{
			if (cubeBlock.BuiltBy == identityID)
			{
				builtBlocks.Add(cubeBlock);
			}
		}
		return builtBlocks;
	}

	public MySlimBlock BuildGeneratedBlock(MyBlockLocation location, Vector3 colorMaskHsv, MyStringHash skinId)
	{
		MyDefinitionId id = location.BlockDefinition;
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(id);
		location.Orientation.GetQuaternion(out var result);
		return BuildBlock(cubeBlockDefinition, colorMaskHsv, skinId, location.Min, result, location.Owner, location.EntityId, null);
	}

	public void BuildBlockRequestInternal(MyBlockVisuals visuals, MyBlockLocation location, MyObjectBuilder_CubeBlock blockObjectBuilder, long builderEntityId, bool instantBuild, long ownerId, ulong sender, bool isProjection = false)
	{
		MyEntity entity = null;
		MyEntities.TryGetEntityById(builderEntityId, out entity);
		bool flag = sender == Sync.MyId || MySession.Static.HasPlayerCreativeRights(sender);
		if ((entity == null && !flag && !MySession.Static.CreativeMode) || !MySessionComponentSafeZones.IsActionAllowed(this, isProjection ? MySafeZoneAction.BuildingProjections : MySafeZoneAction.Building, builderEntityId, 0uL) || !MySession.Static.GetComponent<MySessionComponentDLC>().HasDefinitionDLC(location.BlockDefinition, sender) || (MySession.Static.ResearchEnabled && !flag && !MySessionComponentResearch.Static.CanUse(ownerId, location.BlockDefinition)))
		{
			return;
		}
		MySessionComponentGameInventory component = MySession.Static.GetComponent<MySessionComponentGameInventory>();
		if (component != null && !component.HasItemWithDefinitionCheck(location.BlockDefinition.SubtypeId, sender, MyGameInventoryItemSlot.Block))
		{
			return;
		}
		MyBlockLocation? resultBlock = null;
		MyDefinitionManager.Static.TryGetCubeBlockDefinition(location.BlockDefinition, out var blockDefinition);
		MyBlockOrientation orientation = location.Orientation;
		location.Orientation.GetQuaternion(out var result);
		MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = blockDefinition.GetBuildProgressModelMountPoints(MyComponentStack.NewBlockIntegrity);
		int? ignoreMultiblockId = ((blockObjectBuilder != null && blockObjectBuilder.MultiBlockId != 0) ? new int?(blockObjectBuilder.MultiBlockId) : ((int?)null));
		Vector3I position = location.CenterPos;
		visuals.SkinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(visuals.SkinId, sender) ?? MyStringHash.NullOrEmpty;
		if (!CanPlaceBlock(location.Min, location.Max, orientation, blockDefinition, 0uL, ignoreMultiblockId, ignoreFracturedPieces: false, isProjection) || !CheckConnectivity(this, blockDefinition, buildProgressModelMountPoints, ref result, ref position))
		{
			return;
		}
		MySlimBlock mySlimBlock = BuildBlockSuccess(ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV), visuals.SkinId, location, blockObjectBuilder, ref resultBlock, entity, flag & instantBuild, ownerId);
		if (mySlimBlock != null && resultBlock.HasValue)
		{
			MyMultiplayer.RaiseEvent(mySlimBlock.CubeGrid, (MyCubeGrid x) => x.BuildBlockSucess, visuals, location, blockObjectBuilder, builderEntityId, flag & instantBuild, ownerId);
			AfterBuildBlockSuccess(resultBlock.Value, instantBuild);
		}
	}

	[Event(null, 3859)]
	[Reliable]
	[Broadcast]
	public void BuildBlockSucess(MyBlockVisuals visuals, MyBlockLocation location, [DynamicObjectBuilder(false)] MyObjectBuilder_CubeBlock blockObjectBuilder, long builderEntityId, bool instantBuild, long ownerId)
	{
		MyEntity entity = null;
		MyEntities.TryGetEntityById(builderEntityId, out entity);
		MyBlockLocation? resultBlock = null;
		BuildBlockSuccess(ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV), visuals.SkinId, location, blockObjectBuilder, ref resultBlock, entity, instantBuild, ownerId);
		if (resultBlock.HasValue)
		{
			AfterBuildBlockSuccess(resultBlock.Value, instantBuild);
		}
	}

	public void BuildBlocks(ref MyBlockBuildArea area, long builderEntityId, long ownerId)
	{
		int num = area.BuildAreaSize.X * area.BuildAreaSize.Y * area.BuildAreaSize.Z;
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(area.DefinitionId);
		if (!MySession.Static.CheckLimitsAndNotify(ownerId, cubeBlockDefinition.GetLimitType(), num * cubeBlockDefinition.PCU, num, BlocksCount))
		{
			return;
		}
		ulong steamId = MySession.Static.Players.TryGetSteamId(ownerId);
		if (MySession.Static.GetComponent<MySessionComponentDLC>().HasDefinitionDLC(cubeBlockDefinition, steamId))
		{
			bool arg = MySession.Static.CreativeToolsEnabled(Sync.MyId);
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BuildBlocksAreaRequest, area, builderEntityId, arg, ownerId, Sync.MyId, cubeBlockDefinition?.DisplayNameText ?? "");
		}
	}

	public void BuildBlocks(Vector3 colorMaskHsv, MyStringHash skinId, HashSet<MyBlockLocation> locations, long builderEntityId, long ownerId)
	{
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(locations.First().BlockDefinition);
		string limitType = cubeBlockDefinition.GetLimitType();
		bool flag = MySession.Static.CreativeToolsEnabled(Sync.MyId);
		bool flag2 = flag || MySession.Static.CreativeMode;
		if (!MySession.Static.CheckLimitsAndNotify(ownerId, limitType, flag2 ? (locations.Count * cubeBlockDefinition.PCU) : locations.Count, locations.Count, BlocksCount))
		{
			return;
		}
		ulong steamId = MySession.Static.Players.TryGetSteamId(ownerId);
		if (!MySession.Static.GetComponent<MySessionComponentDLC>().HasDefinitionDLC(cubeBlockDefinition, steamId))
		{
			return;
		}
		MySessionComponentGameInventory component = MySession.Static.GetComponent<MySessionComponentGameInventory>();
		if (component == null || component.HasItemWithDefinitionCheck(cubeBlockDefinition.Id.SubtypeId, steamId, MyGameInventoryItemSlot.Block))
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BuildBlocksRequest, new MyBlockVisuals(colorMaskHsv.PackHSVToUint(), skinId), locations, builderEntityId, flag, ownerId);
		}
	}

	[Event(null, 3922)]
	[Reliable]
	[Server]
	private void BuildBlocksRequest(MyBlockVisuals visuals, HashSet<MyBlockLocation> locations, long builderEntityId, bool instantBuild, long ownerId)
	{
		if (!MySession.Static.CreativeMode && !MyEventContext.Current.IsLocallyInvoked && !MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value))
		{
			instantBuild = false;
		}
		if (!Editable)
		{
			return;
		}
		m_tmpBuildList.Clear();
		MyEntity entity = null;
		MyEntities.TryGetEntityById(builderEntityId, out entity);
		MyCubeBuilder.BuildComponent.GetBlocksPlacementMaterials(locations, this);
		bool flag = MySession.Static.CreativeToolsEnabled(MyEventContext.Current.Sender.Value) || MySession.Static.CreativeMode;
		bool flag2 = MyEventContext.Current.IsLocallyInvoked || MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value);
		if ((entity == null && !flag2 && !MySession.Static.CreativeMode) || (!MyCubeBuilder.BuildComponent.HasBuildingMaterials(entity) && !flag2))
		{
			return;
		}
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(locations.First().BlockDefinition);
		string limitType = cubeBlockDefinition.GetLimitType();
		if (!IsWithinWorldLimits(ownerId, locations.Count, flag ? (locations.Count * cubeBlockDefinition.PCU) : locations.Count, limitType))
		{
			return;
		}
		Vector3 colorMaskHsv = ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV);
		ulong value = MyEventContext.Current.Sender.Value;
		visuals.SkinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(visuals.SkinId, value) ?? MyStringHash.NullOrEmpty;
		BuildBlocksSuccess(colorMaskHsv, visuals.SkinId, locations, m_tmpBuildList, entity, flag2 & instantBuild, ownerId, MyEventContext.Current.Sender.Value);
		if (m_tmpBuildList.Count > 0)
		{
			MySession.Static.TotalBlocksCreated += (uint)m_tmpBuildList.Count;
			if (MySession.Static.ControlledEntity is MyCockpit)
			{
				MySession.Static.TotalBlocksCreatedFromShips += (uint)m_tmpBuildList.Count;
			}
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BuildBlocksClient, visuals, m_tmpBuildList, builderEntityId, flag2 & instantBuild, ownerId);
			if (Sync.IsServer && !Sandbox.Engine.Platform.Game.IsDedicated && MySession.Static.LocalPlayerId == ownerId)
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudPlaceBlock);
			}
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BuildBlocksFailedNotify, new EndpointId(MyEventContext.Current.Sender.Value));
		}
		AfterBuildBlocksSuccess(m_tmpBuildList, instantBuild);
	}

	[Event(null, 3991)]
	[Reliable]
	[Client]
	public void BuildBlocksFailedNotify()
	{
		if (MyCubeBuilder.Static != null)
		{
			MyCubeBuilder.Static.NotifyPlacementUnable();
		}
	}

	[Event(null, 3998)]
	[Reliable]
	[Broadcast]
	public void BuildBlocksClient(MyBlockVisuals visuals, HashSet<MyBlockLocation> locations, long builderEntityId, bool instantBuild, long ownerId)
	{
		m_tmpBuildList.Clear();
		MyEntity entity = null;
		MyEntities.TryGetEntityById(builderEntityId, out entity);
		BuildBlocksSuccess(ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV), visuals.SkinId, locations, m_tmpBuildList, entity, instantBuild, ownerId, 0uL);
		if (ownerId == MySession.Static.LocalPlayerId)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudPlaceBlock);
		}
		AfterBuildBlocksSuccess(m_tmpBuildList, instantBuild);
	}

	[Event(null, 4012)]
	[Reliable]
	[Server]
	private void BuildBlocksAreaRequest(MyBlockBuildArea area, long builderEntityId, bool instantBuild, long ownerId, ulong placingPlayer, string localizedDisplayNameBase = "")
	{
		if (!MySession.Static.CreativeMode && !MyEventContext.Current.IsLocallyInvoked && !MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value))
		{
			instantBuild = false;
		}
		try
		{
			if (!Editable)
			{
				return;
			}
			bool flag = MySession.Static.CreativeToolsEnabled(MyEventContext.Current.Sender.Value) || MySession.Static.CreativeMode;
			bool flag2 = MyEventContext.Current.IsLocallyInvoked || MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value);
			if ((ownerId == 0L && !flag2 && !MySession.Static.CreativeMode) || !MySessionComponentSafeZones.IsActionAllowed(this, MySafeZoneAction.Building, builderEntityId, placingPlayer))
			{
				return;
			}
			MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(area.DefinitionId);
			int num = area.BuildAreaSize.X * area.BuildAreaSize.Y * area.BuildAreaSize.Z;
			if (!IsWithinWorldLimits(ownerId, num, flag ? (num * cubeBlockDefinition.PCU) : num, cubeBlockDefinition.GetLimitType()))
			{
				return;
			}
			int amount = area.BuildAreaSize.X * area.BuildAreaSize.Y * area.BuildAreaSize.Z;
			MyCubeBuilder.BuildComponent.GetBlockAmountPlacementMaterials(cubeBlockDefinition, amount);
			MyEntity entity = null;
			MyEntities.TryGetEntityById(builderEntityId, out entity);
			if (MyCubeBuilder.BuildComponent.HasBuildingMaterials(entity, testTotal: true) || flag2)
			{
				GetValidBuildOffsets(ref area, m_tmpBuildOffsets, m_tmpBuildFailList, placingPlayer);
				CheckAreaConnectivity(this, ref area, m_tmpBuildOffsets, m_tmpBuildFailList);
				int num2 = MyRandom.Instance.CreateRandomSeed();
				area.SkinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(area.SkinId, MyEventContext.Current.Sender.Value) ?? MyStringHash.NullOrEmpty;
				MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BuildBlocksAreaClient, area, num2, m_tmpBuildFailList, builderEntityId, flag2, ownerId);
				BuildBlocksArea(ref area, m_tmpBuildOffsets, builderEntityId, flag2, ownerId, num2, localizedDisplayNameBase);
			}
		}
		finally
		{
			m_tmpBuildOffsets.Clear();
			m_tmpBuildFailList.Clear();
		}
	}

	[Event(null, 4073)]
	[Reliable]
	[Broadcast]
	private void BuildBlocksAreaClient(MyBlockBuildArea area, int entityIdSeed, HashSet<Vector3UByte> failList, long builderEntityId, bool isAdmin, long ownerId)
	{
		try
		{
			GetAllBuildOffsetsExcept(ref area, failList, m_tmpBuildOffsets);
			BuildBlocksArea(ref area, m_tmpBuildOffsets, builderEntityId, isAdmin, ownerId, entityIdSeed);
		}
		finally
		{
			m_tmpBuildOffsets.Clear();
		}
	}

	private void BuildBlocksArea(ref MyBlockBuildArea area, List<Vector3UByte> validOffsets, long builderEntityId, bool isAdmin, long ownerId, int entityIdSeed, string localizedDisplayNameBase = "")
	{
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(area.DefinitionId);
		if (cubeBlockDefinition == null)
		{
			return;
		}
		Quaternion orientation = Base6Directions.GetOrientation(area.OrientationForward, area.OrientationUp);
		Vector3I vector3I = area.StepDelta;
		MyEntity entity = null;
		MyEntities.TryGetEntityById(builderEntityId, out entity);
		try
		{
			IsBlockAreaChange = true;
			bool flag = false;
			validOffsets.Sort(Vector3UByte.Comparer);
			using (MyRandom.Instance.PushSeed(entityIdSeed))
			{
				foreach (Vector3UByte validOffset in validOffsets)
				{
					Vector3I vector3I2 = area.PosInGrid + validOffset * vector3I;
					MySlimBlock mySlimBlock = BuildBlock(cubeBlockDefinition, ColorExtensions.UnpackHSVFromUint(area.ColorMaskHSV), area.SkinId, vector3I2 + area.BlockMin, orientation, ownerId, MyEntityIdentifier.AllocateId(), entity, null, updateVolume: false, testMerge: false, isAdmin, localizedDisplayNameBase);
					if (mySlimBlock == null)
					{
						continue;
					}
					ChangeBlockOwner(mySlimBlock, ownerId);
					flag = true;
					m_tmpBuildSuccessBlocks.Add(mySlimBlock);
					if (ownerId == MySession.Static.LocalPlayerId)
					{
						MySession.Static.TotalBlocksCreated++;
						if (MySession.Static.ControlledEntity is MyCockpit)
						{
							MySession.Static.TotalBlocksCreatedFromShips++;
						}
					}
				}
			}
			BoundingBoxD boundingBox = BoundingBoxD.CreateInvalid();
			foreach (MySlimBlock tmpBuildSuccessBlock in m_tmpBuildSuccessBlocks)
			{
				tmpBuildSuccessBlock.GetWorldBoundingBox(out var aabb);
				boundingBox.Include(aabb);
				if (tmpBuildSuccessBlock.FatBlock != null)
				{
					tmpBuildSuccessBlock.FatBlock.OnBuildSuccess(ownerId, isAdmin);
				}
			}
			if (m_tmpBuildSuccessBlocks.Count > 0)
			{
				if (IsStatic && Sync.IsServer)
				{
					List<MyEntity> entitiesInAABB = MyEntities.GetEntitiesInAABB(ref boundingBox);
					foreach (MySlimBlock tmpBuildSuccessBlock2 in m_tmpBuildSuccessBlocks)
					{
						DetectMerge(tmpBuildSuccessBlock2, null, entitiesInAABB);
					}
					entitiesInAABB.Clear();
				}
				m_tmpBuildSuccessBlocks[0].PlayConstructionSound(MyIntegrityChangeEnum.ConstructionBegin);
				UpdateGridAABB();
			}
			if (MySession.Static.LocalPlayerId == ownerId)
			{
				if (flag)
				{
					MyGuiAudio.PlaySound(MyGuiSounds.HudPlaceBlock);
				}
				else
				{
					MyGuiAudio.PlaySound(MyGuiSounds.HudUnable);
				}
			}
		}
		finally
		{
			m_tmpBuildSuccessBlocks.Clear();
			IsBlockAreaChange = false;
			OnBlocksChangeFinishedGlobally.InvokeIfNotNull(null, this);
		}
	}

	private void GetAllBuildOffsetsExcept(ref MyBlockBuildArea area, HashSet<Vector3UByte> exceptList, List<Vector3UByte> resultOffsets)
	{
		Vector3UByte item = default;
		item.X = 0;
		while (item.X < area.BuildAreaSize.X)
		{
			item.Y = 0;
			while (item.Y < area.BuildAreaSize.Y)
			{
				item.Z = 0;
				while (item.Z < area.BuildAreaSize.Z)
				{
					if (!exceptList.Contains(item))
					{
						resultOffsets.Add(item);
					}
					item.Z++;
				}
				item.Y++;
			}
			item.X++;
		}
	}

	private void GetValidBuildOffsets(ref MyBlockBuildArea area, List<Vector3UByte> resultOffsets, HashSet<Vector3UByte> resultFailList, ulong placingPlayer = 0uL)
	{
		Vector3I vector3I = area.StepDelta;
		MyBlockOrientation orientation = new MyBlockOrientation(area.OrientationForward, area.OrientationUp);
		MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(area.DefinitionId);
		Vector3UByte vector3UByte = default;
		vector3UByte.X = 0;
		while (vector3UByte.X < area.BuildAreaSize.X)
		{
			vector3UByte.Y = 0;
			while (vector3UByte.Y < area.BuildAreaSize.Y)
			{
				vector3UByte.Z = 0;
				while (vector3UByte.Z < area.BuildAreaSize.Z)
				{
					Vector3I vector3I2 = area.PosInGrid + vector3UByte * vector3I;
					if (CanPlaceBlock(vector3I2 + area.BlockMin, vector3I2 + area.BlockMax, orientation, cubeBlockDefinition, placingPlayer))
					{
						resultOffsets.Add(vector3UByte);
					}
					else
					{
						resultFailList.Add(vector3UByte);
					}
					vector3UByte.Z++;
				}
				vector3UByte.Y++;
			}
			vector3UByte.X++;
		}
	}

	private void BuildBlocksSuccess(Vector3 colorMaskHsv, MyStringHash skinId, HashSet<MyBlockLocation> locations, HashSet<MyBlockLocation> resultBlocks, MyEntity builder, bool instantBuilt, long ownerId, ulong placingPlayer = 0uL)
	{
		bool flag = true;
		while ((locations.Count > 0) & flag)
		{
			flag = false;
			foreach (MyBlockLocation location in locations)
			{
				MyBlockOrientation orientation = location.Orientation;
				orientation.GetQuaternion(out var result);
				Vector3I center = location.CenterPos;
				MyDefinitionManager.Static.TryGetCubeBlockDefinition(location.BlockDefinition, out var blockDefinition);
				if (blockDefinition == null)
				{
					return;
				}
				MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = blockDefinition.GetBuildProgressModelMountPoints(MyComponentStack.NewBlockIntegrity);
				if (!Sync.IsServer || CanPlaceWithConnectivity(location, ref result, ref center, blockDefinition, buildProgressModelMountPoints, placingPlayer))
				{
					MySlimBlock mySlimBlock = BuildBlock(blockDefinition, colorMaskHsv, skinId, location.Min, result, location.Owner, location.EntityId, builder, null, updateVolume: true, testMerge: false, instantBuilt);
					if (mySlimBlock != null)
					{
						ChangeBlockOwner(mySlimBlock, ownerId);
						MyBlockLocation item = location;
						resultBlocks.Add(item);
					}
					flag = true;
					locations.Remove(location);
					break;
				}
			}
		}
	}

	private bool CanPlaceWithConnectivity(MyBlockLocation location, ref Quaternion orientation, ref Vector3I center, MyCubeBlockDefinition blockDefinition, MyCubeBlockDefinition.MountPoint[] mountPoints, ulong placingPlayer = 0uL)
	{
		if (CanPlaceBlock(location.Min, location.Max, location.Orientation, blockDefinition, placingPlayer))
		{
			return CheckConnectivity(this, blockDefinition, mountPoints, ref orientation, ref center);
		}
		return false;
	}

	private MySlimBlock BuildBlockSuccess(Vector3 colorMaskHsv, MyStringHash skinId, MyBlockLocation location, MyObjectBuilder_CubeBlock objectBuilder, ref MyBlockLocation? resultBlock, MyEntity builder, bool instantBuilt, long ownerId)
	{
		location.Orientation.GetQuaternion(out var result);
		MyDefinitionManager.Static.TryGetCubeBlockDefinition(location.BlockDefinition, out var blockDefinition);
		if (blockDefinition == null)
		{
			return null;
		}
		MySlimBlock mySlimBlock = BuildBlock(blockDefinition, colorMaskHsv, skinId, location.Min, result, location.Owner, location.EntityId, instantBuilt ? null : builder, objectBuilder);
		if (mySlimBlock != null)
		{
			ChangeBlockOwner(mySlimBlock, ownerId);
			resultBlock = location;
			mySlimBlock.PlayConstructionSound(MyIntegrityChangeEnum.ConstructionBegin);
		}
		else
		{
			resultBlock = null;
		}
		return mySlimBlock;
	}

	private static void ChangeBlockOwner(MySlimBlock block, long ownerId)
	{
		if (block.FatBlock != null)
		{
			block.FatBlock.ChangeOwner(ownerId, MyOwnershipShareModeEnum.Faction);
		}
	}

	private void AfterBuildBlocksSuccess(HashSet<MyBlockLocation> builtBlocks, bool instantBuild)
	{
		foreach (MyBlockLocation builtBlock in builtBlocks)
		{
			AfterBuildBlockSuccess(builtBlock, instantBuild);
			MySlimBlock cubeBlock = GetCubeBlock(builtBlock.CenterPos);
			DetectMerge(cubeBlock);
		}
	}

	private void AfterBuildBlockSuccess(MyBlockLocation builtBlock, bool instantBuild)
	{
		MySlimBlock cubeBlock = GetCubeBlock(builtBlock.CenterPos);
		if (cubeBlock != null && cubeBlock.FatBlock != null)
		{
			cubeBlock.FatBlock.OnBuildSuccess(builtBlock.Owner, instantBuild);
		}
	}

	public void MechanicalConnectionBlockAttachUpdateStatusChanged(MyMechanicalConnectionBlockBase mechConBlock)
	{
		if (mechConBlock.IsWaitingOnAttachUpdate)
		{
			if (!BlocksWaitingOnAttachUpdate.Contains(mechConBlock))
			{
				BlocksWaitingOnAttachUpdate.Add(mechConBlock);
			}
		}
		else
		{
			BlocksWaitingOnAttachUpdate.Remove(mechConBlock);
		}
	}

	public void RazeBlocksDelayed(ref Vector3I pos, ref Vector3UByte size, long builderEntityId)
	{
		bool flag = false;
		Vector3UByte vector3UByte = default;
		vector3UByte.X = 0;
		while (vector3UByte.X <= size.X)
		{
			vector3UByte.Y = 0;
			while (vector3UByte.Y <= size.Y)
			{
				vector3UByte.Z = 0;
				while (vector3UByte.Z <= size.Z)
				{
					Vector3I pos2 = pos + vector3UByte;
					MySlimBlock cubeBlock = GetCubeBlock(pos2);
					if (cubeBlock != null && cubeBlock.FatBlock != null && !cubeBlock.FatBlock.IsSubBlock && cubeBlock.FatBlock is MyCockpit { Pilot: not null } myCockpit)
					{
						if (!flag)
						{
							flag = true;
							m_isRazeBatchDelayed = true;
							m_delayedRazeBatch = new MyDelayedRazeBatch(pos, size);
							m_delayedRazeBatch.Occupied = new HashSet<MyCockpit>();
						}
						m_delayedRazeBatch.Occupied.Add(myCockpit);
					}
					vector3UByte.Z++;
				}
				vector3UByte.Y++;
			}
			vector3UByte.X++;
		}
		if (!flag)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksAreaRequest, pos, size, builderEntityId, Sync.MyId);
		}
		else if (!MySession.Static.CreativeMode && MyMultiplayer.Static != null && MySession.Static.IsUserAdmin(Sync.MyId))
		{
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.YES_NO, callback: OnClosedMessageBox, messageText: MyTexts.Get(MyCommonTexts.RemovePilotToo)));
		}
		else
		{
			OnClosedMessageBox(MyGuiScreenMessageBox.ResultEnum.NO);
		}
	}

	public void OnClosedMessageBox(MyGuiScreenMessageBox.ResultEnum result)
	{
		if (!m_isRazeBatchDelayed)
		{
			return;
		}
		if (Closed)
		{
			m_delayedRazeBatch.Occupied.Clear();
			m_delayedRazeBatch = null;
			m_isRazeBatchDelayed = false;
			return;
		}
		if (result == MyGuiScreenMessageBox.ResultEnum.NO)
		{
			foreach (MyCockpit item in m_delayedRazeBatch.Occupied)
			{
				if (item.Pilot != null && !item.MarkedForClose)
				{
					item.RequestRemovePilot();
				}
			}
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksAreaRequest, m_delayedRazeBatch.Pos, m_delayedRazeBatch.Size, MySession.Static.LocalCharacterEntityId, Sync.MyId);
		m_delayedRazeBatch.Occupied.Clear();
		m_delayedRazeBatch = null;
		m_isRazeBatchDelayed = false;
	}

	public void RazeBlocks(ref Vector3I pos, ref Vector3UByte size, long builderEntityId = 0L)
	{
		ulong arg = 0uL;
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksAreaRequest, pos, size, builderEntityId, arg);
	}

	[Event(null, 4432)]
	[Reliable]
	[Server]
	private void RazeBlocksAreaRequest(Vector3I pos, Vector3UByte size, long builderEntityId, ulong placingPlayer)
	{
		if (!MySession.Static.CreativeMode && !MyEventContext.Current.IsLocallyInvoked && !MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value))
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
			return;
		}
		try
		{
			ulong user = (MyEventContext.Current.IsLocallyInvoked ? placingPlayer : MyEventContext.Current.Sender.Value);
			GetRazeAreaInGridBounds(pos, size, out var areaMin, out var areaMax);
			Vector3I vector3I = default;
			vector3I.X = areaMin.X;
			while (vector3I.X <= areaMax.X)
			{
				vector3I.Y = areaMin.Y;
				while (vector3I.Y <= areaMax.Y)
				{
					vector3I.Z = areaMin.Z;
					while (vector3I.Z <= areaMax.Z)
					{
						Vector3UByte razeOffset = GetRazeOffset(pos, vector3I);
						MySlimBlock cubeBlock = GetCubeBlock(vector3I);
						if (cubeBlock == null || (cubeBlock.FatBlock != null && cubeBlock.FatBlock.IsSubBlock))
						{
							m_tmpBuildFailList.Add(razeOffset);
						}
						else
						{
							cubeBlock.ComputeWorldCenter(out var worldCenter);
							if (!MySessionComponentSafeZones.IsActionAllowed(worldCenter, MySafeZoneAction.Grinding, builderEntityId, user))
							{
								m_tmpBuildFailList.Add(razeOffset);
							}
						}
						vector3I.Z++;
					}
					vector3I.Y++;
				}
				vector3I.X++;
			}
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksAreaSuccess, pos, size, m_tmpBuildFailList);
			RazeBlocksAreaSuccess(pos, size, m_tmpBuildFailList);
		}
		finally
		{
			m_tmpBuildFailList.Clear();
		}
	}

	[Event(null, 4478)]
	[Reliable]
	[Broadcast]
	private void RazeBlocksAreaSuccess(Vector3I pos, Vector3UByte size, HashSet<Vector3UByte> resultFailList)
	{
		IsBlockAreaChange = true;
		Vector3I vector3I = Vector3I.MaxValue;
		Vector3I vector3I2 = Vector3I.MinValue;
		GetRazeAreaInGridBounds(pos, size, out var areaMin, out var areaMax);
		Vector3I vector3I3 = default;
		vector3I3.X = areaMin.X;
		while (vector3I3.X <= areaMax.X)
		{
			vector3I3.Y = areaMin.Y;
			while (vector3I3.Y <= areaMax.Y)
			{
				vector3I3.Z = areaMin.Z;
				while (vector3I3.Z <= areaMax.Z)
				{
					if (!resultFailList.Contains(GetRazeOffset(pos, vector3I3)))
					{
						MySlimBlock cubeBlock = GetCubeBlock(vector3I3);
						if (cubeBlock != null)
						{
							vector3I = Vector3I.Min(vector3I, cubeBlock.Min);
							vector3I2 = Vector3I.Max(vector3I2, cubeBlock.Max);
							RemoveBlockByCubeBuilder(cubeBlock);
						}
					}
					vector3I3.Z++;
				}
				vector3I3.Y++;
			}
			vector3I3.X++;
		}
		if (Physics != null)
		{
			Physics.AddDirtyArea(vector3I, vector3I2);
		}
		IsBlockAreaChange = false;
		OnBlocksChangeFinishedGlobally.InvokeIfNotNull(this, null);
	}

	private void GetRazeAreaInGridBounds(Vector3I pos, Vector3UByte size, out Vector3I areaMin, out Vector3I areaMax)
	{
		areaMin = Vector3I.Max(pos, m_min);
		areaMax = new Vector3I((int)Math.Min((long)pos.X + (long)size.X, m_max.X), (int)Math.Min((long)pos.Y + (long)size.Y, m_max.Y), (int)Math.Min((long)pos.Z + (long)size.Z, m_max.Z));
	}

	private static Vector3UByte GetRazeOffset(Vector3I pos, Vector3I loc)
	{
		return new Vector3UByte((byte)(loc.X - pos.X), (byte)(loc.Y - pos.Y), (byte)(loc.Z - pos.Z));
	}

	public void RazeBlock(Vector3I position, ulong user = 0uL)
	{
		m_tmpPositionListSend.Clear();
		m_tmpPositionListSend.Add(position);
		RazeBlocks(m_tmpPositionListSend, 0L, user);
	}

	public void RazeBlocks(List<Vector3I> locations, long builderEntityId = 0L, ulong user = 0uL)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksRequest, locations, builderEntityId, user);
	}

	[Event(null, 4557)]
	[Reliable]
	[Server]
	public void RazeBlocksRequest(List<Vector3I> locations, long builderEntityId = 0L, ulong user = 0uL)
	{
		m_tmpPositionListReceive.Clear();
		ulong user2 = (MyEventContext.Current.IsLocallyInvoked ? user : MyEventContext.Current.Sender.Value);
		ulong value = MyEventContext.Current.Sender.Value;
		foreach (Vector3I location in locations)
		{
			MySlimBlock cubeBlock = GetCubeBlock(location);
			if (cubeBlock != null)
			{
				cubeBlock.ComputeWorldCenter(out var worldCenter);
				if (MySessionComponentSafeZones.IsActionAllowed(worldCenter, MySafeZoneAction.Grinding, builderEntityId, user2))
				{
					m_tmpPositionListReceive.Add(location);
				}
			}
		}
		if (m_tmpPositionListReceive.Count <= 0)
		{
			return;
		}
		if (!MyEventContext.Current.IsLocallyInvoked && !MySession.Static.CreativeMode && !MySession.Static.CreativeToolsEnabled(value))
		{
			MyLog.Default.Warning($"User {value} is trying to remove block.");
			return;
		}
		RazeBlocksSuccess(m_tmpPositionListReceive, null);
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RazeBlocksClient, m_tmpPositionListReceive);
	}

	[Event(null, 4589)]
	[Reliable]
	[Broadcast]
	public void RazeBlocksClient(List<Vector3I> locations)
	{
		m_tmpPositionListReceive.Clear();
		RazeBlocksSuccess(locations, m_tmpPositionListReceive);
	}

	private void RazeBlocksSuccess(List<Vector3I> locations, List<Vector3I> removedBlocks)
	{
		Vector3I vector3I = Vector3I.MaxValue;
		Vector3I vector3I2 = Vector3I.MinValue;
		foreach (Vector3I location in locations)
		{
			MySlimBlock cubeBlock = GetCubeBlock(location);
			if (cubeBlock != null)
			{
				removedBlocks?.Add(location);
				vector3I = Vector3I.Min(vector3I, cubeBlock.Min);
				vector3I2 = Vector3I.Max(vector3I2, cubeBlock.Max);
				RemoveBlockByCubeBuilder(cubeBlock);
			}
		}
		if (Physics != null)
		{
			Physics.AddDirtyArea(vector3I, vector3I2);
		}
	}

	public void RazeGeneratedBlocks(List<Vector3I> locations)
	{
		Vector3I vector3I = Vector3I.MaxValue;
		Vector3I vector3I2 = Vector3I.MinValue;
		foreach (Vector3I location in locations)
		{
			MySlimBlock cubeBlock = GetCubeBlock(location);
			if (cubeBlock != null)
			{
				vector3I = Vector3I.Min(vector3I, cubeBlock.Min);
				vector3I2 = Vector3I.Max(vector3I2, cubeBlock.Max);
				RemoveBlockByCubeBuilder(cubeBlock);
			}
		}
		if (Physics != null)
		{
			Physics.AddDirtyArea(vector3I, vector3I2);
		}
	}

	public void RazeGeneratedBlocks(List<MySlimBlock> generatedBlocks)
	{
		m_tmpLocations.Clear();
		foreach (MySlimBlock generatedBlock in generatedBlocks)
		{
			if (GetCubeBlock(generatedBlock.Position) != null)
			{
				m_tmpLocations.Add(generatedBlock.Position);
			}
		}
		if (m_tmpLocations.Count > 0)
		{
			RazeGeneratedBlocks(m_tmpLocations);
		}
		m_tmpLocations.Clear();
	}

	private void ScheduleDirtyRegion()
	{
		if (!m_dirtyRegionScheduled)
		{
			Schedule(UpdateQueue.AfterSimulation, UpdateDirtyRegion, 8, parallel: true);
			m_dirtyRegionScheduled = true;
			OnGridMarkedDirty.InvokeIfNotNull(this);
		}
	}

	private void UpdateDirtyRegion()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			ClearDirty();
			DeSchedule(UpdateQueue.AfterSimulation, UpdateDirtyRegion);
			m_dirtyRegionScheduled = false;
		}
		else if (!m_updatingDirty && m_dirtyRegion.IsDirty)
		{
			UpdateDirty();
		}
	}

	public void ColorBlocks(Vector3I min, Vector3I max, Vector3 newHSV, bool playSound)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.ColorBlockRequest, min, max, newHSV, playSound);
	}

	public void ColorGrid(Vector3 newHSV, bool playSound)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.ColorGridFriendlyRequest, newHSV, playSound);
	}

	[Event(null, 4722)]
	[Reliable]
	[Server]
	private void ColorGridFriendlyRequest(Vector3 newHSV, bool playSound)
	{
		if (ColorGridOrBlockRequestValidation() && newHSV.IsValid())
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorGridFriendly, newHSV, playSound);
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorGridBlockFailed, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 4735)]
	[Reliable]
	[Server]
	[Broadcast]
	private void OnColorGridFriendly(Vector3 newHSV, bool playSound)
	{
		if (!newHSV.IsValid())
		{
			MyLog.Default.Warning("OnColorBlock - invalid newHSV value");
		}
		else
		{
			if (!ColorGridOrBlockRequestValidation())
			{
				return;
			}
			bool flag = false;
			foreach (MySlimBlock cubeBlock in CubeBlocks)
			{
				flag |= ChangeColorAndSkin(cubeBlock, newHSV);
			}
			if (playSound & flag)
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudColorBlock);
			}
			GridSystems.EmissiveSystem?.UpdateEmissivity();
		}
	}

	[Event(null, 4766)]
	[Reliable]
	[Client]
	private void OnColorGridBlockFailed()
	{
		if (m_lastTimeDisplayedPaintFail + HUD_NOTIFICATION_TIMEOUT < MySandboxGame.TotalGamePlayTimeInMilliseconds)
		{
			MyHud.Notifications.Add(new MyHudNotification(MySpaceTexts.NotificationCannotPaint));
			m_lastTimeDisplayedPaintFail = MySandboxGame.TotalGamePlayTimeInMilliseconds;
		}
	}

	[Event(null, 4776)]
	[Reliable]
	[Server]
	private void ColorBlockRequest(Vector3I min, Vector3I max, Vector3 newHSV, bool playSound)
	{
		if (ColorGridOrBlockRequestValidation() && newHSV.IsValid())
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorBlock, min, max, newHSV, playSound);
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorGridBlockFailed, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 4790)]
	[Reliable]
	[Server]
	[Broadcast]
	private void OnColorBlock(Vector3I min, Vector3I max, Vector3 newHSV, bool playSound)
	{
		if (!newHSV.IsValid())
		{
			MyLog.Default.Warning("OnColorBlock - invalid newHSV value");
		}
		else
		{
			if (!ColorGridOrBlockRequestValidation())
			{
				return;
			}
			ClampToGridBounds(ref min, ref max);
			bool flag = false;
			Vector3I pos = default;
			pos.X = min.X;
			while (pos.X <= max.X)
			{
				pos.Y = min.Y;
				while (pos.Y <= max.Y)
				{
					pos.Z = min.Z;
					while (pos.Z <= max.Z)
					{
						MySlimBlock cubeBlock = GetCubeBlock(pos);
						if (cubeBlock != null)
						{
							flag |= ChangeColorAndSkin(cubeBlock, newHSV);
						}
						pos.Z++;
					}
					pos.Y++;
				}
				pos.X++;
			}
			if ((playSound & flag) && Vector3D.Distance(MySector.MainCamera.Position, Vector3D.Transform(min * GridSize, WorldMatrix)) < 200.0)
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudColorBlock);
			}
			GridSystems.EmissiveSystem?.UpdateEmissivity();
		}
	}

	public static MyGameInventoryItem GetArmorSkinItem(MyStringHash skinId)
	{
		if (skinId == MyStringHash.NullOrEmpty || MyGameService.InventoryItems == null)
		{
			return null;
		}
		foreach (MyGameInventoryItem inventoryItem in MyGameService.InventoryItems)
		{
			if (inventoryItem.ItemDefinition != null && inventoryItem.ItemDefinition.ItemSlot == MyGameInventoryItemSlot.Armor && !(MyStringHash.GetOrCompute(inventoryItem.ItemDefinition.AssetModifierId) != skinId))
			{
				return inventoryItem;
			}
		}
		return null;
	}

	public void SkinBlocks(Vector3I min, Vector3I max, Vector3? newHSV, MyStringHash? newSkin, bool playSound)
	{
		MyBlockVisuals arg = new MyBlockVisuals(newHSV.HasValue ? newHSV.Value.PackHSVToUint() : 0u, newSkin.HasValue ? newSkin.Value : MyStringHash.NullOrEmpty, newHSV.HasValue, newSkin.HasValue);
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.SkinBlockRequest, min, max, arg, playSound);
	}

	public void SkinGrid(Vector3 newHSV, MyStringHash newSkin, bool playSound, bool applyColor, bool applySkin)
	{
		if (applyColor || applySkin)
		{
			MyMultiplayer.RaiseEvent(arg2: new MyBlockVisuals(newHSV.PackHSVToUint(), newSkin, applyColor, applySkin), arg1: this, action: (MyCubeGrid x) => x.SkinGridFriendlyRequest, arg3: playSound);
		}
	}

	[Event(null, 4882)]
	[Reliable]
	[Server]
	private void SkinGridFriendlyRequest(MyBlockVisuals visuals, bool playSound)
	{
		if (ColorGridOrBlockRequestValidation())
		{
			visuals.SkinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(visuals.SkinId, MyEventContext.Current.Sender.Value) ?? MyStringHash.NullOrEmpty;
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnSkinGridFriendly, visuals, playSound);
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorGridBlockFailed, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 4898)]
	[Reliable]
	[Server]
	[Broadcast]
	private void OnSkinGridFriendly(MyBlockVisuals visuals, bool playSound)
	{
		if (!ColorGridOrBlockRequestValidation())
		{
			return;
		}
		Vector3 value = ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV);
		bool flag = false;
		foreach (MySlimBlock cubeBlock in CubeBlocks)
		{
			flag |= ChangeColorAndSkin(cubeBlock, visuals.ApplyColor ? new Vector3?(value) : ((Vector3?)null), visuals.ApplySkin ? new MyStringHash?(visuals.SkinId) : ((MyStringHash?)null));
		}
		if (playSound & flag)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudColorBlock);
		}
		GridSystems.EmissiveSystem?.UpdateEmissivity();
	}

	[Event(null, 4926)]
	[Reliable]
	[Server]
	private void SkinBlockRequest(Vector3I min, Vector3I max, MyBlockVisuals visuals, bool playSound)
	{
		if (ColorGridOrBlockRequestValidation())
		{
			visuals.SkinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(visuals.SkinId, MyEventContext.Current.Sender.Value) ?? MyStringHash.NullOrEmpty;
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnSkinBlock, min, max, visuals, playSound);
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnColorGridBlockFailed, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 4943)]
	[Reliable]
	[Server]
	[Broadcast]
	private void OnSkinBlock(Vector3I min, Vector3I max, MyBlockVisuals visuals, bool playSound)
	{
		if (!ColorGridOrBlockRequestValidation())
		{
			return;
		}
		Vector3 value = ColorExtensions.UnpackHSVFromUint(visuals.ColorMaskHSV);
		ClampToGridBounds(ref min, ref max);
		bool flag = false;
		Vector3I pos = default;
		pos.X = min.X;
		while (pos.X <= max.X)
		{
			pos.Y = min.Y;
			while (pos.Y <= max.Y)
			{
				pos.Z = min.Z;
				while (pos.Z <= max.Z)
				{
					MySlimBlock cubeBlock = GetCubeBlock(pos);
					if (cubeBlock != null)
					{
						flag |= ChangeColorAndSkin(cubeBlock, visuals.ApplyColor ? new Vector3?(value) : ((Vector3?)null), visuals.ApplySkin ? new MyStringHash?(visuals.SkinId) : ((MyStringHash?)null));
					}
					pos.Z++;
				}
				pos.Y++;
			}
			pos.X++;
		}
		if ((playSound & flag) && Vector3D.Distance(MySector.MainCamera.Position, Vector3D.Transform(min * GridSize, WorldMatrix)) < 200.0)
		{
			MyGuiAudio.PlaySound(MyGuiSounds.HudColorBlock);
		}
		GridSystems.EmissiveSystem?.UpdateEmissivity();
	}

	private void ClampToGridBounds(ref Vector3I min, ref Vector3I max)
	{
		min = Vector3I.Max(min, m_min);
		max = Vector3I.Min(max, m_max);
	}

	public bool ColorGridOrBlockRequestValidation()
	{
		if (!Sync.IsServer)
		{
			return true;
		}
		if (BigOwners.Count == 0)
		{
			return true;
		}
		if (MyEventContext.Current.IsLocallyInvoked)
		{
			return true;
		}
		ulong value = MyEventContext.Current.Sender.Value;
		if (value != 0L && (MySession.Static.IsUserAdmin(value) || MySession.Static.IsUserSpaceMaster(value)))
		{
			return true;
		}
		long user = MySession.Static.Players.TryGetIdentityId(value);
		foreach (long bigOwner in BigOwners)
		{
			switch (MyIDModule.GetRelationPlayerPlayer(bigOwner, user))
			{
			case MyRelationsBetweenPlayers.Self:
				return true;
			case MyRelationsBetweenPlayers.Allies:
				return true;
			}
		}
		return false;
	}

	private MySlimBlock BuildBlock(MyCubeBlockDefinition blockDefinition, Vector3 colorMaskHsv, MyStringHash skinId, Vector3I min, Quaternion orientation, long owner, long entityId, MyEntity builderEntity, MyObjectBuilder_CubeBlock blockObjectBuilder = null, bool updateVolume = true, bool testMerge = true, bool buildAsAdmin = false, string localizedDisplayNameBase = "")
	{
		MyBlockOrientation orientation2 = new MyBlockOrientation(ref orientation);
		if (blockObjectBuilder == null)
		{
			blockObjectBuilder = CreateBlockObjectBuilder(blockDefinition, min, orientation2, entityId, owner, (builderEntity == null || !MySession.Static.SurvivalMode) | buildAsAdmin);
			blockObjectBuilder.ColorMaskHSV = colorMaskHsv;
			blockObjectBuilder.SkinSubtypeId = skinId.String;
		}
		else
		{
			blockObjectBuilder.Min = min;
			blockObjectBuilder.Orientation = orientation;
		}
		MyCubeBuilder.BuildComponent.BeforeCreateBlock(blockDefinition, builderEntity, blockObjectBuilder, buildAsAdmin);
		MySlimBlock mySlimBlock = null;
		Vector3I vector3I = MySlimBlock.ComputePositionInGrid(new MatrixI(orientation2), blockDefinition, min);
		if (!MySession.IsInsideWorld(GridIntegerToWorld(vector3I)))
		{
			return null;
		}
		if (Sync.IsServer)
		{
			MyCubeBuilder.BuildComponent.GetBlockPlacementMaterials(blockDefinition, vector3I, blockObjectBuilder.BlockOrientation, this);
		}
		mySlimBlock = AddBlock(blockObjectBuilder, testMerge);
		if (mySlimBlock != null)
		{
			mySlimBlock.CubeGrid.BoundsInclude(mySlimBlock);
			if (updateVolume)
			{
				mySlimBlock.CubeGrid.UpdateGridAABB();
			}
			if (Sync.IsServer)
			{
				MyCubeBuilder.BuildComponent.AfterSuccessfulBuild(builderEntity, buildAsAdmin);
			}
			MyCubeGrids.NotifyBlockBuilt(this, mySlimBlock);
		}
		return mySlimBlock;
	}

	internal void PerformCutouts(List<MyGridPhysics.ExplosionInfo> explosions)
	{
		if (explosions.Count == 0 || !MySession.Static.Settings.EnableVoxelDestruction)
		{
			return;
		}
		BoundingSphereD sphere = new BoundingSphereD(explosions[0].Position, explosions[0].Radius);
		for (int i = 0; i < explosions.Count; i++)
		{
			sphere.Include(new BoundingSphereD(explosions[i].Position, explosions[i].Radius));
		}
		using (MyUtils.ReuseCollection(ref m_rootVoxelsToCutTmp))
		{
			using (MyUtils.ReuseCollection(ref m_overlappingVoxelsTmp))
			{
				MySession.Static.VoxelMaps.GetAllOverlappingWithSphere(ref sphere, m_overlappingVoxelsTmp);
				foreach (MyVoxelBase item in m_overlappingVoxelsTmp)
				{
					m_rootVoxelsToCutTmp.Add(item.RootVoxel);
				}
				int skipCount = 0;
				Parallel.For(0, explosions.Count, (int num) =>
				{
					MyGridPhysics.ExplosionInfo explosionInfo2 = explosions[num];
					BoundingSphereD sphere2 = new BoundingSphereD(explosionInfo2.Position, explosionInfo2.Radius);
					for (int j = 0; j < explosions.Count; j++)
					{
						if (j != num && new BoundingSphereD(explosions[j].Position, explosions[j].Radius).Contains(sphere2) == ContainmentType.Contains)
						{
							skipCount++;
							return;
						}
					}
					foreach (MyVoxelBase item2 in m_rootVoxelsToCutTmp)
					{
						if (MyVoxelGenerator.CutOutSphereFast(item2, ref explosionInfo2.Position, explosionInfo2.Radius, out var cacheMin, out var cacheMax, notifyChanged: false))
						{
							MyMultiplayer.RaiseEvent(item2, (MyVoxelBase x) => x.PerformCutOutSphereFast, explosionInfo2.Position, explosionInfo2.Radius, arg4: true);
							m_notificationQueue.Enqueue(MyTuple.Create(num, item2, cacheMin, cacheMax));
						}
					}
				}, 1, WorkPriority, Parallel.DefaultOptions.WithDebugInfo(MyProfiler.TaskType.Voxels, "CutOutVoxel"), blocking: true);
			}
		}
		bool flag = false;
		BoundingBoxD boundaries = BoundingBoxD.CreateInvalid();
		foreach (MyTuple<int, MyVoxelBase, Vector3I, Vector3I> item3 in m_notificationQueue)
		{
			flag = true;
			MyGridPhysics.ExplosionInfo explosionInfo = explosions[item3.Item1];
			boundaries.Include(new BoundingSphereD(explosionInfo.Position, explosionInfo.Radius));
			Vector3I voxelRangeMin = item3.Item3;
			Vector3I voxelRangeMax = item3.Item4;
			item3.Item2.RootVoxel.Storage.NotifyRangeChanged(ref voxelRangeMin, ref voxelRangeMax, MyStorageDataTypeFlags.Content);
		}
		if (flag)
		{
			MyShapeBox myShapeBox = new MyShapeBox();
			myShapeBox.Boundaries = boundaries;
			MyTuple<int, MyVoxelBase, Vector3I, Vector3I> result;
			while (m_notificationQueue.TryDequeue(out result))
			{
				BoundingBoxD cutOutBox = myShapeBox.GetWorldBoundaries();
				MyVoxelGenerator.NotifyVoxelChanged(MyVoxelBase.OperationType.Cut, result.Item2, ref cutOutBox);
			}
		}
	}

	public void ResetBlockSkeleton(MySlimBlock block, bool updateSync = false)
	{
		MultiplyBlockSkeleton(block, 0f, updateSync);
	}

	public void MultiplyBlockSkeleton(MySlimBlock block, float factor, bool updateSync = false)
	{
		if (Skeleton == null)
		{
			MyLog.Default.WriteLine("Skeleton null in MultiplyBlockSkeleton!" + this);
		}
		if (Physics == null)
		{
			MyLog.Default.WriteLine("Physics null in MultiplyBlockSkeleton!" + this);
		}
		if (block == null || Skeleton == null || Physics == null)
		{
			return;
		}
		Vector3I vector3I = block.Min * 2;
		Vector3I vector3I2 = block.Max * 2 + 2;
		bool flag = false;
		Vector3I pos = default;
		pos.Z = vector3I.Z;
		while (pos.Z <= vector3I2.Z)
		{
			pos.Y = vector3I.Y;
			while (pos.Y <= vector3I2.Y)
			{
				pos.X = vector3I.X;
				while (pos.X <= vector3I2.X)
				{
					flag |= Skeleton.MultiplyBone(ref pos, factor, ref block.Min, this);
					pos.X++;
				}
				pos.Y++;
			}
			pos.Z++;
		}
		if (!flag)
		{
			return;
		}
		if (Sync.IsServer & updateSync)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnBonesMultiplied, block.Position, factor);
		}
		vector3I = block.Min - Vector3I.One;
		vector3I2 = block.Max + Vector3I.One;
		pos.Z = vector3I.Z;
		while (pos.Z <= vector3I2.Z)
		{
			pos.Y = vector3I.Y;
			while (pos.Y <= vector3I2.Y)
			{
				pos.X = vector3I.X;
				while (pos.X <= vector3I2.X)
				{
					m_dirtyRegion.AddCube(pos);
					pos.X++;
				}
				pos.Y++;
			}
			pos.Z++;
		}
		Physics.AddDirtyArea(vector3I, vector3I2);
		ScheduleDirtyRegion();
		MarkForDraw();
	}

	public void AddDirtyBone(Vector3I gridPosition, Vector3I boneOffset)
	{
		Skeleton.Wrap(ref gridPosition, ref boneOffset);
		Vector3I value = boneOffset - new Vector3I(1, 1, 1);
		Vector3I start = Vector3I.Min(value, new Vector3I(0, 0, 0));
		Vector3I end = Vector3I.Max(value, new Vector3I(0, 0, 0));
		Vector3I next = start;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref start, ref end);
		while (vector3I_RangeIterator.IsValid())
		{
			m_dirtyRegion.AddCube(gridPosition + next);
			vector3I_RangeIterator.GetNext(out next);
		}
		ScheduleDirtyRegion();
		MarkForDraw();
	}

	public MySlimBlock GetCubeBlock(Vector3I pos)
	{
		if (m_cubes.TryGetValue(pos, out var value))
		{
			return value.CubeBlock;
		}
		return null;
	}

	public T GetFirstBlockOfType<T>() where T : MyCubeBlock
	{
		foreach (MySlimBlock cubeBlock in m_cubeBlocks)
		{
			if (cubeBlock.FatBlock != null && cubeBlock.FatBlock is T)
			{
				return cubeBlock.FatBlock as T;
			}
		}
		return null;
	}

	public void FixTargetCubeLite(out Vector3I cube, Vector3D fractionalGridPosition)
	{
		cube = Vector3I.Round(fractionalGridPosition - 0.5);
	}

	public void FixTargetCube(out Vector3I cube, Vector3 fractionalGridPosition)
	{
		cube = Vector3I.Round(fractionalGridPosition);
		fractionalGridPosition += new Vector3(0.5f);
		if (m_cubes.ContainsKey(cube))
		{
			return;
		}
		Vector3 vector = fractionalGridPosition - cube;
		Vector3 vector2 = new Vector3(1f) - vector;
		m_neighborDistances[1] = vector.X;
		m_neighborDistances[0] = vector2.X;
		m_neighborDistances[3] = vector.Y;
		m_neighborDistances[2] = vector2.Y;
		m_neighborDistances[5] = vector.Z;
		m_neighborDistances[4] = vector2.Z;
		Vector3 vector3 = vector * vector;
		Vector3 vector4 = vector2 * vector2;
		m_neighborDistances[9] = (float)Math.Sqrt(vector3.X + vector3.Y);
		m_neighborDistances[8] = (float)Math.Sqrt(vector3.X + vector4.Y);
		m_neighborDistances[7] = (float)Math.Sqrt(vector4.X + vector3.Y);
		m_neighborDistances[6] = (float)Math.Sqrt(vector4.X + vector4.Y);
		m_neighborDistances[17] = (float)Math.Sqrt(vector3.X + vector3.Z);
		m_neighborDistances[16] = (float)Math.Sqrt(vector3.X + vector4.Z);
		m_neighborDistances[15] = (float)Math.Sqrt(vector4.X + vector3.Z);
		m_neighborDistances[14] = (float)Math.Sqrt(vector4.X + vector4.Z);
		m_neighborDistances[13] = (float)Math.Sqrt(vector3.Y + vector3.Z);
		m_neighborDistances[12] = (float)Math.Sqrt(vector3.Y + vector4.Z);
		m_neighborDistances[11] = (float)Math.Sqrt(vector4.Y + vector3.Z);
		m_neighborDistances[10] = (float)Math.Sqrt(vector4.Y + vector4.Z);
		Vector3 vector5 = vector3 * vector;
		Vector3 vector6 = vector4 * vector2;
		m_neighborDistances[25] = (float)Math.Pow(vector5.X + vector5.Y + vector5.Z, 1.0 / 3.0);
		m_neighborDistances[24] = (float)Math.Pow(vector5.X + vector5.Y + vector6.Z, 1.0 / 3.0);
		m_neighborDistances[23] = (float)Math.Pow(vector5.X + vector6.Y + vector5.Z, 1.0 / 3.0);
		m_neighborDistances[22] = (float)Math.Pow(vector5.X + vector6.Y + vector6.Z, 1.0 / 3.0);
		m_neighborDistances[21] = (float)Math.Pow(vector6.X + vector5.Y + vector5.Z, 1.0 / 3.0);
		m_neighborDistances[20] = (float)Math.Pow(vector6.X + vector5.Y + vector6.Z, 1.0 / 3.0);
		m_neighborDistances[19] = (float)Math.Pow(vector6.X + vector6.Y + vector5.Z, 1.0 / 3.0);
		m_neighborDistances[18] = (float)Math.Pow(vector6.X + vector6.Y + vector6.Z, 1.0 / 3.0);
		for (int i = 0; i < 25; i++)
		{
			for (int j = 0; j < 25 - i; j++)
			{
				float num = m_neighborDistances[(int)m_neighborOffsetIndices[j]];
				float num2 = m_neighborDistances[(int)m_neighborOffsetIndices[j + 1]];
				if (num > num2)
				{
					NeighborOffsetIndex value = m_neighborOffsetIndices[j];
					m_neighborOffsetIndices[j] = m_neighborOffsetIndices[j + 1];
					m_neighborOffsetIndices[j + 1] = value;
				}
			}
		}
		Vector3I vector3I = default;
		for (int k = 0; k < m_neighborOffsets.Count; k++)
		{
			vector3I = m_neighborOffsets[(int)m_neighborOffsetIndices[k]];
			if (m_cubes.ContainsKey(cube + vector3I))
			{
				cube += vector3I;
				break;
			}
		}
	}

	public HashSet<MySlimBlock> GetBlocks()
	{
		return m_cubeBlocks;
	}

	public ListReader<MyCubeBlock> GetFatBlocks()
	{
		return m_fatBlocks.ListUnsafe;
	}

	public MyFatBlockReader<T> GetFatBlocks<T>() where T : MyCubeBlock
	{
		return new MyFatBlockReader<T>(this);
	}

	public bool HasStandAloneBlocks()
	{
		return m_standAloneBlockCount > 0;
	}

	public static bool HasStandAloneBlocks(List<MySlimBlock> blocks, int offset, int count)
	{
		if (offset < 0)
		{
			MySandboxGame.Log.WriteLine($"Negative offset in HasStandAloneBlocks - {offset}");
			return false;
		}
		for (int i = offset; i < offset + count && i < blocks.Count; i++)
		{
			MySlimBlock mySlimBlock = blocks[i];
			if (mySlimBlock != null && mySlimBlock.BlockDefinition.IsStandAlone)
			{
				return true;
			}
		}
		return false;
	}

	private void CheckShouldCloseGrid()
	{
		if (!HasStandAloneBlocks() && !IsPreview && Sync.IsServer)
		{
			SetFadeOut(state: false);
			Close();
		}
	}

	public bool CanHavePhysics()
	{
		if (m_canHavePhysics)
		{
			if (MyPerGameSettings.Game == GameEnum.SE_GAME)
			{
				foreach (MySlimBlock cubeBlock in m_cubeBlocks)
				{
					if (cubeBlock.BlockDefinition.HasPhysics)
					{
						return true;
					}
				}
				m_canHavePhysics = false;
			}
			else
			{
				m_canHavePhysics = m_cubeBlocks.Count > 0;
			}
		}
		return m_canHavePhysics;
	}

	public static bool CanHavePhysics(List<MySlimBlock> blocks, int offset, int count)
	{
		if (offset < 0)
		{
			MySandboxGame.Log.WriteLine($"Negative offset in CanHavePhysics - {offset}");
			return false;
		}
		for (int i = offset; i < offset + count && i < blocks.Count; i++)
		{
			MySlimBlock mySlimBlock = blocks[i];
			if (mySlimBlock != null && mySlimBlock.BlockDefinition.HasPhysics)
			{
				return true;
			}
		}
		return false;
	}

	private void RebuildGrid(bool staticPhysics = false)
	{
		if (!HasStandAloneBlocks() || !CanHavePhysics())
		{
			return;
		}
		RecalcBounds();
		RemoveRedundantParts();
		if (Physics != null)
		{
			Physics.Close();
			Physics = null;
		}
		if (CreatePhysics)
		{
			Physics = new MyGridPhysics(this, null, staticPhysics);
			RaisePhysicsChanged();
			if (!Sync.IsServer && !IsClientPredicted)
			{
				Physics.RigidBody.UpdateMotionType(HkMotionType.Fixed);
			}
		}
	}

	public new void RaisePhysicsChanged()
	{
		if (MyParallelEntityUpdateOrchestrator.ParallelUpdateInProgress)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, base.RaisePhysicsChanged, 0);
		}
		else
		{
			base.RaisePhysicsChanged();
		}
	}

	[Event(null, 5540)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void OnConvertToDynamic()
	{
		IsStatic = false;
		IsUnsupportedStation = false;
		if (MyCubeGridGroups.Static != null)
		{
			MyCubeGridGroups.Static.UpdateDynamicState(this);
		}
		if (MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_GRID && !ForceDisablePrediction)
		{
			CheckPredictionFlagScheduling();
		}
		SetInventoryMassDirty();
		Physics.ConvertToDynamic(GridSizeEnum == MyCubeSize.Large, IsClientPredicted);
		RaisePhysicsChanged();
		Physics.RigidBody.AddGravity();
		RecalculateGravity();
		MyFixedGrids.UnmarkGridRoot(this);
	}

	[Event(null, 5571)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void ConvertToStatic()
	{
		if (!IsStatic && Physics != null && !((double)Physics.AngularVelocity.LengthSquared() > 0.0001) && !((double)Physics.LinearVelocity.LengthSquared() > 0.0001))
		{
			if (MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_GRID && !ForceDisablePrediction)
			{
				CheckPredictionFlagScheduling();
			}
			IsStatic = true;
			IsUnsupportedStation = true;
			Physics.ConvertToStatic();
			RaisePhysicsChanged();
			MyFixedGrids.MarkGridRoot(this);
		}
	}

	private void CheckConvertToDynamic()
	{
		if (TestDynamic != MyTestDynamicReason.NoReason)
		{
			TryConvertToDynamic(TestDynamic);
			TestDynamic = MyTestDynamicReason.NoReason;
		}
	}

	public void DoDamage(float damage, MyHitInfo hitInfo, Vector3? localPos = null, long attackerId = 0L)
	{
		if (Sync.IsServer && MySessionComponentSafeZones.IsActionAllowed(this, MySafeZoneAction.Damage, 0L, 0uL))
		{
			Vector3I cube;
			if (localPos.HasValue)
			{
				FixTargetCube(out cube, localPos.Value * GridSizeR);
			}
			else
			{
				FixTargetCube(out cube, Vector3D.Transform(hitInfo.Position, PositionComp.WorldMatrixInvScaled) * GridSizeR);
			}
			MySlimBlock cubeBlock = GetCubeBlock(cube);
			if (cubeBlock != null)
			{
				ApplyDestructionDeformation(cubeBlock, damage, hitInfo, attackerId);
			}
		}
	}

	public void ApplyDestructionDeformation(MySlimBlock block, float damage = 1f, MyHitInfo? hitInfo = null, long attackerId = 0L)
	{
		EnqueueDestructionDeformationBlock(block.Position);
		ApplyDestructionDeformationInternal(block, sync: true, damage, attackerId);
	}

	private void ApplyDeformationPostponed()
	{
		if (m_deformationPostponed.Count <= 0)
		{
			return;
		}
		List<DeformationPostponedItem> cloned = m_deformationPostponed;
		Parallel.Start(() =>
		{
			foreach (DeformationPostponedItem item in cloned)
			{
				ApplyDestructionDeformationInternal(item);
			}
			cloned.Clear();
			m_postponedListsPool.Return(cloned);
		});
		m_deformationPostponed = m_postponedListsPool.Get();
		m_deformationPostponed.Clear();
	}

	private void ApplyDestructionDeformationInternal(DeformationPostponedItem item)
	{
		if (!MySession.Static.HighSimulationQuality || Closed)
		{
			return;
		}
		if (m_deformationRng == null)
		{
			m_deformationRng = new MyRandom();
		}
		Vector3I minCube = Vector3I.MaxValue;
		Vector3I maxCube = Vector3I.MinValue;
		bool flag = false;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				flag |= MoveCornerBones(item.Min, new Vector3I(i, 0, j), ref minCube, ref maxCube);
				flag |= MoveCornerBones(item.Min, new Vector3I(i, j, 0), ref minCube, ref maxCube);
				flag |= MoveCornerBones(item.Min, new Vector3I(0, i, j), ref minCube, ref maxCube);
			}
		}
		if (flag)
		{
			m_dirtyRegion.AddCubeRegion(minCube, maxCube);
			ScheduleDirtyRegion();
		}
		m_deformationRng.SetSeed(item.Position.GetHashCode());
		float angleDeviation = (float)Math.PI / 8f;
		float gridSizeQuarter = GridSizeQuarter;
		Vector3I min = item.Min;
		for (int k = 0; k < 3; k++)
		{
			Vector3I dirtyMin = Vector3I.MaxValue;
			Vector3I dirtyMax = Vector3I.MinValue;
			flag = false;
			flag |= ApplyTable(min, MyCubeGridDeformationTables.ThinUpper[k], ref dirtyMin, ref dirtyMax, m_deformationRng, gridSizeQuarter, angleDeviation);
			if (flag | ApplyTable(min, MyCubeGridDeformationTables.ThinLower[k], ref dirtyMin, ref dirtyMax, m_deformationRng, gridSizeQuarter, angleDeviation))
			{
				dirtyMin -= Vector3I.One;
				dirtyMax += Vector3I.One;
				minCube = min;
				maxCube = min;
				Skeleton.Wrap(ref minCube, ref dirtyMin);
				Skeleton.Wrap(ref maxCube, ref dirtyMax);
				m_dirtyRegion.AddCubeRegion(minCube, maxCube);
				ScheduleDirtyRegion();
			}
		}
		MySandboxGame.Static.Invoke(() =>
		{
			MarkForDraw();
		}, "ApplyDestructionDeformationInternal::MarkForDraw");
	}

	private float ApplyDestructionDeformationInternal(MySlimBlock block, bool sync, float damage = 1f, long attackerId = 0L, bool postponed = false, bool checkSZ = true)
	{
		if (!BlocksDestructionEnabled)
		{
			return 0f;
		}
		Vector3I vector3I = block.Min - Vector3I.One;
		Vector3I vector3I2 = block.Max + Vector3I.One;
		float gridSize = GridSize;
		BoundingBoxD aabb = new BoundingBoxD(vector3I * gridSize - gridSize / 2f, vector3I2 * gridSize + gridSize / 2f).TransformFast(WorldMatrix);
		if (!MySessionComponentSafeZones.IsActionAllowed(aabb, MySafeZoneAction.Damage, 0L, 0uL))
		{
			return 0f;
		}
		if (block.UseDamageSystem)
		{
			MyDamageInformation info = new MyDamageInformation(isDeformation: true, 1f, MyDamageType.Deformation, attackerId);
			MyDamageSystem.Static.RaiseBeforeDamageApplied(block, ref info);
			if (info.Amount == 0f)
			{
				return 0f;
			}
		}
		DeformationPostponedItem item = new DeformationPostponedItem
		{
			Position = block.Position,
			Min = block.Min,
			Max = block.Max
		};
		m_totalBoneDisplacement = 0f;
		if (postponed)
		{
			m_deformationPostponed.Add(item);
			Schedule(UpdateQueue.OnceAfterSimulation, ApplyDeformationPostponed, 1, parallel: true);
		}
		else
		{
			ApplyDestructionDeformationInternal(item);
		}
		if (sync)
		{
			float amount = m_totalBoneDisplacement * GridSize * 10f * damage;
			MyDamageInformation info2 = new MyDamageInformation(isDeformation: false, amount, MyDamageType.Deformation, attackerId);
			if (block.UseDamageSystem)
			{
				MyDamageSystem.Static.RaiseBeforeDamageApplied(block, ref info2);
			}
			if (info2.Amount > 0f)
			{
				((IMyDestroyableObject)block).DoDamage(info2.Amount, MyDamageType.Deformation, true, (MyHitInfo?)null, attackerId, 0L, true, (MyStringHash?)null);
			}
		}
		return m_totalBoneDisplacement;
	}

	public void RemoveDestroyedBlock(MySlimBlock block, long attackerId = 0L)
	{
		if (!Sync.IsServer)
		{
			block.OnDestroyVisual();
		}
		else if (Physics != null)
		{
			EnqueueDestroyedBlock(block.Position);
			RemoveDestroyedBlockInternal(block);
			Physics.AddDirtyBlock(block);
		}
	}

	private void RemoveDestroyedBlockInternal(MySlimBlock block)
	{
		if (GetCubeBlock(block.Position) == block)
		{
			ApplyDestructionDeformationInternal(block, sync: false, 1f, 0L, postponed: true);
			((IMyDestroyableObject)block).OnDestroy();
			RemoveBlockInternal(block, close: true);
		}
	}

	private bool ApplyTable(Vector3I cubePos, MyCubeGridDeformationTables.DeformationTable table, ref Vector3I dirtyMin, ref Vector3I dirtyMax, MyRandom random, float maxLinearDeviation, float angleDeviation)
	{
		if (!m_cubes.ContainsKey(cubePos + table.Normal))
		{
			float maxValue = GridSize / 10f;
			using (MyUtils.ReuseCollection(ref m_tmpCubeSet))
			{
				GetExistingCubes(cubePos, table.CubeOffsets, m_tmpCubeSet);
				int num = 0;
				if (m_tmpCubeSet.Count > 0)
				{
					foreach (KeyValuePair<Vector3I, Matrix> item in table.OffsetTable)
					{
						Vector3I vector3I = item.Key >> 1;
						Vector3I vector3I2 = item.Key - Vector3I.One >> 1;
						if (m_tmpCubeSet.ContainsKey(vector3I) || (vector3I != vector3I2 && m_tmpCubeSet.ContainsKey(vector3I2)))
						{
							Vector3I boneOffset = item.Key;
							Vector3 clamp = new Vector3(GridSizeQuarter - random.NextFloat(0f, maxValue));
							Matrix matrix = item.Value;
							Vector3 moveDirection = random.NextDeviatingVector(ref matrix, angleDeviation) * random.NextFloat(1f, maxLinearDeviation);
							float displacementLength = moveDirection.Max();
							MoveBone(ref cubePos, ref boneOffset, ref moveDirection, ref displacementLength, ref clamp);
							num++;
						}
					}
				}
				m_tmpCubeSet.Clear();
			}
			dirtyMin = Vector3I.Min(dirtyMin, table.MinOffset);
			dirtyMax = Vector3I.Max(dirtyMax, table.MaxOffset);
			return true;
		}
		return false;
	}

	private void BlocksRemoved(List<Vector3I> blocksToRemove)
	{
		foreach (Vector3I item in blocksToRemove)
		{
			MySlimBlock cubeBlock = GetCubeBlock(item);
			if (cubeBlock != null)
			{
				RemoveBlockInternal(cubeBlock, close: true);
				Physics.AddDirtyBlock(cubeBlock);
			}
		}
	}

	private void BlocksWithIdRemoved(List<BlockPositionId> blocksToRemove)
	{
		foreach (BlockPositionId item in blocksToRemove)
		{
			if (item.CompoundId > 65535)
			{
				MySlimBlock cubeBlock = GetCubeBlock(item.Position);
				if (cubeBlock != null)
				{
					RemoveBlockInternal(cubeBlock, close: true);
					Physics.AddDirtyBlock(cubeBlock);
				}
			}
			else
			{
				Vector3I maxValue = Vector3I.MaxValue;
				Vector3I minValue = Vector3I.MinValue;
				if (maxValue != Vector3I.MaxValue)
				{
					Physics.AddDirtyArea(maxValue, minValue);
				}
			}
		}
	}

	private void BlocksDestroyed(List<Vector3I> blockToDestroy)
	{
		m_largeDestroyInProgress = blockToDestroy.Count > BLOCK_LIMIT_FOR_LARGE_DESTRUCTION;
		foreach (Vector3I item in blockToDestroy)
		{
			MySlimBlock cubeBlock = GetCubeBlock(item);
			if (cubeBlock != null)
			{
				RemoveDestroyedBlockInternal(cubeBlock);
				Physics.AddDirtyBlock(cubeBlock);
			}
		}
		m_largeDestroyInProgress = false;
	}

	private void BlocksDeformed(List<Vector3I> blockToDestroy)
	{
		foreach (Vector3I item in blockToDestroy)
		{
			MySlimBlock cubeBlock = GetCubeBlock(item);
			if (cubeBlock != null)
			{
				ApplyDestructionDeformationInternal(cubeBlock, sync: false, 1f, 0L);
				Physics.AddDirtyBlock(cubeBlock);
			}
		}
	}

	[Event(null, 5936)]
	[Reliable]
	[Broadcast]
	private void BlockIntegrityChanged(Vector3I pos, float buildIntegrity, float integrity, MyIntegrityChangeEnum integrityChangeType, long grinderOwner)
	{
		GetCubeBlock(pos)?.SetIntegrity(buildIntegrity, integrity, integrityChangeType, grinderOwner);
	}

	[Event(null, 5946)]
	[Reliable]
	[Broadcast]
	private void BlockStockpileChanged(Vector3I pos, List<MyStockpileItem> items)
	{
		GetCubeBlock(pos)?.ChangeStockpile(items);
	}

	private void RemoveBlockByCubeBuilder(MySlimBlock block)
	{
		RemoveBlockInternal(block, close: true);
		if (block.FatBlock != null)
		{
			block.FatBlock.OnRemovedByCubeBuilder();
		}
	}

	private void RemoveBlockInternal(MySlimBlock block, bool close, bool markDirtyDisconnects = true)
	{
		if (!m_cubeBlocks.Contains(block))
		{
			return;
		}
		if (block.BlockDefinition.IsStandAlone && --m_standAloneBlockCount == 0)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, CheckShouldCloseGrid);
		}
		RenderData.RemoveDecals(block.Position, immediately: true);
		if (block.FatBlock is MyTerminalBlock item)
		{
			for (int i = 0; i < BlockGroups.Count; i++)
			{
				MyBlockGroup myBlockGroup = BlockGroups[i];
				if (myBlockGroup.Blocks.Contains(item))
				{
					myBlockGroup.Blocks.Remove(item);
				}
				if (myBlockGroup.Blocks.Count <= 0)
				{
					RemoveGroup(myBlockGroup);
					i--;
				}
			}
		}
		RemoveBlockParts(block);
		Parallel.Start(() =>
		{
			RemoveBlockEdges(block);
		});
		if (block.FatBlock != null)
		{
			if (block.FatBlock.InventoryCount > 0)
			{
				UnregisterInventory(block.FatBlock);
			}
			if (BlocksCounters.ContainsKey(block.BlockDefinition.Id.TypeId))
			{
				BlocksCounters[block.BlockDefinition.Id.TypeId]--;
			}
			block.FatBlock.IsBeingRemoved = true;
			GridSystems.UnregisterFromSystems(block.FatBlock);
			if (close)
			{
				block.FatBlock.Close();
			}
			else
			{
				Hierarchy.RemoveChild(block.FatBlock);
			}
			if (block.FatBlock.Render.NeedsDrawFromParent)
			{
				m_blocksForDraw.Remove(block.FatBlock);
				block.FatBlock.Render.SetVisibilityUpdates(state: false);
			}
		}
		block.RemoveNeighbours();
		block.RemoveAuthorship();
		m_PCU -= (block.ComponentStack.IsFunctional ? block.BlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST);
		m_cubeBlocks.Remove(block);
		if (block.FatBlock != null)
		{
			if (block.FatBlock is MyReactor)
			{
				NumberOfReactors--;
			}
			m_fatBlocks.Remove(block.FatBlock);
			block.FatBlock.IsBeingRemoved = false;
		}
		if (m_colorStatistics.ContainsKey(block.ColorMaskHSV))
		{
			m_colorStatistics[block.ColorMaskHSV]--;
			if (m_colorStatistics[block.ColorMaskHSV] <= 0)
			{
				m_colorStatistics.Remove(block.ColorMaskHSV);
			}
		}
		if (markDirtyDisconnects && m_disconnectsDirty == MyTestDisconnectsReason.NoReason)
		{
			m_disconnectsDirty = MyTestDisconnectsReason.BlockRemoved;
			Schedule(UpdateQueue.OnceAfterSimulation, DetectDisconnects, 18, parallel: true);
		}
		Vector3I pos = block.Min;
		bool flag = !Skeleton.HasUnusedBones;
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref block.Min, ref block.Max);
		while (vector3I_RangeIterator.IsValid())
		{
			Skeleton.MarkCubeRemoved(ref pos);
			vector3I_RangeIterator.GetNext(out pos);
		}
		if (flag)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, RemoveUnsusedBones, 19, parallel: true);
		}
		if (block.FatBlock != null && block.FatBlock.IDModule != null)
		{
			ChangeOwner(block.FatBlock, block.FatBlock.IDModule.Owner, 0L);
		}
		if (block.FatBlock is MyMechanicalConnectionBlockBase item2)
		{
			BlocksWaitingOnAttachUpdate.Remove(item2);
		}
		NotifyBlockRemoved(block);
		if (close)
		{
			NotifyBlockClosed(block);
		}
		m_boundsDirty = true;
		MarkForDraw();
	}

	public void RemoveBlock(MySlimBlock block, bool updatePhysics = false)
	{
		if (Sync.IsServer && m_cubeBlocks.Contains(block))
		{
			EnqueueRemovedBlock(block.Min);
			RemoveBlockInternal(block, close: true);
			if (updatePhysics)
			{
				Physics.AddDirtyBlock(block);
			}
		}
	}

	public void RemoveBlockWithId(MySlimBlock block, bool updatePhysics = false)
	{
		if (GetCubeBlock(block.Min) != null)
		{
			RemoveBlockWithId(block.Min, updatePhysics);
		}
	}

	public void RemoveBlockWithId(Vector3I position, bool updatePhysics = false)
	{
		if (!Sync.IsServer)
		{
			return;
		}
		MySlimBlock cubeBlock = GetCubeBlock(position);
		if (cubeBlock != null)
		{
			EnqueueRemovedBlockWithId(cubeBlock.Min);
			RemoveBlockInternal(cubeBlock, close: true);
			if (updatePhysics)
			{
				Physics.AddDirtyBlock(cubeBlock);
			}
		}
	}

	public void UpdateBlockNeighbours(MySlimBlock block)
	{
		if (m_cubeBlocks.Contains(block))
		{
			block.RemoveNeighbours();
			block.AddNeighbours();
			if (m_disconnectsDirty == MyTestDisconnectsReason.NoReason)
			{
				m_disconnectsDirty = MyTestDisconnectsReason.SplitBlock;
				Schedule(UpdateQueue.OnceAfterSimulation, DetectDisconnects, 18, parallel: true);
			}
		}
	}

	public Vector3 GetClosestCorner(Vector3I gridPos, Vector3 position)
	{
		return gridPos * GridSize - Vector3.SignNonZero(gridPos * GridSize - position) * GridSizeHalf;
	}

	public void DetectDisconnectsAfterFrame()
	{
		if (m_disconnectsDirty == MyTestDisconnectsReason.NoReason)
		{
			m_disconnectsDirty = MyTestDisconnectsReason.BlockRemoved;
			Schedule(UpdateQueue.OnceAfterSimulation, DetectDisconnects, 18, parallel: true);
		}
	}

	private void DetectDisconnects()
	{
		if (MyFakes.DETECT_DISCONNECTS && m_cubes.Count != 0 && Sync.IsServer)
		{
			m_disconnectHelper.Disconnect(this, m_disconnectsDirty);
			m_disconnectsDirty = MyTestDisconnectsReason.NoReason;
		}
	}

	public bool CubeExists(Vector3I pos)
	{
		return m_cubes.ContainsKey(pos);
	}

	public void UpdateDirty(Action callback = null, bool immediate = false)
	{
		if (!m_updatingDirty && m_resolvingSplits == 0)
		{
			m_updatingDirty = true;
			MyDirtyRegion dirtyRegion = m_dirtyRegion;
			m_dirtyRegion = m_dirtyRegionParallel;
			m_dirtyRegionParallel = dirtyRegion;
			if (immediate)
			{
				UpdateDirtyInternal();
				callback?.Invoke();
				OnUpdateDirtyCompleted();
			}
			else
			{
				Parallel.Start(m_UpdateDirtyInternal, callback = (Action)Delegate.Combine(callback, m_OnUpdateDirtyCompleted));
			}
		}
	}

	private void ClearDirty()
	{
		if (!m_updatingDirty && m_resolvingSplits == 0)
		{
			MyDirtyRegion dirtyRegion = m_dirtyRegion;
			m_dirtyRegion = m_dirtyRegionParallel;
			m_dirtyRegionParallel = dirtyRegion;
			m_dirtyRegionParallel.Cubes.Clear();
			MyCube result;
			while (m_dirtyRegionParallel.PartsToRemove.TryDequeue(out result))
			{
			}
		}
	}

	private void OnUpdateDirtyCompleted()
	{
		if (InScene)
		{
			UpdateInstanceData();
		}
		m_dirtyRegionParallel.Clear();
		m_updatingDirty = false;
		m_dirtyRegionScheduled = false;
		if (!m_dirtyRegion.IsDirty)
		{
			DeSchedule(UpdateQueue.AfterSimulation, UpdateDirtyRegion);
		}
		MarkForDraw();
		ReleaseMerginGrids();
	}

	public void UpdateDirtyInternal()
	{
		using (Pin())
		{
			if (MarkedForClose)
			{
				return;
			}
			m_dirtyRegionParallel.Cubes.ApplyChanges();
			foreach (Vector3I cube in m_dirtyRegionParallel.Cubes)
			{
				UpdateParts(cube);
			}
			MyCube result;
			while (m_dirtyRegionParallel.PartsToRemove.TryDequeue(out result))
			{
				UpdateParts(result.CubeBlock.Position);
				MyCubePart[] parts = result.Parts;
				foreach (MyCubePart part in parts)
				{
					RenderData.RemoveCubePart(part);
				}
			}
			foreach (Vector3I cube2 in m_dirtyRegionParallel.Cubes)
			{
				MySlimBlock cubeBlock = GetCubeBlock(cube2);
				if (cubeBlock != null && cubeBlock.ShowParts && MyFakes.ENABLE_EDGES)
				{
					if (cubeBlock.Dithering >= 0f)
					{
						AddBlockEdges(cubeBlock);
					}
					else
					{
						RemoveBlockEdges(cubeBlock);
					}
					cubeBlock.UpdateMaxDeformation();
				}
				if (cubeBlock != null && cubeBlock.FatBlock != null && cubeBlock.FatBlock.Render != null && cubeBlock.FatBlock.Render.NeedsDrawFromParent)
				{
					m_blocksForDraw.Add(cubeBlock.FatBlock);
					cubeBlock.FatBlock.Render.SetVisibilityUpdates(state: true);
				}
			}
		}
	}

	public bool IsDirty()
	{
		return m_dirtyRegion.IsDirty;
	}

	private void CheckEarlyDeactivation()
	{
		if (Physics == null)
		{
			return;
		}
		bool flag = false;
		if (IsMarkedForEarlyDeactivation)
		{
			if (!Physics.IsStatic)
			{
				flag = true;
				Physics.ConvertToStatic();
			}
		}
		else if (!IsStatic && Physics.IsStatic)
		{
			flag = true;
			Physics.ConvertToDynamic(GridSizeEnum == MyCubeSize.Large, isPredicted: false);
		}
		if (flag)
		{
			RaisePhysicsChanged();
		}
	}

	public void UpdateInstanceData()
	{
		if (HasCubeGridRender)
		{
			CubeGridRender.RebuildDirtyCells();
		}
	}

	public bool TryGetCube(Vector3I position, out MyCube cube)
	{
		return m_cubes.TryGetValue(position, out cube);
	}

	private bool AddCube(MySlimBlock block, ref Vector3I pos, Matrix rotation, MyCubeBlockDefinition cubeBlockDefinition)
	{
		MyCube myCube = new MyCube
		{
			Parts = GetCubeParts(block.SkinSubtypeId, cubeBlockDefinition, pos, rotation, GridSize, GridScale),
			CubeBlock = block
		};
		MyCube orAdd = m_cubes.GetOrAdd(pos, myCube);
		if (myCube != orAdd)
		{
			return false;
		}
		m_dirtyRegion.AddCube(pos);
		ScheduleDirtyRegion();
		MarkForDraw();
		return true;
	}

	private MyCube CreateCube(MySlimBlock block, Vector3I pos, Matrix rotation, MyCubeBlockDefinition cubeBlockDefinition)
	{
		return new MyCube
		{
			Parts = GetCubeParts(block.SkinSubtypeId, cubeBlockDefinition, pos, rotation, GridSize, GridScale),
			CubeBlock = block
		};
	}

	public bool ChangeColorAndSkin(MySlimBlock block, Vector3? newHSV = null, MyStringHash? skinSubtypeId = null)
	{
		if (newHSV.HasValue && !newHSV.IsValid())
		{
			MyLog.Default.Warning("ChangeColorAndSkin - invalid newHSV value");
			return false;
		}
		try
		{
			MyStringHash skinSubtypeId2 = block.SkinSubtypeId;
			MyStringHash? myStringHash = skinSubtypeId;
			if (skinSubtypeId2 == myStringHash || !skinSubtypeId.HasValue)
			{
				Vector3 colorMaskHSV = block.ColorMaskHSV;
				Vector3? vector = newHSV;
				if (colorMaskHSV == vector || !newHSV.HasValue)
				{
					return false;
				}
			}
			if (newHSV.HasValue)
			{
				if (m_colorStatistics.TryGetValue(block.ColorMaskHSV, out var value))
				{
					m_colorStatistics[block.ColorMaskHSV] = value - 1;
					if (m_colorStatistics[block.ColorMaskHSV] <= 0)
					{
						m_colorStatistics.Remove(block.ColorMaskHSV);
					}
				}
				block.ColorMaskHSV = newHSV.Value;
			}
			if (skinSubtypeId.HasValue)
			{
				block.SkinSubtypeId = skinSubtypeId.Value;
			}
			block.UpdateVisual(updatePhysics: false);
			if (newHSV.HasValue)
			{
				if (!m_colorStatistics.ContainsKey(block.ColorMaskHSV))
				{
					m_colorStatistics.Add(block.ColorMaskHSV, 0);
				}
				m_colorStatistics[block.ColorMaskHSV]++;
			}
			block.RecolorTextureUpdateFlags |= MySlimBlock.MyRecolorTextureUpdateFlags.Default;
			block.RecolorTextureUpdateFlags |= MySlimBlock.MyRecolorTextureUpdateFlags.Script;
			block.RecolorTextureUpdateFlags |= MySlimBlock.MyRecolorTextureUpdateFlags.TextAndImage;
			return true;
		}
		finally
		{
		}
	}

	private void UpdatePartInstanceData(MyCubePart part, Vector3I cubePos)
	{
		if (!m_cubes.TryGetValue(cubePos, out var value))
		{
			return;
		}
		MySlimBlock cubeBlock = value.CubeBlock;
		if (cubeBlock != null)
		{
			part.InstanceData.SetColorMaskHSV(new Vector4(cubeBlock.ColorMaskHSV, cubeBlock.Dithering));
			part.SkinSubtypeId = value.CubeBlock.SkinSubtypeId;
		}
		if (part.Model.BoneMapping == null)
		{
			return;
		}
		Matrix orientation = part.InstanceData.LocalMatrix.GetOrientation();
		bool enableSkinning = false;
		part.InstanceData.BoneRange = GridSize;
		for (int i = 0; i < Math.Min(part.Model.BoneMapping.Length, 9); i++)
		{
			Vector3I bonePos = Vector3I.Round(Vector3.Transform((part.Model.BoneMapping[i] * 1f - Vector3.One) * 1f, orientation) + Vector3.One);
			Vector3UByte vector3UByte = Vector3UByte.Normalize(Skeleton.GetBone(cubePos, bonePos), GridSize);
			if (!Vector3UByte.IsMiddle(vector3UByte))
			{
				enableSkinning = true;
			}
			part.InstanceData[i] = vector3UByte;
		}
		part.InstanceData.EnableSkinning = enableSkinning;
	}

	private void UpdateParts(Vector3I pos)
	{
		bool flag = m_cubes.TryGetValue(pos, out var value);
		if (flag && !value.CubeBlock.ShowParts)
		{
			RemoveBlockEdges(value.CubeBlock);
		}
		if (flag && value.CubeBlock.ShowParts)
		{
			MyTileDefinition[] cubeTiles = MyCubeGridDefinitions.GetCubeTiles(value.CubeBlock.BlockDefinition);
			value.CubeBlock.Orientation.GetMatrix(out var result);
			if (Skeleton.IsDeformed(pos, 0.004f * GridSize, this, checkBlockDefinition: false))
			{
				RemoveBlockEdges(value.CubeBlock);
			}
			for (int i = 0; i < value.Parts.Length; i++)
			{
				UpdatePartInstanceData(value.Parts[i], pos);
				RenderData.AddCubePart(value.Parts[i]);
				MyTileDefinition myTileDefinition = cubeTiles[i];
				if (myTileDefinition.IsEmpty)
				{
					continue;
				}
				Vector3 vec = Vector3.TransformNormal(myTileDefinition.Normal, result);
				Vector3 vector = Vector3.TransformNormal(myTileDefinition.Up, result);
				if (!Base6Directions.IsBaseDirection(ref vec))
				{
					continue;
				}
				Vector3I key = pos + Vector3I.Round(vec);
				if (!m_cubes.TryGetValue(key, out var value2) || !value2.CubeBlock.ShowParts)
				{
					continue;
				}
				value2.CubeBlock.Orientation.GetMatrix(out var result2);
				MyTileDefinition[] cubeTiles2 = MyCubeGridDefinitions.GetCubeTiles(value2.CubeBlock.BlockDefinition);
				for (int j = 0; j < value2.Parts.Length; j++)
				{
					MyTileDefinition myTileDefinition2 = cubeTiles2[j];
					if (myTileDefinition2.IsEmpty)
					{
						continue;
					}
					Vector3 vector2 = Vector3.TransformNormal(myTileDefinition2.Normal, result2);
					if (!((vec + vector2).LengthSquared() < 0.001f))
					{
						continue;
					}
					if (value2.CubeBlock.Dithering != value.CubeBlock.Dithering)
					{
						RenderData.AddCubePart(value2.Parts[j]);
						continue;
					}
					bool flag2 = false;
					if (myTileDefinition2.FullQuad && !myTileDefinition.IsRounded)
					{
						RenderData.RemoveCubePart(value.Parts[i]);
						flag2 = true;
					}
					if (myTileDefinition.FullQuad && !myTileDefinition2.IsRounded)
					{
						RenderData.RemoveCubePart(value2.Parts[j]);
						flag2 = true;
					}
					if (!flag2 && (myTileDefinition2.Up * myTileDefinition.Up).LengthSquared() > 0.001f && (Vector3.TransformNormal(myTileDefinition2.Up, result2) - vector).LengthSquared() < 0.001f)
					{
						if (!myTileDefinition.IsRounded && myTileDefinition2.IsRounded)
						{
							RenderData.RemoveCubePart(value.Parts[i]);
						}
						if (myTileDefinition.IsRounded && !myTileDefinition2.IsRounded)
						{
							RenderData.RemoveCubePart(value2.Parts[j]);
						}
					}
				}
			}
			return;
		}
		if (flag)
		{
			MyCubePart[] parts = value.Parts;
			foreach (MyCubePart part in parts)
			{
				RenderData.RemoveCubePart(part);
			}
		}
		Vector3[] directions = Base6Directions.Directions;
		foreach (Vector3 vector3 in directions)
		{
			Vector3I key2 = pos + Vector3I.Round(vector3);
			if (!m_cubes.TryGetValue(key2, out var value3) || !value3.CubeBlock.ShowParts)
			{
				continue;
			}
			value3.CubeBlock.Orientation.GetMatrix(out var result3);
			MyTileDefinition[] cubeTiles3 = MyCubeGridDefinitions.GetCubeTiles(value3.CubeBlock.BlockDefinition);
			for (int l = 0; l < value3.Parts.Length; l++)
			{
				Vector3 vector4 = Vector3.Normalize(Vector3.TransformNormal(cubeTiles3[l].Normal, result3));
				if ((vector3 + vector4).LengthSquared() < 0.001f)
				{
					RenderData.AddCubePart(value3.Parts[l]);
				}
			}
		}
	}

	private void RemoveRedundantParts()
	{
		foreach (KeyValuePair<Vector3I, MyCube> cube in m_cubes)
		{
			UpdateParts(cube.Key);
		}
	}

	private void BoundsInclude(MySlimBlock block)
	{
		if (block != null)
		{
			Vector3I vector3I = Vector3I.Min(m_min, block.Min);
			Vector3I vector3I2 = Vector3I.Max(m_max, block.Max);
			bool num = vector3I2 != m_max || vector3I != m_min;
			m_min = vector3I;
			m_max = vector3I2;
			if (num)
			{
				OnMinMaxChanged.InvokeIfNotNull(this, vector3I, vector3I2);
			}
		}
	}

	private void BoundsIncludeUpdateAABB(MySlimBlock block)
	{
		BoundsInclude(block);
		UpdateGridAABB();
	}

	private void RecalcBounds()
	{
		Vector3I vector3I = Vector3I.MaxValue;
		Vector3I vector3I2 = Vector3I.MinValue;
		foreach (KeyValuePair<Vector3I, MyCube> cube in m_cubes)
		{
			vector3I = Vector3I.Min(vector3I, cube.Key);
			vector3I2 = Vector3I.Max(vector3I2, cube.Key);
		}
		if (m_cubes.Count == 0)
		{
			vector3I = -Vector3I.One;
			vector3I2 = Vector3I.One;
		}
		bool num = vector3I != m_min || vector3I2 != m_max;
		m_max = vector3I2;
		m_min = vector3I;
		UpdateGridAABB();
		if (num)
		{
			OnMinMaxChanged.InvokeIfNotNull(this, m_min, m_max);
		}
	}

	private void UpdateGridAABB()
	{
		PositionComp.LocalAABB = new BoundingBox(m_min * GridSize - GridSizeHalfVector, m_max * GridSize + GridSizeHalfVector);
	}

	private void ResetSkeleton()
	{
		Skeleton = new MyGridSkeleton();
	}

	private bool MoveCornerBones(Vector3I cubePos, Vector3I offset, ref Vector3I minCube, ref Vector3I maxCube)
	{
		Vector3I vector3I = Vector3I.Abs(offset);
		Vector3I vector3I2 = Vector3I.Shift(vector3I);
		Vector3I vector3I3 = offset * vector3I2;
		Vector3I vector3I4 = offset * Vector3I.Shift(vector3I2);
		Vector3 clamp = GridSizeQuarterVector;
		bool num = m_cubes.ContainsKey(cubePos + offset) & m_cubes.ContainsKey(cubePos + vector3I3) & m_cubes.ContainsKey(cubePos + vector3I4);
		if (num)
		{
			Vector3I vector3I5 = Vector3I.One - vector3I;
			Vector3I boneOffset = Vector3I.One + offset;
			Vector3I boneOffset2 = boneOffset + vector3I5;
			Vector3I boneOffset3 = boneOffset - vector3I5;
			Vector3 moveDirection = -offset * 0.25f;
			if (m_precalculatedCornerBonesDisplacementDistance <= 0f)
			{
				m_precalculatedCornerBonesDisplacementDistance = moveDirection.Length();
			}
			float precalculatedCornerBonesDisplacementDistance = m_precalculatedCornerBonesDisplacementDistance;
			precalculatedCornerBonesDisplacementDistance *= GridSize;
			moveDirection *= GridSize;
			MoveBone(ref cubePos, ref boneOffset, ref moveDirection, ref precalculatedCornerBonesDisplacementDistance, ref clamp);
			MoveBone(ref cubePos, ref boneOffset2, ref moveDirection, ref precalculatedCornerBonesDisplacementDistance, ref clamp);
			MoveBone(ref cubePos, ref boneOffset3, ref moveDirection, ref precalculatedCornerBonesDisplacementDistance, ref clamp);
			minCube = Vector3I.Min(Vector3I.Min(cubePos, minCube), cubePos + offset - vector3I5);
			maxCube = Vector3I.Max(Vector3I.Max(cubePos, maxCube), cubePos + offset + vector3I5);
		}
		return num;
	}

	private void GetExistingCubes(Vector3I cubePos, IEnumerable<Vector3I> offsets, Dictionary<Vector3I, MySlimBlock> resultSet)
	{
		resultSet.Clear();
		foreach (Vector3I offset in offsets)
		{
			Vector3I key = cubePos + offset;
			if (m_cubes.TryGetValue(key, out var value) && !value.CubeBlock.IsDestroyed && value.CubeBlock.UsesDeformation)
			{
				resultSet[offset] = value.CubeBlock;
			}
		}
	}

	public void GetExistingCubes(Vector3I boneMin, Vector3I boneMax, Dictionary<Vector3I, MySlimBlock> resultSet, MyDamageInformation? damageInfo = null)
	{
		resultSet.Clear();
		Vector3I value = Vector3I.Floor((boneMin - Vector3I.One) / 2f);
		Vector3I value2 = Vector3I.Ceiling((boneMax - Vector3I.One) / 2f);
		MyDamageInformation info = (damageInfo.HasValue ? damageInfo.Value : default(MyDamageInformation));
		Vector3I.Max(ref value, ref m_min, out value);
		Vector3I.Min(ref value2, ref m_max, out value2);
		Vector3I key = default;
		key.X = value.X;
		while (key.X <= value2.X)
		{
			key.Y = value.Y;
			while (key.Y <= value2.Y)
			{
				key.Z = value.Z;
				for (; key.Z <= value2.Z; key.Z++)
				{
					if (!m_cubes.TryGetValue(key, out var value3) || !value3.CubeBlock.UsesDeformation)
					{
						continue;
					}
					if (value3.CubeBlock.UseDamageSystem && damageInfo.HasValue)
					{
						info.Amount = 1f;
						MyDamageSystem.Static.RaiseBeforeDamageApplied(value3.CubeBlock, ref info);
						if (info.Amount == 0f)
						{
							continue;
						}
					}
					resultSet[key] = value3.CubeBlock;
				}
				key.Y++;
			}
			key.X++;
		}
	}

	public MySlimBlock GetExistingCubeForBoneDeformations(ref Vector3I cube, ref MyDamageInformation damageInfo)
	{
		if (m_cubes.TryGetValue(cube, out var value))
		{
			MySlimBlock cubeBlock = value.CubeBlock;
			if (cubeBlock.UsesDeformation)
			{
				if (cubeBlock.UseDamageSystem)
				{
					damageInfo.Amount = 1f;
					MyDamageSystem.Static.RaiseBeforeDamageApplied(cubeBlock, ref damageInfo);
					if (damageInfo.Amount == 0f)
					{
						return null;
					}
				}
				return cubeBlock;
			}
		}
		return null;
	}

	private void MoveBone(ref Vector3I cubePos, ref Vector3I boneOffset, ref Vector3 moveDirection, ref float displacementLength, ref Vector3 clamp)
	{
		m_totalBoneDisplacement += displacementLength;
		Vector3I pos = cubePos * 2 + boneOffset;
		Vector3 value = Vector3.Clamp(Skeleton[pos] + moveDirection, -clamp, clamp);
		Skeleton[pos] = value;
	}

	private void RemoveBlockParts(MySlimBlock block)
	{
		Vector3I key = default;
		key.X = block.Min.X;
		while (key.X <= block.Max.X)
		{
			key.Y = block.Min.Y;
			while (key.Y <= block.Max.Y)
			{
				key.Z = block.Min.Z;
				while (key.Z <= block.Max.Z)
				{
					if (m_cubes.TryRemove(key, out var value))
					{
						m_dirtyRegion.PartsToRemove.Enqueue(value);
					}
					key.Z++;
				}
				key.Y++;
			}
			key.X++;
		}
		ScheduleDirtyRegion();
		MarkForDraw();
	}

	public MyCubeGrid DetectMerge(MySlimBlock block, MyCubeGrid ignore = null, List<MyEntity> nearEntities = null, bool newGrid = false)
	{
		if (!IsStatic)
		{
			return null;
		}
		if (!Sync.IsServer)
		{
			return null;
		}
		if (block == null)
		{
			return null;
		}
		if (block.CubeGrid != null && !MySessionComponentSafeZones.IsActionAllowed(block.WorldAABB, MySafeZoneAction.Building, block.CubeGrid.EntityId, Sync.MyId))
		{
			return null;
		}
		MyCubeGrid myCubeGrid = null;
		BoundingBoxD boundingBoxD = new BoundingBox(block.Min * GridSize - GridSizeHalf, block.Max * GridSize + GridSizeHalf);
		boundingBoxD.Inflate(GridSizeHalf);
		boundingBoxD = boundingBoxD.TransformFast(WorldMatrix);
		bool flag = false;
		if (nearEntities == null)
		{
			flag = true;
			nearEntities = MyEntities.GetEntitiesInAABB(ref boundingBoxD);
		}
		for (int i = 0; i < nearEntities.Count; i++)
		{
			MyCubeGrid myCubeGrid2 = nearEntities[i] as MyCubeGrid;
			MyCubeGrid myCubeGrid3 = myCubeGrid ?? this;
			if (myCubeGrid2 == null || myCubeGrid2 == this || myCubeGrid2 == ignore || myCubeGrid2.Physics == null || !myCubeGrid2.Physics.Enabled || !myCubeGrid2.IsStatic || myCubeGrid2.GridSizeEnum != myCubeGrid3.GridSizeEnum || !myCubeGrid3.IsMergePossible_Static(block, myCubeGrid2, out var _))
			{
				continue;
			}
			MyCubeGrid myCubeGrid4 = myCubeGrid3;
			MyCubeGrid myCubeGrid5 = myCubeGrid2;
			if ((myCubeGrid2.BlocksCount > myCubeGrid3.BlocksCount) | newGrid)
			{
				myCubeGrid4 = myCubeGrid2;
				myCubeGrid5 = myCubeGrid3;
			}
			Vector3I vector3I = Vector3I.Round(Vector3D.Transform(myCubeGrid5.PositionComp.GetPosition(), myCubeGrid4.PositionComp.WorldMatrixNormalizedInv) * GridSizeR);
			if (myCubeGrid4.CanMoveBlocksFrom(myCubeGrid5, vector3I))
			{
				if (newGrid)
				{
					MyMultiplayer.ReplicateImmediatelly(MyExternalReplicable.FindByObject(this), MyExternalReplicable.FindByObject(myCubeGrid4));
				}
				MyCubeGrid myCubeGrid6 = myCubeGrid4.MergeGrid_Static(myCubeGrid5, vector3I, block);
				if (myCubeGrid6 != null)
				{
					myCubeGrid = myCubeGrid6;
				}
			}
		}
		if (flag)
		{
			nearEntities.Clear();
		}
		return myCubeGrid;
	}

	private bool IsMergePossible_Static(MySlimBlock block, MyCubeGrid gridToMerge, out Vector3I gridOffset)
	{
		Vector3D position = PositionComp.GetPosition();
		position = Vector3D.Transform(position, gridToMerge.PositionComp.WorldMatrixNormalizedInv);
		gridOffset = -Vector3I.Round(position * GridSizeR);
		if (!IsOrientationsAligned(gridToMerge.WorldMatrix, WorldMatrix))
		{
			return false;
		}
		MatrixI matrix = gridToMerge.CalculateMergeTransform(this, -gridOffset);
		Vector3I.Transform(ref block.Position, ref matrix, out var result);
		MatrixI.Transform(ref block.Orientation, ref matrix).GetQuaternion(out var result2);
		MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = block.BlockDefinition.GetBuildProgressModelMountPoints(block.BuildLevelRatio);
		return CheckConnectivity(gridToMerge, block.BlockDefinition, buildProgressModelMountPoints, ref result2, ref result);
	}

	public MatrixI CalculateMergeTransform(MyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		Vector3 vec = Vector3D.TransformNormal(gridToMerge.WorldMatrix.Forward, PositionComp.WorldMatrixNormalizedInv);
		Vector3 vec2 = Vector3D.TransformNormal(gridToMerge.WorldMatrix.Up, PositionComp.WorldMatrixNormalizedInv);
		Base6Directions.Direction closestDirection = Base6Directions.GetClosestDirection(vec);
		Base6Directions.Direction direction = Base6Directions.GetClosestDirection(vec2);
		if (direction == closestDirection)
		{
			direction = Base6Directions.GetPerpendicular(closestDirection);
		}
		return new MatrixI(ref gridOffset, closestDirection, direction);
	}

	public bool CanMergeCubes(MyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		MatrixI transformation = CalculateMergeTransform(gridToMerge, gridOffset);
		foreach (KeyValuePair<Vector3I, MyCube> cube in gridToMerge.m_cubes)
		{
			Vector3I vector3I = Vector3I.Transform(cube.Key, transformation);
			if (!m_cubes.ContainsKey(vector3I))
			{
				continue;
			}
			MySlimBlock cubeBlock = GetCubeBlock(vector3I);
			if (cubeBlock?.FatBlock != null && cube.Value != null && cube.Value.CubeBlock != null && cube.Value.CubeBlock.FatBlock != null)
			{
				IMyPistonTop myPistonTop;
				if (cube.Value.CubeBlock.FatBlock is IMyPistonTop)
				{
					myPistonTop = (IMyPistonTop)cube.Value.CubeBlock.FatBlock;
				}
				else
				{
					if (!(cubeBlock.FatBlock is IMyPistonTop))
					{
						return false;
					}
					myPistonTop = (IMyPistonTop)cubeBlock.FatBlock;
				}
				IMyPistonBase myPistonBase;
				if (cube.Value.CubeBlock.FatBlock is IMyPistonBase)
				{
					myPistonBase = (IMyPistonBase)cube.Value.CubeBlock.FatBlock;
				}
				else
				{
					if (!(cubeBlock.FatBlock is IMyPistonBase))
					{
						return false;
					}
					myPistonBase = (IMyPistonBase)cubeBlock.FatBlock;
				}
				if ((myPistonBase.Top != null && myPistonBase.Top.EntityId == myPistonTop.EntityId) || (myPistonTop.Base != null && myPistonTop.Base.EntityId == myPistonBase.EntityId))
				{
					continue;
				}
			}
			return false;
		}
		return true;
	}

	public void ChangeGridOwnership(long playerId, MyOwnershipShareModeEnum shareMode)
	{
		if (Sync.IsServer)
		{
			ChangeGridOwner(playerId, shareMode);
		}
	}

	private static void MoveBlocks(MyCubeGrid from, MyCubeGrid to, List<MySlimBlock> cubeBlocks, int offset, int count)
	{
		to.IsBlockTrasferInProgress = true;
		from.IsBlockTrasferInProgress = true;
		try
		{
			m_tmpBlockGroups.Clear();
			foreach (MyBlockGroup blockGroup in from.BlockGroups)
			{
				m_tmpBlockGroups.Add(blockGroup.GetObjectBuilder());
			}
			for (int i = offset; i < offset + count; i++)
			{
				MySlimBlock mySlimBlock = cubeBlocks[i];
				if (mySlimBlock != null)
				{
					mySlimBlock.IsMovedBySplit = true;
					if (mySlimBlock.FatBlock != null)
					{
						from.Hierarchy.RemoveChild(mySlimBlock.FatBlock);
					}
					from.RemoveBlockInternal(mySlimBlock, close: false, markDirtyDisconnects: false);
				}
			}
			if (from.Physics != null)
			{
				for (int j = offset; j < offset + count; j++)
				{
					MySlimBlock mySlimBlock2 = cubeBlocks[j];
					if (mySlimBlock2 != null)
					{
						from.Physics.AddDirtyBlock(mySlimBlock2);
					}
				}
			}
			bool flag = false;
			for (int k = offset; k < offset + count; k++)
			{
				MySlimBlock mySlimBlock3 = cubeBlocks[k];
				if (mySlimBlock3 != null)
				{
					to.AddBlockInternal(mySlimBlock3);
					from.Skeleton.CopyTo(to.Skeleton, mySlimBlock3.Position);
					if (Sync.IsServer && !flag && from.IsNpcSpawnedGrid && MySession.Static.Players.IdentityIsNpc(mySlimBlock3.BuiltBy))
					{
						flag = true;
					}
					mySlimBlock3.IsMovedBySplit = false;
				}
			}
			if ((Sync.IsServer & flag) && from.IsNpcSpawnedGrid)
			{
				to.IsNpcSpawnedGrid = true;
			}
			foreach (MyObjectBuilder_BlockGroup tmpBlockGroup in m_tmpBlockGroups)
			{
				MyBlockGroup myBlockGroup = new MyBlockGroup();
				myBlockGroup.Init(to, tmpBlockGroup);
				if (myBlockGroup.Blocks.Count > 0)
				{
					to.AddGroup(myBlockGroup);
				}
			}
			m_tmpBlockGroups.Clear();
			from.RemoveEmptyBlockGroups();
		}
		finally
		{
			to.IsBlockTrasferInProgress = false;
			from.IsBlockTrasferInProgress = false;
			OnBlocksChangeFinishedGlobally.InvokeIfNotNull(from, to);
		}
	}

	private static void MoveBlocksByObjectBuilders(MyCubeGrid from, MyCubeGrid to, List<MySlimBlock> cubeBlocks, int offset, int count)
	{
		try
		{
			List<MyObjectBuilder_CubeBlock> list = new List<MyObjectBuilder_CubeBlock>();
			for (int i = offset; i < offset + count; i++)
			{
				MySlimBlock mySlimBlock = cubeBlocks[i];
				list.Add(mySlimBlock.GetObjectBuilder(copy: true));
			}
			MyEntityIdRemapHelper remapHelper = new MyEntityIdRemapHelper();
			foreach (MyObjectBuilder_CubeBlock item in list)
			{
				item.Remap(remapHelper);
			}
			for (int j = offset; j < offset + count; j++)
			{
				MySlimBlock block = cubeBlocks[j];
				from.RemoveBlockInternal(block, close: true, markDirtyDisconnects: false);
			}
			foreach (MyObjectBuilder_CubeBlock item2 in list)
			{
				to.AddBlock(item2, testMerge: false);
			}
		}
		finally
		{
		}
	}

	private void RemoveEmptyBlockGroups()
	{
		for (int i = 0; i < BlockGroups.Count; i++)
		{
			MyBlockGroup myBlockGroup = BlockGroups[i];
			if (myBlockGroup.Blocks.Count == 0)
			{
				RemoveGroup(myBlockGroup);
				i--;
			}
		}
	}

	private void AddBlockInternal(MySlimBlock block)
	{
		if (block.FatBlock != null)
		{
			block.FatBlock.UpdateWorldMatrix();
			if (block.FatBlock.InventoryCount > 0)
			{
				RegisterInventory(block.FatBlock);
			}
		}
		block.CubeGrid = this;
		if (block.BlockDefinition.IsStandAlone)
		{
			m_standAloneBlockCount++;
		}
		m_cubeBlocks.Add(block);
		if (block.FatBlock != null)
		{
			m_fatBlocks.Add(block.FatBlock);
		}
		if (!m_colorStatistics.ContainsKey(block.ColorMaskHSV))
		{
			m_colorStatistics.Add(block.ColorMaskHSV, 0);
		}
		m_colorStatistics[block.ColorMaskHSV]++;
		block.AddNeighbours();
		BoundsInclude(block);
		if (block.FatBlock != null)
		{
			Hierarchy.AddChild(block.FatBlock);
			GridSystems.RegisterInSystems(block.FatBlock);
			if (block.FatBlock.Render.NeedsDrawFromParent)
			{
				m_blocksForDraw.Add(block.FatBlock);
				block.FatBlock.Render.SetVisibilityUpdates(state: true);
			}
			MyObjectBuilderType typeId = block.BlockDefinition.Id.TypeId;
			if (typeId != typeof(MyObjectBuilder_CubeBlock))
			{
				if (!BlocksCounters.ContainsKey(typeId))
				{
					BlocksCounters.Add(typeId, 0);
				}
				BlocksCounters[typeId]++;
			}
		}
		MyBlockOrientation orientation = block.Orientation;
		orientation.GetMatrix(out var result);
		bool flag = true;
		Vector3I pos = new Vector3I
		{
			X = block.Min.X
		};
		while (pos.X <= block.Max.X)
		{
			pos.Y = block.Min.Y;
			while (pos.Y <= block.Max.Y)
			{
				pos.Z = block.Min.Z;
				while (pos.Z <= block.Max.Z)
				{
					flag &= AddCube(block, ref pos, result, block.BlockDefinition);
					pos.Z++;
				}
				pos.Y++;
			}
			pos.X++;
		}
		if (Physics != null)
		{
			Physics.AddBlock(block);
		}
		if (block.FatBlock != null)
		{
			ChangeOwner(block.FatBlock, 0L, block.FatBlock.OwnerId);
		}
		NotifyBlockAdded(block);
		block.AddAuthorship();
		m_PCU += (block.ComponentStack.IsFunctional ? block.BlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST);
	}

	private bool IsDamaged(Vector3I bonePos, float epsilon = 0.04f)
	{
		if (Skeleton.TryGetBone(ref bonePos, out var bone))
		{
			return !MyUtils.IsZero(ref bone, epsilon * GridSize);
		}
		return false;
	}

	private void RemoveAuthorshipAll()
	{
		foreach (MySlimBlock block in GetBlocks())
		{
			block.RemoveAuthorship();
			m_PCU -= (block.ComponentStack.IsFunctional ? block.BlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST);
		}
	}

	public void DismountAllCockpits()
	{
		foreach (MySlimBlock block in GetBlocks())
		{
			if (block.FatBlock is MyCockpit { Pilot: not null } myCockpit)
			{
				myCockpit.Use();
			}
		}
	}

	private void AddBlockEdges(MySlimBlock block)
	{
		MyCubeBlockDefinition blockDefinition = block.BlockDefinition;
		if (blockDefinition.BlockTopology != MyBlockTopology.Cube || blockDefinition.CubeDefinition == null || !blockDefinition.CubeDefinition.ShowEdges)
		{
			return;
		}
		Vector3 translation = block.Position * GridSize;
		block.Orientation.GetMatrix(out var result);
		result.Translation = translation;
		MyCubeGridDefinitions.TableEntry topologyInfo = MyCubeGridDefinitions.GetTopologyInfo(blockDefinition.CubeDefinition.CubeTopology);
		Vector3I vector3I = block.Position * 2 + Vector3I.One;
		MyEdgeDefinition[] edges = topologyInfo.Edges;
		for (int i = 0; i < edges.Length; i++)
		{
			MyEdgeDefinition myEdgeDefinition = edges[i];
			Vector3 vector = Vector3.TransformNormal(myEdgeDefinition.Point0, block.Orientation);
			Vector3 vector2 = Vector3.TransformNormal(myEdgeDefinition.Point1, block.Orientation);
			Vector3 value = (vector + vector2) * 0.5f;
			if (!IsDamaged(vector3I + Vector3I.Round(vector)) && !IsDamaged(vector3I + Vector3I.Round(value)) && !IsDamaged(vector3I + Vector3I.Round(vector2)))
			{
				vector = Vector3.Transform(myEdgeDefinition.Point0 * GridSizeHalf, ref result);
				vector2 = Vector3.Transform(myEdgeDefinition.Point1 * GridSizeHalf, ref result);
				if (myEdgeDefinition.Side0 < topologyInfo.Tiles.Length && myEdgeDefinition.Side1 < topologyInfo.Tiles.Length && myEdgeDefinition.Side0 >= 0 && myEdgeDefinition.Side1 >= 0)
				{
					Vector3 normal = Vector3.TransformNormal(topologyInfo.Tiles[myEdgeDefinition.Side0].Normal, block.Orientation);
					Vector3 normal2 = Vector3.TransformNormal(topologyInfo.Tiles[myEdgeDefinition.Side1].Normal, block.Orientation);
					Vector3 colorMaskHSV = block.ColorMaskHSV;
					colorMaskHSV.Y = (colorMaskHSV.Y + 1f) * 0.5f;
					colorMaskHSV.Z = (colorMaskHSV.Z + 1f) * 0.5f;
					RenderData.AddEdgeInfo(ref vector, ref vector2, ref normal, ref normal2, colorMaskHSV.HSVtoColor(), block);
				}
			}
		}
	}

	private void RemoveBlockEdges(MySlimBlock block)
	{
		using (Pin())
		{
			if (MarkedForClose)
			{
				return;
			}
			MyCubeBlockDefinition blockDefinition = block.BlockDefinition;
			if (blockDefinition.BlockTopology == MyBlockTopology.Cube && blockDefinition.CubeDefinition != null)
			{
				Vector3 translation = block.Position * GridSize;
				block.Orientation.GetMatrix(out var result);
				result.Translation = translation;
				MyEdgeDefinition[] edges = MyCubeGridDefinitions.GetTopologyInfo(blockDefinition.CubeDefinition.CubeTopology).Edges;
				for (int i = 0; i < edges.Length; i++)
				{
					MyEdgeDefinition myEdgeDefinition = edges[i];
					Vector3 point = Vector3.Transform(myEdgeDefinition.Point0 * GridSizeHalf, result);
					Vector3 point2 = Vector3.Transform(myEdgeDefinition.Point1 * GridSizeHalf, result);
					RenderData.RemoveEdgeInfo(point, point2, block);
				}
			}
		}
	}

	private void SendBones()
	{
		if (BonesToSend.InputCount > 0)
		{
			if (m_bonesSendCounter++ > 10 && !m_bonesSending)
			{
				m_bonesSendCounter = 0;
				lock (BonesToSend)
				{
					MyVoxelSegmentation bonesToSend = BonesToSend;
					BonesToSend = m_bonesToSendSecond;
					m_bonesToSendSecond = bonesToSend;
				}
				_ = m_bonesToSendSecond.InputCount;
				if (Sync.IsServer)
				{
					m_bonesSending = true;
					m_workData.Priority = WorkPriority.Low;
					Parallel.Start(SendBonesAsync, null, m_workData);
				}
			}
		}
		else
		{
			DeSchedule(UpdateQueue.AfterSimulation, SendBones);
		}
	}

	internal void AddBoneToSend(Vector3I boneIndex)
	{
		lock (BonesToSend)
		{
			BonesToSend.AddInput(boneIndex);
			Schedule(UpdateQueue.AfterSimulation, SendBones, 16);
		}
	}

	private long SendBones(MyVoxelSegmentationType segmentationType, out int bytes, out int segmentsCount, out int emptyBones)
	{
		_ = m_bonesToSendSecond.InputCount;
		long timestamp = Stopwatch.GetTimestamp();
		List<MyVoxelSegmentation.Segment> list = m_bonesToSendSecond.FindSegments(segmentationType);
		if (m_boneByteList == null)
		{
			m_boneByteList = new List<byte>();
		}
		else
		{
			m_boneByteList.Clear();
		}
		emptyBones = 0;
		foreach (MyVoxelSegmentation.Segment item in list)
		{
			emptyBones += ((!Skeleton.SerializePart(item.Min, item.Max, GridSize, m_boneByteList)) ? 1 : 0);
		}
		if (emptyBones != list.Count)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnBonesReceived, list.Count, m_boneByteList);
		}
		bytes = m_boneByteList.Count;
		segmentsCount = list.Count;
		return Stopwatch.GetTimestamp() - timestamp;
	}

	private void SendBonesAsync(WorkData workData)
	{
		_ = m_bonesToSendSecond.InputCount;
		MyTimeSpan.FromTicks(SendBones(MyVoxelSegmentationType.Simple, out var _, out var _, out var _));
		m_bonesToSendSecond.ClearInput();
		m_bonesSending = false;
	}

	private void RemoveUnsusedBones()
	{
		Skeleton.RemoveUnusedBones(this);
	}

	internal void AddForDamageApplication(MySlimBlock block)
	{
		m_blocksForDamageApplication.Add(block);
		m_blocksForDamageApplicationDirty = true;
		if (m_blocksForDamageApplication.Count == 1)
		{
			Schedule(UpdateQueue.OnceAfterSimulation, ProcessDamageApplication, 17);
		}
	}

	internal void RemoveFromDamageApplication(MySlimBlock block)
	{
		m_blocksForDamageApplication.Remove(block);
		m_blocksForDamageApplicationDirty = m_blocksForDamageApplication.Count > 0;
	}

	private void ProcessDamageApplication()
	{
		if (!m_blocksForDamageApplicationDirty)
		{
			return;
		}
		m_blocksForDamageApplicationCopy.AddRange(m_blocksForDamageApplication);
		foreach (MySlimBlock item in m_blocksForDamageApplicationCopy)
		{
			if (item.AccumulatedDamage > 0f)
			{
				item.ApplyAccumulatedDamage(addDirtyParts: true, 0L);
			}
		}
		m_blocksForDamageApplication.Clear();
		m_blocksForDamageApplicationCopy.Clear();
		m_blocksForDamageApplicationDirty = false;
	}

	public bool GetLineIntersectionExactGrid(ref LineD line, ref Vector3I position, ref double distanceSquared)
	{
		return GetLineIntersectionExactGrid(ref line, ref position, ref distanceSquared, null);
	}

	public bool GetLineIntersectionExactGrid(ref LineD line, ref Vector3I position, ref double distanceSquared, MyPhysics.HitInfo? hitInfo)
	{
		RayCastCells(line.From, line.To, m_cacheRayCastCells, null, havokWorld: true);
		if (m_cacheRayCastCells.Count == 0)
		{
			return false;
		}
		m_tmpHitList.Clear();
		if (hitInfo.HasValue)
		{
			m_tmpHitList.Add(hitInfo.Value);
		}
		else
		{
			MyPhysics.CastRay(line.From, line.To, m_tmpHitList, 24);
		}
		if (m_tmpHitList.Count == 0)
		{
			return false;
		}
		bool flag = false;
		for (int i = 0; i < m_cacheRayCastCells.Count; i++)
		{
			Vector3I vector3I = m_cacheRayCastCells[i];
			m_cubes.TryGetValue(vector3I, out var value);
			double num = double.MaxValue;
			if (value != null)
			{
				if (value.CubeBlock.FatBlock != null && !value.CubeBlock.FatBlock.BlockDefinition.UseModelIntersection)
				{
					if (m_tmpHitList.Count > 0)
					{
						int j = 0;
						if (MySession.Static.ControlledEntity != null)
						{
							for (; j < m_tmpHitList.Count - 1 && m_tmpHitList[j].HkHitInfo.GetHitEntity() == MySession.Static.ControlledEntity.Entity; j++)
							{
							}
						}
						if (j > 1 && m_tmpHitList[j].HkHitInfo.GetHitEntity() != this)
						{
							continue;
						}
						Vector3 gridSizeHalfVector = GridSizeHalfVector;
						Vector3D vector3D = Vector3D.Transform(m_tmpHitList[j].Position, PositionComp.WorldMatrixInvScaled);
						Vector3 vector = vector3I * GridSize;
						Vector3D vector3D2 = vector3D - vector;
						double num2 = ((vector3D2.Max() > Math.Abs(vector3D2.Min())) ? vector3D2.Max() : vector3D2.Min());
						vector3D2.X = ((vector3D2.X == num2) ? ((num2 > 0.0) ? 1 : (-1)) : 0);
						vector3D2.Y = ((vector3D2.Y == num2) ? ((num2 > 0.0) ? 1 : (-1)) : 0);
						vector3D2.Z = ((vector3D2.Z == num2) ? ((num2 > 0.0) ? 1 : (-1)) : 0);
						vector3D -= vector3D2 * 0.10000000149011612;
						if (Vector3D.Max(vector3D, vector - gridSizeHalfVector) == vector3D && Vector3D.Min(vector3D, vector + gridSizeHalfVector) == vector3D)
						{
							num = Vector3D.DistanceSquared(line.From, m_tmpHitList[j].Position);
							if (num < distanceSquared)
							{
								position = vector3I;
								distanceSquared = num;
								flag = true;
								continue;
							}
						}
					}
				}
				else
				{
					GetBlockIntersection(value, ref line, IntersectionFlags.ALL_TRIANGLES, out var t, out var _);
					if (t.HasValue)
					{
						num = Vector3D.DistanceSquared(line.From, t.Value.IntersectionPointInWorldSpace);
					}
				}
			}
			if (num < distanceSquared)
			{
				distanceSquared = num;
				position = vector3I;
				flag = true;
			}
		}
		if (!flag)
		{
			for (int k = 0; k < m_cacheRayCastCells.Count; k++)
			{
				Vector3I vector3I2 = m_cacheRayCastCells[k];
				m_cubes.TryGetValue(vector3I2, out var value2);
				double num3 = double.MaxValue;
				if (value2 == null || value2.CubeBlock.FatBlock == null || !value2.CubeBlock.FatBlock.BlockDefinition.UseModelIntersection)
				{
					if (m_tmpHitList.Count > 0)
					{
						int l = 0;
						if (MySession.Static.ControlledEntity != null)
						{
							for (; l < m_tmpHitList.Count - 1 && m_tmpHitList[l].HkHitInfo.GetHitEntity() == MySession.Static.ControlledEntity.Entity; l++)
							{
							}
						}
						if (l > 1 && m_tmpHitList[l].HkHitInfo.GetHitEntity() != this)
						{
							continue;
						}
						Vector3 gridSizeHalfVector2 = GridSizeHalfVector;
						Vector3D vector3D3 = Vector3D.Transform(m_tmpHitList[l].Position, PositionComp.WorldMatrixInvScaled);
						Vector3 vector2 = vector3I2 * GridSize;
						Vector3D vector3D4 = vector3D3 - vector2;
						double num4 = ((vector3D4.Max() > Math.Abs(vector3D4.Min())) ? vector3D4.Max() : vector3D4.Min());
						vector3D4.X = ((vector3D4.X == num4) ? ((num4 > 0.0) ? 1 : (-1)) : 0);
						vector3D4.Y = ((vector3D4.Y == num4) ? ((num4 > 0.0) ? 1 : (-1)) : 0);
						vector3D4.Z = ((vector3D4.Z == num4) ? ((num4 > 0.0) ? 1 : (-1)) : 0);
						vector3D3 -= vector3D4 * 0.05999999865889549;
						if (Vector3D.Max(vector3D3, vector2 - gridSizeHalfVector2) == vector3D3 && Vector3D.Min(vector3D3, vector2 + gridSizeHalfVector2) == vector3D3)
						{
							if (value2 == null)
							{
								FixTargetCube(out var cube, vector3D3 * GridSizeR);
								if (!m_cubes.TryGetValue(cube, out value2))
								{
									continue;
								}
								vector3I2 = cube;
							}
							num3 = Vector3D.DistanceSquared(line.From, m_tmpHitList[l].Position);
							if (num3 < distanceSquared)
							{
								position = vector3I2;
								distanceSquared = num3;
								flag = true;
								continue;
							}
						}
					}
				}
				else
				{
					GetBlockIntersection(value2, ref line, IntersectionFlags.ALL_TRIANGLES, out var t2, out var _);
					if (t2.HasValue)
					{
						num3 = Vector3D.DistanceSquared(line.From, t2.Value.IntersectionPointInWorldSpace);
					}
				}
				if (num3 < distanceSquared)
				{
					distanceSquared = num3;
					position = vector3I2;
					flag = true;
				}
			}
		}
		m_tmpHitList.Clear();
		return flag;
	}

	private void GetBlockIntersection(MyCube cube, ref LineD line, IntersectionFlags flags, out MyIntersectionResultLineTriangleEx? t, out int cubePartIndex)
	{
		if (cube.CubeBlock.FatBlock != null)
		{
			cube.CubeBlock.FatBlock.GetIntersectionWithLine(ref line, out t, IntersectionFlags.ALL_TRIANGLES);
			if (t.HasValue)
			{
				cube.CubeBlock.Orientation.GetMatrix(out var result);
				MyIntersectionResultLineTriangleEx triangle = t.Value;
				MatrixD? cubeWorldMatrix = cube.CubeBlock.FatBlock.WorldMatrix;
				TransformCubeToGrid(ref triangle, ref result, ref cubeWorldMatrix);
				t = triangle;
			}
			cubePartIndex = -1;
			return;
		}
		MyIntersectionResultLineTriangleEx? myIntersectionResultLineTriangleEx = null;
		float num = float.MaxValue;
		int num2 = -1;
		for (int i = 0; i < cube.Parts.Length; i++)
		{
			MyCubePart myCubePart = cube.Parts[i];
			MatrixD matrix = myCubePart.InstanceData.LocalMatrix * WorldMatrix;
			MatrixD customInvMatrix = MatrixD.Invert(matrix);
			t = myCubePart.Model.GetTrianglePruningStructure().GetIntersectionWithLine(this, ref line, ref customInvMatrix, flags);
			if (t.HasValue)
			{
				MyIntersectionResultLineTriangleEx triangle2 = t.Value;
				float num3 = Vector3.Distance(Vector3.Transform(t.Value.IntersectionPointInObjectSpace, matrix), line.From);
				if (num3 < num)
				{
					num = num3;
					Matrix cubeLocalMatrix = myCubePart.InstanceData.LocalMatrix;
					MatrixD? cubeWorldMatrix2 = null;
					TransformCubeToGrid(ref triangle2, ref cubeLocalMatrix, ref cubeWorldMatrix2);
					myIntersectionResultLineTriangleEx = triangle2;
					num2 = i;
				}
			}
		}
		t = myIntersectionResultLineTriangleEx;
		cubePartIndex = num2;
	}

	public static bool GetLineIntersection(ref LineD line, out MyCubeGrid grid, out Vector3I position, out double distanceSquared, Func<MyCubeGrid, bool> condition = null)
	{
		grid = null;
		position = default;
		distanceSquared = 3.4028234663852886E+38;
		MyEntities.OverlapAllLineSegment(ref line, m_lineOverlapList);
		foreach (MyLineSegmentOverlapResult<MyEntity> lineOverlap in m_lineOverlapList)
		{
			if (!(lineOverlap.Element is MyCubeGrid myCubeGrid) || (condition != null && !condition(myCubeGrid)))
			{
				continue;
			}
			Vector3I? vector3I = myCubeGrid.RayCastBlocks(line.From, line.To);
			if (vector3I.HasValue)
			{
				Vector3 closestCorner = myCubeGrid.GetClosestCorner(vector3I.Value, line.From);
				float num = (float)Vector3D.DistanceSquared(line.From, Vector3D.Transform(closestCorner, myCubeGrid.WorldMatrix));
				if ((double)num < distanceSquared)
				{
					distanceSquared = num;
					grid = myCubeGrid;
					position = vector3I.Value;
				}
			}
		}
		m_lineOverlapList.Clear();
		return grid != null;
	}

	public static bool GetLineIntersectionExact(ref LineD line, out MyCubeGrid grid, out Vector3I position, out double distanceSquared)
	{
		grid = null;
		position = default;
		distanceSquared = 3.4028234663852886E+38;
		double num = double.MaxValue;
		MyEntities.OverlapAllLineSegment(ref line, m_lineOverlapList);
		foreach (MyLineSegmentOverlapResult<MyEntity> lineOverlap in m_lineOverlapList)
		{
			if (lineOverlap.Element is MyCubeGrid myCubeGrid && myCubeGrid.GetLineIntersectionExactAll(ref line, out var distance, out var _).HasValue && distance < num)
			{
				grid = myCubeGrid;
				num = distance;
			}
		}
		m_lineOverlapList.Clear();
		return grid != null;
	}

	public Vector3D? GetLineIntersectionExactAll(ref LineD line, out double distance, out MySlimBlock intersectedBlock)
	{
		intersectedBlock = null;
		distance = 3.4028234663852886E+38;
		Vector3I? vector3I = null;
		Vector3I position = Vector3I.Zero;
		double distanceSquared = double.MaxValue;
		if (GetLineIntersectionExactGrid(ref line, ref position, ref distanceSquared))
		{
			distanceSquared = (float)Math.Sqrt(distanceSquared);
			vector3I = position;
		}
		if (vector3I.HasValue)
		{
			distance = distanceSquared;
			intersectedBlock = GetCubeBlock(vector3I.Value);
			if (intersectedBlock == null)
			{
				return null;
			}
			return position;
		}
		return null;
	}

	public void GetBlocksForTool(ref BoundingSphereD sphere, HashSet<MySlimBlock> blocks)
	{
		GetBlocksInsideSphereInternal(ref sphere, blocks, MyFakes.ENABLE_TRIANGLE_CHECK_FOR_SHIPTOOLS ? GridQueryAccuracy.AirtightSimple : GridQueryAccuracy.Cube);
	}

	public void GetBlocksInsideSphere(ref BoundingSphereD sphere, HashSet<MySlimBlock> blocks, bool checkTriangles = false)
	{
		GetBlocksInsideSphereInternal(ref sphere, blocks, checkTriangles ? GridQueryAccuracy.Model : GridQueryAccuracy.Cube);
	}

	public void GetBlocksInsideSphereInternal(ref BoundingSphereD sphere, HashSet<MySlimBlock> blocks, GridQueryAccuracy queryAccuracy, bool useOptimization = true, HashSet<Vector3I> visitedPositions = null)
	{
		blocks.Clear();
		if (PositionComp == null)
		{
			return;
		}
		BoundingBoxD aabb = BoundingBoxD.CreateFromSphere(sphere);
		MatrixD matrix = PositionComp.WorldMatrixNormalizedInv;
		Vector3D.Transform(ref sphere.Center, ref matrix, out var result);
		BoundingSphere localSphere = new BoundingSphere(result, (float)sphere.Radius);
		BoundingBox boundingBox = BoundingBox.CreateFromSphere(localSphere);
		Vector3D vector3D = boundingBox.Min;
		Vector3D vector3D2 = boundingBox.Max;
		Vector3I value = new Vector3I((int)Math.Round(vector3D.X * (double)GridSizeR), (int)Math.Round(vector3D.Y * (double)GridSizeR), (int)Math.Round(vector3D.Z * (double)GridSizeR));
		Vector3I value2 = new Vector3I((int)Math.Round(vector3D2.X * (double)GridSizeR), (int)Math.Round(vector3D2.Y * (double)GridSizeR), (int)Math.Round(vector3D2.Z * (double)GridSizeR));
		Vector3I start = Vector3I.Min(value, value2);
		Vector3I end = Vector3I.Max(value, value2);
		if (!useOptimization || (end - start).Volume() < m_cubes.Count)
		{
			Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref start, ref end);
			Vector3I next = vector3I_RangeIterator.Current;
			while (vector3I_RangeIterator.IsValid())
			{
				if (m_cubes.TryGetValue(next, out var value3))
				{
					AddBlockInSphere(ref aabb, blocks, queryAccuracy, ref localSphere, value3);
				}
				visitedPositions?.Add(next);
				vector3I_RangeIterator.GetNext(out next);
			}
			return;
		}
		foreach (MyCube value4 in m_cubes.Values)
		{
			AddBlockInSphere(ref aabb, blocks, queryAccuracy, ref localSphere, value4);
		}
	}

	private void AddBlockInSphere(ref BoundingBoxD aabb, HashSet<MySlimBlock> blocks, GridQueryAccuracy queryAccuracy, ref BoundingSphere localSphere, MyCube cube)
	{
		MySlimBlock cubeBlock = cube.CubeBlock;
		if (!new BoundingBox(cubeBlock.Min * GridSize - GridSizeHalf, cubeBlock.Max * GridSize + GridSizeHalf).Intersects(localSphere))
		{
			return;
		}
		if (queryAccuracy > GridQueryAccuracy.Cube)
		{
			if (cubeBlock.FatBlock == null || (queryAccuracy == GridQueryAccuracy.AirtightSimple && cubeBlock.FatBlock.BlockDefinition.IsAirTight == true) || cubeBlock.FatBlock.GetIntersectionWithAABB(ref aabb))
			{
				blocks.Add(cubeBlock);
			}
		}
		else
		{
			blocks.Add(cubeBlock);
		}
	}

	private void QuerySphere(BoundingSphereD sphere, List<MyEntity> blocks)
	{
		if (PositionComp == null)
		{
			return;
		}
		if (Closed)
		{
			MyLog.Default.WriteLine("Grid was Closed in MyCubeGrid.QuerySphere!");
		}
		if (sphere.Contains(PositionComp.WorldVolume) == ContainmentType.Contains)
		{
			foreach (MyCubeBlock fatBlock in m_fatBlocks)
			{
				if (!fatBlock.Closed)
				{
					blocks.Add(fatBlock);
					foreach (MyHierarchyComponentBase child in fatBlock.Hierarchy.Children)
					{
						MyEntity myEntity = (MyEntity)child.Entity;
						if (myEntity != null)
						{
							blocks.Add(myEntity);
						}
					}
				}
			}
			return;
		}
		BoundingBoxD boundingBoxD = new BoundingBoxD(sphere.Center - new Vector3D(sphere.Radius), sphere.Center + new Vector3D(sphere.Radius)).TransformFast(PositionComp.WorldMatrixNormalizedInv);
		Vector3D min = boundingBoxD.Min;
		Vector3D max = boundingBoxD.Max;
		Vector3I value = new Vector3I((int)Math.Round(min.X * (double)GridSizeR), (int)Math.Round(min.Y * (double)GridSizeR), (int)Math.Round(min.Z * (double)GridSizeR));
		Vector3I value2 = new Vector3I((int)Math.Round(max.X * (double)GridSizeR), (int)Math.Round(max.Y * (double)GridSizeR), (int)Math.Round(max.Z * (double)GridSizeR));
		Vector3I value3 = Vector3I.Min(value, value2);
		Vector3I value4 = Vector3I.Max(value, value2);
		value3 = Vector3I.Max(value3, Min);
		value4 = Vector3I.Min(value4, Max);
		if (value3.X > value4.X || value3.Y > value4.Y || value3.Z > value4.Z)
		{
			return;
		}
		Vector3 vector = new Vector3(0.5f);
		BoundingBox box = default;
		BoundingSphere boundingSphere = new BoundingSphere((Vector3)boundingBoxD.Center * GridSizeR, (float)sphere.Radius * GridSizeR);
		if ((value4 - value3).Size > m_cubeBlocks.Count)
		{
			foreach (MyCubeBlock fatBlock2 in m_fatBlocks)
			{
				if (!fatBlock2.Closed)
				{
					box.Min = fatBlock2.Min - vector;
					box.Max = fatBlock2.Max + vector;
					if (boundingSphere.Intersects(box))
					{
						blocks.Add(fatBlock2);
						foreach (MyHierarchyComponentBase child2 in fatBlock2.Hierarchy.Children)
						{
							MyEntity myEntity2 = (MyEntity)child2.Entity;
							if (myEntity2 != null)
							{
								blocks.Add(myEntity2);
							}
						}
					}
				}
			}
			return;
		}
		if (m_tmpQueryCubeBlocks == null)
		{
			m_tmpQueryCubeBlocks = new HashSet<MyEntity>();
		}
		if (m_cubes == null)
		{
			MyLog.Default.WriteLine("m_cubes null in MyCubeGrid.QuerySphere!");
		}
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref value3, ref value4);
		Vector3I next = vector3I_RangeIterator.Current;
		while (vector3I_RangeIterator.IsValid())
		{
			if (m_cubes.TryGetValue(next, out var value5) && value5.CubeBlock.FatBlock != null && value5.CubeBlock.FatBlock != null && !value5.CubeBlock.FatBlock.Closed && !m_tmpQueryCubeBlocks.Contains(value5.CubeBlock.FatBlock))
			{
				box.Min = value5.CubeBlock.Min - vector;
				box.Max = value5.CubeBlock.Max + vector;
				if (boundingSphere.Intersects(box))
				{
					blocks.Add(value5.CubeBlock.FatBlock);
					m_tmpQueryCubeBlocks.Add(value5.CubeBlock.FatBlock);
					foreach (MyHierarchyComponentBase child3 in value5.CubeBlock.FatBlock.Hierarchy.Children)
					{
						MyEntity myEntity3 = (MyEntity)child3.Entity;
						if (myEntity3 != null)
						{
							blocks.Add(myEntity3);
							m_tmpQueryCubeBlocks.Add(myEntity3);
						}
					}
				}
			}
			vector3I_RangeIterator.GetNext(out next);
		}
		m_tmpQueryCubeBlocks.Clear();
	}

	private void TransformCubeToGrid(ref MyIntersectionResultLineTriangleEx triangle, ref Matrix cubeLocalMatrix, ref MatrixD? cubeWorldMatrix)
	{
		if (!cubeWorldMatrix.HasValue)
		{
			MatrixD worldMatrix = WorldMatrix;
			triangle.IntersectionPointInObjectSpace = Vector3.Transform(triangle.IntersectionPointInObjectSpace, ref cubeLocalMatrix);
			triangle.IntersectionPointInWorldSpace = Vector3D.Transform(triangle.IntersectionPointInObjectSpace, worldMatrix);
			triangle.NormalInObjectSpace = Vector3.TransformNormal(triangle.NormalInObjectSpace, ref cubeLocalMatrix);
			triangle.NormalInWorldSpace = Vector3.TransformNormal(triangle.NormalInObjectSpace, worldMatrix);
		}
		else
		{
			Vector3 intersectionPointInObjectSpace = triangle.IntersectionPointInObjectSpace;
			Vector3 normalInObjectSpace = triangle.NormalInObjectSpace;
			triangle.IntersectionPointInObjectSpace = Vector3.Transform(intersectionPointInObjectSpace, ref cubeLocalMatrix);
			triangle.IntersectionPointInWorldSpace = Vector3D.Transform(intersectionPointInObjectSpace, cubeWorldMatrix.Value);
			triangle.NormalInObjectSpace = Vector3.TransformNormal(normalInObjectSpace, ref cubeLocalMatrix);
			triangle.NormalInWorldSpace = Vector3.TransformNormal(normalInObjectSpace, cubeWorldMatrix.Value);
		}
		triangle.Triangle.InputTriangle.Transform(ref cubeLocalMatrix);
	}

	private void QueryLine(LineD line, List<MyLineSegmentOverlapResult<MyEntity>> blocks)
	{
		MyLineSegmentOverlapResult<MyEntity> item = default;
		BoundingBoxD box = default;
		MatrixD matrix = PositionComp.WorldMatrixNormalizedInv;
		Vector3D.Transform(ref line.From, ref matrix, out var result);
		Vector3D.Transform(ref line.To, ref matrix, out var result2);
		RayD rayD = new RayD(result, Vector3D.Normalize(result2 - result));
		RayCastCells(line.From, line.To, m_cacheRayCastCells);
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.TryGetValue(cacheRayCastCell, out var value) && value.CubeBlock.FatBlock != null)
			{
				MyCubeBlock myCubeBlock = (MyCubeBlock)(item.Element = value.CubeBlock.FatBlock);
				box.Min = myCubeBlock.Min * GridSize - GridSizeHalfVector;
				box.Max = myCubeBlock.Max * GridSize + GridSizeHalfVector;
				double? num = rayD.Intersects(box);
				if (num.HasValue)
				{
					item.Distance = num.Value;
					blocks.Add(item);
				}
			}
		}
	}

	private void QueryAABB(BoundingBoxD box, List<MyEntity> blocks)
	{
		if (blocks == null || PositionComp == null)
		{
			return;
		}
		if (box.Contains(PositionComp.WorldAABB) == ContainmentType.Contains)
		{
			foreach (MyCubeBlock fatBlock2 in m_fatBlocks)
			{
				if (!fatBlock2.Closed)
				{
					blocks.Add(fatBlock2);
					if (fatBlock2.Hierarchy != null)
					{
						foreach (MyHierarchyComponentBase child in fatBlock2.Hierarchy.Children)
						{
							if (child.Container != null)
							{
								blocks.Add((MyEntity)child.Container.Entity);
							}
						}
					}
				}
			}
			return;
		}
		MyOrientedBoundingBoxD myOrientedBoundingBoxD = MyOrientedBoundingBoxD.Create(box, PositionComp.WorldMatrixNormalizedInv);
		myOrientedBoundingBoxD.Center *= (double)GridSizeR;
		myOrientedBoundingBoxD.HalfExtent *= (double)GridSizeR;
		box = box.TransformFast(PositionComp.WorldMatrixNormalizedInv);
		Vector3D min = box.Min;
		Vector3D max = box.Max;
		Vector3I value = new Vector3I((int)Math.Round(min.X * (double)GridSizeR), (int)Math.Round(min.Y * (double)GridSizeR), (int)Math.Round(min.Z * (double)GridSizeR));
		Vector3I value2 = new Vector3I((int)Math.Round(max.X * (double)GridSizeR), (int)Math.Round(max.Y * (double)GridSizeR), (int)Math.Round(max.Z * (double)GridSizeR));
		Vector3I value3 = Vector3I.Min(value, value2);
		Vector3I value4 = Vector3I.Max(value, value2);
		value3 = Vector3I.Max(value3, Min);
		value4 = Vector3I.Min(value4, Max);
		if (value3.X > value4.X || value3.Y > value4.Y || value3.Z > value4.Z)
		{
			return;
		}
		Vector3 vector = new Vector3(0.5f);
		BoundingBoxD box2 = default;
		if ((value4 - value3).Size > m_cubeBlocks.Count)
		{
			foreach (MyCubeBlock fatBlock3 in m_fatBlocks)
			{
				if (!fatBlock3.Closed)
				{
					box2.Min = fatBlock3.Min - vector;
					box2.Max = fatBlock3.Max + vector;
					if (myOrientedBoundingBoxD.Intersects(ref box2))
					{
						blocks.Add(fatBlock3);
						if (fatBlock3.Hierarchy != null)
						{
							foreach (MyHierarchyComponentBase child2 in fatBlock3.Hierarchy.Children)
							{
								if (child2.Container != null)
								{
									blocks.Add((MyEntity)child2.Container.Entity);
								}
							}
						}
					}
				}
			}
			return;
		}
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref value3, ref value4);
		Vector3I next = vector3I_RangeIterator.Current;
		if (m_tmpQueryCubeBlocks == null)
		{
			m_tmpQueryCubeBlocks = new HashSet<MyEntity>();
		}
		while (vector3I_RangeIterator.IsValid())
		{
			if (m_cubes != null && m_cubes.TryGetValue(next, out var value5) && value5.CubeBlock.FatBlock != null)
			{
				MyCubeBlock fatBlock = value5.CubeBlock.FatBlock;
				if (!m_tmpQueryCubeBlocks.Contains(fatBlock))
				{
					box2.Min = value5.CubeBlock.Min - vector;
					box2.Max = value5.CubeBlock.Max + vector;
					if (myOrientedBoundingBoxD.Intersects(ref box2))
					{
						m_tmpQueryCubeBlocks.Add(fatBlock);
						blocks.Add(fatBlock);
						if (fatBlock.Hierarchy != null)
						{
							foreach (MyHierarchyComponentBase child3 in fatBlock.Hierarchy.Children)
							{
								if (child3.Container != null)
								{
									blocks.Add((MyEntity)child3.Container.Entity);
									m_tmpQueryCubeBlocks.Add(fatBlock);
								}
							}
						}
					}
				}
			}
			vector3I_RangeIterator.GetNext(out next);
		}
		m_tmpQueryCubeBlocks.Clear();
	}

	public void GetBlocksIntersectingOBB(in BoundingBoxD box, in MatrixD boxTransform, List<MySlimBlock> blocks)
	{
		if (blocks == null || PositionComp == null)
		{
			return;
		}
		MatrixD m = boxTransform * PositionComp.WorldMatrixNormalizedInv;
		MyOrientedBoundingBox myOrientedBoundingBox = MyOrientedBoundingBox.Create((BoundingBox)box, m);
		BoundingBox box2 = PositionComp.LocalAABB;
		if (myOrientedBoundingBox.Contains(ref box2) == ContainmentType.Contains)
		{
			foreach (MySlimBlock block in GetBlocks())
			{
				if (block.FatBlock == null || !block.FatBlock.Closed)
				{
					blocks.Add(block);
				}
			}
			return;
		}
		myOrientedBoundingBox.Center *= GridSizeR;
		myOrientedBoundingBox.HalfExtent *= GridSizeR;
		BoundingBoxD boundingBoxD = box.TransformFast(m);
		Vector3D min = boundingBoxD.Min;
		Vector3D max = boundingBoxD.Max;
		Vector3I value = new Vector3I((int)Math.Round(min.X * (double)GridSizeR), (int)Math.Round(min.Y * (double)GridSizeR), (int)Math.Round(min.Z * (double)GridSizeR));
		Vector3I value2 = new Vector3I((int)Math.Round(max.X * (double)GridSizeR), (int)Math.Round(max.Y * (double)GridSizeR), (int)Math.Round(max.Z * (double)GridSizeR));
		Vector3I value3 = Vector3I.Min(value, value2);
		Vector3I value4 = Vector3I.Max(value, value2);
		value3 = Vector3I.Max(value3, Min);
		value4 = Vector3I.Min(value4, Max);
		if (value3.X > value4.X || value3.Y > value4.Y || value3.Z > value4.Z)
		{
			return;
		}
		Vector3 vector = new Vector3(0.5f);
		BoundingBox box3 = default;
		if ((value4 - value3).Size > m_cubeBlocks.Count)
		{
			foreach (MySlimBlock block2 in GetBlocks())
			{
				if (block2.FatBlock == null || !block2.FatBlock.Closed)
				{
					box3.Min = block2.Min - vector;
					box3.Max = block2.Max + vector;
					if (myOrientedBoundingBox.Intersects(ref box3))
					{
						blocks.Add(block2);
					}
				}
			}
			return;
		}
		if (m_tmpQuerySlimBlocks == null)
		{
			m_tmpQuerySlimBlocks = new HashSet<MySlimBlock>();
		}
		Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref value3, ref value4);
		Vector3I next = vector3I_RangeIterator.Current;
		while (vector3I_RangeIterator.IsValid())
		{
			if (m_cubes != null && m_cubes.TryGetValue(next, out var value5) && value5.CubeBlock != null)
			{
				MySlimBlock cubeBlock = value5.CubeBlock;
				if (!m_tmpQuerySlimBlocks.Contains(cubeBlock))
				{
					box3.Min = cubeBlock.Min - vector;
					box3.Max = cubeBlock.Max + vector;
					if (myOrientedBoundingBox.Intersects(ref box3))
					{
						m_tmpQuerySlimBlocks.Add(cubeBlock);
						blocks.Add(cubeBlock);
					}
				}
			}
			vector3I_RangeIterator.GetNext(out next);
		}
		m_tmpQuerySlimBlocks.Clear();
	}

	public void GetBlocksInsideSpheres(ref BoundingSphereD sphere1, ref BoundingSphereD sphere2, ref BoundingSphereD sphere3, HashSet<MySlimBlock> blocks1, HashSet<MySlimBlock> blocks2, HashSet<MySlimBlock> blocks3, bool respectDeformationRatio, float detectionBlockHalfSize, ref MatrixD invWorldGrid)
	{
		blocks1.Clear();
		blocks2.Clear();
		blocks3.Clear();
		m_processedBlocks.Clear();
		Vector3D.Transform(ref sphere3.Center, ref invWorldGrid, out var result);
		Vector3I vector3I = Vector3I.Round((result - sphere3.Radius) * GridSizeR);
		Vector3I vector3I2 = Vector3I.Round((result + sphere3.Radius) * GridSizeR);
		Vector3 vector = new Vector3(detectionBlockHalfSize);
		BoundingSphereD boundingSphereD = new BoundingSphereD(result, sphere1.Radius);
		BoundingSphereD boundingSphereD2 = new BoundingSphereD(result, sphere2.Radius);
		BoundingSphereD boundingSphereD3 = new BoundingSphereD(result, sphere3.Radius);
		if ((vector3I2.X - vector3I.X) * (vector3I2.Y - vector3I.Y) * (vector3I2.Z - vector3I.Z) < m_cubes.Count)
		{
			Vector3I key = new Vector3I
			{
				X = vector3I.X
			};
			while (key.X <= vector3I2.X)
			{
				key.Y = vector3I.Y;
				while (key.Y <= vector3I2.Y)
				{
					key.Z = vector3I.Z;
					while (key.Z <= vector3I2.Z)
					{
						if (m_cubes.TryGetValue(key, out var value))
						{
							MySlimBlock cubeBlock = value.CubeBlock;
							if (cubeBlock.FatBlock == null || !m_processedBlocks.Contains(cubeBlock.FatBlock))
							{
								m_processedBlocks.Add(cubeBlock.FatBlock);
								if (respectDeformationRatio)
								{
									boundingSphereD.Radius = sphere1.Radius * (double)cubeBlock.DeformationRatio;
									boundingSphereD2.Radius = sphere2.Radius * (double)cubeBlock.DeformationRatio;
									boundingSphereD3.Radius = sphere3.Radius * (double)cubeBlock.DeformationRatio;
								}
								BoundingBox boundingBox = ((cubeBlock.FatBlock == null) ? new BoundingBox(cubeBlock.Position * GridSize - vector, cubeBlock.Position * GridSize + vector) : new BoundingBox(cubeBlock.Min * GridSize - GridSizeHalf, cubeBlock.Max * GridSize + GridSizeHalf));
								if (boundingBox.Intersects(boundingSphereD3))
								{
									if (boundingBox.Intersects(boundingSphereD2))
									{
										if (boundingBox.Intersects(boundingSphereD))
										{
											blocks1.Add(cubeBlock);
										}
										else
										{
											blocks2.Add(cubeBlock);
										}
									}
									else
									{
										blocks3.Add(cubeBlock);
									}
								}
							}
						}
						key.Z++;
					}
					key.Y++;
				}
				key.X++;
			}
		}
		else
		{
			foreach (MyCube value2 in m_cubes.Values)
			{
				MySlimBlock cubeBlock2 = value2.CubeBlock;
				if (cubeBlock2.FatBlock != null && m_processedBlocks.Contains(cubeBlock2.FatBlock))
				{
					continue;
				}
				m_processedBlocks.Add(cubeBlock2.FatBlock);
				if (respectDeformationRatio)
				{
					boundingSphereD.Radius = sphere1.Radius * (double)cubeBlock2.DeformationRatio;
					boundingSphereD2.Radius = sphere2.Radius * (double)cubeBlock2.DeformationRatio;
					boundingSphereD3.Radius = sphere3.Radius * (double)cubeBlock2.DeformationRatio;
				}
				BoundingBox boundingBox2 = ((cubeBlock2.FatBlock == null) ? new BoundingBox(cubeBlock2.Position * GridSize - vector, cubeBlock2.Position * GridSize + vector) : new BoundingBox(cubeBlock2.Min * GridSize - GridSizeHalf, cubeBlock2.Max * GridSize + GridSizeHalf));
				if (!boundingBox2.Intersects(boundingSphereD3))
				{
					continue;
				}
				if (boundingBox2.Intersects(boundingSphereD2))
				{
					if (boundingBox2.Intersects(boundingSphereD))
					{
						blocks1.Add(cubeBlock2);
					}
					else
					{
						blocks2.Add(cubeBlock2);
					}
				}
				else
				{
					blocks3.Add(cubeBlock2);
				}
			}
		}
		m_processedBlocks.Clear();
	}

	internal HashSet<MyCube> RayCastBlocksAll(Vector3D worldStart, Vector3D worldEnd)
	{
		RayCastCells(worldStart, worldEnd, m_cacheRayCastCells);
		HashSet<MyCube> hashSet = new HashSet<MyCube>();
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.ContainsKey(cacheRayCastCell))
			{
				hashSet.Add(m_cubes[cacheRayCastCell]);
			}
		}
		return hashSet;
	}

	internal List<MyCube> RayCastBlocksAllOrdered(Vector3D worldStart, Vector3D worldEnd)
	{
		RayCastCells(worldStart, worldEnd, m_cacheRayCastCells);
		List<MyCube> list = new List<MyCube>();
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.ContainsKey(cacheRayCastCell) && !list.Contains(m_cubes[cacheRayCastCell]))
			{
				list.Add(m_cubes[cacheRayCastCell]);
			}
		}
		return list;
	}

	public Vector3I? RayCastBlocks(Vector3D worldStart, Vector3D worldEnd)
	{
		RayCastCells(worldStart, worldEnd, m_cacheRayCastCells);
		foreach (Vector3I cacheRayCastCell in m_cacheRayCastCells)
		{
			if (m_cubes.ContainsKey(cacheRayCastCell))
			{
				return cacheRayCastCell;
			}
		}
		return null;
	}

	public void RayCastCells(Vector3D worldStart, Vector3D worldEnd, List<Vector3I> outHitPositions, Vector3I? gridSizeInflate = null, bool havokWorld = false, bool clearOutHitPositions = true)
	{
		MatrixD matrix = PositionComp.WorldMatrixNormalizedInv;
		Vector3D.Transform(ref worldStart, ref matrix, out var result);
		Vector3D.Transform(ref worldEnd, ref matrix, out var result2);
		Vector3 gridSizeHalfVector = GridSizeHalfVector;
		result += gridSizeHalfVector;
		result2 += gridSizeHalfVector;
		Vector3I min = Min - Vector3I.One;
		Vector3I max = Max + Vector3I.One;
		if (gridSizeInflate.HasValue)
		{
			min -= gridSizeInflate.Value;
			max += gridSizeInflate.Value;
		}
		if (clearOutHitPositions)
		{
			outHitPositions.Clear();
		}
		MyGridIntersection.Calculate(outHitPositions, GridSize, result, result2, min, max);
	}

	public static void RayCastStaticCells(Vector3D worldStart, Vector3D worldEnd, List<Vector3I> outHitPositions, float gridSize, Vector3I? gridSizeInflate = null, bool havokWorld = false)
	{
		Vector3D lineStart = worldStart;
		Vector3D lineEnd = worldEnd;
		Vector3D vector3D = new Vector3D(gridSize * 0.5f);
		lineStart += vector3D;
		lineEnd += vector3D;
		Vector3I min = -Vector3I.One;
		Vector3I one = Vector3I.One;
		if (gridSizeInflate.HasValue)
		{
			min -= gridSizeInflate.Value;
			one += gridSizeInflate.Value;
		}
		outHitPositions.Clear();
		if (havokWorld)
		{
			MyGridIntersection.CalculateHavok(outHitPositions, gridSize, lineStart, lineEnd, min, one);
		}
		else
		{
			MyGridIntersection.Calculate(outHitPositions, gridSize, lineStart, lineEnd, min, one);
		}
	}

	void IMyGridConnectivityTest.GetConnectedBlocks(Vector3I minI, Vector3I maxI, Dictionary<Vector3I, ConnectivityResult> outOverlappedCubeBlocks)
	{
		Vector3I pos = new Vector3I
		{
			Z = minI.Z
		};
		while (pos.Z <= maxI.Z)
		{
			pos.Y = minI.Y;
			while (pos.Y <= maxI.Y)
			{
				pos.X = minI.X;
				while (pos.X <= maxI.X)
				{
					MySlimBlock cubeBlock = GetCubeBlock(pos);
					if (cubeBlock != null)
					{
						outOverlappedCubeBlocks[cubeBlock.Position] = new ConnectivityResult
						{
							Definition = cubeBlock.BlockDefinition,
							FatBlock = cubeBlock.FatBlock,
							Orientation = cubeBlock.Orientation,
							Position = cubeBlock.Position
						};
					}
					pos.X++;
				}
				pos.Y++;
			}
			pos.Z++;
		}
	}

	private string MakeCustomName()
	{
		StringBuilder stringBuilder = new StringBuilder();
		int m = 10000;
		long num = MyMath.Mod(EntityId, m);
		string text = null;
		if (IsStatic)
		{
			text = MyTexts.GetString(MyCommonTexts.DetailStaticGrid);
		}
		else
		{
			switch (GridSizeEnum)
			{
			case MyCubeSize.Small:
				text = MyTexts.GetString(MyCommonTexts.DetailSmallGrid);
				break;
			case MyCubeSize.Large:
				text = MyTexts.GetString(MyCommonTexts.DetailLargeGrid);
				break;
			}
		}
		stringBuilder.Append(text ?? "Grid").Append(" ").Append(num.ToString());
		return stringBuilder.ToString();
	}

	public void ChangeOwner(MyCubeBlock block, long oldOwner, long newOwner)
	{
		if (MyFakes.ENABLE_TERMINAL_PROPERTIES)
		{
			m_ownershipManager.ChangeBlockOwnership(block, oldOwner, newOwner);
		}
	}

	public void RecalculateOwners()
	{
		if (MyFakes.ENABLE_TERMINAL_PROPERTIES)
		{
			m_ownershipManager.RecalculateOwnersThreadSafe();
		}
	}

	public void UpdateOwnership(long ownerId, bool isFunctional)
	{
		if (MyFakes.ENABLE_TERMINAL_PROPERTIES)
		{
			m_ownershipManager.UpdateOnFunctionalChange(ownerId, isFunctional);
		}
	}

	public override void Teleport(MatrixD worldMatrix, object source = null, bool ignoreAssert = false)
	{
		Dictionary<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> dictionary = new Dictionary<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>>();
		Dictionary<MyCubeGrid, Tuple<Vector3, Vector3>> dictionary2 = new Dictionary<MyCubeGrid, Tuple<Vector3, Vector3>>();
		HashSet<VRage.ModAPI.IMyEntity> hashSet = new HashSet<VRage.ModAPI.IMyEntity>();
		MyHashSetDictionary<MyCubeGrid, VRage.ModAPI.IMyEntity> myHashSetDictionary = new MyHashSetDictionary<MyCubeGrid, VRage.ModAPI.IMyEntity>();
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in MyCubeGridGroups.Static.Physical.GetGroup(this).Nodes)
		{
			HashSet<VRage.ModAPI.IMyEntity> hashSet2 = new HashSet<VRage.ModAPI.IMyEntity>();
			node.NodeData.Hierarchy.GetChildrenRecursive(hashSet2);
			foreach (VRage.ModAPI.IMyEntity item in hashSet2)
			{
				if (item is MyCubeBlock myCubeBlock)
				{
					myCubeBlock.OnTeleport();
				}
			}
		}
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node2 in MyCubeGridGroups.Static.Physical.GetGroup(this).Nodes)
		{
			HashSet<VRage.ModAPI.IMyEntity> hashSet3 = new HashSet<VRage.ModAPI.IMyEntity>();
			hashSet3.Add(node2.NodeData);
			node2.NodeData.Hierarchy.GetChildrenRecursive(hashSet3);
			foreach (VRage.ModAPI.IMyEntity item2 in hashSet3)
			{
				if (item2.Physics == null)
				{
					continue;
				}
				foreach (HkConstraint constraint in ((MyPhysicsBody)item2.Physics).Constraints)
				{
					VRage.ModAPI.IMyEntity entity = constraint.RigidBodyA.GetEntity(0u);
					VRage.ModAPI.IMyEntity entity2 = constraint.RigidBodyB.GetEntity(0u);
					VRage.ModAPI.IMyEntity myEntity = ((item2 == entity) ? entity2 : entity);
					if (!hashSet3.Contains(myEntity) && myEntity != null)
					{
						myHashSetDictionary.Add(node2.NodeData, myEntity);
					}
				}
			}
			dictionary.Add(node2.NodeData, hashSet3);
		}
		foreach (KeyValuePair<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> item3 in dictionary)
		{
			foreach (KeyValuePair<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> item4 in dictionary)
			{
				if (myHashSetDictionary.TryGet(item3.Key, out var list))
				{
					list.Remove(item4.Key);
					if (list.Count == 0)
					{
						myHashSetDictionary.Remove(item3.Key);
					}
				}
			}
		}
		foreach (KeyValuePair<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> item5 in dictionary.Reverse())
		{
			if (item5.Key.Physics == null)
			{
				continue;
			}
			dictionary2[item5.Key] = new Tuple<Vector3, Vector3>(item5.Key.Physics.LinearVelocity, item5.Key.Physics.AngularVelocity);
			foreach (VRage.ModAPI.IMyEntity item6 in item5.Value.Reverse())
			{
				if (item6.Physics != null && item6.Physics is MyPhysicsBody)
				{
					if (item6.Physics.Enabled)
					{
						item6.Physics.Enabled = false;
					}
					else
					{
						hashSet.Add(item6);
					}
				}
			}
		}
		Vector3D vector3D = worldMatrix.Translation - PositionComp.GetPosition();
		foreach (KeyValuePair<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> item7 in dictionary)
		{
			MatrixD worldMatrix2 = item7.Key.PositionComp.WorldMatrixRef;
			worldMatrix2.Translation += vector3D;
			item7.Key.PositionComp.SetWorldMatrix(ref worldMatrix2, source, forceUpdate: false, updateChildren: true, updateLocal: true, skipTeleportCheck: true);
			if (!myHashSetDictionary.TryGet(item7.Key, out var list2))
			{
				continue;
			}
			foreach (VRage.ModAPI.IMyEntity item8 in list2)
			{
				MatrixD worldMatrix3 = item8.PositionComp.WorldMatrixRef;
				worldMatrix3.Translation += vector3D;
				item8.PositionComp.SetWorldMatrix(ref worldMatrix3, source, forceUpdate: false, updateChildren: true, updateLocal: true, skipTeleportCheck: true);
			}
		}
		m_tmpReinsertBodies.Clear();
		foreach (KeyValuePair<MyCubeGrid, HashSet<VRage.ModAPI.IMyEntity>> item9 in dictionary)
		{
			if (item9.Key.Physics == null)
			{
				continue;
			}
			Tuple<Vector3, Vector3> tuple = dictionary2[item9.Key];
			foreach (VRage.ModAPI.IMyEntity item10 in item9.Value)
			{
				if (item10.Physics is MyPhysicsBody myPhysicsBody && !hashSet.Contains(item10))
				{
					myPhysicsBody.LinearVelocity = tuple.Item1;
					myPhysicsBody.AngularVelocity = tuple.Item2;
					m_tmpReinsertBodies.Add(myPhysicsBody);
				}
			}
		}
		MyPhysics.ReinsertBodiesBatched(m_tmpReinsertBodies);
		m_tmpReinsertBodies.Clear();
	}

	public bool CanBeTeleported(MyGridJumpDriveSystem jumpingSystem, out MyGridJumpDriveSystem.MyJumpFailReason reason)
	{
		reason = MyGridJumpDriveSystem.MyJumpFailReason.None;
		if (MyFixedGrids.IsRooted(this))
		{
			reason = MyGridJumpDriveSystem.MyJumpFailReason.Static;
			return false;
		}
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in MyCubeGridGroups.Static.Physical.GetGroup(this).Nodes)
		{
			if (node.NodeData.Physics != null)
			{
				if (node.NodeData.IsStatic)
				{
					reason = MyGridJumpDriveSystem.MyJumpFailReason.Locked;
					return false;
				}
				if (MyFixedGrids.IsRooted(node.NodeData))
				{
					reason = MyGridJumpDriveSystem.MyJumpFailReason.Static;
					return false;
				}
				if (node.NodeData.GridSystems.JumpSystem.IsJumping && node.NodeData.GridSystems.JumpSystem != jumpingSystem)
				{
					reason = MyGridJumpDriveSystem.MyJumpFailReason.AlreadyJumping;
					return false;
				}
			}
		}
		return true;
	}

	public BoundingBoxD GetPhysicalGroupAABB()
	{
		if (MarkedForClose)
		{
			return BoundingBoxD.CreateInvalid();
		}
		BoundingBoxD worldAABB = PositionComp.WorldAABB;
		MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group obj = MyCubeGridGroups.Static.Physical.GetGroup(this);
		if (obj == null)
		{
			return worldAABB;
		}
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in obj.Nodes)
		{
			if (node.NodeData.PositionComp != null)
			{
				worldAABB.Include(node.NodeData.PositionComp.WorldAABB);
			}
		}
		return worldAABB;
	}

	public void OnIntegrityChanged(MySlimBlock block, bool handWelded)
	{
		NotifyBlockIntegrityChanged(block, handWelded);
	}

	public void PasteBlocksToGrid(List<MyObjectBuilder_CubeGrid> gridsToMerge, long inventoryEntityId, bool instantBuild, [VRage.Serialization.Nullable] List<ulong> clientDLCIDs = null)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.PasteBlocksToGridServer_Implementation, gridsToMerge, inventoryEntityId, instantBuild, clientDLCIDs);
	}

	[Event(null, 9169)]
	[Reliable]
	[Server]
	private void PasteBlocksToGridServer_Implementation(List<MyObjectBuilder_CubeGrid> gridsToMerge, long inventoryEntityId, bool instantBuild, [VRage.Serialization.Nullable] List<ulong> clientDLCIDs)
	{
		if (!MyEventContext.Current.IsLocallyInvoked && !MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value))
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
			return;
		}
		bool flag = MyEventContext.Current.IsLocallyInvoked || MySession.Static.HasPlayerCreativeRights(MyEventContext.Current.Sender.Value);
		MySessionComponentDLC component = MySession.Static.GetComponent<MySessionComponentDLC>();
		MySessionComponentGameInventory component2 = MySession.Static.GetComponent<MySessionComponentGameInventory>();
		MyEntities.RemapObjectBuilderCollection(gridsToMerge);
		EndpointId sender = MyEventContext.Current.Sender;
		MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = gridsToMerge[0];
		int num = 0;
		while (num < gridsToMerge[0].CubeBlocks.Count)
		{
			MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = myObjectBuilder_CubeGrid.CubeBlocks[num];
			myObjectBuilder_CubeBlock.SkinSubtypeId = component2.ValidateItem(MyStringHash.GetOrCompute(myObjectBuilder_CubeBlock.SkinSubtypeId), sender.Value).String;
			bool flag2 = component2.HasItemWithDefinitionCheck(myObjectBuilder_CubeBlock.SubtypeId, MyEventContext.Current.Sender.Value, MyGameInventoryItemSlot.Block);
			MyDefinitionBase definition = MyDefinitionManager.Static.GetDefinition(new MyDefinitionId(myObjectBuilder_CubeBlock.TypeId, myObjectBuilder_CubeBlock.SubtypeId));
			bool flag3 = component.HasDefinitionDLC(new MyDefinitionId(myObjectBuilder_CubeBlock.TypeId, myObjectBuilder_CubeBlock.SubtypeId), MyEventContext.Current.Sender.Value);
			bool flag4 = component.ContainsRequiredDLC(definition, clientDLCIDs);
			if (!(flag3 & flag4 & flag2))
			{
				myObjectBuilder_CubeGrid.CubeBlocks.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
		if (myObjectBuilder_CubeGrid.CubeBlocks.Count == 0)
		{
			if (MyEventContext.Current.IsLocallyInvoked)
			{
				ShowMessageGridsRemovedWhilePastingInternal();
				return;
			}
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => ShowMessageGridsRemovedWhilePasting, MyEventContext.Current.Sender);
			return;
		}
		MatrixI arg = PasteBlocksServer(gridsToMerge);
		if (!(flag & instantBuild) && MyEntities.TryGetEntityById(inventoryEntityId, out var entity) && entity != null)
		{
			MyInventoryBase builderInventory = MyCubeBuilder.BuildComponent.GetBuilderInventory(entity);
			if (builderInventory != null)
			{
				MyGridClipboard.CalculateItemRequirements(gridsToMerge, m_buildComponents);
				foreach (KeyValuePair<MyDefinitionId, int> totalMaterial in m_buildComponents.TotalMaterials)
				{
					builderInventory.RemoveItemsOfType(totalMaterial.Value, totalMaterial.Key);
				}
			}
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.PasteBlocksToGridClient_Implementation, gridsToMerge[0], arg);
		MyMultiplayer.GetReplicationServer()?.ResendMissingReplicableChildren(this);
	}

	[Event(null, 9238)]
	[Reliable]
	[Broadcast]
	private void PasteBlocksToGridClient_Implementation(MyObjectBuilder_CubeGrid gridToMerge, MatrixI mergeTransform)
	{
		PasteBlocksClient(gridToMerge, mergeTransform);
	}

	private void PasteBlocksClient(MyObjectBuilder_CubeGrid gridToMerge, MatrixI mergeTransform)
	{
		if (MyEntities.CreateFromObjectBuilder(gridToMerge, fadeIn: false) is MyCubeGrid myCubeGrid)
		{
			MyEntities.Add(myCubeGrid);
			MergeGridInternal(myCubeGrid, ref mergeTransform);
		}
	}

	private MatrixI PasteBlocksServer(List<MyObjectBuilder_CubeGrid> gridsToMerge)
	{
		MyCubeGrid myCubeGrid = null;
		foreach (MyObjectBuilder_CubeGrid item in gridsToMerge)
		{
			if (MyEntities.CreateFromObjectBuilder(item, fadeIn: false) is MyCubeGrid myCubeGrid2)
			{
				if (myCubeGrid == null)
				{
					myCubeGrid = myCubeGrid2;
				}
				MyEntities.Add(myCubeGrid2);
			}
		}
		if (myCubeGrid != null)
		{
			MatrixI transform = CalculateMergeTransform(myCubeGrid, WorldToGridInteger(myCubeGrid.PositionComp.GetPosition()));
			MergeGridInternal(myCubeGrid, ref transform, disableBlockGenerators: false);
			return transform;
		}
		return default;
	}

	public static bool CanPasteGrid()
	{
		return MySession.Static.IsCopyPastingEnabled;
	}

	public MyCubeGrid GetBiggestGridInGroup()
	{
		MyCubeGrid result = this;
		double num = 0.0;
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in MyCubeGridGroups.Static.Physical.GetGroup(this).Nodes)
		{
			double volume = node.NodeData.PositionComp.WorldAABB.Size.Volume;
			if (volume > num)
			{
				num = volume;
				result = node.NodeData;
			}
		}
		return result;
	}

	public static bool IsGridInCompleteState(MyCubeGrid grid)
	{
		foreach (MySlimBlock cubeBlock in grid.CubeBlocks)
		{
			if (!cubeBlock.IsFullIntegrity || cubeBlock.BuildLevelRatio != 1f)
			{
				return false;
			}
		}
		return true;
	}

	public bool WillRemoveBlockSplitGrid(MySlimBlock testBlock)
	{
		return m_disconnectHelper.TryDisconnect(testBlock);
	}

	public MySlimBlock GetTargetedBlock(Vector3D position)
	{
		FixTargetCube(out var cube, (Vector3)Vector3D.Transform(position, PositionComp.WorldMatrixNormalizedInv) * GridSizeR);
		return GetCubeBlock(cube);
	}

	public MySlimBlock GetTargetedBlockLite(Vector3D position)
	{
		FixTargetCubeLite(out var cube, Vector3D.Transform(position, PositionComp.WorldMatrixNormalizedInv) * GridSizeR);
		return GetCubeBlock(cube);
	}

	public void SendGridCloseRequest()
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnGridClosedRequest);
	}

	[Event(null, 9345)]
	[Reliable]
	[Client]
	private void StationClosingDenied()
	{
		MyScreenManager.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MySpaceTexts.Economy_CantRemoveStation_Caption), messageText: MyTexts.Get(MySpaceTexts.Economy_CantRemoveStation_Text), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: null, timeoutInMiliseconds: 0, focusedResult: MyGuiScreenMessageBox.ResultEnum.YES, canHideOthers: false));
	}

	[Event(null, 9355)]
	[Reliable]
	[Server]
	private void OnGridClosedRequest()
	{
		MyLog.Default.WriteLineAndConsole("Closing grid request by user: " + MyEventContext.Current.Sender);
		ulong value = MyEventContext.Current.Sender.Value;
		if (!MyEventContext.Current.IsLocallyInvoked && !MySession.Static.HasPlayerCreativeRights(value))
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(value);
			return;
		}
		MySessionComponentEconomy component = MySession.Static.GetComponent<MySessionComponentEconomy>();
		if (component != null && component.IsGridStation(EntityId))
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid s) => s.StationClosingDenied, MyEventContext.Current.Sender);
			return;
		}
		long num = MySession.Static.Players.TryGetIdentityId(value);
		bool flag = false;
		bool flag2 = false;
		IMyFaction myFaction = MySession.Static.Factions.TryGetPlayerFaction(num);
		if (myFaction != null)
		{
			flag2 = myFaction.IsLeader(num);
		}
		if (MySession.Static.IsUserSpaceMaster(value))
		{
			flag = true;
		}
		else if (BigOwners.Count != 0)
		{
			foreach (long bigOwner in BigOwners)
			{
				if (bigOwner == num)
				{
					flag = true;
					break;
				}
				if (MySession.Static.Players.TryGetIdentity(bigOwner) != null && flag2)
				{
					IMyFaction myFaction2 = MySession.Static.Factions.TryGetPlayerFaction(bigOwner);
					if (myFaction2 != null && myFaction.FactionId == myFaction2.FactionId)
					{
						flag = true;
						break;
					}
				}
			}
		}
		else
		{
			flag = true;
		}
		if (flag)
		{
			MyLog.Default.Info($"OnGridClosedRequest removed entity '{Name}:{DisplayName}' with entity id '{EntityId}'");
			if (!MarkedForClose)
			{
				Close();
			}
		}
	}

	[Event(null, 9698)]
	[Reliable]
	[Server]
	public static void TryPasteGrid_Implementation(MyPasteGridParameters parameters)
	{
		MyLog.Default.WriteLineAndConsole("Pasting grid request by user: " + MyEventContext.Current.Sender);
		if (!MyEventContext.Current.IsLocallyInvoked && !MySession.Static.IsCopyPastingEnabledForUser(MyEventContext.Current.Sender.Value))
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
			return;
		}
		bool shouldRemoveScripts = !MySession.Static.IsUserScripter(MyEventContext.Current.Sender.Value);
		Vector3D? offset = null;
		if (parameters.Offset.Use && parameters.Offset.RelativeToEntity)
		{
			if (!MyEntityIdentifier.TryGetEntity(parameters.Offset.SpawnerId, out var entity))
			{
				return;
			}
			offset = (entity as MyEntity).WorldMatrix.Translation - parameters.Offset.OriginalSpawnPoint;
		}
		MyEntities.RemapObjectBuilderCollection(parameters.Entities);
		CleanCubeGridsBeforePaste(parameters.Entities);
		PasteGridData pasteGridData = new PasteGridData(parameters.Entities, parameters.DetectDisconnects, parameters.ObjectVelocity, parameters.InstantBuild, shouldRemoveScripts, MyEventContext.Current.Sender, MyEventContext.Current.IsLocallyInvoked, offset, parameters.ClientsideDLCs);
		pasteGridData.OnPasteFinished = parameters.OnPasteFinished;
		pasteGridData.SkipDlcAndSkinChecks = parameters.SkipDlcAndSkinChecks;
		if (MySandboxGame.Config.SyncRendering)
		{
			MyEntityIdentifier.PrepareSwapData();
			MyEntityIdentifier.SwapPerThreadData();
		}
		Parallel.Start(TryPasteGrid_ImplementationInternal, OnPasteCompleted, pasteGridData);
		if (MySandboxGame.Config.SyncRendering)
		{
			MyEntityIdentifier.ClearSwapDataAndRestore();
		}
	}

	internal static void CleanCubeGridsBeforePaste(List<MyObjectBuilder_CubeGrid> grids)
	{
		foreach (MyObjectBuilder_CubeGrid grid in grids)
		{
			grid.SetupForGridPaste();
		}
	}

	internal static void CleanCubeGridsBeforeSetupForProjector(List<MyObjectBuilder_CubeGrid> grids)
	{
		foreach (MyObjectBuilder_CubeGrid grid in grids)
		{
			grid.SetupForProjector();
		}
	}

	private static void TryPasteGrid_ImplementationInternal(WorkData workData)
	{
		if (!(workData is PasteGridData pasteGridData))
		{
			workData.FlagAsFailed();
		}
		else
		{
			pasteGridData.TryPasteGrid();
		}
	}

	private static void OnPasteCompleted(WorkData workData)
	{
		if (!(workData is PasteGridData pasteGridData))
		{
			workData.FlagAsFailed();
		}
		else
		{
			pasteGridData.Callback();
		}
	}

	[Event(null, 9785)]
	[Reliable]
	[Client]
	public static void ShowPasteFailedOperation()
	{
		MyHud.Notifications.Add(MyNotificationSingletons.PasteFailed);
	}

	[Event(null, 9791)]
	[Reliable]
	[Client]
	public static void SendHudNotificationAfterPaste()
	{
		MyHud.PopRotatingWheelVisible();
	}

	internal static void RelocateGrids(List<MyObjectBuilder_CubeGrid> cubegrids, MatrixD worldMatrix0)
	{
		MatrixD m = cubegrids[0].PositionAndOrientation.Value.GetMatrix();
		Matrix matrix = Matrix.Invert(m) * worldMatrix0.GetOrientation();
		for (int i = 0; i < cubegrids.Count; i++)
		{
			if (cubegrids[i].PositionAndOrientation.HasValue)
			{
				MatrixD matrix2 = cubegrids[i].PositionAndOrientation.Value.GetMatrix();
				Vector3 vector = Vector3.TransformNormal(matrix2.Translation - m.Translation, matrix);
				matrix2 *= matrix;
				Vector3D translation = worldMatrix0.Translation + vector;
				matrix2.Translation = Vector3D.Zero;
				matrix2 = MatrixD.Orthogonalize(matrix2);
				matrix2.Translation = translation;
				cubegrids[i].PositionAndOrientation = new MyPositionAndOrientation(ref matrix2);
			}
		}
	}

	private static void ChangeOwnership(long inventoryEntityId, MyCubeGrid grid)
	{
		if (MyEntities.TryGetEntityById(inventoryEntityId, out var entity) && entity != null && entity is MyCharacter myCharacter)
		{
			grid.ChangeGridOwner(myCharacter.ControllerInfo.Controller.Player.Identity.IdentityId, MyOwnershipShareModeEnum.Faction);
		}
	}

	private static void AfterPaste(List<MyCubeGrid> grids, Vector3 objectVelocity, bool detectDisconnects)
	{
		float num = Math.Min(MyGridPhysics.SmallShipMaxLinearVelocity(), MyGridPhysics.LargeShipMaxLinearVelocity()) - 10f;
		if (objectVelocity.LengthSquared() > num * num)
		{
			objectVelocity.Normalize();
			objectVelocity *= num;
		}
		foreach (MyCubeGrid grid in grids)
		{
			if (grid.IsStatic)
			{
				grid.TestDynamic = MyTestDynamicReason.GridCopied;
			}
			MyEntities.Add(grid);
			if (grid.Physics != null)
			{
				if (!grid.IsStatic)
				{
					grid.Physics.LinearVelocity = objectVelocity;
				}
				if (!grid.IsStatic && MySession.Static.ControlledEntity != null && MySession.Static.ControlledEntity.Entity.Physics != null && MySession.Static.ControlledEntity != null)
				{
					grid.Physics.AngularVelocity = MySession.Static.ControlledEntity.Entity.Physics.AngularVelocity;
				}
			}
			if (detectDisconnects)
			{
				grid.DetectDisconnectsAfterFrame();
			}
			if (grid.IsStatic)
			{
				foreach (MySlimBlock cubeBlock in grid.CubeBlocks)
				{
					if (grid.DetectMerge(cubeBlock, null, null, newGrid: true) != null)
					{
						break;
					}
				}
			}
			if (MyVisualScriptLogicProvider.GridSpawned != null)
			{
				MyVisualScriptLogicProvider.GridSpawned(grid.Name);
			}
		}
		MatrixD tranform = grids[0].PositionComp.WorldMatrixRef;
		bool flag = MyCoordinateSystem.Static.IsLocalCoordSysExist(ref tranform, grids[0].GridSize);
		if (grids[0].GridSizeEnum == MyCubeSize.Large)
		{
			if (flag)
			{
				MyCoordinateSystem.Static.RegisterCubeGrid(grids[0]);
			}
			else
			{
				MyCoordinateSystem.Static.CreateCoordSys(grids[0], MyClipboardComponent.ClipboardDefinition.PastingSettings.StaticGridAlignToCenter, sync: true);
			}
		}
	}

	public void RecalculateGravity()
	{
		Vector3D worldPoint = ((Physics == null || !(Physics.RigidBody != null)) ? PositionComp.GetPosition() : Physics.CenterOfMassWorld);
		Vector3 vector = MyGravityProviderSystem.CalculateNaturalGravityInPoint(worldPoint);
		if (vector != m_gravity)
		{
			m_gravity = vector;
			OnNaturalGravityChanged.InvokeIfNotNull(this);
		}
	}

	public void ActivatePhysics()
	{
		if (MyEntities.IsAsyncUpdateInProgress)
		{
			MyEntities.InvokeLater(ActivatePhysics);
		}
		else if (Physics != null && Physics.Enabled)
		{
			Physics.RigidBody.Activate();
			if (Physics.RigidBody2 != null)
			{
				Physics.RigidBody2.Activate();
			}
		}
	}

	[Event(null, 9946)]
	[Reliable]
	[Broadcast]
	private void OnBonesReceived(int segmentsCount, List<byte> boneByteList)
	{
		byte[] data = boneByteList.ToArray();
		int dataIndex = 0;
		Vector3I cubeDirty = default;
		for (int i = 0; i < segmentsCount; i++)
		{
			Skeleton.DeserializePart(GridSize, data, ref dataIndex, out var minBone, out var maxBone);
			Vector3I cube = Vector3I.Zero;
			Vector3I cube2 = Vector3I.Zero;
			Skeleton.Wrap(ref cube, ref minBone);
			Skeleton.Wrap(ref cube2, ref maxBone);
			cube -= Vector3I.One;
			cube2 += Vector3I.One;
			cubeDirty.X = cube.X;
			while (cubeDirty.X <= cube2.X)
			{
				cubeDirty.Y = cube.Y;
				while (cubeDirty.Y <= cube2.Y)
				{
					cubeDirty.Z = cube.Z;
					while (cubeDirty.Z <= cube2.Z)
					{
						SetCubeDirty(cubeDirty);
						cubeDirty.Z++;
					}
					cubeDirty.Y++;
				}
				cubeDirty.X++;
			}
		}
	}

	[Event(null, 9980)]
	[Reliable]
	[Broadcast]
	private void OnBonesMultiplied(Vector3I blockLocation, float multiplier)
	{
		MySlimBlock cubeBlock = GetCubeBlock(blockLocation);
		if (cubeBlock != null)
		{
			MultiplyBlockSkeleton(cubeBlock, multiplier);
		}
	}

	public void SendReflectorState(MyMultipleEnabledEnum value)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.RelfectorStateRecived, value);
	}

	[Event(null, 9996)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	[Broadcast]
	private void RelfectorStateRecived(MyMultipleEnabledEnum value)
	{
		GridSystems.ReflectorLightSystem.ReflectorStateChanged(value);
	}

	public void SendIntegrityChanged(MySlimBlock mySlimBlock, MyIntegrityChangeEnum integrityChangeType, long toolOwner)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BlockIntegrityChanged, mySlimBlock.Position, mySlimBlock.BuildIntegrity, mySlimBlock.Integrity, integrityChangeType, toolOwner);
	}

	public void SendStockpileChanged(MySlimBlock mySlimBlock, List<MyStockpileItem> list)
	{
		if (list.Count > 0)
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.BlockStockpileChanged, mySlimBlock.Position, list);
		}
	}

	public void RequestFillStockpile(Vector3I blockPosition, MyInventory fromInventory)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnStockpileFillRequest, blockPosition, fromInventory.Owner.EntityId, fromInventory.InventoryIdx);
	}

	[Event(null, 10020)]
	[Reliable]
	[Server(ValidationType.Access)]
	private void OnStockpileFillRequest(Vector3I blockPosition, long ownerEntityId, byte inventoryIndex)
	{
		if (!MyEventContext.Current.IsLocallyInvoked)
		{
			MyPlayer playerById = MySession.Static.Players.GetPlayerById(new MyPlayer.PlayerId(MyEventContext.Current.Sender.Value));
			if (playerById?.Character == null || playerById.Character.EntityId != ownerEntityId || playerById.Controller?.ControlledEntity != playerById.Character)
			{
				return;
			}
		}
		MySlimBlock cubeBlock = GetCubeBlock(blockPosition);
		if (cubeBlock != null)
		{
			MyEntity entity = null;
			if (MyEntities.TryGetEntityById(ownerEntityId, out entity))
			{
				MyInventory inventory = ((entity != null && entity.HasInventory) ? entity : null).GetInventory(inventoryIndex);
				cubeBlock.MoveItemsToConstructionStockpile(inventory);
			}
		}
	}

	public void ChangePowerProducerState(MyMultipleEnabledEnum enabledState, bool localGridOnly = false)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnPowerProducerStateRequest, enabledState, localGridOnly);
	}

	[Event(null, 10055)]
	[Reliable]
	[Server]
	[Broadcast]
	private void OnPowerProducerStateRequest(MyMultipleEnabledEnum enabledState, bool localGridOnly = false)
	{
		long identityId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
		ChangePowerProducerStateInternal(enabledState, identityId, localGridOnly);
	}

	public void ChangePowerProducerStateInternal(MyMultipleEnabledEnum enabledState, long identityId, bool localGridOnly = false)
	{
		GridSystems.SyncObject_PowerProducerStateChanged(enabledState, identityId, localGridOnly);
		if (!localGridOnly && (enabledState == MyMultipleEnabledEnum.AllDisabled || enabledState == MyMultipleEnabledEnum.AllEnabled))
		{
			m_isPowerSwitchOn.SetLocalValue(enabledState == MyMultipleEnabledEnum.AllEnabled);
		}
	}

	public void RequestConversionToShip(Action result)
	{
		m_convertToShipResult = result;
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnConvertedToShipRequest, MyTestDynamicReason.ConvertToShip);
	}

	public void RequestConversionToStation()
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnConvertedToStationRequest);
	}

	private bool HasConversionRights(ulong steamId)
	{
		long item = MySession.Static.Players.TryGetIdentityId(steamId);
		if (!BigOwners.Contains(item))
		{
			if (MySession.Static.IsUserSpaceMaster(steamId))
			{
				return MySession.Static.CreativeToolsEnabled(steamId);
			}
			return false;
		}
		return true;
	}

	[Event(null, 10088)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.BigOwnerSpaceMaster)]
	private void OnConvertedToShipRequest(MyTestDynamicReason reason)
	{
		if ((MyEventContext.Current.IsLocallyInvoked || HasConversionRights(MyEventContext.Current.Sender.Value)) && !TryConvertToDynamic(reason))
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnConvertToShipFailed, MyEventContext.Current.Sender);
		}
	}

	private bool TryConvertToDynamic(MyTestDynamicReason reason)
	{
		if (!IsStatic || Physics == null || BlocksCount == 0 || ShouldBeStatic(this, reason, reason != MyTestDynamicReason.ConvertToShip))
		{
			return false;
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnConvertToDynamic);
		return true;
	}

	[Event(null, 10108)]
	[Reliable]
	[Client]
	private void OnConvertToShipFailed()
	{
		if (m_convertToShipResult != null)
		{
			m_convertToShipResult();
		}
		m_convertToShipResult = null;
	}

	[Event(null, 10116)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.BigOwnerSpaceMaster)]
	public void OnConvertedToStationRequest()
	{
		if ((MyEventContext.Current.IsLocallyInvoked || HasConversionRights(MyEventContext.Current.Sender.Value)) && !IsStatic && MySessionComponentSafeZones.IsActionAllowed(this, MySafeZoneAction.ConvertToStation, 0L, MyEventContext.Current.Sender.Value))
		{
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.ConvertToStatic);
		}
	}

	public void ChangeOwnerRequest(MyCubeGrid grid, MyCubeBlock block, long playerId, MyOwnershipShareModeEnum shareMode)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnChangeOwnerRequest, block.EntityId, playerId, shareMode);
	}

	[Event(null, 10138)]
	[Reliable]
	[Server(ValidationType.Access)]
	private void OnChangeOwnerRequest(long blockId, long owner, MyOwnershipShareModeEnum shareMode)
	{
		MyCubeBlock entity = null;
		if (!MyEntities.TryGetEntityById(blockId, out entity, false))
		{
			return;
		}
		if (Sandbox.Engine.Platform.Game.IsDedicated && MyEventContext.Current.Sender.Value != Sync.ServerId)
		{
			long num = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
			MyLog.Default.WriteLine($"User {num} is trying to change ownership.");
			return;
		}
		MyEntityOwnershipComponent myEntityOwnershipComponent = entity.Components.Get<MyEntityOwnershipComponent>();
		if (Sync.IsServer && entity.IDModule != null && (entity.IDModule.Owner == 0L || entity.IDModule.Owner == owner || owner == 0L))
		{
			OnChangeOwner(blockId, owner, shareMode);
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnChangeOwner, blockId, owner, shareMode);
			return;
		}
		if (Sync.IsServer && myEntityOwnershipComponent != null && (myEntityOwnershipComponent.OwnerId == 0L || myEntityOwnershipComponent.OwnerId == owner || owner == 0L))
		{
			OnChangeOwner(blockId, owner, shareMode);
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnChangeOwner, blockId, owner, shareMode);
			return;
		}
		bool flag = entity.BlockDefinition.ContainsComputer();
		if (entity.UseObjectsComponent != null)
		{
			flag = flag || entity.UseObjectsComponent.GetDetectors("ownership").Count > 0;
		}
	}

	[Event(null, 10175)]
	[Reliable]
	[Broadcast]
	private void OnChangeOwner(long blockId, long owner, MyOwnershipShareModeEnum shareMode)
	{
		MyCubeBlock entity = null;
		if (MyEntities.TryGetEntityById(blockId, out entity, false))
		{
			entity.ChangeOwner(owner, shareMode);
		}
	}

	private void HandBrakeChanged()
	{
		GridSystems.WheelSystem.HandBrake = m_handBrakeSync;
	}

	private void SetHandbrakeInternal(bool v)
	{
		m_handBrakeSync.Value = v;
		GridSystems.WheelSystem.HandBrake = v;
	}

	private void SetParkedStateInternal(bool v)
	{
		m_handBrakeSync.Value = v;
		GridSystems.WheelSystem.HandBrake = v;
		GridSystems.LandingSystem.Switch(v, forceSwitch: false);
		GridSystems.ConveyorSystem.ToggleConnectors(v, forceToggle: false);
	}

	[Event(null, 10206)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	public void ToggleHandbrakeRequest()
	{
		bool isParked = GridSystems.WheelSystem.IsParked;
		bool num = GridSystems.ControlSystem != null && (GridSystems.ControlSystem.IsLocallyControlled || (GridSystems.ControlSystem.GetShipController()?.ControllableEntity is MyCockpit myCockpit && myCockpit?.Pilot?.GetClientIdentity().SteamId == MyEventContext.Current.Sender.Value));
		SetHandbrakeInternal(!isParked);
		bool isParked2 = GridSystems.WheelSystem.IsParked;
		HandbrakeToggleResult arg = (isParked ? HandbrakeToggleResult.RELEASED : (isParked2 ? HandbrakeToggleResult.ENGAGED_SUCCESSFULLY : HandbrakeToggleResult.FAILED_TO_ENGAGE));
		if (num)
		{
			string arg2 = GridSystems.ConveyorSystem.HudMessageCustom ?? string.Empty;
			GridSystems.ConveyorSystem.HudMessageCustom = string.Empty;
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.ReceiveHandbrakeRequestResult, arg, arg2, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 10227)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	public void SetHandbrakeRequest(bool enable)
	{
		if (GridSystems.WheelSystem.IsParked != enable)
		{
			ToggleHandbrakeRequest();
		}
	}

	[Event(null, 10236)]
	[Reliable]
	[Client]
	public void ReceiveHandbrakeRequestResult(HandbrakeToggleResult result, string message)
	{
		MyStringId myStringId = MyStringId.NullOrEmpty;
		switch (result)
		{
		case HandbrakeToggleResult.FAILED_TO_ENGAGE:
			myStringId = MySpaceTexts.NotificationHandbrakeFailedToEngage;
			break;
		case HandbrakeToggleResult.RELEASED:
			myStringId = MySpaceTexts.NotificationHandbrakeOff;
			break;
		case HandbrakeToggleResult.ENGAGED_SUCCESSFULLY:
			myStringId = MySpaceTexts.NotificationHandbrakeOn;
			break;
		}
		if (myStringId != MyStringId.NullOrEmpty)
		{
			MyHud.Notifications.Add(new MyHudNotification(myStringId));
		}
		if (!string.IsNullOrEmpty(message))
		{
			MyHudNotification myHudNotification = new MyHudNotification(MySpaceTexts.Format_OneParameter);
			myHudNotification.SetTextFormatArguments(message);
			MyHud.Notifications.Add(myHudNotification);
		}
	}

	[Event(null, 10269)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	public void ToggleParkStateRequest()
	{
		bool isParked = IsParked;
		bool num = GridSystems.ControlSystem != null && (GridSystems.ControlSystem.IsLocallyControlled || (GridSystems.ControlSystem.GetShipController()?.ControllableEntity is MyCockpit myCockpit && myCockpit?.Pilot?.GetClientIdentity().SteamId == MyEventContext.Current.Sender.Value));
		SetParkedStateInternal(!IsParked);
		bool isParked2 = IsParked;
		HandbrakeToggleResult arg = (isParked ? HandbrakeToggleResult.RELEASED : (isParked2 ? HandbrakeToggleResult.ENGAGED_SUCCESSFULLY : HandbrakeToggleResult.FAILED_TO_ENGAGE));
		if (num)
		{
			string arg2 = GridSystems.ConveyorSystem.HudMessageCustom ?? string.Empty;
			GridSystems.ConveyorSystem.HudMessageCustom = string.Empty;
			MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.ReceiveParkRequestResult, arg, arg2, MyEventContext.Current.Sender);
		}
	}

	[Event(null, 10290)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	public void SetParkStateRequest(bool park)
	{
		if (IsParked != park)
		{
			ToggleParkStateRequest();
		}
	}

	[Event(null, 10299)]
	[Reliable]
	[Client]
	public void ReceiveParkRequestResult(HandbrakeToggleResult result, string message)
	{
		MyStringId myStringId = MyStringId.NullOrEmpty;
		switch (result)
		{
		case HandbrakeToggleResult.FAILED_TO_ENGAGE:
			myStringId = MySpaceTexts.NotificationParkingFailed;
			break;
		case HandbrakeToggleResult.RELEASED:
			myStringId = MySpaceTexts.NotificationParkingReleased;
			break;
		case HandbrakeToggleResult.ENGAGED_SUCCESSFULLY:
			myStringId = MySpaceTexts.NotificationParkingSuccessful;
			break;
		}
		if (myStringId != MyStringId.NullOrEmpty)
		{
			MyHud.Notifications.Add(new MyHudNotification(myStringId));
		}
		if (!string.IsNullOrEmpty(message))
		{
			MyHudNotification myHudNotification = new MyHudNotification(MySpaceTexts.Format_OneParameter);
			myHudNotification.SetTextFormatArguments(message);
			MyHud.Notifications.Add(myHudNotification);
		}
	}

	internal void EnableDampingInternal(bool enableDampeners, bool updateProxy)
	{
		if (EntityThrustComponent == null || EntityThrustComponent.DampenersEnabled == enableDampeners)
		{
			return;
		}
		EntityThrustComponent.DampenersEnabled = enableDampeners;
		m_dampenersEnabled.Value = enableDampeners;
		if (Physics != null && Physics.RigidBody != null && !Physics.RigidBody.IsActive)
		{
			ActivatePhysics();
		}
		if (MySession.Static.LocalHumanPlayer != null && MySession.Static.LocalHumanPlayer.Controller.ControlledEntity is MyCockpit myCockpit && myCockpit.CubeGrid == this)
		{
			if (m_inertiaDampenersNotification == null)
			{
				m_inertiaDampenersNotification = new MyHudNotification();
			}
			m_inertiaDampenersNotification.Text = (EntityThrustComponent.DampenersEnabled ? MyCommonTexts.NotificationInertiaDampenersOn : MyCommonTexts.NotificationInertiaDampenersOff);
			MyHud.Notifications.Add(m_inertiaDampenersNotification);
			MyHud.SinkGroupInfo.Reload();
		}
	}

	private void DampenersEnabledChanged()
	{
		EnableDampingInternal(m_dampenersEnabled.Value, updateProxy: false);
	}

	public void ChangeGridOwner(long playerId, MyOwnershipShareModeEnum shareMode)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnChangeGridOwner, playerId, shareMode);
		OnChangeGridOwner(playerId, shareMode);
	}

	[Event(null, 10372)]
	[Reliable]
	[Broadcast]
	private void OnChangeGridOwner(long playerId, MyOwnershipShareModeEnum shareMode)
	{
		foreach (MySlimBlock block in GetBlocks())
		{
			if (block.FatBlock != null && block.BlockDefinition.RatioEnoughForOwnership(block.BuildLevelRatio))
			{
				block.FatBlock.ChangeOwner(playerId, shareMode);
			}
		}
	}

	public void AnnounceRemoveSplit(List<MySlimBlock> blocks)
	{
		m_tmpPositionListSend.Clear();
		foreach (MySlimBlock block in blocks)
		{
			m_tmpPositionListSend.Add(block.Position);
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnRemoveSplit, m_tmpPositionListSend);
	}

	[Event(null, 10394)]
	[Reliable]
	[Broadcast]
	private void OnRemoveSplit(List<Vector3I> removedBlocks)
	{
		using (MyUtils.ReuseCollection(ref m_tmpBlockListReceive))
		{
			foreach (Vector3I removedBlock in removedBlocks)
			{
				MySlimBlock cubeBlock = GetCubeBlock(removedBlock);
				if (cubeBlock == null)
				{
					MySandboxGame.Log.WriteLine("Block was null when trying to remove a grid split. Desync?");
				}
				else
				{
					m_tmpBlockListReceive.Add(cubeBlock);
				}
			}
			RemoveSplit(this, m_tmpBlockListReceive, 0, m_tmpBlockListReceive.Count, sync: false);
		}
	}

	public void ChangeDisplayNameRequest(string displayName)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnChangeDisplayNameRequest, displayName);
	}

	[Event(null, 10421)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.BigOwner)]
	[Broadcast]
	private void OnChangeDisplayNameRequest(string displayName)
	{
		DisplayName = displayName;
		if (OnNameChanged != null)
		{
			OnNameChanged(this);
		}
	}

	public void ModifyGroup(MyBlockGroup group)
	{
		m_tmpBlockIdList.Clear();
		foreach (MyTerminalBlock block in group.Blocks)
		{
			m_tmpBlockIdList.Add(block.EntityId);
		}
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnModifyGroupSuccess, group.Name.ToString(), m_tmpBlockIdList);
	}

	[Event(null, 10439)]
	[Reliable]
	[Server(ValidationType.Access)]
	[BroadcastExcept]
	private void OnModifyGroupSuccess(string name, List<long> blocks)
	{
		if (blocks == null || blocks.Count == 0)
		{
			foreach (MyBlockGroup blockGroup in BlockGroups)
			{
				if (blockGroup.Name.ToString().Equals(name))
				{
					RemoveGroup(blockGroup);
					break;
				}
			}
			return;
		}
		MyBlockGroup myBlockGroup = new MyBlockGroup();
		myBlockGroup.Name.Clear().Append(name);
		foreach (long block in blocks)
		{
			MyTerminalBlock entity = null;
			if (MyEntities.TryGetEntityById(block, out entity, false))
			{
				myBlockGroup.Blocks.Add(entity);
			}
		}
		AddGroup(myBlockGroup, unionSameNameGroups: false);
	}

	public void OnGridPresenceUpdate(bool isAnyGridPresent)
	{
		GridPresenceUpdate.InvokeIfNotNull(isAnyGridPresent);
	}

	private static void ConvertToLocationIdentityList(List<Tuple<Vector3I, ushort>> locationsAndIdsFrom, List<LocationIdentity> locationsAndIdsTo)
	{
		locationsAndIdsTo.Clear();
		locationsAndIdsTo.Capacity = locationsAndIdsFrom.Count;
		foreach (Tuple<Vector3I, ushort> item in locationsAndIdsFrom)
		{
			locationsAndIdsTo.Add(new LocationIdentity
			{
				Location = item.Item1,
				Id = item.Item2
			});
		}
	}

	public static void ChangeOwnersRequest(MyOwnershipShareModeEnum shareMode, Dictionary<MyCubeGrid, List<MySingleOwnershipRequest>> requests)
	{
		foreach (KeyValuePair<MyCubeGrid, List<MySingleOwnershipRequest>> request in requests)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => AddChangeOwnersRequestServerside, shareMode, request.Value);
		}
	}

	public static void ChangeShareRequest(MyOwnershipShareModeEnum shareMode, Dictionary<MyCubeGrid, List<MySingleOwnershipRequest>> requests)
	{
		foreach (KeyValuePair<MyCubeGrid, List<MySingleOwnershipRequest>> request in requests)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeShareRequest, shareMode, request.Value);
		}
	}

	[Event(null, 10500)]
	[Reliable]
	[Server]
	private static void OnChangeShareRequest(MyOwnershipShareModeEnum shareMode, List<MySingleOwnershipRequest> requests)
	{
		ulong value = MyEventContext.Current.Sender.Value;
		bool flag = false;
		if (MySession.Static.IsUserAdmin(value))
		{
			AdminSettingsEnum? adminSettingsEnum = null;
			if (value == Sync.MyId)
			{
				adminSettingsEnum = MySession.Static.AdminSettings;
			}
			else if (MySession.Static.RemoteAdminSettings.ContainsKey(value))
			{
				adminSettingsEnum = MySession.Static.RemoteAdminSettings[value];
			}
			if (((uint?)adminSettingsEnum & 4u) != 0)
			{
				flag = true;
			}
		}
		MyCubeBlock entity = null;
		int num = 0;
		long num2 = MySession.Static.Players.TryGetIdentityId(value);
		while (num < requests.Count)
		{
			if (MyEntities.TryGetEntityById(requests[num].BlockId, out entity, false))
			{
				MyEntityOwnershipComponent myEntityOwnershipComponent = entity.Components.Get<MyEntityOwnershipComponent>();
				if (Sync.IsServer & flag)
				{
					num++;
				}
				else if (Sync.IsServer && entity.IDModule != null && (entity.IDModule.Owner == 0L || entity.IDModule.Owner == num2))
				{
					num++;
				}
				else if (Sync.IsServer && myEntityOwnershipComponent != null && (myEntityOwnershipComponent.OwnerId == 0L || myEntityOwnershipComponent.OwnerId == num2))
				{
					num++;
				}
				else
				{
					requests.RemoveAtFast(num);
				}
			}
			else
			{
				num++;
			}
		}
		if (requests.Count > 0)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeShareModeSuccess, shareMode, requests);
		}
	}

	[Event(null, 10564)]
	[Reliable]
	[Server]
	private static void AddChangeOwnersRequestServerside(MyOwnershipShareModeEnum shareMode, List<MySingleOwnershipRequest> requests)
	{
		ulong value = MyEventContext.Current.Sender.Value;
		Guid batchGuid = Guid.NewGuid();
		bool flag = false;
		AdminSettingsEnum adminSettingsEnum = AdminSettingsEnum.None;
		if (value == Sync.MyId)
		{
			adminSettingsEnum = MySession.Static.AdminSettings;
		}
		else if (MySession.Static.RemoteAdminSettings.ContainsKey(value))
		{
			adminSettingsEnum = MySession.Static.RemoteAdminSettings[value];
		}
		if ((adminSettingsEnum & MySession.Static.GetUserAllowedAdminSettings(value) & AdminSettingsEnum.UseTerminals) != 0)
		{
			flag = true;
		}
		MyCubeBlock entity = null;
		int num = 0;
		long num2 = MySession.Static.Players.TryGetIdentityId(value);
		List<long> blockIds = new List<long>();
		while (num < requests.Count)
		{
			MySingleOwnershipRequest value2 = requests[num];
			value2.BatchGuid = batchGuid;
			value2.Sender = value;
			value2.ShareMode = shareMode;
			if (!MyFakes.ENABLE_NOBODY_OWNERSHIP && value2.Owner == 0L && !MySession.Static.IsUserAdmin(value))
			{
				requests.RemoveAtFast(num);
			}
			else if (MyEntities.TryGetEntityById(value2.BlockId, out entity, false))
			{
				value2.GridId = entity.CubeGrid.EntityId;
				requests[num] = value2;
				MyEntityOwnershipComponent myEntityOwnershipComponent = entity.Components.Get<MyEntityOwnershipComponent>();
				entity.OnClose -= OnRequestedTransferBlockRemoved;
				if (Sync.IsServer & flag)
				{
					num++;
					blockIds.Add(value2.BlockId);
				}
				else if (Sync.IsServer && entity.IDModule != null && (entity.IDModule.Owner == 0L || entity.IDModule.Owner == num2))
				{
					num++;
					blockIds.Add(value2.BlockId);
				}
				else
				{
					if (!Sync.IsServer || myEntityOwnershipComponent == null || (myEntityOwnershipComponent.OwnerId != 0L && myEntityOwnershipComponent.OwnerId != num2))
					{
						requests.RemoveAtFast(num);
						continue;
					}
					num++;
					blockIds.Add(value2.BlockId);
				}
				if (!MySession.Static.IsUserAdmin(value))
				{
					entity.OnClose += OnRequestedTransferBlockRemoved;
				}
			}
			else
			{
				requests.RemoveAtFast(num);
			}
		}
		List<MySingleOwnershipRequest> list = MySession.Static.OwnershipChangeRequests.Where((MySingleOwnershipRequest a) => blockIds.Contains(a.BlockId)).ToList();
		if (list.Count > 0)
		{
			List<long> list2 = list.Select((MySingleOwnershipRequest a) => a.Owner).Distinct().ToList();
			List<ulong> list3 = list.Select((MySingleOwnershipRequest a) => a.Sender).Distinct().ToList();
			List<Guid> arg = list.Select((MySingleOwnershipRequest a) => a.BatchGuid).Distinct().ToList();
			foreach (long item in list2)
			{
				MyPlayer myPlayer;
				if ((myPlayer = MySession.Static.Players.TryGetPlayer(item)) != null)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => RemoveSpecificOwnershipChangeRequests, blockIds, arg, new EndpointId(myPlayer.Id.SteamId));
				}
			}
			foreach (ulong item2 in list3)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => RemoveSpecificOwnershipChangeRequests, blockIds, arg, new EndpointId(item2));
			}
			foreach (MySingleOwnershipRequest item3 in list)
			{
				MySession.Static.OwnershipChangeRequests.Remove(item3);
			}
		}
		if (MySession.Static.IsUserAdmin(value))
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeOwnersSuccess, requests);
			return;
		}
		List<long> list4 = requests.Select((MySingleOwnershipRequest a) => a.Owner).Distinct().ToList();
		MySession.Static.Players.TryGetPlayerBySteamId(value, out var player);
		if (requests.Count > 0 && player != null)
		{
			foreach (long owner in list4)
			{
				MyPlayer myPlayer2;
				if ((myPlayer2 = MySession.Static.Players.TryGetPlayer(owner)) != null)
				{
					if (owner != player?.Identity.IdentityId)
					{
						List<MySingleOwnershipRequest> list5 = requests.Where((MySingleOwnershipRequest a) => a.Owner == owner).ToList();
						MySession.Static.OwnershipChangeRequests.AddList(list5);
						MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => AddChangeOwnersRequestClientside, list5, new EndpointId(myPlayer2.Id.SteamId));
						MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => AddChangeOwnersRequestClientside, list5, new EndpointId(value));
					}
					else
					{
						MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeOwnersSuccess, requests);
					}
				}
				else if (MySession.Static.Players.TryGetIdentity(owner) != null)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeOwnersSuccess, requests);
				}
			}
		}
		if (MySession.Static.LocalHumanPlayer != null)
		{
			MyGuiScreenBlockTransfers.CheckGoodbotInfo();
		}
	}

	private static void OnRequestedTransferBlockRemoved(MyEntity x)
	{
		MySession.Static.BlocksIdsToRemoveFromOwnershipTransferRequests.Add(x.EntityId);
	}

	public static void HandleRemovalOfOwnershipTransferRequests()
	{
		if (MySession.Static.BlocksIdsToRemoveFromOwnershipTransferRequests.Count <= 0)
		{
			return;
		}
		Dictionary<long, List<long>> dictionary = new Dictionary<long, List<long>>();
		Dictionary<ulong, List<long>> dictionary2 = new Dictionary<ulong, List<long>>();
		foreach (long blocksIdsToRemoveFromOwnershipTransferRequest in MySession.Static.BlocksIdsToRemoveFromOwnershipTransferRequests)
		{
			foreach (MySingleOwnershipRequest ownershipChangeRequest in MySession.Static.OwnershipChangeRequests)
			{
				if (ownershipChangeRequest.BlockId == blocksIdsToRemoveFromOwnershipTransferRequest)
				{
					if (dictionary.TryGetValue(ownershipChangeRequest.Owner, out var value))
					{
						value.Add(blocksIdsToRemoveFromOwnershipTransferRequest);
					}
					else
					{
						dictionary.Add(ownershipChangeRequest.Owner, new List<long> { blocksIdsToRemoveFromOwnershipTransferRequest });
					}
					if (dictionary2.TryGetValue(ownershipChangeRequest.Sender, out var value2))
					{
						value2.Add(blocksIdsToRemoveFromOwnershipTransferRequest);
					}
					else
					{
						dictionary2.Add(ownershipChangeRequest.Sender, new List<long> { blocksIdsToRemoveFromOwnershipTransferRequest });
					}
					MySession.Static.OwnershipChangeRequests.Remove(ownershipChangeRequest);
					break;
				}
			}
		}
		foreach (KeyValuePair<long, List<long>> item in dictionary)
		{
			MyPlayer myPlayer;
			if ((myPlayer = MySession.Static.Players.TryGetPlayer(item.Key)) != null)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => RemoveAllOwnershipChangeRequests, item.Value, new EndpointId(myPlayer.Id.SteamId));
			}
		}
		foreach (KeyValuePair<ulong, List<long>> item2 in dictionary2)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => RemoveAllOwnershipChangeRequests, item2.Value, new EndpointId(item2.Key));
		}
		MySession.Static.BlocksIdsToRemoveFromOwnershipTransferRequests.Clear();
	}

	[Event(null, 10772)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private static void OnChangeShareModeSuccess(MyOwnershipShareModeEnum shareMode, List<MySingleOwnershipRequest> requests)
	{
		foreach (MySingleOwnershipRequest request in requests)
		{
			MyCubeBlock entity = null;
			if (MyEntities.TryGetEntityById(request.BlockId, out entity, false))
			{
				entity.ChangeOwner(request.Owner, shareMode);
			}
		}
	}

	[Event(null, 10785)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void RemoveAllOwnershipChangeRequests(List<long> blockIds)
	{
		MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => blockIds.Contains(a.BlockId));
		MyGuiScreenBlockTransfers firstScreenOfType;
		if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
		{
			firstScreenOfType.ReloadTransfers();
		}
		MyGuiScreenBlockTransfers.CheckGoodbotInfo();
	}

	[Event(null, 10797)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void RemoveSpecificOwnershipChangeRequests(List<long> blockIds, List<Guid> batches)
	{
		MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => blockIds.Contains(a.BlockId) && batches.Contains(a.BatchGuid));
		MyGuiScreenBlockTransfers firstScreenOfType;
		if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
		{
			firstScreenOfType.ReloadTransfers();
		}
		MyGuiScreenBlockTransfers.CheckGoodbotInfo();
	}

	[Event(null, 10809)]
	[Reliable]
	[Server]
	public static void OnChangeOwnersRequestConfirmation(Guid requestBatchGuid, long gridId, bool confirmation)
	{
		_ = MyEventContext.Current;
		long identityId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
		if (!MySession.Static.Players.TryGetPlayerId(identityId, out var result) || !MySession.Static.Players.TryGetPlayerById(result, out var player))
		{
			return;
		}
		List<MySingleOwnershipRequest> list = MySession.Static.OwnershipChangeRequests.Where((MySingleOwnershipRequest a) => a.BatchGuid == requestBatchGuid && a.Owner == player.Identity.IdentityId && a.GridId == gridId).ToList();
		if (list.Count <= 0)
		{
			return;
		}
		if (confirmation)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnChangeOwnersSuccess, list);
		}
		else
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => CancelPendingTransferRequests, requestBatchGuid, gridId, player.Identity.IdentityId, new EndpointId(list[0].Sender));
			foreach (MySingleOwnershipRequest item in list)
			{
				MyCubeBlock entity = null;
				if (MyEntities.TryGetEntityById(item.BlockId, out entity, false))
				{
					entity.OnClose -= OnRequestedTransferBlockRemoved;
				}
			}
		}
		foreach (MySingleOwnershipRequest item2 in list)
		{
			MySession.Static.OwnershipChangeRequests.Remove(item2);
		}
	}

	[Event(null, 10847)]
	[Reliable]
	[Server]
	public static void CancelPendingTransferRequestsServerSide(Guid requestBatchGuid, long gridId, long ownerId)
	{
		MyPlayer myPlayer;
		if (!MySession.Static.Players.TryGetPlayerBySteamId(MyEventContext.Current.Sender.Value, out var _) || (myPlayer = MySession.Static.Players.TryGetPlayer(ownerId)) == null)
		{
			return;
		}
		List<MySingleOwnershipRequest> list = MySession.Static.OwnershipChangeRequests.Where((MySingleOwnershipRequest a) => a.BatchGuid == requestBatchGuid && a.Sender == MyEventContext.Current.Sender.Value && a.Owner == ownerId && a.GridId == gridId).ToList();
		if (list.Count <= 0)
		{
			return;
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => CancelPendingTransferRequests, requestBatchGuid, gridId, MyEventContext.Current.Sender.Value, new EndpointId(myPlayer.Id.SteamId));
		foreach (MySingleOwnershipRequest item in list)
		{
			MySession.Static.OwnershipChangeRequests.Remove(item);
			MyCubeBlock entity = null;
			if (Sync.IsServer && MyEntities.TryGetEntityById(item.BlockId, out entity, false))
			{
				entity.OnClose -= OnRequestedTransferBlockRemoved;
			}
		}
	}

	[Event(null, 10873)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void CancelPendingTransferRequests(Guid requestBatchGuid, long gridId, long owner)
	{
		if (MySession.Static.LocalHumanPlayer != null)
		{
			MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => a.BatchGuid == requestBatchGuid && a.Owner == owner && a.GridId == gridId && a.Sender == MySession.Static.LocalHumanPlayer.Id.SteamId);
			MyGuiScreenBlockTransfers firstScreenOfType;
			if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
			{
				firstScreenOfType.ReloadTransfers();
			}
			MyGuiScreenBlockTransfers.CheckGoodbotInfo();
		}
	}

	[Event(null, 10890)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void CancelPendingTransferRequests(Guid requestBatchGuid, long gridId, ulong sender)
	{
		if (MySession.Static.LocalHumanPlayer != null)
		{
			MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => a.BatchGuid == requestBatchGuid && a.Owner == MySession.Static.LocalPlayerId && a.GridId == gridId && a.Sender == sender);
			MyGuiScreenBlockTransfers firstScreenOfType;
			if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
			{
				firstScreenOfType.ReloadTransfers();
			}
			MyGuiScreenBlockTransfers.CheckGoodbotInfo();
		}
	}

	[Event(null, 10907)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void AddChangeOwnersRequestClientside(List<MySingleOwnershipRequest> requests)
	{
		if (requests == null || requests.Count <= 0 || MySession.Static.LocalHumanPlayer == null || (requests[0].Owner != MySession.Static.LocalPlayerId && requests[0].Sender != MySession.Static.LocalHumanPlayer.Id.SteamId))
		{
			return;
		}
		foreach (MySingleOwnershipRequest request in requests)
		{
			foreach (MySingleOwnershipRequest ownershipChangeRequest in MySession.Static.OwnershipChangeRequests)
			{
				if (request.BlockId == ownershipChangeRequest.BlockId)
				{
					MySession.Static.OwnershipChangeRequests.Remove(ownershipChangeRequest);
					break;
				}
			}
		}
		MySession.Static.OwnershipChangeRequests.AddList(requests);
		MyGuiScreenBlockTransfers firstScreenOfType;
		if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
		{
			firstScreenOfType.ReloadTransfers();
		}
		MySessionComponentIngameHelp component;
		if (requests[0].Sender != MySession.Static.LocalHumanPlayer.Id.SteamId && (component = MySession.Static.GetComponent<MySessionComponentIngameHelp>()) != null)
		{
			component.TryCancelObjective();
			MyIngameHelpIncomingTransfer objective = new MyIngameHelpIncomingTransfer(requests);
			component.SetObjective(objective);
		}
		MyGuiScreenBlockTransfers.CheckGoodbotInfo();
	}

	public static void Players_PlayerRemoved(MyPlayer.PlayerId obj)
	{
		long identityId = Sync.Players.TryGetIdentityId(obj.SteamId, obj.SerialId);
		foreach (long item in (from a in MySession.Static.OwnershipChangeRequests
			where a.Sender == obj.SteamId
			select a.Owner).ToList())
		{
			MyPlayer myPlayer;
			if ((myPlayer = MySession.Static.Players.TryGetPlayer(item)) != null)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => RemoveOwnershipChangeRequests, obj.SteamId, identityId, new EndpointId(myPlayer.Id.SteamId));
			}
		}
		MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => a.Owner == identityId || a.Sender == obj.SteamId);
	}

	[Event(null, 10962)]
	[Reliable]
	[ServerInvoked]
	[Client]
	private static void RemoveOwnershipChangeRequests(ulong senderId, long ownerId)
	{
		MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => a.Sender == senderId || a.Owner == ownerId);
		MyGuiScreenBlockTransfers firstScreenOfType;
		if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
		{
			firstScreenOfType.ReloadTransfers();
		}
		MyGuiScreenBlockTransfers.CheckGoodbotInfo();
	}

	[Event(null, 10974)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private static void OnChangeOwnersSuccess(List<MySingleOwnershipRequest> requests)
	{
		List<long> blockIds = new List<long>();
		foreach (MySingleOwnershipRequest request in requests)
		{
			MyCubeBlock entity = null;
			if (MyEntities.TryGetEntityById(request.BlockId, out entity, false))
			{
				entity.ChangeOwner(request.Owner, request.ShareMode);
				if (Sync.IsServer)
				{
					entity.OnClose -= OnRequestedTransferBlockRemoved;
				}
			}
			blockIds.Add(request.BlockId);
		}
		MySession.Static.OwnershipChangeRequests.RemoveAll((MySingleOwnershipRequest a) => blockIds.Contains(a.BlockId));
		MyGuiScreenBlockTransfers firstScreenOfType;
		if ((firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenBlockTransfers>()) != null)
		{
			firstScreenOfType.ReloadTransfers();
		}
		MyGuiScreenBlockTransfers.CheckGoodbotInfo();
	}

	public override void SerializeControls(BitStream stream)
	{
		MyShipController myShipController = null;
		if (InScene)
		{
			myShipController = GridSystems.ControlSystem.GetShipController()?.ControllableEntity as MyShipController;
		}
		if (myShipController != null)
		{
			stream.WriteBool(value: true);
			myShipController.GetNetState().Serialize(stream);
		}
		else
		{
			stream.WriteBool(value: false);
		}
	}

	public override void DeserializeControls(BitStream stream, bool outOfOrder)
	{
		if (stream.ReadBool())
		{
			MyGridClientState lastNetState = new MyGridClientState(stream);
			if (!outOfOrder)
			{
				m_lastNetState = lastNetState;
			}
			if (GridSystems.ControlSystem != null && GridSystems.ControlSystem.GetShipController()?.ControllableEntity is MyShipController { ControllerInfo: not null } myShipController && !myShipController.ControllerInfo.IsLocallyControlled())
			{
				myShipController.SetNetState(m_lastNetState);
			}
		}
		else
		{
			m_lastNetState.Valid = false;
		}
	}

	public override void ResetControls()
	{
		m_lastNetState.Valid = false;
		IMyShipControl shipController = GridSystems.ControlSystem.GetShipController();
		if (shipController != null && !shipController.ControllerInfo.IsLocallyControlled())
		{
			shipController.ClearMovementControl();
		}
	}

	public override void ApplyLastControls()
	{
		if (m_lastNetState.Valid && GridSystems.ControlSystem.GetShipController()?.ControllableEntity is MyShipController myShipController && !myShipController.ControllerInfo.IsLocallyControlled())
		{
			myShipController.SetNetState(m_lastNetState);
		}
	}

	public void TargetingAddId(long id)
	{
		if (!m_targetingList.Contains(id))
		{
			m_targetingList.Add(id);
		}
		m_usesTargetingList = m_targetingList.Count > 0 || m_targetingListIsWhitelist;
	}

	public void TargetingRemoveId(long id)
	{
		if (m_targetingList.Contains(id))
		{
			m_targetingList.Remove(id);
		}
		m_usesTargetingList = m_targetingList.Count > 0 || m_targetingListIsWhitelist;
	}

	public void TargetingSetWhitelist(bool whitelist)
	{
		m_targetingListIsWhitelist = whitelist;
		m_usesTargetingList = m_targetingList.Count > 0 || m_targetingListIsWhitelist;
	}

	public bool TargetingCanAttackGrid(long id)
	{
		if (m_targetingListIsWhitelist)
		{
			return m_targetingList.Contains(id);
		}
		return !m_targetingList.Contains(id);
	}

	public void HierarchyUpdated(MyCubeGrid root)
	{
		MyGridPhysics physics = Physics;
		if (physics != null)
		{
			if (this != root)
			{
				physics.SetRelaxedRigidBodyMaxVelocities();
			}
			else
			{
				physics.SetDefaultRigidBodyMaxVelocities();
			}
		}
		OnHierarchyUpdated.InvokeIfNotNull(this);
	}

	public void RegisterInventory(MyCubeBlock block)
	{
		m_inventoryBlocks.Add(block);
		if (((MyEntity)block).TryGetInventory(out MyInventoryBase inventoryBase) && inventoryBase.CurrentMass > 0)
		{
			SetInventoryMassDirty();
		}
	}

	public void UnregisterInventory(MyCubeBlock block)
	{
		m_inventoryBlocks.Remove(block);
		if (((MyEntity)block).TryGetInventory(out MyInventoryBase inventoryBase) && inventoryBase.CurrentMass > 0)
		{
			SetInventoryMassDirty();
		}
	}

	public void RegisterUnsafeBlock(MyCubeBlock block)
	{
		if (m_unsafeBlocks.Add(block))
		{
			if (m_unsafeBlocks.Count == 1)
			{
				MyUnsafeGridsSessionComponent.RegisterGrid(this);
			}
			else
			{
				MyUnsafeGridsSessionComponent.OnGridChanged(this);
			}
		}
	}

	public void UnregisterUnsafeBlock(MyCubeBlock block)
	{
		if (m_unsafeBlocks.Remove(block))
		{
			if (m_unsafeBlocks.Count == 0)
			{
				MyUnsafeGridsSessionComponent.UnregisterGrid(this);
			}
			else
			{
				MyUnsafeGridsSessionComponent.OnGridChanged(this);
			}
		}
	}

	public void RegisterDecoy(MyDecoy block)
	{
		if (m_decoys == null)
		{
			m_decoys = new HashSet<MyDecoy>();
		}
		m_decoys.Add(block);
	}

	public void UnregisterDecoy(MyDecoy block)
	{
		m_decoys.Remove(block);
	}

	public void RegisterOccupiedBlock(MyCockpit block)
	{
		m_occupiedBlocks.Add(block);
	}

	public void UnregisterOccupiedBlock(MyCockpit block)
	{
		if (!m_occupiedBlocks.Remove(block) && MySession.Static.IsUnloading)
		{
			_ = MarkedForClose;
		}
	}

	private void OnContactPointChanged()
	{
		if (Physics == null || Closed || MarkedForClose || Sandbox.Engine.Platform.Game.IsDedicated)
		{
			return;
		}
		ContactPointData value = m_contactPoint.Value;
		MyEntity entity = null;
		if (MyEntities.TryGetEntityById(value.EntityId, out entity) && entity.Physics != null)
		{
			Vector3D worldPosition = value.LocalPosition + PositionComp.WorldMatrixRef.Translation;
			if ((value.ContactPointType & ContactPointData.ContactPointDataTypes.Sounds) != 0)
			{
				MyAudioComponent.PlayContactSoundInternal(this, entity, worldPosition, value.Normal, value.SeparatingSpeed);
			}
			if ((value.ContactPointType & ContactPointData.ContactPointDataTypes.AnyParticle) != 0)
			{
				Physics.PlayCollisionParticlesInternal(entity, ref worldPosition, ref value.Normal, ref value.SeparatingVelocity, value.SeparatingSpeed, value.Impulse, value.ContactPointType);
			}
		}
	}

	public void UpdateParticleContactPoint(long entityId, ref Vector3 relativePosition, ref Vector3 normal, ref Vector3 separatingVelocity, float separatingSpeed, float impulse, ContactPointData.ContactPointDataTypes flags)
	{
		if (flags != ContactPointData.ContactPointDataTypes.None)
		{
			ContactPointData localValue = new ContactPointData
			{
				EntityId = entityId,
				LocalPosition = relativePosition,
				Normal = normal,
				ContactPointType = flags,
				SeparatingVelocity = separatingVelocity,
				SeparatingSpeed = separatingSpeed,
				Impulse = impulse
			};
			m_contactPoint.SetLocalValue(localValue);
		}
	}

	public void MarkAsTrash()
	{
		m_markedAsTrash.Value = true;
	}

	private void MarkedAsTrashChanged()
	{
		if (MarkedAsTrash)
		{
			MarkForDraw();
			Schedule(UpdateQueue.AfterSimulation, UpdateTrash, 3);
			m_trashHighlightCounter = TRASH_HIGHLIGHT;
		}
		else
		{
			DeSchedule(UpdateQueue.AfterSimulation, UpdateTrash);
		}
	}

	private void UpdateTrash()
	{
		m_trashHighlightCounter--;
		if (TrashHighlightCounter <= 0 && Sync.IsServer)
		{
			MySessionComponentTrash.RemoveGrid(this);
		}
	}

	public void LogHierarchy()
	{
		OnLogHierarchy();
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.OnLogHierarchy);
	}

	[Event(null, 11435)]
	[Reliable]
	[Server(ValidationType.AdminOnly)]
	public void OnLogHierarchy()
	{
		MyGridPhysicalHierarchy.Static.Log(MyGridPhysicalHierarchy.Static.GetRoot(this));
	}

	public void InvokeDepressurizeEffect(Vector3I from, Vector3I to)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid x) => x.DepressurizeEffect, from, to);
	}

	[Event(null, 11446)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void DepressurizeEffect(Vector3I from, Vector3I to)
	{
		MySandboxGame.Static.Invoke(() =>
		{
			DepressurizeEffect_Implementation(from, to);
		}, "CubeGrid - DepressurizeEffect");
	}

	public void DepressurizeEffect_Implementation(Vector3I from, Vector3I to)
	{
		MyGridGasSystem.AddDepressurizationEffects(this, from, to);
	}

	public override void OnReplicationStarted()
	{
		base.OnReplicationStarted();
		MySession.Static.GetComponent<MyPhysics>()?.InformReplicationStarted(this);
	}

	public override void OnReplicationEnded()
	{
		base.OnReplicationEnded();
		MySession.Static.GetComponent<MyPhysics>()?.InformReplicationEnded(this);
	}

	public float GetOwnerLoginTimeSeconds()
	{
		if (BigOwners.Count == 0)
		{
			return 0f;
		}
		return GetIdentityLoginTimeSeconds(BigOwners[0]);
	}

	private static float GetIdentityLoginTimeSeconds(long identityId)
	{
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(identityId);
		if (myIdentity == null)
		{
			return 0f;
		}
		return (int)(DateTime.Now - myIdentity.LastLoginTime).TotalSeconds;
	}

	public float GetOwnerLogoutTimeSeconds()
	{
		if (BigOwners.Count == 0)
		{
			return 0f;
		}
		if (BigOwners.Count == 1)
		{
			return GetIdentityLogoutTimeSeconds(BigOwners[0]);
		}
		float num = float.MaxValue;
		foreach (long bigOwner in BigOwners)
		{
			float identityLogoutTimeSeconds = GetIdentityLogoutTimeSeconds(bigOwner);
			if (identityLogoutTimeSeconds < num)
			{
				num = identityLogoutTimeSeconds;
			}
		}
		return num;
	}

	private static float GetIdentityLogoutTimeSeconds(long identityId)
	{
		if (MySession.Static.Players.TryGetPlayerId(identityId, out var result) && MySession.Static.Players.GetPlayerById(result) != null)
		{
			return 0f;
		}
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(identityId);
		if (myIdentity == null)
		{
			return 0f;
		}
		if (MySession.Static.Players.IdentityIsNpc(identityId))
		{
			return 0f;
		}
		return (int)(DateTime.Now - myIdentity.LastLogoutTime).TotalSeconds;
	}

	public void JumpWithWheels(bool initiate)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid s) => s.InvokeJumpInternal, initiate);
	}

	[Event(null, 11553)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Controlled)]
	private void InvokeJumpInternal(bool initiate)
	{
		MyGridWheelSystem wheelSystem = GridSystems.WheelSystem;
		if (initiate)
		{
			wheelSystem.JumpState = MyGridWheelSystem.WheelJumpSate.Charging;
			wheelSystem.JumpStartTime = MySandboxGame.Static.SimulationFrameCounter;
		}
		else
		{
			wheelSystem.JumpState = MyGridWheelSystem.WheelJumpSate.Pushing;
		}
		foreach (MyMotorSuspension wheel in wheelSystem.Wheels)
		{
			wheel.OnSuspensionJumpStateUpdated();
		}
	}

	public void SendAbortJump()
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid s) => s.OnAbortJump);
	}

	[Event(null, 11578)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	private void OnAbortJump()
	{
		GridSystems.JumpSystem.AbortJump(MyGridJumpDriveSystem.MyJumpFailReason.None);
	}

	public void RequestJump(Vector3D jumpTarget, long userId, float jumpDriveDelay = 10f, long? driveEntityId = null)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid s) => s.OnJumpRequested, jumpTarget, userId, jumpDriveDelay, driveEntityId);
		if (MyVisualScriptLogicProvider.GridJumped != null)
		{
			MyVisualScriptLogicProvider.GridJumped(userId, Name, EntityId);
		}
	}

	[Event(null, 11594)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	private void OnJumpRequested(Vector3D jumpTarget, long userId, float jumpDriveDelay, long? driveEntityId = null)
	{
		if (!MyEventContext.Current.IsLocallyInvoked)
		{
			jumpDriveDelay = 10f;
		}
		GridSystems.JumpSystem.OnRequestJumpFromClient(jumpTarget, userId, jumpDriveDelay, driveEntityId);
	}

	internal void SendJumpSuccess(Vector3D jumpTarget, long userId, float jumpDriveDelay, long? driveEntityId = null)
	{
		MyMultiplayer.RaiseEvent(this, (MyCubeGrid s) => s.OnJumpSuccess, jumpTarget, userId, jumpDriveDelay, driveEntityId);
	}

	[Event(null, 11611)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private void OnJumpSuccess(Vector3D jumpTarget, long userId, float jumpDriveDelay, long? driveEntityId = null)
	{
		GridSystems.JumpSystem.Jump(jumpTarget, userId, jumpDriveDelay, driveEntityId);
	}

	[Event(null, 11617)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void PlayParticleBroadcast(string particleName, bool smoke)
	{
		MyParticleEffect myParticleEffect = PlayParticle(particleName);
		if (smoke && m_smokeParticle == null)
		{
			if (myParticleEffect != null)
			{
				m_smokeParticle = myParticleEffect;
				Schedule(UpdateQueue.AfterSimulation, UpdateSmokeParticle, 23);
			}
			return;
		}
		MyEntity3DSoundEmitter myEntity3DSoundEmitter = MyAudioComponent.TryGetSoundEmitter();
		if (myEntity3DSoundEmitter != null)
		{
			myEntity3DSoundEmitter.SetPosition(PositionComp.GetPosition());
			myEntity3DSoundEmitter.Entity = this;
			myEntity3DSoundEmitter.PlaySound(m_explosionSound);
		}
	}

	[Event(null, 11641)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void RemoveContainerDropComponent(long blockId)
	{
		if (MyEntities.TryGetEntityById(blockId, out var entity) && entity is MyCubeBlock myCubeBlock && myCubeBlock.Components.TryGet<MyContainerDropComponent>(out var component))
		{
			component.StopSound();
			entity.Components.Remove(component);
			component = null;
		}
	}

	private MyParticleEffect PlayParticle(string particleName)
	{
		MyParticleEffect effect = null;
		MatrixD effectMatrix = WorldMatrix;
		Vector3D worldPosition = PositionComp.GetPosition();
		if (MyParticlesManager.TryCreateParticleEffect(particleName, ref effectMatrix, ref worldPosition, Render.ParentIDs[0], out effect))
		{
			effect.Play();
		}
		return effect;
	}

	[Event(null, 11665)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void StopSmoke()
	{
		m_smokeParticle?.Stop();
		m_smokeParticle = null;
		DeSchedule(UpdateQueue.AfterSimulation, UpdateSmokeParticle);
	}

	private void UpdateSmokeParticle()
	{
		if (m_smokeParticle != null && !m_smokeParticle.IsStopped)
		{
			m_smokeParticle.WorldMatrix = WorldMatrix;
		}
	}

	[Event(null, 11681)]
	[Reliable]
	[Server(ValidationType.Access)]
	public void ContainerOpened(long entityId)
	{
		long identityId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
		MySession.Static.Gpss.SendDeleteContainerGpsRequest(entityId, identityId);
	}

	[Event(null, 11689)]
	[Reliable]
	[Server(ValidationType.Access)]
	public void CompetetiveContainerOpened(long entityId, int time, Color color)
	{
		long identityId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
		ulong num = MySession.Static.Players.TryGetSteamId(identityId);
		if (MyEventContext.Current.IsLocallyInvoked || num == MyEventContext.Current.Sender.Value)
		{
			MySession.Static.GetComponent<MySessionComponentContainerDropSystem>().RegisterDelayedContainerRemovalInternal(entityId, time);
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => MyGpsCollection.ChangeContainerColorOnAllClients, entityId, color);
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => MyGpsCollection.ChangeContainerColorOnServer, entityId, color);
		}
	}

	protected override void Components_ComponentAdded(Type t, IMyEntityComponentBase c)
	{
		base.Components_ComponentAdded(t, c);
		if (c is MyEntityThrustComponent myEntityThrustComponent)
		{
			myEntityThrustComponent.OnMaxThrustChanged += ThrustComponentOnMaxThrustChanged;
		}
		else if (c is MyRenderComponentCubeGrid myRenderComponentCubeGrid)
		{
			m_renderData = myRenderComponentCubeGrid.RenderData;
			m_hasCubeGridRender = true;
		}
	}

	protected override void Components_ComponentRemoved(Type t, IMyEntityComponentBase c)
	{
		base.Components_ComponentRemoved(t, c);
		if (c is MyEntityThrustComponent myEntityThrustComponent)
		{
			myEntityThrustComponent.OnMaxThrustChanged -= ThrustComponentOnMaxThrustChanged;
		}
		else if (c is MyRenderComponentCubeGrid)
		{
			m_hasCubeGridRender = false;
		}
	}

	public void GunShooting()
	{
		if ((bool)m_isNpcSpawnedGrid && !IsStatic)
		{
			if (GetTopMostParent() is MyCubeGrid myCubeGrid && myCubeGrid.EntityId != EntityId)
			{
				myCubeGrid.GunShooting();
			}
			OnDynamicNPCGridOrSubgridShooting.InvokeIfNotNull(this);
		}
	}

	public MyCubeGrid MergeGrid_MergeBlock(MyCubeGrid gridToMerge, Vector3I gridOffset, bool checkMergeOrder = true)
	{
		if (checkMergeOrder && !ShouldBeMergedToThis(gridToMerge))
		{
			return null;
		}
		MatrixI transform = CalculateMergeTransform(gridToMerge, gridOffset);
		MyMultiplayer.RaiseBlockingEvent(this, gridToMerge, (Func<MyCubeGrid, Action<long, SerializableVector3I, Base6Directions.Direction, Base6Directions.Direction>>)((MyCubeGrid x) => x.MergeGrid_MergeBlockClient), gridToMerge.EntityId, (SerializableVector3I)transform.Translation, transform.Forward, transform.Up, default(EndpointId));
		return MergeGridInternal(gridToMerge, ref transform);
	}

	private bool ShouldBeMergedToThis(MyCubeGrid gridToMerge)
	{
		bool flag = IsRooted(this);
		bool flag2 = IsRooted(gridToMerge);
		if (flag && !flag2)
		{
			return true;
		}
		if (flag2 && !flag)
		{
			return false;
		}
		return BlocksCount > gridToMerge.BlocksCount;
	}

	private static bool IsRooted(MyCubeGrid grid)
	{
		if (grid.IsStatic)
		{
			return true;
		}
		MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group obj = MyCubeGridGroups.Static.Physical.GetGroup(grid);
		if (obj == null)
		{
			return false;
		}
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in obj.Nodes)
		{
			if (MyFixedGrids.IsRooted(node.NodeData))
			{
				return true;
			}
		}
		return false;
	}

	[Event(null, 96)]
	[Reliable]
	[Broadcast]
	[Blocking]
	private void MergeGrid_MergeClient(long gridId, SerializableVector3I gridOffset, Base6Directions.Direction gridForward, Base6Directions.Direction gridUp, Vector3I mergingBlockPos)
	{
		MyCubeGrid entity = null;
		if (MyEntities.TryGetEntityById(gridId, out entity, false))
		{
			MatrixI transform = new MatrixI(gridOffset, gridForward, gridUp);
			MergeGridInternal(entity, ref transform);
		}
	}

	[Event(null, 110)]
	[Reliable]
	[Broadcast]
	[Blocking]
	private void MergeGrid_MergeBlockClient(long gridId, SerializableVector3I gridOffset, Base6Directions.Direction gridForward, Base6Directions.Direction gridUp)
	{
		MyCubeGrid entity = null;
		if (MyEntities.TryGetEntityById(gridId, out entity, false))
		{
			MatrixI transform = new MatrixI(gridOffset, gridForward, gridUp);
			MergeGridInternal(entity, ref transform);
		}
	}

	private MyCubeGrid MergeGrid_Static(MyCubeGrid gridToMerge, Vector3I gridOffset, MySlimBlock triggeringMergeBlock)
	{
		MatrixI transform = CalculateMergeTransform(gridToMerge, gridOffset);
		Vector3I vector3I = triggeringMergeBlock.Position;
		if (triggeringMergeBlock.CubeGrid != this)
		{
			vector3I = Vector3I.Transform(vector3I, transform);
		}
		MyMultiplayer.RaiseBlockingEvent(this, gridToMerge, (Func<MyCubeGrid, Action<long, SerializableVector3I, Base6Directions.Direction, Base6Directions.Direction, Vector3I>>)((MyCubeGrid x) => x.MergeGrid_MergeClient), gridToMerge.EntityId, (SerializableVector3I)transform.Translation, transform.Forward, transform.Up, vector3I, default(EndpointId));
		return MergeGridInternal(gridToMerge, ref transform);
	}

	private MyCubeGrid MergeGridInternal(MyCubeGrid gridToMerge, ref MatrixI transform, bool disableBlockGenerators = true)
	{
		if (!gridToMerge.HasCubeGridRender)
		{
			return this;
		}
		MyRenderComponentCubeGrid tmpRenderComponent = gridToMerge.CubeGridRender;
		tmpRenderComponent.DeferRenderRelease = true;
		Matrix transformMatrix = transform.GetFloatMatrix();
		transformMatrix.Translation *= GridSize;
		Action<MatrixD> updateMergingComponentWM = (MatrixD matrix) =>
		{
			tmpRenderComponent.UpdateRenderObjectMatrices(transformMatrix * matrix);
		};
		Action releaseRenderOldRenderComponent = null;
		releaseRenderOldRenderComponent = () =>
		{
			tmpRenderComponent.DeferRenderRelease = false;
			m_updateMergingGrids = (Action<MatrixD>)Delegate.Remove(m_updateMergingGrids, updateMergingComponentWM);
			m_pendingGridReleases = (Action)Delegate.Remove(m_pendingGridReleases, releaseRenderOldRenderComponent);
		};
		m_updateMergingGrids = (Action<MatrixD>)Delegate.Combine(m_updateMergingGrids, updateMergingComponentWM);
		m_pendingGridReleases = (Action)Delegate.Combine(m_pendingGridReleases, releaseRenderOldRenderComponent);
		Schedule(UpdateQueue.AfterSimulation, UpdateMergingGrids, 7);
		MoveBlocksAndClose(gridToMerge, this, transform, disableBlockGenerators);
		UpdateGridAABB();
		if (Physics != null)
		{
			UpdatePhysicsShape();
		}
		updateMergingComponentWM(WorldMatrix);
		OnGridMerge?.Invoke(this, gridToMerge);
		gridToMerge.OnGridMerge?.Invoke(this, gridToMerge);
		return this;
	}

	private static void MoveBlocksAndClose(MyCubeGrid from, MyCubeGrid to, MatrixI transform, bool disableBlockGenerators = true)
	{
		from.MarkedForClose = true;
		to.IsBlockTrasferInProgress = true;
		from.IsBlockTrasferInProgress = true;
		try
		{
			MyEntities.Remove(from);
			MyBlockGroup[] array = from.BlockGroups.ToArray();
			foreach (MyBlockGroup myBlockGroup in array)
			{
				to.AddGroup(myBlockGroup);
			}
			from.BlockGroups.Clear();
			MyGridGasSystem gasSystem = from.GridSystems.GasSystem;
			from.GridSystems.GasSystem = null;
			gasSystem?.OnGridClosing(clear: false);
			from.UnregisterBlocksBeforeClose();
			foreach (MySlimBlock cubeBlock in from.m_cubeBlocks)
			{
				if (cubeBlock.FatBlock != null)
				{
					from.Hierarchy.RemoveChild(cubeBlock.FatBlock);
				}
				cubeBlock.RemoveNeighbours();
				cubeBlock.RemoveAuthorship();
			}
			if (from.Physics != null)
			{
				from.Physics.Close();
				from.Physics = null;
				from.RaisePhysicsChanged();
			}
			foreach (MySlimBlock cubeBlock2 in from.m_cubeBlocks)
			{
				Vector3I gridPosition = cubeBlock2.Position;
				cubeBlock2.Transform(ref transform);
				to.AddBlockInternal(cubeBlock2);
				if (cubeBlock2.FatBlock is IMyGasBlock { CanPressurizeRoom: not false } myGasBlock && gasSystem != null)
				{
					MyOxygenRoom oxygenRoomForCubeGridPosition = gasSystem.GetOxygenRoomForCubeGridPosition(ref gridPosition);
					if (oxygenRoomForCubeGridPosition != null && oxygenRoomForCubeGridPosition.Index != 0)
					{
						myGasBlock.GenerateAirtightAfterMerge = true;
						myGasBlock.InitialOxygenAmount = oxygenRoomForCubeGridPosition.OxygenAmount;
					}
				}
			}
			gasSystem?.Clear();
			from.Skeleton.CopyTo(to.Skeleton, transform, to);
			from.m_blocksForDraw.Clear();
			from.m_cubeBlocks.Clear();
			from.m_fatBlocks.Clear();
			from.m_cubes.Clear();
			from.MarkedForClose = false;
			if (Sync.IsServer)
			{
				from.Close();
			}
		}
		finally
		{
			to.IsBlockTrasferInProgress = false;
			from.IsBlockTrasferInProgress = false;
			OnBlocksChangeFinishedGlobally.InvokeIfNotNull(from, to);
		}
	}

	private void UpdateMergingGrids()
	{
		if (m_updateMergingGrids != null)
		{
			m_updateMergingGrids(WorldMatrix);
		}
		else
		{
			DeSchedule(UpdateQueue.AfterSimulation, UpdateMergingGrids);
		}
	}

	private void ReleaseMerginGrids()
	{
		if (m_pendingGridReleases != null)
		{
			m_pendingGridReleases();
		}
	}

	private bool CanMoveBlocksFrom(MyCubeGrid grid, Vector3I blockOffset)
	{
		try
		{
			MatrixI transformation = CalculateMergeTransform(grid, blockOffset);
			foreach (KeyValuePair<Vector3I, MyCube> cube in grid.m_cubes)
			{
				Vector3I key = Vector3I.Transform(cube.Key, transformation);
				if (m_cubes.ContainsKey(key))
				{
					return false;
				}
			}
			return true;
		}
		finally
		{
		}
	}

	public static void Preload()
	{
	}

	public static void GetCubeParts(MyCubeBlockDefinition block, Vector3I inputPosition, Matrix rotation, float gridSize, List<string> outModels, List<MatrixD> outLocalMatrices, List<Vector3> outLocalNormals, List<Vector4UByte> outPatternOffsets, bool topologyCheck)
	{
		outModels.Clear();
		outLocalMatrices.Clear();
		outLocalNormals.Clear();
		outPatternOffsets.Clear();
		if (block.CubeDefinition == null)
		{
			return;
		}
		if (topologyCheck)
		{
			Base6Directions.Direction direction = Base6Directions.GetDirection(Vector3I.Round(rotation.Forward));
			Base6Directions.Direction direction2 = Base6Directions.GetDirection(Vector3I.Round(rotation.Up));
			MyCubeGridDefinitions.GetTopologyUniqueOrientation(block.CubeDefinition.CubeTopology, new MyBlockOrientation(direction, direction2)).GetMatrix(out rotation);
		}
		MyTileDefinition[] cubeTiles = MyCubeGridDefinitions.GetCubeTiles(block);
		int num = cubeTiles.Length;
		int num2 = 0;
		int num3 = 32768;
		float epsilon = 0.01f;
		for (int i = 0; i < num; i++)
		{
			MyTileDefinition myTileDefinition = cubeTiles[num2 + i];
			MatrixD item = (MatrixD)myTileDefinition.LocalMatrix * rotation;
			Vector3 vector = Vector3.Transform(myTileDefinition.Normal, rotation.GetOrientation());
			if (topologyCheck && myTileDefinition.Id != MyStringId.NullOrEmpty)
			{
				MyCubeGridDefinitions.TileGridOrientations.TryGetValue(myTileDefinition.Id, out var value);
				if (value.TryGetValue(new Vector3I(Vector3.Sign(vector)), out var value2))
				{
					item = value2.LocalMatrix;
				}
			}
			Vector3I vector3I = inputPosition;
			if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base && myTileDefinition.Id == MyStringId.NullOrEmpty)
			{
				Vector3I vector3I2 = new Vector3I(-Vector3.Sign(vector.MaxAbsComponent()));
				vector3I += vector3I2;
			}
			string text = block.CubeDefinition.Model[i];
			Vector2I vector2I = block.CubeDefinition.PatternSize[i];
			Vector2I vector2I2 = block.CubeDefinition.ScaleTile[i];
			int num4 = (int)MyModels.GetModelOnlyData(text).PatternScale;
			vector2I = new Vector2I(vector2I.X * num4, vector2I.Y * num4);
			int num5 = 0;
			int num6 = 0;
			float num7 = Vector3.Dot(Vector3.UnitY, vector);
			float num8 = Vector3.Dot(Vector3.UnitX, vector);
			float num9 = Vector3.Dot(Vector3.UnitZ, vector);
			if (MyUtils.IsZero(Math.Abs(num7) - 1f, epsilon))
			{
				int num10 = (vector3I.X + num3) / vector2I.Y;
				int num11 = MyMath.Mod(num10 + (int)((double)num10 * Math.Sin((float)num10 * 10f)), vector2I.X);
				num5 = MyMath.Mod(vector3I.Z + vector3I.Y + num11 + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.X + num3, vector2I.Y);
				if (Math.Sign(num7) == 1)
				{
					num6 = vector2I.Y - 1 - num6;
				}
			}
			else if (MyUtils.IsZero(Math.Abs(num8) - 1f, epsilon))
			{
				int num12 = (vector3I.Z + num3) / vector2I.Y;
				int num13 = MyMath.Mod(num12 + (int)((double)num12 * Math.Sin((float)num12 * 10f)), vector2I.X);
				num5 = MyMath.Mod(vector3I.X + vector3I.Y + num13 + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.Z + num3, vector2I.Y);
				if (Math.Sign(num8) == 1)
				{
					num6 = vector2I.Y - 1 - num6;
				}
			}
			else if (MyUtils.IsZero(Math.Abs(num9) - 1f, epsilon))
			{
				int num14 = (vector3I.Y + num3) / vector2I.Y;
				int num15 = MyMath.Mod(num14 + (int)((double)num14 * Math.Sin((float)num14 * 10f)), vector2I.X);
				num5 = MyMath.Mod(vector3I.X + num15 + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.Y + num3, vector2I.Y);
				if (Math.Sign(num9) == 1)
				{
					num5 = vector2I.X - 1 - num5;
				}
			}
			else if (MyUtils.IsZero(num8, epsilon))
			{
				num5 = MyMath.Mod(vector3I.X * vector2I2.X + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.Z * vector2I2.Y + num3, vector2I.Y);
				if (Math.Sign(num9) == -1)
				{
					if (Math.Sign(num7) == 1)
					{
						if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
						{
							if (num9 < -0.5f)
							{
								num5 = MyMath.Mod(vector3I.X * vector2I2.X + num3, vector2I.X);
								num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
							}
							else
							{
								num6 = vector2I.Y - 1 - num6;
								num5 = vector2I.X - 1 - num5;
							}
						}
						else
						{
							num6 = vector2I.Y - 1 - num6;
							num5 = vector2I.X - 1 - num5;
						}
					}
					else if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
					{
						if ((double)num9 < -0.5)
						{
							num5 = MyMath.Mod(vector3I.X * vector2I2.X + num3, vector2I.X);
							num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
							num5 = vector2I.X - 1 - num5;
							num6 = vector2I.Y - 1 - num6;
						}
						else
						{
							num6 = vector2I.Y - 1 - num6;
						}
					}
					else
					{
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else if (Math.Sign(num7) == -1)
				{
					if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
					{
						if (num9 > 0.5f)
						{
							num5 = MyMath.Mod(vector3I.X * vector2I2.X + num3, vector2I.X);
							num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
							num6 = vector2I.Y - 1 - num6;
						}
						else
						{
							num5 = vector2I.X - 1 - num5;
						}
					}
					else
					{
						num5 = vector2I.X - 1 - num5;
					}
				}
				else if ((block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip) && !((double)num7 > 0.5))
				{
					num5 = MyMath.Mod(vector3I.X * vector2I2.X + num3, vector2I.X);
					num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
					num5 = vector2I.X - 1 - num5;
				}
			}
			else if (MyUtils.IsZero(num9, epsilon))
			{
				num5 = MyMath.Mod(vector3I.Z * vector2I2.X + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.X * vector2I2.Y + num3, vector2I.Y);
				if (Math.Sign(num8) == 1)
				{
					if (Math.Sign(num7) == 1)
					{
						if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
						{
							if (num8 > 0.5f)
							{
								num5 = MyMath.Mod(vector3I.Z * vector2I2.X + num3, vector2I.X);
								num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
							}
							else
							{
								num5 = vector2I.X - 1 - num5;
							}
						}
						else
						{
							num5 = vector2I.X - 1 - num5;
						}
					}
					else if ((block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip) && !(num7 < -0.5f))
					{
						num5 = MyMath.Mod(vector3I.Z * vector2I2.X + num3, vector2I.X);
						num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
						num5 = vector2I.X - 1 - num5;
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else if (Math.Sign(num7) == 1)
				{
					if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
					{
						if (num7 > 0.5f)
						{
							num6 = vector2I.Y - 1 - num6;
						}
						else
						{
							num5 = MyMath.Mod(vector3I.Z * vector2I2.X + num3, vector2I.X);
							num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
							num5 = vector2I.X - 1 - num5;
						}
					}
					else
					{
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
				{
					if (num7 < -0.5f)
					{
						num5 = vector2I.X - 1 - num5;
						num6 = vector2I.Y - 1 - num6;
					}
					else
					{
						num5 = MyMath.Mod(vector3I.Z * vector2I2.X + num3, vector2I.X);
						num6 = MyMath.Mod(vector3I.Y * vector2I2.Y + num3, vector2I.Y);
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else
				{
					num5 = vector2I.X - 1 - num5;
					num6 = vector2I.Y - 1 - num6;
				}
			}
			else if (MyUtils.IsZero(num7, epsilon))
			{
				num5 = MyMath.Mod(vector3I.Y * vector2I2.X + num3, vector2I.X);
				num6 = MyMath.Mod(vector3I.Z * vector2I2.Y + num3, vector2I.Y);
				if (Math.Sign(num9) == -1)
				{
					if (Math.Sign(num8) == 1)
					{
						if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
						{
							if (num9 < -0.5f)
							{
								num5 = vector2I.X - 1 - num5;
								num6 = vector2I.Y - 1 - num6;
							}
							else
							{
								num6 = vector2I.Y - 1 - num6;
							}
						}
						else
						{
							num5 = vector2I.X - 1 - num5;
						}
					}
					else if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
					{
						if ((double)num9 < -0.5)
						{
							num6 = vector2I.Y - 1 - num6;
						}
						else
						{
							num5 = vector2I.X - 1 - num5;
							num6 = vector2I.Y - 1 - num6;
						}
					}
				}
				else if (Math.Sign(num8) == 1)
				{
					if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
					{
						if (num8 > 0.5f)
						{
							num5 = vector2I.X - 1 - num5;
						}
						else
						{
							num5 = MyMath.Mod(vector3I.Y * vector2I2.X + num3, vector2I.X);
							num6 = MyMath.Mod(vector3I.X * vector2I2.Y + num3, vector2I.Y);
						}
					}
					else
					{
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else if (block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Base || block.CubeDefinition.CubeTopology == MyCubeTopology.Slope2Tip)
				{
					if (!((double)num8 < -0.5))
					{
						num5 = MyMath.Mod(vector3I.Y * vector2I2.X + num3, vector2I.X);
						num6 = MyMath.Mod(vector3I.X * vector2I2.Y + num3, vector2I.Y);
						num5 = vector2I.X - 1 - num5;
						num6 = vector2I.Y - 1 - num6;
					}
				}
				else
				{
					num5 = vector2I.X - 1 - num5;
					num6 = vector2I.Y - 1 - num6;
				}
			}
			item.Translation = inputPosition * gridSize;
			if (myTileDefinition.DontOffsetTexture)
			{
				num5 = 0;
				num6 = 0;
			}
			outPatternOffsets.Add(new Vector4UByte((byte)num5, (byte)num6, (byte)vector2I.X, (byte)vector2I.Y));
			outModels.Add(text);
			outLocalMatrices.Add(item);
			outLocalNormals.Add(vector);
		}
	}

	public static void CheckAreaConnectivity(MyCubeGrid grid, ref MyBlockBuildArea area, List<Vector3UByte> validOffsets, HashSet<Vector3UByte> resultFailList)
	{
		try
		{
			MyCubeBlockDefinition cubeBlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(area.DefinitionId);
			if (cubeBlockDefinition == null)
			{
				return;
			}
			Quaternion rotation = Base6Directions.GetOrientation(area.OrientationForward, area.OrientationUp);
			Vector3I vector3I = area.StepDelta;
			MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = cubeBlockDefinition.GetBuildProgressModelMountPoints(MyComponentStack.NewBlockIntegrity);
			for (int num = validOffsets.Count - 1; num >= 0; num--)
			{
				Vector3I position = area.PosInGrid + validOffsets[num] * vector3I;
				if (CheckConnectivity(grid, cubeBlockDefinition, buildProgressModelMountPoints, ref rotation, ref position))
				{
					m_tmpAreaMountpointPass.Add(validOffsets[num]);
					validOffsets.RemoveAtFast(num);
				}
			}
			m_areaOverlapTest.Initialize(ref area, cubeBlockDefinition);
			foreach (Vector3UByte item in m_tmpAreaMountpointPass)
			{
				m_areaOverlapTest.AddBlock(item);
			}
			int num2 = int.MaxValue;
			while (validOffsets.Count > 0 && validOffsets.Count < num2)
			{
				num2 = validOffsets.Count;
				for (int num3 = validOffsets.Count - 1; num3 >= 0; num3--)
				{
					Vector3I position2 = area.PosInGrid + validOffsets[num3] * vector3I;
					if (CheckConnectivity(m_areaOverlapTest, cubeBlockDefinition, buildProgressModelMountPoints, ref rotation, ref position2))
					{
						m_tmpAreaMountpointPass.Add(validOffsets[num3]);
						m_areaOverlapTest.AddBlock(validOffsets[num3]);
						validOffsets.RemoveAtFast(num3);
					}
				}
			}
			foreach (Vector3UByte validOffset in validOffsets)
			{
				resultFailList.Add(validOffset);
			}
			validOffsets.Clear();
			validOffsets.AddRange(m_tmpAreaMountpointPass);
		}
		finally
		{
			m_tmpAreaMountpointPass.Clear();
		}
	}

	public static bool CheckMergeConnectivity(MyCubeGrid hitGrid, MyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		MatrixI transformation = hitGrid.CalculateMergeTransform(gridToMerge, gridOffset);
		transformation.GetBlockOrientation().GetQuaternion(out var result);
		foreach (MySlimBlock block in gridToMerge.GetBlocks())
		{
			Vector3I position = Vector3I.Transform(block.Position, transformation);
			block.Orientation.GetQuaternion(out var result2);
			result2 = result * result2;
			MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = block.BlockDefinition.GetBuildProgressModelMountPoints(block.BuildLevelRatio);
			if (CheckConnectivity(hitGrid, block.BlockDefinition, buildProgressModelMountPoints, ref result2, ref position))
			{
				return true;
			}
		}
		return false;
	}

	public static bool CheckConnectivity(IMyGridConnectivityTest grid, MyCubeBlockDefinition def, MyCubeBlockDefinition.MountPoint[] mountPoints, ref Quaternion rotation, ref Vector3I position)
	{
		try
		{
			if (mountPoints == null)
			{
				return false;
			}
			Vector3I value = def.Center;
			Vector3I value2 = def.Size;
			Vector3I.Transform(ref value, ref rotation, out var _);
			Vector3I.Transform(ref value2, ref rotation, out var _);
			for (int i = 0; i < mountPoints.Length; i++)
			{
				MyCubeBlockDefinition.MountPoint thisMountPoint = mountPoints[i];
				Vector3 value3 = thisMountPoint.Start - value;
				Vector3 value4 = thisMountPoint.End - value;
				if (MyFakes.ENABLE_TEST_BLOCK_CONNECTIVITY_CHECK)
				{
					Vector3 vector = Vector3.Min(thisMountPoint.Start, thisMountPoint.End);
					Vector3 vector2 = Vector3.Max(thisMountPoint.Start, thisMountPoint.End);
					Vector3I vector3I = Vector3I.One - Vector3I.Abs(thisMountPoint.Normal);
					Vector3I vector3I2 = Vector3I.One - vector3I;
					Vector3 vector3 = vector3I2 * vector + Vector3.Clamp(vector, Vector3.Zero, value2) * vector3I + 0.001f * vector3I;
					Vector3 vector4 = vector3I2 * vector2 + Vector3.Clamp(vector2, Vector3.Zero, value2) * vector3I - 0.001f * vector3I;
					value3 = vector3 - value;
					value4 = vector4 - value;
				}
				Vector3I value5 = Vector3I.Floor(value3);
				Vector3I value6 = Vector3I.Floor(value4);
				Vector3.Transform(ref value3, ref rotation, out var result3);
				Vector3.Transform(ref value4, ref rotation, out var result4);
				Vector3I.Transform(ref value5, ref rotation, out var result5);
				Vector3I.Transform(ref value6, ref rotation, out var result6);
				Vector3I vector3I3 = Vector3I.Floor(result3);
				Vector3I vector3I4 = Vector3I.Floor(result4);
				Vector3I vector3I5 = result5 - vector3I3;
				Vector3I vector3I6 = result6 - vector3I4;
				result3 += (Vector3)vector3I5;
				result4 += (Vector3)vector3I6;
				Vector3 value7 = position + result3;
				Vector3 value8 = position + result4;
				m_cacheNeighborBlocks.Clear();
				Vector3 vector5 = Vector3.Min(value7, value8);
				Vector3 vector6 = Vector3.Max(value7, value8);
				Vector3I otherBlockMinPos = Vector3I.Floor(vector5);
				Vector3I otherBlockMaxPos = Vector3I.Floor(vector6);
				grid.GetConnectedBlocks(otherBlockMinPos, otherBlockMaxPos, m_cacheNeighborBlocks);
				if (m_cacheNeighborBlocks.Count == 0)
				{
					continue;
				}
				Vector3I.Transform(ref thisMountPoint.Normal, ref rotation, out var result7);
				otherBlockMinPos -= result7;
				otherBlockMaxPos -= result7;
				Vector3I faceNormal = -result7;
				foreach (ConnectivityResult value9 in m_cacheNeighborBlocks.Values)
				{
					if (!(value9.Position == position) && (value9.FatBlock == null || !value9.FatBlock.CheckConnectionAllowed || value9.FatBlock.ConnectionAllowed(ref otherBlockMinPos, ref otherBlockMaxPos, ref faceNormal, def)))
					{
						float currentIntegrityRatio = 1f;
						if (value9.FatBlock != null && value9.FatBlock.SlimBlock != null)
						{
							currentIntegrityRatio = value9.FatBlock.SlimBlock.BuildLevelRatio;
						}
						MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = value9.Definition.GetBuildProgressModelMountPoints(currentIntegrityRatio);
						if (CheckNeighborMountPoints(vector5, vector6, thisMountPoint, ref result7, def, value9.Position, value9.Definition, buildProgressModelMountPoints, value9.Orientation, m_cacheMountPointsA))
						{
							return true;
						}
					}
				}
			}
			return false;
		}
		finally
		{
			m_cacheNeighborBlocks.Clear();
		}
	}

	public static bool CheckConnectivitySmallBlockToLargeGrid(MyCubeGrid grid, MyCubeBlockDefinition def, ref Quaternion rotation, ref Vector3I addNormal)
	{
		try
		{
			MyCubeBlockDefinition.MountPoint[] mountPoints = def.MountPoints;
			if (mountPoints == null)
			{
				return false;
			}
			for (int i = 0; i < mountPoints.Length; i++)
			{
				MyCubeBlockDefinition.MountPoint mountPoint = mountPoints[i];
				Vector3I.Transform(ref mountPoint.Normal, ref rotation, out var result);
				if (addNormal == -result)
				{
					return true;
				}
			}
			return false;
		}
		finally
		{
			m_cacheNeighborBlocks.Clear();
		}
	}

	public static bool CheckNeighborMountPoints(Vector3 currentMin, Vector3 currentMax, MyCubeBlockDefinition.MountPoint thisMountPoint, ref Vector3I thisMountPointTransformedNormal, MyCubeBlockDefinition thisDefinition, Vector3I neighborPosition, MyCubeBlockDefinition neighborDefinition, MyCubeBlockDefinition.MountPoint[] neighborMountPoints, MyBlockOrientation neighborOrientation, List<MyCubeBlockDefinition.MountPoint> otherMountPoints)
	{
		if (!thisMountPoint.Enabled)
		{
			return false;
		}
		BoundingBox boundingBox = new BoundingBox(currentMin - neighborPosition, currentMax - neighborPosition);
		TransformMountPoints(otherMountPoints, neighborDefinition, neighborMountPoints, ref neighborOrientation);
		foreach (MyCubeBlockDefinition.MountPoint otherMountPoint in otherMountPoints)
		{
			bool flag = thisDefinition.Id == neighborDefinition.Id;
			if ((!CheckMountsExclusionMask(thisMountPoint, otherMountPoint) || flag) && otherMountPoint.Enabled && CheckCouplingTags(thisMountPoint, otherMountPoint, flag) && (!MyFakes.ENABLE_TEST_BLOCK_CONNECTIVITY_CHECK || !(thisMountPointTransformedNormal + otherMountPoint.Normal != Vector3I.Zero)))
			{
				BoundingBox box = new BoundingBox(Vector3.Min(otherMountPoint.Start, otherMountPoint.End), Vector3.Max(otherMountPoint.Start, otherMountPoint.End));
				if (boundingBox.Intersects(box))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool CheckMountsExclusionMask(MyCubeBlockDefinition.MountPoint a, MyCubeBlockDefinition.MountPoint b)
	{
		if ((a.ExclusionMask & b.PropertiesMask) == 0)
		{
			return (a.PropertiesMask & b.ExclusionMask) != 0;
		}
		return true;
	}

	private static bool CheckCouplingTags(MyCubeBlockDefinition.MountPoint a, MyCubeBlockDefinition.MountPoint b, bool sameDefinitions)
	{
		if (!string.IsNullOrEmpty(a.CouplingTag) || !string.IsNullOrEmpty(b.CouplingTag))
		{
			if (sameDefinitions && !a.AllowCouplingWithItself && !b.AllowCouplingWithItself)
			{
				return false;
			}
			if (string.IsNullOrEmpty(a.CouplingTag) || string.IsNullOrEmpty(b.CouplingTag))
			{
				return false;
			}
			if (!a.CouplingTag.Contains(b.CouplingTag) && !b.CouplingTag.Contains(a.CouplingTag))
			{
				return false;
			}
		}
		return true;
	}

	public static bool CheckNeighborMountPointsForCompound(Vector3 currentMin, Vector3 currentMax, MyCubeBlockDefinition.MountPoint thisMountPoint, ref Vector3I thisMountPointTransformedNormal, MyCubeBlockDefinition thisDefinition, Vector3I neighborPosition, MyCubeBlockDefinition neighborDefinition, MyCubeBlockDefinition.MountPoint[] neighborMountPoints, MyBlockOrientation neighborOrientation, List<MyCubeBlockDefinition.MountPoint> otherMountPoints)
	{
		if (!thisMountPoint.Enabled)
		{
			return false;
		}
		BoundingBox boundingBox = new BoundingBox(currentMin - neighborPosition, currentMax - neighborPosition);
		TransformMountPoints(otherMountPoints, neighborDefinition, neighborMountPoints, ref neighborOrientation);
		foreach (MyCubeBlockDefinition.MountPoint otherMountPoint in otherMountPoints)
		{
			bool flag = thisDefinition.Id == neighborDefinition.Id;
			if ((!CheckMountsExclusionMask(thisMountPoint, otherMountPoint) || flag) && otherMountPoint.Enabled && CheckCouplingTags(thisMountPoint, otherMountPoint, flag) && (!MyFakes.ENABLE_TEST_BLOCK_CONNECTIVITY_CHECK || !(thisMountPointTransformedNormal - otherMountPoint.Normal != Vector3I.Zero)))
			{
				BoundingBox box = new BoundingBox(Vector3.Min(otherMountPoint.Start, otherMountPoint.End), Vector3.Max(otherMountPoint.Start, otherMountPoint.End));
				if (boundingBox.Intersects(box))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool CheckMountPointsForSide(MyCubeBlockDefinition defA, MyCubeBlockDefinition.MountPoint[] mountPointsA, ref MyBlockOrientation orientationA, ref Vector3I positionA, ref Vector3I normalA, MyCubeBlockDefinition defB, MyCubeBlockDefinition.MountPoint[] mountPointsB, ref MyBlockOrientation orientationB, ref Vector3I positionB)
	{
		TransformMountPoints(m_cacheMountPointsA, defA, mountPointsA, ref orientationA);
		TransformMountPoints(m_cacheMountPointsB, defB, mountPointsB, ref orientationB);
		return CheckMountPointsForSide(m_cacheMountPointsA, ref orientationA, ref positionA, defA.Id, ref normalA, m_cacheMountPointsB, ref orientationB, ref positionB, defB.Id);
	}

	public static bool CheckMountPointsForSide(List<MyCubeBlockDefinition.MountPoint> transormedA, ref MyBlockOrientation orientationA, ref Vector3I positionA, MyDefinitionId idA, ref Vector3I normalA, List<MyCubeBlockDefinition.MountPoint> transormedB, ref MyBlockOrientation orientationB, ref Vector3I positionB, MyDefinitionId idB)
	{
		Vector3I vector3I = positionB - positionA;
		Vector3I vector3I2 = -normalA;
		for (int i = 0; i < transormedA.Count; i++)
		{
			if (!transormedA[i].Enabled)
			{
				continue;
			}
			MyCubeBlockDefinition.MountPoint a = transormedA[i];
			if (a.Normal != normalA)
			{
				continue;
			}
			Vector3 min = Vector3.Min(a.Start, a.End);
			Vector3 max = Vector3.Max(a.Start, a.End);
			min -= (Vector3)vector3I;
			max -= (Vector3)vector3I;
			BoundingBox boundingBox = new BoundingBox(min, max);
			for (int j = 0; j < transormedB.Count; j++)
			{
				if (!transormedB[j].Enabled)
				{
					continue;
				}
				MyCubeBlockDefinition.MountPoint b = transormedB[j];
				if (!(b.Normal != vector3I2) && (!CheckMountsExclusionMask(a, b) || !(idA != idB)) && CheckCouplingTags(a, b, idA == idB))
				{
					BoundingBox box = new BoundingBox(Vector3.Min(b.Start, b.End), Vector3.Max(b.Start, b.End));
					if (boundingBox.Intersects(box))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static void ConvertNextGrid(bool placeOnly)
	{
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE_TIMEOUT, new StringBuilder(MyTexts.GetString(MyCommonTexts.ConvertingObjs)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
		{
			ConvertNextPrefab(m_prefabs, placeOnly);
		}, 1000));
	}

	private static void ConvertNextPrefab(List<MyObjectBuilder_CubeGrid[]> prefabs, bool placeOnly)
	{
		if (prefabs.Count <= 0)
		{
			return;
		}
		MyObjectBuilder_CubeGrid[] array = prefabs[0];
		_ = prefabs.Count;
		prefabs.RemoveAt(0);
		if (placeOnly)
		{
			float radius = GetBoundingSphereForGrids(array).Radius;
			m_maxDimensionPreviousRow = MathHelper.Max(radius, m_maxDimensionPreviousRow);
			if (prefabs.Count % 4 != 0)
			{
				m_newPositionForPlacedObject.X += 2f * radius + 10f;
			}
			else
			{
				m_newPositionForPlacedObject.X = 0f - (2f * radius + 10f);
				m_newPositionForPlacedObject.Z -= 2f * m_maxDimensionPreviousRow + 30f;
				m_maxDimensionPreviousRow = 0f;
			}
			PlacePrefabToWorld(array, MySector.MainCamera.Position + m_newPositionForPlacedObject);
			ConvertNextPrefab(m_prefabs, placeOnly);
			return;
		}
		List<MyCubeGrid> list = new List<MyCubeGrid>();
		MyObjectBuilder_CubeGrid[] array2 = array;
		foreach (MyObjectBuilder_CubeGrid objectBuilder in array2)
		{
			list.Add(MyEntities.CreateFromObjectBuilderAndAdd(objectBuilder, fadeIn: false) as MyCubeGrid);
		}
		ExportToObjFile(list, convertModelsFromSBC: true, exportObjAndSBC: false);
		foreach (MyCubeGrid item in list)
		{
			item.Close();
		}
	}

	private static BoundingSphere GetBoundingSphereForGrids(MyObjectBuilder_CubeGrid[] currentPrefab)
	{
		BoundingSphere result = new BoundingSphere(Vector3.Zero, float.MinValue);
		foreach (MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid in currentPrefab)
		{
			result.Include(myObjectBuilder_CubeGrid.CalculateBoundingSphere().Transform(myObjectBuilder_CubeGrid.PositionAndOrientation.HasValue ? myObjectBuilder_CubeGrid.PositionAndOrientation.Value.GetMatrix() : MatrixD.Identity));
		}
		return result;
	}

	public static void StartConverting(bool placeOnly)
	{
		string path = Path.Combine(MyFileSystem.UserDataPath, "SourceModels");
		if (!Directory.Exists(path))
		{
			return;
		}
		m_prefabs.Clear();
		string[] files = Directory.GetFiles(path, "*.zip");
		for (int i = 0; i < files.Length; i++)
		{
			foreach (string file in MyFileSystem.GetFiles(files[i], "*.sbc", MySearchOption.AllDirectories))
			{
				if (MyFileSystem.FileExists(file))
				{
					MyObjectBuilder_Definitions objectBuilder = null;
					MyObjectBuilderSerializerKeen.DeserializeXML(file, out objectBuilder);
					if (objectBuilder.Prefabs[0].CubeGrids != null)
					{
						m_prefabs.Add(objectBuilder.Prefabs[0].CubeGrids);
					}
				}
			}
		}
		ConvertNextPrefab(m_prefabs, placeOnly);
	}

	public static void ConvertPrefabsToObjs()
	{
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE_TIMEOUT, new StringBuilder(MyTexts.GetString(MyCommonTexts.ConvertingObjs)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
		{
			StartConverting(placeOnly: false);
		}, 1000));
	}

	public static void PackFiles(string path, string objectName)
	{
		if (!Directory.Exists(path))
		{
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.ExportToObjFailed), path))));
			return;
		}
		using (MyZipArchive arc = MyZipArchive.OpenOnFile(Path.Combine(path, objectName + "_objFiles.zip"), ZipArchiveMode.Create))
		{
			PackFilesToDirectory(path, "*.png", arc);
			PackFilesToDirectory(path, "*.obj", arc);
			PackFilesToDirectory(path, "*.mtl", arc);
		}
		using (MyZipArchive arc2 = MyZipArchive.OpenOnFile(Path.Combine(path, objectName + ".zip"), ZipArchiveMode.Create))
		{
			PackFilesToDirectory(path, objectName + ".png", arc2);
			PackFilesToDirectory(path, "*.sbc", arc2);
		}
		RemoveFilesFromDirectory(path, "*.png");
		RemoveFilesFromDirectory(path, "*.sbc");
		RemoveFilesFromDirectory(path, "*.obj");
		RemoveFilesFromDirectory(path, "*.mtl");
	}

	private static void RemoveFilesFromDirectory(string path, string fileType)
	{
		string[] files = Directory.GetFiles(path, fileType);
		for (int i = 0; i < files.Length; i++)
		{
			File.Delete(files[i]);
		}
	}

	private static void PackFilesToDirectory(string path, string searchString, MyZipArchive arc)
	{
		int startIndex = path.Length + 1;
		string[] files = Directory.GetFiles(path, searchString, SearchOption.AllDirectories);
		foreach (string text in files)
		{
			using FileStream fileStream = File.Open(text, FileMode.Open, FileAccess.Read, FileShare.Read);
			using Stream destination = arc.AddFile(text.Substring(startIndex), CompressionLevel.Optimal).GetStream();
			fileStream.CopyTo(destination, 4096);
		}
	}

	public static void ExportObject(MyCubeGrid baseGrid, bool convertModelsFromSBC, bool exportObjAndSBC = false)
	{
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE_TIMEOUT, new StringBuilder(MyTexts.GetString(MyCommonTexts.ExportingToObj)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
		{
			List<MyCubeGrid> list = new List<MyCubeGrid>();
			foreach (MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Node node in MyCubeGridGroups.Static.Logical.GetGroup(baseGrid).Nodes)
			{
				list.Add(node.NodeData);
			}
			ExportToObjFile(list, convertModelsFromSBC, exportObjAndSBC);
		}, 1000));
	}

	private static void ExportToObjFile(List<MyCubeGrid> baseGrids, bool convertModelsFromSBC, bool exportObjAndSBC)
	{
		materialID = 0;
		MyValueFormatter.GetFormatedDateTimeForFilename(DateTime.Now);
		string name = MyUtils.StripInvalidChars(baseGrids[0].DisplayName.Replace(' ', '_'));
		string path = MyFileSystem.UserDataPath;
		string path2 = "ExportedModels";
		if (!convertModelsFromSBC | exportObjAndSBC)
		{
			path = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			path2 = MyPerGameSettings.GameNameSafe + "_ExportedModels";
		}
		if (!MyClipboardComponent.HasAccess(baseGrids, MySession.Static.LocalPlayerId))
		{
			MyHudNotification notification = new MyHudNotification(MyCommonTexts.CubeBuilderNoBlueprintPermission, 2500, "Red");
			MyHud.Notifications.Add(notification);
			return;
		}
		string folder = Path.Combine(path, path2, name);
		int num = 0;
		while (Directory.Exists(folder))
		{
			num++;
			folder = Path.Combine(path, path2, $"{name}_{num:000}");
		}
		MyKeenUtils.CreateFolder(folder);
		if (!convertModelsFromSBC | exportObjAndSBC)
		{
			bool flag = false;
			string prefabPath = Path.Combine(folder, name + ".sbc");
			foreach (MyCubeGrid baseGrid in baseGrids)
			{
				foreach (MySlimBlock cubeBlock in baseGrid.CubeBlocks)
				{
					if (!cubeBlock.BlockDefinition.Context.IsBaseGame)
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				CreatePrefabFile(baseGrids, name, prefabPath);
				MyRenderProxy.TakeScreenshot(tumbnailMultiplier, Path.Combine(folder, name + ".png"), debug: false, ignoreSprites: true, showNotification: false);
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.OK, new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.ExportToObjComplete), folder)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
				{
					PackFiles(folder, name);
				}));
			}
			else
			{
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.ExportToObjModded), folder))));
			}
		}
		if (!(exportObjAndSBC | convertModelsFromSBC))
		{
			return;
		}
		List<Vector3> vertices = new List<Vector3>();
		List<TriangleWithMaterial> triangles = new List<TriangleWithMaterial>();
		List<Vector2> uvs = new List<Vector2>();
		List<MyExportModel.Material> materials = new List<MyExportModel.Material>();
		int currVerticesCount = 0;
		try
		{
			GetModelDataFromGrid(baseGrids, vertices, triangles, uvs, materials, currVerticesCount);
			string filename = Path.Combine(folder, name + ".obj");
			string matFilename = Path.Combine(folder, name + ".mtl");
			CreateObjFile(name, filename, matFilename, vertices, triangles, uvs, materials, currVerticesCount);
			List<renderColoredTextureProperties> list = new List<renderColoredTextureProperties>();
			CreateMaterialFile(folder, matFilename, materials, list);
			if (list.Count > 0)
			{
				MyRenderProxy.RenderColoredTextures(list);
			}
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE_TIMEOUT, new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.ExportToObjComplete), folder)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
			{
				ConvertNextGrid(placeOnly: false);
			}, 1000));
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine("Error while exporting to obj file.");
			MySandboxGame.Log.WriteLine(ex.ToString());
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.ExportToObjFailed), folder))));
		}
	}

	private static void CreatePrefabFile(List<MyCubeGrid> baseGrid, string name, string prefabPath)
	{
		Vector2I backBufferResolution = MyRenderProxy.BackBufferResolution;
		tumbnailMultiplier.X = 400f / (float)backBufferResolution.X;
		tumbnailMultiplier.Y = 400f / (float)backBufferResolution.Y;
		List<MyObjectBuilder_CubeGrid> list = new List<MyObjectBuilder_CubeGrid>();
		foreach (MyCubeGrid item in baseGrid)
		{
			list.Add((MyObjectBuilder_CubeGrid)item.GetObjectBuilder());
		}
		MyPrefabManager.SavePrefabToPath(name, prefabPath, list);
	}

	private static void GetModelDataFromGrid(List<MyCubeGrid> baseGrid, List<Vector3> vertices, List<TriangleWithMaterial> triangles, List<Vector2> uvs, List<MyExportModel.Material> materials, int currVerticesCount)
	{
		MatrixD matrixD = MatrixD.Invert(baseGrid[0].WorldMatrix);
		foreach (MyCubeGrid item in baseGrid)
		{
			MatrixD m = item.WorldMatrix * matrixD;
			foreach (KeyValuePair<Vector3I, MyCubeGridRenderCell> cell in item.RenderData.Cells)
			{
				foreach (KeyValuePair<MyCubePart, ConcurrentDictionary<uint, bool>> cubePart in cell.Value.CubeParts)
				{
					MyCubePart key = cubePart.Key;
					Vector3 colorMaskHSV = new Vector3(key.InstanceData.ColorMaskHSV.X, key.InstanceData.ColorMaskHSV.Y, key.InstanceData.ColorMaskHSV.Z);
					Vector2 offsetUV = new Vector2(key.InstanceData.GetTextureOffset(0), key.InstanceData.GetTextureOffset(1));
					ExtractModelDataForObj(key.Model, key.InstanceData.LocalMatrix * (Matrix)m, vertices, triangles, uvs, ref offsetUV, materials, ref currVerticesCount, colorMaskHSV);
				}
			}
			foreach (MySlimBlock block in item.GetBlocks())
			{
				if (block.FatBlock != null)
				{
					if (block.FatBlock is MyPistonBase)
					{
						block.FatBlock.UpdateOnceBeforeFrame();
					}
					ExtractModelDataForObj(block.FatBlock.Model, block.FatBlock.PositionComp.WorldMatrixRef * matrixD, vertices, triangles, uvs, ref Vector2.Zero, materials, ref currVerticesCount, block.ColorMaskHSV);
					ProcessChildrens(vertices, triangles, uvs, materials, ref currVerticesCount, block.FatBlock.PositionComp.WorldMatrixRef * matrixD, block.ColorMaskHSV, block.FatBlock.Hierarchy.Children);
				}
			}
		}
	}

	private static void CreateObjFile(string name, string filename, string matFilename, List<Vector3> vertices, List<TriangleWithMaterial> triangles, List<Vector2> uvs, List<MyExportModel.Material> materials, int currVerticesCount)
	{
		using StreamWriter streamWriter = new StreamWriter(filename);
		streamWriter.WriteLine("mtllib {0}", Path.GetFileName(matFilename));
		streamWriter.WriteLine();
		streamWriter.WriteLine("#");
		streamWriter.WriteLine("# {0}", name);
		streamWriter.WriteLine("#");
		streamWriter.WriteLine();
		streamWriter.WriteLine("# vertices");
		List<int> list = new List<int>(vertices.Count);
		Dictionary<Vector3D, int> dictionary = new Dictionary<Vector3D, int>(vertices.Count / 5);
		int num = 1;
		foreach (Vector3 vertex in vertices)
		{
			if (!dictionary.TryGetValue(vertex, out var value))
			{
				value = num++;
				dictionary.Add(vertex, value);
				streamWriter.WriteLine("v {0} {1} {2}", vertex.X, vertex.Y, vertex.Z);
			}
			list.Add(value);
		}
		dictionary = null;
		List<int> list2 = new List<int>(vertices.Count);
		Dictionary<Vector2, int> dictionary2 = new Dictionary<Vector2, int>(vertices.Count / 5);
		streamWriter.WriteLine("# {0} vertices", vertices.Count);
		streamWriter.WriteLine();
		streamWriter.WriteLine("# texture coordinates");
		num = 1;
		foreach (Vector2 uv in uvs)
		{
			if (!dictionary2.TryGetValue(uv, out var value2))
			{
				value2 = num++;
				dictionary2.Add(uv, value2);
				streamWriter.WriteLine("vt {0} {1}", uv.X, uv.Y);
			}
			list2.Add(value2);
		}
		dictionary2 = null;
		streamWriter.WriteLine("# {0} texture coords", uvs.Count);
		streamWriter.WriteLine();
		streamWriter.WriteLine("# faces");
		streamWriter.WriteLine("o {0}", name);
		int num2 = 0;
		foreach (MyExportModel.Material material in materials)
		{
			num2++;
			string exportedMaterialName = material.ExportedMaterialName;
			streamWriter.WriteLine();
			streamWriter.WriteLine("g {0}_part{1}", name, num2);
			streamWriter.WriteLine("usemtl {0}", exportedMaterialName);
			streamWriter.WriteLine("s off");
			for (int i = 0; i < triangles.Count; i++)
			{
				if (exportedMaterialName == triangles[i].material)
				{
					TriangleWithMaterial triangleWithMaterial = triangles[i];
					MyTriangleVertexIndices triangle = triangleWithMaterial.triangle;
					MyTriangleVertexIndices uvIndices = triangleWithMaterial.uvIndices;
					streamWriter.WriteLine("f {0}/{3} {1}/{4} {2}/{5}", list[triangle.I0 - 1], list[triangle.I1 - 1], list[triangle.I2 - 1], list2[uvIndices.I0 - 1], list2[uvIndices.I1 - 1], list2[uvIndices.I2 - 1]);
				}
			}
		}
		streamWriter.WriteLine("# {0} faces", triangles.Count);
	}

	private static void CreateMaterialFile(string folder, string matFilename, List<MyExportModel.Material> materials, List<renderColoredTextureProperties> texturesToRender)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		using StreamWriter streamWriter = new StreamWriter(matFilename);
		foreach (MyExportModel.Material material in materials)
		{
			string exportedMaterialName = material.ExportedMaterialName;
			streamWriter.WriteLine("newmtl {0}", exportedMaterialName);
			if (MyFakes.ENABLE_EXPORT_MTL_DIAGNOSTICS)
			{
				Vector3 colorMaskHSV = material.ColorMaskHSV;
				streamWriter.WriteLine("# HSV Mask: {0}", colorMaskHSV.ToString("F2"));
				streamWriter.WriteLine("# IsGlass: {0}", material.IsGlass);
				streamWriter.WriteLine("# AddMapsMap: {0}", material.AddMapsTexture ?? "Null");
				streamWriter.WriteLine("# AlphamaskMap: {0}", material.AlphamaskTexture ?? "Null");
				streamWriter.WriteLine("# ColorMetalMap: {0}", material.ColorMetalTexture ?? "Null");
				streamWriter.WriteLine("# NormalGlossMap: {0}", material.NormalGlossTexture ?? "Null");
			}
			if (!material.IsGlass)
			{
				streamWriter.WriteLine("Ka 1.000 1.000 1.000");
				streamWriter.WriteLine("Kd 1.000 1.000 1.000");
				streamWriter.WriteLine("Ks 0.100 0.100 0.100");
				streamWriter.WriteLine((material.AlphamaskTexture == null) ? "d 1.0" : "d 0.0");
			}
			else
			{
				streamWriter.WriteLine("Ka 0.000 0.000 0.000");
				streamWriter.WriteLine("Kd 0.000 0.000 0.000");
				streamWriter.WriteLine("Ks 0.900 0.900 0.900");
				streamWriter.WriteLine("d 0.350");
			}
			streamWriter.WriteLine("Ns 95.00");
			streamWriter.WriteLine("illum 2");
			if (material.ColorMetalTexture != null)
			{
				string format = exportedMaterialName + "_{0}.png";
				string text = string.Format(format, "ca");
				string text2 = string.Format(format, "ng");
				streamWriter.WriteLine("map_Ka {0}", text);
				streamWriter.WriteLine("map_Kd {0}", text);
				if (material.AlphamaskTexture != null)
				{
					streamWriter.WriteLine("map_d {0}", text);
				}
				bool flag = false;
				if (material.NormalGlossTexture != null)
				{
					if (dictionary.TryGetValue(material.NormalGlossTexture, out var value))
					{
						text2 = value;
					}
					else
					{
						flag = true;
						dictionary.Add(material.NormalGlossTexture, text2);
					}
					streamWriter.WriteLine("map_Bump {0}", text2);
				}
				texturesToRender.Add(new renderColoredTextureProperties
				{
					ColorMaskHSV = material.ColorMaskHSV,
					TextureAddMaps = material.AddMapsTexture,
					TextureAplhaMask = material.AlphamaskTexture,
					TextureColorMetal = material.ColorMetalTexture,
					TextureNormalGloss = (flag ? material.NormalGlossTexture : null),
					PathToSave_ColorAlpha = Path.Combine(folder, text),
					PathToSave_NormalGloss = Path.Combine(folder, text2)
				});
			}
			streamWriter.WriteLine();
		}
	}

	private static void ProcessChildrens(List<Vector3> vertices, List<TriangleWithMaterial> triangles, List<Vector2> uvs, List<MyExportModel.Material> materials, ref int currVerticesCount, Matrix parentMatrix, Vector3 HSV, ListReader<MyHierarchyComponentBase> childrens)
	{
		foreach (MyHierarchyComponentBase item in childrens)
		{
			VRage.ModAPI.IMyEntity entity = item.Container.Entity;
			MyModel model = (entity as MyEntity).Model;
			if (model != null)
			{
				ExtractModelDataForObj(model, entity.LocalMatrix * parentMatrix, vertices, triangles, uvs, ref Vector2.Zero, materials, ref currVerticesCount, HSV);
			}
			ProcessChildrens(vertices, triangles, uvs, materials, ref currVerticesCount, entity.LocalMatrix * parentMatrix, HSV, entity.Hierarchy.Children);
		}
	}

	public static void PlacePrefabsToWorld()
	{
		m_newPositionForPlacedObject = MySession.Static.ControlledEntity.Entity.PositionComp.GetPosition();
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE_TIMEOUT, new StringBuilder(MyTexts.GetString(MyCommonTexts.PlacingObjectsToScene)), null, null, null, null, null, (MyGuiScreenMessageBox.ResultEnum result) =>
		{
			StartConverting(placeOnly: true);
		}, 1000));
	}

	public static void PlacePrefabToWorld(MyObjectBuilder_CubeGrid[] currentPrefab, Vector3D position, List<MyCubeGrid> createdGrids = null)
	{
		Vector3D vector3D = Vector3D.Zero;
		Vector3D vector3D2 = Vector3D.Zero;
		bool flag = true;
		MyEntities.RemapObjectBuilderCollection(currentPrefab);
		foreach (MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid in currentPrefab)
		{
			if (myObjectBuilder_CubeGrid.PositionAndOrientation.HasValue)
			{
				if (flag)
				{
					vector3D2 = position - myObjectBuilder_CubeGrid.PositionAndOrientation.Value.Position;
					flag = false;
					vector3D = position;
				}
				else
				{
					vector3D = myObjectBuilder_CubeGrid.PositionAndOrientation.Value.Position + vector3D2;
				}
			}
			MyPositionAndOrientation value = myObjectBuilder_CubeGrid.PositionAndOrientation.Value;
			value.Position = vector3D;
			myObjectBuilder_CubeGrid.PositionAndOrientation = value;
			if (MyEntities.CreateFromObjectBuilder(myObjectBuilder_CubeGrid, fadeIn: false) is MyCubeGrid myCubeGrid)
			{
				myCubeGrid.ClearSymmetries();
				myCubeGrid.Physics.LinearVelocity = Vector3.Zero;
				myCubeGrid.Physics.AngularVelocity = Vector3.Zero;
				createdGrids?.Add(myCubeGrid);
				MyEntities.Add(myCubeGrid);
			}
		}
	}

	public static MyCubeGrid GetTargetGrid()
	{
		MyEntity myEntity = MyCubeBuilder.Static.FindClosestGrid();
		if (myEntity == null)
		{
			myEntity = GetTargetEntity();
		}
		return myEntity as MyCubeGrid;
	}

	public static MyEntity GetTargetEntity()
	{
		LineD ray = new LineD(MySector.MainCamera.Position, MySector.MainCamera.Position + MySector.MainCamera.ForwardVector * 10000f);
		m_tmpHitList.AssertEmpty();
		try
		{
			MyPhysics.CastRay(ray.From, ray.To, m_tmpHitList, 15);
			m_tmpHitList.RemoveAll((MyPhysics.HitInfo hit) => MySession.Static.ControlledEntity != null && hit.HkHitInfo.GetHitEntity() == MySession.Static.ControlledEntity.Entity);
			if (m_tmpHitList.Count == 0)
			{
				using (MyUtils.ReuseCollection(ref m_lineOverlapList))
				{
					MyGamePruningStructure.GetTopmostEntitiesOverlappingRay(ref ray, m_lineOverlapList);
					if (m_lineOverlapList.Count > 0)
					{
						return m_lineOverlapList[0].Element.GetTopMostParent();
					}
					return null;
				}
			}
			return m_tmpHitList[0].HkHitInfo.GetHitEntity() as MyEntity;
		}
		finally
		{
			m_tmpHitList.Clear();
		}
	}

	public static bool TryRayCastGrid(ref LineD worldRay, out MyCubeGrid hitGrid, out Vector3D worldHitPos)
	{
		try
		{
			MyPhysics.CastRay(worldRay.From, worldRay.To, m_tmpHitList);
			foreach (MyPhysics.HitInfo tmpHit in m_tmpHitList)
			{
				if (tmpHit.HkHitInfo.GetHitEntity() is MyCubeGrid myCubeGrid)
				{
					worldHitPos = tmpHit.Position;
					MyRenderProxy.DebugDrawAABB(new BoundingBoxD(worldHitPos - 0.01, worldHitPos + 0.01), Color.Wheat.ToVector3());
					hitGrid = myCubeGrid;
					return true;
				}
			}
			hitGrid = null;
			worldHitPos = default;
			return false;
		}
		finally
		{
			m_tmpHitList.Clear();
		}
	}

	public static bool TestBlockPlacementArea(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, ref Vector3D translation, ref Quaternion rotation, ref Vector3 halfExtents, ref BoundingBoxD localAabb, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool isProjected = false, bool wheelsAsCylinders = true)
	{
		MyCubeGrid touchingGrid;
		return TestBlockPlacementArea(targetGrid, ref settings, blockOrientation, blockDefinition, ref translation, ref rotation, ref halfExtents, ref localAabb, out touchingGrid, placingPlayer, ignoredEntity, ignoreFracturedPieces: false, testVoxel: true, isProjected, forceCheck: false, wheelsAsCylinders);
	}

	public static bool TestBlockPlacementAreaVanilla(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, ref Vector3D translationObsolete, ref Quaternion rotation, ref Vector3 halfExtentsObsolete, ref BoundingBoxD localAabb, out MyCubeGrid touchingGrid, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool ignoreFracturedPieces = false, bool testVoxel = true, bool isProjected = false, bool forceCheck = false)
	{
		touchingGrid = null;
		MatrixD m = targetGrid?.WorldMatrix ?? MatrixD.Identity;
		if (!MySession.IsInsideWorld(m.Translation))
		{
			return false;
		}
		Vector3 halfExtents = localAabb.HalfExtents;
		halfExtents += settings.SearchHalfExtentsDeltaAbsolute;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtents -= new Vector3(0.11f);
		}
		Vector3D translation = localAabb.TransformFast(ref m).Center;
		Quaternion.CreateFromRotationMatrix(in m).Normalize();
		if (testVoxel && settings.VoxelPlacement.HasValue && settings.VoxelPlacement.Value.PlacementMode != VoxelPlacementMode.Both)
		{
			bool flag = IsAabbInsideVoxel(m, localAabb, settings);
			if (settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.InVoxel)
			{
				flag = !flag;
			}
			if (flag)
			{
				return false;
			}
		}
		if (!MySessionComponentSafeZones.IsActionAllowed(localAabb.TransformFast(ref m), isProjected ? MySafeZoneAction.BuildingProjections : MySafeZoneAction.Building, 0L, placingPlayer))
		{
			return false;
		}
		if (blockDefinition != null && blockDefinition.UseModelIntersection)
		{
			MyModel modelOnlyData = MyModels.GetModelOnlyData(blockDefinition.Model);
			if (modelOnlyData != null)
			{
				modelOnlyData.CheckLoadingErrors(blockDefinition.Context, out var errorFound);
				if (errorFound)
				{
					MyDefinitionErrors.Add(blockDefinition.Context, "There was error during loading of model, please check log file.", TErrorSeverity.Error);
				}
			}
			if (modelOnlyData != null && modelOnlyData.HavokCollisionShapes != null)
			{
				blockOrientation.GetMatrix(out var result);
				Vector3.TransformNormal(ref blockDefinition.ModelOffset, ref result, out var result2);
				translation += result2;
				int num = modelOnlyData.HavokCollisionShapes.Length;
				HkShape[] array = new HkShape[num];
				for (int i = 0; i < num; i++)
				{
					array[i] = modelOnlyData.HavokCollisionShapes[i];
				}
				HkListShape hkListShape = new HkListShape(array, num, HkReferencePolicy.None);
				Quaternion quaternion = Quaternion.CreateFromForwardUp(Base6Directions.GetVector(blockOrientation.Forward), Base6Directions.GetVector(blockOrientation.Up));
				rotation *= quaternion;
				MyPhysics.GetPenetrationsShape(hkListShape, ref translation, ref rotation, m_physicsBoxQueryList, 7);
				hkListShape.Base.RemoveReference();
			}
			else
			{
				MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation, ref rotation, m_physicsBoxQueryList, 7);
			}
		}
		else
		{
			MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation, ref rotation, m_physicsBoxQueryList, 7);
		}
		m_lastQueryBox.Value.HalfExtents = halfExtents;
		m_lastQueryTransform = MatrixD.CreateFromQuaternion(rotation);
		m_lastQueryTransform.Translation = translation;
		return TestPlacementAreaInternal(targetGrid, ref settings, blockDefinition, blockOrientation, ref localAabb, ignoredEntity, ref m, out touchingGrid, dynamicBuildMode: false, ignoreFracturedPieces, forceCheck);
	}

	public static bool TestBlockPlacementArea(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, ref Vector3D translationObsolete, ref Quaternion rotation, ref Vector3 halfExtentsObsolete, ref BoundingBoxD localAabb, out MyCubeGrid touchingGrid, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool ignoreFracturedPieces = false, bool testVoxel = true, bool isProjected = false, bool forceCheck = false, bool wheelsAsCylinders = true)
	{
		if (blockDefinition.UseVanillaPlacementDetection)
		{
			return TestBlockPlacementAreaVanilla(targetGrid, ref settings, blockOrientation, blockDefinition, ref translationObsolete, ref rotation, ref halfExtentsObsolete, ref localAabb, out touchingGrid, placingPlayer, ignoredEntity, ignoreFracturedPieces, testVoxel, isProjected, forceCheck);
		}
		touchingGrid = null;
		MatrixD m = targetGrid?.WorldMatrix ?? MatrixD.Identity;
		if (!MySession.IsInsideWorld(m.Translation))
		{
			return false;
		}
		Vector3 halfExtents = localAabb.HalfExtents;
		halfExtents += settings.SearchHalfExtentsDeltaAbsolute;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtents -= new Vector3(0.11f);
		}
		Vector3D translation = localAabb.TransformFast(ref m).Center;
		Quaternion.CreateFromRotationMatrix(in m).Normalize();
		if (testVoxel && settings.VoxelPlacement.HasValue && settings.VoxelPlacement.Value.PlacementMode != VoxelPlacementMode.Both)
		{
			bool flag = IsAabbInsideVoxel(m, localAabb, settings);
			if (settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.InVoxel)
			{
				flag = !flag;
			}
			if (flag)
			{
				return false;
			}
		}
		if (!MySessionComponentSafeZones.IsActionAllowed(localAabb.TransformFast(ref m), isProjected ? MySafeZoneAction.BuildingProjections : MySafeZoneAction.Building, 0L, placingPlayer))
		{
			return false;
		}
		HkShape shape;
		if (blockDefinition != null)
		{
			MyModel modelOnlyData = MyModels.GetModelOnlyData(blockDefinition.Model);
			if (modelOnlyData != null && modelOnlyData.HavokCollisionShapes != null)
			{
				blockOrientation.GetMatrix(out var result);
				Vector3.TransformNormal(ref blockDefinition.ModelOffset, ref result, out var result2);
				translation += result2;
				int num = modelOnlyData.HavokCollisionShapes.Length;
				HkShape[] array = new HkShape[num];
				for (int i = 0; i < num; i++)
				{
					array[i] = modelOnlyData.HavokCollisionShapes[i];
				}
				shape = new HkListShape(array, num, HkReferencePolicy.None);
				Quaternion quaternion = Quaternion.CreateFromForwardUp(Base6Directions.GetVector(blockOrientation.Forward), Base6Directions.GetVector(blockOrientation.Up));
				rotation *= quaternion;
			}
			else if (blockDefinition.CubeDefinition != null && blockDefinition.CubeDefinition.CubeTopology != MyCubeTopology.StandaloneBox)
			{
				List<HkShape> list = new List<HkShape>();
				MyCubeBlockCollector.AddConvexShape(Vector3I.Zero, Vector3I.Zero, blockDefinition, blockOrientation, targetGrid.GridSize, list);
				HkShape[] array2 = list.ToArray();
				shape = new HkListShape(array2, array2.Length, HkReferencePolicy.None);
			}
			else
			{
				shape = new HkBoxShape(halfExtents);
			}
		}
		else
		{
			shape = new HkBoxShape(halfExtents);
		}
		if (wheelsAsCylinders && IntersectsWithWheel(ref m, ref rotation, ref localAabb, ref shape, ref rotation, ignoredEntity))
		{
			return false;
		}
		MyPhysics.GetPenetrationsShape(shape, ref translation, ref rotation, m_physicsBoxQueryList, 7);
		m_lastQueryBox.Value.HalfExtents = halfExtents;
		m_lastQueryTransform = MatrixD.CreateFromQuaternion(rotation);
		m_lastQueryTransform.Translation = translation;
		bool result3 = TestPlacementAreaInternal2(shape, rotation, targetGrid, ref settings, blockDefinition, blockOrientation, ref localAabb, ignoredEntity, ref m, out touchingGrid, dynamicBuildMode: false, ignoreFracturedPieces, forceCheck);
		shape.Base.RemoveReference();
		return result3;
	}

	private static bool IntersectsWithWheel(ref MatrixD worldMatrix, ref Quaternion rotation, ref BoundingBoxD localAabb, ref HkShape shape, ref Quaternion shapeRotation, MyEntity ignoredEntity)
	{
		Vector3 halfExtents = (Vector3)localAabb.HalfExtents * 2f + Vector3.Half;
		HkBoxShape hkBoxShape = new HkBoxShape(halfExtents);
		Vector3D translation = localAabb.TransformFast(ref worldMatrix).Center;
		Quaternion quaternion = Quaternion.CreateFromRotationMatrix(in worldMatrix);
		quaternion.Normalize();
		m_physicsBoxQueryList2.Clear();
		MyPhysics.GetPenetrationsShape(hkBoxShape, ref translation, ref rotation, m_physicsBoxQueryList2, 7);
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && MyDebugDrawSettings.DEBUG_DRAW_PHYSICS)
		{
			int shapeIndex = 0;
			MyPhysicsDebugDraw.DrawCollisionShape(hkBoxShape, MatrixD.CreateFromQuaternion(quaternion) * MatrixD.CreateTranslation(translation), 0.3f, ref shapeIndex, "TstBox2");
		}
		hkBoxShape.Base.RemoveReference();
		foreach (HkBodyCollision item in m_physicsBoxQueryList2)
		{
			if (!(item.Body.GetEntity(0u) is MyEntity myEntity))
			{
				continue;
			}
			MyEntity topMostParent = myEntity.GetTopMostParent();
			if (topMostParent.GetPhysicsBody() == null || (ignoredEntity != null && (myEntity == ignoredEntity || ShouldEntityBeIgnored(ignoredEntity, myEntity))) || (myEntity.Physics != null && myEntity.Physics.IsPhantom))
			{
				continue;
			}
			MyPhysicsComponentBase physics = topMostParent.Physics;
			if ((physics == null || !physics.IsPhantom) && topMostParent is MyCubeGrid { BlocksCount: 1 } myCubeGrid && myCubeGrid.GetBlocks().First().FatBlock is MyWheel myWheel && myWheel.SlimBlock.BlockDefinition.WheelPlacementPlacementCollider != null && myWheel.Stator != null)
			{
				MatrixD worldMatrix2 = worldMatrix;
				worldMatrix2.Translation -= worldMatrix.Forward * localAabb.Center.Z + worldMatrix.Left * localAabb.Center.X - worldMatrix.Up * localAabb.Center.Y;
				if (!TestPlacementForWheel(shape, shapeRotation, worldMatrix2, item, myWheel.WorldMatrix, myWheel.SlimBlock.BlockDefinition))
				{
					m_physicsBoxQueryList2.Clear();
					return true;
				}
			}
		}
		m_physicsBoxQueryList2.Clear();
		return false;
	}

	public static bool TestPlacementAreaCube(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, Vector3I min, Vector3I max, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool ignoreFracturedPieces = false, bool isProjected = false, bool forceCheck = false)
	{
		MyCubeGrid touchingGrid = null;
		return TestPlacementAreaCube(targetGrid, ref settings, min, max, blockOrientation, blockDefinition, out touchingGrid, placingPlayer, ignoredEntity, ignoreFracturedPieces, isProjected, forceCheck);
	}

	public static bool TestPlacementAreaCube(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, Vector3I min, Vector3I max, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, out MyCubeGrid touchingGrid, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool ignoreFracturedPieces = false, bool isProjected = false, bool forceCheck = false, bool wheelsAsCylinders = true)
	{
		touchingGrid = null;
		MatrixD matrixD = targetGrid?.WorldMatrix ?? MatrixD.Identity;
		if (!MySession.IsInsideWorld(matrixD.Translation))
		{
			return false;
		}
		float num = targetGrid?.GridSize ?? MyDefinitionManager.Static.GetCubeSize(MyCubeSize.Large);
		Vector3 halfExtentsObsolete = ((max - min) * num + num) / 2f;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtentsObsolete -= new Vector3(0.11f);
		}
		else
		{
			halfExtentsObsolete -= new Vector3(0.03f, 0.03f, 0.03f);
		}
		MatrixD matrix = MatrixD.CreateTranslation((max + min) * 0.5f * num) * matrixD;
		BoundingBoxD localAabb = BoundingBoxD.CreateInvalid();
		localAabb.Include(min * num - num / 2f);
		localAabb.Include(max * num + num / 2f);
		Vector3D translationObsolete = matrix.Translation;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in matrix);
		return TestBlockPlacementArea(targetGrid, ref settings, blockOrientation, blockDefinition, ref translationObsolete, ref rotation, ref halfExtentsObsolete, ref localAabb, out touchingGrid, placingPlayer, ignoredEntity, ignoreFracturedPieces, testVoxel: true, isProjected, forceCheck, wheelsAsCylinders);
	}

	public static bool TestPlacementAreaCubeNoAABBInflate(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, Vector3I min, Vector3I max, MyBlockOrientation blockOrientation, MyCubeBlockDefinition blockDefinition, out MyCubeGrid touchingGrid, ulong placingPlayer = 0uL, MyEntity ignoredEntity = null, bool isProjected = false, bool wheelsAsCylinders = true)
	{
		touchingGrid = null;
		MatrixD matrixD = targetGrid?.WorldMatrix ?? MatrixD.Identity;
		if (!MySession.IsInsideWorld(matrixD.Translation))
		{
			return false;
		}
		float num = targetGrid?.GridSize ?? MyDefinitionManager.Static.GetCubeSize(MyCubeSize.Large);
		Vector3 halfExtentsObsolete = ((max - min) * num + num) / 2f;
		MatrixD matrix = MatrixD.CreateTranslation((max + min) * 0.5f * num) * matrixD;
		BoundingBoxD localAabb = BoundingBoxD.CreateInvalid();
		localAabb.Include(min * num - num / 2f);
		localAabb.Include(max * num + num / 2f);
		Vector3D translationObsolete = matrix.Translation;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in matrix);
		return TestBlockPlacementArea(targetGrid, ref settings, blockOrientation, blockDefinition, ref translationObsolete, ref rotation, ref halfExtentsObsolete, ref localAabb, out touchingGrid, placingPlayer, ignoredEntity, ignoreFracturedPieces: false, testVoxel: true, isProjected, forceCheck: false, wheelsAsCylinders);
	}

	public static bool TestPlacementArea(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, BoundingBoxD localAabb, bool dynamicBuildMode, MyEntity ignoredEntity = null)
	{
		MatrixD m = targetGrid.WorldMatrix;
		if (!MySession.IsInsideWorld(m.Translation))
		{
			return false;
		}
		Vector3 halfExtents = localAabb.HalfExtents;
		halfExtents += settings.SearchHalfExtentsDeltaAbsolute;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtents -= new Vector3(0.11f);
		}
		Vector3D translation = localAabb.TransformFast(ref m).Center;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in m);
		rotation.Normalize();
		MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation, ref rotation, m_physicsBoxQueryList, 18);
		m_lastQueryBox.Value.HalfExtents = halfExtents;
		m_lastQueryTransform = MatrixD.CreateFromQuaternion(rotation);
		m_lastQueryTransform.Translation = translation;
		MyCubeGrid touchingGrid;
		return TestPlacementAreaInternal(targetGrid, ref settings, null, null, ref localAabb, ignoredEntity, ref m, out touchingGrid, dynamicBuildMode);
	}

	public static bool TestPlacementArea(MyCubeGrid targetGrid, bool targetGridIsStatic, ref MyGridPlacementSettings settings, BoundingBoxD localAabb, bool dynamicBuildMode, MyEntity ignoredEntity = null, bool testVoxel = true, bool testPhysics = true, bool useSingleBlockGridSettings = true)
	{
		MatrixD m = targetGrid.WorldMatrix;
		if (!MySession.IsInsideWorld(m.Translation))
		{
			return false;
		}
		Vector3 halfExtents = localAabb.HalfExtents;
		halfExtents += settings.SearchHalfExtentsDeltaAbsolute;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtents -= new Vector3(0.11f);
		}
		Vector3D translation = localAabb.TransformFast(ref m).Center;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in m);
		rotation.Normalize();
		if (useSingleBlockGridSettings && targetGrid.CubeBlocks.Count == 1)
		{
			MySlimBlock mySlimBlock = targetGrid.CubeBlocks.First();
			if (mySlimBlock.BlockDefinition.SingleBlockGridVoxelPlacement.HasValue)
			{
				settings.VoxelPlacement = mySlimBlock.BlockDefinition.SingleBlockGridVoxelPlacement;
			}
		}
		if (testVoxel && settings.VoxelPlacement.HasValue && settings.VoxelPlacement.Value.PlacementMode != VoxelPlacementMode.Both)
		{
			bool flag = IsAabbInsideVoxel(m, localAabb, settings);
			if (settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.InVoxel)
			{
				flag = !flag;
			}
			if (flag)
			{
				return false;
			}
		}
		bool result = true;
		if (testPhysics)
		{
			MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation, ref rotation, m_physicsBoxQueryList, 7);
			m_lastQueryBox.Value.HalfExtents = halfExtents;
			m_lastQueryTransform = MatrixD.CreateFromQuaternion(rotation);
			m_lastQueryTransform.Translation = translation;
			result = TestPlacementAreaInternal(targetGrid, targetGridIsStatic, ref settings, null, null, ref localAabb, ignoredEntity, ref m, out var _, dynamicBuildMode);
		}
		return result;
	}

	public static bool IsAabbInsideVoxel(MatrixD worldMatrix, BoundingBoxD localAabb, MyGridPlacementSettings settings)
	{
		MyVoxelBase insideVoxel;
		return IsAabbInsideVoxel(worldMatrix, localAabb, settings, out insideVoxel);
	}

	internal static bool IsAabbInsideVoxel(MatrixD worldMatrix, BoundingBoxD localAabb, MyGridPlacementSettings settings, out MyVoxelBase insideVoxel)
	{
		insideVoxel = null;
		if (!settings.VoxelPlacement.HasValue)
		{
			return false;
		}
		BoundingBoxD box = localAabb.TransformFast(ref worldMatrix);
		List<MyVoxelBase> list = new List<MyVoxelBase>();
		MyGamePruningStructure.GetAllVoxelMapsInBox(ref box, list);
		foreach (MyVoxelBase item in list)
		{
			MyVoxelBase myVoxelBase = (insideVoxel = item);
			if (settings.VoxelPlacement.Value.PlacementMode != VoxelPlacementMode.Volumetric && myVoxelBase.IsAnyAabbCornerInside(ref worldMatrix, localAabb))
			{
				return true;
			}
			if (settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.Volumetric && !TestPlacementVoxelMapPenetration(myVoxelBase, settings, ref localAabb, ref worldMatrix))
			{
				return true;
			}
		}
		return false;
	}

	public static bool TestBlockPlacementArea(MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, MatrixD worldMatrix, ref MyGridPlacementSettings settings, BoundingBoxD localAabb, bool dynamicBuildMode, MyEntity ignoredEntity = null, bool testVoxel = true)
	{
		if (!MySession.IsInsideWorld(worldMatrix.Translation))
		{
			return false;
		}
		Vector3 halfExtents = localAabb.HalfExtents;
		halfExtents += settings.SearchHalfExtentsDeltaAbsolute;
		if (MyFakes.ENABLE_BLOCK_PLACING_IN_OCCUPIED_AREA)
		{
			halfExtents -= new Vector3(0.11f);
		}
		Vector3D translation = localAabb.TransformFast(ref worldMatrix).Center;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in worldMatrix);
		rotation.Normalize();
		MyGridPlacementSettings settings2 = settings;
		if (dynamicBuildMode && blockDefinition.CubeSize == MyCubeSize.Large)
		{
			settings2.VoxelPlacement = new VoxelPlacementSettings
			{
				PlacementMode = VoxelPlacementMode.Both
			};
		}
		if (testVoxel && !TestVoxelPlacement(blockDefinition, settings2, dynamicBuildMode, worldMatrix, localAabb))
		{
			return false;
		}
		MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation, ref rotation, m_physicsBoxQueryList, 7);
		m_lastQueryBox.Value.HalfExtents = halfExtents;
		m_lastQueryTransform = MatrixD.CreateFromQuaternion(rotation);
		m_lastQueryTransform.Translation = translation;
		MyCubeGrid touchingGrid;
		return TestPlacementAreaInternal(null, ref settings2, blockDefinition, blockOrientation, ref localAabb, ignoredEntity, ref worldMatrix, out touchingGrid, dynamicBuildMode);
	}

	public static bool TestVoxelPlacement(MyCubeBlockDefinition blockDefinition, MyGridPlacementSettings settingsCopy, bool dynamicBuildMode, MatrixD worldMatrix, BoundingBoxD localAabb)
	{
		if (blockDefinition.VoxelPlacement.HasValue)
		{
			settingsCopy.VoxelPlacement = (dynamicBuildMode ? blockDefinition.VoxelPlacement.Value.DynamicMode : blockDefinition.VoxelPlacement.Value.StaticMode);
		}
		if (!MySession.IsInsideWorld(worldMatrix.Translation))
		{
			return false;
		}
		if (settingsCopy.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.None)
		{
			return false;
		}
		if (settingsCopy.VoxelPlacement.Value.PlacementMode != VoxelPlacementMode.Both)
		{
			bool flag = IsAabbInsideVoxel(worldMatrix, localAabb, settingsCopy);
			if (settingsCopy.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.InVoxel)
			{
				flag = !flag;
			}
			if (flag)
			{
				return false;
			}
		}
		return true;
	}

	private static void ExtractModelDataForObj(MyModel model, Matrix matrix, List<Vector3> vertices, List<TriangleWithMaterial> triangles, List<Vector2> uvs, ref Vector2 offsetUV, List<MyExportModel.Material> materials, ref int currVerticesCount, Vector3 colorMaskHSV)
	{
		if (!model.HasUV)
		{
			model.LoadUV = true;
			model.UnloadData();
			model.LoadData();
		}
		MyExportModel myExportModel = new MyExportModel(model);
		int verticesCount = myExportModel.GetVerticesCount();
		List<HalfVector2> uVsForModel = GetUVsForModel(myExportModel, verticesCount);
		if (uVsForModel.Count != verticesCount)
		{
			return;
		}
		List<MyExportModel.Material> list = CreateMaterialsForModel(materials, colorMaskHSV, myExportModel);
		for (int i = 0; i < verticesCount; i++)
		{
			vertices.Add(Vector3.Transform(myExportModel.GetVertex(i), matrix));
			Vector2 vector = uVsForModel[i].ToVector2() / myExportModel.PatternScale + offsetUV;
			uvs.Add(new Vector2(vector.X, 0f - vector.Y));
		}
		for (int j = 0; j < myExportModel.GetTrianglesCount(); j++)
		{
			int num = -1;
			for (int k = 0; k < list.Count; k++)
			{
				if (j <= list[k].LastTri)
				{
					num = k;
					break;
				}
			}
			MyTriangleVertexIndices triangle = myExportModel.GetTriangle(j);
			string material = "EmptyMaterial";
			if (num != -1)
			{
				material = list[num].ExportedMaterialName;
			}
			triangles.Add(new TriangleWithMaterial
			{
				material = material,
				triangle = new MyTriangleVertexIndices(triangle.I0 + 1 + currVerticesCount, triangle.I1 + 1 + currVerticesCount, triangle.I2 + 1 + currVerticesCount),
				uvIndices = new MyTriangleVertexIndices(triangle.I0 + 1 + currVerticesCount, triangle.I1 + 1 + currVerticesCount, triangle.I2 + 1 + currVerticesCount)
			});
		}
		currVerticesCount += verticesCount;
	}

	private static List<HalfVector2> GetUVsForModel(MyExportModel renderModel, int modelVerticesCount)
	{
		HalfVector2[] texCoords = renderModel.GetTexCoords();
		if (texCoords == null)
		{
			return new List<HalfVector2>();
		}
		return texCoords.ToList();
	}

	private static List<MyExportModel.Material> CreateMaterialsForModel(List<MyExportModel.Material> materials, Vector3 colorMaskHSV, MyExportModel renderModel)
	{
		List<MyExportModel.Material> materials2 = renderModel.GetMaterials();
		List<MyExportModel.Material> list = new List<MyExportModel.Material>(materials2.Count);
		foreach (MyExportModel.Material item2 in materials2)
		{
			MyExportModel.Material? material = null;
			foreach (MyExportModel.Material material2 in materials)
			{
				if ((double)(colorMaskHSV - material2.ColorMaskHSV).AbsMax() < 0.01 && item2.EqualsMaterialWise(material2))
				{
					material = material2;
					break;
				}
			}
			MyExportModel.Material item = item2;
			item.ColorMaskHSV = colorMaskHSV;
			if (material.HasValue)
			{
				item.ExportedMaterialName = material.Value.ExportedMaterialName;
			}
			else
			{
				materialID++;
				item.ExportedMaterialName = "material_" + materialID;
				materials.Add(item);
			}
			list.Add(item);
		}
		return list;
	}

	private static MyCubePart[] GetCubeParts(MyStringHash skinSubtypeId, MyCubeBlockDefinition block, Vector3I position, MatrixD rotation, float gridSize, float gridScale)
	{
		List<string> list = new List<string>();
		List<MatrixD> list2 = new List<MatrixD>();
		List<Vector3> outLocalNormals = new List<Vector3>();
		List<Vector4UByte> list3 = new List<Vector4UByte>();
		GetCubeParts(block, position, rotation, gridSize, list, list2, outLocalNormals, list3, topologyCheck: true);
		MyCubePart[] array = new MyCubePart[list.Count];
		for (int i = 0; i < array.Length; i++)
		{
			MyCubePart myCubePart = new MyCubePart();
			MyModel modelOnlyData = MyModels.GetModelOnlyData(list[i]);
			modelOnlyData.Rescale(gridScale);
			myCubePart.Init(modelOnlyData, skinSubtypeId, list2[i], gridScale);
			myCubePart.InstanceData.SetTextureOffset(list3[i]);
			array[i] = myCubePart;
		}
		return array;
	}

	private static bool TestPlacementAreaInternal(MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, ref BoundingBoxD localAabb, MyEntity ignoredEntity, ref MatrixD worldMatrix, out MyCubeGrid touchingGrid, bool dynamicBuildMode = false, bool ignoreFracturedPieces = false, bool forceCheck = false)
	{
		return TestPlacementAreaInternal(targetGrid, targetGrid?.IsStatic ?? (!dynamicBuildMode), ref settings, blockDefinition, blockOrientation, ref localAabb, ignoredEntity, ref worldMatrix, out touchingGrid, dynamicBuildMode, ignoreFracturedPieces, forceCheck);
	}

	private static bool TestPlacementAreaInternal2(HkShape shape, Quaternion shapeRotation, MyCubeGrid targetGrid, ref MyGridPlacementSettings settings, MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, ref BoundingBoxD localAabb, MyEntity ignoredEntity, ref MatrixD worldMatrix, out MyCubeGrid touchingGrid, bool dynamicBuildMode = false, bool ignoreFracturedPieces = false, bool forceCheck = false, bool wheelsAsCylinders = true)
	{
		return TestPlacementAreaInternal2(shape, shapeRotation, targetGrid, targetGrid?.IsStatic ?? (!dynamicBuildMode), ref settings, blockDefinition, blockOrientation, ref localAabb, ignoredEntity, ref worldMatrix, out touchingGrid, dynamicBuildMode, ignoreFracturedPieces, forceCheck, wheelsAsCylinders);
	}

	private static bool TestPlacementAreaInternalWithEntities(MyCubeGrid targetGrid, bool targetGridIsStatic, ref MyGridPlacementSettings settings, ref BoundingBoxD localAabb, MyEntity ignoredEntity, ref MatrixD worldMatrix, bool dynamicBuildMode = false)
	{
		MyCubeGrid touchingGrid = null;
		float gridSize = targetGrid.GridSize;
		bool flag = targetGridIsStatic;
		localAabb.TransformFast(ref worldMatrix);
		bool entityOverlap = false;
		bool touchingStaticGrid = false;
		foreach (MyEntity tmpResult in m_tmpResultList)
		{
			if ((ignoredEntity != null && (tmpResult == ignoredEntity || tmpResult.GetTopMostParent() == ignoredEntity)) || tmpResult.Physics == null)
			{
				continue;
			}
			if (tmpResult is MyCubeGrid myCubeGrid)
			{
				if (flag != myCubeGrid.IsStatic || gridSize == myCubeGrid.GridSize)
				{
					TestGridPlacement(ref settings, ref worldMatrix, ref touchingGrid, gridSize, flag, ref localAabb, null, null, ref entityOverlap, ref touchingStaticGrid, myCubeGrid);
					if (entityOverlap)
					{
						break;
					}
				}
			}
			else if (tmpResult is MyCharacter myCharacter && myCharacter.PositionComp.WorldAABB.Intersects(targetGrid.PositionComp.WorldAABB))
			{
				entityOverlap = true;
				break;
			}
		}
		m_tmpResultList.Clear();
		if (entityOverlap)
		{
			return false;
		}
		_ = targetGrid.IsStatic;
		return true;
	}

	private static void TestGridPlacement(ref MyGridPlacementSettings settings, ref MatrixD worldMatrix, ref MyCubeGrid touchingGrid, float gridSize, bool isStatic, ref BoundingBoxD localAABB, MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, ref bool entityOverlap, ref bool touchingStaticGrid, MyCubeGrid grid, MyCubeGrid targetedGrid = null, bool forceCheck = false)
	{
		BoundingBoxD boundingBoxD = localAABB.TransformFast(ref worldMatrix);
		MatrixD m = grid.PositionComp.WorldMatrixNormalizedInv;
		boundingBoxD.TransformFast(ref m);
		Vector3D position = Vector3D.Transform(localAABB.Min, worldMatrix);
		Vector3D position2 = Vector3D.Transform(localAABB.Max, worldMatrix);
		Vector3D value = Vector3D.Transform(position, m);
		Vector3D value2 = Vector3D.Transform(position2, m);
		Vector3D vector3D = Vector3D.Min(value, value2);
		Vector3D vector3D2 = Vector3D.Max(value, value2);
		Vector3D value3 = (vector3D + gridSize / 2f) / grid.GridSize;
		Vector3D value4 = (vector3D2 - gridSize / 2f) / grid.GridSize;
		Vector3I value5 = Vector3I.Round(value3);
		Vector3I value6 = Vector3I.Round(value4);
		Vector3I min = Vector3I.Min(value5, value6);
		Vector3I max = Vector3I.Max(value5, value6);
		MyPhysicsBody physicsBody = grid.GetPhysicsBody();
		if (!forceCheck && targetedGrid != null && physicsBody != null)
		{
			HkBoxShape hkBoxShape = new HkBoxShape(targetedGrid.PositionComp.LocalAABB.HalfExtents);
			MatrixD m2 = grid.PositionComp.WorldMatrixRef;
			MatrixD m3 = targetedGrid.PositionComp.WorldMatrixRef;
			m3.Translation -= m2.Translation;
			m2.Translation = Vector3D.Zero;
			Matrix transform = m2;
			Matrix transform2 = m3;
			entityOverlap = MyPhysics.IsPenetratingShapeShape(physicsBody.GetShape(), ref transform, hkBoxShape, ref transform2);
		}
		else if (!grid.CanAddCubes(min, max))
		{
			entityOverlap = true;
		}
		else if (settings.CanAnchorToStaticGrid && grid.IsTouchingAnyNeighbor(min, max))
		{
			touchingStaticGrid = true;
			if (touchingGrid == null)
			{
				touchingGrid = grid;
			}
		}
	}

	private static bool TestPlacementAreaInternal(MyCubeGrid targetGrid, bool targetGridIsStatic, ref MyGridPlacementSettings settings, MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, ref BoundingBoxD localAabb, MyEntity ignoredEntity, ref MatrixD worldMatrix, out MyCubeGrid touchingGrid, bool dynamicBuildMode = false, bool ignoreFracturedPieces = false, bool forceCheck = false)
	{
		touchingGrid = null;
		float num = targetGrid?.GridSize ?? ((blockDefinition != null) ? MyDefinitionManager.Static.GetCubeSize(blockDefinition.CubeSize) : MyDefinitionManager.Static.GetCubeSize(MyCubeSize.Large));
		bool flag = targetGridIsStatic;
		bool entityOverlap = false;
		bool touchingStaticGrid = false;
		foreach (HkBodyCollision physicsBoxQuery in m_physicsBoxQueryList)
		{
			if (!(physicsBoxQuery.Body.GetEntity(0u) is MyEntity myEntity) || myEntity.GetTopMostParent().GetPhysicsBody() == null || (ignoredEntity != null && (myEntity == ignoredEntity || ShouldEntityBeIgnored(ignoredEntity, myEntity))) || (myEntity.Physics != null && myEntity.Physics.IsPhantom))
			{
				continue;
			}
			MyPhysicsComponentBase physics = myEntity.GetTopMostParent().Physics;
			if (physics != null && physics.IsPhantom)
			{
				continue;
			}
			MyCubeGrid myCubeGrid = myEntity.GetTopMostParent() as MyCubeGrid;
			if (myCubeGrid != null && myCubeGrid.BlocksCount == 1 && myCubeGrid.GetBlocks().First().FatBlock is MyWheel)
			{
				continue;
			}
			if (myCubeGrid != null && ((flag && myCubeGrid.IsStatic) || (MyFakes.ENABLE_DYNAMIC_SMALL_GRID_MERGING && !flag && !myCubeGrid.IsStatic && blockDefinition != null && blockDefinition.CubeSize == myCubeGrid.GridSizeEnum) || (flag && myCubeGrid.IsStatic && blockDefinition != null && blockDefinition.CubeSize == myCubeGrid.GridSizeEnum)))
			{
				if (flag == myCubeGrid.IsStatic && num != myCubeGrid.GridSize)
				{
					continue;
				}
				if (!IsOrientationsAligned(myCubeGrid.WorldMatrix, worldMatrix))
				{
					entityOverlap = true;
					continue;
				}
				TestGridPlacement(ref settings, ref worldMatrix, ref touchingGrid, num, flag, ref localAabb, blockDefinition, blockOrientation, ref entityOverlap, ref touchingStaticGrid, myCubeGrid, targetGrid, forceCheck);
				if (entityOverlap)
				{
					break;
				}
				continue;
			}
			entityOverlap = true;
			break;
		}
		m_tmpResultList.Clear();
		m_physicsBoxQueryList.Clear();
		if (entityOverlap)
		{
			return false;
		}
		return true;
	}

	public static bool TestPlacementForWheel(HkShape shape, Quaternion shapeRotation, MatrixD worldMatrix, HkBodyCollision collison, MatrixD wheelMatrix, MyCubeBlockDefinition definition)
	{
		HkCylinderShape cylynderColliderForWheels = GetCylynderColliderForWheels(definition);
		Vector3D translation = wheelMatrix.Translation;
		Quaternion rotation = Quaternion.CreateFromForwardUp(wheelMatrix.Forward, wheelMatrix.Up);
		Vector3D translation2 = worldMatrix.Translation;
		Quaternion rotation2 = shapeRotation;
		Vector3 translation3 = translation - translation2;
		Vector3 translation4 = Vector3.Zero;
		List<HkShapeCollision> list = new List<HkShapeCollision>();
		MyPhysics.GetPenetrationsShapeShape(cylynderColliderForWheels, ref translation3, ref rotation, shape, ref translation4, ref rotation2, list);
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW)
		{
			int shapeIndex = 0;
			Vector3D position = (collison.Body.UserObject as MyGridPhysics).ClusterToWorld(collison.Body.Position);
			MatrixD worldMatrix2 = MatrixD.CreateWorld(translation, rotation.Forward, rotation.Up);
			MatrixD worldMatrix3 = MatrixD.CreateWorld(translation2, rotation2.Forward, rotation2.Up);
			MatrixD worldMatrix4 = MatrixD.CreateWorld(position, collison.Body.Rotation.Forward, collison.Body.Rotation.Up);
			MyPhysicsDebugDraw.DrawCollisionShape(cylynderColliderForWheels, worldMatrix2, 1f, ref shapeIndex, "Wheel");
			MyPhysicsDebugDraw.DrawCollisionShape(shape, worldMatrix3, 1f, ref shapeIndex, "Box");
			MyPhysicsDebugDraw.DrawCollisionShape(collison.Body.GetShape(), worldMatrix4, 1f, ref shapeIndex, "Original");
		}
		return list.Count == 0;
	}

	public static bool TestPlacementForWheelWhenPlacingWheel(MyAttachableTopBlockBase rotorBlock, MatrixD rotation, Vector3D wheelPosition, List<HkBodyCollision> m_tmpList)
	{
		HkCylinderShape cylynderColliderForWheels = GetCylynderColliderForWheels(rotorBlock.SlimBlock.BlockDefinition);
		MatrixD worldMatrix = rotation;
		Quaternion rotation2 = Quaternion.CreateFromForwardUp(worldMatrix.Forward, worldMatrix.Up);
		worldMatrix.Translation = wheelPosition;
		MyPhysics.GetPenetrationsShape(cylynderColliderForWheels, ref wheelPosition, ref rotation2, m_tmpList, 15);
		int shapeIndex = 0;
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW)
		{
			MyPhysicsDebugDraw.DrawCollisionShape(cylynderColliderForWheels, worldMatrix, 1f, ref shapeIndex, "Wheel", isPhantom: false, persistent: true);
		}
		for (int i = 0; i < m_tmpList.Count; i++)
		{
			VRage.ModAPI.IMyEntity collisionEntity = m_tmpList[i].GetCollisionEntity();
			if (!collisionEntity.Physics.IsPhantom)
			{
				if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && collisionEntity is MyCubeGrid)
				{
					(m_tmpList[i].Body.UserObject as MyGridPhysics).GetWorldMatrix(out var matrix);
					MyPhysicsDebugDraw.DrawCollisionShape(m_tmpList[i].Body.GetShape(), matrix, 1f, ref shapeIndex, "Hit", isPhantom: false, persistent: true);
				}
				return false;
			}
		}
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW)
		{
			MySandboxGame.Static.Invoke(() =>
			{
				MyRenderProxy.DebugClearPersistentMessages();
			}, "", MySession.Static.GameplayFrameCounter + 300);
		}
		return true;
	}

	private static HkCylinderShape GetCylynderColliderForWheels(MyCubeBlockDefinition definition)
	{
		MyObjectBuilder_CubeBlockDefinition.WheelPlacementColliderSettings wheelPlacementPlacementCollider = definition.WheelPlacementPlacementCollider;
		float num = ((definition.CubeSize == MyCubeSize.Large) ? 2.5f : 0.5f);
		float cylinderRadius = num / 2f * (float)Math.Max(definition.Size.X, definition.Size.Z) * wheelPlacementPlacementCollider.ColliderDiameter;
		float num2 = num * (float)definition.Size.Y;
		Vector3 vector = Vector3.Up * num2 * (-0.5f + wheelPlacementPlacementCollider.ColliderOffset);
		return new HkCylinderShape(vector, vector + Vector3.Up * num2 * wheelPlacementPlacementCollider.ColliderHeight, cylinderRadius);
	}

	private static bool TestPlacementAreaInternal2(HkShape shape, Quaternion shapeRotation, MyCubeGrid targetGrid, bool targetGridIsStatic, ref MyGridPlacementSettings settings, MyCubeBlockDefinition blockDefinition, MyBlockOrientation? blockOrientation, ref BoundingBoxD localAabb, MyEntity ignoredEntity, ref MatrixD worldMatrix, out MyCubeGrid touchingGrid, bool dynamicBuildMode = false, bool ignoreFracturedPieces = false, bool forceCheck = false, bool wheelsAsCylinders = true)
	{
		touchingGrid = null;
		float num = targetGrid?.GridSize ?? ((blockDefinition != null) ? MyDefinitionManager.Static.GetCubeSize(blockDefinition.CubeSize) : MyDefinitionManager.Static.GetCubeSize(MyCubeSize.Large));
		bool flag = targetGridIsStatic;
		bool entityOverlap = false;
		bool touchingStaticGrid = false;
		foreach (HkBodyCollision physicsBoxQuery in m_physicsBoxQueryList)
		{
			if (!(physicsBoxQuery.Body.GetEntity(0u) is MyEntity myEntity))
			{
				continue;
			}
			MyEntity topMostParent = myEntity.GetTopMostParent();
			if (topMostParent.GetPhysicsBody() == null || (ignoredEntity != null && (myEntity == ignoredEntity || ShouldEntityBeIgnored(ignoredEntity, myEntity))) || (myEntity.Physics != null && myEntity.Physics.IsPhantom))
			{
				continue;
			}
			MyPhysicsComponentBase physics = topMostParent.Physics;
			if (physics != null && physics.IsPhantom)
			{
				continue;
			}
			MyCubeGrid myCubeGrid = topMostParent as MyCubeGrid;
			if (wheelsAsCylinders && myCubeGrid != null && myCubeGrid.BlocksCount == 1 && myCubeGrid.GetBlocks().First().FatBlock is MyWheel myWheel && myWheel.SlimBlock.BlockDefinition.WheelPlacementPlacementCollider != null && myWheel.Stator != null)
			{
				MatrixD worldMatrix2 = worldMatrix;
				worldMatrix2.Translation -= worldMatrix.Forward * localAabb.Center.Z + worldMatrix.Left * localAabb.Center.X - worldMatrix.Up * localAabb.Center.Y;
				if (TestPlacementForWheel(shape, shapeRotation, worldMatrix2, physicsBoxQuery, myWheel.WorldMatrix, myWheel.SlimBlock.BlockDefinition))
				{
					continue;
				}
			}
			if (myCubeGrid != null && ((flag && myCubeGrid.IsStatic) || (MyFakes.ENABLE_DYNAMIC_SMALL_GRID_MERGING && !flag && !myCubeGrid.IsStatic && blockDefinition != null && blockDefinition.CubeSize == myCubeGrid.GridSizeEnum) || (flag && myCubeGrid.IsStatic && blockDefinition != null && blockDefinition.CubeSize == myCubeGrid.GridSizeEnum)))
			{
				if (flag == myCubeGrid.IsStatic && num != myCubeGrid.GridSize)
				{
					continue;
				}
				if (!IsOrientationsAligned(myCubeGrid.WorldMatrix, worldMatrix))
				{
					entityOverlap = true;
					continue;
				}
				TestGridPlacement(ref settings, ref worldMatrix, ref touchingGrid, num, flag, ref localAabb, blockDefinition, blockOrientation, ref entityOverlap, ref touchingStaticGrid, myCubeGrid, targetGrid, forceCheck);
				if (entityOverlap)
				{
					break;
				}
				continue;
			}
			entityOverlap = true;
			break;
		}
		m_tmpResultList.Clear();
		m_physicsBoxQueryList.Clear();
		if (entityOverlap)
		{
			return false;
		}
		return true;
	}

	private static bool ShouldEntityBeIgnored(MyEntity ignorable, MyEntity entity)
	{
		if (entity == null || ignorable == null)
		{
			return false;
		}
		if (entity is MyExtendedPistonBase)
		{
			return false;
		}
		return entity.GetTopMostParent() == ignorable;
	}

	private static bool IsOrientationsAligned(MatrixD transform1, MatrixD transform2)
	{
		double num = Vector3D.Dot(transform1.Forward, transform2.Forward);
		if ((num > 0.0010000000474974513 && num < 0.9989999999525025) || (num < -0.0010000000474974513 && num > -0.9989999999525025))
		{
			return false;
		}
		double num2 = Vector3D.Dot(transform1.Up, transform2.Up);
		if ((num2 > 0.0010000000474974513 && num2 < 0.9989999999525025) || (num2 < -0.0010000000474974513 && num2 > -0.9989999999525025))
		{
			return false;
		}
		double num3 = Vector3D.Dot(transform1.Right, transform2.Right);
		if ((num3 > 0.0010000000474974513 && num3 < 0.9989999999525025) || (num3 < -0.0010000000474974513 && num3 > -0.9989999999525025))
		{
			return false;
		}
		return true;
	}

	private static bool TestQueryIntersection(HkShape shape, MatrixD transform)
	{
		MatrixD m = m_lastQueryTransform;
		MatrixD m2 = transform;
		m2.Translation -= m.Translation;
		m.Translation = Vector3D.Zero;
		Matrix transform2 = m;
		Matrix transform3 = m2;
		return MyPhysics.IsPenetratingShapeShape(m_lastQueryBox.Value, ref transform2, shape, ref transform3);
	}

	public static bool TestPlacementVoxelMapOverlap(MyVoxelBase voxelMap, ref MyGridPlacementSettings settings, ref BoundingBoxD localAabb, ref MatrixD worldMatrix, bool touchingStaticGrid = false)
	{
		BoundingBoxD boundingBox = localAabb.TransformFast(ref worldMatrix);
		int num = 2;
		if (voxelMap == null)
		{
			voxelMap = MySession.Static.VoxelMaps.GetVoxelMapWhoseBoundingBoxIntersectsBox(ref boundingBox, null);
		}
		if (voxelMap != null && voxelMap.IsAnyAabbCornerInside(ref worldMatrix, localAabb))
		{
			num = 1;
		}
		bool result = true;
		switch (num)
		{
		case 1:
			result = settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.Both;
			break;
		case 2:
			result = settings.VoxelPlacement.Value.PlacementMode == VoxelPlacementMode.OutsideVoxel || (settings.CanAnchorToStaticGrid & touchingStaticGrid);
			break;
		}
		return result;
	}

	private static bool TestPlacementVoxelMapPenetration(MyVoxelBase voxelMap, MyGridPlacementSettings settings, ref BoundingBoxD localAabb, ref MatrixD worldMatrix, bool touchingStaticGrid = false)
	{
		float num = 0f;
		if (voxelMap != null)
		{
			bool stopIfFindAtLeastOneContent = settings.VoxelPlacement.Value.MaxAllowed <= 0f;
			MyTuple<float, float> voxelContentInBoundingBox_Fast = voxelMap.GetVoxelContentInBoundingBox_Fast(localAabb, worldMatrix, stopIfFindAtLeastOneContent);
			_ = localAabb.Volume;
			num = (voxelContentInBoundingBox_Fast.Item2.IsValid() ? voxelContentInBoundingBox_Fast.Item2 : 0f);
		}
		if (num <= settings.VoxelPlacement.Value.MaxAllowed)
		{
			if (!(num >= settings.VoxelPlacement.Value.MinAllowed))
			{
				return settings.CanAnchorToStaticGrid & touchingStaticGrid;
			}
			return true;
		}
		return false;
	}

	public static void TransformMountPoints(List<MyCubeBlockDefinition.MountPoint> outMountPoints, MyCubeBlockDefinition def, MyCubeBlockDefinition.MountPoint[] mountPoints, ref MyBlockOrientation orientation)
	{
		outMountPoints.Clear();
		if (mountPoints != null)
		{
			orientation.GetMatrix(out var result);
			Vector3I center = def.Center;
			for (int i = 0; i < mountPoints.Length; i++)
			{
				MyCubeBlockDefinition.MountPoint mountPoint = mountPoints[i];
				MyCubeBlockDefinition.MountPoint item = default;
				Vector3 position = mountPoint.Start - center;
				Vector3 position2 = mountPoint.End - center;
				Vector3I.Transform(ref mountPoint.Normal, ref result, out item.Normal);
				Vector3.Transform(ref position, ref result, out item.Start);
				Vector3.Transform(ref position2, ref result, out item.End);
				item.AllowCouplingWithItself = mountPoint.AllowCouplingWithItself;
				item.CouplingTag = mountPoint.CouplingTag;
				item.ExclusionMask = mountPoint.ExclusionMask;
				item.PropertiesMask = mountPoint.PropertiesMask;
				item.Enabled = mountPoint.Enabled;
				item.PressurizedWhenOpen = mountPoint.PressurizedWhenOpen;
				Vector3I position3 = Vector3I.Floor(mountPoint.Start) - center;
				Vector3I position4 = Vector3I.Floor(mountPoint.End) - center;
				Vector3I.Transform(ref position3, ref result, out position3);
				Vector3I.Transform(ref position4, ref result, out position4);
				Vector3I vector3I = Vector3I.Floor(item.Start);
				Vector3I vector3I2 = Vector3I.Floor(item.End);
				Vector3I vector3I3 = position3 - vector3I;
				Vector3I vector3I4 = position4 - vector3I2;
				item.Start += (Vector3)vector3I3;
				item.End += (Vector3)vector3I4;
				outMountPoints.Add(item);
			}
		}
	}

	internal static MyObjectBuilder_CubeBlock CreateBlockObjectBuilder(MyCubeBlockDefinition definition, Vector3I min, MyBlockOrientation orientation, long entityID, long owner, bool fullyBuilt)
	{
		MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = (MyObjectBuilder_CubeBlock)MyObjectBuilderSerializerKeen.CreateNewObject(definition.Id);
		myObjectBuilder_CubeBlock.BuildPercent = (fullyBuilt ? 1f : (1f / 65535f));
		myObjectBuilder_CubeBlock.IntegrityPercent = (fullyBuilt ? 1f : (1f / 65535f));
		myObjectBuilder_CubeBlock.EntityId = entityID;
		myObjectBuilder_CubeBlock.Min = min;
		myObjectBuilder_CubeBlock.BlockOrientation = orientation;
		myObjectBuilder_CubeBlock.BuiltBy = owner;
		if (definition.ContainsComputer())
		{
			myObjectBuilder_CubeBlock.Owner = 0L;
			myObjectBuilder_CubeBlock.ShareMode = MyOwnershipShareModeEnum.All;
		}
		return myObjectBuilder_CubeBlock;
	}

	private static Vector3 ConvertVariantToHsvColor(Color variantColor)
	{
		return variantColor.PackedValue switch
		{
			4278190335u => MyRenderComponentBase.OldRedToHSV, 
			4278255615u => MyRenderComponentBase.OldYellowToHSV, 
			4294901760u => MyRenderComponentBase.OldBlueToHSV, 
			4278222848u => MyRenderComponentBase.OldGreenToHSV, 
			4278190080u => MyRenderComponentBase.OldBlackToHSV, 
			uint.MaxValue => MyRenderComponentBase.OldWhiteToHSV, 
			_ => MyRenderComponentBase.OldGrayToHSV, 
		};
	}

	internal static MyObjectBuilder_CubeBlock FindDefinitionUpgrade(MyObjectBuilder_CubeBlock block, out MyCubeBlockDefinition blockDefinition)
	{
		foreach (MyCubeBlockDefinition item in MyDefinitionManager.Static.GetAllDefinitions().OfType<MyCubeBlockDefinition>())
		{
			if (item.Id.SubtypeId == block.SubtypeId && !string.IsNullOrEmpty(block.SubtypeId.String))
			{
				blockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(item.Id);
				return MyObjectBuilder_CubeBlock.Upgrade(block, blockDefinition.Id.TypeId, block.SubtypeName);
			}
		}
		blockDefinition = null;
		return null;
	}

	public static Vector3I StaticGlobalGrid_WorldToUGInt(Vector3D worldPos, float gridSize, bool staticGridAlignToCenter)
	{
		return Vector3I.Round(StaticGlobalGrid_WorldToUG(worldPos, gridSize, staticGridAlignToCenter));
	}

	public static Vector3D StaticGlobalGrid_WorldToUG(Vector3D worldPos, float gridSize, bool staticGridAlignToCenter)
	{
		Vector3D result = worldPos / gridSize;
		if (!staticGridAlignToCenter)
		{
			result += Vector3D.Half;
		}
		return result;
	}

	public static Vector3D StaticGlobalGrid_UGToWorld(Vector3D ugPos, float gridSize, bool staticGridAlignToCenter)
	{
		if (staticGridAlignToCenter)
		{
			return gridSize * ugPos;
		}
		return gridSize * (ugPos - Vector3D.Half);
	}

	private static Type ChooseGridSystemsType()
	{
		Type gridSystemsType = typeof(MyCubeGridSystems);
		ChooseGridSystemsType(ref gridSystemsType, MyPlugins.GameAssembly);
		ChooseGridSystemsType(ref gridSystemsType, MyPlugins.SandboxAssembly);
		ChooseGridSystemsType(ref gridSystemsType, MyPlugins.UserAssemblies);
		return gridSystemsType;
	}

	private static void ChooseGridSystemsType(ref Type gridSystemsType, Assembly[] assemblies)
	{
		if (assemblies != null)
		{
			foreach (Assembly assembly in assemblies)
			{
				ChooseGridSystemsType(ref gridSystemsType, assembly);
			}
		}
	}

	private static void ChooseGridSystemsType(ref Type gridSystemsType, Assembly assembly)
	{
		if (assembly == null)
		{
			return;
		}
		Type[] types = assembly.GetTypes();
		foreach (Type type in types)
		{
			if (typeof(MyCubeGridSystems).IsAssignableFrom(type))
			{
				gridSystemsType = type;
				break;
			}
		}
	}

	private static bool ShouldBeStatic(MyCubeGrid grid, MyTestDynamicReason testReason, bool isVolumetric = false)
	{
		if (testReason == MyTestDynamicReason.NoReason)
		{
			return true;
		}
		if (grid.IsUnsupportedStation && testReason != MyTestDynamicReason.ConvertToShip)
		{
			return true;
		}
		if (testReason != MyTestDynamicReason.GridSplitByBlock && testReason != MyTestDynamicReason.ConvertToShip)
		{
			grid.RecalcBounds();
			MyGridPlacementSettings settings = default;
			VoxelPlacementSettings value = new VoxelPlacementSettings
			{
				PlacementMode = VoxelPlacementMode.Volumetric
			};
			settings.VoxelPlacement = value;
			if (!IsAabbInsideVoxel(grid.WorldMatrix, grid.PositionComp.LocalAABB, settings))
			{
				return false;
			}
			if (grid.GetBlocks().Count > 1024)
			{
				return grid.IsStatic;
			}
		}
		BoundingBoxD box = grid.PositionComp.WorldAABB;
		if (MyGamePruningStructure.AnyVoxelMapInBox(ref box))
		{
			foreach (MySlimBlock block in grid.GetBlocks())
			{
				if (IsInVoxels(block, checkForPhysics: true, isVolumetric))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsInVoxels(MySlimBlock block, bool checkForPhysics = true, bool isVolumetric = false)
	{
		if ((block.CubeGrid.Physics == null) & checkForPhysics)
		{
			return false;
		}
		block.GetWorldBoundingBox(out var aabb);
		m_tmpVoxelList.Clear();
		MyGamePruningStructure.GetAllVoxelMapsInBox(ref aabb, m_tmpVoxelList);
		float gridSize = block.CubeGrid.GridSize;
		BoundingBoxD boundingBoxD = new BoundingBoxD(gridSize * ((Vector3D)block.Min - 0.5), gridSize * ((Vector3D)block.Max + 0.5));
		MatrixD aabbWorldTransform = block.CubeGrid.WorldMatrix;
		foreach (MyVoxelBase tmpVoxel in m_tmpVoxelList)
		{
			if (isVolumetric)
			{
				MyTuple<float, float> voxelContentInBoundingBox_Fast = tmpVoxel.GetVoxelContentInBoundingBox_Fast(boundingBoxD, aabbWorldTransform, stopIfFindAtLeastOneContent: true);
				if ((voxelContentInBoundingBox_Fast.Item2.IsValid() ? voxelContentInBoundingBox_Fast.Item2 : 0f) > 0f)
				{
					return true;
				}
			}
			else if (tmpVoxel.IsAnyAabbCornerInside(ref aabbWorldTransform, boundingBoxD))
			{
				return true;
			}
		}
		return false;
	}

	public static void CreateGridGroupLink(GridLinkTypeEnum type, long linkId, MyCubeGrid parent, MyCubeGrid child)
	{
		MyCubeGridGroups.Static.CreateLink(type, linkId, parent, child);
	}

	public static bool BreakGridGroupLink(GridLinkTypeEnum type, long linkId, MyCubeGrid parent, MyCubeGrid child)
	{
		return MyCubeGridGroups.Static.BreakLink(type, linkId, parent, child);
	}

	public static void KillAllCharacters(MyCubeGrid grid, bool removePilot = true)
	{
		if (grid == null || !Sync.IsServer)
		{
			return;
		}
		foreach (MyCockpit fatBlock in grid.GetFatBlocks<MyCockpit>())
		{
			if (fatBlock != null && fatBlock.Pilot != null && !fatBlock.Pilot.IsDead)
			{
				fatBlock.Pilot.DoDamage(1000f, MyDamageType.Suicide, updateSync: true, fatBlock.Pilot.EntityId);
				if (removePilot)
				{
					fatBlock.RemovePilot();
				}
			}
		}
	}

	public static void ResetInfoGizmos()
	{
		ShowSenzorGizmos = false;
		ShowGravityGizmos = false;
		ShowCenterOfMass = false;
		ShowAiInfo = false;
		ShowGridPivot = false;
		ShowAntennaGizmos = false;
	}

	private List<Update> GetQueue(UpdateQueue queue)
	{
		if (queue == UpdateQueue.Invalid)
		{
			throw new ArgumentException("Invalid queue.");
		}
		ref List<Update> reference = ref m_updateQueues[(uint)(queue - 1)];
		if (reference == null)
		{
			reference = new List<Update>();
		}
		return reference;
	}

	private void Dispatch(UpdateQueue queue, bool parallel = false)
	{
		bool flag = queue.IsExecutedOnce();
		List<Update> list = BeginUpdate(queue);
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			Update u = list[i];
			if (!u.Removed && u.Parallel == parallel)
			{
				Invoke(in u, queue);
			}
			if (u.Removed || (flag && u.Parallel == parallel))
			{
				num++;
				if (u.Parallel)
				{
					Interlocked.Decrement(ref m_totalQueuedParallelUpdates);
					continue;
				}
				switch (queue)
				{
				case UpdateQueue.BeforeSimulation:
				case UpdateQueue.OnceBeforeSimulation:
					Interlocked.Decrement(ref m_totalQueuedSynchronousUpdatesBefore);
					break;
				case UpdateQueue.AfterSimulation:
				case UpdateQueue.OnceAfterSimulation:
					Interlocked.Decrement(ref m_totalQueuedSynchronousUpdatesAfter);
					break;
				}
			}
			else if (num > 0)
			{
				list[i - num] = u;
				list[i] = default;
			}
		}
		while (num-- > 0)
		{
			list.RemoveAt(list.Count - 1);
		}
		EndUpdate();
	}

	private void DispatchOnce(UpdateQueue queue, bool parallel = false)
	{
		Dispatch(queue, parallel);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void Invoke(in Update u, UpdateQueue queue)
	{
		u.Callback();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private List<Update> BeginUpdate(UpdateQueue queue)
	{
		lock (m_updateQueues)
		{
			if (m_updateInProgress != UpdateQueue.Invalid)
			{
				throw new InvalidOperationException("An update queue is already being dispatched for this entity.");
			}
			m_updateInProgress = queue;
			return GetQueue(queue);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void EndUpdate()
	{
		lock (m_updateQueues)
		{
			m_updateInProgress = UpdateQueue.Invalid;
			if (m_hasDelayedUpdate)
			{
				lock (m_pendingAddedUpdates)
				{
					for (int num = m_pendingAddedUpdates.Count - 1; num >= 0; num--)
					{
						QueuedUpdateChange queuedUpdateChange = m_pendingAddedUpdates[num];
						if (queuedUpdateChange.Grid == this)
						{
							if (queuedUpdateChange.Add)
							{
								Schedule(queuedUpdateChange.Queue, queuedUpdateChange.Callback, queuedUpdateChange.Priority, queuedUpdateChange.Parallel);
							}
							else
							{
								DeSchedule(queuedUpdateChange.Queue, queuedUpdateChange.Callback);
							}
							m_pendingAddedUpdates.RemoveAtFast(num);
						}
					}
				}
				m_hasDelayedUpdate = false;
			}
			if (m_totalQueuedSynchronousUpdatesBefore == 0)
			{
				NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
				if (m_totalQueuedSynchronousUpdatesAfter != 0)
				{
					NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
				}
			}
			if (m_totalQueuedSynchronousUpdatesAfter == 0)
			{
				NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
			}
			else if (m_totalQueuedParallelUpdates == 0 && InScene)
			{
				if (m_previousUpdateFlags != UpdateFlags)
				{
					MyEntities.Orchestrator.EntityFlagsChanged(this);
				}
				m_previousUpdateFlags = UpdateFlags;
			}
		}
	}

	private static string GetProfilerKey(Action cb)
	{
		if (!m_methodNames.TryGetValue(cb.Method, out var value))
		{
			m_methodNames.TryAdd(cb.Method, value = DebugFormatMethodName(cb.Method));
		}
		return value;
	}

	public static string DebugFormatMethodName(MethodInfo method)
	{
		if (typeof(MyCubeGrid).IsAssignableFrom(method.DeclaringType))
		{
			return method.Name;
		}
		return method.DeclaringType.Name + "." + method.Name;
	}

	public void Schedule(UpdateQueue queue, Action callback, int priority = int.MaxValue, bool parallel = false)
	{
		lock (m_updateQueues)
		{
			if (m_updateInProgress == queue)
			{
				lock (m_pendingAddedUpdates)
				{
					m_pendingAddedUpdates.Add(QueuedUpdateChange.MakeAdd(callback, priority, queue, this, parallel));
					m_hasDelayedUpdate = true;
					return;
				}
			}
			List<Update> queue2 = GetQueue(queue);
			for (int i = 0; i < queue2.Count; i++)
			{
				if (queue2[i].Callback == callback)
				{
					return;
				}
			}
			queue2.Insert(FindInsertion(queue2, priority), new Update(callback, priority, parallel));
			if (parallel)
			{
				if (Interlocked.Increment(ref m_totalQueuedParallelUpdates) == 1 && InScene)
				{
					MyEntities.Orchestrator.EntityFlagsChanged(this);
				}
				return;
			}
			switch (queue)
			{
			case UpdateQueue.BeforeSimulation:
			case UpdateQueue.OnceBeforeSimulation:
				if (Interlocked.Increment(ref m_totalQueuedSynchronousUpdatesBefore) == 1)
				{
					NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
					NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
				}
				break;
			case UpdateQueue.AfterSimulation:
			case UpdateQueue.OnceAfterSimulation:
				if (Interlocked.Increment(ref m_totalQueuedSynchronousUpdatesAfter) == 1)
				{
					if (m_totalQueuedSynchronousUpdatesBefore == 0)
					{
						NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME;
						NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME_AFTER;
					}
					else
					{
						NeedsUpdate &= ~MyEntityUpdateEnum.EACH_FRAME_AFTER;
						NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
					}
				}
				break;
			}
		}
	}

	public void DeSchedule(UpdateQueue queue, Action callback)
	{
		lock (m_updateQueues)
		{
			List<Update> queue2 = GetQueue(queue);
			if (m_updateInProgress == queue)
			{
				lock (m_pendingAddedUpdates)
				{
					m_pendingAddedUpdates.Add(QueuedUpdateChange.MakeRemove(callback, queue, this));
					m_hasDelayedUpdate = true;
					return;
				}
			}
			int i;
			for (i = 0; i < queue2.Count && queue2[i].Callback != callback; i++)
			{
			}
			if (i < queue2.Count)
			{
				Update value = queue2[i];
				value.SetRemoved();
				queue2[i] = value;
			}
		}
		OnDeschedule.InvokeIfNotNull();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int FindInsertion(List<Update> list, int priority)
	{
		if (list.Count == 0)
		{
			return 0;
		}
		int num = 0;
		int num2 = list.Count;
		while (num2 - num > 1)
		{
			int num3 = (num + num2) / 2;
			if (priority >= list[num3].Priority)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		int result = num;
		if (priority >= list[num].Priority)
		{
			result = num2;
		}
		return result;
	}

	public void GetDebugUpdateInfo(List<DebugUpdateRecord> gridDebugUpdateInfo)
	{
		for (int i = 0; i < m_updateQueues.Length; i++)
		{
			List<Update> list = m_updateQueues[i];
			if (list == null || list.Count <= 0)
			{
				continue;
			}
			UpdateQueue queue = (UpdateQueue)(i + 1);
			foreach (Update item in list)
			{
				Update update = item;
				if (!update.Removed)
				{
					gridDebugUpdateInfo.Add(new DebugUpdateRecord(in update, queue));
				}
			}
		}
	}

	public override void UpdateBeforeSimulation()
	{
		MySimpleProfiler.Begin("Grid", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateBeforeSimulation");
		DispatchOnce(UpdateQueue.OnceBeforeSimulation);
		Dispatch(UpdateQueue.BeforeSimulation);
		MySimpleProfiler.End("UpdateBeforeSimulation");
	}

	public override void UpdateAfterSimulation()
	{
		MySimpleProfiler.Begin("Grid", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateAfterSimulation");
		DispatchOnce(UpdateQueue.OnceAfterSimulation);
		Dispatch(UpdateQueue.AfterSimulation);
		MySimpleProfiler.End("UpdateAfterSimulation");
	}

	public void UpdateBeforeSimulationParallel()
	{
		DispatchOnce(UpdateQueue.OnceBeforeSimulation, parallel: true);
		Dispatch(UpdateQueue.BeforeSimulation, parallel: true);
	}

	public void UpdateAfterSimulationParallel()
	{
		DispatchOnce(UpdateQueue.OnceAfterSimulation, parallel: true);
		Dispatch(UpdateQueue.AfterSimulation, parallel: true);
	}

	internal void TriggerOnBlockDamaged(MySlimBlock mySlimBlock, float damage, MyHitInfo? hitInfo, long attackerId)
	{
		OnGridBlockDamaged?.Invoke(mySlimBlock, damage, hitInfo, attackerId);
	}

	internal void TriggerOnTargetLockLost()
	{
		if (Sync.IsServer)
		{
			m_lockedByCount--;
			foreach (MyShipController fatBlock in GetFatBlocks<MyShipController>())
			{
				fatBlock.OnLockedToolbar.ActivateAllItemsAtSlot(1);
			}
		}
		OnTargetLockLost?.Invoke();
	}

	internal void TriggerOnTargetLocked(IMyCharacter character)
	{
		if (Sync.IsServer)
		{
			m_lockedByCount++;
			foreach (MyShipController fatBlock in GetFatBlocks<MyShipController>())
			{
				fatBlock.OnLockedToolbar.ActivateAllItemsAtSlot(0);
			}
		}
		OnTargetLocked?.Invoke(character);
	}

	VRage.Game.ModAPI.IMySlimBlock VRage.Game.ModAPI.IMyCubeGrid.AddBlock(MyObjectBuilder_CubeBlock objectBuilder, bool testMerge)
	{
		return AddBlock(objectBuilder, testMerge);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.ApplyDestructionDeformation(VRage.Game.ModAPI.IMySlimBlock block)
	{
		if (block is MySlimBlock)
		{
			ApplyDestructionDeformation(block as MySlimBlock, 1f, null, 0L);
		}
	}

	MatrixI VRage.Game.ModAPI.IMyCubeGrid.CalculateMergeTransform(VRage.Game.ModAPI.IMyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		if (gridToMerge is MyCubeGrid)
		{
			return CalculateMergeTransform(gridToMerge as MyCubeGrid, gridOffset);
		}
		return default;
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.CanMergeCubes(VRage.Game.ModAPI.IMyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		if (gridToMerge is MyCubeGrid)
		{
			return CanMergeCubes(gridToMerge as MyCubeGrid, gridOffset);
		}
		return false;
	}

	void VRage.Game.ModAPI.IMyCubeGrid.GetBlocks(List<VRage.Game.ModAPI.IMySlimBlock> blocks, Func<VRage.Game.ModAPI.IMySlimBlock, bool> collect)
	{
		foreach (MySlimBlock block in GetBlocks())
		{
			if (collect == null || collect(block))
			{
				blocks.Add(block);
			}
		}
	}

	List<VRage.Game.ModAPI.IMySlimBlock> VRage.Game.ModAPI.IMyCubeGrid.GetBlocksInsideSphere(ref BoundingSphereD sphere)
	{
		HashSet<MySlimBlock> hashSet = new HashSet<MySlimBlock>();
		GetBlocksInsideSphere(ref sphere, hashSet);
		List<VRage.Game.ModAPI.IMySlimBlock> list = new List<VRage.Game.ModAPI.IMySlimBlock>(hashSet.Count);
		foreach (MySlimBlock item in hashSet)
		{
			list.Add(item);
		}
		return list;
	}

	VRage.Game.ModAPI.IMySlimBlock VRage.Game.ModAPI.IMyCubeGrid.GetCubeBlock(Vector3I pos)
	{
		return GetCubeBlock(pos);
	}

	bool VRage.Game.ModAPI.Ingame.IMyCubeGrid.IsSameConstructAs(VRage.Game.ModAPI.Ingame.IMyCubeGrid other)
	{
		return IsSameConstructAs((MyCubeGrid)other);
	}

	Vector3D? VRage.Game.ModAPI.IMyCubeGrid.GetLineIntersectionExactAll(ref LineD line, out double distance, out VRage.Game.ModAPI.IMySlimBlock intersectedBlock)
	{
		Vector3D? lineIntersectionExactAll = GetLineIntersectionExactAll(ref line, out distance, out var intersectedBlock2);
		intersectedBlock = intersectedBlock2;
		return lineIntersectionExactAll;
	}

	VRage.Game.ModAPI.IMyCubeGrid VRage.Game.ModAPI.IMyCubeGrid.MergeGrid_MergeBlock(VRage.Game.ModAPI.IMyCubeGrid gridToMerge, Vector3I gridOffset)
	{
		if (gridToMerge is MyCubeGrid)
		{
			return MergeGrid_MergeBlock(gridToMerge as MyCubeGrid, gridOffset);
		}
		return null;
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RemoveBlock(VRage.Game.ModAPI.IMySlimBlock block, bool updatePhysics)
	{
		if (block is MySlimBlock)
		{
			RemoveBlock(block as MySlimBlock, updatePhysics);
		}
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RemoveDestroyedBlock(VRage.Game.ModAPI.IMySlimBlock block)
	{
		if (block is MySlimBlock)
		{
			RemoveDestroyedBlock(block as MySlimBlock, 0L);
		}
	}

	void VRage.Game.ModAPI.IMyCubeGrid.UpdateBlockNeighbours(VRage.Game.ModAPI.IMySlimBlock block)
	{
		if (block is MySlimBlock)
		{
			UpdateBlockNeighbours(block as MySlimBlock);
		}
	}

	void VRage.Game.ModAPI.IMyCubeGrid.ChangeGridOwnership(long playerId, MyOwnershipShareModeEnum shareMode)
	{
		ChangeGridOwnership(playerId, shareMode);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.ClearSymmetries()
	{
		ClearSymmetries();
	}

	void VRage.Game.ModAPI.IMyCubeGrid.ColorBlocks(Vector3I min, Vector3I max, Vector3 newHSV)
	{
		ColorBlocks(min, max, newHSV, playSound: false);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.SkinBlocks(Vector3I min, Vector3I max, Vector3? newHSV, string newSkin)
	{
		SkinBlocks(min, max, newHSV, MyStringHash.GetOrCompute(newSkin), playSound: false);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.FixTargetCube(out Vector3I cube, Vector3 fractionalGridPosition)
	{
		FixTargetCube(out cube, fractionalGridPosition);
	}

	Vector3 VRage.Game.ModAPI.IMyCubeGrid.GetClosestCorner(Vector3I gridPos, Vector3 position)
	{
		return GetClosestCorner(gridPos, position);
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.GetLineIntersectionExactGrid(ref LineD line, ref Vector3I position, ref double distanceSquared)
	{
		return GetLineIntersectionExactGrid(ref line, ref position, ref distanceSquared);
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.IsTouchingAnyNeighbor(Vector3I min, Vector3I max)
	{
		return IsTouchingAnyNeighbor(min, max);
	}

	Vector3I? VRage.Game.ModAPI.IMyCubeGrid.RayCastBlocks(Vector3D worldStart, Vector3D worldEnd)
	{
		return RayCastBlocks(worldStart, worldEnd);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RayCastCells(Vector3D worldStart, Vector3D worldEnd, List<Vector3I> outHitPositions, Vector3I? gridSizeInflate, bool havokWorld)
	{
		RayCastCells(worldStart, worldEnd, outHitPositions, gridSizeInflate, havokWorld);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RazeBlock(Vector3I position)
	{
		RazeBlock(position, 0uL);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RazeBlocks(ref Vector3I pos, ref Vector3UByte size)
	{
		RazeBlocks(ref pos, ref size, 0L);
	}

	void VRage.Game.ModAPI.IMyCubeGrid.RazeBlocks(List<Vector3I> locations)
	{
		RazeBlocks(locations, 0L, 0uL);
	}

	Vector3I VRage.Game.ModAPI.Ingame.IMyCubeGrid.WorldToGridInteger(Vector3D coords)
	{
		return WorldToGridInteger(coords);
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.WillRemoveBlockSplitGrid(VRage.Game.ModAPI.IMySlimBlock testBlock)
	{
		return WillRemoveBlockSplitGrid((MySlimBlock)testBlock);
	}

	private Action<MySlimBlock> GetDelegate(Action<VRage.Game.ModAPI.IMySlimBlock> value)
	{
		return (Action<MySlimBlock>)Delegate.CreateDelegate(typeof(Action<MySlimBlock>), value.Target, value.Method);
	}

	private Action<MyCubeGrid> GetDelegate(Action<VRage.Game.ModAPI.IMyCubeGrid> value)
	{
		return (Action<MyCubeGrid>)Delegate.CreateDelegate(typeof(Action<MyCubeGrid>), value.Target, value.Method);
	}

	private Action<MyCubeGrid, MyCubeGrid> GetDelegate(Action<VRage.Game.ModAPI.IMyCubeGrid, VRage.Game.ModAPI.IMyCubeGrid> value)
	{
		return (Action<MyCubeGrid, MyCubeGrid>)Delegate.CreateDelegate(typeof(Action<MyCubeGrid, MyCubeGrid>), value.Target, value.Method);
	}

	private Action<MyCubeGrid, bool> GetDelegate(Action<VRage.Game.ModAPI.IMyCubeGrid, bool> value)
	{
		return (Action<MyCubeGrid, bool>)Delegate.CreateDelegate(typeof(Action<MyCubeGrid, bool>), value.Target, value.Method);
	}

	VRage.Game.ModAPI.Ingame.IMySlimBlock VRage.Game.ModAPI.Ingame.IMyCubeGrid.GetCubeBlock(Vector3I position)
	{
		VRage.Game.ModAPI.Ingame.IMySlimBlock cubeBlock = GetCubeBlock(position);
		if (cubeBlock != null && cubeBlock.FatBlock != null && cubeBlock.FatBlock is MyTerminalBlock && (cubeBlock.FatBlock as MyTerminalBlock).IsAccessibleForProgrammableBlock)
		{
			return cubeBlock;
		}
		return null;
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.CanAddCube(Vector3I pos)
	{
		return CanAddCube(pos, null, null);
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.CanAddCubes(Vector3I min, Vector3I max)
	{
		return CanAddCubes(min, max);
	}

	VRage.Game.ModAPI.IMyCubeGrid VRage.Game.ModAPI.IMyCubeGrid.SplitByPlane(PlaneD plane)
	{
		return SplitByPlane(plane);
	}

	VRage.Game.ModAPI.IMyCubeGrid VRage.Game.ModAPI.IMyCubeGrid.Split(List<VRage.Game.ModAPI.IMySlimBlock> blocks, bool sync)
	{
		return CreateSplit(this, blocks.ConvertAll((VRage.Game.ModAPI.IMySlimBlock x) => (MySlimBlock)x), sync, 0L);
	}

	public bool IsInSameLogicalGroupAs(VRage.Game.ModAPI.IMyCubeGrid other)
	{
		if (this != other)
		{
			return MyCubeGridGroups.Static.Logical.GetGroup(this) == MyCubeGridGroups.Static.Logical.GetGroup((MyCubeGrid)other);
		}
		return true;
	}

	public bool IsSameConstructAs(VRage.Game.ModAPI.IMyCubeGrid other)
	{
		if (this != other)
		{
			return MyCubeGridGroups.Static.Mechanical.GetGroup(this) == MyCubeGridGroups.Static.Mechanical.GetGroup((MyCubeGrid)other);
		}
		return true;
	}

	public bool IsRoomAtPositionAirtight(Vector3I pos)
	{
		if (GridSystems.GasSystem == null)
		{
			return false;
		}
		return GridSystems.GasSystem.GetOxygenRoomForCubeGridPosition(ref pos)?.IsAirtight ?? false;
	}

	public IMyGridGroupData GetGridGroup(GridLinkTypeEnum linkTypeEnum)
	{
		return MyCubeGridGroups.GetGridGroup(linkTypeEnum, this);
	}

	IEnumerable<T> VRage.Game.ModAPI.IMyCubeGrid.GetFatBlocks<T>()
	{
		return new MyFatBlockReader<T>(this);
	}

	bool VRage.Game.ModAPI.IMyCubeGrid.ApplyDeformation(float deformationOffset, float softAreaPlanar, float softAreaVertical, Vector3 localPos, Vector3 localNormal, MyStringHash damageType, out int blocksDestroyedByThisCp, float offsetThreshold, float lowerRatioLimit, long attackerId)
	{
		if (Physics == null)
		{
			blocksDestroyedByThisCp = 0;
			return false;
		}
		return Physics.ApplyDeformation(deformationOffset, softAreaPlanar, softAreaVertical, localPos, localNormal, damageType, out blocksDestroyedByThisCp, offsetThreshold, lowerRatioLimit, attackerId);
	}

	private void ThrustComponentOnMaxThrustChanged()
	{
		OnMaxThrustChanged?.Invoke(this);
	}

	public float GetMaxThrustInDirection(Base6Directions.Direction direction)
	{
		return EntityThrustComponent?.GetMaxThrustInDirection(direction) ?? 0f;
	}
}
