using System;
using System.Collections.Generic;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Utils;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.Networking;
using VRage.Groups;
using VRageMath;

namespace Sandbox.Game.Replication.History;

public static class MySnapshotCache
{
	private struct MyItem
	{
		public MySnapshot Snapshot;

		public MySnapshotFlags SnapshotFlags;

		public bool Reset;
	}

	public static long DEBUG_ENTITY_ID;

	public static bool PROPAGATE_TO_CONNECTIONS = true;

	private static readonly Dictionary<MyEntity, MyItem> m_cache = new Dictionary<MyEntity, MyItem>();

	public static void Add(MyEntity entity, ref MySnapshot snapshot, MySnapshotFlags snapshotFlags, bool reset)
	{
		m_cache[entity] = new MyItem
		{
			Snapshot = snapshot,
			SnapshotFlags = snapshotFlags,
			Reset = reset
		};
	}

	public static void Apply()
	{
		foreach (KeyValuePair<MyEntity, MyItem> item in m_cache)
		{
			MyEntity key = item.Key;
			if (key.Closed || key.MarkedForClose)
			{
				continue;
			}
			if (MyFakes.SNAPSHOTCACHE_HIERARCHY)
			{
				MyEntity myEntity = key;
				do
				{
					myEntity = MySnapshot.GetParent(myEntity, out var _);
				}
				while (myEntity != null && !m_cache.ContainsKey(myEntity));
				if (myEntity != null)
				{
					continue;
				}
			}
			MyItem value = item.Value;
			if (value.SnapshotFlags.ApplyPhysicsLinear || value.SnapshotFlags.ApplyPhysicsAngular)
			{
				ApplyPhysics(key, value);
			}
			bool applyPosition = value.SnapshotFlags.ApplyPosition;
			bool applyRotation = value.SnapshotFlags.ApplyRotation;
			if (applyPosition | applyRotation)
			{
				value.Snapshot.GetMatrix(key, out var mat, applyPosition, applyRotation);
				bool reset = MySnapshot.ApplyReset && value.Reset;
				MyCubeGrid myCubeGrid = key as MyCubeGrid;
				if (MyFakes.SNAPSHOTCACHE_HIERARCHY && myCubeGrid != null)
				{
					CalculateDiffs(key, ref mat, out var diffMat, out var diffPos);
					ApplyChildMatrix(myCubeGrid, ref mat, ref diffMat, ref diffPos, reset);
				}
				else
				{
					ApplyChildMatrixLite(key, ref mat, reset);
				}
			}
		}
		m_cache.Clear();
	}

	private static void CalculateDiffs(MyEntity entity, ref MatrixD mat, out MatrixD diffMat, out Vector3 diffPos)
	{
		MatrixD worldMatrixInvScaled = entity.PositionComp.WorldMatrixInvScaled;
		diffMat = worldMatrixInvScaled * mat;
		Vector3 position = ((entity.Physics != null && entity.Physics.RigidBody != null) ? entity.Physics.CenterOfMassLocal : entity.PositionComp.LocalAABB.Center);
		Vector3D.Transform(ref position, ref mat, out var result);
		MatrixD matrix = entity.PositionComp.WorldMatrixRef;
		Vector3D.Transform(ref position, ref matrix, out var result2);
		diffPos = result - result2;
	}

	private static void ApplyPhysics(MyEntity entity, MyItem value)
	{
		bool applyPhysicsLinear = value.SnapshotFlags.ApplyPhysicsLinear;
		bool applyPhysicsAngular = value.SnapshotFlags.ApplyPhysicsAngular;
		value.Snapshot.ApplyPhysics(entity, applyPhysicsAngular, applyPhysicsLinear, value.SnapshotFlags.ApplyPhysicsLocal);
	}

	private static void PropagateToConnections(MyEntity grid, ref MatrixD diffMat, ref Vector3 diffPos, bool reset)
	{
		MatrixD localDiffMat = diffMat;
		Vector3 localDiffPos = diffPos;
		MyGridPhysicalHierarchy.Static.ApplyOnAllChildren(grid, (MyEntity child) =>
		{
			PropagateToChild(child, localDiffMat, localDiffPos, reset, grid);
		});
	}

