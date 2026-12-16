using System;
using VRageMath;
using VRageRender.Messages;

namespace Sandbox.RenderDirect.ActorComponents;

public class MyTranslationRecurringAnimator : MySpinupAnimator
{
	private Matrix m_baseRelativeTransform;

	private Base6Directions.Direction m_translationAxis;

	private float m_minPosition;

	private float m_maxPosition;

	private float m_currentPosition;

	private float m_desiredPosition;

	private bool m_infiniteMovement;

	private bool m_stopped;

	public override void Construct()
	{
		base.Construct();
		m_baseRelativeTransform = Matrix.Identity;
		m_translationAxis = Base6Directions.Direction.Up;
	}

	public override void Update(UpdateData data)
	{
		base.Update(data);
		if (data is MyTranslationRecurringAnimatorInitData myTranslationRecurringAnimatorInitData)
		{
			m_stopped = false;
			m_minPosition = myTranslationRecurringAnimatorInitData.MinPosition;
			m_maxPosition = myTranslationRecurringAnimatorInitData.MaxPosition;
			m_translationAxis = myTranslationRecurringAnimatorInitData.TranslationAxis;
			m_baseRelativeTransform = myTranslationRecurringAnimatorInitData.BaseRelativeTransform;
			m_desiredPosition = myTranslationRecurringAnimatorInitData.DesiredPosition;
			m_infiniteMovement = myTranslationRecurringAnimatorInitData.InfiniteMovement;
			if (myTranslationRecurringAnimatorInitData.InfiniteMovement)
			{
				m_currentPosition = myTranslationRecurringAnimatorInitData.AnimationOffset;
			}
			else
			{
				ManualSpeedResetOnly = true;
			}
			UpdateAnimation();
		}
	}

	public override void OnUpdateBeforeDraw()
	{
		if (m_stopped && !m_infiniteMovement)
		{
			return;
		}
		base.OnUpdateBeforeDraw();
		float num = CurrentSpeed * FrameTime;
		if (!m_infiniteMovement)
		{
			if (m_desiredPosition >= m_currentPosition)
			{
				m_currentPosition = (m_currentPosition + num) % 1f;
				if (m_desiredPosition <= m_currentPosition)
				{
					m_currentPosition = m_desiredPosition;
					CurrentSpeed = 0f;
					m_stopped = true;
				}
			}
			else
			{
				m_currentPosition = (m_currentPosition - num) % 1f;
				if (m_desiredPosition >= m_currentPosition)
				{
					m_currentPosition = m_desiredPosition;
					CurrentSpeed = 0f;
					m_stopped = true;
				}
			}
		}
		else
		{
			m_currentPosition = (m_currentPosition + num) % 1f;
		}
		UpdateAnimation();
	}

	private void UpdateAnimation()
	{
		Matrix m = m_baseRelativeTransform;
		Vector3 directionVector = m.GetDirectionVector(m_translationAxis);
		float num = m_currentPosition;
		if (num > 0.5f)
		{
			num = 1f - num;
		}
		float amount = MyMath.FastSin((num - 0.25f) * (float)Math.PI * 2f) / 2f + 0.5f;
		float num2 = MathHelper.Lerp(m_minPosition, m_maxPosition, amount);
		m.Translation += directionVector * num2;
		Owner.SetRelativeTransform(ref m);
	}
}
