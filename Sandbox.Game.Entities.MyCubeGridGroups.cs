using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Groups;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game.Entities;

public class MyCubeGridGroups : IMySceneComponent
{
	public static MyCubeGridGroups Static;

	private MyGroupsBase<MyCubeGrid>[] m_groupsByType;

	public MyGroups<MyCubeGrid, MyGridLogicalGroupData> Logical = new MyGroups<MyCubeGrid, MyGridLogicalGroupData>(supportOphrans: true);

	public MyGroups<MyCubeGrid, MyGridPhysicalGroupData> Physical = new MyGroups<MyCubeGrid, MyGridPhysicalGroupData>(supportOphrans: true, MyGridPhysicalGroupData.IsMajorGroup);

	public MyGroups<MyCubeGrid, MyGridNoDamageGroupData> NoContactDamage = new MyGroups<MyCubeGrid, MyGridNoDamageGroupData>(supportOphrans: true);

	public MyGroups<MyCubeGrid, MyGridMechanicalGroupData> Mechanical = new MyGroups<MyCubeGrid, MyGridMechanicalGroupData>(supportOphrans: true);

	public MyGroups<MyCubeGrid, MyGridElectricalGroupData> Electrical = new MyGroups<MyCubeGrid, MyGridElectricalGroupData>(supportOphrans: true);

	public MyGroups<MySlimBlock, MyBlockGroupData> SmallToLargeBlockConnections = new MyGroups<MySlimBlock, MyBlockGroupData>();

	public MyGroups<MyCubeGrid, MyGridPhysicalDynamicGroupData> PhysicalDynamic = new MyGroups<MyCubeGrid, MyGridPhysicalDynamicGroupData>();

	private static readonly HashSet<object> m_tmpBlocksDebugHelper = new HashSet<object>();

	public event Action<IMyGridGroupData> OnGridGroupCreated;

	public event Action<IMyGridGroupData> OnGridGroupDestroyed;

	public MyCubeGridGroups()
	{
		m_groupsByType = new MyGroupsBase<MyCubeGrid>[5];
		m_groupsByType[0] = Logical;
		m_groupsByType[1] = Physical;
		m_groupsByType[2] = NoContactDamage;
		m_groupsByType[3] = Mechanical;
		m_groupsByType[4] = Electrical;
	}

	public void AddNode(GridLinkTypeEnum type, MyCubeGrid grid)
	{
		GetGroups(type).AddNode(grid);
	}

	public void RemoveNode(GridLinkTypeEnum type, MyCubeGrid grid)
	{
		GetGroups(type).RemoveNode(grid);
	}

	public void CreateLink(GridLinkTypeEnum type, long linkId, MyCubeGrid parent, MyCubeGrid child)
	{
		GetGroups(type).CreateLink(linkId, parent, child);
		if (type == GridLinkTypeEnum.Physical && !parent.Physics.IsStatic && !child.Physics.IsStatic)
		{
			PhysicalDynamic.CreateLink(linkId, parent, child);
		}
		if (type == GridLinkTypeEnum.Electrical && parent?.GridSystems?.ResourceDistributor != null)
		{
			parent.GridSystems.ResourceDistributor.SetDataDirty(MyResourceDistributorComponent.ElectricityId);
		}
		if (type == GridLinkTypeEnum.Electrical && child?.GridSystems?.ResourceDistributor != null)
		{
			child.GridSystems.ResourceDistributor.SetDataDirty(MyResourceDistributorComponent.ElectricityId);
		}
	}

	public bool BreakLink(GridLinkTypeEnum type, long linkId, MyCubeGrid parent, MyCubeGrid child = null)
	{
		if (type == GridLinkTypeEnum.Physical)
		{
			PhysicalDynamic.BreakLink(linkId, parent, child);
		}
		if (type == GridLinkTypeEnum.Electrical && parent?.GridSystems?.ResourceDistributor != null)
		{
			parent.GridSystems.ResourceDistributor.SetDataDirty(MyResourceDistributorComponent.ElectricityId);
		}
		if (type == GridLinkTypeEnum.Electrical && child?.GridSystems?.ResourceDistributor != null)
		{
			child.GridSystems.ResourceDistributor.SetDataDirty(MyResourceDistributorComponent.ElectricityId);
		}
		return GetGroups(type).BreakLink(linkId, parent, child);
	}

	public void UpdateDynamicState(MyCubeGrid grid)
	{
		bool flag = PhysicalDynamic.GetGroup(grid) != null;
		bool flag2 = !grid.IsStatic;
		if (flag && !flag2)
		{
			PhysicalDynamic.BreakAllLinks(grid);
		}
		else
		{
			if (!(!flag & flag2))
			{
				return;
			}
			MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node = Physical.GetNode(grid);
			if (node == null)
			{
				return;
			}
			foreach (KeyValuePair<long, MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node> childLink in node.ChildLinks)
			{
				if (!childLink.Value.NodeData.IsStatic)
				{
					PhysicalDynamic.CreateLink(childLink.Key, grid, childLink.Value.NodeData);
				}
			}
			foreach (KeyValuePair<long, MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node> parentLink in node.ParentLinks)
			{
				if (!parentLink.Value.NodeData.IsStatic)
				{
					PhysicalDynamic.CreateLink(parentLink.Key, parentLink.Value.NodeData, grid);
				}
			}
		}
	}

