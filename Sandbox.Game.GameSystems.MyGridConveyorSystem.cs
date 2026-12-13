using System;
using System.Collections.Generic;
using System.Diagnostics;
using ParallelTasks;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Definitions;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Utils;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems.Conveyors;
using Sandbox.Game.Localization;
using Sandbox.Game.World;
using VRage;
using VRage.Algorithms;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Groups;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game.GameSystems;

public class MyGridConveyorSystem : MyUpdateableGridSystem, IMyGridConveyorSystem
{
	private class PullRequestItemSet
	{
		private bool m_all;

		private MyObjectBuilderType? m_obType;

		private MyInventoryConstraint m_constraint;

		public void Clear()
		{
			m_all = false;
			m_obType = null;
			m_constraint = null;
		}

		public void Set(bool all)
		{
			Clear();
			m_all = all;
		}

		public void Set(MyObjectBuilderType? itemTypeId)
		{
			Clear();
			m_obType = itemTypeId;
		}

		public void Set(MyInventoryConstraint inventoryConstraint)
		{
			Clear();
			m_constraint = inventoryConstraint;
		}

		public bool Contains(MyDefinitionId itemId)
		{
			if (m_all)
			{
				return true;
			}
			if (m_obType.HasValue && m_obType.Value == itemId.TypeId)
			{
				return true;
			}
			if (m_constraint != null && m_constraint.Check(itemId))
			{
				return true;
			}
			return false;
		}
	}

	private class TransferData : WorkData
	{
		public IMyConveyorEndpointBlock m_start;

		public IMyConveyorEndpointBlock m_endPoint;

		public MyDefinitionId m_itemId;

		public bool m_isPush;

		public bool m_canTransfer;

		public TransferData(IMyConveyorEndpointBlock start, IMyConveyorEndpointBlock endPoint, MyDefinitionId itemId, bool isPush)
		{
			m_start = start;
			m_endPoint = endPoint;
			m_itemId = itemId;
			m_isPush = isPush;
		}

		public void ComputeTransfer()
		{
			IMyConveyorEndpointBlock lhs = m_start;
			IMyConveyorEndpointBlock rhs = m_endPoint;
			if (!m_isPush)
			{
				MyUtils.Swap(ref lhs, ref rhs);
			}
			m_canTransfer = ComputeCanTransfer(lhs, rhs, m_itemId);
		}

		public void StoreTransferState()
		{
			m_start.ConveyorEndpoint.CubeBlock.CubeGrid.GridSystems.ConveyorSystem.GetConveyorEndpointMapping(m_start).AddTransfer(m_endPoint, m_itemId, m_isPush, m_canTransfer);
		}
	}

	private class ConveyorEndpointMapping
	{
		public List<IMyConveyorEndpointBlock> pullElements;

		public List<IMyConveyorEndpointBlock> pushElements;

		private readonly Dictionary<(IMyConveyorEndpointBlock, MyDefinitionId, bool), bool> testedTransfers = new Dictionary<(IMyConveyorEndpointBlock, MyDefinitionId, bool), bool>();

		public void AddTransfer(IMyConveyorEndpointBlock block, MyDefinitionId itemId, bool isPush, bool canTransfer)
		{
			testedTransfers[(block, itemId, isPush)] = canTransfer;
		}

		public bool TryGetTransfer(IMyConveyorEndpointBlock block, MyDefinitionId itemId, bool isPush, out bool canTransfer)
		{
			return testedTransfers.TryGetValue((block, itemId, isPush), out canTransfer);
		}
	}

	private const uint MAX_ITEMS_TO_PUSH_IN_ONE_REQUEST = 10u;

	private static readonly float CONVEYOR_SYSTEM_CONSUMPTION = 1E-07f;

	private static readonly int MAX_COMPUTATION_TASKS_FOR_ALL_REQUESTS = 10;

	private readonly HashSet<MyCubeBlock> m_inventoryBlocks = new HashSet<MyCubeBlock>();

	private readonly HashSet<IMyConveyorEndpointBlock> m_conveyorEndpointBlocks = new HashSet<IMyConveyorEndpointBlock>();

	private readonly HashSet<MyConveyorLine> m_lines = new HashSet<MyConveyorLine>();

	private int m_previousLinesCount;

	private readonly HashSet<MyShipConnector> m_connectors = new HashSet<MyShipConnector>();

	private bool m_needsRecomputation = true;

	private HashSet<MyCubeGrid> m_tmpConnectedGrids = new HashSet<MyCubeGrid>();

	[ThreadStatic]
	private static List<MyPhysicalInventoryItem> m_tmpInventoryItems;

	[ThreadStatic]
	private static PullRequestItemSet m_tmpRequestedItemSetPerThread;

	[ThreadStatic]
	private static MyPathFindingSystem<IMyConveyorEndpoint> m_pathfinding;

	private static Dictionary<(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock), Task> m_currentTransferComputationTasks = new Dictionary<(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock), Task>();

	private Dictionary<ConveyorLinePosition, MyConveyorLine> m_lineEndpoints;

	private Dictionary<Vector3I, MyConveyorLine> m_linePoints;

	private HashSet<MyConveyorLine> m_deserializedLines;

	public bool IsClosing;

	public string HudMessageCustom = string.Empty;

	[ThreadStatic]
	private static long m_playerIdForAccessiblePredicate;

	[ThreadStatic]
	private static MyDefinitionId m_inventoryItemDefinitionId;

	private static Predicate<IMyConveyorEndpoint> IsAccessAllowedPredicate = IsAccessAllowed;

	private static Predicate<IMyPathEdge<IMyConveyorEndpoint>> IsConveyorLargePredicate = IsConveyorLarge;

	private static Predicate<IMyPathEdge<IMyConveyorEndpoint>> IsConveyorSmallPredicate = IsConveyorSmall;

	[ThreadStatic]
	private static List<IMyConveyorEndpoint> m_reachableBuffer;

	private Dictionary<IMyConveyorEndpointBlock, ConveyorEndpointMapping> m_conveyorConnections = new Dictionary<IMyConveyorEndpointBlock, ConveyorEndpointMapping>();

	private bool m_isRecomputingGraph;

	private bool m_isRecomputationInterrupted;

	private bool m_isRecomputationIsAborted;

	private const double MAX_RECOMPUTE_DURATION_MILLISECONDS = 10.0;

	private bool m_firstPassComplete;

	private Dictionary<IMyConveyorEndpointBlock, ConveyorEndpointMapping> m_conveyorConnectionsForThread = new Dictionary<IMyConveyorEndpointBlock, ConveyorEndpointMapping>();

	private IEnumerator<IMyConveyorEndpointBlock> m_endpointIterator;

	private FastResourceLock m_iteratorLock = new FastResourceLock();

	public bool NeedsUpdateLines;

	private static PullRequestItemSet m_tmpRequestedItemSet => m_tmpRequestedItemSetPerThread ?? (m_tmpRequestedItemSetPerThread = new PullRequestItemSet());

	private static MyPathFindingSystem<IMyConveyorEndpoint> Pathfinding
	{
		get
		{
			if (m_pathfinding == null)
			{
				m_pathfinding = new MyPathFindingSystem<IMyConveyorEndpoint>();
			}
			return m_pathfinding;
		}
	}

	public MyResourceSinkComponent ResourceSink { get; private set; }

	public bool IsInteractionPossible
	{
		get
		{
			bool flag = false;
			foreach (MyShipConnector connector in m_connectors)
			{
				flag |= connector.InConstraint;
			}
			return flag;
		}
	}

	public bool Connected
	{
		get
		{
			bool flag = false;
			foreach (MyShipConnector connector in m_connectors)
			{
				flag |= connector.Connected;
			}
			return flag;
		}
	}

	public bool IsParked
	{
		get
		{
			bool flag = false;
			foreach (MyShipConnector connector in m_connectors)
			{
				flag |= connector.Connected && connector.IsParkingEnabled;
			}
			return flag;
		}
	}

	public bool IsWaitingForConnectorConnection
	{
		get
		{
			foreach (MyShipConnector connector in m_connectors)
			{
				if (!connector.Connected && !connector.ConnectionStateUpdated)
				{
					return true;
				}
			}
			return false;
		}
	}

	public HashSetReader<IMyConveyorEndpointBlock> ConveyorEndpointBlocks => new HashSetReader<IMyConveyorEndpointBlock>(m_conveyorEndpointBlocks);

	public bool NeedsUpdate10 => m_lines.Count != 0;

	public bool NeedsUpdate100
	{
		get
		{
			if (m_needsRecomputation)
			{
				if (m_lines.Count == 0)
				{
					return m_previousLinesCount != 0;
				}
				return true;
			}
			return false;
		}
	}

