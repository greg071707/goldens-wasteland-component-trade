using VRage.Game;
using VRage.Game.Definitions;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.Network;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_CharacterLadderComponentDefinition), null)]
public class MyCharacterLadderComponentDefinition : MyComponentDefinitionBase
{
	private class Sandbox_Definitions_MyCharacterLadderComponentDefinition<>Actor : IActivator, IActivator<MyCharacterLadderComponentDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyCharacterLadderComponentDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyCharacterLadderComponentDefinition CreateInstance()
		{
			return new MyCharacterLadderComponentDefinition();
		}

		MyCharacterLadderComponentDefinition IActivator<MyCharacterLadderComponentDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public float ConstraintBreakThreshold;

	public string GetOnLadderAnimation;

	public string GetOffLadderAnimation;

	public string LadderUpAnimation;

	public string LadderDownAnimation;

	public string LadderOutAnimation;

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_CharacterLadderComponentDefinition myObjectBuilder_CharacterLadderComponentDefinition = builder as MyObjectBuilder_CharacterLadderComponentDefinition;
		ConstraintBreakThreshold = myObjectBuilder_CharacterLadderComponentDefinition.ConstraintBreakThreshold;
		GetOnLadderAnimation = myObjectBuilder_CharacterLadderComponentDefinition.GetOnLadderAnimation;
		GetOffLadderAnimation = myObjectBuilder_CharacterLadderComponentDefinition.GetOffLadderAnimation;
		LadderUpAnimation = myObjectBuilder_CharacterLadderComponentDefinition.LadderUpAnimation;
		LadderDownAnimation = myObjectBuilder_CharacterLadderComponentDefinition.LadderDownAnimation;
		LadderOutAnimation = myObjectBuilder_CharacterLadderComponentDefinition.LadderOutAnimation;
	}

	public override MyObjectBuilder_DefinitionBase GetObjectBuilder()
	{
		MyObjectBuilder_CharacterLadderComponentDefinition obj = base.GetObjectBuilder() as MyObjectBuilder_CharacterLadderComponentDefinition;
		obj.ConstraintBreakThreshold = ConstraintBreakThreshold;
		obj.GetOnLadderAnimation = GetOnLadderAnimation;
		obj.GetOffLadderAnimation = GetOffLadderAnimation;
		obj.LadderUpAnimation = LadderUpAnimation;
		obj.LadderDownAnimation = LadderDownAnimation;
		obj.LadderOutAnimation = LadderOutAnimation;
		return obj;
	}
}
