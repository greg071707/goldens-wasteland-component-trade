using EmptyKeys.UserInterface.Mvvm;
using Sandbox.Engine.Utils;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Screens.ViewModels;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using SpaceEngineers.Game.GUI;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.Entity.UseObject;
using VRage.Game.ModAPI;
using VRage.Input;
using VRage.ModAPI;
using VRage.Utils;
using VRageRender.Import;

namespace SpaceEngineers.Game.Entities.UseObjects;

[MyUseObject("farmplot")]
public class MyUseObjectFarmPlot : MyUseObjectBase
{
	private readonly MyEntity m_entity;

	public override UseActionEnum SupportedActions => UseActionEnum.Manipulate | UseActionEnum.OpenTerminal | UseActionEnum.Harvest | UseActionEnum.Plant;

	public override UseActionEnum PrimaryAction => UseActionEnum.Harvest;

	public override UseActionEnum SecondaryAction => UseActionEnum.OpenTerminal;

	public override bool ShouldUpdateTooltips => true;

	public MyUseObjectFarmPlot(IMyEntity owner, string dummyName, MyModelDummy dummyData, uint key)
		: base(owner, dummyData)
	{
		m_entity = owner as MyEntity;
	}

	public override void Use(UseActionEnum actionEnum, IMyEntity user)
	{
		if (!(user is MyCharacter myCharacter) || !(Owner is MyFunctionalBlock myFunctionalBlock) || !m_entity.Components.TryGet<Sandbox.ModAPI.Ingame.IMyFarmPlotLogic>(out var component))
		{
			return;
		}
		IMyFarmPlotLogicViewModel myFarmPlotLogicViewModel = (IMyFarmPlotLogicViewModel)component;
		if (!myFunctionalBlock.GetUserRelationToOwner(myCharacter.ControllerInfo.ControllingIdentityId).IsFriendly() && !MySession.Static.AdminSettings.HasFlag(AdminSettingsEnum.UseTerminals))
		{
			if (myCharacter.ControllerInfo.IsLocallyHumanControlled())
			{
				MyHud.Notifications.Add(MyNotificationSingletons.AccessDenied);
			}
			return;
		}
		if (!myFunctionalBlock.IsFunctional)
		{
			MyHudNotification myHudNotification = new MyHudNotification(MySpaceTexts.Notification_ControllableBlockIsDamaged, 2500, "Red");
			myHudNotification.SetTextFormatArguments(myFunctionalBlock.DefinitionDisplayNameText);
			MyHud.Notifications.Add(myHudNotification);
			return;
		}
		bool flag = MyControllerHelper.IsControl(MySession.Static.ControlledEntity?.ControlContext ?? MySpaceBindingCreator.CX_BASE, MyControlsSpace.USE);
		if (actionEnum == PrimaryAction)
		{
			actionEnum = (flag ? UseActionEnum.Manipulate : (myCharacter.EquippedSeedItemId.HasValue ? UseActionEnum.Plant : ((!component.IsHarvestable) ? UseActionEnum.Manipulate : UseActionEnum.Harvest)));
		}
		switch (actionEnum)
		{
		case UseActionEnum.Manipulate:
		{
			IMyGuiScreenFactoryService service = ServiceManager.Instance.GetService<IMyGuiScreenFactoryService>();
			if (service != null && !service.IsAnyScreenOpen)
			{
				service.IsAnyScreenOpen = true;
				MyPlantManagementViewModel myPlantManagementViewModel = new MyPlantManagementViewModel(myCharacter.GetInventory(), myFarmPlotLogicViewModel);
				MyGuiScreenPlantManagement myGuiScreenPlantManagement = MyGuiSandbox.CreateScreen<MyGuiScreenPlantManagement>(new object[1] { myPlantManagementViewModel });
				myGuiScreenPlantManagement.Closed += Screen_Closed;
				MyGuiSandbox.AddScreen(myGuiScreenPlantManagement);
			}
			break;
		}
		case UseActionEnum.Harvest:
			if (myFarmPlotLogicViewModel.IsHarvestable)
			{
				myFarmPlotLogicViewModel.RequestHarvest(removeDeadPlant: true);
			}
			break;
		case UseActionEnum.Plant:
			if (myCharacter.EquippedSeedItemId.HasValue && !myFarmPlotLogicViewModel.IsPlantPlanted)
			{
				myFarmPlotLogicViewModel.RequestPlantSeed(myCharacter.EquippedSeedItemId.Value);
			}
			break;
		default:
			MyGuiScreenTerminal.Show(MyTerminalPageEnum.ControlPanel, myCharacter, m_entity);
			break;
		}
	}

