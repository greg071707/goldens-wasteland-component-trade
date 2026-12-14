using System;
using System.Linq;
using Sandbox.Definitions;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.GameSystems.CoordinateSystem;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ObjectBuilders.Definitions.SessionComponents;
using VRageMath;

namespace Sandbox.Game.Entities.Cube;

public class MyProjectorClipboard : MyGridClipboard
{
	private MyProjectorBase m_projector;

	private Vector3I m_oldProjectorRotation;

	private Vector3I m_oldProjectorOffset;

	private float m_oldScale;

	private MatrixD m_oldProjectorMatrix;

	private bool m_firstUpdateAfterNewBlueprint;

	private bool m_hasPreviewBBox;

	private bool m_projectionCanBePlaced;

	public MyProjectorBase Projector => m_projector;

	public override bool HasPreviewBBox
	{
		get
		{
			return m_hasPreviewBBox;
		}
		set
		{
			m_hasPreviewBBox = value;
		}
	}

	protected override float Transparency => 0f;

	protected override bool CanBePlaced => m_projectionCanBePlaced;

	public float GridSize
	{
		get
		{
			if (CopiedGrids != null && CopiedGrids.Count > 0)
			{
				return MyDefinitionManager.Static.GetCubeSize(CopiedGrids[0].GridSizeEnum);
			}
			return 0f;
		}
	}

	public MyProjectorClipboard(MyProjectorBase projector, MyPlacementSettings settings)
		: base(settings)
	{
		m_enableUpdateHitEntity = false;
		m_projector = projector;
		m_calculateVelocity = false;
	}

	public void Clear()
	{
		CopiedGrids.Clear();
		m_copiedGridOffsets.Clear();
		m_oldScale = 1f;
	}

	protected override void TestBuildingMaterials()
	{
		m_characterHasEnoughMaterials = true;
	}

	public bool HasGridsLoaded()
	{
		if (CopiedGrids != null)
		{
			return CopiedGrids.Count > 0;
		}
		return false;
	}

	public void ProcessCubeGrid(MyObjectBuilder_CubeGrid gridBuilder, bool disableFunctionalBlocks = true)
	{
		gridBuilder.IsStatic = false;
		gridBuilder.DestructibleBlocks = false;
		foreach (MyObjectBuilder_CubeBlock cubeBlock in gridBuilder.CubeBlocks)
		{
			cubeBlock.Owner = 0L;
			cubeBlock.ShareMode = MyOwnershipShareModeEnum.None;
			cubeBlock.EntityId = 0L;
			if (disableFunctionalBlocks && cubeBlock is MyObjectBuilder_FunctionalBlock myObjectBuilder_FunctionalBlock)
			{
				myObjectBuilder_FunctionalBlock.Enabled = false;
			}
		}
	}

	protected override void UpdatePastePosition()
	{
		m_pastePositionPrevious = m_pastePosition;
		m_pastePosition = m_projector.WorldMatrix.Translation;
	}

	protected override bool TestPlacement()
	{
		return MySession.IsInsideWorld(m_pastePosition);
	}

	public bool ActuallyTestPlacement()
	{
		m_projectionCanBePlaced = base.TestPlacement();
		MyCoordinateSystem.Static.Visible = false;
		return m_projectionCanBePlaced;
	}

	protected override MyEntity GetClipboardBuilder()
	{
		return null;
	}

	public void ResetGridOrientation()
	{
		m_pasteDirForward = Vector3.Forward;
		m_pasteDirUp = Vector3.Up;
		m_pasteOrientationAngle = 0f;
	}

	protected override void UpdateGridTransformations()
	{
		if (PreviewGrids == null || PreviewGrids.Count == 0)
		{
			return;
		}
		MatrixD other = m_projector.WorldMatrix;
		if (!m_firstUpdateAfterNewBlueprint && !(m_oldProjectorRotation != m_projector.ProjectionRotation) && !(m_oldProjectorOffset != m_projector.ProjectionOffset) && m_oldProjectorMatrix.EqualsFast(ref other) && m_projector.Scale == m_oldScale)
		{
			return;
		}
		m_oldProjectorRotation = m_projector.ProjectionRotation;
		m_oldProjectorMatrix = other;
		m_oldProjectorOffset = m_projector.ProjectionOffset;
		other = MatrixD.Multiply(Matrix.CreateFromQuaternion(m_projector.ProjectionRotationQuaternion), other);
		Vector3 projectionTranslationOffset = m_projector.GetProjectionTranslationOffset();
		projectionTranslationOffset = Vector3D.Transform(projectionTranslationOffset, m_projector.WorldMatrix.GetOrientation());
		other.Translation -= projectionTranslationOffset;
		float scale = m_projector.Scale;
		MatrixD matrixD = MatrixD.Invert(PreviewGrids[0].WorldMatrix);
		Vector3D vector3D = Vector3D.Zero;
		for (int i = 0; i < PreviewGrids.Count; i++)
		{
			MatrixD worldMatrix = other;
			if (i != 0)
			{
				MatrixD matrixD2 = PreviewGrids[i].WorldMatrix * matrixD;
				matrixD2.Translation *= (double)m_projector.Scale;
				worldMatrix = matrixD2 * other;
			}
			if (!m_projector.AllowScaling && i == 0)
			{
				MySlimBlock mySlimBlock = PreviewGrids[i].CubeBlocks.First();
				Vector3D vector3D2 = MyCubeGrid.GridIntegerToWorld(PreviewGrids[i].GridSize, mySlimBlock.Position, worldMatrix);
				vector3D = worldMatrix.Translation - vector3D2;
			}
			worldMatrix.Translation += vector3D;
			PreviewGrids[i].PositionComp.Scale = scale;
			PreviewGrids[i].PositionComp.SetWorldMatrix(ref worldMatrix, null, forceUpdate: false, updateChildren: true, updateLocal: true, skipTeleportCheck: true);
		}
		m_oldScale = m_projector.Scale;
		m_firstUpdateAfterNewBlueprint = false;
	}

	public override void Activate(Action callback = null)
	{
		ActivateNoAlign(callback);
		m_firstUpdateAfterNewBlueprint = true;
	}
}
