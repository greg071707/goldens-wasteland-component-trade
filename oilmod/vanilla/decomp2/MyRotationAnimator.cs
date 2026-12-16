using System;
using VRage.Game.Entity;
using VRage.Render.Scene;
using VRage.Utils;
using VRageMath;
using VRageRender.Messages;

namespace Sandbox.RenderDirect.ActorComponents;

public class MyRotationAnimator : MySpinupAnimator
{
	public enum RotationAxis
	{
		AxisX,
		AxisY,
		AxisZ,
		CustomAxis
	}

	private const float SKIP_DISTANCE = 0.07f;

	private Vector3 m_customAxis;

	private RotationAxis m_rotationAxis;

	private float m_desiredState = float.NaN;

	private float m_lastPosition = float.NaN;

	private float m_minTransformAdjust = float.NaN;

	private float m_maxTransformAdjust = float.NaN;

	private bool m_defaultRotationDirection = true;

	private bool m_reveseRotationDirection;

	private bool m_reveseRotationDirection_DefaultValue;

	private bool? m_rotationDynamicDirectionOverrideDirection;

	private bool m_orientationBasedDirectionRevert;

	private bool m_desiredPositionReached;

	private bool m_skipToFinalPosition;

	private Matrix m_originalRotation;

	private MyEntity m_relatedEntity;

	private MyBlockOrientation m_orientation;

	private Matrix? m_minTransform;

	private Matrix? m_maxTransform;

	public static bool startOne;

	public Vector3 CustomAxis => m_customAxis;

	public RotationAxis RotationAxisOriginal => m_rotationAxis;

	public float DesiredState => m_desiredState;

	public float LastPosition => m_lastPosition;

	public float MinTransformAdjust => m_minTransformAdjust;

	public float MaxTransformAdjust => m_maxTransformAdjust;

	public bool DefaultRotationDirection => m_defaultRotationDirection;

	public bool ReveseRotationDirection => m_reveseRotationDirection;

	public bool ReveseRotationDirection_DefaultValue => m_reveseRotationDirection_DefaultValue;

	public bool? RotationDynamicDirectionOverrideDirection => m_rotationDynamicDirectionOverrideDirection;

	public bool OrientationBasedDirectionRevert => m_orientationBasedDirectionRevert;

	public bool DesiredPositionReached
	{
		get
		{
			return m_desiredPositionReached;
		}
		set
		{
			m_desiredPositionReached = value;
		}
	}

	public bool SkipToFinalPosition => m_skipToFinalPosition;

	public Matrix OriginalRotation
	{
		get
		{
			return m_originalRotation;
		}
		set
		{
			m_originalRotation = value;
		}
	}

	public MyEntity RelatedEntity => m_relatedEntity;

	public MyBlockOrientation Orientation => m_orientation;

	public Matrix? MinTransformOriginal => m_minTransform;

