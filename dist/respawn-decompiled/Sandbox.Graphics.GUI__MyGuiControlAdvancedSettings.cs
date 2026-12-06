using System;
using System.Text;
using Sandbox.Engine.Utils;
using Sandbox.Game;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Localization;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders.Campaign;
using VRage.GameServices;
using VRage.Library.Utils;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Graphics.GUI;

public class MyGuiControlAdvancedSettings : MyGuiControlParent
{
	public enum AsteroidAmountEnum
	{
		None = 0,
		Normal = 4,
		More = 7,
		Many = 16,
		ProceduralLowest = -5,
		ProceduralLow = -1,
		ProceduralNormal = -2,
		ProceduralHigh = -3,
		ProceduralNone = -4
	}

	public enum MyFloraDensityEnum
	{
		NONE = 0,
		LOW = 10,
		MEDIUM = 20,
		HIGH = 30,
		EXTREME = 40
	}

	public enum MySolarRadiationIntensity
	{
		DISABLED = 0,
		LIGHT = 5,
		MEDIUM = 10,
		HEAVY = 20
	}

	public enum MyReputationDecayRate
	{
		DISABLED = 0,
		SLOW = 25,
		MODERATE = 50,
		FAST = 100
	}

	public enum MyFoodConsumptionRate
	{
		DISABLED = 0,
		SLOW = 25,
		MODERATE = 50,
		FAST = 100
	}

	public enum MyRetrievalTimeRate
	{
		DISABLED = 0,
		SLOW = 200,
		MODERATE = 100,
		FAST = 50
	}

	public enum MySoundModeEnum
	{
		Arcade,
		Realistic
	}

	public enum MyWorldSizeEnum
	{
		TEN_KM,
		TWENTY_KM,
		FIFTY_KM,
		HUNDRED_KM,
		UNLIMITED,
		CUSTOM
	}

	public enum MyViewDistanceEnum
	{
		CUSTOM = 0,
		FIVE_KM = 5000,
		SEVEN_KM = 7000,
		TEN_KM = 10000,
		FIFTEEN_KM = 15000,
		TWENTY_KM = 20000,
		THIRTY_KM = 30000,
		FORTY_KM = 40000,
		FIFTY_KM = 50000
	}

	public MyGuiControlSlider OptimalSpawnDistanceSlider;

	public const int MIN_DAY_TIME_MINUTES = 1;

	public const int MAX_DAY_TIME_MINUTES = 1440;

	public static readonly float MIN_SAFE_TIME_FOR_SUN = 0.4668752f;

	private static readonly float m_lineHeight = 0.003f;

	private static readonly float m_comboboxXOffset = -0.0005f;

	private static readonly float m_comboboxXSizeOffset = 0.0025f;

	private static readonly float m_checkboxXOffset = -0.002f;

	private static readonly float m_sliderXOffset = -0.001f;

	private static readonly float m_checkboxLineOffset = -0.01f;

	private static readonly float m_maxLabelWidth = 0.22f;

	private static readonly float m_sliderXSizeOffsetForCustomLabel = 0.04f;

	private static readonly float m_checkboxSector3XOffset = 0.015f;

	private static readonly int m_minFloatingObjects = 16;

	private static readonly int m_maxFloatingObjects = 56;

	private static readonly int m_maxFloatingObjectsExperimental = 1024;

	private static readonly int m_minNpcObjects = 16;

	private static readonly int m_maxNpcObjects = 32;

	private static readonly int m_maxNpcObjectsExperimental = 512;

	private static readonly int m_maxgridSize = 50000;

	private static readonly int m_maxBlocksPerPlayer = 100000;

	private static readonly int m_maxTotalPcu = 100000;

	private static readonly int m_maxTotalPcuExperimental = 1000000;

	private static readonly int m_optimalSpawnDistanceMaxValue = 25000;

	private static readonly int m_maxOfflineBroadcastDistance = 20000;

	private static readonly Vector2 m_parentSize = new Vector2(0.65f, 0f);

	private Vector2 m_currentPosition = Vector2.Zero;

	private Vector2 m_defaultStartingPosition = Vector2.Zero;

	private MyGuiControlCheckbox m_copypasteCheckbox;

	private MyGuiControlCheckbox m_dropsCheckbox;

	private MyGuiControlSlider m_sunDurationSlider;

	private MyGuiControlSlider m_maxShipSizeSlider;

	private MyGuiControlSlider m_maxBlocksPerPlayerSlider;

	private MyGuiControlSlider m_totalPcuSlider;

	private MyObjectBuilder_Campaign m_campaignObjectBuilder;

	private MyObjectBuilder_SessionSettings m_settings;

	private MyGuiControlSeparatorList m_separatorList;

	private MyGuiControlParent m_mainSettingsParent;

	private readonly MyWorkshopItem m_workshopItem;

	private StringBuilder m_tempBuilder = new StringBuilder();

	private MyGuiControlCombobox m_foodComboBox;

	private MyGuiControlCheckbox m_survivalBuffsCheckbox;

	private MyGuiControlCheckbox m_reducedStats;

	private MyGuiControlCheckbox m_airtightnessCheckbox;

	private MyGuiControlCheckbox m_spacesuitRespawnCheckbox;

	private MyGuiControlCheckbox m_radiationFeatureCheckbox;

	private MyGuiControlCombobox m_solarRadiationDropdown;

	private MyGuiControlCombobox m_reputationDecayDropdown;

	private MyGuiControlCombobox m_retrievalRateDropdown;

	private int m_customWorldSize;

	private MyGameModeEnum m_mode;

	private bool IsScenarioOrWorkshopItem
	{
		get
		{
			if (m_campaignObjectBuilder == null)
			{
				return m_workshopItem != null;
			}
			return true;
		}
	}

	public event Action OnOnlineModeSelect;

	public MyGuiControlAdvancedSettings(MyObjectBuilder_Campaign campaignObjectBuilder, MyWorkshopItem workshopItem, ref MyObjectBuilder_SessionSettings settings, MyGameModeEnum mode, MyGuiControlParent mainSettingsParent, ref Vector2 currentPosition)
	{
		m_campaignObjectBuilder = campaignObjectBuilder;
		m_workshopItem = workshopItem;
		m_settings = settings;
		m_mode = mode;
		m_mainSettingsParent = mainSettingsParent;
		m_currentPosition = currentPosition;
		m_mainSettingsParent.UseRealSizeForDrawScissors = true;
		m_separatorList = new MyGuiControlSeparatorList();
		m_mainSettingsParent.Controls.Add(m_separatorList);
		m_defaultStartingPosition = m_currentPosition;
		m_currentPosition.Y += 0.025f;
		RecreateControls();
		currentPosition = m_currentPosition;
	}

	public MyGuiControlAdvancedSettings(MyObjectBuilder_SessionSettings settings, MyGameModeEnum mode, MyGuiControlParent mainSettingsParent)
	{
		m_settings = settings;
		m_mode = mode;
		m_mainSettingsParent = mainSettingsParent;
		m_currentPosition = Vector2.Zero;
		m_defaultStartingPosition = Vector2.Zero;
		m_mainSettingsParent.UseRealSizeForDrawScissors = true;
		m_separatorList = new MyGuiControlSeparatorList();
		m_mainSettingsParent.Controls.Add(m_separatorList);
		m_currentPosition.Y += 0.025f;
		RecreateControls();
		m_mainSettingsParent.Size = new Vector2(m_mainSettingsParent.Size.X, m_currentPosition.Y);
		foreach (MyGuiControlBase control in m_mainSettingsParent.Controls)
		{
			control.PositionX -= m_mainSettingsParent.Size.X / 2f + 0.0125f;
			control.PositionY -= m_mainSettingsParent.Size.Y / 2f;
		}
	}

