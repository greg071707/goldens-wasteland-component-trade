using System;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity.UseObject;
using VRage.Game.Models;
using VRage.ModAPI;
using VRage.Network;
using VRageMath;

namespace Sandbox.Game.Entities.Cube;

[MyCubeBlockType(typeof(MyObjectBuilder_Ladder2))]
public class MyLadder : MyCubeBlock
{
	private class Sandbox_Game_Entities_Cube_MyLadder<>Actor : IActivator, IActivator<MyLadder>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyLadder();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyLadder CreateInstance()
		{
			return new MyLadder();
		}

		MyLadder IActivator<MyLadder>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private const double INSIDE_OFFSET = 0.2;

	private Matrix m_detectorBox = Matrix.Identity;

	public Matrix StartMatrix { get; private set; }

	public Matrix StopMatrix { get; private set; }

	public float DistanceBetweenPoles { get; private set; }

	public override void Init(MyObjectBuilder_CubeBlock objectBuilder, MyCubeGrid cubeGrid)
	{
		base.Init(objectBuilder, cubeGrid);
		StartMatrix = Matrix.Identity;
		OnModelChange();
		AddDebugRenderComponent(new MyDebugRenderComponentLadder(this));
	}

	public override void OnModelChange()
	{
		base.OnModelChange();
		if (Model.Dummies.TryGetValue("astronaut", out var value))
		{
			StartMatrix = value.Matrix;
		}
		if (Model.Dummies.TryGetValue("detector_ladder_01", out value))
		{
			m_detectorBox = value.Matrix;
		}
		if (Model.Dummies.TryGetValue("TopLadder", out value))
		{
			StopMatrix = value.Matrix;
		}
		if (Model.Dummies.TryGetValue("pole_1", out value) && Model.Dummies.TryGetValue("pole_2", out var value2))
		{
			DistanceBetweenPoles = Math.Abs(value.Matrix.Translation.Y - value2.Matrix.Translation.Y);
		}
	}

	public override bool GetIntersectionWithLine(ref LineD line, out MyIntersectionResultLineTriangleEx? t, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		MatrixD matrix = (MatrixD)m_detectorBox * PositionComp.WorldMatrixRef;
		MyOrientedBoundingBoxD myOrientedBoundingBoxD = new MyOrientedBoundingBoxD(matrix);
		bool intersectionWithLine = base.GetIntersectionWithLine(ref line, out t, flags);
		double? num = myOrientedBoundingBoxD.Intersects(ref line);
		if (intersectionWithLine && t.HasValue && num > (double)t.Value.Triangle.Distance)
		{
			return false;
		}
		t = null;
		if (num.HasValue)
		{
			MyIntersectionResultLineTriangleEx value = default;
			value.Entity = this;
			value.IntersectionPointInWorldSpace = line.From + (num.Value + 0.2) * line.Direction;
			value.IntersectionPointInObjectSpace = Vector3D.Transform(value.IntersectionPointInWorldSpace, PositionComp.WorldMatrixInvScaled);
			value.NormalInWorldSpace = -line.Direction;
			value.NormalInObjectSpace = Vector3D.TransformNormal(value.NormalInWorldSpace, PositionComp.WorldMatrixInvScaled);
			t = value;
		}
		return t.HasValue;
	}

	public void Use(UseActionEnum actionEnum, IMyEntity entity)
	{
		if (entity is MyCharacter myCharacter && MySession.IsInsideWorld(myCharacter.PositionComp.GetPosition()) && MySession.IsInsideWorld(PositionComp.GetPosition()))
		{
			myCharacter.GetOnLadder(this);
		}
	}
}
