using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Game;
using Sandbox.Game.Localization;
using VRage;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.Network;
using VRage.ObjectBuilders.Private;
using VRageMath;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_ReactorDefinition), null)]
public class MyReactorDefinition : MyFueledPowerProducerDefinition
{
	public struct FuelInfo
	{
		public readonly float Ratio;

		public readonly MyDefinitionId FuelId;

		public readonly float ConsumptionPerSecond_Items;

		public readonly MyPhysicalItemDefinition FuelDefinition;

		public readonly MyObjectBuilder_PhysicalObject FuelItem;

		public FuelInfo(MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo fuelInfo, MyReactorDefinition blockDefinition)
		{
			FuelId = fuelInfo.Id;
			Ratio = fuelInfo.Ratio;
			FuelDefinition = MyDefinitionManager.Static.GetPhysicalItemDefinition(fuelInfo.Id);
			FuelItem = MyObjectBuilderSerializerKeen.CreateNewObject(fuelInfo.Id) as MyObjectBuilder_PhysicalObject;
			float num = blockDefinition.MaxPowerOutput / blockDefinition.FuelProductionToCapacityMultiplier * Ratio;
			ConsumptionPerSecond_Items = num / FuelDefinition.Mass;
		}
	}

	private class Sandbox_Definitions_MyReactorDefinition<>Actor : IActivator, IActivator<MyReactorDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyReactorDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyReactorDefinition CreateInstance()
		{
			return new MyReactorDefinition();
		}

		MyReactorDefinition IActivator<MyReactorDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public Vector3 InventorySize;

	public float InventoryMaxVolume;

	public MyInventoryConstraint InventoryConstraint;

	public FuelInfo[] FuelInfos;

	public float InventoryFillFactorMin { get; set; }

	public float InventoryFillFactorMax { get; set; }

	public float FuelPullAmountFromConveyorInMinutes { get; set; }

	public string InventoryConstraintIcon { get; set; }

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_ReactorDefinition myObjectBuilder_ReactorDefinition = builder as MyObjectBuilder_ReactorDefinition;
		InventorySize = myObjectBuilder_ReactorDefinition.InventorySize;
		InventoryMaxVolume = InventorySize.X * InventorySize.Y * InventorySize.Z;
		InventoryFillFactorMin = myObjectBuilder_ReactorDefinition.InventoryFillFactorMin;
		InventoryFillFactorMax = myObjectBuilder_ReactorDefinition.InventoryFillFactorMax;
		FuelPullAmountFromConveyorInMinutes = myObjectBuilder_ReactorDefinition.FuelPullAmountFromConveyorInMinutes;
		InventoryConstraintIcon = myObjectBuilder_ReactorDefinition.InventoryConstraintIcon;
		List<MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo> list = myObjectBuilder_ReactorDefinition.FuelInfos;
		if (myObjectBuilder_ReactorDefinition.FuelId.HasValue)
		{
			list = new List<MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo>(list)
			{
				new MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo
				{
					Ratio = 1f,
					Id = myObjectBuilder_ReactorDefinition.FuelId.Value
				}
			};
		}
		string text = string.Empty;
		FuelInfos = new FuelInfo[list.Count];
		for (int i = 0; i < list.Count; i++)
		{
			MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo fuelInfo = list[i];
			FuelInfos[i] = new FuelInfo(fuelInfo, this);
			if (text.Length > 0)
			{
				text += ", ";
			}
			text += FuelInfos[i].FuelDefinition?.DisplayNameText;
		}
		if (string.IsNullOrEmpty(text))
		{
			text = string.Format(MyTexts.GetString(MySpaceTexts.ToolTipItemFilter_GenericProductionBlockInput), DisplayNameText);
		}
		InventoryConstraint = new MyInventoryConstraint(text, InventoryConstraintIcon);
		for (int j = 0; j < list.Count; j++)
		{
			MyObjectBuilder_FueledPowerProducerDefinition.FuelInfo fuelInfo2 = list[j];
			InventoryConstraint.Add(fuelInfo2.Id);
		}
	}
}