	public HashSetReader<MyCubeBlock> InventoryBlocks => new HashSetReader<MyCubeBlock>(m_inventoryBlocks);

	public override MyCubeGrid.UpdateQueue Queue => MyCubeGrid.UpdateQueue.OnceAfterSimulation;

	public event Action<MyCubeBlock> BlockAdded;

	public event Action<MyCubeBlock> BlockRemoved;

	public event Action<IMyConveyorEndpointBlock> OnBeforeRemoveEndpointBlock;

	public event Action<IMyConveyorSegmentBlock> OnBeforeRemoveSegmentBlock;

	public static event Action<IMyConveyorEndpointBlock, bool> PushAnyResult;

	public bool HasAnyWorkingConveyorLine()
	{
		foreach (MyConveyorLine line in m_lines)
		{
			if (line.IsWorking)
			{
				return true;
			}
		}
		return false;
	}

	public MyGridConveyorSystem(MyCubeGrid grid)
		: base(grid)
	{
		m_lineEndpoints = null;
		m_linePoints = null;
		m_deserializedLines = null;
		ResourceSink = new MyResourceSinkComponent();
		ResourceSink.Init(MyStringHash.GetOrCompute("Conveyors"), CONVEYOR_SYSTEM_CONSUMPTION, () => CONVEYOR_SYSTEM_CONSUMPTION, null);
		ResourceSink.Grid = Grid;
		ResourceSink.IsPoweredChanged += Receiver_IsPoweredChanged;
		ResourceSink.Update();
	}

	public void BeforeBlockDeserialization(List<MyObjectBuilder_ConveyorLine> lines)
	{
		if (lines == null)
		{
			return;
		}
		m_lineEndpoints = new Dictionary<ConveyorLinePosition, MyConveyorLine>(lines.Count * 2);
		m_linePoints = new Dictionary<Vector3I, MyConveyorLine>(lines.Count * 4);
		m_deserializedLines = new HashSet<MyConveyorLine>();
		foreach (MyObjectBuilder_ConveyorLine line in lines)
		{
			MyConveyorLine myConveyorLine = new MyConveyorLine();
			myConveyorLine.Init(line, Grid);
			if (!myConveyorLine.CheckSectionConsistency())
			{
				continue;
			}
			ConveyorLinePosition key = new ConveyorLinePosition(line.StartPosition, line.StartDirection);
			ConveyorLinePosition key2 = new ConveyorLinePosition(line.EndPosition, line.EndDirection);
			try
			{
				m_lineEndpoints.Add(key, myConveyorLine);
				m_lineEndpoints.Add(key2, myConveyorLine);
				foreach (Vector3I item in myConveyorLine)
				{
					m_linePoints.Add(item, myConveyorLine);
				}
				m_deserializedLines.Add(myConveyorLine);
				m_lines.Add(myConveyorLine);
			}
			catch (ArgumentException)
			{
				m_lineEndpoints = null;
				m_deserializedLines = null;
				m_linePoints = null;
				m_lines.Clear();
				break;
			}
		}
	}

	public MyConveyorLine GetDeserializingLine(ConveyorLinePosition position)
	{
		if (m_lineEndpoints == null)
		{
			return null;
		}
		m_lineEndpoints.TryGetValue(position, out var value);
		return value;
	}

	public MyConveyorLine GetDeserializingLine(Vector3I position)
	{
		if (m_linePoints == null)
		{
			return null;
		}
		m_linePoints.TryGetValue(position, out var value);
		return value;
	}

	public void AfterBlockDeserialization()
	{
		m_lineEndpoints = null;
		m_linePoints = null;
		m_deserializedLines = null;
		foreach (MyConveyorLine line in m_lines)
		{
			line.UpdateIsFunctional();
		}
	}

	public void SerializeLines(List<MyObjectBuilder_ConveyorLine> resultList)
	{
		foreach (MyConveyorLine line in m_lines)
		{
			if (!line.IsEmpty || !line.IsDisconnected || line.Length != 1)
			{
				resultList.Add(line.GetObjectBuilder());
			}
		}
	}

	public void AfterGridClose()
	{
		m_lines.Clear();
		m_conveyorConnections.Clear();
	}

	public void Add(MyCubeBlock block)
	{
		m_inventoryBlocks.Add(block);
		BlockAdded?.Invoke(block);
	}

	public void Remove(MyCubeBlock block)
	{
		m_inventoryBlocks.Remove(block);
		BlockRemoved?.Invoke(block);
	}

	internal void GetGridInventories(MyEntity interactedAsEntity, List<MyEntity> outputInventories, long identityId)
	{
		GetGridInventories(interactedAsEntity, outputInventories, identityId, null);
	}

	internal void GetGridInventories(MyEntity interactedAsEntity, List<MyEntity> outputInventories, long identityId, List<long> inventoryIds = null)
	{
		foreach (MyCubeBlock inventoryBlock in m_inventoryBlocks)
		{
			if ((!(inventoryBlock is MyTerminalBlock) || (inventoryBlock as MyTerminalBlock).HasPlayerAccess(identityId)) && (interactedAsEntity == inventoryBlock || !(inventoryBlock is MyTerminalBlock) || (inventoryBlock as MyTerminalBlock).ShowInInventory))
			{
				outputInventories?.Add(inventoryBlock);
				inventoryIds?.Add(inventoryBlock.EntityId);
			}
		}
	}

	public void AddConveyorBlock(IMyConveyorEndpointBlock endpointBlock)
	{
		using (m_iteratorLock.AcquireExclusiveUsing())
		{
			m_endpointIterator = null;
			m_conveyorEndpointBlocks.Add(endpointBlock);
			if (endpointBlock is MyShipConnector)
			{
				m_connectors.Add(endpointBlock as MyShipConnector);
			}
			IMyConveyorEndpoint conveyorEndpoint = endpointBlock.ConveyorEndpoint;
			for (int i = 0; i < conveyorEndpoint.GetLineCount(); i++)
			{
				ConveyorLinePosition position = conveyorEndpoint.GetPosition(i);
				MyConveyorLine conveyorLine = conveyorEndpoint.GetConveyorLine(i);
				if (m_deserializedLines != null && m_deserializedLines.Contains(conveyorLine))
				{
					continue;
				}
				MySlimBlock cubeBlock = Grid.GetCubeBlock(position.NeighbourGridPosition);
				if (cubeBlock == null)
				{
					m_lines.Add(conveyorLine);
					continue;
				}
				IMyConveyorEndpointBlock endpoint = GetEndpoint(cubeBlock.FatBlock);
				if (cubeBlock.FatBlock is IMyConveyorSegmentBlock segmentBlock)
				{
					if (!TryMergeEndpointSegment(endpointBlock, segmentBlock, position))
					{
						m_lines.Add(conveyorLine);
					}
				}
				else if (endpoint != null)
				{
					if (!TryMergeEndpointEndpoint(endpointBlock, endpoint, position, position.GetConnectingPosition()))
					{
						m_lines.Add(conveyorLine);
					}
				}
				else
				{
					m_lines.Add(conveyorLine);
				}
			}
		}
	}

	public void DebugDraw(MyCubeGrid grid)
	{
		foreach (MyConveyorLine line in m_lines)
		{
			line.DebugDraw(grid);
		}
		MyRenderProxy.DebugDrawText2D(new Vector2(1f, 1f), "Conveyor lines: " + m_lines.Count, Color.Red, 1f);
	}

	public void DebugDrawLinePackets()
	{
		foreach (MyConveyorLine line in m_lines)
		{
			line.DebugDrawPackets();
		}
	}

