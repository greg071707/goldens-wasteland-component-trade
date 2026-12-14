using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ParallelTasks;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Utils;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using VRage;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ObjectBuilders.Definitions.SessionComponents;
using VRage.Game.Utils;
using VRage.Generics;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.Profiler;
using VRage.Sync;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game.Entities.Blocks;

public abstract class MyProjectorBase : MyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTextSurfaceProvider, IMyMultiTextPanelComponentOwner, IMyTextPanelComponentOwner, Sandbox.ModAPI.IMyProjector, Sandbox.ModAPI.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyFunctionalBlock, Sandbox.ModAPI.Ingame.IMyTerminalBlock, VRage.Game.ModAPI.Ingame.IMyCubeBlock, VRage.Game.ModAPI.Ingame.IMyEntity, Sandbox.ModAPI.IMyTerminalBlock, VRage.Game.ModAPI.IMyCubeBlock, VRage.ModAPI.IMyEntity, Sandbox.ModAPI.Ingame.IMyProjector, Sandbox.ModAPI.IMyTextSurfaceProvider
{
	private class MyProjectorUpdateWork : IWork
	{
		private static readonly MyDynamicObjectPool<MyProjectorUpdateWork> InstancePool = new MyDynamicObjectPool<MyProjectorUpdateWork>(8, (MyProjectorUpdateWork x) =>
		{
			x.Clear();
		});

		private MyProjectorBase m_projector;

		private MyCubeGrid m_grid;

		private MyProjectorBlockMarker m_blockMarker;

		private HashSet<MySlimBlock> m_visibleBlocks = new HashSet<MySlimBlock>();

		private HashSet<MySlimBlock> m_buildableBlocks = new HashSet<MySlimBlock>();

		private HashSet<MySlimBlock> m_hiddenBlocks = new HashSet<MySlimBlock>();

		private HashSet<MySlimBlock> m_unfinishedBlocks = new HashSet<MySlimBlock>();

		private int m_remainingBlocks;

		private int m_buildableBlocksCount;

		public WorkOptions Options => Parallel.DefaultOptions.WithDebugInfo(MyProfiler.TaskType.Block, "Projector");

		public static Task Start(MyProjectorBase projector)
		{
			MyProjectorUpdateWork myProjectorUpdateWork = InstancePool.Allocate();
			myProjectorUpdateWork.m_projector = projector;
			myProjectorUpdateWork.m_grid = projector.ProjectedGrid;
			myProjectorUpdateWork.m_blockMarker = projector.m_blockMarker;
			return Parallel.Start(myProjectorUpdateWork, myProjectorUpdateWork.OnComplete);
		}

		private void Clear()
		{
			m_visibleBlocks.Clear();
			m_buildableBlocks.Clear();
			m_hiddenBlocks.Clear();
			m_unfinishedBlocks.Clear();
			m_projector = null;
			m_grid = null;
		}

		private void OnComplete()
		{
			if (m_projector.Closed || m_projector.CubeGrid.Closed || m_projector.ProjectedGrid == null)
			{
				return;
			}
			m_blockMarker.AreMissingBlocksOverLimit = m_remainingBlocks > m_blockMarker.MaxMissingBlocks;
			m_blockMarker.StartUpdate();
			if (!m_projector.AllowWelding)
			{
				foreach (MyCubeGrid previewGrid in m_projector.m_clipboard.PreviewGrids)
				{
					foreach (MySlimBlock cubeBlock in previewGrid.CubeBlocks)
					{
						if (m_projector.Enabled)
						{
							m_projector.ShowCube(cubeBlock, canBuild: false);
							if (m_projector.MarkMissingBlocks)
							{
								m_blockMarker.AddMissingBlockMarker(cubeBlock);
							}
						}
						else
						{
							m_projector.HideCube(cubeBlock);
						}
					}
				}
			}
			else
			{
				foreach (MySlimBlock visibleBlock in m_visibleBlocks)
				{
					if (m_projector.Enabled && m_projector.MarkMissingBlocks)
					{
						m_blockMarker.AddMissingBlockMarker(visibleBlock);
					}
					if (!m_projector.m_visibleBlocks.Contains(visibleBlock) || m_projector.m_forceUpdateVisuals)
					{
						if (m_projector.Enabled)
						{
							m_projector.ShowCube(visibleBlock, canBuild: false);
						}
						else
						{
							m_projector.HideCube(visibleBlock);
						}
					}
				}
			}
			MyUtils.Swap(ref m_visibleBlocks, ref m_projector.m_visibleBlocks);
			if (m_projector.BlockDefinition.AllowWelding)
			{
				foreach (MySlimBlock buildableBlock in m_buildableBlocks)
				{
					if (m_projector.Enabled && m_projector.MarkMissingBlocks)
					{
						m_blockMarker.AddMissingBlockMarker(buildableBlock);
					}
					if (!m_projector.m_buildableBlocks.Contains(buildableBlock) || m_projector.m_forceUpdateVisuals)
					{
						if (m_projector.Enabled)
						{
							m_projector.ShowCube(buildableBlock, canBuild: true);
						}
						else
						{
							m_projector.HideCube(buildableBlock);
						}
					}
				}
			}
			MyUtils.Swap(ref m_buildableBlocks, ref m_projector.m_buildableBlocks);
			foreach (MySlimBlock hiddenBlock in m_hiddenBlocks)
			{
				if (!m_projector.m_hiddenBlocks.Contains(hiddenBlock))
				{
					m_projector.HideCube(hiddenBlock);
				}
			}
			MyUtils.Swap(ref m_hiddenBlocks, ref m_projector.m_hiddenBlocks);
			if (!Sync.IsDedicated && m_projector.MarkUnfinishedBlocks)
			{
				foreach (MySlimBlock unfinishedBlock in m_unfinishedBlocks)
				{
					m_blockMarker.AddUnfinishedBlockMarker(unfinishedBlock);
				}
			}
			m_blockMarker.FinishUpdate();
			m_projector.m_remainingBlocks = m_remainingBlocks;
			m_projector.m_buildableBlocksCount = m_buildableBlocksCount;
			if (m_projector.m_remainingBlocks == 0 && !m_projector.m_keepProjection)
			{
				m_projector.RemoveProjection(m_projector.m_keepProjection);
			}
			else
			{
				m_projector.UpdateSounds();
				m_projector.SetEmissiveStateWorking();
			}
			m_projector.m_statsDirty = true;
			if (m_projector.m_shouldUpdateTexts)
			{
				m_projector.UpdateText();
				m_projector.m_shouldUpdateTexts = false;
			}
			m_projector.m_clipboard.HasPreviewBBox = false;
			m_projector.m_forceUpdateVisuals = false;
			m_projector = null;
			m_visibleBlocks.Clear();
			m_buildableBlocks.Clear();
			m_hiddenBlocks.Clear();
			InstancePool.Deallocate(this);
		}

		public void DoWork(WorkData workData = null)
		{
			m_remainingBlocks = m_grid.BlocksCount;
			m_buildableBlocksCount = 0;
			foreach (MySlimBlock cubeBlock2 in m_grid.CubeBlocks)
			{
				Vector3D coords = m_grid.GridIntegerToWorld(cubeBlock2.Position);
				Vector3I pos = m_projector.CubeGrid.WorldToGridInteger(coords);
				MySlimBlock cubeBlock = m_projector.CubeGrid.GetCubeBlock(pos);
				if (cubeBlock != null && cubeBlock2.BlockDefinition.Id == cubeBlock.BlockDefinition.Id)
				{
					m_hiddenBlocks.Add(cubeBlock2);
					m_remainingBlocks--;
					if (m_projector.MarkUnfinishedBlocks && !IsCubeBlockFinished(cubeBlock) && m_unfinishedBlocks.Count < m_blockMarker.MaxUnfinishedBlocks)
					{
						m_unfinishedBlocks.Add(cubeBlock);
					}
				}
				else if (m_projector.CanBuild(cubeBlock2))
				{
					m_buildableBlocks.Add(cubeBlock2);
					m_buildableBlocksCount++;
				}
				else if (m_projector.AllowWelding && m_projector.m_showOnlyBuildable)
				{
					m_hiddenBlocks.Add(cubeBlock2);
				}
				else
				{
					m_visibleBlocks.Add(cubeBlock2);
				}
			}
		}

		private bool IsCubeBlockFinished(MySlimBlock slimBlock)
		{
			if (slimBlock.BuildLevelRatio >= 1f && MathHelper.IsZero(slimBlock.AccumulatedDamage))
			{
				return MathHelper.IsZero(slimBlock.CurrentDamage);
			}
			return false;
		}
	}

	protected class MyProjectorBlockMarker
	{
		private const float MAX_DISTANCE_SQUARED = 22500f;

		private Dictionary<Vector3I, MyGps> m_gpsMarkersMissing = new Dictionary<Vector3I, MyGps>();

		private Dictionary<Vector3I, MyGps> m_gpsMarkersUnfinished = new Dictionary<Vector3I, MyGps>();

		private HashSet<Vector3I> m_usedMarkers = new HashSet<Vector3I>();

		private readonly Color m_gpsColorMissing = new Color(255, 65, 65);

		private readonly Color m_gpsColorUnfinished = new Color(255, 215, 25);

		public IReadOnlyDictionary<Vector3I, MyGps> GpsMarkersMissing => m_gpsMarkersMissing;

		public IReadOnlyDictionary<Vector3I, MyGps> GpsMarkersUnfinished => m_gpsMarkersUnfinished;

		public bool AreMissingBlocksOverLimit { get; internal set; }

		public int MaxMissingBlocks { get; private set; }

		public int MaxUnfinishedBlocks { get; private set; }

		public MyProjectorBlockMarker(int maxMissingBlocks, int maxUnfinishedBlocks)
		{
			MaxMissingBlocks = maxMissingBlocks;
			MaxUnfinishedBlocks = maxUnfinishedBlocks;
		}

		public void AddMissingBlockMarker(MySlimBlock block)
		{
			if (!AreMissingBlocksOverLimit)
			{
				AddMarker(m_gpsMarkersMissing, block, m_gpsColorMissing, MyTexts.GetString(MySpaceTexts.MissingBlock));
			}
		}

		public void AddUnfinishedBlockMarker(MySlimBlock block)
		{
			AddMarker(m_gpsMarkersUnfinished, block, m_gpsColorUnfinished, MyTexts.GetString(MySpaceTexts.UnfinishedBlock));
		}

		public void ClearMarkers()
		{
			Clear(m_gpsMarkersMissing);
			Clear(m_gpsMarkersUnfinished);
			static void Clear(Dictionary<Vector3I, MyGps> dictionary)
			{
				foreach (KeyValuePair<Vector3I, MyGps> item in dictionary)
				{
					MyHud.GpsMarkers.UnregisterMarker(item.Value);
				}
				dictionary.Clear();
			}
		}

		public void StartUpdate()
		{
			m_usedMarkers.Clear();
		}

		public void FinishUpdate()
		{
			RemoveUnused(m_gpsMarkersMissing);
			RemoveUnused(m_gpsMarkersUnfinished);
			void RemoveUnused(Dictionary<Vector3I, MyGps> dictionary)
			{
				List<Vector3I> list = new List<Vector3I>();
				foreach (KeyValuePair<Vector3I, MyGps> item in dictionary)
				{
					if (!m_usedMarkers.Contains(item.Key))
					{
						MyHud.GpsMarkers.UnregisterMarker(item.Value);
						list.Add(item.Key);
					}
				}
				foreach (Vector3I item2 in list)
				{
					dictionary.Remove(item2);
				}
			}
		}

