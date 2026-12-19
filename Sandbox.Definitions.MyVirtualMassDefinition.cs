using Sandbox.Common.ObjectBuilders.Definitions;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.Network;
using VRage.Utils;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_VirtualMassDefinition), null)]
public class MyVirtualMassDefinition : MyFunctionalBlockDefinition
{
	private class Sandbox_Definitions_MyVirtualMassDefinition<>Actor : IActivator, IActivator<MyVirtualMassDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyVirtualMassDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyVirtualMassDefinition CreateInstance()
		{
			return new MyVirtualMassDefinition();
		}

		MyVirtualMassDefinition IActivator<MyVirtualMassDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public MyStringHash ResourceSinkGroup;

	public float RequiredPowerInput;

	public float VirtualMass;

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_VirtualMassDefinition myObjectBuilder_VirtualMassDefinition = builder as MyObjectBuilder_VirtualMassDefinition;
		ResourceSinkGroup = MyStringHash.GetOrCompute(myObjectBuilder_VirtualMassDefinition.ResourceSinkGroup);
		RequiredPowerInput = myObjectBuilder_VirtualMassDefinition.RequiredPowerInput;
		VirtualMass = myObjectBuilder_VirtualMassDefinition.VirtualMass;
	}
}
