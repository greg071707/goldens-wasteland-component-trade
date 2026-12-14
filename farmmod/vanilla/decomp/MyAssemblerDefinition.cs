using Sandbox.Common.ObjectBuilders.Definitions;
using VRage.Game;
using VRage.Game.Definitions;
using VRage.Network;

namespace Sandbox.Definitions;

[MyDefinitionType(typeof(MyObjectBuilder_AssemblerDefinition), null)]
public class MyAssemblerDefinition : MyProductionBlockDefinition
{
	private class Sandbox_Definitions_MyAssemblerDefinition<>Actor : IActivator, IActivator<MyAssemblerDefinition>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyAssemblerDefinition();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyAssemblerDefinition CreateInstance()
		{
			return new MyAssemblerDefinition();
		}

		MyAssemblerDefinition IActivator<MyAssemblerDefinition>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	/// <summary>
	/// Assembly speed multiplier
	/// </summary>,
	private float m_assemblySpeed;

	public bool EnableDisassembly = true;

	public bool EnableCooperativeMode = true;

	public bool IgnoreEfficiencyMultiplier;

	public float AssemblySpeed => m_assemblySpeed;

	protected override void Init(MyObjectBuilder_DefinitionBase builder)
	{
		base.Init(builder);
		MyObjectBuilder_AssemblerDefinition myObjectBuilder_AssemblerDefinition = builder as MyObjectBuilder_AssemblerDefinition;
		m_assemblySpeed = myObjectBuilder_AssemblerDefinition.AssemblySpeed;
		IgnoreEfficiencyMultiplier = myObjectBuilder_AssemblerDefinition.IgnoreEfficiencyMultiplier;
		EnableDisassembly = myObjectBuilder_AssemblerDefinition.EnableDisassembly;
		EnableCooperativeMode = myObjectBuilder_AssemblerDefinition.EnableCooperativeMode;
	}

	protected override void InitializeLegacyBlueprintClasses(MyObjectBuilder_ProductionBlockDefinition ob)
	{
		ob.BlueprintClasses = new string[4] { "LargeBlocks", "SmallBlocks", "Components", "Tools" };
	}
}