	public Matrix MinTransform
	{
		get
		{
			if (!m_minTransform.HasValue)
			{
				if (m_relatedEntity == null)
				{
					return Matrix.Identity;
				}
				switch (m_rotationAxis)
				{
				case RotationAxis.AxisX:
					m_minTransform = Matrix.CreateRotationX(MathHelper.ToRadians(m_minTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				case RotationAxis.AxisY:
					m_minTransform = Matrix.CreateRotationY(MathHelper.ToRadians(m_minTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				case RotationAxis.AxisZ:
					m_minTransform = Matrix.CreateRotationZ(MathHelper.ToRadians(m_minTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				default:
					m_minTransform = Matrix.CreateRotationZ(MathHelper.ToRadians(m_minTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				}
			}
			return m_minTransform.Value;
		}
	}

	public Matrix? MaxTransformOriginal => m_maxTransform;

	public Matrix MaxTransform
	{
		get
		{
			if (!m_maxTransform.HasValue)
			{
				if (m_relatedEntity == null)
				{
					return Matrix.Identity;
				}
				switch (m_rotationAxis)
				{
				case RotationAxis.AxisX:
					m_maxTransform = Matrix.CreateRotationX(MathHelper.ToRadians(m_maxTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				case RotationAxis.AxisY:
					m_maxTransform = Matrix.CreateRotationY(MathHelper.ToRadians(m_maxTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				case RotationAxis.AxisZ:
					m_maxTransform = Matrix.CreateRotationZ(MathHelper.ToRadians(m_maxTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				default:
					m_maxTransform = Matrix.CreateRotationZ(MathHelper.ToRadians(m_maxTransformAdjust)) * m_originalRotation * m_relatedEntity.PositionComp.LocalMatrixRef;
					break;
				}
			}
			return m_maxTransform.Value;
		}
	}

	public override void Assign(IMyActor owner)
	{
		base.Assign(owner);
		m_originalRotation = Owner.RelativeTransform;
		m_desiredState = float.NaN;
		m_minTransformAdjust = float.NaN;
		m_maxTransformAdjust = float.NaN;
		m_desiredPositionReached = false;
		m_skipToFinalPosition = false;
		m_lastPosition = float.NaN;
		m_defaultRotationDirection = true;
		m_reveseRotationDirection = false;
		m_reveseRotationDirection_DefaultValue = false;
		m_rotationDynamicDirectionOverrideDirection = null;
		m_orientationBasedDirectionRevert = false;
	}

	public override void OnRemove(MyActor owner)
	{
		Owner?.RemovedFromAnimator();
		m_relatedEntity = null;
		base.OnRemove(owner);
	}

	public override void Update(UpdateData data)
	{
		if (data is MyRotationAnimatorInitData myRotationAnimatorInitData)
		{
			if (m_customAxis != myRotationAnimatorInitData.CustomAxis)
			{
				m_customAxis = myRotationAnimatorInitData.CustomAxis;
				m_desiredPositionReached = false;
			}
			if (m_rotationAxis != myRotationAnimatorInitData.RotationAxis)
			{
				m_rotationAxis = myRotationAnimatorInitData.RotationAxis;
				m_desiredPositionReached = false;
			}
			if (m_desiredState != myRotationAnimatorInitData.DesiredState)
			{
				NeedsPerFrameActorUpdate = true;
				NeedsPerFrameUpdate = true;
				m_desiredState = myRotationAnimatorInitData.DesiredState;
				m_desiredPositionReached = false;
			}
			if (m_spinUpSpeed != myRotationAnimatorInitData.SpinUpSpeed)
			{
				m_spinUpSpeed = myRotationAnimatorInitData.SpinUpSpeed;
			}
			if (m_spinDownSpeed != myRotationAnimatorInitData.SpinDownSpeed)
			{
				m_spinDownSpeed = myRotationAnimatorInitData.SpinDownSpeed;
			}
			if (CurrentSpeed != myRotationAnimatorInitData.Speed && !float.IsNaN(myRotationAnimatorInitData.Speed))
			{
				m_targetSpeed = myRotationAnimatorInitData.Speed;
				if (float.IsNaN(m_spinUpSpeed))
				{
					CurrentSpeed = myRotationAnimatorInitData.Speed;
				}
				m_desiredPositionReached = false;
			}
			if (myRotationAnimatorInitData.RelatedEntity != null && m_relatedEntity?.EntityId != myRotationAnimatorInitData.RelatedEntity?.EntityId)
			{
				m_relatedEntity = myRotationAnimatorInitData.RelatedEntity;
				m_minTransform = null;
				m_maxTransform = null;
				m_desiredPositionReached = false;
			}
			if (myRotationAnimatorInitData.SkipToFinalPosition.HasValue && m_skipToFinalPosition != myRotationAnimatorInitData.SkipToFinalPosition)
			{
				m_skipToFinalPosition = myRotationAnimatorInitData.SkipToFinalPosition.Value;
				m_desiredPositionReached = false;
			}
			if (myRotationAnimatorInitData.RotationDynamicDirectionOverrideDirection.HasValue)
			{
				if (m_rotationDynamicDirectionOverrideDirection != myRotationAnimatorInitData.RotationDynamicDirectionOverrideDirection)
				{
					m_rotationDynamicDirectionOverrideDirection = myRotationAnimatorInitData.RotationDynamicDirectionOverrideDirection.Value;
					m_desiredPositionReached = false;
				}
			}
			else
			{
				m_rotationDynamicDirectionOverrideDirection = null;
			}
			if (!float.IsNaN(myRotationAnimatorInitData.MinTransformAdjust) && m_minTransformAdjust != myRotationAnimatorInitData.MinTransformAdjust)
			{
				m_minTransformAdjust = myRotationAnimatorInitData.MinTransformAdjust;
				m_minTransform = null;
				m_maxTransform = null;
				m_desiredPositionReached = false;
			}
			if (myRotationAnimatorInitData.OriginalRotation.HasValue)
			{
				m_originalRotation = myRotationAnimatorInitData.OriginalRotation.Value;
				m_minTransform = null;
				m_maxTransform = null;
				m_desiredPositionReached = false;
			}
			if (!float.IsNaN(myRotationAnimatorInitData.MaxTransformAdjust) && m_maxTransformAdjust != myRotationAnimatorInitData.MaxTransformAdjust)
			{
				m_orientationBasedDirectionRevert = false;
				m_maxTransformAdjust = myRotationAnimatorInitData.MaxTransformAdjust;
				m_maxTransform = null;
				m_desiredPositionReached = false;
				MyBlockOrientation orientation = myRotationAnimatorInitData.Orientation;
				if ((m_rotationAxis == RotationAxis.AxisY && (orientation.Forward == Base6Directions.Direction.Up || orientation.Forward == Base6Directions.Direction.Down)) || (m_rotationAxis == RotationAxis.AxisX && (orientation.Forward == Base6Directions.Direction.Up || orientation.Forward == Base6Directions.Direction.Down)))
				{
					m_orientationBasedDirectionRevert = true;
				}
			}
			if (myRotationAnimatorInitData.ReveseRotationDirection.HasValue && m_reveseRotationDirection != myRotationAnimatorInitData.ReveseRotationDirection)
			{
				m_reveseRotationDirection = myRotationAnimatorInitData.ReveseRotationDirection.Value;
				m_reveseRotationDirection_DefaultValue = myRotationAnimatorInitData.ReveseRotationDirection.Value;
				m_desiredPositionReached = false;
			}
			m_orientation = myRotationAnimatorInitData.Orientation;
		}
		RefreshRotationDirection();
		base.Update(data);
	}

	private void RefreshRotationDirection()
	{
		Matrix identity = Matrix.Identity;
		float num = CurrentSpeed * FrameTime;
		switch (m_rotationAxis)
		{
		case RotationAxis.AxisX:
			identity *= Matrix.CreateRotationX(num);
			break;
		case RotationAxis.AxisY:
			identity *= Matrix.CreateRotationY(num);
			break;
		case RotationAxis.AxisZ:
			identity *= Matrix.CreateRotationZ(num);
			break;
		case RotationAxis.CustomAxis:
			identity *= Matrix.CreateFromAxisAngle(m_customAxis, num);
			break;
		default:
			identity = Matrix.Identity;
			break;
		}
		Matrix value = Matrix.Multiply(identity, Owner.RelativeTransform);
		GetRotationStatus(out var _, out var _, out var radiansCurrent, value);
		GetRotationStatus(out var _, out var _, out var radiansCurrent2);
		m_defaultRotationDirection = radiansCurrent >= radiansCurrent2;
		if (radiansCurrent - num < -3.141593f || radiansCurrent + num > 3.141593f)
		{
			m_defaultRotationDirection = !m_defaultRotationDirection;
		}
	}

	private float NormalizeRadiansValue(ref float value, bool makeAbsolute = false)
	{
		if (value >= 3.141593f)
		{
			value -= 6.283186f;
		}
		if (value <= -3.141593f)
		{
			value += 6.283186f;
		}
		if (makeAbsolute)
		{
			value = Math.Abs(value);
		}
		return value;
	}

	private float NormalizeRadiansValue(float value, bool makeAbsolute = false)
	{
		return NormalizeRadiansValue(ref value);
	}

	private void GetAngles(RotationAxis desired, out float radiansMin, out float radiansMax, out float radiansCurrent, Matrix? overrideMatrix = null)
	{
		radiansMin = 0f;
		radiansMax = 0f;
		radiansCurrent = 0f;
		if (m_relatedEntity?.PositionComp != null)
		{
			Matrix mx = MinTransform;
			Matrix mx2 = MaxTransform;
			Matrix identity = Matrix.Identity;
			identity = ((!overrideMatrix.HasValue) ? (Owner.RelativeTransform * m_relatedEntity.PositionComp.LocalMatrixRef) : (overrideMatrix.Value * m_relatedEntity.PositionComp.LocalMatrixRef));
			MyUtils.RotationMatrixToYawPitchRoll(ref mx, out var yaw, out var pitch, out var roll);
			MyUtils.RotationMatrixToYawPitchRoll(ref mx2, out var yaw2, out var pitch2, out var roll2);
			MyUtils.RotationMatrixToYawPitchRoll(ref identity, out var yaw3, out var pitch3, out var roll3);
			switch (desired)
			{
			case RotationAxis.AxisX:
				radiansMin = yaw;
				radiansMax = yaw2;
				radiansCurrent = yaw3;
				break;
			case RotationAxis.AxisY:
				radiansMin = pitch;
				radiansMax = pitch2;
				radiansCurrent = pitch3;
				break;
			case RotationAxis.AxisZ:
				radiansMin = roll;
				radiansMax = roll2;
				radiansCurrent = roll3;
				break;
			}
		}
	}

	private void GetRotationStatus(out float radiansMin, out float radiansMax, out float radiansCurrent, Matrix? overrideMatrix = null)
	{
		radiansMin = 0f;
		radiansMax = 0f;
		radiansCurrent = 0f;
		switch (m_rotationAxis)
		{
		case RotationAxis.AxisZ:
			GetAngles(RotationAxis.AxisZ, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			break;
		case RotationAxis.AxisX:
			GetAngles(RotationAxis.AxisX, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			if ((m_orientation.Forward == Base6Directions.Direction.Left || m_orientation.Forward == Base6Directions.Direction.Right || m_orientation.Forward == Base6Directions.Direction.Forward || m_orientation.Forward == Base6Directions.Direction.Backward) && (m_orientation.Up == Base6Directions.Direction.Up || m_orientation.Up == Base6Directions.Direction.Down))
			{
				GetAngles(RotationAxis.AxisY, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			}
			else if (m_orientation.Forward == Base6Directions.Direction.Up || m_orientation.Forward == Base6Directions.Direction.Down)
			{
				GetAngles(RotationAxis.AxisY, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			}
			break;
		case RotationAxis.AxisY:
			GetAngles(RotationAxis.AxisY, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			if ((m_orientation.Forward == Base6Directions.Direction.Left || m_orientation.Forward == Base6Directions.Direction.Right || m_orientation.Forward == Base6Directions.Direction.Forward) && (m_orientation.Up == Base6Directions.Direction.Up || m_orientation.Up == Base6Directions.Direction.Down))
			{
				GetAngles(RotationAxis.AxisX, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			}
			else if (m_orientation.Forward == Base6Directions.Direction.Backward && (m_orientation.Up == Base6Directions.Direction.Up || m_orientation.Up == Base6Directions.Direction.Down))
			{
				GetAngles(RotationAxis.AxisX, out radiansMin, out radiansMax, out radiansCurrent, overrideMatrix);
			}
			break;
		}
	}

	public override void OnUpdateBeforeDraw()
	{
		base.OnUpdateBeforeDraw();
		if (m_desiredPositionReached)
		{
			return;
		}
		bool flag = false;
		float num = CurrentSpeed * FrameTime;
		bool flag2 = !m_reveseRotationDirection;
		if (!float.IsNaN(m_desiredState) && m_relatedEntity != null)
		{
			GetRotationStatus(out var radiansMin, out var radiansMax, out var radiansCurrent);
			radiansMin = (float)Math.Round(radiansMin, 3);
			radiansMax = (float)Math.Round(radiansMax, 3);
			radiansCurrent = (float)Math.Round(radiansCurrent, 3);
			if (radiansCurrent > 3.141593f - num && m_defaultRotationDirection)
			{
				radiansCurrent -= (float)Math.PI * 2f;
			}
			else if (radiansCurrent < -3.141593f + num && !m_defaultRotationDirection)
			{
				radiansCurrent += (float)Math.PI * 2f;
			}
			float num2 = ((!(radiansMax > radiansMin)) ? (3.141593f - radiansMin + (3.141593f + radiansMax)) : (radiansMax - radiansMin));
			float value = radiansMin + num2 * m_desiredState;
			if (m_reveseRotationDirection_DefaultValue)
			{
				value = radiansMin - num2 * m_desiredState;
			}
			if (value > (float)Math.PI * 2f)
			{
				value -= (float)Math.PI * 2f;
			}
			NormalizeRadiansValue(ref value);
			bool flag3 = !flag2;
			if (!m_defaultRotationDirection)
			{
				flag3 = !flag3;
			}
			float num3;
			if (flag3)
			{
				num3 = ((!(value > radiansCurrent)) ? (3.141593f + value + (3.141593f - radiansCurrent)) : (value - radiansCurrent));
			}
			else
			{
				num3 = ((!(value < radiansCurrent)) ? (3.141593f - value + (3.141593f + radiansCurrent)) : (radiansCurrent - value));
			}
			while (num3 >= (float)Math.PI * 2f && !float.IsInfinity(num3))
			{
				num3 -= (float)Math.PI * 2f;
			}
			m_lastPosition = radiansCurrent;
			if (num3 > 3.141593f)
			{
				m_reveseRotationDirection = !m_reveseRotationDirection;
				return;
			}
			if ((m_orientationBasedDirectionRevert || m_reveseRotationDirection_DefaultValue) && Math.Abs(Math.Abs(Math.Abs(value) - Math.Abs(radiansCurrent)) - 3.141593f) < num)
			{
				flag = true;
				m_desiredPositionReached = true;
			}
			if (m_skipToFinalPosition)
			{
				m_skipToFinalPosition = false;
				num = num3;
				flag = true;
			}
			if (Math.Abs(num3) <= Math.Max(0.07f, num))
			{
				flag = true;
				num = num3;
				m_desiredPositionReached = true;
			}
		}
		if (m_rotationDynamicDirectionOverrideDirection.HasValue)
		{
			if (!m_rotationDynamicDirectionOverrideDirection.Value)
			{
				num *= -1f;
			}
		}
		else if (flag2 || float.IsNaN(m_desiredState))
		{
			num *= -1f;
		}
		Matrix identity = Matrix.Identity;
		identity.Translation -= m_customAxis;
		switch (m_rotationAxis)
		{
		case RotationAxis.AxisX:
			identity *= Matrix.CreateRotationX(num);
			break;
		case RotationAxis.AxisY:
			identity *= Matrix.CreateRotationY(num);
			break;
		case RotationAxis.AxisZ:
			identity *= Matrix.CreateRotationZ(num);
			break;
		case RotationAxis.CustomAxis:
			identity *= Matrix.CreateFromAxisAngle(m_customAxis, num);
			break;
		default:
			identity = Matrix.Identity;
			break;
		}
		identity.Translation += m_customAxis;
		Matrix m = identity * Owner.RelativeTransform;
		Owner.SetRelativeTransform(ref m);
		if (flag)
		{
			Owner.RotationReached();
		}
		if (num != 0f)
		{
			Owner.RotationChanged(num);
		}
	}
}
