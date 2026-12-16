using VRage.Game.Entity;
using VRageMath;

namespace Sandbox.RenderDirect.ActorComponents;

public class MyRotationAnimatorInitData : MySpinupAnimatorInitData<MyRotationAnimator>
{
	public float MinTransformAdjust = float.NaN;

	public float MaxTransformAdjust = float.NaN;

	public MyEntity RelatedEntity;

	public float DesiredState = float.NaN;

	public float Speed = float.NaN;

	public bool? ReveseRotationDirection = true;

	public bool? SkipToFinalPosition;

	public bool? RotationDynamicDirectionOverrideDirection;

	public Vector3 CustomAxis;

	public MyRotationAnimator.RotationAxis RotationAxis;

	public MyBlockOrientation Orientation;

	public Matrix? OriginalRotation;

	public override void ClearReferences()
	{
		RelatedEntity = null;
	}

	public static void Clear(ref MyRotationAnimatorInitData str)
	{
		str.MinTransformAdjust = float.NaN;
		str.MaxTransformAdjust = float.NaN;
		str.Speed = float.NaN;
		str.RelatedEntity = null;
		str.DesiredState = float.NaN;
		str.ReveseRotationDirection = null;
		str.SkipToFinalPosition = null;
		str.RotationDynamicDirectionOverrideDirection = null;
		str.CustomAxis = Vector3.Zero;
		str.RotationAxis = MyRotationAnimator.RotationAxis.CustomAxis;
		str.Orientation = MyBlockOrientation.Identity;
		str.OriginalRotation = null;
	}
}