	public void UpdateBeforeSimulation10()
	{
		MySimpleProfiler.Begin("Conveyor", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateBeforeSimulation10");
		ResourceSink.Update();
		MySimpleProfiler.End("UpdateBeforeSimulation10");
	}

	public void FlagForRecomputation()
	{
		MyGroups<MyCubeGrid, MyGridPhysicalHierarchyData>.Group obj = MyGridPhysicalHierarchy.Static.GetGroup(Grid);
		if (obj == null)
		{
			return;
		}
		foreach (MyGroups<MyCubeGrid, MyGridPhysicalHierarchyData>.Node node in obj.Nodes)
		{
			node.NodeData.GridSystems.ConveyorSystem.m_needsRecomputation = true;
		}
	}

	protected override void Update()
	{
		UpdateLinesLazy();
	}

	public void UpdateAfterSimulation100()
	{
		MySimpleProfiler.Begin("Conveyor", MySimpleProfiler.ProfilingBlockType.BLOCK, "UpdateAfterSimulation100");
		RecomputeConveyorEndpoints();
		m_needsRecomputation = false;
		m_previousLinesCount = m_lines.Count;
		MySimpleProfiler.End("UpdateAfterSimulation100");
	}

	private void Receiver_IsPoweredChanged()
	{
		UpdateLines();
	}

	public void UpdateLines()
	{
		Schedule();
		NeedsUpdateLines = true;
	}

	public void UpdateLinesLazy()
	{
		if (NeedsUpdateLines)
		{
			NeedsUpdateLines = false;
			FlagForRecomputation();
		}
	}

	public void RemoveConveyorBlock(IMyConveyorEndpointBlock block)
	{
		using (m_iteratorLock.AcquireExclusiveUsing())
		{
			m_endpointIterator = null;
			m_conveyorEndpointBlocks.Remove(block);
			if (block is MyShipConnector)
			{
				m_connectors.Remove(block as MyShipConnector);
			}
			(block.ConveyorEndpoint as MyMultilineConveyorEndpoint)?.Unregister();
			if (IsClosing)
			{
				return;
			}
			if (OnBeforeRemoveEndpointBlock != null)
			{
				OnBeforeRemoveEndpointBlock(block);
			}
			for (int i = 0; i < block.ConveyorEndpoint.GetLineCount(); i++)
			{
				MyConveyorLine conveyorLine = block.ConveyorEndpoint.GetConveyorLine(i);
				conveyorLine.DisconnectEndpoint(block.ConveyorEndpoint);
				if (conveyorLine.IsDegenerate)
				{
					m_lines.Remove(conveyorLine);
				}
			}
		}
	}

	public void AddSegmentBlock(IMyConveyorSegmentBlock segmentBlock)
	{
		AddSegmentBlockInternal(segmentBlock, segmentBlock.ConveyorSegment.ConnectingPosition1);
		AddSegmentBlockInternal(segmentBlock, segmentBlock.ConveyorSegment.ConnectingPosition2);
		if (!m_lines.Contains(segmentBlock.ConveyorSegment.ConveyorLine) && segmentBlock.ConveyorSegment.ConveyorLine != null)
		{
			m_lines.Add(segmentBlock.ConveyorSegment.ConveyorLine);
		}
	}

	public void RemoveSegmentBlock(IMyConveyorSegmentBlock segmentBlock)
	{
		if (!IsClosing)
		{
			if (OnBeforeRemoveSegmentBlock != null)
			{
				OnBeforeRemoveSegmentBlock(segmentBlock);
			}
			MyConveyorLine conveyorLine = segmentBlock.ConveyorSegment.ConveyorLine;
			MyConveyorLine myConveyorLine = segmentBlock.ConveyorSegment.ConveyorLine.RemovePortion(segmentBlock.ConveyorSegment.ConnectingPosition1.NeighbourGridPosition, segmentBlock.ConveyorSegment.ConnectingPosition2.NeighbourGridPosition);
			if (conveyorLine.IsDegenerate)
			{
				m_lines.Remove(conveyorLine);
			}
			if (myConveyorLine != null)
			{
				UpdateLineReferences(myConveyorLine, myConveyorLine);
				m_lines.Add(myConveyorLine);
			}
		}
	}

	private void AddSegmentBlockInternal(IMyConveyorSegmentBlock segmentBlock, ConveyorLinePosition connectingPosition)
	{
		MySlimBlock cubeBlock = Grid.GetCubeBlock(connectingPosition.LocalGridPosition);
		if (cubeBlock == null || (m_deserializedLines != null && m_deserializedLines.Contains(segmentBlock.ConveyorSegment.ConveyorLine)))
		{
			return;
		}
		IMyConveyorEndpointBlock endpoint = GetEndpoint(cubeBlock.FatBlock);
		if (cubeBlock.FatBlock is IMyConveyorSegmentBlock myConveyorSegmentBlock)
		{
			MyConveyorLine conveyorLine = segmentBlock.ConveyorSegment.ConveyorLine;
			if (m_lines.Contains(conveyorLine))
			{
				m_lines.Remove(conveyorLine);
			}
			if (myConveyorSegmentBlock.ConveyorSegment.CanConnectTo(connectingPosition, segmentBlock.ConveyorSegment.ConveyorLine.Type))
			{
				MergeSegmentSegment(segmentBlock, myConveyorSegmentBlock);
			}
		}
		if (endpoint != null)
		{
			MyConveyorLine conveyorLine2 = endpoint.ConveyorEndpoint.GetConveyorLine(connectingPosition);
			if (TryMergeEndpointSegment(endpoint, segmentBlock, connectingPosition))
			{
				m_lines.Remove(conveyorLine2);
			}
		}
	}

	private bool TryMergeEndpointSegment(IMyConveyorEndpointBlock endpoint, IMyConveyorSegmentBlock segmentBlock, ConveyorLinePosition endpointPosition)
	{
		MyConveyorLine conveyorLine = endpoint.ConveyorEndpoint.GetConveyorLine(endpointPosition);
		if (conveyorLine == null)
		{
			return false;
		}
		if (!segmentBlock.ConveyorSegment.CanConnectTo(endpointPosition.GetConnectingPosition(), conveyorLine.Type))
		{
			return false;
		}
		MyConveyorLine conveyorLine2 = segmentBlock.ConveyorSegment.ConveyorLine;
		conveyorLine2.Merge(conveyorLine, segmentBlock);
		endpoint.ConveyorEndpoint.SetConveyorLine(endpointPosition, conveyorLine2);
		conveyorLine.RecalculateConductivity();
		conveyorLine2.RecalculateConductivity();
		return true;
	}

	private bool TryMergeEndpointEndpoint(IMyConveyorEndpointBlock endpointBlock1, IMyConveyorEndpointBlock endpointBlock2, ConveyorLinePosition pos1, ConveyorLinePosition pos2)
	{
		MyConveyorLine conveyorLine = endpointBlock1.ConveyorEndpoint.GetConveyorLine(pos1);
		if (conveyorLine == null)
		{
			return false;
		}
		MyConveyorLine conveyorLine2 = endpointBlock2.ConveyorEndpoint.GetConveyorLine(pos2);
		if (conveyorLine2 == null)
		{
			return false;
		}
		if (conveyorLine.Type != conveyorLine2.Type)
		{
			return false;
		}
		if (conveyorLine.GetEndpoint(1) == null)
		{
			conveyorLine.Reverse();
		}
		if (conveyorLine2.GetEndpoint(0) == null)
		{
			conveyorLine2.Reverse();
		}
		conveyorLine2.Merge(conveyorLine);
		endpointBlock1.ConveyorEndpoint.SetConveyorLine(pos1, conveyorLine2);
		conveyorLine.RecalculateConductivity();
		conveyorLine2.RecalculateConductivity();
		return true;
	}

	private void MergeSegmentSegment(IMyConveyorSegmentBlock newSegmentBlock, IMyConveyorSegmentBlock oldSegmentBlock)
	{
		MyConveyorLine conveyorLine = newSegmentBlock.ConveyorSegment.ConveyorLine;
		MyConveyorLine conveyorLine2 = oldSegmentBlock.ConveyorSegment.ConveyorLine;
		if (conveyorLine != conveyorLine2)
		{
			conveyorLine2.Merge(conveyorLine, newSegmentBlock);
		}
		UpdateLineReferences(conveyorLine, conveyorLine2);
		newSegmentBlock.ConveyorSegment.SetConveyorLine(conveyorLine2);
		conveyorLine2.OnLineDirty.InvokeIfNotNull(conveyorLine2);
	}

	private void UpdateLineReferences(MyConveyorLine oldLine, MyConveyorLine newLine)
	{
		for (int i = 0; i < 2; i++)
		{
			if (oldLine.GetEndpoint(i) != null)
			{
				oldLine.GetEndpoint(i).SetConveyorLine(oldLine.GetEndpointPosition(i), newLine);
			}
		}
		foreach (Vector3I item in oldLine)
		{
			MySlimBlock cubeBlock = Grid.GetCubeBlock(item);
			if (cubeBlock != null && cubeBlock.FatBlock is IMyConveyorSegmentBlock myConveyorSegmentBlock)
			{
				myConveyorSegmentBlock.ConveyorSegment.SetConveyorLine(newLine);
			}
		}
		oldLine.RecalculateConductivity();
		newLine.RecalculateConductivity();
	}

	public void ToggleConnectors(bool? targetState = null, bool forceToggle = true)
	{
		bool flag = false;
		if (!targetState.HasValue)
		{
			foreach (MyShipConnector connector in m_connectors)
			{
				flag |= connector.Connected && connector.IsParkingEnabled;
			}
		}
		else
		{
			flag = !targetState.Value;
		}
		foreach (MyShipConnector connector2 in m_connectors)
		{
			if (connector2.GetPlayerRelationToOwner() == MyRelationsBetweenPlayerAndBlock.Enemies)
			{
				continue;
			}
			if (flag && connector2.Connected && (forceToggle || connector2.IsParkingEnabled))
			{
				connector2.TryDisconnect();
			}
			if (flag)
			{
				continue;
			}
			if (connector2.IsProtectedFromLockingByTrading() || (connector2.InConstraint && connector2.Other.IsProtectedFromLockingByTrading()))
			{
				HudMessageCustom = string.Format(MyTexts.GetString(MySpaceTexts.Connector_TemporaryBlock), connector2.GetProtectionFromLockingTime());
				continue;
			}
			if (forceToggle || connector2.IsParkingEnabled)
			{
				connector2.TryConnect();
			}
			if (connector2.InConstraint && ((float)connector2.AutoUnlockTime > 0f || (float)connector2.Other.AutoUnlockTime > 0f))
			{
				float num = 0f;
				if ((float)connector2.AutoUnlockTime > 0f)
				{
					num = ((!((float)connector2.Other.AutoUnlockTime > 0f)) ? ((float)connector2.AutoUnlockTime) : Math.Min(connector2.AutoUnlockTime, connector2.Other.AutoUnlockTime));
				}
				else
				{
					num = connector2.Other.AutoUnlockTime;
				}
				int num2 = (int)(num / 60f);
				int num3 = (int)(num - (float)(num2 * 60));
				HudMessageCustom = string.Format(MyTexts.GetString(MySpaceTexts.Connector_AutoUnlockWarning), num2, num3);
			}
		}
	}

	private static void SetTraversalPlayerId(long playerId)
	{
		m_playerIdForAccessiblePredicate = playerId;
	}

	private static void SetTraversalInventoryItemDefinitionId(MyDefinitionId item = default(MyDefinitionId))
	{
		m_inventoryItemDefinitionId = item;
	}

	private static bool IsAccessAllowed(IMyConveyorEndpoint endpoint)
	{
		MyRelationsBetweenPlayerAndBlock userRelationToOwner = endpoint.CubeBlock.GetUserRelationToOwner(m_playerIdForAccessiblePredicate);
		bool flag = false;
		MyPlayer myPlayer;
		if ((myPlayer = MySession.Static.Players.TryGetPlayer(m_playerIdForAccessiblePredicate)) != null && MySession.Static.RemoteAdminSettings.TryGetValue(myPlayer.Client.SteamUserId, out var value) && value.HasFlag(AdminSettingsEnum.UseTerminals))
		{
			flag = true;
		}
		if (userRelationToOwner == MyRelationsBetweenPlayerAndBlock.Enemies && !flag)
		{
			return false;
		}
		if (endpoint.CubeBlock is MyConveyorSorter myConveyorSorter && m_inventoryItemDefinitionId != default(MyDefinitionId))
		{
			return myConveyorSorter.IsAllowed(m_inventoryItemDefinitionId);
		}
		if (endpoint.CubeBlock is MyShipConnector myShipConnector && (bool)myShipConnector.TradingEnabled)
		{
			return false;
		}
		return true;
	}

	private static bool IsConveyorLarge(IMyPathEdge<IMyConveyorEndpoint> conveyorLine)
	{
		if (conveyorLine is MyConveyorLine)
		{
			return (conveyorLine as MyConveyorLine).Type == MyObjectBuilder_ConveyorLine.LineType.LARGE_LINE;
		}
		return true;
	}

	private static bool IsConveyorSmall(IMyPathEdge<IMyConveyorEndpoint> conveyorLine)
	{
		if (conveyorLine is MyConveyorLine)
		{
			return (conveyorLine as MyConveyorLine).Type == MyObjectBuilder_ConveyorLine.LineType.SMALL_LINE;
		}
		return true;
	}

	private static bool NeedsLargeTube(MyDefinitionId itemDefinitionId)
	{
		MyPhysicalItemDefinition physicalItemDefinition = MyDefinitionManager.Static.GetPhysicalItemDefinition(itemDefinitionId);
		if (physicalItemDefinition == null)
		{
			return true;
		}
		if (itemDefinitionId.TypeId == typeof(MyObjectBuilder_PhysicalGunObject))
		{
			return false;
		}
		return physicalItemDefinition.Size.AbsMax() > 0.25f;
	}

	public static void AppendReachableEndpoints(IMyConveyorEndpointBlock source, long playerId, List<IMyConveyorEndpoint> reachable, MyDefinitionId itemId, Predicate<IMyConveyorEndpoint> endpointFilter = null)
	{
		lock (Pathfinding)
		{
			SetTraversalPlayerId(playerId);
			SetTraversalInventoryItemDefinitionId(itemId);
			Pathfinding.FindReachable(source.ConveyorEndpoint, reachable, endpointFilter, IsAccessAllowedPredicate, NeedsLargeTube(itemId) ? IsConveyorLargePredicate : null);
		}
	}

	public static bool Reachable(IMyConveyorEndpointBlock source, IMyConveyorEndpointBlock endPoint, long playerId, MyDefinitionId itemId, Predicate<IMyConveyorEndpoint> endpointFilter = null)
	{
		lock (Pathfinding)
		{
			SetTraversalPlayerId(playerId);
			SetTraversalInventoryItemDefinitionId(itemId);
			return Pathfinding.Reachable(source.ConveyorEndpoint, endPoint.ConveyorEndpoint, endpointFilter, IsAccessAllowedPredicate, NeedsLargeTube(itemId) ? IsConveyorLargePredicate : null);
		}
	}

	public static bool PullAllRequestForSorter(IMyConveyorEndpointBlock start, MyInventory destinationInventory, MyInventoryConstraint requestedTypeIds, int maxItemsToPull)
	{
		MyCubeBlock myCubeBlock = start?.ConveyorEndpoint.CubeBlock;
		if (myCubeBlock == null)
		{
			return false;
		}
		if (IsComputationTasksCountOverLimit())
		{
			return false;
		}
		m_tmpRequestedItemSet.Set(requestedTypeIds);
		MyGridConveyorSystem conveyorSystem = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem;
		ConveyorEndpointMapping conveyorEndpointMapping = conveyorSystem.GetConveyorEndpointMapping(start);
		bool flag = false;
		bool flag2 = false;
		if (conveyorEndpointMapping.pullElements != null)
		{
			for (int i = 0; i < conveyorEndpointMapping.pullElements.Count; i++)
			{
				if (destinationInventory.VolumeFillFactor >= 0.99f)
				{
					break;
				}
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pullElements[i];
				MyCubeBlock myCubeBlock2 = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock2 == null || start == myConveyorEndpointBlock || HasComputationTask(start, myConveyorEndpointBlock))
				{
					continue;
				}
				int inventoryCount = myCubeBlock2.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock2.GetInventory(j);
					if ((inventory.GetFlags() & MyInventoryFlags.CanSend) == 0 || inventory == destinationInventory)
					{
						continue;
					}
					using (MyUtils.ReuseCollection(ref m_tmpInventoryItems))
					{
						foreach (MyPhysicalInventoryItem item in inventory.GetItems())
						{
							MyDefinitionId id = item.Content.GetId();
							if (requestedTypeIds != null && !m_tmpRequestedItemSet.Contains(id))
							{
								continue;
							}
							if (!CanTransfer(start, myConveyorEndpointBlock, id, isPush: false))
							{
								if (HasComputationTask(start, myConveyorEndpointBlock))
								{
									flag = true;
									break;
								}
								continue;
							}
							flag2 = true;
							m_tmpInventoryItems.Add(item);
							if (m_tmpInventoryItems.Count == maxItemsToPull)
							{
								break;
							}
						}
						foreach (MyPhysicalInventoryItem tmpInventoryItem in m_tmpInventoryItems)
						{
							if (destinationInventory.VolumeFillFactor >= 1f)
							{
								return flag;
							}
							MyFixedPoint myFixedPoint = tmpInventoryItem.Amount;
							if (!MySession.Static.CreativeMode)
							{
								MyFixedPoint a = destinationInventory.ComputeAmountThatFits(tmpInventoryItem.Content.GetId());
								if (tmpInventoryItem.Content.TypeId != typeof(MyObjectBuilder_Ore) && tmpInventoryItem.Content.TypeId != typeof(MyObjectBuilder_Ingot))
								{
									a = MyFixedPoint.Floor(a);
								}
								myFixedPoint = MyFixedPoint.Min(a, myFixedPoint);
							}
							if (!(myFixedPoint == 0))
							{
								MyInventory.Transfer(inventory, destinationInventory, tmpInventoryItem.Content.GetId(), MyItemFlags.None, myFixedPoint);
								if (destinationInventory.VolumeFillFactor >= 0.99f)
								{
									break;
								}
							}
						}
					}
					if (IsComputationTasksCountOverLimit() || destinationInventory.VolumeFillFactor >= 0.99f)
					{
						break;
					}
				}
			}
		}
		else if (!conveyorSystem.m_isRecomputingGraph)
		{
			conveyorSystem.RecomputeConveyorEndpoints();
		}
		if (flag)
		{
			return !flag2;
		}
		return false;
	}

	public static bool PullAllItemsForConnector(IMyConveyorEndpointBlock start, MyInventory destinationInventory, long playerId, float maxVolumeFillFactor)
	{
		MyCubeBlock myCubeBlock = start?.ConveyorEndpoint.CubeBlock;
		if (myCubeBlock == null)
		{
			return false;
		}
		if (IsComputationTasksCountOverLimit())
		{
			return false;
		}
		bool result = false;
		MyGridConveyorSystem conveyorSystem = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem;
		ConveyorEndpointMapping conveyorEndpointMapping = conveyorSystem.GetConveyorEndpointMapping(start);
		if (conveyorEndpointMapping.pullElements != null)
		{
			for (int i = 0; i < conveyorEndpointMapping.pullElements.Count; i++)
			{
				if (destinationInventory.VolumeFillFactor >= maxVolumeFillFactor)
				{
					break;
				}
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pullElements[i];
				MyCubeBlock myCubeBlock2 = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock2 == null || start == myConveyorEndpointBlock || (myCubeBlock2 is MyShipConnector myShipConnector && (bool)myShipConnector.CollectAll) || HasComputationTask(start, myConveyorEndpointBlock))
				{
					continue;
				}
				int inventoryCount = myCubeBlock2.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock2.GetInventory(j);
					if ((inventory.GetFlags() & MyInventoryFlags.CanSend) == 0 || inventory == destinationInventory)
					{
						continue;
					}
					List<MyPhysicalInventoryItem> items = inventory.GetItems();
					for (int k = 0; k < items.Count; k++)
					{
						MyDefinitionId definitionId = items[k].GetDefinitionId();
						MyFixedPoint myFixedPoint = destinationInventory.ComputeAmountThatFits(definitionId);
						if (myFixedPoint <= 0)
						{
							continue;
						}
						if (!CanTransfer(start, myConveyorEndpointBlock, definitionId, isPush: false))
						{
							if (HasComputationTask(start, myConveyorEndpointBlock))
							{
								break;
							}
							continue;
						}
						MyFixedPoint value = MyFixedPoint.Min(inventory.GetItemAmount(definitionId), myFixedPoint);
						MyInventory.Transfer(inventory, destinationInventory, definitionId, MyItemFlags.None, value);
						result = true;
						if (destinationInventory.VolumeFillFactor >= maxVolumeFillFactor)
						{
							break;
						}
					}
					if (IsComputationTasksCountOverLimit() || destinationInventory.VolumeFillFactor >= maxVolumeFillFactor)
					{
						break;
					}
				}
			}
		}
		else if (!conveyorSystem.m_isRecomputingGraph)
		{
			conveyorSystem.RecomputeConveyorEndpoints();
		}
		return result;
	}

	public static void PrepareTraversal(IMyConveyorEndpoint startingVertex, Predicate<IMyConveyorEndpoint> vertexFilter = null, Predicate<IMyConveyorEndpoint> vertexTraversable = null, Predicate<IMyPathEdge<IMyConveyorEndpoint>> edgeTraversable = null)
	{
		lock (Pathfinding)
		{
			Pathfinding.PrepareTraversal(startingVertex, vertexFilter, vertexTraversable, edgeTraversable);
		}
	}

	public static bool ComputeCanTransfer(IMyConveyorEndpointBlock start, IMyConveyorEndpointBlock end, MyDefinitionId? itemId)
	{
		using (MyUtils.ReuseCollection(ref m_reachableBuffer))
		{
			lock (Pathfinding)
			{
				SetTraversalPlayerId(start.ConveyorEndpoint.CubeBlock.OwnerId);
				if (itemId.HasValue)
				{
					SetTraversalInventoryItemDefinitionId(itemId.Value);
				}
				else
				{
					SetTraversalInventoryItemDefinitionId();
				}
				Predicate<IMyPathEdge<IMyConveyorEndpoint>> edgeTraversable = null;
				if (itemId.HasValue && NeedsLargeTube(itemId.Value))
				{
					edgeTraversable = IsConveyorLargePredicate;
				}
				Pathfinding.FindReachable(start.ConveyorEndpoint, m_reachableBuffer, (IMyConveyorEndpoint b) => b != null && b.CubeBlock == end.ConveyorEndpoint.CubeBlock, IsAccessAllowedPredicate, edgeTraversable);
			}
			return m_reachableBuffer.Count != 0;
		}
	}

	private static bool CanTransfer(IMyConveyorEndpointBlock start, IMyConveyorEndpointBlock endPoint, MyDefinitionId itemId, bool isPush, bool calcImmediately = false)
	{
		MyCubeBlock myCubeBlock = start?.ConveyorEndpoint.CubeBlock;
		if (myCubeBlock == null)
		{
			return false;
		}
		ConveyorEndpointMapping conveyorEndpointMapping = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.GetConveyorEndpointMapping(start);
		if (calcImmediately)
		{
			if (conveyorEndpointMapping.TryGetTransfer(endPoint, itemId, isPush, out var canTransfer))
			{
				return canTransfer;
			}
			TransferData transferData = new TransferData(start, endPoint, itemId, isPush);
			transferData.ComputeTransfer();
			transferData.StoreTransferState();
			return transferData.m_canTransfer;
		}
		if (conveyorEndpointMapping.TryGetTransfer(endPoint, itemId, isPush, out var canTransfer2))
		{
			return canTransfer2;
		}
		lock (m_currentTransferComputationTasks)
		{
			(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, endPoint);
			if (!m_currentTransferComputationTasks.ContainsKey(key))
			{
				TransferData workData = new TransferData(start, endPoint, itemId, isPush);
				Task value = Parallel.Start(ComputeTransferData, OnTransferDataComputed, workData);
				m_currentTransferComputationTasks.Add(key, value);
			}
		}
		return false;
	}

	private static bool HasComputationTask(IMyConveyorEndpointBlock start, IMyConveyorEndpointBlock endPoint)
	{
		lock (m_currentTransferComputationTasks)
		{
			(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, endPoint);
			return m_currentTransferComputationTasks.ContainsKey(key);
		}
	}

	private static bool IsComputationTasksCountOverLimit()
	{
		lock (m_currentTransferComputationTasks)
		{
			return m_currentTransferComputationTasks.Count > MAX_COMPUTATION_TASKS_FOR_ALL_REQUESTS;
		}
	}

	private static void ComputeTransferData(WorkData workData)
	{
		if (workData != null)
		{
			if (!(workData is TransferData transferData))
			{
				workData.FlagAsFailed();
			}
			else
			{
				transferData.ComputeTransfer();
			}
		}
	}

	private static void OnTransferDataComputed(WorkData workData)
	{
		if (workData == null && MyFakes.FORCE_NO_WORKER)
		{
			MyLog.Default.WriteLine("OnTransferDataComputed: workData is null on MyGridConveyorSystem to Check");
			return;
		}
		TransferData transferData = workData as TransferData;
		if (transferData == null && workData != null)
		{
			workData.FlagAsFailed();
			return;
		}
		transferData.StoreTransferState();
		lock (m_currentTransferComputationTasks)
		{
			m_currentTransferComputationTasks.Remove((transferData.m_start, transferData.m_endPoint));
		}
	}

	internal bool PullItem(MyDefinitionId itemId, MyFixedPoint amount, IMyConveyorEndpointBlock start, MyInventory destinationInventory, bool calcImmediately = false)
	{
		ConveyorEndpointMapping conveyorEndpointMapping = GetConveyorEndpointMapping(start);
		if (conveyorEndpointMapping.pullElements != null)
		{
			List<Tuple<MyInventory, MyFixedPoint>> list = new List<Tuple<MyInventory, MyFixedPoint>>();
			MyFixedPoint myFixedPoint = amount;
			for (int i = 0; i < conveyorEndpointMapping.pullElements.Count; i++)
			{
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pullElements[i];
				MyCubeBlock myCubeBlock = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock == null)
				{
					continue;
				}
				int inventoryCount = myCubeBlock.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock.GetInventory(j);
					if (inventory == null || (inventory.GetFlags() & MyInventoryFlags.CanSend) == 0 || inventory == destinationInventory || inventory.ItemCount == 0)
					{
						continue;
					}
					MyFixedPoint itemAmount = inventory.GetItemAmount(itemId);
					itemAmount = MyFixedPoint.Min(itemAmount, myFixedPoint);
					if (itemAmount == 0)
					{
						continue;
					}
					if (!CanTransfer(start, myConveyorEndpointBlock, itemId, isPush: false, calcImmediately))
					{
						lock (m_currentTransferComputationTasks)
						{
							(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, myConveyorEndpointBlock);
							if (m_currentTransferComputationTasks.ContainsKey(key))
							{
								break;
							}
						}
					}
					else
					{
						list.Add(new Tuple<MyInventory, MyFixedPoint>(inventory, itemAmount));
						myFixedPoint -= itemAmount;
						if (myFixedPoint == 0)
						{
							break;
						}
					}
				}
				if (myFixedPoint == 0)
				{
					break;
				}
			}
			if (myFixedPoint != 0)
			{
				return false;
			}
			foreach (Tuple<MyInventory, MyFixedPoint> item in list)
			{
				MyInventory.Transfer(item.Item1, destinationInventory, itemId, MyItemFlags.None, item.Item2);
			}
		}
		else if (!m_isRecomputingGraph)
		{
			RecomputeConveyorEndpoints();
		}
		return true;
	}

	public MyFixedPoint PullItem(MyDefinitionId itemId, MyFixedPoint? amount, IMyConveyorEndpointBlock start, MyInventory destinationInventory, bool remove, bool calcImmediately)
	{
		MyFixedPoint result = 0;
		ConveyorEndpointMapping conveyorEndpointMapping = GetConveyorEndpointMapping(start);
		if (conveyorEndpointMapping.pullElements != null)
		{
			for (int i = 0; i < conveyorEndpointMapping.pullElements.Count; i++)
			{
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pullElements[i];
				MyCubeBlock myCubeBlock = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock == null)
				{
					continue;
				}
				int inventoryCount = myCubeBlock.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock.GetInventory(j);
					if (inventory == null || (inventory.GetFlags() & MyInventoryFlags.CanSend) == 0 || inventory == destinationInventory)
					{
						continue;
					}
					MyFixedPoint itemAmount = inventory.GetItemAmount(itemId);
					if (amount.HasValue)
					{
						itemAmount = MyFixedPoint.Min(itemAmount, amount.Value);
						if (itemAmount == 0)
						{
							continue;
						}
						if (!CanTransfer(start, myConveyorEndpointBlock, itemId, isPush: false, calcImmediately))
						{
							lock (m_currentTransferComputationTasks)
							{
								(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, myConveyorEndpointBlock);
								if (m_currentTransferComputationTasks.ContainsKey(key))
								{
									break;
								}
							}
							continue;
						}
						if (remove)
						{
							result += inventory.RemoveItemsOfType(itemAmount, itemId);
						}
						else
						{
							result += MyInventory.Transfer(inventory, destinationInventory, itemId, MyItemFlags.None, itemAmount);
						}
						amount -= itemAmount;
						if (amount.Value == 0)
						{
							return result;
						}
					}
					else if (remove)
					{
						result += inventory.RemoveItemsOfType(itemAmount, itemId);
					}
					else
					{
						result += MyInventory.Transfer(inventory, destinationInventory, itemId, MyItemFlags.None, itemAmount);
					}
					if (destinationInventory.CargoPercentage >= 0.99f)
					{
						break;
					}
				}
				if (destinationInventory.CargoPercentage >= 0.99f)
				{
					break;
				}
			}
		}
		else if (!m_isRecomputingGraph)
		{
			RecomputeConveyorEndpoints();
		}
		return result;
	}

	public MyFixedPoint PullItems(MyInventoryConstraint inventoryConstraint, MyFixedPoint amount, IMyConveyorEndpointBlock start, MyInventory destinationInventory)
	{
		MyFixedPoint result = 0;
		if (destinationInventory.VolumeFillFactor >= 0.99f || inventoryConstraint == null || amount == 0)
		{
			return result;
		}
		m_tmpRequestedItemSet.Set(inventoryConstraint);
		ConveyorEndpointMapping conveyorEndpointMapping = GetConveyorEndpointMapping(start);
		if (conveyorEndpointMapping.pullElements != null)
		{
			for (int i = 0; i < conveyorEndpointMapping.pullElements.Count; i++)
			{
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pullElements[i];
				MyCubeBlock myCubeBlock = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock == null)
				{
					continue;
				}
				int inventoryCount = myCubeBlock.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock.GetInventory(j);
					if (inventory == null || (inventory.GetFlags() & MyInventoryFlags.CanSend) == 0 || inventory == destinationInventory)
					{
						continue;
					}
					using (MyUtils.ReuseCollection(ref m_tmpInventoryItems))
					{
						foreach (MyPhysicalInventoryItem item in inventory.GetItems())
						{
							MyDefinitionId id = item.Content.GetId();
							if (!m_tmpRequestedItemSet.Contains(id) || item.Content is MyObjectBuilder_GasContainerObject { GasLevel: >=1f })
							{
								continue;
							}
							if (!CanTransfer(start, myConveyorEndpointBlock, id, isPush: false))
							{
								lock (m_currentTransferComputationTasks)
								{
									(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, myConveyorEndpointBlock);
									if (m_currentTransferComputationTasks.ContainsKey(key))
									{
										break;
									}
								}
							}
							else
							{
								m_tmpInventoryItems.Add(item);
							}
						}
						foreach (MyPhysicalInventoryItem tmpInventoryItem in m_tmpInventoryItems)
						{
							MyFixedPoint value = MyFixedPoint.Min(tmpInventoryItem.Amount, amount);
							MyFixedPoint myFixedPoint = MyInventory.Transfer(inventory, destinationInventory, tmpInventoryItem.ItemId, -1, value);
							result += myFixedPoint;
							amount -= myFixedPoint;
							if (destinationInventory.VolumeFillFactor >= 0.99f || amount <= 0)
							{
								return result;
							}
						}
					}
					if (destinationInventory.VolumeFillFactor >= 0.99f)
					{
						return result;
					}
				}
			}
		}
		else if (!m_isRecomputingGraph)
		{
			RecomputeConveyorEndpoints();
		}
		return result;
	}

	public static MyFixedPoint ConveyorSystemItemAmount(IMyConveyorEndpointBlock start, MyInventory destinationInventory, long playerId, MyDefinitionId itemId)
	{
		MyFixedPoint result = 0;
		using (new MyConveyorLine.InvertedConductivity())
		{
			lock (Pathfinding)
			{
				SetTraversalPlayerId(playerId);
				SetTraversalInventoryItemDefinitionId(itemId);
				PrepareTraversal(start.ConveyorEndpoint, null, IsAccessAllowedPredicate, NeedsLargeTube(itemId) ? IsConveyorLargePredicate : null);
				foreach (IMyConveyorEndpoint item in Pathfinding)
				{
					MyCubeBlock myCubeBlock = ((item.CubeBlock != null && item.CubeBlock.HasInventory) ? item.CubeBlock : null);
					if (myCubeBlock == null)
					{
						continue;
					}
					for (int i = 0; i < myCubeBlock.InventoryCount; i++)
					{
						MyInventory inventory = myCubeBlock.GetInventory(i);
						if ((inventory.GetFlags() & MyInventoryFlags.CanSend) != 0 && inventory != destinationInventory)
						{
							result += inventory.GetItemAmount(itemId);
						}
					}
				}
				return result;
			}
		}
	}

	public bool PushGenerateItem(MyDefinitionId itemDefId, MyFixedPoint? amount, IMyConveyorEndpointBlock start, out MyFixedPoint transferedAmount, bool partialPush = true, bool calcImmediately = false)
	{
		bool flag = false;
		List<Tuple<MyInventory, MyFixedPoint>> list = new List<Tuple<MyInventory, MyFixedPoint>>();
		ConveyorEndpointMapping conveyorEndpointMapping = GetConveyorEndpointMapping(start);
		MyFixedPoint myFixedPoint = 0;
		if (amount.HasValue)
		{
			myFixedPoint = amount.Value;
		}
		if (conveyorEndpointMapping.pushElements != null)
		{
			for (int i = 0; i < conveyorEndpointMapping.pushElements.Count; i++)
			{
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pushElements[i];
				MyCubeBlock myCubeBlock = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock == null)
				{
					continue;
				}
				int inventoryCount = myCubeBlock.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock.GetInventory(j);
					if ((inventory.GetFlags() & MyInventoryFlags.CanReceive) != 0)
					{
						MyFixedPoint a = inventory.ComputeAmountThatFits(itemDefId);
						a = MyFixedPoint.Min(a, myFixedPoint);
						if (inventory.CheckConstraint(itemDefId) && !(a == 0) && CanTransfer(start, myConveyorEndpointBlock, itemDefId, isPush: true, calcImmediately))
						{
							list.Add(new Tuple<MyInventory, MyFixedPoint>(inventory, a));
							myFixedPoint -= a;
						}
					}
				}
				if (myFixedPoint <= 0)
				{
					flag = true;
					break;
				}
			}
		}
		else if (!m_isRecomputingGraph)
		{
			RecomputeConveyorEndpoints();
		}
		if (flag | partialPush)
		{
			MyObjectBuilder_Base objectBuilder = MyObjectBuilderSerializerKeen.CreateNewObject(itemDefId);
			foreach (Tuple<MyInventory, MyFixedPoint> item in list)
			{
				item.Item1.AddItems(item.Item2, objectBuilder);
			}
			if (amount.HasValue)
			{
				transferedAmount = amount.Value - myFixedPoint;
			}
			else
			{
				transferedAmount = 0;
			}
		}
		else
		{
			transferedAmount = 0;
		}
		return flag;
	}

	public static void PushAnyRequest(IMyConveyorEndpointBlock start, MyInventory srcInventory, uint maxItemsToPush = 10u)
	{
		if (srcInventory.Empty() || maxItemsToPush == 0)
		{
			return;
		}
		MyPhysicalInventoryItem[] array = srcInventory.GetItems().ToArray();
		foreach (MyPhysicalInventoryItem toSend in array)
		{
			if (ItemPushRequest(start, srcInventory, toSend))
			{
				maxItemsToPush--;
				PushAnyResult.InvokeIfNotNull(start, arg2: true);
				if (maxItemsToPush == 0)
				{
					break;
				}
			}
			else
			{
				PushAnyResult.InvokeIfNotNull(start, arg2: false);
			}
		}
	}

	private static bool ItemPushRequest(IMyConveyorEndpointBlock start, MyInventory srcInventory, MyPhysicalInventoryItem toSend)
	{
		MyCubeBlock myCubeBlock = start?.ConveyorEndpoint.CubeBlock;
		if (myCubeBlock == null)
		{
			return false;
		}
		bool result = false;
		MyGridConveyorSystem conveyorSystem = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem;
		ConveyorEndpointMapping conveyorEndpointMapping = conveyorSystem.GetConveyorEndpointMapping(start);
		if (conveyorEndpointMapping.pushElements != null)
		{
			MyDefinitionId id = toSend.Content.GetId();
			for (int i = 0; i < conveyorEndpointMapping.pushElements.Count; i++)
			{
				IMyConveyorEndpointBlock myConveyorEndpointBlock = conveyorEndpointMapping.pushElements[i];
				MyCubeBlock myCubeBlock2 = myConveyorEndpointBlock?.ConveyorEndpoint.CubeBlock;
				if (myCubeBlock2 == null)
				{
					continue;
				}
				int inventoryCount = myCubeBlock2.InventoryCount;
				for (int j = 0; j < inventoryCount; j++)
				{
					MyInventory inventory = myCubeBlock2.GetInventory(j);
					if ((inventory.GetFlags() & MyInventoryFlags.CanReceive) == 0 || inventory == srcInventory)
					{
						continue;
					}
					MyFixedPoint myFixedPoint = inventory.ComputeAmountThatFits(id);
					if (!inventory.CheckConstraint(id) || myFixedPoint == 0)
					{
						continue;
					}
					if (!CanTransfer(start, myConveyorEndpointBlock, toSend.GetDefinitionId(), isPush: true))
					{
						lock (m_currentTransferComputationTasks)
						{
							(IMyConveyorEndpointBlock, IMyConveyorEndpointBlock) key = (start, myConveyorEndpointBlock);
							if (m_currentTransferComputationTasks.ContainsKey(key))
							{
								break;
							}
						}
					}
					else
					{
						MyInventory.Transfer(srcInventory, inventory, toSend.ItemId, -1, myFixedPoint);
						result = true;
					}
				}
			}
		}
		else if (!conveyorSystem.m_isRecomputingGraph)
		{
			conveyorSystem.RecomputeConveyorEndpoints();
		}
		return result;
	}

	private void RecomputeConveyorEndpoints()
	{
		m_conveyorConnections.Clear();
		if (m_isRecomputingGraph)
		{
			m_isRecomputationIsAborted = true;
			m_firstPassComplete = false;
		}
		else
		{
			StartRecomputationThread();
		}
	}

	private void StartRecomputationThread()
	{
		m_conveyorConnectionsForThread.Clear();
		m_isRecomputingGraph = true;
		m_isRecomputationIsAborted = false;
		m_isRecomputationInterrupted = false;
		m_endpointIterator = null;
		Parallel.Start(UpdateConveyorEndpointMapping, OnConveyorEndpointMappingUpdateCompleted);
	}

	public static void RecomputeMappingForBlock(IMyConveyorEndpointBlock processedBlock)
	{
		MyCubeBlock myCubeBlock = processedBlock?.ConveyorEndpoint.CubeBlock;
		if (myCubeBlock == null || myCubeBlock.CubeGrid == null || myCubeBlock.CubeGrid.GridSystems == null || myCubeBlock.CubeGrid.GridSystems.ConveyorSystem == null)
		{
			return;
		}
		ConveyorEndpointMapping value = new ConveyorEndpointMapping
		{
			pullElements = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.GetPullElementsForBlock(processedBlock),
			pushElements = myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.GetPushElementsForBlock(processedBlock)
		};
		if (myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnections.ContainsKey(processedBlock))
		{
			myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnections[processedBlock] = value;
		}
		else
		{
			myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnections.Add(processedBlock, value);
		}
		if (myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_isRecomputingGraph)
		{
			if (myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnectionsForThread.ContainsKey(processedBlock))
			{
				myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnectionsForThread[processedBlock] = value;
			}
			else
			{
				myCubeBlock.CubeGrid.GridSystems.ConveyorSystem.m_conveyorConnectionsForThread.Add(processedBlock, value);
			}
		}
	}

	private List<IMyConveyorEndpointBlock> GetPullElementsForBlock(IMyConveyorEndpointBlock processedBlock)
	{
		List<IMyConveyorEndpointBlock> list = null;
		PullInformation pullInformation = processedBlock.GetPullInformation();
		if (pullInformation != null)
		{
			list = new List<IMyConveyorEndpointBlock>();
			lock (Pathfinding)
			{
				SetTraversalPlayerId(pullInformation.OwnerID);
				if (pullInformation.ItemDefinition != default(MyDefinitionId))
				{
					SetTraversalInventoryItemDefinitionId(pullInformation.ItemDefinition);
					using (new MyConveyorLine.InvertedConductivity())
					{
						PrepareTraversal(processedBlock.ConveyorEndpoint, null, IsAccessAllowedPredicate, NeedsLargeTube(pullInformation.ItemDefinition) ? IsConveyorLargePredicate : null);
						AddReachableEndpoints(processedBlock, list, MyInventoryFlags.CanSend);
					}
				}
				else if (pullInformation.Constraint != null)
				{
					SetTraversalInventoryItemDefinitionId();
					using (new MyConveyorLine.InvertedConductivity())
					{
						PrepareTraversal(processedBlock.ConveyorEndpoint, null, IsAccessAllowedPredicate);
						AddReachableEndpoints(processedBlock, list, MyInventoryFlags.CanSend);
					}
				}
			}
		}
		return list;
	}

	private List<IMyConveyorEndpointBlock> GetPushElementsForBlock(IMyConveyorEndpointBlock processedBlock)
	{
		List<IMyConveyorEndpointBlock> list = null;
		PullInformation pushInformation = processedBlock.GetPushInformation();
		if (pushInformation != null)
		{
			list = new List<IMyConveyorEndpointBlock>();
			lock (Pathfinding)
			{
				SetTraversalPlayerId(pushInformation.OwnerID);
				HashSet<MyDefinitionId> hashSet = new HashSet<MyDefinitionId>();
				if (pushInformation.ItemDefinition != default(MyDefinitionId))
				{
					hashSet.Add(pushInformation.ItemDefinition);
				}
				if (pushInformation.Constraint != null)
				{
					foreach (MyDefinitionId constrainedId in pushInformation.Constraint.ConstrainedIds)
					{
						hashSet.Add(constrainedId);
					}
					foreach (MyObjectBuilderType constrainedType in pushInformation.Constraint.ConstrainedTypes)
					{
						MyDefinitionManager.Static.TryGetDefinitionsByTypeId(constrainedType, hashSet);
					}
				}
				if (hashSet.Count == 0)
				{
					if (pushInformation.Constraint == null || pushInformation.Constraint.Description == "Empty constraint")
					{
						goto IL_015e;
					}
					MyInventoryConstraint constraint = pushInformation.Constraint;
					if (constraint != null && constraint.ConstrainedIds.Count == 0)
					{
						MyInventoryConstraint constraint2 = pushInformation.Constraint;
						if (constraint2 != null && constraint2.ConstrainedTypes.Count == 0)
						{
							goto IL_015e;
						}
					}
				}
				foreach (MyDefinitionId item in hashSet)
				{
					SetTraversalInventoryItemDefinitionId(item);
					if (NeedsLargeTube(item))
					{
						PrepareTraversal(processedBlock.ConveyorEndpoint, null, IsAccessAllowedPredicate, IsConveyorLargePredicate);
					}
					else
					{
						PrepareTraversal(processedBlock.ConveyorEndpoint, null, IsAccessAllowedPredicate);
					}
					AddReachableEndpoints(processedBlock, list, MyInventoryFlags.CanReceive, item);
				}
				goto end_IL_001d;
				IL_015e:
				SetTraversalInventoryItemDefinitionId();
				PrepareTraversal(processedBlock.ConveyorEndpoint, null, IsAccessAllowedPredicate);
				AddReachableEndpoints(processedBlock, list, MyInventoryFlags.CanReceive);
				end_IL_001d:;
			}
		}
		return list;
	}

	private static void AddReachableEndpoints(IMyConveyorEndpointBlock processedBlock, List<IMyConveyorEndpointBlock> resultList, MyInventoryFlags flagToCheck, MyDefinitionId? definitionId = null)
	{
		foreach (IMyConveyorEndpoint item in Pathfinding)
		{
			if ((item == processedBlock.ConveyorEndpoint && !processedBlock.AllowSelfPulling()) || item.CubeBlock == null || !item.CubeBlock.HasInventory)
			{
				continue;
			}
			IMyConveyorEndpointBlock endpoint = GetEndpoint(item.CubeBlock);
			if (endpoint == null)
			{
				continue;
			}
			MyCubeBlock cubeBlock = item.CubeBlock;
			bool flag = false;
			for (int i = 0; i < cubeBlock.InventoryCount; i++)
			{
				MyInventory inventory = cubeBlock.GetInventory(i);
				if ((inventory.GetFlags() & flagToCheck) != 0 && (!definitionId.HasValue || inventory.CheckConstraint(definitionId.Value)))
				{
					flag = true;
					break;
				}
			}
			if (flag && !resultList.Contains(endpoint))
			{
				resultList.Add(endpoint);
			}
		}
	}

	private void UpdateConveyorEndpointMapping()
	{
		using (m_iteratorLock.AcquireExclusiveUsing())
		{
			long timestamp = Stopwatch.GetTimestamp();
			m_isRecomputationInterrupted = false;
			if (m_endpointIterator == null)
			{
				m_endpointIterator = m_conveyorEndpointBlocks.GetEnumerator();
				m_endpointIterator.MoveNext();
			}
			IMyConveyorEndpointBlock current = m_endpointIterator.Current;
			while (current != null)
			{
				if (m_isRecomputationIsAborted)
				{
					m_isRecomputationInterrupted = true;
					break;
				}
				if (new TimeSpan(Stopwatch.GetTimestamp() - timestamp).TotalMilliseconds > 10.0)
				{
					m_isRecomputationInterrupted = true;
					break;
				}
				if (!m_firstPassComplete)
				{
					ConveyorEndpointMapping value = new ConveyorEndpointMapping
					{
						pullElements = GetPullElementsForBlock(current)
					};
					m_conveyorConnectionsForThread.Add(current, value);
				}
				else
				{
					ConveyorEndpointMapping value2 = new ConveyorEndpointMapping
					{
						pushElements = GetPushElementsForBlock(current)
					};
					m_conveyorConnectionsForThread.Add(current, value2);
				}
				if (m_endpointIterator != null)
				{
					m_endpointIterator.MoveNext();
					current = m_endpointIterator.Current;
					continue;
				}
				m_isRecomputationIsAborted = true;
				m_isRecomputationInterrupted = true;
				m_firstPassComplete = false;
				break;
			}
			if (!m_isRecomputationInterrupted)
			{
				if (!m_firstPassComplete)
				{
					m_firstPassComplete = true;
					m_isRecomputationInterrupted = true;
					m_endpointIterator = m_conveyorEndpointBlocks.GetEnumerator();
					m_endpointIterator.MoveNext();
				}
				else
				{
					m_firstPassComplete = false;
				}
			}
		}
	}

	private void OnConveyorEndpointMappingUpdateCompleted()
	{
		using (m_iteratorLock.AcquireExclusiveUsing())
		{
			if (m_isRecomputationIsAborted)
			{
				StartRecomputationThread();
				return;
			}
			foreach (KeyValuePair<IMyConveyorEndpointBlock, ConveyorEndpointMapping> item in m_conveyorConnectionsForThread)
			{
				if (!m_conveyorConnections.ContainsKey(item.Key))
				{
					m_conveyorConnections.Add(item.Key, item.Value);
					continue;
				}
				if (item.Value.pullElements != null)
				{
					m_conveyorConnections[item.Key].pullElements = item.Value.pullElements;
				}
				if (item.Value.pushElements != null)
				{
					m_conveyorConnections[item.Key].pushElements = item.Value.pushElements;
				}
			}
			m_conveyorConnectionsForThread.Clear();
			if (m_isRecomputationInterrupted)
			{
				Parallel.Start(UpdateConveyorEndpointMapping, OnConveyorEndpointMappingUpdateCompleted);
				return;
			}
			m_endpointIterator = null;
			m_isRecomputingGraph = false;
			foreach (MyConveyorLine line in m_lines)
			{
				line.UpdateIsWorking();
			}
			Grid.EntityThrustComponent?.ConsolidateConveyorChanges();
		}
	}

	private ConveyorEndpointMapping GetConveyorEndpointMapping(IMyConveyorEndpointBlock block)
	{
		if (m_conveyorConnections.ContainsKey(block))
		{
			return m_conveyorConnections[block];
		}
		return new ConveyorEndpointMapping();
	}

	public static void FindReachable(IMyConveyorEndpoint from, List<IMyConveyorEndpoint> reachableVertices, Predicate<IMyConveyorEndpoint> vertexFilter = null, Predicate<IMyConveyorEndpoint> vertexTraversable = null, Predicate<IMyPathEdge<IMyConveyorEndpoint>> edgeTraversable = null)
	{
		lock (Pathfinding)
		{
			Pathfinding.FindReachable(from, reachableVertices, vertexFilter, vertexTraversable, edgeTraversable);
		}
	}

	public static void FindReachableInverted(IMyConveyorEndpoint from, List<IMyConveyorEndpoint> reachableVertices, Predicate<IMyConveyorEndpoint> vertexFilter = null, Predicate<IMyConveyorEndpoint> vertexTraversable = null, Predicate<IMyPathEdge<IMyConveyorEndpoint>> edgeTraversable = null)
	{
		lock (Pathfinding)
		{
			using (new MyConveyorLine.InvertedConductivity())
			{
				Pathfinding.FindReachable(from, reachableVertices, vertexFilter, vertexTraversable, edgeTraversable);
			}
		}
	}

	public static bool Reachable(IMyConveyorEndpoint from, IMyConveyorEndpoint to)
	{
		bool flag = false;
		lock (Pathfinding)
		{
			return Pathfinding.Reachable(from, to);
		}
	}

	public MyFixedPoint PullItem(MyDefinitionId itemDefinitionId, MyFixedPoint? amount, VRage.ModAPI.IMyEntity startingBlock, VRage.Game.ModAPI.IMyInventory destinationInventory, bool remove)
	{
		IMyConveyorEndpointBlock endpoint = GetEndpoint(startingBlock);
		if (endpoint == null)
		{
			return 0;
		}
		if (!(destinationInventory is MyInventory destinationInventory2))
		{
			return 0;
		}
		return PullItem(itemDefinitionId, amount, endpoint, destinationInventory2, remove, calcImmediately: false);
	}

	internal static IMyConveyorEndpointBlock GetEndpoint(VRage.ModAPI.IMyEntity startingBlock)
	{
		if (startingBlock == null)
		{
			return null;
		}
		IMyConveyorEndpointBlock myConveyorEndpointBlock = startingBlock as IMyConveyorEndpointBlock;
		if (myConveyorEndpointBlock == null && startingBlock.Components.TryGet<IMyConveyorEndpointBlock>(out var component))
		{
			myConveyorEndpointBlock = component;
		}
		return myConveyorEndpointBlock;
	}

	public bool PushGenerateItem(MyDefinitionId itemDefinitionId, MyFixedPoint? amount, out MyFixedPoint transferredAmount, VRage.ModAPI.IMyEntity sourceBlock, bool partialPush)
	{
		IMyConveyorEndpointBlock endpoint = GetEndpoint(sourceBlock);
		if (endpoint == null)
		{
			transferredAmount = MyFixedPoint.Zero;
			return false;
		}
		return PushGenerateItem(itemDefinitionId, amount, endpoint, out transferredAmount, partialPush);
	}
}