	private static void PropagateToChild(MyEntity child, MatrixD diffMat, Vector3 diffPos, bool reset, MyEntity parent)
	{
		if (child.Closed || child.MarkedForClose)
		{
			return;
		}
		MatrixD mat = default;
		bool flag = false;
		bool flag2;
		if (m_cache.TryGetValue(child, out var value))
		{
			bool applyPosition = value.SnapshotFlags.ApplyPosition;
			bool applyRotation = value.SnapshotFlags.ApplyRotation;
			flag2 = value.SnapshotFlags.InheritRotation;
			if (((flag2 && value.SnapshotFlags.InheritRotationWhenStandingOnly) & flag2) && parent is MyCubeGrid && child is MyCharacter myCharacter && (myCharacter.CurrentMovementState == MyCharacterMovementEnum.Falling || myCharacter.CurrentMovementState == MyCharacterMovementEnum.Flying || myCharacter.CurrentMovementState == MyCharacterMovementEnum.Jump))
			{
				flag2 = false;
			}
			if (applyPosition | applyRotation)
			{
				MatrixD newChildMatrix;
				if (applyPosition != applyRotation)
				{
					CalculateMatrix(child, ref diffMat, ref diffPos, flag2, out newChildMatrix);
				}
				else
				{
					newChildMatrix = child.WorldMatrix;
				}
				value.Snapshot.GetMatrix(out mat, ref newChildMatrix, applyPosition, applyRotation);
				CalculateDiffs(child, ref mat, out diffMat, out diffPos);
				flag = true;
			}
			if (value.SnapshotFlags.ApplyPhysicsLinear || value.SnapshotFlags.ApplyPhysicsAngular)
			{
				ApplyPhysics(child, value);
			}
			reset |= value.Reset;
		}
		else
		{
			flag2 = child.LastSnapshotFlags == null || child.LastSnapshotFlags.InheritRotation;
		}
		if (!flag)
		{
			CalculateMatrix(child, ref diffMat, ref diffPos, flag2, out mat);
		}
		ApplyChildMatrix(child, ref mat, ref diffMat, ref diffPos, reset);
	}

	private static void CalculateMatrix(MyEntity child, ref MatrixD diffMat, ref Vector3 diffPos, bool inheritRotation, out MatrixD newChildMatrix)
	{
		if (inheritRotation)
		{
			if (child is MyCharacter { Gravity: var gravity } myCharacter && gravity.LengthSquared() > 0.1f)
			{
				if (myCharacter.Physics != null && myCharacter.Physics.CharacterProxy != null)
				{
					if (myCharacter.Physics.CharacterProxy.Supported)
					{
						Vector3D vector = child.WorldMatrix.Up;
						newChildMatrix = child.WorldMatrix * diffMat;
						Vector3D v = newChildMatrix.Up;
						double num = vector.Dot(ref v);
						if (Math.Abs(Math.Abs(num) - 1.0) > 9.999999747378752E-05)
						{
							double angle = 0.0 - Math.Acos(num);
							Vector3D.Cross(ref vector, ref v, out var result);
							result.Normalize();
							MatrixD.CreateFromAxisAngle(ref result, angle, out var result2);
							Vector3D translation = newChildMatrix.Translation;
							newChildMatrix.Translation = Vector3D.Zero;
							MatrixD.Multiply(ref newChildMatrix, ref result2, out newChildMatrix);
							newChildMatrix.Translation = translation;
						}
					}
					else
					{
						newChildMatrix = child.WorldMatrix;
						newChildMatrix.Translation += diffPos;
					}
				}
				else
				{
					newChildMatrix = child.WorldMatrix * diffMat;
				}
			}
			else
			{
				newChildMatrix = child.WorldMatrix * diffMat;
			}
			newChildMatrix.Orthogonalize();
		}
		else
		{
			newChildMatrix = child.WorldMatrix;
			newChildMatrix.Translation += diffPos;
		}
	}

	private static void ApplyChildMatrix(MyEntity child, ref MatrixD mat, ref MatrixD diffMat, ref Vector3 diffPos, bool reset)
	{
		ApplyChildMatrixLite(child, ref mat, reset);
		if (PROPAGATE_TO_CONNECTIONS)
		{
			PropagateToConnections(child, ref diffMat, ref diffPos, reset);
		}
	}

	private static void ApplyChildMatrixLite(MyEntity child, ref MatrixD mat, bool reset)
	{
		MyCubeGrid myCubeGrid = child as MyCubeGrid;
		if (myCubeGrid != null && myCubeGrid.IsStatic)
		{
			return;
		}
		if (MySession.Static.CameraController is MyEntity myEntity && (child == myEntity || child == myEntity.GetTopMostParent()))
		{
			MatrixD transformDelta = child.PositionComp.WorldMatrixInvScaled * mat;
			MyThirdPersonSpectator.Static.CompensateQuickTransformChange(ref transformDelta);
		}
		child.m_positionResetFromServer = reset;
		child.PositionComp.SetWorldMatrix(ref mat, MyGridPhysicalHierarchy.Static, forceUpdate: false, updateChildren: true, updateLocal: true, skipTeleportCheck: false, reset);
		if (myCubeGrid == null || !myCubeGrid.InScene)
		{
			return;
		}
		MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Node node = MyCubeGridGroups.Static.Mechanical.GetNode(myCubeGrid);
		foreach (KeyValuePair<long, MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Node> parentLink in node.ParentLinks)
		{
			if (MyEntities.GetEntityById(parentLink.Key) is MyPistonBase myPistonBase)
			{
				myPistonBase.SetCurrentPosByTopGridMatrix();
			}
		}
		foreach (KeyValuePair<long, MyGroups<MyCubeGrid, MyGridMechanicalGroupData>.Node> childLink in node.ChildLinks)
		{
			if (MyEntities.GetEntityById(childLink.Key) is MyPistonBase myPistonBase2)
			{
				myPistonBase2.SetCurrentPosByTopGridMatrix();
			}
		}
	}
}
