using EmptyKeys.UserInterface.Input;

namespace Sandbox.Game.Screens.ViewModels;

public class MyRespawnScreenViewModel : MyViewModelBase
{
	private ICommand m_closeScreenCommand;

	private float m_width = 400f;

	private float m_height = 400f;

	public float Width
	{
		get
		{
			return m_width;
		}
		set
		{
			SetProperty(ref m_width, value, "Width");
		}
	}

	public float Height
	{
		get
		{
			return m_height;
		}
		set
		{
			SetProperty(ref m_height, value, "Height");
		}
	}

	public ICommand CloseScreenCommand
	{
		get
		{
			return m_closeScreenCommand;
		}
		set
		{
			SetProperty(ref m_closeScreenCommand, value, "CloseScreenCommand");
		}
	}

	public MyRespawnScreenViewModel()
	{
		CloseScreenCommand = new RelayCommand(OnExit);
	}

	public override void OnScreenClosed()
	{
		OnExit(this);
		base.OnScreenClosed();
	}
}
