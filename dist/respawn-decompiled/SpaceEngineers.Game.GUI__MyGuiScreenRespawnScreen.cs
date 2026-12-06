using EmptyKeys.UserInterface.Controls;
using EmptyKeys.UserInterface.Generated;
using Sandbox;
using Sandbox.Game.Screens.ViewModels;
using VRage.Input;
using VRage.Utils;

namespace SpaceEngineers.Game.GUI;

public class MyGuiScreenRespawnScreen : MyGuiScreenMvvmBase
{
	public MyGuiScreenRespawnScreen(MyRespawnScreenViewModel viewModel)
		: base(viewModel)
	{
		MyLog.Default.WriteLine("MyRespawnScreenViewModel OPEN");
	}

	public override string GetFriendlyName()
	{
		return "MyGuiScreenRespawnScreen";
	}

	public override UIRoot CreateView()
	{
		_ = MyInput.Static.IsJoystickLastUsed;
		return new RespawnScreen(MySandboxGame.ScreenSize.X, MySandboxGame.ScreenSize.Y);
	}

	public override bool CloseScreen(bool isUnloading = false)
	{
		MyLog.Default.WriteLine("MyGuiScreenRespawnScreen CLOSE");
		return base.CloseScreen(isUnloading);
	}
}
