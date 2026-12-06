using Sandbox.Common.ObjectBuilders.Definitions;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.Network;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_SurvivalKitDefinition), null)]
public class MySurvivalKitDefinition : MyAssemblerDefinition
{
	private class Sandbox_Definitions_MySurvivalKitDefinition_003C_003EActor : IActivator, IActivator<MySurvivalKitDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MySurvivalKitDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MySurvivalKitDefinition CreateInstance()
		{
			return new MySurvivalKitDefinition();
		}

		MySurvivalKitDefinition IActivator<MySurvivalKitDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public string ProgressSound = "BlockMedicalProgress";

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_SurvivalKitDefinition myObjectBuilder_SurvivalKitDefinition = (MyObjectBuilder_SurvivalKitDefinition)builder;
		ProgressSound = myObjectBuilder_SurvivalKitDefinition.ProgressSound;
	}
}