	public MyGroupsBase<MyCubeGrid> GetGroups(GridLinkTypeEnum type)
	{
		return m_groupsByType[(int)type];
	}

	void IMySceneComponent.Load()
	{
		Static = new MyCubeGridGroups();
	}

	void IMySceneComponent.Unload()
	{
		Static = null;
		OnGridGroupCreated = null;
		OnGridGroupDestroyed = null;
	}

	internal static void RaiseOnGridGroupCreated(IMyGridGroupData data)
	{
		Static?.OnGridGroupCreated?.Invoke(data);
	}

	internal static void RaiseOnGridGroupDestroyed(IMyGridGroupData data)
	{
		Static?.OnGridGroupDestroyed?.Invoke(data);
	}

	public static T GetGridGroups<T>(GridLinkTypeEnum linking, T grids) where T : ICollection<IMyGridGroupData>
	{
		switch (linking)
		{
		case GridLinkTypeEnum.Electrical:
			foreach (MyGroups<MyCubeGrid, MyGridElectricalGroupData>.Group group in Static.Electrical.Groups)
			{
				MyGridElectricalGroupData groupData5 = group.GroupData;
				grids.Add(groupData5);
			}
			break;
		case GridLinkTypeEnum.Logical:
			foreach (MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Group group2 in Static.Logical.Groups)
			{
				MyGridLogicalGroupData groupData4 = group2.GroupData;
				grids.Add(groupData4);
			}
			break;
		case GridLinkTypeEnum.Mechanical:
			foreach (MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Group group3 in Static.Mechanical.Groups)
			{
				MyGridMechanicalGroupData groupData3 = group3.GroupData;
				grids.Add(groupData3);
			}
			break;
		case GridLinkTypeEnum.Physical:
			foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group group4 in Static.Physical.Groups)
			{
				MyGridPhysicalGroupData groupData2 = group4.GroupData;
				grids.Add(groupData2);
			}
			break;
		case GridLinkTypeEnum.NoContactDamage:
			foreach (MyGroups<MyCubeGrid, MyGridNoDamageGroupData>.Group group5 in Static.NoContactDamage.Groups)
			{
				MyGridNoDamageGroupData groupData = group5.GroupData;
				grids.Add(groupData);
			}
			break;
		}
		return grids;
	}

	public static IMyGridGroupData GetGridGroup(GridLinkTypeEnum linking, MyCubeGrid grid)
	{
		return linking switch
		{
			GridLinkTypeEnum.Electrical => (IMyGridGroupData)(Static.Electrical.GetGroup(grid)?.GroupData), 
			GridLinkTypeEnum.Logical => Static.Logical.GetGroup(grid)?.GroupData, 
			GridLinkTypeEnum.Mechanical => Static.Mechanical.GetGroup(grid)?.GroupData, 
			GridLinkTypeEnum.Physical => Static.Physical.GetGroup(grid)?.GroupData, 
			GridLinkTypeEnum.NoContactDamage => Static.NoContactDamage.GetGroup(grid)?.GroupData, 
			_ => null, 
		};
	}

	public static void AddGridGroupLogic(GridLinkTypeEnum type, Func<IMyGridGroupData, MyGridGroupsDefaultEventHandler> creator)
	{
		MyAPIGateway.GridGroups.OnGridGroupCreated += (IMyGridGroupData data) =>
		{
			if (data.LinkType == type)
			{
				creator(data);
			}
		};
	}

	public static List<KeyValuePair<long, IMyCubeGrid>> FindConnection(GridLinkTypeEnum linking, IMyCubeGrid from, Func<IMyCubeGrid, IMyCubeGrid, long, bool> searcher)
	{
		return linking switch
		{
			GridLinkTypeEnum.Electrical => FindConnection<MyGroups<MyCubeGrid, MyGridElectricalGroupData>.Node, MyGridElectricalGroupData>(Static.Electrical.GetNode((MyCubeGrid)from), searcher), 
			GridLinkTypeEnum.Logical => FindConnection<MyGroups<MyCubeGrid, MyGridLogicalGroupData>.Node, MyGridLogicalGroupData>(Static.Logical.GetNode((MyCubeGrid)from), searcher), 
			GridLinkTypeEnum.Mechanical => FindConnection<MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Node, MyGridMechanicalGroupData>(Static.Mechanical.GetNode((MyCubeGrid)from), searcher), 
			GridLinkTypeEnum.Physical => FindConnection<MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node, MyGridPhysicalGroupData>(Static.Physical.GetNode((MyCubeGrid)from), searcher), 
			GridLinkTypeEnum.NoContactDamage => FindConnection<MyGroups<MyCubeGrid, MyGridNoDamageGroupData>.Node, MyGridNoDamageGroupData>(Static.NoContactDamage.GetNode((MyCubeGrid)from), searcher), 
			_ => null, 
		};
	}

	private static List<KeyValuePair<long, IMyCubeGrid>> FindConnection<NNode, NSystem>(NNode node, Func<IMyCubeGrid, IMyCubeGrid, long, bool> searcher) where NNode : MyGroups<MyCubeGrid, NSystem>.Node where NSystem : IGroupData<MyCubeGrid>, new()
	{
		List<KeyValuePair<long, IMyCubeGrid>> list = new List<KeyValuePair<long, IMyCubeGrid>>
		{
			new KeyValuePair<long, IMyCubeGrid>(0L, node.m_node)
		};
		if (searcher(node.m_node, null, 0L))
		{
			return list;
		}
		HashSet<MyCubeGrid> visited = new HashSet<MyCubeGrid>();
		List<KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>> lhs = new List<KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>>
		{
			new KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>(node, list)
		};
		List<KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>> rhs = new List<KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>>();
		Step(node, lhs, list);
		while (lhs.Count > 0)
		{
			KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>> keyValuePair = lhs[lhs.Count - 1];
			lhs.RemoveAt(lhs.Count - 1);
			NNode key = keyValuePair.Key;
			List<KeyValuePair<long, IMyCubeGrid>> value = keyValuePair.Value;
			KeyValuePair<long, IMyCubeGrid> keyValuePair2 = value.Last();
			if (searcher(key.NodeData, keyValuePair2.Value, keyValuePair2.Key))
			{
				return value;
			}
			Step(key, rhs, value);
			if (lhs.Count == 0)
			{
				MyUtils.Swap(ref lhs, ref rhs);
			}
		}
		return null;
		void Step(NNode curNode, List<KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>> list2, List<KeyValuePair<long, IMyCubeGrid>> path)
		{
			foreach (KeyValuePair<long, MyGroups<MyCubeGrid, NSystem>.Node> child in curNode.m_children)
			{
				if (visited.Add(child.Value.NodeData))
				{
					List<KeyValuePair<long, IMyCubeGrid>> value2 = new List<KeyValuePair<long, IMyCubeGrid>>(path)
					{
						new KeyValuePair<long, IMyCubeGrid>(child.Key, child.Value.m_node)
					};
					list2.Add(new KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>((NNode)child.Value, value2));
				}
			}
			foreach (KeyValuePair<long, MyGroups<MyCubeGrid, NSystem>.Node> parent in curNode.m_parents)
			{
				if (visited.Add(parent.Value.NodeData))
				{
					List<KeyValuePair<long, IMyCubeGrid>> value3 = new List<KeyValuePair<long, IMyCubeGrid>>(path)
					{
						new KeyValuePair<long, IMyCubeGrid>(parent.Key, parent.Value.m_node)
					};
					list2.Add(new KeyValuePair<NNode, List<KeyValuePair<long, IMyCubeGrid>>>((NNode)parent.Value, value3));
				}
			}
		}
	}

	internal static void DebugDrawBlockGroups<TNode, TGroupData>(MyGroups<TNode, TGroupData> groups) where TNode : MySlimBlock where TGroupData : IGroupData<TNode>, new()
	{
		int num = 0;
		foreach (MyGroups<TNode, TGroupData>.Group group in groups.Groups)
		{
			Color color = new Vector3((float)(num++ % 15) / 15f, 1f, 1f).HSVtoColor();
			foreach (MyGroups<TNode, TGroupData>.Node node2 in group.Nodes)
			{
				try
				{
					node2.NodeData.GetWorldBoundingBox(out var aabb);
					foreach (MyGroups<TNode, TGroupData>.Node child in node2.Children)
					{
						m_tmpBlocksDebugHelper.Add(child);
					}
					foreach (object item in m_tmpBlocksDebugHelper)
					{
						MyGroups<TNode, TGroupData>.Node node = null;
						int num2 = 0;
						foreach (MyGroups<TNode, TGroupData>.Node child2 in node2.Children)
						{
							if (item == child2)
							{
								node = child2;
								num2++;
							}
						}
						if (node != null)
						{
							node.NodeData.GetWorldBoundingBox(out var aabb2);
							MyRenderProxy.DebugDrawLine3D(aabb.Center, aabb2.Center, color, color, depthRead: false);
							MyRenderProxy.DebugDrawText3D((aabb.Center + aabb2.Center) * 0.5, num2.ToString(), color, 1f, depthRead: false);
						}
					}
					Color color2 = new Color(color.ToVector3() + 0.25f);
					MyRenderProxy.DebugDrawSphere(aabb.Center, 0.2f, color2.ToVector3(), 0.5f, depthRead: false, smooth: true);
					MyRenderProxy.DebugDrawText3D(aabb.Center, node2.LinkCount.ToString(), color2, 1f, depthRead: false, MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER);
				}
				finally
				{
					m_tmpBlocksDebugHelper.Clear();
				}
			}
		}
	}
}