	public override MyActionDescription GetActionInfo(UseActionEnum actionEnum)
	{
		string text = ((m_entity is MyCubeBlock myCubeBlock) ? myCubeBlock.DefinitionDisplayNameText : m_entity.DisplayNameText);
		IMyControllableEntity controlledEntity = MySession.Static.ControlledEntity;
		MyStringId context = controlledEntity?.ControlContext ?? MySpaceBindingCreator.CX_BASE;
		MyCharacter myCharacter = controlledEntity as MyCharacter;
		m_entity.Components.TryGet<Sandbox.ModAPI.IMyFarmPlotLogic>(out var component);
		switch (actionEnum)
		{
		case UseActionEnum.Manipulate:
			return new MyActionDescription
			{
				Text = MySpaceTexts.NotificationHintPressToOpenPlantManagement,
				FormatParams = new object[2]
				{
					string.Concat("[", MyInput.Static.GetGameControl(MyControlsSpace.USE), "]"),
					text
				},
				IsTextControlHint = true,
				JoystickText = MySpaceTexts.NotificationHintPressToOpenPlantManagement,
				JoystickFormatParams = new object[2]
				{
					MyControllerHelper.GetCodeForControl(context, MyControlsSpace.USE),
					text
				},
				ShowForGamepad = true
			};
		case UseActionEnum.Harvest:
			if (component != null && component.IsHarvestable && (myCharacter == null || !myCharacter.EquippedSeedItemId.HasValue))
			{
				return new MyActionDescription
				{
					Text = MySpaceTexts.NotificationHintPressToHarvest,
					FormatParams = new object[2]
					{
						string.Concat("[", MyInput.Static.GetGameControl(MyControlsSpace.PRIMARY_TOOL_ACTION), "]"),
						text
					},
					IsTextControlHint = true,
					JoystickText = MySpaceTexts.NotificationHintPressToHarvest,
					JoystickFormatParams = new object[2]
					{
						MyControllerHelper.GetCodeForControl(MySpaceBindingCreator.AX_TOOLS, MyControlsSpace.PRIMARY_TOOL_ACTION),
						text
					},
					ShowForGamepad = true
				};
			}
			return default;
		case UseActionEnum.Plant:
			if (myCharacter != null && myCharacter.EquippedSeedItemId.HasValue && component != null)
			{
				if (component.IsPlantPlanted)
				{
					return new MyActionDescription
					{
						Text = MySpaceTexts.NotificationFarmPlotOccupied,
						FormatParams = new object[1] { text },
						IsTextControlHint = true,
						JoystickText = MySpaceTexts.NotificationFarmPlotOccupied,
						JoystickFormatParams = new object[1] { text },
						ShowForGamepad = true
					};
				}
				return new MyActionDescription
				{
					Text = MySpaceTexts.NotificationHintPressToPlant,
					FormatParams = new object[2]
					{
						string.Concat("[", MyInput.Static.GetGameControl(MyControlsSpace.PRIMARY_TOOL_ACTION), "]"),
						text
					},
					IsTextControlHint = true,
					JoystickText = MySpaceTexts.NotificationHintPressToPlant,
					JoystickFormatParams = new object[2]
					{
						MyControllerHelper.GetCodeForControl(MySpaceBindingCreator.AX_TOOLS, MyControlsSpace.PRIMARY_TOOL_ACTION),
						text
					},
					ShowForGamepad = true
				};
			}
			return default;
		default:
			return new MyActionDescription
			{
				Text = MySpaceTexts.NotificationHintPressToOpenTerminal,
				FormatParams = new object[2]
				{
					string.Concat("[", MyInput.Static.GetGameControl(MyControlsSpace.TERMINAL), "]"),
					text
				},
				IsTextControlHint = true,
				JoystickText = MySpaceTexts.NotificationHintPressToOpenTerminal,
				JoystickFormatParams = new object[2]
				{
					MyControllerHelper.GetCodeForControl(context, MyControlsSpace.TERMINAL),
					text
				},
				ShowForGamepad = true
			};
		}
	}

	private void Screen_Closed(MyGuiScreenBase screen, bool isUnloading)
	{
		screen.Closed -= Screen_Closed;
		IMyGuiScreenFactoryService service = ServiceManager.Instance.GetService<IMyGuiScreenFactoryService>();
		if (service != null)
		{
			service.IsAnyScreenOpen = false;
		}
	}
}
