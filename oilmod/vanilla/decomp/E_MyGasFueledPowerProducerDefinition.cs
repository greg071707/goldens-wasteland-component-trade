using VRage.Game;
using VRage.Game.Definitions;
using VRage.Network;
using VRage.Utils;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_GasFueledPowerProducerDefinition), null)]
public class MyGasFueledPowerProducerDefinition : MyFueledPowerProducerDefinition
{
	public struct FuelInfo(MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo fuelInfo)
	{
		public readonly float Ratio = fuelInfo.Ratio;

		public readonly MyDefinitionId FuelId = fuelInfo.Id;
	}

	private class Sandbox_Definitions_MyGasFueledPowerProducerDefinition<>Actor : IActivator, IActivator<MyGasFueledPowerProducerDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyGasFueledPowerProducerDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyGasFueledPowerProducerDefinition CreateInstance()
		{
			return new MyGasFueledPowerProducerDefinition();
		}

		MyGasFueledPowerProducerDefinition IActivator<MyGasFueledPowerProducerDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public FuelInfo Fuel;

	public float FuelCapacity;

	public MyStringHash ResourceSinkGroup;

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		MyObjectBuilder_GasFueledPowerProducerDefinition myObjectBuilder_GasFueledPowerProducerDefinition = (MyObjectBuilder_GasFueledPowerProducerDefinition)builder;
		base.Init(builder);
		FuelCapacity = myObjectBuilder_GasFueledPowerProducerDefinition.FuelCapacity;
		Fuel = new FuelInfo(myObjectBuilder_GasFueledPowerProducerDefinition.FuelInfos[0]);
		ResourceSinkGroup = MyStringHash.GetOrCompute(myObjectBuilder_GasFueledPowerProducerDefinition.ResourceSinkGroup);
	}
}
