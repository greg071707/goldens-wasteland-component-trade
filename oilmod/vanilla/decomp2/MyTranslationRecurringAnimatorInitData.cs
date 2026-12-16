using VRageMath;

namespace Sandbox.RenderDirect.ActorComponents;

public class MyTranslationRecurringAnimatorInitData : MySpinupAnimatorInitData<MyTranslationRecurringAnimator>
{
	public float MinPosition;

	public float MaxPosition;

	public float AnimationOffset;

	public Matrix BaseRelativeTransform;

	public Base6Directions.Direction TranslationAxis;

	public float DesiredPosition;

	public bool InfiniteMovement;
}