	private void RecreateControls()
	{
		AddCaption(MyCommonTexts.CustomizeScenario_GlobalMultipliers);
		AddGlobalMultipliersGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_Environment);
		AddEnvironmentGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_Survival);
		AddSurvivalGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_EncountersAndNPCs);
		AddNPCGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_CombatAndPvP);
		AddCombatGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_Misc);
		AddMiscGroup();
		AddCaption(MyCommonTexts.CustomizeScenario_ExperimentalSettings);
		AddExperimentalGroup();
		RefreshModeDependentControls();
		RefreshAirtightnessDependentControls();
		RefreshRadiationDependentControls();
	}

	private void AddGlobalMultipliersGroup()
	{
		CreateAssemblerEfficiencyCbBox();
		CreateRefinerySpeedCbBox();
		CreateBlocksInventorySizeCbBox();
		CreateCharacterInventoryCbBox();
		CreateGrindingSpeedCbBox();
		CreateWeldingSpeedCbBox();
		CreateViewDistanceCbBox();
		CreateMaxObjectsSlider();
		CreateMaxBlocksPerPlayerSlider();
		CreateMaxShipSizeSlider();
	}

	private void AddEnvironmentGroup()
	{
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableLightningDamage, MySpaceTexts.ToolTipWorldSettingsEnableLightningDamage, null, customOnly: true, m_settings.WeatherLightingDamage, (MyGuiControlCheckbox x) =>
		{
			m_settings.WeatherLightingDamage = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "WeatherLightingDamage");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableWeatherSystem, MySpaceTexts.ToolTipWorldSettingsEnableWeatherSystem, null, customOnly: true, m_settings.WeatherSystem, (MyGuiControlCheckbox x) =>
		{
			m_settings.WeatherSystem = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "WeatherSystem");
		m_radiationFeatureCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableRadiation, MySpaceTexts.ToolTipWorldSettingsEnableRadiation, null, customOnly: true, m_settings.EnableRadiation, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableRadiation = x.IsChecked;
			RefreshRadiationDependentControls();
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableRadiation");
		CreateDayDurationSlider();
		CreateAsteroidAmountCbBox();
		CreateEnvironmentHostilityCbBox();
		CreateLimitWorldSizeCbBox();
		CreateSoundModeCbBox();
		CreateSolarRadiationIntensityDropdown();
	}

	private void AddSurvivalGroup()
	{
		CreateCheckbox(MySpaceTexts.WorldSettings_AutoHealing, MySpaceTexts.ToolTipWorldSettingsAutoHealing, ((int)(MySpaceStatEffect.MAX_REGEN_HEALTH_RATIO * 100f)).ToString(), customOnly: true, m_settings.AutoHealing, (MyGuiControlCheckbox x) =>
		{
			m_settings.AutoHealing = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "AutoHealing");
		CreateCheckbox(MySpaceTexts.WorldSettings_RespawnShipDelete, MySpaceTexts.TooltipWorldSettingsRespawnShipDelete, null, customOnly: true, m_settings.RespawnShipDelete, (MyGuiControlCheckbox x) =>
		{
			m_settings.RespawnShipDelete = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "RespawnShipDelete");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableAutorespawn, MySpaceTexts.ToolTipWorldSettingsAutorespawn, null, customOnly: true, m_settings.EnableAutorespawn, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableAutorespawn = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableAutorespawn");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableJetpack, MySpaceTexts.ToolTipWorldSettings_EnableJetpack, null, customOnly: true, m_settings.EnableJetpack, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableJetpack = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableJetpack");
		CreateCheckbox(MySpaceTexts.World_Settings_EnableOxygen, MySpaceTexts.ToolTipWorldSettings_EnableOxygen, null, customOnly: true, m_settings.EnableOxygen, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableOxygen = x.IsChecked;
			if (m_settings.EnableOxygen && m_settings.VoxelGeneratorVersion < 1)
			{
				m_settings.VoxelGeneratorVersion = 1;
			}
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableOxygen");
		m_airtightnessCheckbox = CreateCheckbox(MySpaceTexts.World_Settings_EnableOxygenPressurization, MySpaceTexts.ToolTipWorldSettings_EnableOxygenPressurization, null, customOnly: true, m_settings.EnableOxygenPressurization, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableOxygenPressurization = x.IsChecked;
			RefreshAirtightnessDependentControls();
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableOxygenPressurization");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableResearch, MySpaceTexts.ToolTipWorldSettings_EnableResearch, null, customOnly: true, m_settings.EnableResearch, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableResearch = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableResearch");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableRespawnShips, MySpaceTexts.ToolTipWorldSettings_EnableRespawnShips, null, customOnly: true, m_settings.EnableRespawnShips, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableRespawnShips = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableRespawnShips");
		m_spacesuitRespawnCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableSpaceSuitRespawn, MySpaceTexts.ToolTipWorldSettingsEnableSpaceSuitRespawn, null, customOnly: true, m_settings.EnableSpaceSuitRespawn, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSpaceSuitRespawn = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableSpaceSuitRespawn");
		CreateCheckbox(MySpaceTexts.WorldSettings_SpawnWithTools, MySpaceTexts.ToolTipWorldSettings_SpawnWithTools, null, customOnly: true, m_settings.SpawnWithTools, (MyGuiControlCheckbox x) =>
		{
			m_settings.SpawnWithTools = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "SpawnWithTools");
		CreateOptimalSpawnDistanceSlider();
		CreateShipCooldownCbBox();
		CreateFoodConsumptionRateDropdown();
		m_survivalBuffsCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableSurvivalBuffs, MySpaceTexts.WorldSettings_EnableSurvivalBuffs_Tooltip, null, customOnly: true, m_settings.EnableSurvivalBuffs, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSurvivalBuffs = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "EnableSurvivalBuffs");
		m_reducedStats = CreateCheckbox(MySpaceTexts.WorldSettings_EnableReducedStats, MySpaceTexts.ToolTipWorldSettingsEnableReducedStats, null, customOnly: true, m_settings.EnableReducedStatsOnRespawn, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableReducedStatsOnRespawn = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "EnableReducedStatsOnRespawn");
	}

	private void AddNPCGroup()
	{
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableCargoShips, MySpaceTexts.ToolTipWorldSettings_CargoShipsEnabled, null, customOnly: true, m_settings.CargoShipsEnabled, (MyGuiControlCheckbox x) =>
		{
			m_settings.CargoShipsEnabled = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "CargoShipsEnabled");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableDrones, MySpaceTexts.ToolTipWorldSettings_EnableDrones, null, customOnly: true, m_settings.EnableDrones, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableDrones = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableDrones");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableEconomy, MySpaceTexts.ToolTipWorldSettingsEconomy, null, customOnly: true, m_settings.EnableEconomy, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableEconomy = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableEconomy");
		CreateCheckbox(MySpaceTexts.WorldSettings_Encounters, MySpaceTexts.ToolTipWorldSettings_EnableEncounters, null, customOnly: true, m_settings.EnableEncounters, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableEncounters = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableEncounters");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnablePlanetaryEncounters, MySpaceTexts.ToolTipWorldSettings_EnablePlanetaryEncounters, null, customOnly: true, m_settings.EnablePlanetaryEncounters, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnablePlanetaryEncounters = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnablePlanetaryEncounters");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableWolfs, MySpaceTexts.ToolTipWorldSettings_EnableWolfs, null, customOnly: true, m_settings.EnableWolfs, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableWolfs = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableWolfs");
		bool flag = MyFakes.ENABLE_PROGRAMMABLE_BLOCK && !MyPlatformGameSettings.CONSOLE_COMPATIBLE;
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableSpiders, MySpaceTexts.ToolTipWorldSettings_EnableSpiders, null, customOnly: true, m_settings.EnableSpiders, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSpiders = x.IsChecked;
		}, !flag, experimentalForEnabled: false, experimentalForDisabled: false, "EnableSpiders");
		if (flag)
		{
			m_dropsCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableContainerDrops, MySpaceTexts.ToolTipWorldSettings_EnableContainerDrops, null, customOnly: true, m_settings.EnableContainerDrops, (MyGuiControlCheckbox x) =>
			{
				m_settings.EnableContainerDrops = x.IsChecked;
			}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableContainerDrops");
		}
		CreateAnimalNpcSlider();
		CreateGlobalEncounterCapSlider();
		CreateEncounterAmountCbBox();
		CreateReputationDecayDropdown();
	}

	private void AddCombatGroup()
	{
		CreateCheckbox(MySpaceTexts.WorldSettings_DestructibleBlocks, MySpaceTexts.ToolTipWorldSettingsDestructibleBlocks, null, customOnly: true, m_settings.DestructibleBlocks, (MyGuiControlCheckbox x) =>
		{
			m_settings.DestructibleBlocks = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "DestructibleBlocks");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableGamepadAimAssist, MySpaceTexts.ToolTipWorldSettingsEnableGamepadAimAssist, null, customOnly: true, m_settings.EnableGamepadAimAssist, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableGamepadAimAssist = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableGamepadAimAssist");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableBountyContracts, MySpaceTexts.ToolTipWorldSettingsBountyContracts, null, customOnly: true, m_settings.EnableBountyContracts, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableBountyContracts = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableBountyContracts");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableTurretFriendlyDamage, MySpaceTexts.TooltipWorldSettings_EnableTurretFriendlyDamage, null, customOnly: true, m_settings.EnableFriendlyFire, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableFriendlyFire = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableFriendlyFire");
		CreateCheckbox(MySpaceTexts.WorldSettings_AllowDampeningToHostileGrids, MySpaceTexts.ToolTipWorldSettings_AllowDampeningToHostileGrids, null, customOnly: true, m_settings.AllowDampeningToHostileGrids, (MyGuiControlCheckbox x) =>
		{
			m_settings.AllowDampeningToHostileGrids = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "AllowDampeningToHostileGrids");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableJumpSignatures, MySpaceTexts.ToolTipWorldSettings_EnableJumpSignatures, null, customOnly: true, m_settings.EnableJumpSignatures, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableJumpSignatures = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableJumpSignatures");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableWeapons, MySpaceTexts.ToolTipWorldSettingsWeapons, null, customOnly: true, m_settings.WeaponsEnabled, (MyGuiControlCheckbox x) =>
		{
			m_settings.WeaponsEnabled = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "WeaponsEnabled");
	}

	private void AddMiscGroup()
	{
		CreateMaxOfflineBroadcastDistanceSlider();
		CreateRetrievalTimeMultiplierDropdown();
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableSpectator, MySpaceTexts.ToolTipWorldSettingsEnableSpectator, null, customOnly: true, m_settings.EnableSpectator, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSpectator = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableSpectator");
		m_copypasteCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableCopyPaste, MySpaceTexts.ToolTipWorldSettingsEnableCopyPaste, null, customOnly: true, m_settings.EnableCopyPaste, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableCopyPaste = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableCopyPaste");
		CreateCheckbox(MySpaceTexts.WorldSettings_ShowPlayerNamesOnHud, MySpaceTexts.ToolTipWorldSettingsShowPlayerNamesOnHud, null, customOnly: true, m_settings.ShowPlayerNamesOnHud, (MyGuiControlCheckbox x) =>
		{
			m_settings.ShowPlayerNamesOnHud = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "ShowPlayerNamesOnHud");
		CreateCheckbox(MySpaceTexts.WorldSettings_ThrusterDamage, MySpaceTexts.ToolTipWorldSettingsThrusterDamage, null, customOnly: true, m_settings.ThrusterDamage, (MyGuiControlCheckbox x) =>
		{
			m_settings.ThrusterDamage = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "ThrusterDamage");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableToolShake, MySpaceTexts.ToolTipWorldSettings_ToolShake, null, customOnly: true, m_settings.EnableToolShake, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableToolShake = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableToolShake");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableVoxelHand, MySpaceTexts.ToolTipWorldSettings_VoxelHand, null, customOnly: true, m_settings.EnableVoxelHand, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableVoxelHand = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableVoxelHand");
		CreateCheckbox(MySpaceTexts.WorldSettings_Enable3rdPersonCamera, MySpaceTexts.ToolTipWorldSettings_Enable3rdPersonCamera, null, customOnly: true, m_settings.Enable3rdPersonView, (MyGuiControlCheckbox x) =>
		{
			m_settings.Enable3rdPersonView = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "Enable3rdPersonView");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableConvertToStation, MySpaceTexts.ToolTipWorldSettings_EnableConvertToStation, null, customOnly: true, m_settings.EnableConvertToStation, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableConvertToStation = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableConvertToStation");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableVoxelDestruction, MySpaceTexts.ToolTipWorldSettings_EnableVoxelDestruction, null, customOnly: true, m_settings.EnableVoxelDestruction, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableVoxelDestruction = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableVoxelDestruction");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableRemoteBlockRemoval, MySpaceTexts.ToolTipWorldSettings_EnableRemoteBlockRemoval, null, customOnly: true, m_settings.EnableRemoteBlockRemoval, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableRemoteBlockRemoval = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "EnableRemoteBlockRemoval");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableScrapDrops, MySpaceTexts.ToolTipWorldSettingsEnableScrapDrops, null, customOnly: true, m_settings.ScrapEnabled, (MyGuiControlCheckbox x) =>
		{
			m_settings.ScrapEnabled = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "ScrapEnabled");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableTemporaryContainers, MySpaceTexts.ToolTipWorldSettings_EnableTemporaryContainers, null, customOnly: true, m_settings.TemporaryContainers, (MyGuiControlCheckbox x) =>
		{
			m_settings.TemporaryContainers = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "TemporaryContainers");
		CreateCheckbox(MySpaceTexts.WorldSettings_AllowGravityDrives, MySpaceTexts.ToolTipWorldSettings_AllowGravityDrives, null, customOnly: true, m_settings.AllowGravityDrives, (MyGuiControlCheckbox x) =>
		{
			m_settings.AllowGravityDrives = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: false, "AllowGravityDrives");
		CreateCheckbox(MySpaceTexts.WorldSettings_GridStorageAllowsInventory, MySpaceTexts.ToolTipWorldSettings_GridStorageAllowsInventory, null, customOnly: true, m_settings.GridStorageAllowsInventory, (MyGuiControlCheckbox x) =>
		{
			m_settings.GridStorageAllowsInventory = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "GridStorageAllowsInventory");
	}

	private void AddExperimentalGroup()
	{
		if (MyFakes.ENABLE_PROGRAMMABLE_BLOCK && !MyPlatformGameSettings.CONSOLE_COMPATIBLE)
		{
			CreateCheckbox(MySpaceTexts.WorldSettings_EnableIngameScripts, MySpaceTexts.ToolTipWorldSettings_EnableIngameScripts, null, customOnly: true, m_settings.EnableIngameScripts, (MyGuiControlCheckbox x) =>
			{
				m_settings.EnableIngameScripts = x.IsChecked;
			}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableIngameScripts");
		}
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableShareInertiaTensor, MySpaceTexts.WorldSettings_EnableShareInertiaTensorTooltip, null, customOnly: true, m_settings.EnableShareInertiaTensor, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableShareInertiaTensor = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableShareInertiaTensor");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableUnsafePistonImpulses, MySpaceTexts.WorldSettings_EnableUnsafePistonImpulsesTooltip, null, customOnly: true, m_settings.EnableUnsafePistonImpulses, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableUnsafePistonImpulses = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableUnsafePistonImpulses");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableUnsafeRotorTorques, MySpaceTexts.WorldSettings_EnableUnsafeRotorTorquesTooltip, null, customOnly: true, m_settings.EnableUnsafeRotorTorques, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableUnsafeRotorTorques = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableUnsafeRotorTorques");
		CreateCheckbox(MySpaceTexts.WorldSettings_StationVoxelSupport, MySpaceTexts.ToolTipWorldSettings_StationVoxelSupport, null, customOnly: true, m_settings.StationVoxelSupport, (MyGuiControlCheckbox x) =>
		{
			m_settings.StationVoxelSupport = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "StationVoxelSupport");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableAdaptiveSimulationQuality, MySpaceTexts.ToolTipWorldSettings_AdaptiveSimulationQuality, null, customOnly: true, m_settings.AdaptiveSimulationQuality, (MyGuiControlCheckbox x) =>
		{
			m_settings.AdaptiveSimulationQuality = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: false, experimentalForDisabled: true, "AdaptiveSimulationQuality");
		CreateCheckbox(MySpaceTexts.WorldSettings_PermanentDeath, MySpaceTexts.ToolTipWorldSettingsPermanentDeath, null, customOnly: true, m_settings.PermanentDeath ?? false, (MyGuiControlCheckbox x) =>
		{
			m_settings.PermanentDeath = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "PermanentDeath");
		CreateCheckbox(MySpaceTexts.WorldSettings_ResetOwnership, MySpaceTexts.ToolTipWorldSettingsResetOwnership, null, customOnly: true, m_settings.ResetOwnership, (MyGuiControlCheckbox x) =>
		{
			m_settings.ResetOwnership = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "ResetOwnership");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableSubGridDamage, MySpaceTexts.TooltipWorldSettings_EnableSubGridDamage, null, customOnly: true, m_settings.EnableSubgridDamage, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSubgridDamage = x.IsChecked;
		}, goToNextLine: false, experimentalForEnabled: true, experimentalForDisabled: false, "EnableSubgridDamage");
		CreateCheckbox(MySpaceTexts.WorldSettings_EnableSupergridding, MySpaceTexts.ToolTipWorldSettingsSupergridding, null, customOnly: true, m_settings.EnableSupergridding, (MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSupergridding = x.IsChecked;
		}, goToNextLine: true, experimentalForEnabled: true, experimentalForDisabled: false, "EnableSupergridding");
		CreateBlockLimitsElements();
	}

	private void CreateMaxOfflineBroadcastDistanceSlider()
	{
		MyGuiControlSlider myGuiControlSlider = MakeSlider(MySpaceTexts.WorldSettings_MaxOfflineBroadcastDistance, 0f, m_maxOfflineBroadcastDistance, m_settings.BroadcastControllerMaxOfflineTransmitDistance, MySpaceTexts.ToolTipWorldSettingsMaxOfflineBroadcastDistance, null, intValues: true, customLabelPosition: true);
		myGuiControlSlider.Name = "BroadcastControllerMaxOfflineTransmitDistance";
		myGuiControlSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(myGuiControlSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider a) =>
		{
			m_settings.BroadcastControllerMaxOfflineTransmitDistance = (short)a.Value;
		}));
	}

	private void CreateOptimalSpawnDistanceSlider()
	{
		OptimalSpawnDistanceSlider = MakeSlider(MySpaceTexts.WorldSettings_OptimalSpawnDistance, 9f, (float)m_optimalSpawnDistanceMaxValue / 100f, m_settings.OptimalSpawnDistance / 100f, MySpaceTexts.ToolTipWorldSettingsOptimalSpawnDistance, null, intValues: true, customLabelPosition: true, customLabelText: true);
		OptimalSpawnDistanceSlider.Name = "OptimalSpawnDistance";
		MyGuiControlSlider optimalSpawnDistanceSlider = OptimalSpawnDistanceSlider;
		optimalSpawnDistanceSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(optimalSpawnDistanceSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider x) =>
		{
			m_settings.OptimalSpawnDistance = (short)x.Value * 100;
			x.Label.Text = ((x.Value == x.MinValue) ? MyTexts.GetString(MyCommonTexts.Disabled) : (x.Value * 100f).ToString());
		}));
		OptimalSpawnDistanceSlider.ValueChanged.InvokeIfNotNull(OptimalSpawnDistanceSlider);
		OnOnlineModeSelect.InvokeIfNotNull();
	}

	private void CreateMaxBlocksPerPlayerSlider()
	{
		m_maxBlocksPerPlayerSlider = MakeSlider(MySpaceTexts.ServerDetails_MaxBlocksPerPlayer, 0f, (float)m_maxBlocksPerPlayer / 100f, (float)m_settings.MaxBlocksPerPlayer / 100f, MySpaceTexts.ToolTipWorldSettingsMaxBlocksPerPlayer, null, intValues: true, customLabelPosition: true, customLabelText: true);
		m_maxBlocksPerPlayerSlider.Name = "MaxBlocksPerPlayer";
		MyGuiControlSlider maxBlocksPerPlayerSlider = m_maxBlocksPerPlayerSlider;
		maxBlocksPerPlayerSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(maxBlocksPerPlayerSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider x) =>
		{
			m_settings.MaxBlocksPerPlayer = (int)(x.Value * 100f);
			m_maxBlocksPerPlayerSlider.Label.Text = ((x.Value == 0f) ? MyTexts.GetString(MyCommonTexts.Disabled) : (x.Value * 100f).ToString());
		}));
		m_maxBlocksPerPlayerSlider.ValueChanged(m_maxBlocksPerPlayerSlider);
	}

	private void CreateMaxShipSizeSlider()
	{
		m_maxShipSizeSlider = MakeSlider(MySpaceTexts.WorldSettings_MaxGridSize, 0f, (float)m_maxgridSize / 100f, (float)m_settings.MaxGridSize / 100f, MySpaceTexts.ToolTipWorldSettingsMaxGridSize, null, intValues: true, customLabelPosition: true, customLabelText: true);
		m_maxShipSizeSlider.Name = "MaxGridSize";
		MyGuiControlSlider maxShipSizeSlider = m_maxShipSizeSlider;
		maxShipSizeSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(maxShipSizeSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider x) =>
		{
			m_settings.MaxGridSize = (int)(x.Value * 100f);
			m_maxShipSizeSlider.Label.Text = ((x.Value == 0f) ? MyTexts.GetString(MyCommonTexts.Disabled) : (x.Value * 100f).ToString());
		}));
		m_maxShipSizeSlider.ValueChanged(m_maxShipSizeSlider);
	}

	private void CreateBlockLimitsElements()
	{
		m_totalPcuSlider = MakeSlider(MySpaceTexts.WorldSettings_TotalPCU, 0f, (float)m_maxTotalPcu / 100f, (float)m_settings.TotalPCU / 100f, MySpaceTexts.ToolTipWorldSettingsTotalPCU, null, intValues: true, customLabelPosition: true, customLabelText: true);
		m_totalPcuSlider.Name = "TotalPCU";
		MyGuiControlSlider totalPcuSlider = m_totalPcuSlider;
		totalPcuSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(totalPcuSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider x) =>
		{
			m_settings.TotalPCU = (int)(x.Value * 100f);
			m_totalPcuSlider.Label.Text = ((x.Value == 0f) ? MyTexts.GetString(MyCommonTexts.Disabled) : (x.Value * 100f).ToString());
		}));
		if (!MyPlatformGameSettings.OFFLINE_TOTAL_PCU_MAX.HasValue)
		{
			MyGuiControlCheckbox myGuiControlCheckbox = CreateCheckbox(MyCommonTexts.WorldSettings_BlockLimits, MyCommonTexts.ToolTipWorldSettingsBlockLimits, 5u.ToString(), customOnly: true, isChecked: false, null, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: true, "BlockLimitsEnabled");
			myGuiControlCheckbox.IsChecked = ((m_settings.OnlineMode == MyOnlineModeEnum.OFFLINE) ? MyPlatformGameSettings.OFFLINE_TOTAL_PCU_MAX : MyPlatformGameSettings.LOBBY_TOTAL_PCU_MAX).HasValue || m_settings.BlockLimitsEnabled != MyBlockLimitsEnabledEnum.NONE;
			myGuiControlCheckbox.IsCheckedChanged = (Action<MyGuiControlCheckbox>)Delegate.Combine(myGuiControlCheckbox.IsCheckedChanged, (Action<MyGuiControlCheckbox>)((MyGuiControlCheckbox x) =>
			{
				m_settings.BlockLimitsEnabled = (x.IsChecked ? MyBlockLimitsEnabledEnum.GLOBALLY : MyBlockLimitsEnabledEnum.NONE);
				if (x.IsChecked)
				{
					m_maxShipSizeSlider.Value = m_maxgridSize;
					m_maxShipSizeSlider.Enabled = !IsScenarioOrWorkshopItem;
					m_maxBlocksPerPlayerSlider.Value = m_maxBlocksPerPlayer;
					m_maxBlocksPerPlayerSlider.Enabled = !IsScenarioOrWorkshopItem;
					m_totalPcuSlider.Value = m_maxTotalPcu;
					m_totalPcuSlider.Enabled = !IsScenarioOrWorkshopItem;
				}
				else
				{
					MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.MessageBoxTextBlockLimitDisableWarning), MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning)));
					m_maxShipSizeSlider.Value = 0f;
					m_maxShipSizeSlider.Enabled = false;
					m_maxBlocksPerPlayerSlider.Value = 0f;
					m_maxBlocksPerPlayerSlider.Enabled = false;
					m_totalPcuSlider.Value = 0f;
					m_totalPcuSlider.Enabled = false;
				}
			}));
			myGuiControlCheckbox.Enabled = MySandboxGame.Config.ExperimentalMode && !IsScenarioOrWorkshopItem;
		}
		m_totalPcuSlider.MinValue = (MyPlatformGameSettings.OFFLINE_TOTAL_PCU_MAX.HasValue ? 100 : 0);
		if (MySandboxGame.Config.ExperimentalMode)
		{
			m_totalPcuSlider.MaxValue = ((float?)MyPlatformGameSettings.OFFLINE_TOTAL_PCU_MAX / 100f) ?? ((float)m_maxTotalPcuExperimental / 100f);
		}
		m_totalPcuSlider.ValueChanged(m_totalPcuSlider);
	}

	private void CreateAnimalNpcSlider()
	{
		MyGuiControlSlider myGuiControlSlider = MakeSlider(MySpaceTexts.TotalBotLimit, m_minNpcObjects, MySandboxGame.Config.ExperimentalMode ? m_maxNpcObjectsExperimental : m_maxNpcObjects, m_settings.TotalBotLimit, MySpaceTexts.ToolTipWorldSettingsTotalBotLimit, null, intValues: true, customLabelPosition: true);
		myGuiControlSlider.Name = "TotalBotLimit";
		myGuiControlSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(myGuiControlSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider a) =>
		{
			m_settings.TotalBotLimit = (short)a.Value;
		}));
	}

	private void CreateMaxObjectsSlider()
	{
		int num = (MySandboxGame.Config.ExperimentalMode ? m_maxFloatingObjectsExperimental : m_maxFloatingObjects);
		if (MyPlatformGameSettings.CONSOLE_COMPATIBLE)
		{
			num = MathHelper.Clamp(num, m_minFloatingObjects, MyPlatformGameSettings.LIMIT_MAX_FLOATING_OBJECTS);
		}
		MyGuiControlSlider myGuiControlSlider = MakeSlider(MySpaceTexts.MaxFloatingObjects, m_minFloatingObjects, num, m_settings.MaxFloatingObjects, MySpaceTexts.ToolTipWorldSettingsMaxFloatingObjects, null, intValues: true, customLabelPosition: true);
		myGuiControlSlider.Name = "MaxFloatingObjects";
		myGuiControlSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(myGuiControlSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider a) =>
		{
			m_settings.MaxFloatingObjects = (short)a.Value;
		}));
	}

	private void CreateDayDurationSlider()
	{
		MyGuiControlCheckbox myGuiControlCheckbox = CreateCheckbox(MySpaceTexts.WorldSettings_EnableSunRotation, MySpaceTexts.ToolTipWorldSettings_EnableSunRotation, 5u.ToString(), customOnly: true, isChecked: false, null, goToNextLine: true, experimentalForEnabled: false, experimentalForDisabled: false, "EnableSunRotation");
		myGuiControlCheckbox.IsChecked = m_settings.EnableSunRotation;
		float num = MIN_SAFE_TIME_FOR_SUN;
		if (MySandboxGame.Config.ExperimentalMode)
		{
			num = 0f;
		}
		m_sunDurationSlider = MakeSlider(MySpaceTexts.SunRotationPeriod, num, 1f, num, MySpaceTexts.ToolTipWorldSettings_DayDuration, null, intValues: false, customLabelPosition: true, customLabelText: true);
		m_sunDurationSlider.Name = "SunRotationIntervalMinutes";
		MyGuiControlSlider sunDurationSlider = m_sunDurationSlider;
		sunDurationSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(sunDurationSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider s) =>
		{
			m_tempBuilder.Clear();
			MyValueFormatter.AppendTimeInBestUnit(MathHelper.Clamp(MathHelper.InterpLog(s.Value, 1f, 1440f), 1f, 1440f) * 60f, m_tempBuilder);
			m_sunDurationSlider.Label.Text = m_tempBuilder.ToString();
			m_settings.SunRotationIntervalMinutes = MathHelper.Clamp(MathHelper.InterpLog(s.Value, 1f, 1440f), 1f, 1440f);
		}));
		m_sunDurationSlider.Value = MathHelper.Clamp(MathHelper.InterpLogInv(m_settings.SunRotationIntervalMinutes, 1f, 1440f), 0f, 1f);
		myGuiControlCheckbox.IsCheckedChanged = (Action<MyGuiControlCheckbox>)Delegate.Combine(myGuiControlCheckbox.IsCheckedChanged, (Action<MyGuiControlCheckbox>)((MyGuiControlCheckbox x) =>
		{
			m_settings.EnableSunRotation = x.IsChecked;
			m_sunDurationSlider.Enabled = x.IsChecked && !IsScenarioOrWorkshopItem;
		}));
		myGuiControlCheckbox.IsCheckedChanged(myGuiControlCheckbox);
	}

	private void CreateCharacterInventoryCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_CharactersInventorySize, MySpaceTexts.ToolTipWorldSettings_InventorySize);
		myGuiControlCombobox.Name = "InventorySizeMultiplier";
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_Realistic_x3);
		myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_Realistic_x5);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic_x10);
		myGuiControlCombobox.SelectItemByKey((int)m_settings.InventorySizeMultiplier);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.InventorySizeMultiplier = x.GetSelectedKey();
		}));
	}

	private void CreateBlocksInventorySizeCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_BlocksInventorySize, MySpaceTexts.ToolTipWorldSettings_BlocksInventorySize);
		myGuiControlCombobox.Name = "BlocksInventorySizeMultiplier";
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_Realistic_x3);
		myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_Realistic_x5);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic_x10);
		myGuiControlCombobox.SelectItemByKey((int)m_settings.BlocksInventorySizeMultiplier);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.BlocksInventorySizeMultiplier = x.GetSelectedKey();
		}));
	}

	private void CreateAssemblerEfficiencyCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_AssemblerEfficiency, MySpaceTexts.ToolTipWorldSettings_AssemblerEfficiency);
		myGuiControlCombobox.Name = "AssemblerEfficiencyMultiplier";
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_Realistic_x3);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic_x10);
		myGuiControlCombobox.SelectItemByKey((int)m_settings.AssemblerEfficiencyMultiplier);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.AssemblerEfficiencyMultiplier = x.GetSelectedKey();
		}));
	}

	private void CreateRefinerySpeedCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_RefinerySpeed, MySpaceTexts.ToolTipWorldSettings_RefinerySpeed);
		myGuiControlCombobox.Name = "RefinerySpeedMultiplier";
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_Realistic_x3);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic_x10);
		myGuiControlCombobox.SelectItemByKey((int)m_settings.RefinerySpeedMultiplier);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.RefinerySpeedMultiplier = x.GetSelectedKey();
		}));
	}

	private void CreateShipCooldownCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_RespawnShipCooldown, MySpaceTexts.ToolTipWorldSettings_RespawnShipCooldown);
		myGuiControlCombobox.Name = "SpawnShipTimeMultiplier";
		myGuiControlCombobox.AddItem(0L, MySpaceTexts.WorldSettings_RespawnShip_CooldownsDisabled);
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_RespawnShip_x01);
		myGuiControlCombobox.AddItem(2L, MySpaceTexts.WorldSettings_RespawnShip_x02);
		myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_RespawnShip_x05);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_RespawnShip_Default);
		myGuiControlCombobox.AddItem(20L, MySpaceTexts.WorldSettings_RespawnShip_x2);
		myGuiControlCombobox.AddItem(50L, MySpaceTexts.WorldSettings_RespawnShip_x5);
		myGuiControlCombobox.AddItem(100L, MySpaceTexts.WorldSettings_RespawnShip_x10);
		myGuiControlCombobox.AddItem(200L, MySpaceTexts.WorldSettings_RespawnShip_x20);
		myGuiControlCombobox.AddItem(500L, MySpaceTexts.WorldSettings_RespawnShip_x50);
		myGuiControlCombobox.AddItem(1000L, MySpaceTexts.WorldSettings_RespawnShip_x100);
		myGuiControlCombobox.SelectItemByKey((int)m_settings.SpawnShipTimeMultiplier * 10);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.SpawnShipTimeMultiplier = (float)x.GetSelectedKey() / 10f;
		}));
	}

	private void CreateWeldingSpeedCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_WelderSpeed, MySpaceTexts.ToolTipWorldSettings_WeldingSpeed);
		myGuiControlCombobox.Name = "WelderSpeedMultiplier";
		myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_Realistic_half);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(20L, MySpaceTexts.WorldSettings_Realistic_x2);
		myGuiControlCombobox.AddItem(50L, MySpaceTexts.WorldSettings_Realistic_x5);
		myGuiControlCombobox.SelectItemByKey((long)(m_settings.WelderSpeedMultiplier * 10f));
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.WelderSpeedMultiplier = (float)x.GetSelectedKey() / 10f;
		}));
	}

	private void CreateGrindingSpeedCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_GrinderSpeed, MySpaceTexts.ToolTipWorldSettings_GrindingSpeed);
		myGuiControlCombobox.Name = "GrinderSpeedMultiplier";
		myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_Realistic_half);
		myGuiControlCombobox.AddItem(10L, MySpaceTexts.WorldSettings_Realistic);
		myGuiControlCombobox.AddItem(20L, MySpaceTexts.WorldSettings_Realistic_x2);
		myGuiControlCombobox.AddItem(50L, MySpaceTexts.WorldSettings_Realistic_x5);
		myGuiControlCombobox.SelectItemByKey((long)(m_settings.GrinderSpeedMultiplier * 10f));
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.GrinderSpeedMultiplier = (float)x.GetSelectedKey() / 10f;
		}));
	}

	private void CreateSoundModeCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_SoundMode, MySpaceTexts.ToolTipWorldSettingsSoundMode);
		myGuiControlCombobox.Name = "SoundMode";
		myGuiControlCombobox.AddItem(0L, MySpaceTexts.WorldSettings_ArcadeSound);
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_RealisticSound);
		myGuiControlCombobox.SelectItemByKey(m_settings.RealisticSound ? 1 : 0);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.RealisticSound = (int)x.GetSelectedKey() == 1;
		}));
	}

	private void CreateSolarRadiationIntensityDropdown()
	{
		m_solarRadiationDropdown = MakeComboBox(MySpaceTexts.WorldSettings_SolarRadiation, MySpaceTexts.ToolTipWorldSettingsSolarRadiation);
		m_solarRadiationDropdown.Name = "Radiation";
		m_solarRadiationDropdown.AddItem(0L, MySpaceTexts.WorldSettings_SolarRadiation_Disabled);
		m_solarRadiationDropdown.AddItem(5L, MySpaceTexts.WorldSettings_SolarRadiation_Light);
		m_solarRadiationDropdown.AddItem(10L, MySpaceTexts.WorldSettings_SolarRadiation_Medium);
		m_solarRadiationDropdown.AddItem(20L, MySpaceTexts.WorldSettings_SolarRadiation_Heavy);
		m_solarRadiationDropdown.SelectItemByKey((int)(m_settings.SolarRadiationIntensity * 10f));
		MyGuiControlCombobox solarRadiationDropdown = m_solarRadiationDropdown;
		solarRadiationDropdown.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(solarRadiationDropdown.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.SolarRadiationIntensity = (float)x.GetSelectedKey() * 0.1f;
		}));
	}

	private void CreateReputationDecayDropdown()
	{
		m_reputationDecayDropdown = MakeComboBox(MySpaceTexts.WorldSettings_ReputationDecayRate, MySpaceTexts.ToolTipWorldSettingsReputationDecay);
		m_reputationDecayDropdown.Name = "ReputationDecayRate";
		m_reputationDecayDropdown.AddItem(0L, MySpaceTexts.WorldSettings_ChangeRate_Disabled);
		m_reputationDecayDropdown.AddItem(25L, MySpaceTexts.WorldSettings_ChangeRate_Slow);
		m_reputationDecayDropdown.AddItem(50L, MySpaceTexts.WorldSettings_ChangeRate_Moderate);
		m_reputationDecayDropdown.AddItem(100L, MySpaceTexts.WorldSettings_ChangeRate_Fast);
		m_reputationDecayDropdown.SelectItemByKey((int)(m_settings.ReputationDecayRate * 100f));
		MyGuiControlCombobox reputationDecayDropdown = m_reputationDecayDropdown;
		reputationDecayDropdown.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(reputationDecayDropdown.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.ReputationDecayRate = (float)x.GetSelectedKey() * 0.01f;
		}));
	}

	private void CreateFoodConsumptionRateDropdown()
	{
		m_foodComboBox = MakeComboBox(MySpaceTexts.WorldSettings_FoodConsumptionRate, MySpaceTexts.ToolTipWorldSettingsFoodConsumptionRate);
		m_foodComboBox.Name = "FoodConsumption";
		m_foodComboBox.AddItem(0L, MySpaceTexts.WorldSettings_ChangeRate_Disabled);
		m_foodComboBox.AddItem(25L, MySpaceTexts.WorldSettings_ChangeRate_Slow);
		m_foodComboBox.AddItem(50L, MySpaceTexts.WorldSettings_ChangeRate_Moderate);
		m_foodComboBox.AddItem(100L, MySpaceTexts.WorldSettings_ChangeRate_Fast);
		m_foodComboBox.SelectItemByKey((int)(m_settings.FoodConsumptionRate * 100f));
		MyGuiControlCombobox foodComboBox = m_foodComboBox;
		foodComboBox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(foodComboBox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.FoodConsumptionRate = (float)x.GetSelectedKey() * 0.01f;
		}));
		m_foodComboBox.Enabled = m_mode != MyGameModeEnum.Creative && !IsScenarioOrWorkshopItem;
	}

	private void CreateRetrievalTimeMultiplierDropdown()
	{
		m_retrievalRateDropdown = MakeComboBox(MySpaceTexts.WorldSettings_RetrievalTime, MySpaceTexts.ToolTipWorldSettingsRetrievalTime);
		m_retrievalRateDropdown.Name = "GridStorageRetrievalTimeMultiplier";
		m_retrievalRateDropdown.AddItem(0L, MySpaceTexts.WorldSettings_ChangeRate_Disabled);
		m_retrievalRateDropdown.AddItem(200L, MySpaceTexts.WorldSettings_ChangeRate_Slow);
		m_retrievalRateDropdown.AddItem(100L, MySpaceTexts.WorldSettings_ChangeRate_Moderate);
		m_retrievalRateDropdown.AddItem(50L, MySpaceTexts.WorldSettings_ChangeRate_Fast);
		m_retrievalRateDropdown.SelectItemByKey((int)(m_settings.GridStorageRetrievalTimeMultiplier * 100f));
		MyGuiControlCombobox retrievalRateDropdown = m_retrievalRateDropdown;
		retrievalRateDropdown.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(retrievalRateDropdown.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.GridStorageRetrievalTimeMultiplier = (float)x.GetSelectedKey() * 0.01f;
		}));
	}

	public void ChangeGameMode(MyGameModeEnum newGameMode)
	{
		m_mode = newGameMode;
		RefreshModeDependentControls();
	}

	private void RefreshRadiationDependentControls()
	{
		if (m_radiationFeatureCheckbox.IsChecked)
		{
			m_solarRadiationDropdown.Enabled = true;
			return;
		}
		m_solarRadiationDropdown.Enabled = false;
		m_solarRadiationDropdown.SelectItemByKey(0L);
	}

	private void RefreshAirtightnessDependentControls()
	{
		if (m_campaignObjectBuilder == null && m_workshopItem == null)
		{
			if (m_airtightnessCheckbox.IsChecked)
			{
				m_radiationFeatureCheckbox.Enabled = true;
				m_solarRadiationDropdown.Enabled = true;
				return;
			}
			m_solarRadiationDropdown.Enabled = false;
			m_solarRadiationDropdown.SelectItemByKey(0L);
			m_radiationFeatureCheckbox.Enabled = false;
			m_radiationFeatureCheckbox.IsChecked = false;
			m_settings.EnableRadiation = false;
		}
	}

	private void RefreshModeDependentControls()
	{
		m_foodComboBox.Enabled = m_mode != MyGameModeEnum.Creative && !IsScenarioOrWorkshopItem;
		if (!m_foodComboBox.Enabled)
		{
			m_foodComboBox.SelectItemByIndex(0);
		}
		if (m_dropsCheckbox != null)
		{
			m_dropsCheckbox.Enabled = m_mode != MyGameModeEnum.Creative && !IsScenarioOrWorkshopItem;
			if (!m_dropsCheckbox.Enabled)
			{
				m_dropsCheckbox.IsChecked = false;
			}
		}
		MyGuiControlCheckbox copypasteCheckbox = m_copypasteCheckbox;
		bool enabled = (m_copypasteCheckbox.IsChecked = m_mode == MyGameModeEnum.Creative && !IsScenarioOrWorkshopItem);
		copypasteCheckbox.Enabled = enabled;
		m_survivalBuffsCheckbox.Enabled = m_mode == MyGameModeEnum.Survival && !IsScenarioOrWorkshopItem;
		if (!m_survivalBuffsCheckbox.Enabled)
		{
			m_survivalBuffsCheckbox.IsChecked = false;
		}
		m_reducedStats.Enabled = m_mode == MyGameModeEnum.Survival && !IsScenarioOrWorkshopItem;
		if (!m_reducedStats.Enabled)
		{
			m_reducedStats.IsChecked = false;
		}
		if (m_mode == MyGameModeEnum.Creative)
		{
			m_spacesuitRespawnCheckbox.IsChecked = true;
		}
	}

	private void CreateLimitWorldSizeCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_LimitWorldSize, MySpaceTexts.ToolTipWorldSettingsLimitWorldSize);
		myGuiControlCombobox.Name = "WorldSizeKm";
		myGuiControlCombobox.AddItem(0L, MySpaceTexts.WorldSettings_WorldSize10Km);
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_WorldSize20Km);
		myGuiControlCombobox.AddItem(2L, MySpaceTexts.WorldSettings_WorldSize50Km);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_WorldSize100Km);
		myGuiControlCombobox.AddItem(4L, MySpaceTexts.WorldSettings_WorldSizeUnlimited);
		switch (m_settings.WorldSizeKm)
		{
		case 0:
			myGuiControlCombobox.SelectItemByKey(4L);
			break;
		case 10:
			myGuiControlCombobox.SelectItemByKey(0L);
			break;
		case 20:
			myGuiControlCombobox.SelectItemByKey(1L);
			break;
		case 50:
			myGuiControlCombobox.SelectItemByKey(2L);
			break;
		case 100:
			myGuiControlCombobox.SelectItemByKey(3L);
			break;
		default:
			myGuiControlCombobox.AddItem(5L, MySpaceTexts.WorldSettings_WorldSizeCustom);
			m_customWorldSize = m_settings.WorldSizeKm;
			myGuiControlCombobox.SelectItemByKey(5L);
			break;
		}
		if (m_settings.MinimumWorldSize > 0)
		{
			for (int num = myGuiControlCombobox.GetItemsCount() - 1; num >= 0; num--)
			{
				int worldSize = GetWorldSize((MyWorldSizeEnum)num);
				if (worldSize > 0 && worldSize < m_settings.MinimumWorldSize)
				{
					myGuiControlCombobox.RemoveItemByIndex(num);
				}
			}
			if (myGuiControlCombobox.GetSelectedIndex() == -1)
			{
				myGuiControlCombobox.SelectItemByIndex(0);
			}
		}
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.WorldSizeKm = GetWorldSize((MyWorldSizeEnum)x.GetSelectedKey());
		}));
	}

	private int GetWorldSize(MyWorldSizeEnum worldSize)
	{
		return worldSize switch
		{
			MyWorldSizeEnum.TEN_KM => 10, 
			MyWorldSizeEnum.TWENTY_KM => 20, 
			MyWorldSizeEnum.FIFTY_KM => 50, 
			MyWorldSizeEnum.HUNDRED_KM => 100, 
			MyWorldSizeEnum.UNLIMITED => 0, 
			MyWorldSizeEnum.CUSTOM => m_customWorldSize, 
			_ => 0, 
		};
	}

	private void CreateGlobalEncounterCapSlider()
	{
		MyGuiControlSlider myGuiControlSlider = MakeSlider(MySpaceTexts.AdvancedWorldSettings_GlobalEncounterCap, 0f, MyPlatformGameSettings.GLOBAL_ENCOUTER_CAP_MAX, MyPlatformGameSettings.GLOBAL_ENCOUTER_CAP_DEFAULT, MySpaceTexts.ToolTipWorldSettings_GlobalEncounterCap, null, intValues: true, customLabelPosition: true);
		myGuiControlSlider.Name = "GlobalEncounterCap";
		myGuiControlSlider.Value = m_settings.GlobalEncounterCap;
		myGuiControlSlider.ValueChanged = (Action<MyGuiControlSlider>)Delegate.Combine(myGuiControlSlider.ValueChanged, (Action<MyGuiControlSlider>)((MyGuiControlSlider a) =>
		{
			m_settings.GlobalEncounterCap = (int)a.Value;
		}));
	}

	private void CreateViewDistanceCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_ViewDistance, MySpaceTexts.ToolTipWorldSettingsViewDistance);
		myGuiControlCombobox.Name = "ViewDistance";
		myGuiControlCombobox.AddItem(5000L, MySpaceTexts.WorldSettings_ViewDistance_5_Km);
		myGuiControlCombobox.AddItem(7000L, MySpaceTexts.WorldSettings_ViewDistance_7_Km);
		if (!MyPlatformGameSettings.LIMIT_VIEW_DISTANCE)
		{
			myGuiControlCombobox.AddItem(10000L, MySpaceTexts.WorldSettings_ViewDistance_10_Km);
			myGuiControlCombobox.AddItem(15000L, MySpaceTexts.WorldSettings_ViewDistance_15_Km);
			if (MySandboxGame.Config.ExperimentalMode)
			{
				myGuiControlCombobox.AddItem(20000L, MySpaceTexts.WorldSettings_ViewDistance_20_Km);
				myGuiControlCombobox.AddItem(30000L, MySpaceTexts.WorldSettings_ViewDistance_30_Km);
				myGuiControlCombobox.AddItem(40000L, MySpaceTexts.WorldSettings_ViewDistance_40_Km);
				myGuiControlCombobox.AddItem(50000L, MySpaceTexts.WorldSettings_ViewDistance_50_Km);
			}
		}
		myGuiControlCombobox.SelectItemByKey(m_settings.ViewDistance);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.ViewDistance = (int)x.GetSelectedKey();
		}));
	}

	private void CreateEnvironmentHostilityCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.WorldSettings_EnvironmentHostility, MySpaceTexts.ToolTipWorldSettingsEnvironment);
		myGuiControlCombobox.Name = "EnvironmentHostility";
		myGuiControlCombobox.AddItem(0L, MySpaceTexts.WorldSettings_EnvironmentHostilitySafe);
		myGuiControlCombobox.AddItem(1L, MySpaceTexts.WorldSettings_EnvironmentHostilityNormal);
		myGuiControlCombobox.AddItem(2L, MySpaceTexts.WorldSettings_EnvironmentHostilityCataclysm);
		myGuiControlCombobox.AddItem(3L, MySpaceTexts.WorldSettings_EnvironmentHostilityCataclysmUnreal);
		myGuiControlCombobox.SelectItemByKey((long)m_settings.EnvironmentHostility);
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			m_settings.EnvironmentHostility = (MyEnvironmentHostilityEnum)x.GetSelectedKey();
		}));
	}

	private void CreateAsteroidAmountCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.Asteroid_Amount, MySpaceTexts.ToolTipWorldSettingsAsteroidAmount);
		myGuiControlCombobox.Name = "ProceduralDensity";
		if (MyFakes.ENABLE_ASTEROID_FIELDS)
		{
			myGuiControlCombobox.AddItem(-4L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralNone);
			myGuiControlCombobox.AddItem(-5L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralLowest);
			myGuiControlCombobox.AddItem(-1L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralLow);
			myGuiControlCombobox.AddItem(-2L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralNormal);
			if (MySandboxGame.Config.ExperimentalMode)
			{
				myGuiControlCombobox.AddItem(-3L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralHigh);
			}
			myGuiControlCombobox.SetToolTip(MyTexts.GetString(MySpaceTexts.ToolTipWorldSettingsAsteroidAmount));
		}
		switch ((int)(m_settings.ProceduralDensity * 100f))
		{
		case 10:
			myGuiControlCombobox.SelectItemByKey(-5L);
			break;
		case 25:
			myGuiControlCombobox.SelectItemByKey(-1L);
			break;
		case 35:
			myGuiControlCombobox.SelectItemByKey(-2L);
			break;
		case 50:
			myGuiControlCombobox.SelectItemByKey(-3L);
			break;
		case 0:
			myGuiControlCombobox.SelectItemByKey(-4L);
			break;
		default:
			myGuiControlCombobox.SelectItemByKey(-1L);
			break;
		}
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			switch ((AsteroidAmountEnum)x.GetSelectedKey())
			{
			case AsteroidAmountEnum.ProceduralLowest:
				m_settings.ProceduralDensity = 0.1f;
				break;
			case AsteroidAmountEnum.ProceduralLow:
				m_settings.ProceduralDensity = 0.25f;
				break;
			case AsteroidAmountEnum.ProceduralNormal:
				m_settings.ProceduralDensity = 0.35f;
				break;
			case AsteroidAmountEnum.ProceduralHigh:
				m_settings.ProceduralDensity = 0.5f;
				break;
			case AsteroidAmountEnum.ProceduralNone:
				m_settings.ProceduralDensity = 0f;
				break;
			default:
				throw new InvalidBranchException();
			}
		}));
	}

	private void CreateEncounterAmountCbBox()
	{
		MyGuiControlCombobox myGuiControlCombobox = MakeComboBox(MySpaceTexts.Encounter_Amount, MySpaceTexts.ToolTipWorldSettingsEncountersAmount);
		myGuiControlCombobox.Name = "EncounterDensity";
		if (MyFakes.ENABLE_ASTEROID_FIELDS)
		{
			myGuiControlCombobox.AddItem(-5L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralLowest);
			myGuiControlCombobox.AddItem(-1L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralLow);
			myGuiControlCombobox.AddItem(-2L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralNormal);
			if (MySandboxGame.Config.ExperimentalMode)
			{
				myGuiControlCombobox.AddItem(-3L, MySpaceTexts.WorldSettings_AsteroidAmountProceduralHigh);
			}
			myGuiControlCombobox.SetToolTip(MyTexts.GetString(MySpaceTexts.ToolTipWorldSettingsEncountersAmount));
		}
		switch ((int)(m_settings.EncounterDensity * 100f))
		{
		case 10:
			myGuiControlCombobox.SelectItemByKey(-5L);
			break;
		case 25:
			myGuiControlCombobox.SelectItemByKey(-1L);
			break;
		case 35:
			myGuiControlCombobox.SelectItemByKey(-2L);
			break;
		case 50:
			myGuiControlCombobox.SelectItemByKey(-3L);
			break;
		case 0:
			myGuiControlCombobox.SelectItemByKey(-4L);
			break;
		default:
			myGuiControlCombobox.SelectItemByKey(-1L);
			break;
		}
		myGuiControlCombobox.SelectedItemChanged = (Action<MyGuiControlCombobox>)Delegate.Combine(myGuiControlCombobox.SelectedItemChanged, (Action<MyGuiControlCombobox>)((MyGuiControlCombobox x) =>
		{
			switch ((AsteroidAmountEnum)x.GetSelectedKey())
			{
			case AsteroidAmountEnum.ProceduralLowest:
				m_settings.EncounterDensity = 0.1f;
				break;
			case AsteroidAmountEnum.ProceduralLow:
				m_settings.EncounterDensity = 0.25f;
				break;
			case AsteroidAmountEnum.ProceduralNormal:
				m_settings.EncounterDensity = 0.35f;
				break;
			case AsteroidAmountEnum.ProceduralHigh:
				m_settings.EncounterDensity = 0.5f;
				break;
			case AsteroidAmountEnum.ProceduralNone:
				m_settings.EncounterDensity = 0f;
				break;
			default:
				throw new InvalidBranchException();
			}
		}));
	}

	private void AddCaption(MyStringId caption)
	{
		m_currentPosition = new Vector2(m_defaultStartingPosition.X + m_mainSettingsParent.Size.X / 2f, m_currentPosition.Y + 0.025f);
		string text = MyTexts.GetString(caption);
		float x = m_parentSize.X;
		MyGuiControlLabel control = new MyGuiControlLabel(m_currentPosition, null, text, null, 1.2f, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, isAutoEllipsisEnabled: true, x);
		m_mainSettingsParent.Controls.Add(control);
		m_currentPosition.Y += 0.025f;
		m_currentPosition.X = m_defaultStartingPosition.X + 0.025f;
		m_separatorList.AddHorizontal(m_currentPosition, m_mainSettingsParent.Size.X - 0.075f, m_lineHeight);
		GoToNextLine();
		GoToNextLine();
		m_currentPosition.Y += 0.025f;
	}

	private void MakeLabel(MyStringId textEnum, bool moveToNextLine = true, bool moveToStartOfLine = true)
	{
		if (moveToStartOfLine)
		{
			m_currentPosition.X = m_defaultStartingPosition.X + 0.025f;
		}
		string text = MyTexts.GetString(textEnum);
		float maxLabelWidth = m_maxLabelWidth;
		MyGuiControlLabel myGuiControlLabel = new MyGuiControlLabel(m_currentPosition, null, text, null, 0.8f, "Blue", MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, isAutoEllipsisEnabled: true, maxLabelWidth);
		myGuiControlLabel.DrawAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER;
		myGuiControlLabel.RecalculateSize();
		m_mainSettingsParent.Controls.Add(myGuiControlLabel);
		if (moveToNextLine)
		{
			m_currentPosition.Y += myGuiControlLabel.Size.Y;
			GoToNextLine();
		}
		else
		{
			m_currentPosition.X += myGuiControlLabel.Size.X + MyGuiConstants.GENERIC_BUTTON_SPACING.X;
		}
	}

	private MyGuiControlCombobox MakeComboBox(MyStringId labelText, MyStringId? tooltipId = null, string tooltipArgs = null, bool customOnly = true)
	{
		MakeLabel(labelText, moveToNextLine: false);
		GoToSector2();
		MyGuiControlCombobox myGuiControlCombobox = new MyGuiControlCombobox(m_currentPosition, new Vector2(MyGuiConstants.WORLD_SETTINGS_BUTTON_SIZE.X * 2f + MyGuiConstants.GENERIC_BUTTON_SPACING.X + m_comboboxXSizeOffset, MyGuiConstants.WORLD_SETTINGS_BUTTON_SIZE.Y), null, null, 10, null, useScrollBarOffset: false, null, MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, null, isAutoscaleEnabled: false, isAutoEllipsisEnabled: true);
		myGuiControlCombobox.OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER;
		CorrectPositioningOfSector2Elements(myGuiControlCombobox);
		if (tooltipId.HasValue)
		{
			myGuiControlCombobox.SetToolTip(string.Format(MyTexts.GetString(tooltipId.Value), tooltipArgs));
		}
		if (customOnly && IsScenarioOrWorkshopItem)
		{
			myGuiControlCombobox.Enabled = false;
		}
		myGuiControlCombobox.PositionX += m_comboboxXOffset;
		m_mainSettingsParent.Controls.Add(myGuiControlCombobox);
		m_currentPosition.Y += myGuiControlCombobox.Size.Y;
		GoToNextLine();
		return myGuiControlCombobox;
	}

	private MyGuiControlSlider MakeSlider(MyStringId labelText, float min, float max, float defaultValue, MyStringId? tooltipId = null, string tooltipArgs = null, bool intValues = true, bool customLabelPosition = false, bool customLabelText = false, bool customOnly = true)
	{
		MakeLabel(labelText, moveToNextLine: false);
		GoToSector2();
		Vector2? position = m_currentPosition;
		float width = MyGuiConstants.WORLD_SETTINGS_BUTTON_SIZE.X * 2f + MyGuiConstants.GENERIC_BUTTON_SPACING.X;
		MyGuiControlSlider myGuiControlSlider = new MyGuiControlSlider(position, min, max, width, null, null, new StringBuilder("{0}").ToString(), 0, 0.8f, 0.028f, "White", null, MyGuiControlSliderStyleEnum.Default, MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, intValues, showLabel: true);
		if (tooltipId.HasValue)
		{
			myGuiControlSlider.SetToolTip(string.Format(MyTexts.GetString(tooltipId.Value), tooltipArgs));
		}
		if (customLabelPosition)
		{
			myGuiControlSlider.Size = new Vector2(myGuiControlSlider.Size.X - m_sliderXSizeOffsetForCustomLabel, myGuiControlSlider.Size.Y);
			myGuiControlSlider.CustomLabelPosition = true;
			myGuiControlSlider.Label.PositionX += m_sliderXSizeOffsetForCustomLabel;
		}
		myGuiControlSlider.CustomLabelText = customLabelText;
		CorrectPositioningOfSector2Elements(myGuiControlSlider);
		myGuiControlSlider.PositionX += m_sliderXOffset;
		myGuiControlSlider.Value = defaultValue;
		m_currentPosition.Y += myGuiControlSlider.Size.Y;
		m_currentPosition.Y -= 1f / 120f;
		m_mainSettingsParent.Controls.Add(myGuiControlSlider);
		GoToNextLine();
		if (customOnly && IsScenarioOrWorkshopItem)
		{
			myGuiControlSlider.Enabled = false;
		}
		return myGuiControlSlider;
	}

	private MyGuiControlCheckbox CreateCheckbox(MyStringId labelId, MyStringId? tooltipId = null, string tooltipArgs = null, bool customOnly = true, bool isChecked = false, Action<MyGuiControlCheckbox> isCheckedChanged = null, bool goToNextLine = true, bool experimentalForEnabled = false, bool experimentalForDisabled = false, string name = null)
	{
		MyGuiControlCheckbox myGuiControlCheckbox = new MyGuiControlCheckbox(null, null, null, isChecked: false, MyGuiControlCheckboxStyleEnum.Default, MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
		myGuiControlCheckbox.Name = name;
		MakeLabel(labelId, moveToNextLine: false, m_currentPosition.X <= GetSector2Start());
		if (m_currentPosition.X <= GetSector2Start())
		{
			GoToSector2();
		}
		else
		{
			goToNextLine = true;
			GoToSector3_Checkboxes();
		}
		myGuiControlCheckbox.IsChecked = isChecked;
		myGuiControlCheckbox.Position = new Vector2(m_currentPosition.X + m_checkboxXOffset, m_currentPosition.Y);
		myGuiControlCheckbox.IsCheckedChanged = (Action<MyGuiControlCheckbox>)Delegate.Combine(myGuiControlCheckbox.IsCheckedChanged, isCheckedChanged);
		m_currentPosition.X += myGuiControlCheckbox.Size.X + 0.0125f;
		m_mainSettingsParent.Controls.Add(myGuiControlCheckbox);
		CorrectPositioningOfSector2Elements(myGuiControlCheckbox);
		if (goToNextLine)
		{
			m_currentPosition.Y += myGuiControlCheckbox.Size.Y + m_checkboxLineOffset;
			GoToNextLine();
		}
		if (customOnly && IsScenarioOrWorkshopItem)
		{
			myGuiControlCheckbox.Enabled = false;
		}
		if (tooltipId.HasValue)
		{
			myGuiControlCheckbox.SetToolTip(string.Format(MyTexts.GetString(tooltipId.Value), tooltipArgs));
		}
		if (experimentalForEnabled && !MySandboxGame.Config.ExperimentalMode)
		{
			myGuiControlCheckbox.SetEnabledByExperimental();
		}
		if (experimentalForDisabled && !MySandboxGame.Config.ExperimentalMode)
		{
			myGuiControlCheckbox.SetDisabledByExperimental();
		}
		return myGuiControlCheckbox;
	}

	private void CorrectPositioningOfSector2Elements(MyGuiControlBase element)
	{
		element.PositionY -= element.Size.Y / 4f;
		element.PositionX -= MyGuiConstants.GENERIC_BUTTON_SPACING.X;
	}

	private void GoToNextLine()
	{
		m_currentPosition.Y += 0.0125f;
		m_currentPosition.X = m_defaultStartingPosition.X;
	}

	private void GoToSector2()
	{
		m_currentPosition.X = GetSector2Start();
	}

	private void GoToSector3_Checkboxes()
	{
		GoToSector2();
		m_currentPosition.X += 0.025f + m_maxLabelWidth + m_checkboxSector3XOffset;
	}

	private float GetSector2Start()
	{
		return m_defaultStartingPosition.X + 0.025f + m_maxLabelWidth + MyGuiConstants.GENERIC_BUTTON_SPACING.X;
	}

	public void ForceFocusFirstElement(MyGuiScreenBase parentScreen)
	{
		if (parentScreen != null)
		{
			MyGuiControlParent mainSettingsParent = m_mainSettingsParent;
			if (mainSettingsParent != null && mainSettingsParent.Controls.Count > 0)
			{
				MyGuiControlBase focus = (parentScreen.FocusedControl = m_mainSettingsParent.Controls[0]);
				parentScreen.ForceFocus(focus);
			}
		}
	}

	public MyObjectBuilder_SessionSettings GetSettings()
	{
		return m_settings;
	}
}