		private void AddMarker(Dictionary<Vector3I, MyGps> gpss, MySlimBlock block, Color gpsColor, string name)
		{
			m_usedMarkers.Add(block.Position);
			if (!gpss.ContainsKey(block.Position))
			{
				MyGps myGps = new MyGps
				{
					Name = name,
					GPSColor = gpsColor,
					CoordsFunc = () => block.WorldPosition,
					VisibleFunc = (VRage.ModAPI.IMyEntity _) => Vector3D.DistanceSquared(MySector.MainCamera.Position, block.WorldPosition) <= 22500.0
				};
				MyHud.GpsMarkers.RegisterMarker(myGps);
				gpss.Add(block.Position, myGps);
			}
		}
	}

	protected sealed class OnBlockIntegrityChangedOrDamaged<>VRageMath_Vector3I : ICallSite<MyProjectorBase, Vector3I, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in Vector3I blockPos, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnBlockIntegrityChangedOrDamaged(blockPos);
		}
	}

	protected sealed class OnSpawnProjection<> : ICallSite<MyProjectorBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSpawnProjection();
		}
	}

	protected sealed class OnConfirmSpawnProjection<> : ICallSite<MyProjectorBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnConfirmSpawnProjection();
		}
	}

	protected sealed class NotifyAboutMissingDLC<>System_UInt32#System_String : ICallSite<IMyEventOwner, uint, string, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in uint missingDlcId, in string playerName, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			NotifyAboutMissingDLC(missingDlcId, playerName);
		}
	}

	protected sealed class BuildInternal<>VRageMath_Vector3I#System_Int64#System_Int64#System_Boolean#System_Int64 : ICallSite<MyProjectorBase, Vector3I, long, long, bool, long, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in Vector3I cubeBlockPosition, in long owner, in long builder, in bool requestInstant, in long builtBy, in DBNull arg6)
		{
			@this.BuildInternal(cubeBlockPosition, owner, builder, requestInstant, builtBy);
		}
	}

	protected sealed class OnNewBlueprintSuccess<>System_Collections_Generic_List`1<VRage_Game_MyObjectBuilder_CubeGrid> : ICallSite<MyProjectorBase, List<MyObjectBuilder_CubeGrid>, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in List<MyObjectBuilder_CubeGrid> projectedGrids, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnNewBlueprintSuccess(projectedGrids);
		}
	}

	protected sealed class ShowScriptRemoveMessage<> : ICallSite<MyProjectorBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShowScriptRemoveMessage();
		}
	}

	protected sealed class OnOffsetChangedSuccess<>VRageMath_Vector3I#VRageMath_Vector3I#System_Single#System_Boolean : ICallSite<MyProjectorBase, Vector3I, Vector3I, float, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in Vector3I positionOffset, in Vector3I rotationOffset, in float scale, in bool showOnlyBuildable, in DBNull arg5, in DBNull arg6)
		{
			@this.OnOffsetChangedSuccess(positionOffset, rotationOffset, scale, showOnlyBuildable);
		}
	}

	protected sealed class OnRemoveProjectionRequest<> : ICallSite<MyProjectorBase, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyProjectorBase @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnRemoveProjectionRequest();
		}
	}

	protected class m_keepProjection<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType keepProjection;
			ISyncType result = (keepProjection = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_keepProjection = (Sync<bool, SyncDirection.BothWays>)keepProjection;
			return result;
		}
	}

	protected class m_instantBuildingEnabled<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType instantBuildingEnabled;
			ISyncType result = (instantBuildingEnabled = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_instantBuildingEnabled = (Sync<bool, SyncDirection.BothWays>)instantBuildingEnabled;
			return result;
		}
	}

	protected class m_maxNumberOfProjections<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType maxNumberOfProjections;
			ISyncType result = (maxNumberOfProjections = new Sync<int, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_maxNumberOfProjections = (Sync<int, SyncDirection.BothWays>)maxNumberOfProjections;
			return result;
		}
	}

	protected class m_maxNumberOfBlocksPerProjection<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType maxNumberOfBlocksPerProjection;
			ISyncType result = (maxNumberOfBlocksPerProjection = new Sync<int, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_maxNumberOfBlocksPerProjection = (Sync<int, SyncDirection.BothWays>)maxNumberOfBlocksPerProjection;
			return result;
		}
	}

	protected class m_getOwnershipFromProjector<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType getOwnershipFromProjector;
			ISyncType result = (getOwnershipFromProjector = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_getOwnershipFromProjector = (Sync<bool, SyncDirection.BothWays>)getOwnershipFromProjector;
			return result;
		}
	}

	protected class m_markUnfinishedBlocks<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType markUnfinishedBlocks;
			ISyncType result = (markUnfinishedBlocks = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_markUnfinishedBlocks = (Sync<bool, SyncDirection.BothWays>)markUnfinishedBlocks;
			return result;
		}
	}

	protected class m_markMissingBlocks<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType markMissingBlocks;
			ISyncType result = (markMissingBlocks = new Sync<bool, SyncDirection.BothWays>(P_1, P_2));
			((MyProjectorBase)P_0).m_markMissingBlocks = (Sync<bool, SyncDirection.BothWays>)markMissingBlocks;
			return result;
		}
	}

	private const int PROJECTION_UPDATE_TIME = 2000;

	protected const int OFFSET_LIMIT = 50;

	protected const int ROTATION_LIMIT = 2;

	protected const float SCALE_LIMIT = 0.02f;

	protected const int MAX_SCALED_DRAW_DISTANCE = 50;

	protected const int MAX_SCALED_DRAW_DISTANCE_SQUARED = 2500;

	private int m_lastUpdate;

	private readonly MyProjectorClipboard m_clipboard;

	private readonly MyProjectorClipboard m_spawnClipboard;

	protected Vector3I m_projectionOffset;

	protected Vector3I m_projectionRotation;

	protected float m_projectionScale = 1f;

	private MySlimBlock m_hiddenBlock;

	private bool m_shouldUpdateProjection;

	private bool m_forceUpdateProjection;

	private bool m_shouldUpdateTexts;

	private bool m_shouldResetBuildable;

	private List<MyObjectBuilder_CubeGrid> m_savedProjections;

	protected bool m_showOnlyBuildable;

	private int m_frameCount;

	private bool m_removeRequested;

	private Task m_updateTask;

	private List<MyObjectBuilder_CubeGrid> m_originalGridBuilders;

	protected const int MAX_NUMBER_OF_PROJECTIONS = 1000;

	protected const int MAX_NUMBER_OF_BLOCKS = 10000;

	private int m_projectionsRemaining;

	private bool m_tierCanProject;

	private readonly Sync<bool, SyncDirection.BothWays> m_keepProjection;

	private readonly Sync<bool, SyncDirection.BothWays> m_instantBuildingEnabled;

	private readonly Sync<int, SyncDirection.BothWays> m_maxNumberOfProjections;

	private readonly Sync<int, SyncDirection.BothWays> m_maxNumberOfBlocksPerProjection;

	private readonly Sync<bool, SyncDirection.BothWays> m_getOwnershipFromProjector;

	private readonly Sync<bool, SyncDirection.BothWays> m_markUnfinishedBlocks;

	private readonly Sync<bool, SyncDirection.BothWays> m_markMissingBlocks;

	private bool m_forceUpdateVisuals;

	private bool m_isProjectionEffectEnabled = true;

	private MyCubeGrid m_oldGrid;

	private bool m_cubeGridChanged;

	protected MyProjectorBlockMarker m_blockMarker;

	public static readonly int PROJECTION_TIME_IN_FRAMES = 10800;

	private int m_projectionTimer = PROJECTION_TIME_IN_FRAMES;

	private HashSet<MySlimBlock> m_visibleBlocks = new HashSet<MySlimBlock>();

	private HashSet<MySlimBlock> m_buildableBlocks = new HashSet<MySlimBlock>();

	private HashSet<MySlimBlock> m_hiddenBlocks = new HashSet<MySlimBlock>();

	private int m_remainingBlocks;

	private int m_totalBlocks;

	private readonly Dictionary<MyCubeBlockDefinition, int> m_remainingBlocksPerType = new Dictionary<MyCubeBlockDefinition, int>();

	private int m_remainingArmorBlocks;

	private int m_buildableBlocksCount;

	private bool m_statsDirty;

	private HashSet<long> m_reservedIds = new HashSet<long>();

	public new MyProjectorDefinition BlockDefinition => (MyProjectorDefinition)base.BlockDefinition;

	public MyProjectorClipboard Clipboard => m_clipboard;

	internal new MyRenderComponentScreenAreas Render
	{
		get
		{
			return base.Render as MyRenderComponentScreenAreas;
		}
		set
		{
			base.Render = value;
		}
	}

	public Vector3I ProjectionOffset => m_projectionOffset;

	public Vector3I ProjectionRotation => m_projectionRotation;

	public Quaternion ProjectionRotationQuaternion
	{
		get
		{
			Vector3 vector = ProjectionRotation * MathHelper.ToRadians(BlockDefinition.RotationAngleStepDeg);
			return Quaternion.CreateFromYawPitchRoll(vector.X, vector.Y, vector.Z);
		}
	}

	public MyCubeGrid ProjectedGrid
	{
		get
		{
			if (m_clipboard.PreviewGrids.Count != 0)
			{
				return m_clipboard.PreviewGrids[0];
			}
			return null;
		}
	}

	protected bool InstantBuildingEnabled
	{
		get
		{
			return m_instantBuildingEnabled;
		}
		set
		{
			m_instantBuildingEnabled.Value = value;
		}
	}

	protected int MaxNumberOfProjections
	{
		get
		{
			return m_maxNumberOfProjections;
		}
		set
		{
			m_maxNumberOfProjections.Value = value;
		}
	}

	protected int MaxNumberOfBlocksPerProjection
	{
		get
		{
			return m_maxNumberOfBlocksPerProjection;
		}
		set
		{
			m_maxNumberOfBlocksPerProjection.Value = value;
		}
	}

	protected bool GetOwnershipFromProjector
	{
		get
		{
			return m_getOwnershipFromProjector;
		}
		set
		{
			m_getOwnershipFromProjector.Value = value;
		}
	}

	protected bool KeepProjection
	{
		get
		{
			return m_keepProjection;
		}
		set
		{
			m_keepProjection.Value = value;
		}
	}

	protected bool MarkUnfinishedBlocks
	{
		get
		{
			return m_markUnfinishedBlocks;
		}
		set
		{
			m_markUnfinishedBlocks.Value = value;
		}
	}

	protected bool MarkMissingBlocks
	{
		get
		{
			return m_markMissingBlocks;
		}
		set
		{
			m_markMissingBlocks.Value = value;
		}
	}

	protected int RemainingBlocks => m_remainingBlocks;

	public bool IsActivating { get; set; }

	public float Scale
	{
		get
		{
			if (!BlockDefinition.AllowScaling)
			{
				return 1f;
			}
			return m_projectionScale;
		}
	}

	public bool AllowScaling => BlockDefinition.AllowScaling;

	public bool AllowWelding
	{
		get
		{
			if (BlockDefinition.AllowWelding && !BlockDefinition.AllowScaling)
			{
				return !BlockDefinition.IgnoreSize;
			}
			return false;
		}
	}

	public override bool IsTieredUpdateSupported => true;

	public bool TierCanProject
	{
		get
		{
			if (!m_tierCanProject)
			{
				return m_projectionTimer > 0;
			}
			return true;
		}
		private set
		{
			if (m_tierCanProject != value)
			{
				if (!value)
				{
					m_projectionTimer = PROJECTION_TIME_IN_FRAMES;
					m_tierCanProject = value;
				}
				else
				{
					m_tierCanProject = value;
					MyProjector_IsWorkingChanged(this);
				}
			}
		}
	}

	VRage.Game.ModAPI.IMyCubeGrid Sandbox.ModAPI.IMyProjector.ProjectedGrid => ProjectedGrid;

	Vector3I Sandbox.ModAPI.Ingame.IMyProjector.ProjectionOffset
	{
		get
		{
			return m_projectionOffset;
		}
		set
		{
			m_projectionOffset = value;
		}
	}

	Vector3I Sandbox.ModAPI.Ingame.IMyProjector.ProjectionRotation
	{
		get
		{
			return m_projectionRotation;
		}
		set
		{
			m_projectionRotation = value;
		}
	}

	[Obsolete("Use ProjectionOffset vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionOffsetX => m_projectionOffset.X;

	[Obsolete("Use ProjectionOffset vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionOffsetY => m_projectionOffset.Y;

	[Obsolete("Use ProjectionOffset vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionOffsetZ => m_projectionOffset.Z;

	[Obsolete("Use ProjectionRotation vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionRotX => m_projectionRotation.X * 90;

	[Obsolete("Use ProjectionRotation vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionRotY => m_projectionRotation.Y * 90;

	[Obsolete("Use ProjectionRotation vector instead.")]
	int Sandbox.ModAPI.Ingame.IMyProjector.ProjectionRotZ => m_projectionRotation.Z * 90;

	bool Sandbox.ModAPI.Ingame.IMyProjector.IsProjecting => IsProjecting();

	int Sandbox.ModAPI.Ingame.IMyProjector.RemainingBlocks => m_remainingBlocks;

	int Sandbox.ModAPI.Ingame.IMyProjector.TotalBlocks => m_totalBlocks;

	int Sandbox.ModAPI.Ingame.IMyProjector.RemainingArmorBlocks => m_remainingArmorBlocks;

	int Sandbox.ModAPI.Ingame.IMyProjector.BuildableBlocksCount => m_buildableBlocksCount;

	Dictionary<MyDefinitionBase, int> Sandbox.ModAPI.Ingame.IMyProjector.RemainingBlocksPerType
	{
		get
		{
			Dictionary<MyDefinitionBase, int> dictionary = new Dictionary<MyDefinitionBase, int>();
			foreach (KeyValuePair<MyCubeBlockDefinition, int> item in m_remainingBlocksPerType)
			{
				dictionary.Add(item.Key, item.Value);
			}
			return dictionary;
		}
	}

	bool Sandbox.ModAPI.Ingame.IMyProjector.ShowOnlyBuildable
	{
		get
		{
			return m_showOnlyBuildable;
		}
		set
		{
			m_showOnlyBuildable = value;
		}
	}

	int Sandbox.ModAPI.Ingame.IMyTextSurfaceProvider.SurfaceCount
	{
		get
		{
			if (m_multiPanel == null)
			{
				return 0;
			}
			return m_multiPanel.SurfaceCount;
		}
	}

	public MyProjectorBase()
	{
		m_clipboard = new MyProjectorClipboard(this, MyClipboardComponent.ClipboardDefinition.PastingSettings);
		m_spawnClipboard = new MyProjectorClipboard(this, MyClipboardComponent.ClipboardDefinition.PastingSettings);
		m_instantBuildingEnabled.ValueChanged += m_instantBuildingEnabled_ValueChanged;
		m_maxNumberOfProjections.ValueChanged += m_maxNumberOfProjections_ValueChanged;
		m_maxNumberOfBlocksPerProjection.ValueChanged += m_maxNumberOfBlocksPerProjection_ValueChanged;
		m_getOwnershipFromProjector.ValueChanged += m_getOwnershipFromProjector_ValueChanged;
		m_markMissingBlocks.ValueChanged += m_markMissingBlocks_ValueChanged;
		m_markUnfinishedBlocks.ValueChanged += m_markUnfinishedBlocks_ValueChanged;
		Render = new MyRenderComponentScreenAreas(this);
	}

	protected bool IsProjecting()
	{
		return m_clipboard.IsActive;
	}

	protected bool CanProject()
	{
		UpdateIsWorking();
		UpdateText();
		return IsWorking;
	}

	protected void OnOffsetsChanged()
	{
		m_shouldUpdateProjection = true;
		m_shouldUpdateTexts = true;
		SendNewOffset(m_projectionOffset, m_projectionRotation, m_projectionScale, m_showOnlyBuildable);
		if (AllowWelding)
		{
			Remap();
		}
	}

	public void SelectBlueprint()
	{
		MyEntity interactedEntity = null;
		if (MyGuiScreenTerminal.IsOpen)
		{
			interactedEntity = MyGuiScreenTerminal.InteractedEntity;
			MyGuiScreenTerminal.Hide();
		}
		SendRemoveProjection();
		MyBlueprintUtils.OpenBlueprintScreen(m_clipboard, allowCopyToClipboard: true, MyBlueprintAccessType.PROJECTOR, (MyGuiBlueprintScreen_Reworked bp) =>
		{
			if (bp != null)
			{
				bp.Closed += (MyGuiScreenBase screen, bool isUnloading) =>
				{
					OnBlueprintScreen_Closed(screen, interactedEntity, isUnloading);
				};
			}
		});
	}

	public bool SelectPrefab(string prefabName)
	{
		MyObjectBuilder_CubeGrid[] gridPrefab = MyPrefabManager.Static.GetGridPrefab(prefabName);
		if (gridPrefab == null || gridPrefab.Length == 0)
		{
			return false;
		}
		m_clipboard.Deactivate();
		m_clipboard.SetGridFromBuilders(gridPrefab, Vector3.Zero, 0f);
		InitFromObjectBuilder(new List<MyObjectBuilder_CubeGrid>(gridPrefab));
		return true;
	}

	public Vector3 GetProjectionTranslationOffset()
	{
		return m_projectionOffset * m_clipboard.GridSize * Scale;
	}

	private void RequestRemoveProjection()
	{
		m_removeRequested = true;
		m_frameCount = 0;
	}

	private void RemoveProjection(bool keepProjection)
	{
		m_hiddenBlock = null;
		if (ProjectedGrid != null)
		{
			MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(BuiltBy);
			if (myIdentity != null)
			{
				int previewGridsPCU = GetPreviewGridsPCU();
				myIdentity.BlockLimits.DecreaseBlocksBuilt(BlockDefinition.GetLimitType(), previewGridsPCU, CubeGrid, modifyBlockCount: false);
				CubeGrid.BlocksPCU -= previewGridsPCU;
			}
		}
		m_clipboard.Deactivate();
		if (!keepProjection)
		{
			m_clipboard.Clear();
			m_originalGridBuilders = null;
			MyBlueprintIdTracker.OnRemove(this, m_reservedIds);
		}
		m_blockMarker.ClearMarkers();
		UpdateSounds();
		SetEmissiveStateWorking();
		m_statsDirty = true;
		UpdateText();
		RaisePropertiesChanged();
	}

	private int GetPreviewGridsPCU()
	{
		int num = 0;
		foreach (MyCubeGrid previewGrid in m_clipboard.PreviewGrids)
		{
			num += previewGrid.CubeBlocks.Count;
		}
		return num;
	}

	private void ResetRotation()
	{
		SetRotation(m_clipboard, -m_projectionRotation);
	}

	private void SetRotation(MyGridClipboard clipboard, Vector3I rotation)
	{
		clipboard.RotateAroundAxis(0, Math.Sign(rotation.X), newlyPressed: true, Math.Abs((float)rotation.X * 1.570796f));
		clipboard.RotateAroundAxis(1, Math.Sign(rotation.Y), newlyPressed: true, Math.Abs((float)rotation.Y * 1.570796f));
		clipboard.RotateAroundAxis(2, Math.Sign(rotation.Z), newlyPressed: true, Math.Abs((float)rotation.Z * 1.570796f));
	}

	private void OnBlueprintScreen_Closed(MyGuiScreenBase source, MyEntity interactedEntity = null, bool isUnloading = false)
	{
		if (!isUnloading)
		{
			List<MyObjectBuilder_CubeGrid> copiedGrids = m_clipboard.CopiedGrids;
			InitFromObjectBuilder(copiedGrids, interactedEntity);
			ReopenTerminal(interactedEntity);
		}
	}

	private void InitFromObjectBuilder(List<MyObjectBuilder_CubeGrid> gridsObs, MyEntity interactedEntity = null)
	{
		ResourceSink.Update();
		UpdateIsWorking();
		if (gridsObs.Count == 0 || !IsWorking)
		{
			RemoveProjection(keepProjection: false);
			if (interactedEntity != null)
			{
				ReopenTerminal(interactedEntity);
			}
			return;
		}
		if (!BlockDefinition.IgnoreSize && m_clipboard.GridSize != CubeGrid.GridSize)
		{
			RemoveProjection(keepProjection: false);
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning), messageText: MyTexts.Get(MySpaceTexts.NotificationProjectorGridSize), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: (MyGuiScreenMessageBox.ResultEnum result) =>
			{
				if (interactedEntity != null)
				{
					ReopenTerminal(interactedEntity);
				}
			}));
			return;
		}
		if (gridsObs.Count > 1 && AllowWelding)
		{
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning), messageText: MyTexts.Get(MySpaceTexts.NotificationProjectorMultipleGrids)));
		}
		int largestGridIndex = -1;
		int num = -1;
		if (AllowWelding)
		{
			for (int num2 = 0; num2 < gridsObs.Count; num2++)
			{
				int count = gridsObs[num2].CubeBlocks.Count;
				if (count > num)
				{
					num = count;
					largestGridIndex = num2;
				}
			}
		}
		List<MyObjectBuilder_CubeGrid> gridBuilders = new List<MyObjectBuilder_CubeGrid>();
		m_originalGridBuilders = null;
		Parallel.Start(() =>
		{
			if (largestGridIndex != -1)
			{
				gridBuilders.Add((MyObjectBuilder_CubeGrid)gridsObs[largestGridIndex].Clone());
			}
			else
			{
				foreach (MyObjectBuilder_CubeGrid gridsOb in gridsObs)
				{
					gridBuilders.Add((MyObjectBuilder_CubeGrid)gridsOb.Clone());
				}
			}
			foreach (MyObjectBuilder_CubeGrid gridsOb2 in gridsObs)
			{
				m_clipboard.ProcessCubeGrid(gridsOb2);
			}
			foreach (MyObjectBuilder_CubeGrid item in gridBuilders)
			{
				MyEntities.RemapObjectBuilder(item);
			}
		}, () =>
		{
			if (gridBuilders.Count > 0 && m_originalGridBuilders == null)
			{
				m_originalGridBuilders = gridBuilders;
				SendNewBlueprint(m_originalGridBuilders);
			}
		});
	}

	private void ReopenTerminal(MyEntity interactedEntity = null)
	{
		if (!MyGuiScreenTerminal.IsOpen)
		{
			MyGuiScreenTerminal.Show(MyTerminalPageEnum.ControlPanel, MySession.Static.LocalCharacter, interactedEntity ?? this);
		}
		MyGuiScreenTerminal.SwitchToControlPanelBlock(this);
	}

	protected bool ScenarioSettingsEnabled()
	{
		if (!MySession.Static.Settings.ScenarioEditMode)
		{
			return MySession.Static.IsScenario;
		}
		return true;
	}

	protected bool CanEditInstantBuildingSettings()
	{
		if (CanEnableInstantBuilding())
		{
			return m_instantBuildingEnabled;
		}
		return false;
	}

	protected bool CanEnableInstantBuilding()
	{
		return MySession.Static.Settings.ScenarioEditMode;
	}

	protected bool CanSpawnProjection()
	{
		if (!m_instantBuildingEnabled)
		{
			return false;
		}
		if (ProjectedGrid == null)
		{
			return false;
		}
		int num = 0;
		foreach (MyCubeGrid previewGrid in m_clipboard.PreviewGrids)
		{
			num += previewGrid.CubeBlocks.Count;
		}
		if ((int)m_maxNumberOfBlocksPerProjection < 10000 && (int)m_maxNumberOfBlocksPerProjection < num)
		{
			return false;
		}
		if (m_projectionsRemaining == 0)
		{
			return false;
		}
		if (!ScenarioSettingsEnabled())
		{
			return false;
		}
		return true;
	}

	protected void TrySetInstantBuilding(bool v)
	{
		if (CanEnableInstantBuilding())
		{
			InstantBuildingEnabled = v;
		}
	}

	protected void TrySetGetOwnership(bool v)
	{
		if (CanEnableInstantBuilding())
		{
			GetOwnershipFromProjector = v;
		}
	}

	protected void TrySpawnProjection()
	{
		if (CanSpawnProjection())
		{
			SendSpawnProjection();
		}
	}

	protected void TryChangeMaxNumberOfBlocksPerProjection(float v)
	{
		if (CanEditInstantBuildingSettings())
		{
			MaxNumberOfBlocksPerProjection = (int)Math.Round(v);
		}
	}

	protected void TryChangeNumberOfProjections(float v)
	{
		if (CanEditInstantBuildingSettings())
		{
			MaxNumberOfProjections = (int)Math.Round(v);
		}
	}

	public void ShowCube(MySlimBlock cubeBlock, bool canBuild)
	{
		float transparency = 0f;
		if (!MyRenderProxy.Settings.IsProjectorNoTransparencyModeEnabled)
		{
			transparency = (canBuild ? 0.25f : MyGridConstants.PROJECTOR_TRANSPARENCY);
		}
		SetTransparency(cubeBlock, transparency);
	}

	public void HideCube(MySlimBlock cubeBlock)
	{
		SetTransparency(cubeBlock, 1f);
	}

	protected virtual void SetTransparency(MySlimBlock cubeBlock, float transparency)
	{
		transparency = 0f - transparency;
		if (cubeBlock.Dithering != transparency || cubeBlock.CubeGrid.Render.Transparency != transparency)
		{
			cubeBlock.CubeGrid.Render.Transparency = transparency;
			cubeBlock.CubeGrid.Render.CastShadows = false;
			cubeBlock.Dithering = transparency;
			cubeBlock.UpdateVisual();
			MyCubeBlock fatBlock = cubeBlock.FatBlock;
			if (fatBlock != null)
			{
				fatBlock.Render.CastShadows = false;
				SetTransparencyForSubparts(fatBlock, transparency);
			}
			if (fatBlock != null && fatBlock.UseObjectsComponent != null && fatBlock.UseObjectsComponent.DetectorPhysics != null)
			{
				fatBlock.UseObjectsComponent.DetectorPhysics.Enabled = false;
			}
		}
	}

	private void SetTransparencyForSubparts(MyEntity renderEntity, float transparency)
	{
		renderEntity.Render.CastShadows = false;
		if (renderEntity.Subparts == null)
		{
			return;
		}
		foreach (KeyValuePair<string, MyEntitySubpart> subpart in renderEntity.Subparts)
		{
			subpart.Value.Render.Transparency = transparency;
			subpart.Value.Render.CastShadows = false;
			subpart.Value.Render.RemoveRenderObjects();
			subpart.Value.Render.AddRenderObjects();
			SetTransparencyForSubparts(subpart.Value, transparency);
		}
	}

	private void HideIntersectedBlock()
	{
		if ((bool)m_instantBuildingEnabled)
		{
			return;
		}
		MyCharacter localCharacter = MySession.Static.LocalCharacter;
		if (localCharacter == null)
		{
			return;
		}
		Vector3D translation = localCharacter.GetHeadMatrix(includeY: true).Translation;
		if (ProjectedGrid == null)
		{
			return;
		}
		Vector3I pos = ProjectedGrid.WorldToGridInteger(translation);
		MySlimBlock cubeBlock = ProjectedGrid.GetCubeBlock(pos);
		if (cubeBlock != null)
		{
			if (Math.Abs(cubeBlock.Dithering) < 1f && m_hiddenBlock != cubeBlock)
			{
				if (m_hiddenBlock != null)
				{
					ShowCube(m_hiddenBlock, CanBuild(m_hiddenBlock));
				}
				HideCube(cubeBlock);
				m_hiddenBlock = cubeBlock;
			}
		}
		else if (m_hiddenBlock != null)
		{
			ShowCube(m_hiddenBlock, CanBuild(m_hiddenBlock));
			m_hiddenBlock = null;
		}
	}

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		MyResourceSinkComponent myResourceSinkComponent = new MyResourceSinkComponent();
		myResourceSinkComponent.Init(BlockDefinition.ResourceSinkGroup, BlockDefinition.RequiredPowerInput, CalculateRequiredPowerInput, this);
		ResourceSink = myResourceSinkComponent;
		m_blockMarker = new MyProjectorBlockMarker(MySandboxGame.Config.ProjectorBlockMarkerMaxMissingBlocks, MySandboxGame.Config.ProjectorBlockMarkerMaxUnfinishedBlocks);
		base.Init(objectBuilder, cubeGrid);
		if (MyFakes.ENABLE_PROJECTOR_BLOCK)
		{
			MyObjectBuilder_ProjectorBase myObjectBuilder_ProjectorBase = (MyObjectBuilder_ProjectorBase)objectBuilder;
			List<MyObjectBuilder_CubeGrid> list = new List<MyObjectBuilder_CubeGrid>();
			if ((myObjectBuilder_ProjectorBase.ProjectedGrids == null || myObjectBuilder_ProjectorBase.ProjectedGrids.Count == 0) && myObjectBuilder_ProjectorBase.ProjectedGrid != null)
			{
				list.Add(myObjectBuilder_ProjectorBase.ProjectedGrid);
			}
			else
			{
				list = myObjectBuilder_ProjectorBase.ProjectedGrids;
			}
			m_projectionOffset = Vector3I.Clamp(myObjectBuilder_ProjectorBase.ProjectionOffset, new Vector3I(-50), new Vector3I(50));
			int num = (int)(360f / (float)BlockDefinition.RotationAngleStepDeg);
			m_projectionRotation = Vector3I.Clamp(myObjectBuilder_ProjectorBase.ProjectionRotation, new Vector3I(-num), new Vector3I(num));
			m_projectionScale = myObjectBuilder_ProjectorBase.Scale;
			m_keepProjection.SetLocalValue(myObjectBuilder_ProjectorBase.KeepProjection);
			if (list != null && list.Count > 0)
			{
				m_savedProjections = list;
			}
			m_showOnlyBuildable = myObjectBuilder_ProjectorBase.ShowOnlyBuildable;
			m_instantBuildingEnabled.SetLocalValue(myObjectBuilder_ProjectorBase.InstantBuildingEnabled);
			m_maxNumberOfProjections.SetLocalValue(MathHelper.Clamp(myObjectBuilder_ProjectorBase.MaxNumberOfProjections, 0, 1000));
			m_maxNumberOfBlocksPerProjection.SetLocalValue(MathHelper.Clamp(myObjectBuilder_ProjectorBase.MaxNumberOfBlocks, 0, 10000));
			m_getOwnershipFromProjector.SetLocalValue(myObjectBuilder_ProjectorBase.GetOwnershipFromProjector);
			m_projectionsRemaining = MathHelper.Clamp(myObjectBuilder_ProjectorBase.ProjectionsRemaining, 0, m_maxNumberOfProjections);
			MarkUnfinishedBlocks = myObjectBuilder_ProjectorBase.MarkUnfinishedBlocks;
			MarkMissingBlocks = myObjectBuilder_ProjectorBase.MarkMissingBlocks;
			IsWorkingChanged += MyProjector_IsWorkingChanged;
			myResourceSinkComponent.IsPoweredChanged += PowerReceiver_IsPoweredChanged;
			ResourceSink.Update();
			m_statsDirty = true;
			UpdateText();
			NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
			SlimBlock.ComponentStack.IsFunctionalChanged += ComponentStack_IsFunctionalChanged;
			EnabledChanged += OnEnabledChanged;
		}
	}

	private void InitializeClipboard()
	{
		if (!m_clipboard.HasCopiedGrids() || m_clipboard.IsActive || IsActivating)
		{
			return;
		}
		int num = 0;
		foreach (MyObjectBuilder_CubeGrid copiedGrid in m_clipboard.CopiedGrids)
		{
			num += copiedGrid.CubeBlocks.Count;
		}
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(BuiltBy);
		if (myIdentity != null)
		{
			int num2 = num;
			if (!MySession.Static.CheckLimitsAndNotify(BuiltBy, BlockDefinition.GetLimitType(), num2))
			{
				return;
			}
			myIdentity.BlockLimits.IncreaseBlocksBuilt(BlockDefinition.GetLimitType(), num2, CubeGrid, modifyBlockCount: false);
			CubeGrid.BlocksPCU += num2;
		}
		IsActivating = true;
		m_clipboard.Activate(() =>
		{
			if (m_clipboard.PreviewGrids.Count != 0)
			{
				foreach (MyCubeGrid previewGrid in m_clipboard.PreviewGrids)
				{
					previewGrid.Projector = this;
				}
			}
			m_forceUpdateProjection = true;
			m_shouldUpdateTexts = true;
			m_shouldResetBuildable = true;
			m_clipboard.ActuallyTestPlacement();
			SetRotation(m_clipboard, m_projectionRotation);
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME;
			IsActivating = false;
		});
	}

	public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false)
	{
		MyObjectBuilder_ProjectorBase myObjectBuilder_ProjectorBase = (MyObjectBuilder_ProjectorBase)base.GetObjectBuilderCubeBlock(copy);
		if (m_clipboard != null && m_clipboard.CopiedGrids != null && m_clipboard.CopiedGrids.Count > 0 && m_originalGridBuilders != null)
		{
			if (copy)
			{
				myObjectBuilder_ProjectorBase.ProjectedGrids = new List<MyObjectBuilder_CubeGrid>();
				foreach (MyObjectBuilder_CubeGrid originalGridBuilder in m_originalGridBuilders)
				{
					MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = (MyObjectBuilder_CubeGrid)originalGridBuilder.Clone();
					MyEntities.RemapObjectBuilder(myObjectBuilder_CubeGrid);
					myObjectBuilder_ProjectorBase.ProjectedGrids.Add(myObjectBuilder_CubeGrid);
				}
			}
			else
			{
				myObjectBuilder_ProjectorBase.ProjectedGrids = m_originalGridBuilders;
			}
		}
		else if ((myObjectBuilder_ProjectorBase.ProjectedGrids == null || myObjectBuilder_ProjectorBase.ProjectedGrids.Count == 0) && m_savedProjections != null && m_savedProjections.Count > 0 && CubeGrid.Projector == null)
		{
			myObjectBuilder_ProjectorBase.ProjectedGrids = m_savedProjections;
		}
		else
		{
			myObjectBuilder_ProjectorBase.ProjectedGrids = null;
		}
		myObjectBuilder_ProjectorBase.ProjectionOffset = m_projectionOffset;
		myObjectBuilder_ProjectorBase.ProjectionRotation = m_projectionRotation;
		myObjectBuilder_ProjectorBase.KeepProjection = m_keepProjection;
		myObjectBuilder_ProjectorBase.Scale = m_projectionScale;
		myObjectBuilder_ProjectorBase.ShowOnlyBuildable = m_showOnlyBuildable;
		myObjectBuilder_ProjectorBase.InstantBuildingEnabled = m_instantBuildingEnabled;
		myObjectBuilder_ProjectorBase.MaxNumberOfProjections = m_maxNumberOfProjections;
		myObjectBuilder_ProjectorBase.MaxNumberOfBlocks = m_maxNumberOfBlocksPerProjection;
		myObjectBuilder_ProjectorBase.ProjectionsRemaining = m_projectionsRemaining;
		myObjectBuilder_ProjectorBase.GetOwnershipFromProjector = m_getOwnershipFromProjector;
		myObjectBuilder_ProjectorBase.MarkUnfinishedBlocks = MarkUnfinishedBlocks;
		myObjectBuilder_ProjectorBase.MarkMissingBlocks = MarkMissingBlocks;
		return myObjectBuilder_ProjectorBase;
	}

	private void UpdateStats()
	{
		m_totalBlocks = ProjectedGrid.CubeBlocks.Count;
		m_remainingArmorBlocks = 0;
		m_remainingBlocksPerType.Clear();
		foreach (MySlimBlock cubeBlock2 in ProjectedGrid.CubeBlocks)
		{
			Vector3D coords = ProjectedGrid.GridIntegerToWorld(cubeBlock2.Position);
			Vector3I pos = CubeGrid.WorldToGridInteger(coords);
			MySlimBlock cubeBlock = CubeGrid.GetCubeBlock(pos);
			if (cubeBlock == null || cubeBlock2.BlockDefinition.Id != cubeBlock.BlockDefinition.Id)
			{
				if (cubeBlock2.FatBlock == null)
				{
					m_remainingArmorBlocks++;
				}
				else if (!m_remainingBlocksPerType.ContainsKey(cubeBlock2.BlockDefinition))
				{
					m_remainingBlocksPerType.Add(cubeBlock2.BlockDefinition, 1);
				}
				else
				{
					m_remainingBlocksPerType[cubeBlock2.BlockDefinition]++;
				}
			}
		}
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		if (!m_tierCanProject && m_projectionTimer > 0)
		{
			m_projectionTimer--;
			if (m_projectionTimer == 0)
			{
				MyProjector_IsWorkingChanged(this);
			}
		}
		ResourceSink.Update();
		if (m_cubeGridChanged)
		{
			MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(BuiltBy);
			if (myIdentity != null)
			{
				int previewGridsPCU = GetPreviewGridsPCU();
				m_oldGrid.BlocksPCU -= previewGridsPCU;
				myIdentity.BlockLimits.DecreaseBlocksBuilt(BlockDefinition.GetLimitType(), previewGridsPCU, m_oldGrid, modifyBlockCount: false);
				CubeGrid.BlocksPCU += previewGridsPCU;
				myIdentity.BlockLimits.IncreaseBlocksBuilt(BlockDefinition.GetLimitType(), previewGridsPCU, CubeGrid, modifyBlockCount: false);
			}
			m_cubeGridChanged = false;
		}
		if (m_removeRequested)
		{
			m_frameCount++;
			if (m_frameCount > 10)
			{
				UpdateIsWorking();
				if ((!IsWorking || !TierCanProject) && IsProjecting())
				{
					RemoveProjection(keepProjection: true);
				}
				m_frameCount = 0;
				m_removeRequested = false;
			}
		}
		if (!m_clipboard.IsActive)
		{
			return;
		}
		m_clipboard.Update();
		if (m_shouldResetBuildable)
		{
			m_shouldResetBuildable = false;
			foreach (MySlimBlock cubeBlock in ProjectedGrid.CubeBlocks)
			{
				HideCube(cubeBlock);
			}
		}
		if (m_forceUpdateProjection || (m_shouldUpdateProjection && MySandboxGame.TotalGamePlayTimeInMilliseconds - m_lastUpdate > 2000))
		{
			if (MyRenderProxy.Settings.IsProjectorFullTransparencyModeEnabled)
			{
				RemoveProjection(keepProjection: true);
			}
			else
			{
				UpdateProjection();
			}
			m_shouldUpdateProjection = false;
			m_forceUpdateProjection = false;
			m_lastUpdate = MySandboxGame.TotalGamePlayTimeInMilliseconds;
		}
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (m_clipboard.IsActive && (bool)m_instantBuildingEnabled)
		{
			m_clipboard.ActuallyTestPlacement();
		}
		if (!AllowScaling || ProjectedGrid == null)
		{
			return;
		}
		foreach (MyCubeGrid previewGrid in m_clipboard.PreviewGrids)
		{
			bool flag = IsInRange();
			if (previewGrid.InScene != flag)
			{
				if (flag)
				{
					MyEntities.Add(previewGrid);
				}
				else
				{
					MyEntities.Remove(previewGrid);
				}
			}
		}
	}

	private void UpdateProjection()
	{
		if ((bool)m_instantBuildingEnabled)
		{
			if (ProjectedGrid == null)
			{
				return;
			}
			foreach (MySlimBlock cubeBlock in ProjectedGrid.CubeBlocks)
			{
				ShowCube(cubeBlock, canBuild: true);
			}
			m_clipboard.HasPreviewBBox = true;
		}
		else
		{
			if (!m_updateTask.IsComplete)
			{
				return;
			}
			m_hiddenBlock = null;
			if (m_clipboard.PreviewGrids.Count == 0)
			{
				return;
			}
			foreach (MyCubeGrid previewGrid in m_clipboard.PreviewGrids)
			{
				previewGrid.Render.Transparency = 0f;
			}
			m_updateTask = MyProjectorUpdateWork.Start(this);
		}
	}

	public override bool SetEmissiveStateWorking()
	{
		if (IsWorking)
		{
			if (IsProjecting())
			{
				return SetEmissiveState(MyCubeBlock.m_emissiveNames.Alternative, Render.RenderObjectIDs[0]);
			}
			return SetEmissiveState(MyCubeBlock.m_emissiveNames.Working, Render.RenderObjectIDs[0]);
		}
		return false;
	}

	private void UpdateSounds()
	{
		UpdateIsWorking();
		if (!IsWorking)
		{
			return;
		}
		if (IsProjecting())
		{
			if (m_soundEmitter != null && m_soundEmitter.SoundId != BlockDefinition.PrimarySound.Arcade && m_soundEmitter.SoundId != BlockDefinition.PrimarySound.Realistic)
			{
				m_soundEmitter.StopSound(forced: false);
				m_soundEmitter.PlaySound(BlockDefinition.PrimarySound);
			}
		}
		else if (m_soundEmitter != null && m_soundEmitter.SoundId != BlockDefinition.IdleSound.Arcade && m_soundEmitter.SoundId != BlockDefinition.IdleSound.Realistic)
		{
			m_soundEmitter.StopSound(forced: false);
			m_soundEmitter.PlaySound(BlockDefinition.IdleSound);
		}
	}

	protected override void UpdateDetailedInfo(StringBuilder detailedInfo)
	{
		base.UpdateDetailedInfo(detailedInfo);
		if ((bool)m_instantBuildingEnabled)
		{
			UpdateBaseText(detailedInfo);
			if (m_clipboard.IsActive && ProjectedGrid != null)
			{
				if ((int)m_maxNumberOfBlocksPerProjection < 10000)
				{
					detailedInfo.Append("\n");
					detailedInfo.Append("Ship blocks: " + ProjectedGrid.BlocksCount + "/" + m_maxNumberOfBlocksPerProjection);
				}
				if ((int)m_maxNumberOfProjections < 1000)
				{
					detailedInfo.Append("\n");
					detailedInfo.Append("Projections remaining: " + m_projectionsRemaining + "/" + m_maxNumberOfProjections);
				}
			}
			return;
		}
		if (m_statsDirty && m_clipboard.IsActive)
		{
			UpdateStats();
		}
		m_statsDirty = false;
		UpdateBaseText(detailedInfo);
		if (!m_clipboard.IsActive || !AllowWelding)
		{
			return;
		}
		detailedInfo.Append("\n");
		if (m_buildableBlocksCount > 0)
		{
			detailedInfo.Append("\n");
		}
		else
		{
			detailedInfo.Append("WARNING! Projection out of bounds!\n");
		}
		detailedInfo.Append("Build progress: " + (m_totalBlocks - m_remainingBlocks) + "/" + m_totalBlocks);
		if (m_remainingArmorBlocks > 0 || m_remainingBlocksPerType.Count != 0)
		{
			detailedInfo.Append("\nBlocks remaining:\n");
			detailedInfo.Append("Armor blocks: " + m_remainingArmorBlocks);
			{
				foreach (KeyValuePair<MyCubeBlockDefinition, int> item in m_remainingBlocksPerType)
				{
					detailedInfo.Append("\n");
					detailedInfo.Append(item.Key.DisplayNameText + ": " + item.Value);
				}
				return;
			}
		}
		detailedInfo.Append("\nComplete!");
	}

	private void UpdateText()
	{
		SetDetailedInfoDirty();
		if (!m_instantBuildingEnabled && m_statsDirty)
		{
			if (m_clipboard.IsActive)
			{
				UpdateStats();
			}
			RaisePropertiesChanged();
		}
	}

	private void UpdateBaseText(StringBuilder detailedInfo)
	{
		detailedInfo.AppendStringBuilder(MyTexts.Get(MyCommonTexts.BlockPropertiesText_Type));
		detailedInfo.Append(BlockDefinition.DisplayNameText);
		detailedInfo.Append("\n");
		detailedInfo.AppendStringBuilder(MyTexts.Get(MySpaceTexts.BlockPropertiesText_MaxRequiredInput));
		MyValueFormatter.AppendWorkInBestUnit(BlockDefinition.RequiredPowerInput, detailedInfo);
	}

	private void ShowNotification(MyStringId textToDisplay)
	{
		MyHudNotification notification = new MyHudNotification(textToDisplay, 5000, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 0, MyNotificationLevel.Important);
		MyHud.Notifications.Add(notification);
	}

	protected override void Closing()
	{
		base.Closing();
		if (m_clipboard.IsActive)
		{
			RemoveProjection(keepProjection: false);
		}
	}

	private void CubeGrid_OnGridSplit(MyCubeGrid grid1, MyCubeGrid grid2)
	{
		if (m_originalGridBuilders != null && Sync.IsServer && !MarkedForClose && !Closed && AllowWelding)
		{
			Remap();
		}
	}

	public override void OnRegisteredToGridSystems()
	{
		if (m_originalGridBuilders != null && Sync.IsServer && AllowWelding)
		{
			Remap();
		}
	}

	private void Remap()
	{
		if (m_originalGridBuilders == null || m_originalGridBuilders.Count <= 0 || !Sync.IsServer)
		{
			return;
		}
		foreach (MyObjectBuilder_CubeGrid originalGridBuilder in m_originalGridBuilders)
		{
			IMyRemapHelper helper = MyEntities.RemapObjectBuilder(originalGridBuilder);
			MyBlueprintIdTracker.OnRemap(this, helper);
		}
		SetNewBlueprint(m_originalGridBuilders);
	}

	private void PowerReceiver_IsPoweredChanged()
	{
		if (!ResourceSink.IsPoweredByType(MyResourceDistributorComponent.ElectricityId) && IsProjecting())
		{
			RequestRemoveProjection();
		}
		UpdateIsWorking();
		SetEmissiveStateWorking();
	}

	private float CalculateRequiredPowerInput()
	{
		if (!Enabled || !IsFunctional)
		{
			return 0f;
		}
		return BlockDefinition.RequiredPowerInput;
	}

	private void MyProjector_IsWorkingChanged(MyCubeBlock obj)
	{
		if ((!IsWorking || !TierCanProject) && IsProjecting())
		{
			RequestRemoveProjection();
		}
		else
		{
			SetEmissiveStateWorking();
			if (IsWorking && TierCanProject && !IsProjecting() && m_clipboard.HasCopiedGrids())
			{
				InitializeClipboard();
			}
		}
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	private void ComponentStack_IsFunctionalChanged()
	{
		ResourceSink.Update();
	}

	public override void UpdateOnceBeforeFrame()
	{
		base.UpdateOnceBeforeFrame();
		if (CubeGrid.Physics != null && m_savedProjections != null && m_savedProjections.Count > 0)
		{
			MyObjectBuilder_CubeGrid[] array = new MyObjectBuilder_CubeGrid[m_savedProjections.Count];
			for (int i = 0; i < m_savedProjections.Count; i++)
			{
				MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = (MyObjectBuilder_CubeGrid)m_savedProjections[i].Clone();
				MyEntities.RemapObjectBuilder(myObjectBuilder_CubeGrid);
				m_clipboard.ProcessCubeGrid(myObjectBuilder_CubeGrid, disableFunctionalBlocks: false);
				array[i] = myObjectBuilder_CubeGrid;
			}
			m_clipboard.SetGridFromBuilders(array, Vector3.Zero, 0f);
			m_originalGridBuilders = m_savedProjections;
			CalculateNewBlockIds();
			MyBlueprintIdTracker.OnAdded(this, m_reservedIds);
			m_savedProjections = null;
			if (IsWorking)
			{
				InitializeClipboard();
			}
			RequestRemoveProjection();
		}
		UpdateSounds();
		SetEmissiveStateWorking();
	}

	private void previewGrid_OnBlockAdded(MySlimBlock obj)
	{
		m_shouldUpdateProjection = true;
		m_shouldUpdateTexts = true;
		if (m_originalGridBuilders == null || !IsProjecting())
		{
			return;
		}
		Vector3I vector3I = ProjectedGrid.WorldToGridInteger(CubeGrid.GridIntegerToWorld(obj.Position));
		if (!(obj.FatBlock is MyTerminalBlock myTerminalBlock))
		{
			return;
		}
		foreach (MyObjectBuilder_CubeGrid originalGridBuilder in m_originalGridBuilders)
		{
			foreach (MyObjectBuilder_BlockGroup blockGroup in originalGridBuilder.BlockGroups)
			{
				foreach (Vector3I block in blockGroup.Blocks)
				{
					if (vector3I == block)
					{
						MyBlockGroup myBlockGroup = new MyBlockGroup
						{
							Name = new StringBuilder(blockGroup.Name)
						};
						myBlockGroup.Blocks.Add(myTerminalBlock);
						CubeGrid.AddGroup(myBlockGroup);
					}
				}
			}
		}
		myTerminalBlock.CheckConnectionChanged += TerminalBlockOnCheckConnectionChanged;
	}

	private void TerminalBlockOnCheckConnectionChanged(MyCubeBlock myCubeBlock)
	{
		m_forceUpdateProjection = true;
		m_shouldUpdateTexts = true;
	}

	public void ForceUpdateProjection()
	{
		m_forceUpdateProjection = true;
		m_forceUpdateVisuals = true;
	}

	public void ForceInitializeClipboard()
	{
		if (!m_clipboard.IsActive && !MyRenderProxy.Settings.IsProjectorFullTransparencyModeEnabled)
		{
			InitializeClipboard();
		}
	}

	private void previewGrid_OnBlockRemoved(MySlimBlock obj)
	{
		m_shouldUpdateProjection = true;
		m_shouldUpdateTexts = true;
		if (obj != null && obj.FatBlock != null)
		{
			obj.FatBlock.CheckConnectionChanged -= TerminalBlockOnCheckConnectionChanged;
		}
	}

	private void PreviewGrid_OnGridBlockDamaged(VRage.Game.ModAPI.IMySlimBlock slimBlock, float damage, MyHitInfo? hitInfo, long attackerId)
	{
		PreviewGrid_OnBlockIntegrityChangedOrDamaged(slimBlock as MySlimBlock);
	}

	private void PreviewGrid_OnBlockIntegrityChangedOrDamaged(MySlimBlock block)
	{
		if (!MarkUnfinishedBlocks)
		{
			return;
		}
		if (Sync.IsDedicated)
		{
			MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnBlockIntegrityChangedOrDamaged, block.Position);
		}
		else
		{
			OnBlockIntegrityChangedOrDamaged(block.Position);
		}
	}

	[Event(null, 1369)]
	[Reliable]
	[Broadcast]
	private void OnBlockIntegrityChangedOrDamaged(Vector3I blockPos)
	{
		if (CubeGrid == null)
		{
			return;
		}
		MySlimBlock cubeBlock = CubeGrid.GetCubeBlock(blockPos);
		if (cubeBlock != null)
		{
			bool flag = (cubeBlock.BuildLevelRatio > 0f && cubeBlock.BuildLevelRatio < 1f) || cubeBlock.AccumulatedDamage > 0f || cubeBlock.CurrentDamage > 0f;
			if ((!flag || m_blockMarker.GpsMarkersUnfinished.Count < m_blockMarker.MaxUnfinishedBlocks) && m_blockMarker.GpsMarkersUnfinished.ContainsKey(cubeBlock.Position) != flag)
			{
				m_shouldUpdateProjection = true;
			}
		}
	}

	[Event(null, 1395)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void OnSpawnProjection()
	{
		if (!CanSpawnProjection())
		{
			return;
		}
		MyObjectBuilder_CubeGrid[] array = new MyObjectBuilder_CubeGrid[m_originalGridBuilders.Count];
		for (int i = 0; i < m_originalGridBuilders.Count; i++)
		{
			MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = (MyObjectBuilder_CubeGrid)m_originalGridBuilders[i].Clone();
			MyEntities.RemapObjectBuilder(myObjectBuilder_CubeGrid);
			if ((bool)m_getOwnershipFromProjector)
			{
				foreach (MyObjectBuilder_CubeBlock cubeBlock in myObjectBuilder_CubeGrid.CubeBlocks)
				{
					cubeBlock.Owner = OwnerId;
					cubeBlock.ShareMode = IDModule.ShareMode;
				}
			}
			array[i] = myObjectBuilder_CubeGrid;
		}
		m_spawnClipboard.SetGridFromBuilders(array, Vector3.Zero, 0f);
		m_spawnClipboard.ResetGridOrientation();
		if (!m_spawnClipboard.IsActive)
		{
			m_spawnClipboard.Activate();
		}
		SetRotation(m_spawnClipboard, m_projectionRotation);
		m_spawnClipboard.Update();
		if (m_spawnClipboard.ActuallyTestPlacement() && m_spawnClipboard.PasteGrid())
		{
			OnConfirmSpawnProjection();
		}
		m_spawnClipboard.Deactivate();
		m_spawnClipboard.Clear();
	}

	[Event(null, 1437)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void OnConfirmSpawnProjection()
	{
		if ((int)m_maxNumberOfProjections < 1000)
		{
			m_projectionsRemaining--;
		}
		if (!m_keepProjection)
		{
			RemoveProjection(keepProjection: false);
		}
		UpdateText();
		RaisePropertiesChanged();
	}

	private void m_instantBuildingEnabled_ValueChanged(SyncBase obj)
	{
		m_shouldUpdateProjection = true;
		if ((bool)m_instantBuildingEnabled)
		{
			m_projectionsRemaining = m_maxNumberOfProjections;
		}
		RaisePropertiesChanged();
	}

	private void m_maxNumberOfProjections_ValueChanged(SyncBase obj)
	{
		m_projectionsRemaining = m_maxNumberOfProjections;
		RaisePropertiesChanged();
	}

	private void m_maxNumberOfBlocksPerProjection_ValueChanged(SyncBase obj)
	{
		RaisePropertiesChanged();
	}

	private void m_getOwnershipFromProjector_ValueChanged(SyncBase obj)
	{
		RaisePropertiesChanged();
	}

	private void m_markUnfinishedBlocks_ValueChanged(SyncBase obj)
	{
		m_shouldUpdateProjection = true;
	}

	private void m_markMissingBlocks_ValueChanged(SyncBase obj)
	{
		m_shouldUpdateProjection = true;
	}

	private void OnEnabledChanged(MyTerminalBlock myTerminalBlock)
	{
		ResourceSink.Update();
		if (!Enabled || !TierCanProject)
		{
			RemoveProjection(keepProjection: true);
		}
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		if (CubeGrid == null)
		{
			return;
		}
		CubeGrid.OnBlockAdded += previewGrid_OnBlockAdded;
		CubeGrid.OnBlockRemoved += previewGrid_OnBlockRemoved;
		CubeGrid.OnGridSplit += CubeGrid_OnGridSplit;
		CubeGrid.OnBlockIntegrityChanged += PreviewGrid_OnBlockIntegrityChangedOrDamaged;
		CubeGrid.OnGridBlockDamaged += PreviewGrid_OnGridBlockDamaged;
		foreach (MyCubeBlock fatBlock in CubeGrid.GetFatBlocks())
		{
			if (fatBlock is Sandbox.ModAPI.IMyTerminalBlock)
			{
				fatBlock.CheckConnectionChanged += TerminalBlockOnCheckConnectionChanged;
			}
		}
		UpdateProjectionVisibility();
	}

	public override void OnRemovedFromScene(object source)
	{
		base.OnRemovedFromScene(source);
		if (CubeGrid == null)
		{
			return;
		}
		CubeGrid.OnBlockAdded -= previewGrid_OnBlockAdded;
		CubeGrid.OnBlockRemoved -= previewGrid_OnBlockRemoved;
		CubeGrid.OnGridSplit -= CubeGrid_OnGridSplit;
		CubeGrid.OnBlockIntegrityChanged -= PreviewGrid_OnBlockIntegrityChangedOrDamaged;
		CubeGrid.OnGridBlockDamaged -= PreviewGrid_OnGridBlockDamaged;
		foreach (MyCubeBlock fatBlock in CubeGrid.GetFatBlocks())
		{
			if (fatBlock is Sandbox.ModAPI.IMyTerminalBlock)
			{
				fatBlock.CheckConnectionChanged -= TerminalBlockOnCheckConnectionChanged;
			}
		}
	}

	public override void OnCubeGridChanged(MyCubeGrid oldGrid)
	{
		base.OnCubeGridChanged(oldGrid);
		if (oldGrid != null)
		{
			m_oldGrid = oldGrid;
			m_cubeGridChanged = true;
		}
	}

	public bool IsInRange()
	{
		MyCamera mainCamera = MySector.MainCamera;
		if (mainCamera == null)
		{
			return false;
		}
		return Vector3D.DistanceSquared(PositionComp.WorldVolume.Center, mainCamera.Position) < 2500.0;
	}

	private bool CanBuild(MySlimBlock cubeBlock)
	{
		return CanBuild(cubeBlock, checkHavokIntersections: false) == BuildCheckResult.OK;
	}

	public BuildCheckResult CanBuild(MySlimBlock projectedBlock, bool checkHavokIntersections)
	{
		if (!AllowWelding)
		{
			return BuildCheckResult.NotWeldable;
		}
		MyBlockOrientation orientation = projectedBlock.Orientation;
		orientation.GetQuaternion(out var result);
		Quaternion result2 = Quaternion.Identity;
		Orientation.GetQuaternion(out result2);
		result = Quaternion.Multiply(Quaternion.Multiply(result2, ProjectionRotationQuaternion), result);
		Vector3I vector3I = CubeGrid.WorldToGridInteger(projectedBlock.CubeGrid.GridIntegerToWorld(projectedBlock.Min));
		Vector3I vector3I2 = CubeGrid.WorldToGridInteger(projectedBlock.CubeGrid.GridIntegerToWorld(projectedBlock.Max));
		Vector3I position = CubeGrid.WorldToGridInteger(projectedBlock.CubeGrid.GridIntegerToWorld(projectedBlock.Position));
		Vector3I vector3I3 = new Vector3I(Math.Min(vector3I.X, vector3I2.X), Math.Min(vector3I.Y, vector3I2.Y), Math.Min(vector3I.Z, vector3I2.Z));
		Vector3I vector3I4 = new Vector3I(Math.Max(vector3I.X, vector3I2.X), Math.Max(vector3I.Y, vector3I2.Y), Math.Max(vector3I.Z, vector3I2.Z));
		vector3I = vector3I3;
		vector3I2 = vector3I4;
		if (!CubeGrid.CanAddCubes(vector3I, vector3I2))
		{
			return BuildCheckResult.IntersectedWithGrid;
		}
		MyGridPlacementSettings settings = new MyGridPlacementSettings
		{
			SnapMode = SnapMode.OneFreeAxis
		};
		MyCubeBlockDefinition.MountPoint[] buildProgressModelMountPoints = projectedBlock.BlockDefinition.GetBuildProgressModelMountPoints(1f);
		if (MyCubeGrid.CheckConnectivity(CubeGrid, projectedBlock.BlockDefinition, buildProgressModelMountPoints, ref result, ref position))
		{
			if (CubeGrid.GetCubeBlock(position) == null)
			{
				if (checkHavokIntersections)
				{
					if (MyCubeGrid.TestPlacementAreaCube(CubeGrid, ref settings, vector3I, vector3I2, orientation, projectedBlock.BlockDefinition, 0uL, CubeGrid, ignoreFracturedPieces: false, isProjected: true, checkHavokIntersections))
					{
						return BuildCheckResult.OK;
					}
					return BuildCheckResult.IntersectedWithSomethingElse;
				}
				return BuildCheckResult.OK;
			}
			return BuildCheckResult.AlreadyBuilt;
		}
		return BuildCheckResult.NotConnected;
	}

	public void Build(MySlimBlock cubeBlock, long owner, long builder, bool requestInstant = true, long builtBy = 0L)
	{
		MySession.Static.Players.TryGetSteamId(owner);
		if (AllowWelding)
		{
			MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.BuildInternal, cubeBlock.Position, owner, builder, requestInstant, builtBy);
		}
	}

	[Event(null, 1656)]
	[Reliable]
	[Client]
	private static void NotifyAboutMissingDLC(uint missingDlcId, string playerName)
	{
		MyHudNotificationBase myHudNotificationBase = MyHud.Notifications.Get(MyNotificationSingletons.WelderMissingDLC);
		myHudNotificationBase.AddAliveTime(2500);
		if (MyDLCs.TryGetDLC(missingDlcId, out var dlc))
		{
			myHudNotificationBase.SetTextFormatArguments(playerName, MyTexts.Get(dlc.DisplayName));
		}
		MyHud.Notifications.Add(myHudNotificationBase);
	}

	private bool CheckMissingDlcs(MySlimBlock cubeBlock, long owner, long builder)
	{
		ulong steamId = MySession.Static.Players.TryGetSteamId(owner);
		MyDlcDefinition firstMissingDefinitionDLC = MySession.Static.GetComponent<MySessionComponentDLC>().GetFirstMissingDefinitionDLC(cubeBlock.BlockDefinition, steamId);
		if (firstMissingDefinitionDLC != null)
		{
			string arg = MyTexts.GetString(MySpaceTexts.Notification_UnknownPlayer);
			MyIdentity myIdentity;
			if ((myIdentity = MySession.Static.Players.TryGetIdentity(owner)) != null && !string.IsNullOrEmpty(myIdentity.DisplayPlatformName))
			{
				arg = myIdentity.DisplayPlatformName;
			}
			if (MyEntities.TryGetEntityById(builder, out var entity))
			{
				ulong value = 0uL;
				MyEntityController controller;
				if (entity is MyCharacter myCharacter)
				{
					value = myCharacter.ControlSteamId;
				}
				else if (entity is MyCubeBlock myCubeBlock && (controller = myCubeBlock.CubeGrid.GridSystems.ControlSystem.GetController()) != null)
				{
					value = controller.Player.Id.SteamId;
				}
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => NotifyAboutMissingDLC, firstMissingDefinitionDLC.AppId, arg, new EndpointId(value));
			}
			return false;
		}
		return true;
	}

	[Event(null, 1703)]
	[Reliable]
	[Server]
	private void BuildInternal(Vector3I cubeBlockPosition, long owner, long builder, bool requestInstant = true, long builtBy = 0L)
	{
		if (!MyEventContext.Current.IsLocallyInvoked)
		{
			MyPlayer playerById = MySession.Static.Players.GetPlayerById(new MyPlayer.PlayerId(MyEventContext.Current.Sender.Value));
			if (playerById?.Character == null || playerById.Character.EntityId != builder || playerById.Controller?.ControlledEntity != playerById.Character)
			{
				return;
			}
		}
		ulong num = MySession.Static.Players.TryGetSteamId(owner);
		if (ProjectedGrid == null)
		{
			return;
		}
		MySlimBlock cubeBlock = ProjectedGrid.GetCubeBlock(cubeBlockPosition);
		if (cubeBlock == null || cubeBlock.BlockDefinition == null || !AllowWelding)
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value, kick: false);
			return;
		}
		if (!MyEventContext.Current.IsLocallyInvoked)
		{
			long num2 = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
			if (num2 == 0L || builtBy != num2)
			{
				return;
			}
		}
		bool flag = requestInstant && MySession.Static.CreativeToolsEnabled(MyEventContext.Current.Sender.Value);
		int pcuToBuild = ((MySession.Static.CreativeMode | flag) ? cubeBlock.BlockDefinition.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST);
		if (MySession.Static.IsWithinWorldLimits(out var _, builtBy, cubeBlock.BlockDefinition.GetLimitType(), pcuToBuild, 1, CubeGrid.BlocksCount) != MySession.LimitResult.Passed || !CheckMissingDlcs(cubeBlock, owner, builder))
		{
			return;
		}
		if (MySession.Static.SurvivalMode && (!requestInstant || !MySession.Static.CreativeToolsEnabled(MyEventContext.Current.Sender.Value)))
		{
			if (!MyEntities.TryGetEntityById(builder, out var entity) || (!(entity is MyCharacter) && !(entity is Sandbox.ModAPI.IMyShipWelder)))
			{
				return;
			}
			MyInventoryBase builderInventory = MyCubeBuilder.BuildComponent.GetBuilderInventory(entity);
			MyCubeBlockDefinition.Component[] components = cubeBlock.BlockDefinition.Components;
			if (builderInventory == null || components == null || components.Length == 0 || builderInventory.GetItemAmount(components[0].Definition.Id) < 1)
			{
				return;
			}
		}
		Quaternion result = Quaternion.Identity;
		MyBlockOrientation orientation = cubeBlock.Orientation;
		Quaternion result2 = Quaternion.Identity;
		Orientation.GetQuaternion(out result2);
		orientation.GetQuaternion(out result);
		result = Quaternion.Multiply(ProjectionRotationQuaternion, result);
		result = Quaternion.Multiply(result2, result);
		MyCubeGrid cubeGrid = CubeGrid;
		MyCubeGrid cubeGrid2 = cubeBlock.CubeGrid;
		Vector3I vector3I = ((cubeBlock.FatBlock != null) ? cubeBlock.FatBlock.Min : cubeBlock.Position);
		Vector3I gridCoords = ((cubeBlock.FatBlock != null) ? cubeBlock.FatBlock.Max : cubeBlock.Position);
		Vector3I vector3I2 = cubeGrid.WorldToGridInteger(cubeGrid2.GridIntegerToWorld(vector3I));
		Vector3I vector3I3 = cubeGrid.WorldToGridInteger(cubeGrid2.GridIntegerToWorld(gridCoords));
		Vector3I center = cubeGrid.WorldToGridInteger(cubeGrid2.GridIntegerToWorld(cubeBlock.Position));
		MyCubeGrid.MyBlockLocation location = new MyCubeGrid.MyBlockLocation(min: new Vector3I(Math.Min(vector3I2.X, vector3I3.X), Math.Min(vector3I2.Y, vector3I3.Y), Math.Min(vector3I2.Z, vector3I3.Z)), max: new Vector3I(Math.Max(vector3I2.X, vector3I3.X), Math.Max(vector3I2.Y, vector3I3.Y), Math.Max(vector3I2.Z, vector3I3.Z)), blockDefinition: cubeBlock.BlockDefinition.Id, center: center, orientation: result, entityId: 0L, owner: owner);
		MyObjectBuilder_CubeBlock myObjectBuilder_CubeBlock = null;
		MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid = ((m_originalGridBuilders != null && m_originalGridBuilders.Count > 0) ? m_originalGridBuilders[0] : null);
		if (myObjectBuilder_CubeGrid != null)
		{
			foreach (MyObjectBuilder_CubeBlock cubeBlock2 in myObjectBuilder_CubeGrid.CubeBlocks)
			{
				if (cubeBlock2 == null || !((Vector3I)cubeBlock2.Min == vector3I) || !(cubeBlock2.GetId() == cubeBlock.BlockDefinition.Id))
				{
					continue;
				}
				myObjectBuilder_CubeBlock = (MyObjectBuilder_CubeBlock)cubeBlock2.Clone();
				if (MyDefinitionManagerBase.Static != null && myObjectBuilder_CubeBlock is MyObjectBuilder_BatteryBlock)
				{
					MyBatteryBlockDefinition myBatteryBlockDefinition = (MyBatteryBlockDefinition)MyDefinitionManager.Static.GetCubeBlockDefinition(myObjectBuilder_CubeBlock);
					if (myBatteryBlockDefinition != null)
					{
						((MyObjectBuilder_BatteryBlock)myObjectBuilder_CubeBlock).CurrentStoredPower = myBatteryBlockDefinition.InitialStoredPowerRatio * myBatteryBlockDefinition.MaxStoredPower;
					}
				}
			}
		}
		if (myObjectBuilder_CubeBlock == null)
		{
			myObjectBuilder_CubeBlock = cubeBlock.GetObjectBuilder();
			location.EntityId = MyEntityIdentifier.AllocateId();
		}
		myObjectBuilder_CubeBlock.ConstructionInventory = null;
		myObjectBuilder_CubeBlock.BuiltBy = builtBy;
		bool instantBuild = requestInstant && MySession.Static.CreativeToolsEnabled(MyEventContext.Current.Sender.Value);
		MyStringHash skinId = MySession.Static.GetComponent<MySessionComponentGameInventory>()?.ValidateItem(cubeBlock.SkinSubtypeId, num) ?? MyStringHash.NullOrEmpty;
		myObjectBuilder_CubeBlock.SkinSubtypeId = skinId.String;
		MyCubeGrid.MyBlockVisuals visuals = new MyCubeGrid.MyBlockVisuals(cubeBlock.ColorMaskHSV.PackHSVToUint(), skinId);
		cubeGrid.BuildBlockRequestInternal(visuals, location, myObjectBuilder_CubeBlock, builder, instantBuild, owner, MyEventContext.Current.IsLocallyInvoked ? num : MyEventContext.Current.Sender.Value, isProjection: true);
		HideCube(cubeBlock);
		m_projectionTimer = PROJECTION_TIME_IN_FRAMES;
	}

	private void CalculateNewBlockIds()
	{
		if (!Sync.IsServer)
		{
			return;
		}
		foreach (MyObjectBuilder_CubeGrid originalGridBuilder in m_originalGridBuilders)
		{
			foreach (MyObjectBuilder_CubeBlock cubeBlock in originalGridBuilder.CubeBlocks)
			{
				m_reservedIds.Add(cubeBlock.EntityId);
			}
		}
	}

	internal void SetNewBlueprint(List<MyObjectBuilder_CubeGrid> gridBuilders)
	{
		MyBlueprintIdTracker.OnRemove(this, m_reservedIds);
		m_reservedIds.Clear();
		m_originalGridBuilders = gridBuilders;
		List<MyObjectBuilder_CubeGrid> originalGridBuilders = m_originalGridBuilders;
		MyCubeGrid.CleanCubeGridsBeforeSetupForProjector(originalGridBuilders);
		CalculateNewBlockIds();
		MyBlueprintIdTracker.OnAdded(this, m_reservedIds);
		m_clipboard.SetGridFromBuilders(originalGridBuilders.ToArray(), Vector3.Zero, 0f, deactivate: false);
		BoundingBox boundingBox = BoundingBox.CreateInvalid();
		MyCubeSize gridSize = MyCubeSize.Small;
		foreach (MyObjectBuilder_CubeGrid item in originalGridBuilders)
		{
			boundingBox = boundingBox.Include(item.CalculateBoundingBox());
			if (item.GridSizeEnum == MyCubeSize.Large)
			{
				gridSize = item.GridSizeEnum;
			}
		}
		if ((bool)m_instantBuildingEnabled)
		{
			ResetRotation();
			m_projectionOffset.Y = Math.Abs((int)(boundingBox.Min.Y / MyDefinitionManager.Static.GetCubeSize(gridSize))) + 2;
		}
		if (Enabled && IsWorking)
		{
			if (BlockDefinition.AllowScaling)
			{
				m_projectionScale = MathHelper.Clamp(CubeGrid.GridSize / boundingBox.Size.Max(), 0.02f, 1f);
			}
			InitializeClipboard();
		}
	}

	internal void SetNewOffset(Vector3I positionOffset, Vector3I rotationOffset, bool onlyCanBuildBlock)
	{
		m_clipboard.ResetGridOrientation();
		m_projectionOffset = positionOffset;
		m_projectionRotation = rotationOffset;
		m_showOnlyBuildable = onlyCanBuildBlock;
		SetRotation(m_clipboard, m_projectionRotation);
	}

	private void SendNewBlueprint(List<MyObjectBuilder_CubeGrid> projectedGrids)
	{
		SetNewBlueprint(projectedGrids);
		MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnNewBlueprintSuccess, projectedGrids);
	}

	[Event(null, 1911)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[BroadcastExcept]
	private void OnNewBlueprintSuccess(List<MyObjectBuilder_CubeGrid> projectedGrids)
	{
		if (MyEventContext.Current.IsLocallyInvoked)
		{
			return;
		}
		if (!MySession.Static.IsUserScripter(MyEventContext.Current.Sender.Value))
		{
			bool flag = false;
			foreach (MyObjectBuilder_CubeGrid projectedGrid in projectedGrids)
			{
				MyObjectBuilder_CubeGrid grid = projectedGrid;
				flag |= RemoveScriptsFromProjection(ref grid);
			}
			if (flag)
			{
				MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.ShowScriptRemoveMessage, MyEventContext.Current.Sender);
			}
		}
		SetNewBlueprint(projectedGrids);
	}

	private bool RemoveScriptsFromProjection(ref MyObjectBuilder_CubeGrid grid)
	{
		bool result = false;
		foreach (MyObjectBuilder_CubeBlock cubeBlock in grid.CubeBlocks)
		{
			if (cubeBlock is MyObjectBuilder_MyProgrammableBlock { Program: not null } myObjectBuilder_MyProgrammableBlock)
			{
				myObjectBuilder_MyProgrammableBlock.Program = null;
				result = true;
			}
		}
		return result;
	}

	[Event(null, 1952)]
	[Reliable]
	[Client]
	private void ShowScriptRemoveMessage()
	{
		MyHud.Notifications.Add(new MyHudNotification(MySpaceTexts.Notification_BlueprintScriptRemoved, 5000, "Red"));
	}

	public void SendNewOffset(Vector3I positionOffset, Vector3I rotationOffset, float scale, bool showOnlyBuildable)
	{
		MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnOffsetChangedSuccess, positionOffset, rotationOffset, scale, showOnlyBuildable);
	}

	[Event(null, 1964)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void OnOffsetChangedSuccess(Vector3I positionOffset, Vector3I rotationOffset, float scale, bool showOnlyBuildable)
	{
		m_projectionScale = scale;
		SetNewOffset(positionOffset, rotationOffset, showOnlyBuildable);
		m_shouldUpdateProjection = true;
	}

	public void SendRemoveProjection()
	{
		MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnRemoveProjectionRequest);
	}

	[Event(null, 1977)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	[Broadcast]
	private void OnRemoveProjectionRequest()
	{
		RemoveProjection(keepProjection: false);
	}

	private void SendSpawnProjection()
	{
		MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnSpawnProjection);
	}

	private void SendConfirmSpawnProjection()
	{
		MyMultiplayer.RaiseEvent(this, (MyProjectorBase x) => x.OnConfirmSpawnProjection);
	}

	protected override void TiersChanged()
	{
		UpdateProjectionVisibility();
	}

	private void UpdateProjectionVisibility()
	{
		switch (CubeGrid.PlayerPresenceTier)
		{
		case MyUpdateTiersPlayerPresence.Normal:
			TierCanProject = true;
			break;
		case MyUpdateTiersPlayerPresence.Tier1:
		case MyUpdateTiersPlayerPresence.Tier2:
			TierCanProject = false;
			break;
		}
	}

	void Sandbox.ModAPI.IMyProjector.SetProjectedGrid(MyObjectBuilder_CubeGrid grid)
	{
		if (grid != null)
		{
			MyObjectBuilder_CubeGrid gridBuilder = null;
			m_originalGridBuilders = null;
			Parallel.Start(() =>
			{
				gridBuilder = (MyObjectBuilder_CubeGrid)grid.Clone();
				m_clipboard.ProcessCubeGrid(gridBuilder);
				MyEntities.RemapObjectBuilder(gridBuilder);
			}, () =>
			{
				if (gridBuilder != null && m_originalGridBuilders == null)
				{
					m_originalGridBuilders = new List<MyObjectBuilder_CubeGrid>(1);
					m_originalGridBuilders.Add(gridBuilder);
					SendNewBlueprint(m_originalGridBuilders);
				}
			});
		}
		else
		{
			SendRemoveProjection();
		}
	}

	BuildCheckResult Sandbox.ModAPI.IMyProjector.CanBuild(VRage.Game.ModAPI.IMySlimBlock projectedBlock, bool checkHavokIntersections)
	{
		return CanBuild((MySlimBlock)projectedBlock, checkHavokIntersections);
	}

	void Sandbox.ModAPI.IMyProjector.Build(VRage.Game.ModAPI.IMySlimBlock cubeBlock, long owner, long builder, bool requestInstant, long builtBy)
	{
		Build((MySlimBlock)cubeBlock, owner, builder, requestInstant, builtBy);
	}

	void Sandbox.ModAPI.Ingame.IMyProjector.UpdateOffsetAndRotation()
	{
		OnOffsetsChanged();
	}

	bool Sandbox.ModAPI.IMyProjector.LoadRandomBlueprint(string searchPattern)
	{
		bool result = false;
		string[] files = Directory.GetFiles(Path.Combine(MyFileSystem.ContentPath, "Data", "Blueprints"), searchPattern);
		if (files.Length != 0)
		{
			int num = MyRandom.Instance.Next() % files.Length;
			result = LoadBlueprint(files[num]);
		}
		return result;
	}

	bool Sandbox.ModAPI.IMyProjector.LoadBlueprint(string path)
	{
		return LoadBlueprint(path);
	}

	private bool LoadBlueprint(string path)
	{
		bool result = false;
		MyObjectBuilder_Definitions myObjectBuilder_Definitions = MyBlueprintUtils.LoadPrefab(path);
		if (myObjectBuilder_Definitions != null)
		{
			result = MyGuiBlueprintScreen_Reworked.CopyBlueprintPrefabToClipboard(myObjectBuilder_Definitions, m_clipboard);
		}
		OnBlueprintScreen_Closed(null);
		return result;
	}

	Sandbox.ModAPI.Ingame.IMyTextSurface Sandbox.ModAPI.Ingame.IMyTextSurfaceProvider.GetSurface(int index)
	{
		if (m_multiPanel == null)
		{
			return null;
		}
		return m_multiPanel.GetSurface(index);
	}
}
