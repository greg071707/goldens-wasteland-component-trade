using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
using EmptyKeys.UserInterface;
using Havok;
using ParallelTasks;
using Sandbox.AppCode;
using Sandbox.Definitions;
using Sandbox.Engine;
using Sandbox.Engine.Analytics;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Platform.VideoMode;
using Sandbox.Engine.Utils;
using Sandbox.Engine.Voxels;
using Sandbox.Game;
using Sandbox.Game.Audio;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents.Renders;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Definitions;
using VRage.Game.Entity;
using VRage.Game.GUI;
using VRage.Game.Localization;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.Models;
using VRage.Game.News;
using VRage.Game.ObjectBuilder;
using VRage.Game.SessionComponents;
using VRage.Game.VisualScripting;
using VRage.GameServices;
using VRage.Http;
using VRage.Input;
using VRage.Library.Threading;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Plugins;
using VRage.Profiler;
using VRage.Scripting;
using VRage.UserInterface.Media;
using VRage.Utils;
using VRage.Utils.Keen;
using VRage.Voxels;
using VRageMath;
using VRageRender;
using VRageRender.ExternalApp;
using VRageRender.Messages;
using VRageRender.Utils;

namespace Sandbox;

public class MySandboxGame : Sandbox.Engine.Platform.Game, IDisposable
{
	public enum MemState
	{
		Normal,
		Low,
		Critical
	}

	public delegate void NonInteractiveReportAction(bool includeAdditionalLogs, IEnumerable<string> additionalFiles = null);

	private struct MyInvokeData
	{
		public Action Action;

		public int StartAtFrame;

		public int RepeatTimes;

		public object Context;

		public Action<object> ContextualAction;

		public string Invoker;
	}

	public interface IGameCustomIlChecker
	{
		void InitIlChecker();
	}

	public interface IGameCustomIlCompiler
	{
		void InitIlCompiler();
	}

	public static Action OnLateUpdate;

	private const int MilisToMin = 60000;

	private readonly int m_framesToShowControllerError = 60;

	public static readonly MyStringId DirectX11RendererKey = MyStringId.GetOrCompute("DirectX 11");

	public const string CONSOLE_OUTPUT_AUTORESTART = "AUTORESTART";

	public static Version BuildVersion = Assembly.GetExecutingAssembly().GetName().Version;

	public static DateTime BuildDateTime = new DateTime(2000, 1, 1).AddDays(BuildVersion.Build).AddSeconds(BuildVersion.Revision * 2);

	public static MySandboxGame Static;

	public static Vector2I ScreenSize;

	public static Vector2I ScreenSizeHalf;

	public static MyViewport ScreenViewport;

	public static bool IsExiting = false;

	private bool m_isControllerErrorMessageBoxVisible;

	private int m_controllerCheckFrameCounter;

	private bool m_isPendingLobbyInvite;

	private IMyLobby m_invitingLobby;

	public static bool ExperimentalOutOfMemoryCrash;

	private static ParallelTasks.Task? m_currentPreloadingTask;

	private static bool m_reconfirmClipmaps = false;

	private static bool m_areClipmapsReady = true;

	private static bool m_renderTasksFinished = false;

	public static bool IsUpdateReady = true;

	private static EnumAutorestartStage m_autoRestartState = EnumAutorestartStage.NoRestart;

	private int m_lastRestartCheckInMilis;

	private DateTime m_lastUpdateCheckTime = DateTime.UtcNow;

	private int m_autoUpdateRestartTimeInMin = int.MaxValue;

	private bool m_isGoingToUpdate;

	public static bool IsRenderUpdateSyncEnabled = false;

	public static bool IsVideoRecordingEnabled = false;

	public static bool IsConsoleVisible = false;

	public static bool IsReloading = false;

	public static bool FatalErrorDuringInit = false;

	protected static ManualResetEvent m_windowCreatedEvent = new ManualResetEvent(initialState: false);

	public static MyLog Log = new MyLogKeen(alwaysFlush: true);

	public static NonInteractiveReportAction PerformNotInteractiveReport = null;

	private bool hasFocus = true;

	private static int m_pauseStartTimeInMilliseconds;

	private static int m_totalPauseTimeInMilliseconds = 0;

	private static long m_lastFrameTimeStamp = 0L;

	public static int NumberOfCores;

	public static uint CPUFrequency;

	public static bool InsufficientHardware;

	private bool m_dataLoadedDebug;

	private ulong? m_joinLobbyId;

	private string m_launchScenario;

	private string m_launchScenarioInstance;

	private bool m_launchScenarioCrossPlatform;

	public static bool ShowIsBetterGCAvailableNotification = false;

	public static bool ShowGpuUnderMinimumNotification = false;

	private MyConcurrentQueue<MyInvokeData> m_invokeQueue = new MyConcurrentQueue<MyInvokeData>(32);

	private MyConcurrentQueue<MyInvokeData> m_invokeQueueExecuting = new MyConcurrentQueue<MyInvokeData>(32);

	public MyGameRenderComponent GameRenderComponent;

	public MySessionCompatHelper SessionCompatHelper;

	public static MyConfig Config;

	public static IMyConfigDedicated ConfigDedicated;

	private bool m_enableDamageEffects = true;

	private bool m_unpauseInput;

	private DateTime m_inputPauseTime;

	private const int INPUT_UNPAUSE_DELAY = 10;

	private MyGuiScreenMessageBox m_noUserMessageBox;

	public Action<Vector2I> OnScreenSize;

	private static ISharedCriticalSection m_hkShapeSharedCriticalSection;

	private static bool ShowWhitelistPopup = false;

	private static bool CanShowWhitelistPopup = false;

	private static bool ShowHotfixPopup = false;

	private static bool CanShowHotfixPopup = false;

	private static bool m_isPaused;

	private static int m_pauseStackCount = 0;

	private ParallelTasks.Task? m_soundUpdate;

	private MyNews m_changelog;

	private XmlSerializer m_changelogSerializer;

	private static IErrorConsumer m_errorConsumer = new MyGameErrorConsumer();

	private IVRageWindow form;

	private bool m_joystickLastUsed;

	public static bool IsDirectX11 => MyVideoSettingsManager.RunningGraphicsRenderer == DirectX11RendererKey;

	public static bool IsGameReady
	{
		get
		{
			if (IsUpdateReady)
			{
				if (!AreClipmapsReady || !RenderTasksFinished)
				{
					return MyMultiplayer.Static != null;
				}
				return true;
			}
			return false;
		}
	}

	public static bool AreClipmapsReady
	{
		get
		{
			if (!m_areClipmapsReady)
			{
				return !MyFakes.ENABLE_WAIT_UNTIL_CLIPMAPS_READY;
			}
			return true;
		}
		set
		{
			m_areClipmapsReady = !m_reconfirmClipmaps & value;
			if (MySession.Static != null)
			{
				if (MySession.Static.VoxelMaps.Instances.Count == 0)
				{
					m_areClipmapsReady = true;
					m_reconfirmClipmaps = false;
				}
				else if (!value || m_reconfirmClipmaps)
				{
					foreach (MyVoxelBase instance in MySession.Static.VoxelMaps.Instances)
					{
						if (instance.Render is MyRenderComponentVoxelMap myRenderComponentVoxelMap)
						{
							myRenderComponentVoxelMap.ResetLoading();
						}
					}
				}
			}
			m_reconfirmClipmaps = !value;
		}
	}

	public static bool RenderTasksFinished
	{
		get
		{
			return true;
		}
		set
		{
			m_renderTasksFinished = value;
		}
	}

	public static EnumAutorestartStage AutoRestartState => m_autoRestartState;

	public static bool IsAutoRestarting => m_autoRestartState == EnumAutorestartStage.Restarting;

	public MemState MemoryState { get; private set; }

	public bool LimitNPCsOnLowMemory
	{
		get
		{
			if (!MyFakes.SIMULATE_LOW_MEMORY_FOR_NPCS)
			{
				if (MyPlatformGameSettings.LIMIT_NPCS_ON_LOW_MEMORY)
				{
					return Static.MemoryState >= MemState.Low;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsGoingToUpdate => m_isGoingToUpdate;

	public bool IsRestartingForUpdate
	{
		get
		{
			if (IsGoingToUpdate)
			{
				return IsAutoRestarting;
			}
			return false;
		}
	}

	public bool SuppressLoadingDialogs { get; private set; }

	public string BtEditorPageFolder { get; private set; }

	public static int TotalGamePlayTimeInMilliseconds => (IsPaused ? m_pauseStartTimeInMilliseconds : TotalSimulationTimeInMilliseconds) - m_totalPauseTimeInMilliseconds;

	public static int TotalTimeInMilliseconds => (int)Static.TotalTime.Milliseconds;

	public static int TotalTimeInTicks => (int)Static.TotalTime.Ticks;

	public static int TotalSimulationTimeInMilliseconds => (int)Static.SimulationTimeWithSpeed.Milliseconds;

	public static double SecondsSinceLastFrame { get; private set; }

	public bool EnableDamageEffects
	{
		get
		{
			return m_enableDamageEffects;
		}
		set
		{
			m_enableDamageEffects = value;
			UpdateDamageEffectsInScene();
		}
	}

	public static IGameCustomIlChecker GameCustomIlChecker { get; set; }

	public static IGameCustomIlCompiler GameCustomIlCompiler { get; set; }

	public bool IsCursorVisible { get; private set; }

	public bool PauseInput { get; private set; }

	public static bool IsExitForced { get; set; }

	public static bool IsFirstTimeRun { get; private set; }

	public ulong LocalStorageCacheSize { get; set; }

	public static bool IsPaused
	{
		get
		{
			return m_isPaused;
		}
		set
		{
			if (!Sync.MultiplayerActive || !Sync.IsServer)
			{
				if (m_isPaused != value)
				{
					m_isPaused = value;
					if (IsPaused)
					{
						m_pauseStartTimeInMilliseconds = TotalSimulationTimeInMilliseconds;
					}
					else
					{
						m_totalPauseTimeInMilliseconds += TotalSimulationTimeInMilliseconds - m_pauseStartTimeInMilliseconds;
					}
					MyRenderProxy.PauseTimer(value);
				}
			}
			else
			{
				if (m_isPaused)
				{
					MyAudio.Static.ResumeGameSounds();
				}
				m_isPaused = false;
			}
			if (!m_isPaused)
			{
				m_pauseStackCount = 0;
			}
			MyParticlesManager.Paused = m_isPaused;
		}
	}

	public int InvokeQueueCount => m_invokeQueue.Count;

	public static IErrorConsumer ErrorConsumer
	{
		get
		{
			return m_errorConsumer;
		}
		set
		{
			m_errorConsumer = value;
		}
	}

	public uint IntroVideoId { get; protected set; }

	public event EventHandler OnGameLoaded;

	public event EventHandler OnScreenshotTaken;

	public MySandboxGame(string[] commandlineArgs, IntPtr windowHandle = default(IntPtr))
	{
		MyUtils.MainThread = Thread.CurrentThread;
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyLog.ReportOutOfStorageAction = () =>
			{
				ParallelTasks.Parallel.Start(() =>
				{
					CrashInfo info = MyErrorReporter.BuildCrashInfo();
					MyErrorReporter.ReportNotInteractive(MyLog.Default.GetFilePath(), MyPerGameSettings.BasicGameInfo.GameAcronym, includeAdditionalLogs: true, null, isCrash: false, "Autogenerated", "Out of Storage", info);
				});
			};
		}
		if (Config.SyncRendering)
		{
			MyRandom.EnableDeterminism = true;
			MyFakes.ENABLE_HAVOK_MULTITHREADING = false;
			MyFakes.ENABLE_HAVOK_PARALLEL_SCHEDULING = false;
			MyRenderProxy.SetFrameTimeStep(1f / 60f);
			MyRenderProxy.Settings.IgnoreOcclusionQueries = !IsVideoRecordingEnabled;
			MyRenderProxy.SetSettingsDirty();
		}
		if (commandlineArgs != null)
		{
			if (commandlineArgs.Contains("-skipintro"))
			{
				MyPlatformGameSettings.ENABLE_LOGOS = false;
			}
			if (commandlineArgs.Contains("-suppressLoadingDialogs"))
			{
				SuppressLoadingDialogs = true;
			}
			int num = Array.IndexOf(commandlineArgs, "-bteditor");
		}
		UpdateThread = Thread.CurrentThread;
		MyScreenManager.UpdateThread = UpdateThread;
		MyScreenManager.OnValidateText = (Func<StringBuilder, string>)Delegate.Combine(MyScreenManager.OnValidateText, new Func<StringBuilder, string>(IsTextOffensive));
		MyScreenManager.FilterOffensiveText = (Func<string, string>)Delegate.Combine(MyScreenManager.FilterOffensiveText, new Func<string, string>(FilterOffensive));
		MyPrecalcComponent.UpdateThreadManagedId = UpdateThread.ManagedThreadId;
		InitializeRender(windowHandle);
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			Console.CancelKeyPress += Console_CancelKeyPress;
		}
		RegisterAssemblies(commandlineArgs);
		ProcessCommandLine(commandlineArgs);
		Log.WriteLine("MySandboxGame.Constructor() - START");
		Log.IncreaseIndent();
		Log.WriteLine("Game dir: " + MyFileSystem.ExePath);
		Log.WriteLine("Content dir: " + MyFileSystem.ContentPath);
		Static = this;
		MyLanguage.Instance.Init();
		MyGlobalTypeMetadata.Static.Init();
		Preallocate();
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			IPEndPoint iPEndPoint = new IPEndPoint(MyDedicatedServerOverrides.IpAddress ?? IPAddressExtensions.ParseOrAny(ConfigDedicated.IP), (ushort)(MyDedicatedServerOverrides.Port ?? ConfigDedicated.ServerPort));
			MyLog.Default.WriteLineAndConsole("Bind IP : " + iPEndPoint.ToString());
			FatalErrorDuringInit = !((MyDedicatedServerBase)(MyMultiplayer.Static = new MyDedicatedServer(iPEndPoint, FilterOffensive))).ServerStarted;
			if (FatalErrorDuringInit)
			{
				Exception ex = new Exception("Fatal error during dedicated server init see log for more information.");
				ex.Data["Silent"] = true;
				throw ex;
			}
		}
		if (Sandbox.Engine.Platform.Game.IsDedicated && !FatalErrorDuringInit)
		{
			(MyMultiplayer.Static as MyDedicatedServerBase).SendGameTagsToSteam();
		}
		SessionCompatHelper = Activator.CreateInstance(MyPerGameSettings.CompatHelperType) as MySessionCompatHelper;
		MyGameService.OnThreadpoolInitialized();
		if (!Sandbox.Engine.Platform.Game.IsDedicated && MyGameService.IsActive)
		{
			MyGameService.OnOverlayActivated += OverlayActivated;
			MyGameService.OnSignInStateChanged += OnSignInStateChanged;
		}
		MyCampaignManager.Static.Init();
		Log.DecreaseIndent();
		Log.WriteLine("MySandboxGame.Constructor() - END");
		if (MyFakes.OWN_ALL_ITEMS)
		{
			MyGameService.AddUnownedItems();
		}
		MyGameService.OnUserChanged += OnUserChanged;
		MyVRage.Platform.System.OnResuming += () =>
		{
			if (MySession.Static != null)
			{
				MySessionLoader.UnloadAndExitToMenu();
			}
		};
		MyVRage.Platform.System.LeaveSession += () =>
		{
			MySessionLoader.UnloadAndExitToMenu();
		};
		if (IsExiting)
		{
			ExitThreadSafe();
		}
		MyServiceManager.Instance.GetService<IMyTesterService>()?.Initialize();
	}

	public string FilterOffensive(string text)
	{
		if (!MyPlatformGameSettings.CONSOLE_COMPATIBLE)
		{
			MySession mySession = MySession.Static;
			if (mySession == null || !mySession.Settings.OffensiveWordsFiltering)
			{
				return text;
			}
		}
		return MyOffensiveWords.Instance.FixOffensiveString(text);
	}

	private string IsTextOffensive(StringBuilder sb)
	{
		if (!MyPlatformGameSettings.CONSOLE_COMPATIBLE)
		{
			MySession mySession = MySession.Static;
			if (mySession == null || !mySession.Settings.OffensiveWordsFiltering)
			{
				return null;
			}
		}
		return MyOffensiveWords.Instance.IsTextOffensive(sb);
	}

	private void OnUserChanged(bool differentUserLoggedIn)
	{
		if (!differentUserLoggedIn)
		{
			return;
		}
		bool flag = (MySession.Static != null) & differentUserLoggedIn;
		if (MyPlatformGameSettings.GAME_CONFIG_CLEAR_ON_USER_CHANGE)
		{
			Config.Clear();
		}
		if (flag)
		{
			MyAudio.Static.Mute = true;
			MyAudio.Static.StopMusic();
			MySessionLoader.UnloadAndExitToMenu();
		}
		MyGuiScreenMainMenuBase menuScreen = MyScreenManager.GetFirstScreenOfType<MyGuiScreenMainMenuBase>();
		if (menuScreen != null)
		{
			MyScreenManager.CloseAllScreensExceptThisOneAndAllTopMost(menuScreen);
		}
		MyMultiplayer.ReplicationLayer.SetLocalEndpoint(new EndpointId(Sync.MyId));
		if ((MySpaceAnalytics.Instance != null) & differentUserLoggedIn)
		{
			if (m_noUserMessageBox == null)
			{
				MySpaceAnalytics.Instance.ReportSessionEnd("UserChanged");
			}
			ulong num = InitAnalyticsUserId(out var tempId, out var oldTempId);
			if (num != 0L)
			{
				MySpaceAnalytics.Instance.StartSessionAndIdentifyPlayer(num, firstTimeRun: false, tempId);
			}
			if (oldTempId.HasValue)
			{
				MySpaceAnalytics.Instance.ReportAnalyticsIdChanged(oldTempId.Value, num);
			}
		}
		if (MyGameService.UserId != 0L)
		{
			bool syncLoad = true;
			MyGuiScreenMessageBox messageBox = null;
			if (flag)
			{
				syncLoad = false;
				messageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE, MyTexts.Get(MyCommonTexts.MessageBox_LoadingUserData));
				MyGuiSandbox.AddScreen(messageBox);
			}
			if (Config.UseCloudToSaveGame)
			{
				InitCloud(syncLoad, () =>
				{
					messageBox?.CloseScreen();
					menuScreen?.RecreateControls(constructor: false);
					if (menuScreen != null)
					{
						ShowIntroMessages();
					}
				});
			}
			else
			{
				messageBox?.CloseScreen();
				menuScreen?.RecreateControls(constructor: false);
				if (menuScreen != null)
				{
					ShowIntroMessages();
				}
			}
			MyGameService.LobbyJoinRequested -= Matchmaking_LobbyJoinRequest;
			MyGameService.LobbyJoinRequested += Matchmaking_LobbyJoinRequest;
			MyGameService.ServerChangeRequested -= Matchmaking_ServerChangeRequest;
			MyGameService.ServerChangeRequested += Matchmaking_ServerChangeRequest;
		}
		else if (menuScreen != null)
		{
			ShowIntroMessages();
		}
	}

	private void CheckNoUser()
	{
		if (MyGameService.UserId == 0L)
		{
			if (m_noUserMessageBox == null)
			{
				StringBuilder messageText = MyTexts.Get(MyCommonTexts.MessageBoxTextNoUser);
				m_noUserMessageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.NONE, messageText, MyTexts.Get(MyCommonTexts.MessageBoxCaptionUser));
				MyGuiSandbox.AddScreen(m_noUserMessageBox);
			}
		}
		else if (m_noUserMessageBox != null)
		{
			m_noUserMessageBox.CloseScreen();
			m_noUserMessageBox = null;
		}
	}

	protected virtual void InitializeRender(IntPtr windowHandle)
	{
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			GameRenderComponent = new MyGameRenderComponent();
			MyRenderDeviceSettings? settingsToTry = MyVideoSettingsManager.Initialize();
			StartRenderComponent(settingsToTry, windowHandle);
			m_windowCreatedEvent.WaitOne();
		}
	}

	private void Console_CancelKeyPress(object sender, ConsoleCancelEventArgs e)
	{
		e.Cancel = true;
		ExitThreadSafe();
	}

	public void Run(bool customRenderLoop = false, Action disposeSplashScreen = null)
	{
		if (FatalErrorDuringInit)
		{
			return;
		}
		if (GameRenderComponent != null)
		{
			MyVideoSettingsManager.LogApplicationInformation();
			MyVRage.Platform.System.LogEnvironmentInformation();
		}
		if ((1u & (Initialize() ? 1u : 0u)) == 0 && Sandbox.Engine.Platform.Game.IsDedicated && MySession.Static == null)
		{
			MyLog.Default.WriteLineAndConsole("Session can not start. Save is corrupted or not valid. See log file for more information.");
			return;
		}
		ProcessInvoke();
		disposeSplashScreen?.Invoke();
		LoadData_UpdateThread();
		foreach (IPlugin plugin in MyPlugins.Plugins)
		{
			Log.WriteLineAndConsole("Plugin Init: " + plugin.GetType());
			plugin.Init(this);
		}
		if (!customRenderLoop)
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.SharedRead))
			{
				RunLoop();
			}
			EndLoop();
		}
	}

	private void UpdateAudioSettings()
	{
		MyAudio.Static.EnableDoppler = Config.EnableDoppler;
		MyAudio.Static.VolumeMusic = Config.MusicVolume;
		MyAudio.Static.VolumeGame = Config.GameVolume;
		MyAudio.Static.VolumeHud = Config.GameVolume;
		MyAudio.Static.VolumeVoiceChat = Config.VoiceChatVolume;
		MyAudio.Static.EnableVoiceChat = Config.EnableVoiceChat;
		MyGuiAudio.HudWarnings = Config.HudWarnings;
	}

	public void UpdateUIScale()
	{
		float num = Config.SpriteMainViewportScale;
		if (MyVRage.Platform.System.ForcedUiRatio.HasValue)
		{
			num = MyVRage.Platform.System.ForcedUiRatio.Value;
		}
		MyGuiManager.UIScale = num;
		MyInput.Static.SetMousePositionScale(num);
		MyRenderProxy.SetSpriteMainViewportScale(num);
	}

	private void UpdateConfigFromCloud(bool syncLoad, Action onDone = null)
	{
		if (Config.UseCloudToSaveGame)
		{
			Config.LoadFromCloud(syncLoad, () =>
			{
				UpdateUIScale();
				UpdateAudioSettings();
				UpdateMouseCapture();
				MyLanguage.Instance.CurrentLanguage = Config.Language;
				MyGuiManager.CurrentLanguage = MyLanguage.Instance.CurrentLanguage;
				MyInput.Static.LoadControls(Config.ControlsGeneral, Config.ControlsButtons, Config.ControllerBindings);
				onDone.InvokeIfNotNull();
			});
		}
	}

	public void EndLoop()
	{
		MyLog.Default.WriteLineAndConsole("Exiting..");
		if (MySpaceAnalytics.Instance != null)
		{
			MySpaceAnalytics.Instance.ReportSessionEnd("EndLoop");
		}
		UnloadData_UpdateThread();
	}

	public virtual void SwitchSettings(MyRenderDeviceSettings settings)
	{
		MyRenderProxy.SwitchDeviceSettings(settings);
	}

	protected virtual void InitInput()
	{
		MyLog.Default.WriteLine("MyGuiGameControlsHelpers()");
		MyGuiGameControlsHelpers.Add(MyControlsSpace.FORWARD, new MyGuiDescriptor(MyCommonTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BACKWARD, new MyGuiDescriptor(MyCommonTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.STRAFE_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeLeft));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.STRAFE_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeRight));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROLL_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollLeft));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROLL_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollRight));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPRINT, new MyGuiDescriptor(MyCommonTexts.ControlName_HoldToSprint));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FirePrimaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FireSecondaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.JUMP, new MyGuiDescriptor(MyCommonTexts.ControlName_UpOrJump));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CROUCH, new MyGuiDescriptor(MyCommonTexts.ControlName_DownOrCrouch));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SWITCH_WALK, new MyGuiDescriptor(MyCommonTexts.ControlName_SwitchWalk));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.DAMPING, new MyGuiDescriptor(MySpaceTexts.ControlName_InertialDampenersOnOff));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.DAMPING_RELATIVE, new MyGuiDescriptor(MySpaceTexts.Dampeners_Relative));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.THRUSTS, new MyGuiDescriptor(MySpaceTexts.ControlName_Jetpack));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.HELMET, new MyGuiDescriptor(MySpaceTexts.ControlName_Helmet));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.USE, new MyGuiDescriptor(MyCommonTexts.ControlName_UseOrInteract));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOGGLE_REACTORS, new MyGuiDescriptor(MySpaceTexts.ControlName_PowerSwitchOnOff));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOGGLE_REACTORS_ALL, new MyGuiDescriptor(MySpaceTexts.ControlName_PowerSwitchOnOff_All));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TERMINAL, new MyGuiDescriptor(MySpaceTexts.ControlName_TerminalOrInventory));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.REMOTE_ACCESS_MENU, new MyGuiDescriptor(MySpaceTexts.Terminal_RemoteControl_Button));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.INVENTORY, new MyGuiDescriptor(MySpaceTexts.Inventory));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.HELP_SCREEN, new MyGuiDescriptor(MyCommonTexts.ControlName_Help));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.WARNING_SCREEN, new MyGuiDescriptor(MySpaceTexts.HelpScreen_Warnings));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ACTIVE_CONTRACT_SCREEN, new MyGuiDescriptor(MyCommonTexts.ControlName_ActiveContractScreen));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SUICIDE, new MyGuiDescriptor(MyCommonTexts.ControlName_Suicide));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAUSE_GAME, new MyGuiDescriptor(MyCommonTexts.ControlName_PauseGame, MyCommonTexts.ControlDescPauseGame));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROTATION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationLeft));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROTATION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationRight));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROTATION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationUp));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ROTATION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationDown));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CAMERA_MODE, new MyGuiDescriptor(MyCommonTexts.ControlName_FirstOrThirdPerson));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.HEADLIGHTS, new MyGuiDescriptor(MySpaceTexts.ControlName_ToggleHeadlights));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CHAT_SCREEN, new MyGuiDescriptor(MySpaceTexts.Chat_screen));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CONSOLE, new MyGuiDescriptor(MySpaceTexts.ControlName_Console));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SCREENSHOT, new MyGuiDescriptor(MyCommonTexts.ControlName_Screenshot));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.LOOKAROUND, new MyGuiDescriptor(MyCommonTexts.ControlName_HoldToLookAround));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.LANDING_GEAR, new MyGuiDescriptor(MySpaceTexts.ControlName_LandingGear));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.COLOR_PICKER, new MyGuiDescriptor(MySpaceTexts.ControlName_ColorPicker));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.QUICK_PICK_COLOR, new MyGuiDescriptor(MySpaceTexts.ControlName_QuickPickColor));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SWITCH_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_PreviousColor));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SWITCH_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_NextColor));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BUILD_SCREEN, new MyGuiDescriptor(MyCommonTexts.ControlName_ToolbarConfig));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BUFFS_SHOW_ALL, new MyGuiDescriptor(MySpaceTexts.SurvivalBuff_ViewBuffs));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_VERTICAL_POSITIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateVerticalPos));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_VERTICAL_NEGATIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateVerticalNeg));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_HORISONTAL_POSITIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateHorizontalPos));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_HORISONTAL_NEGATIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateHorizontalNeg));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_ROLL_POSITIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateRollPos));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_ROTATE_ROLL_NEGATIVE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeRotateRollNeg));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_COLOR_CHANGE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeColorChange));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BUILD_PLANNER, new MyGuiDescriptor(MyCommonTexts.ControlName_BuildPlanner));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_BUILDER_CUBESIZE_MODE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeSizeMode, MyCommonTexts.ControlName_CubeSizeMode_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SYMMETRY_SWITCH, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySwitch));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.USE_SYMMETRY, new MyGuiDescriptor(MySpaceTexts.ControlName_UseSymmetry));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUBE_DEFAULT_MOUNTPOINT, new MyGuiDescriptor(MySpaceTexts.ControlName_CubeDefaultMountpoint));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT1, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot1));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT2, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot2));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT3, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot3));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT4, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot4));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT5, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot5));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT6, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot6));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT7, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot7));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT8, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot8));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT9, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot9));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE1, new MyGuiDescriptor(MyCommonTexts.ControlName_Page1));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE2, new MyGuiDescriptor(MyCommonTexts.ControlName_Page2));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE3, new MyGuiDescriptor(MyCommonTexts.ControlName_Page3));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE4, new MyGuiDescriptor(MyCommonTexts.ControlName_Page4));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE5, new MyGuiDescriptor(MyCommonTexts.ControlName_Page5));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE6, new MyGuiDescriptor(MyCommonTexts.ControlName_Page6));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE7, new MyGuiDescriptor(MyCommonTexts.ControlName_Page7));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE8, new MyGuiDescriptor(MyCommonTexts.ControlName_Page8));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE9, new MyGuiDescriptor(MyCommonTexts.ControlName_Page9));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PAGE0, new MyGuiDescriptor(MyCommonTexts.ControlName_Page0));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOOLBAR_DOWN, new MyGuiDescriptor(MyCommonTexts.ControlName_ToolbarDown));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOOLBAR_UP, new MyGuiDescriptor(MyCommonTexts.ControlName_ToolbarUp));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOOLBAR_NEXT_ITEM, new MyGuiDescriptor(MyCommonTexts.ControlName_ToolbarNextItem));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOOLBAR_PREV_ITEM, new MyGuiDescriptor(MyCommonTexts.ControlName_ToolbarPreviousItem));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_NONE, new MyGuiDescriptor(MyCommonTexts.SpectatorControls_None, MySpaceTexts.SpectatorControls_None_Desc));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_DELTA, new MyGuiDescriptor(MyCommonTexts.SpectatorControls_Delta, MyCommonTexts.SpectatorControls_Delta_Desc));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_FREE, new MyGuiDescriptor(MyCommonTexts.SpectatorControls_Free, MySpaceTexts.SpectatorControls_Free_Desc));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_STATIC, new MyGuiDescriptor(MyCommonTexts.SpectatorControls_Static, MySpaceTexts.SpectatorControls_Static_Desc));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOGGLE_HUD, new MyGuiDescriptor(MyCommonTexts.ControlName_HudOnOff));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.VOXEL_HAND_SETTINGS, new MyGuiDescriptor(MyCommonTexts.ControlName_VoxelHandSettings));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CONTROL_MENU, new MyGuiDescriptor(MyCommonTexts.ControlName_ControlMenu));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.FREE_ROTATION, new MyGuiDescriptor(MySpaceTexts.StationRotation_Static, MySpaceTexts.StationRotation_Static_Desc));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.TOGGLE_SIGNALS, new MyGuiDescriptor(MyCommonTexts.ControlName_ToggleSignalsMode, MyCommonTexts.ControlName_ToggleSignalsMode_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.RELOAD, new MyGuiDescriptor(MyCommonTexts.ControlName_Reload, MyCommonTexts.ControlName_Reload_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_LOCK, new MyGuiDescriptor(MyCommonTexts.ControlName_SpectatorLock));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_SWITCHMODE, new MyGuiDescriptor(MyCommonTexts.ControlName_SpectatorSwitchMode));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_NEXTPLAYER, new MyGuiDescriptor(MyCommonTexts.ControlName_SpectatorNextPlayer));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPECTATOR_PREVPLAYER, new MyGuiDescriptor(MyCommonTexts.ControlName_SpectatorPrevPlayer));
		if (MyPerGameSettings.VoiceChatEnabled)
		{
			MyGuiGameControlsHelpers.Add(MyControlsSpace.VOICE_CHAT, new MyGuiDescriptor(MyCommonTexts.ControlName_VoiceChat));
		}
		MyGuiGameControlsHelpers.Add(MyControlsSpace.EXPORT_MODEL, new MyGuiDescriptor(MyCommonTexts.ControlDescExportModel));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.BLUEPRINTS_MENU, new MyGuiDescriptor(MySpaceTexts.BlueprintsScreen));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.ADMIN_MENU, new MyGuiDescriptor(MySpaceTexts.ControlMenuItemLabel_ShowAdminMenu));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.SPAWN_MENU, new MyGuiDescriptor(MySpaceTexts.ControlMenuItemLabel_ShowSpawnMenu));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PLAYERS_SCREEN, new MyGuiDescriptor(MySpaceTexts.ControlMenuItemLabel_ShowPlayers));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CREATE_BLUEPRINT, new MyGuiDescriptor(MySpaceTexts.CreateManageBlueprints));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CREATE_BLUEPRINT_DETACHED, new MyGuiDescriptor(MySpaceTexts.CreateBlueprintDetached));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CREATE_BLUEPRINT_MAGNETIC_LOCKS, new MyGuiDescriptor(MySpaceTexts.CreateBlueprintMagneticLocks));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.COPY_OBJECT, new MyGuiDescriptor(MySpaceTexts.CopyObject));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.COPY_OBJECT_DETACHED, new MyGuiDescriptor(MySpaceTexts.CopyObjectDetached));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.COPY_OBJECT_MAGNETIC_LOCKS, new MyGuiDescriptor(MySpaceTexts.CopyObjectMagneticLocks));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.PASTE_OBJECT, new MyGuiDescriptor(MySpaceTexts.PasteObject));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUT_OBJECT, new MyGuiDescriptor(MySpaceTexts.CutObject));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUT_OBJECT_DETACHED, new MyGuiDescriptor(MySpaceTexts.CutObjectDetached));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.CUT_OBJECT_MAGNETIC_LOCKS, new MyGuiDescriptor(MySpaceTexts.CutObjectDetachedMagneticLocks));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.DELETE_OBJECT, new MyGuiDescriptor(MySpaceTexts.DeleteObject));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.DELETE_OBJECT_DETACHED, new MyGuiDescriptor(MySpaceTexts.DeleteObjectDetached));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.DELETE_OBJECT_MAGNETIC_LOCKS, new MyGuiDescriptor(MySpaceTexts.DeleteObjectMagneticLocks));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.QUICK_LOAD_RECONNECT, new MyGuiDescriptor(MyCommonTexts.ControlDescQuickLoad));
		MyGuiGameControlsHelpers.Add(MyControlsSpace.QUICK_SAVE, new MyGuiDescriptor(MyCommonTexts.ControlDescQuickSave));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.MAIN_MENU, new MyGuiDescriptor(MyCommonTexts.ControlName_MainMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.INVENTORY, new MyGuiDescriptor(MySpaceTexts.Inventory));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.FORWARD, new MyGuiDescriptor(MyCommonTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.BACKWARD, new MyGuiDescriptor(MyCommonTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.USE, new MyGuiDescriptor(MyCommonTexts.ControlName_UseOrInteract));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.DAMPING, new MyGuiDescriptor(MySpaceTexts.ControlName_InertialDampenersOnOff));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.DAMPING_RELATIVE, new MyGuiDescriptor(MySpaceTexts.Dampeners_Relative));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.HEADLIGHTS, new MyGuiDescriptor(MySpaceTexts.ControlName_ToggleHeadlights));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.CAMERA_MODE, new MyGuiDescriptor(MyCommonTexts.ControlName_FirstOrThirdPerson));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.WARNING_SCREEN, new MyGuiDescriptor(MySpaceTexts.HelpScreen_Warnings));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.CAMERA_ZOOM_IN, new MyGuiDescriptor(MySpaceTexts.ControlName_CameraZoomIn));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.CAMERA_ZOOM_OUT, new MyGuiDescriptor(MySpaceTexts.ControlName_CameraZoomOut));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_BASE, MyControlsSpace.SYSTEM_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_SystemRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.JUMP, new MyGuiDescriptor(MySpaceTexts.ControlName_Jump));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.CROUCH, new MyGuiDescriptor(MySpaceTexts.ControlName_Crouch));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.STRAFE_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.STRAFE_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.ROTATION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.ROTATION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.ROTATION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.ROTATION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.THRUSTS, new MyGuiDescriptor(MySpaceTexts.ControlName_Jetpack));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.HELMET, new MyGuiDescriptor(MySpaceTexts.ControlName_Helmet));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.COLOR_PICKER, new MyGuiDescriptor(MySpaceTexts.ControlName_ColorPicker));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.TERMINAL, new MyGuiDescriptor(MySpaceTexts.ControlName_TerminalOrInventory));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.RELOAD, new MyGuiDescriptor(MyCommonTexts.ControlName_Reload, MyCommonTexts.ControlName_Reload_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.LOOK_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_LookUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.LOOK_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_LookDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.LOOK_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.LOOK_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.CONSUME_HEALTH, new MyGuiDescriptor(MySpaceTexts.ControlName_ConsumeHealth));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.BUILD_PLANNER_DEPOSIT_ORE, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerDepositOre));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.BUILD_PLANNER_ADD_COMPONNETS, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerAddComponents));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.BUILD_PLANNER_WITHDRAW_COMPONENTS, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerWithdrawComponents));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.FORWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_CHARACTER, MyControlsSpace.BACKWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.THRUSTS, new MyGuiDescriptor(MySpaceTexts.ControlName_Jetpack));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.HELMET, new MyGuiDescriptor(MySpaceTexts.ControlName_Helmet));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.COLOR_PICKER, new MyGuiDescriptor(MySpaceTexts.ControlName_ColorPicker));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.TERMINAL, new MyGuiDescriptor(MySpaceTexts.ControlName_TerminalOrInventory));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.RELOAD, new MyGuiDescriptor(MyCommonTexts.ControlName_Reload, MyCommonTexts.ControlName_Reload_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROLL_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROLL_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROTATION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROTATION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROTATION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.ROTATION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.STRAFE_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.STRAFE_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.JUMP, new MyGuiDescriptor(MySpaceTexts.ControlName_Up));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.CROUCH, new MyGuiDescriptor(MySpaceTexts.ControlName_Down));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.LOOK_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_LookUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.LOOK_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_LookDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.LOOK_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.LOOK_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.CONSUME_HEALTH, new MyGuiDescriptor(MySpaceTexts.ControlName_ConsumeHealth));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.BUILD_PLANNER_DEPOSIT_ORE, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerDepositOre));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.BUILD_PLANNER_ADD_COMPONNETS, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerAddComponents));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.BUILD_PLANNER_WITHDRAW_COMPONENTS, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlannerWithdrawComponents));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.BUILD_PLANNER, new MyGuiDescriptor(MySpaceTexts.ControlName_BuildPlanner));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.FORWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_JETPACK, MyControlsSpace.BACKWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROLL_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROLL_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROTATION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROTATION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROTATION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.ROTATION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.STRAFE_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.STRAFE_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.JUMP, new MyGuiDescriptor(MySpaceTexts.ControlName_Up));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.CROUCH, new MyGuiDescriptor(MySpaceTexts.ControlName_Down));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.LANDING_GEAR, new MyGuiDescriptor(MySpaceTexts.ControlName_LandingGear));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.TOGGLE_REACTORS, new MyGuiDescriptor(MySpaceTexts.ControlName_PowerSwitchOnOff));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.TOGGLE_REACTORS_ALL, new MyGuiDescriptor(MySpaceTexts.ControlName_PowerSwitchOnOff_All));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.THRUSTS, new MyGuiDescriptor(MySpaceTexts.ControlName_Jetpack));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.TERMINAL, new MyGuiDescriptor(MySpaceTexts.ControlName_TerminalOrInventory));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.LOOK_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_LookUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.LOOK_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_LookDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.LOOK_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.LOOK_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.FORWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.BACKWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.UP, new MyGuiDescriptor(MySpaceTexts.ControlName_Up));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPACESHIP, MyControlsSpace.DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_Down));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_LOCK, new MyGuiDescriptor(MyCommonTexts.ControlName_SpectatorLock));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.COLOR_PICKER, new MyGuiDescriptor(MySpaceTexts.ControlName_ColorPicker));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROLL_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROLL_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RollRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROTATION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROTATION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROTATION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.ROTATION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotationRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.STRAFE_LEFT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.STRAFE_RIGHT, new MyGuiDescriptor(MyCommonTexts.ControlName_StrafeRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.JUMP, new MyGuiDescriptor(MySpaceTexts.ControlName_Up));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.CROUCH, new MyGuiDescriptor(MySpaceTexts.ControlName_Down));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.LOOK_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_LookUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.LOOK_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_LookDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.LOOK_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.LOOK_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_LookRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_FOCUS_PLAYER, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorFocusPlayer));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_PLAYER_CONTROL, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorPlayerControl));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_TELEPORT, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorTeleport));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_SPEED_BOOST, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorSpeedBoost));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_CHANGE_SPEED_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorChangeSpeedDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_CHANGE_SPEED_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorChangeSpeedUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_CHANGE_ROTATION_SPEED_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorChangeRotationSpeedUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.SPECTATOR_CHANGE_ROTATION_SPEED_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_SpectatorChangeRotationSpeedDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.FORWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Forward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.CX_SPECTATOR, MyControlsSpace.BACKWARD, new MyGuiDescriptor(MySpaceTexts.ControlName_Backward));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FirePrimaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FireSecondaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.ADMIN_MENU, new MyGuiDescriptor(MySpaceTexts.ControlMenuItemLabel_ShowAdminMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.BLUEPRINTS_MENU, new MyGuiDescriptor(MySpaceTexts.BlueprintsScreen));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.TOGGLE_SIGNALS, new MyGuiDescriptor(MyCommonTexts.ControlName_ToggleSignalsMode, MyCommonTexts.ControlName_ToggleSignalsMode_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.SIGNALS_FULLY_VISIBLE, new MyGuiDescriptor(MyCommonTexts.ControlName_SignalsFullyVisible));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SWITCHER, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSwitcher));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SWITCHER_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSwitcherPageLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SWITCHER_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSwitcherPageRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SELECT_1, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSelect1));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SELECT_2, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSelect2));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SELECT_3, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSelect3));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.EMOTE_SELECT_4, new MyGuiDescriptor(MySpaceTexts.ControlName_EmoteSelect4));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BASE, MyControlsSpace.VOXEL_SELECT_SPHERE, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelSelectSphere));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FirePrimaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_FireSecondaryWeapon));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.ACTIVE_CONTRACT_SCREEN, new MyGuiDescriptor(MyCommonTexts.ControlName_ActiveContractScreen));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOGGLE_HUD, new MyGuiDescriptor(MyCommonTexts.ControlName_HudOnOff));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.CHAT_SCREEN, new MyGuiDescriptor(MySpaceTexts.Chat_screen));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOOL_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOOL_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOOL_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOOL_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_TOOLS, MyControlsSpace.PROGRESSION_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ProgressionMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.FREE_ROTATION, new MyGuiDescriptor(MySpaceTexts.StationRotation_Static, MySpaceTexts.StationRotation_Static_Desc));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.CUBE_BUILDER_CUBESIZE_MODE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeSizeMode, MyCommonTexts.ControlName_CubeSizeMode_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.USE_SYMMETRY, new MyGuiDescriptor(MySpaceTexts.ControlName_UseSymmetry));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.CUBE_DEFAULT_MOUNTPOINT, new MyGuiDescriptor(MySpaceTexts.ControlName_CubeDefaultMountpoint));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.SYMMETRY_SWITCH, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySwitch));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.BUILD_PLANNER, new MyGuiDescriptor(MyCommonTexts.ControlName_BuildPlanner));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_PlaceBlock));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_RemoveBlock));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.ROTATE_AXIS_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotateAxisLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.ROTATE_AXIS_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotateAxisRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.NEXT_BLOCK_STAGE, new MyGuiDescriptor(MySpaceTexts.ControlName_NextBlockStage));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.CHANGE_ROTATION_AXIS, new MyGuiDescriptor(MySpaceTexts.ControlName_ChangeRotationAxis));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.MOVE_FURTHER, new MyGuiDescriptor(MySpaceTexts.ControlName_MoveFurther));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.MOVE_CLOSER, new MyGuiDescriptor(MySpaceTexts.ControlName_MoveCloser));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_BUILD, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.FREE_ROTATION, new MyGuiDescriptor(MySpaceTexts.StationRotation_Static, MySpaceTexts.StationRotation_Static_Desc));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.CUBE_BUILDER_CUBESIZE_MODE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeSizeMode, MyCommonTexts.ControlName_CubeSizeMode_Tooltip));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SYMMETRY_SWITCH, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySwitch));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SYMMETRY_SETUP_CANCEL, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySetupCancel));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SYMMETRY_SETUP_REMOVE, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySetupRemove));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SYMMETRY_SETUP_ADD, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySetupAdd));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.SYMMETRY_SWITCH_ALTERNATIVE, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySwitchAlternative));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_SYMMETRY, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_HAND_SETTINGS, new MyGuiDescriptor(MyCommonTexts.ControlName_VoxelHandSettings));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelPlace));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelRemove));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_REVERT, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelRevert));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_PAINT, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelPaint));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_SCALE_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelScaleDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_SCALE_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelScaleUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_MATERIAL_SELECT, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelMaterialSelect));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.ROTATE_AXIS_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotateAxisRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.CHANGE_ROTATION_AXIS, new MyGuiDescriptor(MySpaceTexts.ControlName_ChangeRotationAxis));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_FURTHER, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelFurther));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.VOXEL_CLOSER, new MyGuiDescriptor(MySpaceTexts.ControlName_VoxelCloser));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_VOXEL, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.FREE_ROTATION, new MyGuiDescriptor(MySpaceTexts.StationRotation_Static, MySpaceTexts.StationRotation_Static_Desc));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.COPY_PASTE_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_CopyPasteAction));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.COPY_PASTE_CANCEL, new MyGuiDescriptor(MySpaceTexts.ControlName_CopyPasteCancel));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.ROTATE_AXIS_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotateAxisLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.ROTATE_AXIS_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_RotateAxisRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.CHANGE_ROTATION_AXIS, new MyGuiDescriptor(MySpaceTexts.ControlName_ChangeRotationAxis));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.SWITCH_BUILDING_MODE, new MyGuiDescriptor(MySpaceTexts.ControlName_SwitchBuildingMode));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.MOVE_FURTHER, new MyGuiDescriptor(MySpaceTexts.ControlName_MoveFurther));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.MOVE_CLOSER, new MyGuiDescriptor(MySpaceTexts.ControlName_MoveCloser));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_CLIPBOARD, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.COLOR_PICKER, new MyGuiDescriptor(MySpaceTexts.ControlName_ColorPicker));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.SLOT0, new MyGuiDescriptor(MyCommonTexts.ControlName_Slot0));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.SYMMETRY_SWITCH, new MyGuiDescriptor(MySpaceTexts.ControlName_SymmetrySwitch));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.CYCLE_SKIN_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_CycleSkinLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.CYCLE_SKIN_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_CycleSkinRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.CYCLE_COLOR_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_CycleColorRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.CYCLE_COLOR_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_CycleColorLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.COPY_COLOR, new MyGuiDescriptor(MySpaceTexts.ControlName_CopyColor));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.RECOLOR, new MyGuiDescriptor(MySpaceTexts.ControlName_Recolor));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.MEDIUM_COLOR_BRUSH, new MyGuiDescriptor(MySpaceTexts.ControlName_MediumColorBrush));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.LARGE_COLOR_BRUSH, new MyGuiDescriptor(MySpaceTexts.ControlName_LargeColorBrush));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.RECOLOR_WHOLE_GRID, new MyGuiDescriptor(MySpaceTexts.ControlName_RecolorWholeGrid));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_COLOR_PICKER, MyControlsSpace.TOOLBAR_RADIAL_MENU, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarRadialMenu));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.CUBE_COLOR_CHANGE, new MyGuiDescriptor(MyCommonTexts.ControlName_CubeColorChange));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.ACTIVE_CONTRACT_SCREEN, new MyGuiDescriptor(MyCommonTexts.ControlName_ActiveContractScreen));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.TOGGLE_HUD, new MyGuiDescriptor(MyCommonTexts.ControlName_HudOnOff));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.CHAT_SCREEN, new MyGuiDescriptor(MySpaceTexts.Chat_screen));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.BROADCASTING, new MyGuiDescriptor(MySpaceTexts.ControlName_Broadcasting));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.PRIMARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_PrimaryToolAction));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.SECONDARY_TOOL_ACTION, new MyGuiDescriptor(MySpaceTexts.ControlName_SecondaryToolAction));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.ACTION_UP, new MyGuiDescriptor(MySpaceTexts.ControlName_ActionUp));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.ACTION_DOWN, new MyGuiDescriptor(MySpaceTexts.ControlName_ActionDown));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.ACTION_LEFT, new MyGuiDescriptor(MySpaceTexts.ControlName_ActionLeft));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.ACTION_RIGHT, new MyGuiDescriptor(MySpaceTexts.ControlName_ActionRight));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.TOOLBAR_PREVIOUS, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarPrevious));
		MyGuiGameControlsHelpers.Add(MyControllerHelper.AX_ACTIONS, MyControlsSpace.TOOLBAR_NEXT, new MyGuiDescriptor(MySpaceTexts.ControlName_ToolbarNext));
		Dictionary<MyStringId, MyControl> dictionary = new Dictionary<MyStringId, MyControl>(MyStringId.Comparer);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.FORWARD, null, MyKeys.W);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.BACKWARD, null, MyKeys.S);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.STRAFE_LEFT, null, MyKeys.A);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.STRAFE_RIGHT, null, MyKeys.D);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROTATION_LEFT, null, MyKeys.Left);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROTATION_RIGHT, null, MyKeys.Right);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROTATION_UP, null, MyKeys.Up);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROTATION_DOWN, null, MyKeys.Down);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROLL_LEFT, null, MyKeys.Q);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.ROLL_RIGHT, null, MyKeys.E);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.SPRINT, null, MyKeys.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.SWITCH_WALK, null, MyKeys.CapsLock);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.JUMP, null, MyKeys.Space);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Navigation, MyControlsSpace.CROUCH, null, MyKeys.C);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.PRIMARY_TOOL_ACTION, MyMouseButtonsEnum.Left);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.SECONDARY_TOOL_ACTION, MyMouseButtonsEnum.Right);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.RELOAD, null, MyKeys.R);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.USE, null, MyKeys.F);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.HELMET, null, MyKeys.J);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.THRUSTS, null, MyKeys.X);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.DAMPING, null, MyKeys.Z);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.DAMPING_RELATIVE, null, MyKeys.Z, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.BROADCASTING, null, MyKeys.O);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.HEADLIGHTS, null, MyKeys.L);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.TERMINAL, null, MyKeys.K);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.REMOTE_ACCESS_MENU, null, MyKeys.K, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.INVENTORY, null, MyKeys.I);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems1, MyControlsSpace.SUICIDE, null, MyKeys.Back);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.BUILD_SCREEN, null, MyKeys.G);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_VERTICAL_POSITIVE, null, MyKeys.PageDown, MyKeys.D, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_VERTICAL_NEGATIVE, null, MyKeys.Delete, MyKeys.A, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_HORISONTAL_POSITIVE, null, MyKeys.Home, MyKeys.W, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_HORISONTAL_NEGATIVE, null, MyKeys.End, MyKeys.S, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_ROLL_POSITIVE, null, MyKeys.Insert, MyKeys.E, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_ROTATE_ROLL_NEGATIVE, null, MyKeys.PageUp, MyKeys.Q, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_COLOR_CHANGE, MyMouseButtonsEnum.Middle);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_DEFAULT_MOUNTPOINT, null, MyKeys.T);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.USE_SYMMETRY, null, MyKeys.N);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.SYMMETRY_SWITCH, null, MyKeys.M);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.FREE_ROTATION, null, MyKeys.B);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.BUILD_PLANNER, MyMouseButtonsEnum.Middle);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems2, MyControlsSpace.CUBE_BUILDER_CUBESIZE_MODE, null, MyKeys.R);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CREATE_BLUEPRINT, null, MyKeys.B, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CREATE_BLUEPRINT_DETACHED, null, MyKeys.B, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CREATE_BLUEPRINT_MAGNETIC_LOCKS, null, MyKeys.B, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.COPY_OBJECT, null, MyKeys.C, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.COPY_OBJECT_DETACHED, null, MyKeys.C, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.COPY_OBJECT_MAGNETIC_LOCKS, null, MyKeys.C, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.PASTE_OBJECT, null, MyKeys.V, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CUT_OBJECT, null, MyKeys.X, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CUT_OBJECT_DETACHED, null, MyKeys.X, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.CUT_OBJECT_MAGNETIC_LOCKS, null, MyKeys.X, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.DELETE_OBJECT, null, MyKeys.Delete, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.DELETE_OBJECT_DETACHED, null, MyKeys.Delete, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.GridManagement, MyControlsSpace.DELETE_OBJECT_MAGNETIC_LOCKS, null, MyKeys.Delete, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Shift | MyKeyboardModifiers.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.TOOLBAR_NEXT_ITEM);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.TOOLBAR_PREV_ITEM);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT1, null, MyKeys.D1);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT2, null, MyKeys.D2);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT3, null, MyKeys.D3);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT4, null, MyKeys.D4);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT5, null, MyKeys.D5);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT6, null, MyKeys.D6);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT7, null, MyKeys.D7);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT8, null, MyKeys.D8);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT9, null, MyKeys.D9);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Systems3, MyControlsSpace.SLOT0, null, MyKeys.D0, MyKeys.OemTilde);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.TOOLBAR_UP, null, MyKeys.OemPeriod);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.TOOLBAR_DOWN, null, MyKeys.OemComma);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE1, null, MyKeys.D1, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE2, null, MyKeys.D2, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE3, null, MyKeys.D3, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE4, null, MyKeys.D4, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE5, null, MyKeys.D5, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE6, null, MyKeys.D6, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE7, null, MyKeys.D7, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE8, null, MyKeys.D8, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE9, null, MyKeys.D9, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolbarPages, MyControlsSpace.PAGE0, null, MyKeys.D0, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.SWITCH_LEFT, null, MyKeys.OemOpenBrackets);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.SWITCH_RIGHT, null, MyKeys.OemCloseBrackets);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.LANDING_GEAR, null, MyKeys.P);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.TOGGLE_REACTORS, null, MyKeys.Y);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.TOGGLE_REACTORS_ALL, null, MyKeys.Y, null, MyKeyboardModifiers.Control);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.COLOR_PICKER, null, MyKeys.P);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.QUICK_PICK_COLOR, null, MyKeys.P, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.VOXEL_HAND_SETTINGS, null, MyKeys.K);
		if (MyPerGameSettings.VoiceChatEnabled)
		{
			AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.VOICE_CHAT, null, MyKeys.U);
		}
		if (MyPlatformGameSettings.ENABLE_MODEL_EXPORT_FEATURE)
		{
			AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.EXPORT_MODEL, null, MyKeys.E, null, MyKeyboardModifiers.Control | MyKeyboardModifiers.Alt);
		}
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.QUICK_LOAD_RECONNECT, null, MyKeys.F5);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.ToolsOrWeapons, MyControlsSpace.QUICK_SAVE, null, MyKeys.F5, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.PAUSE_GAME, null, MyKeys.Pause);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.HELP_SCREEN, null, MyKeys.F1);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.WARNING_SCREEN, null, MyKeys.F1, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.PLAYERS_SCREEN, null, MyKeys.F3);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.BLUEPRINTS_MENU, null, MyKeys.F10);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.ADMIN_MENU, null, MyKeys.F10, null, MyKeyboardModifiers.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.SPAWN_MENU, null, MyKeys.F10, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.CONTROL_MENU, null, MyKeys.OemMinus);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.ACTIVE_CONTRACT_SCREEN, null, MyKeys.OemSemicolon);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.CHAT_SCREEN, null, MyKeys.Enter);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.CONSOLE, null, MyKeys.OemTilde);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.UIScreens, MyControlsSpace.BUFFS_SHOW_ALL, null, MyKeys.B, null, MyKeyboardModifiers.Shift);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_NONE, null, MyKeys.F6);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_DELTA, null, MyKeys.F7);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_FREE, null, MyKeys.F8);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_STATIC, null, MyKeys.F9);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.CAMERA_MODE, null, MyKeys.V);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.LOOKAROUND, null, MyKeys.Alt);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SCREENSHOT, null, MyKeys.F4);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.TOGGLE_HUD, null, MyKeys.Tab);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.TOGGLE_SIGNALS, null, MyKeys.H);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_LOCK, null, MyKeys.Multiply);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_SWITCHMODE, null, MyKeys.Divide);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_NEXTPLAYER, null, MyKeys.Add);
		AddDefaultGameControl(dictionary, MyGuiControlTypeEnum.Spectator, MyControlsSpace.SPECTATOR_PREVPLAYER, null, MyKeys.Subtract);
		if (Sandbox.Engine.Platform.Game.IsDedicated || MyFakes.USE_NULL_INPUT_DRIVER)
		{
			MyInput.Initialize(new MyNullInput());
		}
		else if (MyFakes.USE_FAKE_INPUT)
		{
			MyInput.Initialize(new MyFakeInput(dictionary));
		}
		else
		{
			MyInput.Initialize(new MyVRageInput(MyVRage.Platform.Input, new MyKeysToString(), dictionary, MyFakes.ENABLE_F12_MENU, () =>
			{
				MyFakes.ENABLE_F12_MENU = true;
			}));
			MyInput.Static.SetMousePositionScale(Config.SpriteMainViewportScale);
		}
		MySpaceBindingCreator.RegisterEvaluators();
	}

	protected static MyControl AddDefaultGameControl(Dictionary<MyStringId, MyControl> self, MyGuiControlTypeEnum controlTypeEnum, MyStringId controlId, MyMouseButtonsEnum? mouse = null, MyKeys? key = null, MyKeys? key2 = null, MyKeyboardModifiers? keyModifiers = null, MyKeyboardModifiers? keyModifiers2 = null)
	{
		MyDescriptor gameControlHelper = MyGuiGameControlsHelpers.GetGameControlHelper(controlId);
		return self[controlId] = new MyControl(controlId, gameControlHelper.NameEnum, controlTypeEnum, mouse, key, null, key2, gameControlHelper.DescriptionEnum, keyModifiers, keyModifiers2);
	}

	private void InitJoystick()
	{
		List<MyJoystickInfo> list = MyInput.Static.EnumerateJoystickDevices();
		if (MyFakes.ENFORCE_CONTROLLER && list.Count > 0)
		{
			MyInput.Static.JoystickInstanceName = list[0].InstanceId;
		}
	}

	protected virtual void InitSteamWorkshop()
	{
		MyWorkshop.Init(new MyWorkshop.Category[15]
		{
			new MyWorkshop.Category
			{
				Id = "block",
				LocalizableName = MyCommonTexts.WorkshopTag_Block,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "skybox",
				LocalizableName = MyCommonTexts.WorkshopTag_Skybox,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "character",
				LocalizableName = MyCommonTexts.WorkshopTag_Character,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "animation",
				LocalizableName = MyCommonTexts.WorkshopTag_Animation,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "respawn ship",
				LocalizableName = MySpaceTexts.WorkshopTag_RespawnShip,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "production",
				LocalizableName = MySpaceTexts.WorkshopTag_Production,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "script",
				LocalizableName = MyCommonTexts.WorkshopTag_Script,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "modpack",
				LocalizableName = MyCommonTexts.WorkshopTag_ModPack,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "asteroid",
				LocalizableName = MySpaceTexts.WorkshopTag_Asteroid,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "planet",
				LocalizableName = MySpaceTexts.WorkshopTag_Planet,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "hud",
				LocalizableName = MySpaceTexts.WorkshopTag_Hud,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "other",
				LocalizableName = MyCommonTexts.WorkshopTag_Other,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "npc",
				LocalizableName = MyCommonTexts.WorkshopTag_Npc,
				IsVisibleForFilter = false
			},
			new MyWorkshop.Category
			{
				Id = "ServerScripts",
				LocalizableName = MyCommonTexts.WorkshopTag_ServerScripts,
				IsVisibleForFilter = false
			},
			new MyWorkshop.Category
			{
				Id = "font",
				LocalizableName = MyCommonTexts.WorkshopTag_Fonts,
				IsVisibleForFilter = false
			}
		}, new MyWorkshop.Category[5]
		{
			new MyWorkshop.Category
			{
				Id = "story",
				LocalizableName = MySpaceTexts.WorkshopTag_Story,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "pvp",
				LocalizableName = MySpaceTexts.WorkshopTag_PvP,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "exploration",
				LocalizableName = MySpaceTexts.WorkshopTag_Exploration,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "survival",
				LocalizableName = MySpaceTexts.WorkshopTag_Survival,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "other_world",
				LocalizableName = MyCommonTexts.WorkshopTag_Other,
				IsVisibleForFilter = true
			}
		}, new MyWorkshop.Category[4]
		{
			new MyWorkshop.Category
			{
				Id = "ship",
				LocalizableName = MySpaceTexts.WorkshopTag_Ship,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "rover",
				LocalizableName = MySpaceTexts.WorkshopTag_Rover,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "base",
				LocalizableName = MySpaceTexts.WorkshopTag_Base,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "other_blueprint",
				LocalizableName = MyCommonTexts.WorkshopTag_Other,
				IsVisibleForFilter = true
			}
		}, new MyWorkshop.Category[5]
		{
			new MyWorkshop.Category
			{
				Id = "story",
				LocalizableName = MySpaceTexts.WorkshopTag_Story,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "pvp",
				LocalizableName = MySpaceTexts.WorkshopTag_PvP,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "exploration",
				LocalizableName = MySpaceTexts.WorkshopTag_Exploration,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "survival",
				LocalizableName = MySpaceTexts.WorkshopTag_Survival,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "other_world",
				LocalizableName = MyCommonTexts.WorkshopTag_Other,
				IsVisibleForFilter = true
			}
		}, new MyWorkshop.Category[4]
		{
			new MyWorkshop.Category
			{
				Id = "inventory management",
				LocalizableName = MyCommonTexts.WorkshopTag_InventoryManagement,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "visualization",
				LocalizableName = MyCommonTexts.WorkshopTag_Visualization,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "autopilot",
				LocalizableName = MyCommonTexts.WorkshopTag_Autopilot,
				IsVisibleForFilter = true
			},
			new MyWorkshop.Category
			{
				Id = "other_script",
				LocalizableName = MyCommonTexts.WorkshopTag_Other,
				IsVisibleForFilter = true
			}
		});
	}

	private void RegisterAssemblies(string[] args)
	{
		MyPlugins.RegisterGameAssemblyFile(MyPerGameSettings.GameModAssembly);
		if (MyPerGameSettings.GameModBaseObjBuildersAssembly != null)
		{
			MyPlugins.RegisterBaseGameObjectBuildersAssemblyFile(MyPerGameSettings.GameModBaseObjBuildersAssembly);
		}
		MyPlugins.RegisterGameObjectBuildersAssemblyFile(MyPerGameSettings.GameModObjBuildersAssembly);
		MyPlugins.RegisterSandboxAssemblyFile(MyPerGameSettings.SandboxAssembly);
		MyPlugins.RegisterSandboxGameAssemblyFile(MyPerGameSettings.SandboxGameAssembly);
		MyPlugins.RegisterFromArgs(args, Sandbox.Engine.Platform.Game.IsDedicated);
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyPlugins.RegisterUserAssemblyFiles(ConfigDedicated.Plugins);
		}
		MyPlugins.Load();
	}

	private void ProcessCommandLine(string[] args)
	{
		if (args == null)
		{
			return;
		}
		for (int i = 0; i < args.Length; i++)
		{
			string obj = args[i];
			if (obj == "+connect_lobby" && args.Length > i + 1)
			{
				i++;
				if (ulong.TryParse(args[i], out var result))
				{
					m_joinLobbyId = result;
				}
			}
			if (obj == "+launch_scenario" && args.Length > i + 1)
			{
				i++;
				m_launchScenario = args[i];
			}
			if (obj == "+launch_scenario_instance" && args.Length > i + 1)
			{
				i++;
				m_launchScenarioInstance = args[i];
			}
			if (obj == "+launch_scenario_cross_platform" && args.Length > i + 1)
			{
				i++;
				m_launchScenarioCrossPlatform = true;
			}
			_ = obj == "+debugger";
		}
	}

	public void ShowIntroMessages()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			return;
		}
		MyGuiScreenMainMenuBase firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenMainMenuBase>();
		if (firstScreenOfType == null)
		{
			MyGuiSandbox.BackToMainMenu();
			firstScreenOfType = MyScreenManager.GetFirstScreenOfType<MyGuiScreenMainMenuBase>();
		}
		MyGuiScreenBase firstScreenOfType2 = MyScreenManager.GetFirstScreenOfType<MyGuiScreenGDPR>();
		if (MyFakes.ENABLE_GDPR_MESSAGE && (Config.GDPRConsentSent == false || !Config.GDPRConsentSent.HasValue))
		{
			if (firstScreenOfType2 == null)
			{
				MyGuiSandbox.AddScreen(new MyGuiScreenGDPR());
			}
		}
		else
		{
			firstScreenOfType2?.CloseScreen();
		}
		firstScreenOfType.CloseUserRelatedScreens();
		if (MyGameService.UserId != 0L)
		{
			firstScreenOfType.OpenUserRelatedScreens();
		}
		firstScreenOfType2 = MyScreenManager.GetFirstScreenOfType<MyGuiScreenWelcomeScreen>();
		if (MyFakes.ENABLE_WELCOME_SCREEN && Config.WelcomScreenCurrentStatus == MyConfig.WelcomeScreenStatus.NotSeen)
		{
			if (firstScreenOfType2 == null)
			{
				MyGuiSandbox.AddScreen(new MyGuiScreenWelcomeScreen());
			}
		}
		else
		{
			firstScreenOfType2?.CloseScreen();
		}
		if (ExperimentalOutOfMemoryCrash)
		{
			ExperimentalOutOfMemoryCrash = false;
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.YES_NO, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning), messageText: MyTexts.Get(MyCommonTexts.ExperimentalOutOfMemoryCrashMessageBox), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: OnExperimentalOutOfMemoryCrashMessageBox));
		}
		CheckNoUser();
	}

	private void InitCloud(bool syncLoad, Action onDone = null)
	{
		UpdateConfigFromCloud(syncLoad, () =>
		{
			MyLocalCache.UpdateLastSessionFromCloud();
			onDone.InvokeIfNotNull();
		});
	}

	private bool InitQuickLaunch()
	{
		if (MyVRage.Platform.Windows.Window != null && !MyFakes.ENABLE_HIDDEN_GAME_FORM)
		{
			MyVRage.Platform.Windows.Window.ShowAndFocus();
		}
		MyWorkshop.CancelToken cancelToken = new MyWorkshop.CancelToken();
		MyQuickLaunchType? myQuickLaunchType = null;
		InitCloud(syncLoad: true);
		MyRenderProxy.InitSubsystemConsume();
		IMyUGCService aggregate = MyGameService.WorkshopService.GetAggregate("mod.io");
		if (aggregate != null)
		{
			aggregate.IsConsentGiven = Config.ModIoConsent;
		}
		StringBuilder errorMsg = null;
		if (m_joinLobbyId.HasValue)
		{
			IMyLobby myLobby = MyGameService.CreateLobby(m_joinLobbyId.Value);
			if (myLobby.IsValid)
			{
				MyJoinGameHelper.JoinGame(myLobby);
				return true;
			}
			errorMsg = MyTexts.Get(MyCommonTexts.LobbyDoesntExist);
		}
		if (m_launchScenarioInstance != null)
		{
			if (MyCampaignManager.Static.RunCampaign(m_launchScenarioInstance, runAsInstance: true, m_launchScenarioCrossPlatform))
			{
				return true;
			}
			errorMsg = MyTexts.Get(MyCommonTexts.MessageBoxTextLoadWorldError);
		}
		if (MyGameService.CanQuickLaunch)
		{
			MyRenderProxy.CloseVideo(Static.IntroVideoId);
			MyGuiSandbox.BackToMainMenu();
			MyGameService.QuickLaunch();
			return true;
		}
		if (m_launchScenario != null)
		{
			if (MyCampaignManager.Static.RunCampaign(m_launchScenario, runAsInstance: false, m_launchScenarioCrossPlatform))
			{
				return true;
			}
			errorMsg = MyTexts.Get(MyCommonTexts.MessageBoxTextLoadWorldError);
		}
		if (myQuickLaunchType.HasValue && !Sandbox.Engine.Platform.Game.IsDedicated && string.IsNullOrEmpty(Sandbox.Engine.Platform.Game.ConnectToServer))
		{
			MyQuickLaunchType value = myQuickLaunchType.Value;
			if (value > MyQuickLaunchType.LAST_SANDBOX)
			{
				throw new InvalidBranchException();
			}
			MyGuiSandbox.AddScreen(new MyGuiScreenStartQuickLaunch(myQuickLaunchType.Value, MyCommonTexts.StartGameInProgressPleaseWait));
		}
		else if (MyPlatformGameSettings.ENABLE_LOGOS)
		{
			MyGuiSandbox.BackToIntroLogos(() =>
			{
				ShowIntroMessages();
				ShowErrorMessageBox();
			});
			MyGuiScreenInitialLoading.CloseInstance();
		}
		else
		{
			ShowIntroMessages();
			ShowErrorMessageBox();
		}
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			bool flag = false;
			if (string.IsNullOrWhiteSpace(ConfigDedicated.WorldName))
			{
				string.Concat(MyTexts.Get(MyCommonTexts.DefaultSaveName), DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
			}
			else
			{
				ConfigDedicated.WorldName.Trim();
			}
			try
			{
				string lastSessionPath = MyLocalCache.GetLastSessionPath();
				if (!Sandbox.Engine.Platform.Game.IgnoreLastSession && !ConfigDedicated.IgnoreLastSession && lastSessionPath != null)
				{
					MyLog.Default.WriteLineAndConsole("Loading last session " + lastSessionPath);
					MyObjectBuilder_Checkpoint myObjectBuilder_Checkpoint = MyLocalCache.LoadCheckpoint(lastSessionPath, out var sizeInBytes);
					if (myObjectBuilder_Checkpoint == null)
					{
						MyLog.Default.WriteLineAndConsole("LoadCheckpoint failed.");
						Static.Exit();
						return false;
					}
					if (myObjectBuilder_Checkpoint.Settings.MaxPlayers == 0)
					{
						MyLog.Default.WriteLineAndConsole("Server can not start. Max Players is 0.");
						Static.Exit();
						return false;
					}
					if (!MySession.IsCompatibleVersion(myObjectBuilder_Checkpoint))
					{
						MyLog.Default.WriteLineAndConsole(MyTexts.Get(MyCommonTexts.DialogTextIncompatibleWorldVersion).ToString());
						Static.Exit();
						return false;
					}
					if (!MySessionLoader.HasOnlyModsFromConsentedUGCs(myObjectBuilder_Checkpoint))
					{
						MySessionLoader.ShowUGCConsentNotAcceptedWarning(MySessionLoader.GetNonConsentedServiceNameInCheckpoint(myObjectBuilder_Checkpoint));
						MyLog.Default.WriteLineAndConsole("LoadCheckpoint failed. No UGC consent.");
						Static.Exit();
						return false;
					}
					MyWorkshop.ResultData result = MyWorkshop.DownloadWorldModsBlocking(myObjectBuilder_Checkpoint.Mods, cancelToken);
					if (result.Result != MyGameServiceCallResult.OK)
					{
						MyLog.Default.WriteLineAndConsole($"Unable to download mods. Result = {result.Result}");
						Static.Exit();
						return false;
					}
					CheckTotalModsSizeForConsoleCompatible(result);
					MySpaceAnalytics.Instance.SetWorldEntry(MySpaceAnalytics.Instance.WorldEntryUsed);
					MySession.Load(lastSessionPath, myObjectBuilder_Checkpoint, sizeInBytes);
					MySession.Static.StartServer(MyMultiplayer.Static);
				}
				else if (!string.IsNullOrEmpty(ConfigDedicated.LoadWorld))
				{
					string text = ConfigDedicated.LoadWorld;
					if (!Path.IsPathRooted(text))
					{
						text = Path.Combine(MyFileSystem.SavesPath, text);
					}
					if (Path.HasExtension(text) && File.Exists(text))
					{
						text = Path.GetDirectoryName(text);
					}
					if (Directory.Exists(text))
					{
						MySessionLoader.LoadDedicatedSession(text, cancelToken);
					}
					else
					{
						MyLog.Default.WriteLineAndConsole("World " + Path.GetFileName(ConfigDedicated.LoadWorld) + " not found.");
						MyLog.Default.WriteLineAndConsole("Creating new one with same name");
						flag = true;
						Path.GetFileName(ConfigDedicated.LoadWorld);
					}
				}
				else
				{
					flag = true;
				}
				if (flag)
				{
					MyObjectBuilder_SessionSettings sessionSettings = ConfigDedicated.SessionSettings;
					if (sessionSettings.MaxPlayers == 0)
					{
						MyLog.Default.WriteLineAndConsole("Server can not start. Max Players is 0.");
						Static.Exit();
						return false;
					}
					if (ConfigDedicated.PremadeCheckpointPath.ToLower().EndsWith(".scf"))
					{
						MyCampaignManager.Static.RunCampaign(ConfigDedicated.PremadeCheckpointPath, runAsInstance: true, ConfigDedicated.CrossPlatform);
					}
					else
					{
						string text2 = ConfigDedicated.PremadeCheckpointPath;
						if (Path.HasExtension(text2))
						{
							text2 = Path.GetDirectoryName(text2);
						}
						if (!MyFileSystem.DirectoryExists(text2))
						{
							MyLog.Default.WriteLineAndConsole("Cannot start new world - Premade world not found " + ConfigDedicated.PremadeCheckpointPath);
							Static.Exit();
							return false;
						}
						string text3 = MyLocalCache.GetSessionPathFromScenario(text2, ConfigDedicated.CrossPlatform, out var _);
						if (string.IsNullOrEmpty(text3))
						{
							text3 = text2;
						}
						if (Path.HasExtension(text3))
						{
							text3 = Path.GetDirectoryName(text3);
						}
						MyObjectBuilder_Checkpoint myObjectBuilder_Checkpoint2 = MyLocalCache.LoadCheckpoint(text3, out var sizeInBytes2);
						if (myObjectBuilder_Checkpoint2 == null)
						{
							MyLog.Default.WriteLineAndConsole("LoadCheckpoint failed.");
							Static.Exit();
							return false;
						}
						if (!MySessionLoader.HasOnlyModsFromConsentedUGCs(myObjectBuilder_Checkpoint2))
						{
							MySessionLoader.ShowUGCConsentNotAcceptedWarning(MySessionLoader.GetNonConsentedServiceNameInCheckpoint(myObjectBuilder_Checkpoint2));
							MyLog.Default.WriteLineAndConsole("LoadCheckpoint failed. No UGC consent.");
							Static.Exit();
							return false;
						}
						myObjectBuilder_Checkpoint2.Settings = sessionSettings;
						myObjectBuilder_Checkpoint2.SessionName = ConfigDedicated.WorldName;
						MyWorkshop.ResultData resultData = MyWorkshop.DownloadWorldModsBlocking(myObjectBuilder_Checkpoint2.Mods, cancelToken);
						if (resultData.Result != MyGameServiceCallResult.OK)
						{
							MyLog.Default.WriteLineAndConsole($"Unable to download mods. Result = {resultData}");
							Static.Exit();
							return false;
						}
						CheckTotalModsSizeForConsoleCompatible(resultData);
						MySession.Load(text3, myObjectBuilder_Checkpoint2, sizeInBytes2);
						MySession.Static.Save(Path.Combine(MyFileSystem.SavesPath, myObjectBuilder_Checkpoint2.SessionName.Replace(':', '-')));
						MySession.Static.StartServer(MyMultiplayer.Static);
					}
				}
			}
			catch (Exception ex)
			{
				MyLog.Default.WriteLineAndConsole("Exception while loading world: " + ex.Message);
				MyLog.Default.WriteLine(ex.StackTrace);
				Static.Exit();
				return false;
			}
		}
		if (!string.IsNullOrEmpty(Sandbox.Engine.Platform.Game.ConnectToServer) && MyGameService.IsActive)
		{
			MyGameService.OnPingServerResponded += ServerResponded;
			MyGameService.OnPingServerFailedToRespond += ServerFailedToRespond;
			MyGameService.PingServer(Sandbox.Engine.Platform.Game.ConnectToServer);
			Sandbox.Engine.Platform.Game.ConnectToServer = null;
		}
		return true;
		void ShowErrorMessageBox()
		{
			if (errorMsg != null)
			{
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionError), messageText: errorMsg));
			}
		}
	}

	internal static void CheckTotalModsSizeForConsoleCompatible(MyWorkshop.ResultData result)
	{
		if (!MyPlatformGameSettings.CONSOLE_COMPATIBLE || result.Mods == null)
		{
			return;
		}
		ulong num = 0uL;
		foreach (MyWorkshopItem mod in result.Mods)
		{
			num += mod.Size;
		}
		if (num > MyPlatformGameSettings.LIMIT_LOCAL_STORAGE_CACHE_BYTES)
		{
			MyLog.Default.WriteLineAndConsole($"Console compatibility disabled. Total mods size {num} is higher than limit: {MyPlatformGameSettings.LIMIT_LOCAL_STORAGE_CACHE_BYTES}");
			MyPlatformGameSettings.CONSOLE_COMPATIBLE = false;
		}
	}

	public void ServerResponded(object sender, MyGameServerItem serverItem)
	{
		MyLog.Default.WriteLineAndConsole("Server responded");
		CloseHandlers();
		MyJoinGameHelper.JoinGame(serverItem);
	}

	public void ServerFailedToRespond(object sender, object e)
	{
		MyLog.Default.WriteLineAndConsole("Server failed to respond");
		CloseHandlers();
	}

	private void CloseHandlers()
	{
		MyGameService.OnPingServerResponded -= ServerResponded;
		MyGameService.OnPingServerFailedToRespond -= ServerFailedToRespond;
	}

	public static void InitMultithreading()
	{
		MyDefaultLogInject.Init(Log.WriteLine);
		ProfilerShort.Init();
		string infoCPU = MyVRage.Platform.System.GetInfoCPU(out var _, out var physicalCores);
		bool amd = infoCPU.StartsWith("AMD") || infoCPU.StartsWith("Xbox") || infoCPU.StartsWith("PS") || infoCPU.Contains("12900");
		if (!Sandbox.Engine.Platform.Game.IsDedicated && Config.SyncRendering)
		{
			MyFakes.FORCE_NO_WORKER = true;
		}
		NumberOfCores = Environment.ProcessorCount;
		if (NumberOfCores > 8 && physicalCores != 0)
		{
			NumberOfCores = (int)physicalCores;
		}
		Log.WriteLine("Found processor count: " + NumberOfCores);
		NumberOfCores = MyUtils.GetClampInt(NumberOfCores, 1, 16);
		Log.WriteLine("Using processor count: " + NumberOfCores);
		if (MyFakes.FORCE_SINGLE_WORKER)
		{
			ParallelTasks.Parallel.Scheduler = new FixedPriorityScheduler(1, ThreadPriority.Normal);
		}
		else if (MyFakes.FORCE_NO_WORKER)
		{
			ParallelTasks.Parallel.Scheduler = new FakeTaskScheduler();
		}
		else
		{
			ParallelTasks.Parallel.Scheduler = new PrioritizedScheduler(Math.Max(NumberOfCores / 2, 1), amd, MyVRage.Platform.System.ExplicitWorkerSetup);
		}
	}

	private void OnExit()
	{
		if (MySession.Static != null && MySpaceAnalytics.Instance != null)
		{
			MySpaceAnalytics.Instance.ReportMinedStats();
			MySpaceAnalytics.Instance.ReportEmotesStats();
			MySpaceAnalytics.Instance.ReportBlocksStats();
			MySpaceAnalytics.Instance.ReportNetworkStats();
			MySpaceAnalytics.Instance.ReportWorldEnd();
			MySpaceAnalytics.Instance.ReportSessionEnd("Window closed");
		}
		ExitThreadSafe();
	}

	protected virtual IVRageWindow InitializeRenderThread()
	{
		DrawThread = Thread.CurrentThread;
		MyVRage.Platform.Windows.CreateWindow(MyPerGameSettings.GameName, MyPerGameSettings.GameIcon, (Config.Language == MyLanguagesEnum.ChineseChina) ? typeof(MyGuiControlContextMenu) : null);
		form = MyVRage.Platform.Windows.Window;
		MyVRage.Platform.Windows.Window.OnExit += OnExit;
		MyVRage.Platform.Windows.Window.OnManualWindowCloseRequest += Window_OnManualWindowCloseRequest;
		UpdateMouseCapture();
		if (Config.SyncRendering)
		{
			MyViewport viewport = new MyViewport(0f, 0f, Config.ScreenWidth.Value, Config.ScreenHeight.Value);
			RenderThread_SizeChanged((int)viewport.Width, (int)viewport.Height, viewport);
		}
		return form;
	}

	private void Window_OnManualWindowCloseRequest()
	{
		if (!MyAsyncSaving.InProgress && MySession.Static != null && Sync.IsServer && (MySession.Static == null || MySession.Static.Settings.EnableSaving))
		{
			Static.Invoke(() =>
			{
				MyGuiScreenMessageBox myGuiScreenMessageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.YES_NO, MyTexts.Get(MyCommonTexts.MessageBoxTextDoYouWantToSaveYourProgress), MyTexts.Get(MyCommonTexts.MessageBoxCaptionPleaseConfirm), null, null, null, null, OnSaveWorldMessageBoxCallback);
				myGuiScreenMessageBox.SkipTransition = true;
				myGuiScreenMessageBox.InstantClose = false;
				MyGuiSandbox.AddScreen(myGuiScreenMessageBox);
			}, "Window_OnManualWindowCloseRequest");
		}
		else
		{
			MyVRage.Platform.Windows.Window.Hide();
			MyVRage.Platform.Windows.Window.CloseManually();
		}
	}

	private void OnSaveWorldMessageBoxCallback(MyGuiScreenMessageBox.ResultEnum callbackReturn)
	{
		MySpaceAnalytics.Instance.ReportMinedStats();
		MySpaceAnalytics.Instance.ReportEmotesStats();
		MySpaceAnalytics.Instance.ReportBlocksStats();
		MySpaceAnalytics.Instance.ReportNetworkStats();
		MySpaceAnalytics.Instance.ReportWorldEnd();
		MySpaceAnalytics.Instance.ReportSessionEnd("Window closed");
		if (callbackReturn == MyGuiScreenMessageBox.ResultEnum.YES)
		{
			MySession.Static.Save();
			ExitThreadSafe();
		}
		else
		{
			ExitThreadSafe();
		}
	}

	protected void RenderThread_SizeChanged(int width, int height, MyViewport viewport)
	{
		OnScreenSize?.Invoke(new Vector2I(width, height));
		Invoke(() =>
		{
			UpdateScreenSize(width, height, viewport);
		}, "MySandboxGame::UpdateScreenSize");
	}

	protected void RenderThread_BeforeDraw()
	{
		MyFpsManager.Update();
	}

	private void ShowUpdateDriverDialog(MyAdapterInfo adapter)
	{
		switch (MyErrorReporter.ReportOldDrivers(MyPerGameSettings.GameName, adapter.DeviceName, adapter.DriverUpdateLink))
		{
		case VRage.MessageBoxResult.Yes:
			ExitThreadSafe();
			MyVRage.Platform.System.OpenUrl(adapter.DriverUpdateLink);
			break;
		case VRage.MessageBoxResult.No:
			Config.DisableUpdateDriverNotification = true;
			Config.Save();
			break;
		default:
			_ = 2;
			break;
		}
	}

	protected virtual void CheckGraphicsCard(MyRenderMessageVideoAdaptersResponse msgVideoAdapters)
	{
		MyAdapterInfo adapter = msgVideoAdapters.Adapters[MyVideoSettingsManager.CurrentDeviceSettings.AdapterOrdinal];
		if (MyGpuIds.IsUnsupported(adapter.VendorId, adapter.DeviceId) || MyGpuIds.IsUnderMinimum(adapter.VendorId, adapter.DeviceId))
		{
			Log.WriteLine("Error: It seems that your graphics card is currently unsupported or it does not meet minimum requirements.");
			Log.WriteLine($"Graphics card name: {adapter.Name}, vendor id: 0x{adapter.VendorId:X}, device id: 0x{adapter.DeviceId:X}.");
			MyErrorReporter.ReportNotCompatibleGPU(MyPerGameSettings.GameName, Log.GetFilePath(), MyPerGameSettings.MinimumRequirementsPage);
		}
		if (Config.DisableUpdateDriverNotification)
		{
			return;
		}
		if (!adapter.IsNvidiaNotebookGpu)
		{
			if (adapter.DriverUpdateNecessary)
			{
				ShowUpdateDriverDialog(adapter);
			}
			return;
		}
		for (int i = 0; i < msgVideoAdapters.Adapters.Length; i++)
		{
			adapter = msgVideoAdapters.Adapters[i];
			if (adapter.DriverUpdateNecessary)
			{
				ShowUpdateDriverDialog(adapter);
			}
		}
	}

	protected virtual bool Initialize()
	{
		bool flag = true;
		Log.WriteLine("MySandboxGame.Initialize() - START");
		Log.IncreaseIndent();
		Log.WriteLine("Installed DLCs: ");
		Log.IncreaseIndent();
		MyActivity.Init();
		Log.DecreaseIndent();
		MyNetworkMonitor.Init();
		InitInput();
		InitSteamWorkshop();
		LoadData();
		List<MyDlcPackage> list = new List<MyDlcPackage>();
		foreach (KeyValuePair<uint, MyDlcDefinition> dLC in MyDLCs.DLCs)
		{
			list.Add(new MyDlcPackage
			{
				AppId = dLC.Value.AppId,
				XboxPackageId = dLC.Value.XboxPackageId,
				XboxStoreId = dLC.Value.XboxStoreId,
				Ps4ProductIds = dLC.Value.Ps4ProductIds,
				Ps5ProductIds = dLC.Value.Ps5ProductIds
			});
		}
		MyGameService.AddDlcPackages(list);
		if (!Sync.IsDedicated)
		{
			foreach (KeyValuePair<uint, MyDlcDefinition> dLC2 in MyDLCs.DLCs)
			{
				if (MyGameService.IsDlcInstalled(dLC2.Value.AppId))
				{
					Log.WriteLine($"{MyTexts.GetString(dLC2.Value.DisplayName)} ({dLC2.Value.AppId})");
				}
			}
		}
		MyOffensiveWordsDefinition offensiveWordsForPlatform = MyDefinitionManager.Static.GetOffensiveWordsForPlatform();
		MyOffensiveWords.Instance.Init(offensiveWordsForPlatform?.Blacklist, offensiveWordsForPlatform?.Whitelist);
		MyVisualScriptingProxy.Init();
		MyVisualScriptingProxy.RegisterLogicProvider(typeof(VRage.Game.VisualScripting.MyVisualScriptLogicProvider));
		MyVisualScriptingProxy.RegisterLogicProvider(typeof(Sandbox.Game.MyVisualScriptLogicProvider));
		flag &= InitQuickLaunch();
		MyObjectBuilder_ProfilerSnapshot.SetDelegates();
		InitServices();
		AttachCrashReportFiles();
		Log.DecreaseIndent();
		Log.WriteLine("MySandboxGame.Initialize() - END");
		MyAudio.Static.CanUseDebug = MyFakes.ENABLE_F12_MENU;
		CleanWorkshopBrowserDirectory();
		CleanLocalStorageCacheDirectory();
		return flag;
	}

	private void CleanLocalStorageCacheDirectory()
	{
		if (!MyPlatformGameSettings.ENABLE_LOCAL_STORAGE_CACHE_LIMIT)
		{
			return;
		}
		if (Directory.Exists(MyFileSystem.ModsCachePath) && MyFileSystem.GetStorageSize(MyFileSystem.ModsCachePath) > MyPlatformGameSettings.LIMIT_LOCAL_STORAGE_CACHE_BYTES)
		{
			Log.WriteLine("Cleaning Mods Cache Directory");
			foreach (string item in Directory.EnumerateFiles(MyFileSystem.ModsCachePath))
			{
				File.Delete(item);
			}
		}
		ParallelTasks.Parallel.Start(() =>
		{
			MyWorkshop.UpdateLocalStorageCacheSize();
		});
	}

	private static void CleanWorkshopBrowserDirectory()
	{
		if (!Directory.Exists(MyFileSystem.WorkshopBrowserPath) || MyFileSystem.GetStorageSize(MyFileSystem.WorkshopBrowserPath) <= MyPlatformGameSettings.LIMIT_LOCAL_STORAGE_WORKSHOP_BROWSER_BYTES)
		{
			return;
		}
		Log.WriteLine("Cleaning Workshop Browser Directory");
		foreach (string item in Directory.EnumerateFiles(MyFileSystem.WorkshopBrowserPath))
		{
			File.Delete(item);
		}
	}

	private static void AttachCrashReportFiles()
	{
		string filePath = Log.GetFilePath();
		string filePath2 = MyRenderProxy.Log.GetFilePath();
		List<string> list = new List<string>();
		list.Add(Config.FilePath);
		if (MyPlatformGameSettings.BACKUP_INIT_LOG)
		{
			list.Add(BackupLog("BackupGameLog", filePath));
			list.Add(BackupLog("BackupVrageLog", filePath2));
		}
		list.Add(filePath);
		list.Add(filePath2);
		MyVRage.Platform.CrashReporting.AttachFiles(list.ToArray());
	}

	private static string BackupLog(string backupLogName, string originalLog)
	{
		string text = Path.GetDirectoryName(originalLog) + "/" + backupLogName + ".txt";
		if (File.Exists(text))
		{
			File.Delete(text);
		}
		using FileStream destination = File.OpenWrite(text);
		using FileStream fileStream = File.OpenRead(originalLog);
		fileStream.CopyTo(destination);
		return text;
	}

	protected virtual void InitServices()
	{
	}

	protected virtual void StartRenderComponent(MyRenderDeviceSettings? settingsToTry, IntPtr windowHandle)
	{
		if (settingsToTry.HasValue)
		{
			MyRenderDeviceSettings value = settingsToTry.Value;
			value.DisableWindowedModeForOldDriver = Config.DisableUpdateDriverNotification;
			settingsToTry = value;
		}
		if (Config.SyncRendering)
		{
			GameRenderComponent.StartSync(m_gameTimer, InitializeRenderThread(), settingsToTry, MyPerGameSettings.MaxFrameRate);
		}
		else
		{
			GameRenderComponent.Start(m_gameTimer, InitializeRenderThread, settingsToTry, MyPerGameSettings.MaxFrameRate);
		}
		GameRenderComponent.RenderThread.SizeChanged += RenderThread_SizeChanged;
		GameRenderComponent.RenderThread.BeforeDraw += RenderThread_BeforeDraw;
	}

	public static void UpdateScreenSize(int width, int height, MyViewport viewport)
	{
		ScreenSize = new Vector2I(width, height);
		ScreenSizeHalf = new Vector2I(ScreenSize.X / 2, ScreenSize.Y / 2);
		ScreenViewport = viewport;
		if (MyGuiManager.UpdateScreenSize(ScreenSize, ScreenSizeHalf, MyVideoSettingsManager.IsTripleHead(ScreenSize)))
		{
			MyScreenManager.RecreateControls();
		}
		if (MySector.MainCamera != null)
		{
			MySector.MainCamera.UpdateScreenSize(ScreenViewport);
		}
		CanShowHotfixPopup = true;
		CanShowWhitelistPopup = true;
	}

	private static void Preallocate()
	{
		Log.WriteLine("Preallocate - START");
		Log.IncreaseIndent();
		Type[] types = new Type[6]
		{
			typeof(MyEntities),
			typeof(MyObjectBuilder_Base),
			typeof(MyTransparentGeometry),
			typeof(MyCubeGridDeformationTables),
			typeof(MyMath),
			typeof(MySimpleObjectDraw)
		};
		try
		{
			PreloadTypesFrom(MyPlugins.GameAssembly);
			PreloadTypesFrom(MyPlugins.SandboxAssembly);
			PreloadTypesFrom(MyPlugins.UserAssemblies);
			ForceStaticCtor(types);
			PreloadTypesFrom(typeof(MySandboxGame).Assembly);
		}
		catch (ReflectionTypeLoadException ex)
		{
			StringBuilder stringBuilder = new StringBuilder();
			Exception[] loaderExceptions = ex.LoaderExceptions;
			foreach (Exception ex2 in loaderExceptions)
			{
				stringBuilder.AppendLine(ex2.Message);
				if (ex2 is FileNotFoundException)
				{
					FileNotFoundException ex3 = ex2 as FileNotFoundException;
					if (!string.IsNullOrEmpty(ex3.FusionLog))
					{
						stringBuilder.AppendLine("Fusion Log:");
						stringBuilder.AppendLine(ex3.FusionLog);
					}
				}
				stringBuilder.AppendLine();
			}
			stringBuilder.ToString();
		}
		Log.DecreaseIndent();
		Log.WriteLine("Preallocate - END");
	}

	private static void PreloadTypesFrom(Assembly[] assemblies)
	{
		if (assemblies != null)
		{
			for (int i = 0; i < assemblies.Length; i++)
			{
				PreloadTypesFrom(assemblies[i]);
			}
		}
	}

	private static void PreloadTypesFrom(Assembly assembly)
	{
		if (assembly != null)
		{
			ForceStaticCtor((from type in assembly.GetTypes()
				where Attribute.IsDefined(type, typeof(PreloadRequiredAttribute))
				select type).ToArray());
		}
	}

	public static void ForceStaticCtor(Type[] types)
	{
		foreach (Type type in types)
		{
			Log.WriteLine(type.Name + " - START");
			RuntimeHelpers.RunClassConstructor(type.TypeHandle);
			Log.WriteLine(type.Name + " - END");
		}
	}

	private void LoadData()
	{
		if (MySession.Static != null)
		{
			MySession.Static.SetAsNotReady();
		}
		else if (MyAudio.Static != null)
		{
			MyAudio.Static.Mute = false;
		}
		if (MyInput.Static != null)
		{
			MyInput.Static.LoadContent();
		}
		if (!MyInput.Static.IsDirectInputInitialized)
		{
			MyMessageBox.Show(MyTexts.GetString(MyCoreTexts.Error_DirectInputNotInitialized_Description), MyTexts.GetString(MyCoreTexts.Error_DirectInputNotInitialized), MessageBoxOptions.IconExclamation);
			throw new ApplicationException("DirectX Input was not initialized. See previous errors in log for more information.");
		}
		if (m_hkShapeSharedCriticalSection == null)
		{
			m_hkShapeSharedCriticalSection = MyVRage.Platform.System.CreateSharedCriticalSection(spinLock: false);
		}
		HkBaseSystem.Init(16777216, LogWriter, deepProfiling: false, m_hkShapeSharedCriticalSection);
		WriteHavokCodeToLog();
		ParallelTasks.Parallel.StartOnEachWorker(() =>
		{
			HkBaseSystem.InitThread(Thread.CurrentThread.Name);
		});
		MyPhysicsDebugDraw.DebugGeometry = new HkGeometry();
		Log.WriteLine("MySandboxGame.LoadData() - START");
		Log.IncreaseIndent();
		if (MyDefinitionManager.Static.GetScenarioDefinitions().Count == 0)
		{
			MyDefinitionManager.Static.LoadScenarios();
		}
		MyDefinitionManager.Static.PreloadDefinitions();
		MyAudioInitParams initParams = default;
		IMyAudio instance;
		if (!Sandbox.Engine.Platform.Game.IsDedicated && !MyFakes.USE_NULL_AUDIO_DRIVER)
		{
			instance = MyVRage.Platform.Audio;
		}
		else
		{
			IMyAudio myAudio = new MyNullAudio();
			instance = myAudio;
		}
		initParams.Instance = instance;
		initParams.SimulateNoSoundCard = MyFakes.SIMULATE_NO_SOUND_CARD;
		initParams.DisablePooling = MyFakes.DISABLE_SOUND_POOLING;
		initParams.CacheLoaded = true;
		initParams.OnSoundError = MyAudioExtensions.OnSoundError;
		MyAudio.LoadData(initParams, MyAudioExtensions.GetSoundDataFromDefinitions(), MyAudioExtensions.GetEffectData());
		if (MyPerGameSettings.UseVolumeLimiter)
		{
			MyAudio.Static.UseVolumeLimiter = true;
		}
		if (MyPerGameSettings.UseSameSoundLimiter)
		{
			MyAudio.Static.UseSameSoundLimiter = true;
			MyAudio.Static.SetSameSoundLimiter();
		}
		if (MyPerGameSettings.UseReverbEffect && MyFakes.AUDIO_ENABLE_REVERB)
		{
			if (Config.EnableReverb && MyAudio.Static.SampleRate > MyAudio.MAX_SAMPLE_RATE)
			{
				Config.EnableReverb = false;
			}
			else
			{
				MyAudio.Static.EnableReverb = Config.EnableReverb;
			}
		}
		else
		{
			Config.EnableReverb = false;
			MyAudio.Static.EnableReverb = false;
		}
		UpdateUIScale();
		UpdateAudioSettings();
		MyGuiSoundManager.Audio = MyGuiAudio.Static;
		StartPreload();
		if (EmptyKeys.UserInterface.Engine.Instance != null && EmptyKeys.UserInterface.Engine.Instance.AudioDevice is MyAudioDevice myAudioDevice)
		{
			myAudioDevice.GuiAudio = MyGuiAudio.Static;
		}
		MyLocalization.Initialize();
		MyGuiSandbox.LoadData(Sandbox.Engine.Platform.Game.IsDedicated);
		LoadGui();
		m_dataLoadedDebug = true;
		if (!Sandbox.Engine.Platform.Game.IsDedicated && MyGameService.IsActive)
		{
			MyGameService.LobbyJoinRequested += Matchmaking_LobbyJoinRequest;
			MyGameService.ServerChangeRequested += Matchmaking_ServerChangeRequest;
			if (MyPlatformGameSettings.REFRESH_EOS_JOIN_REQUEST_EVENTS_ON_WAKEUP)
			{
				MyVRage.Platform.System.OnResuming += System_OnResuming;
			}
		}
		MySpaceBindingCreator.CreateBindingDefault();
		MyInput.Static.LoadData(Config.ControlsGeneral, Config.ControlsButtons, Config.ControllerBindings);
		InitJoystick();
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyParticlesManager.Enabled = false;
		}
		Func<Vector3D, Vector3> func = MyGravityProviderSystem.CalculateTotalGravityInPoint;
		MyRenderProxy.SetGravityProvider(func);
		MyParticlesManager.CalculateGravityInPoint = func;
		MySectorWeatherComponent.CalculateGravityInPoint = func;
		Log.DecreaseIndent();
		Log.WriteLine("MySandboxGame.LoadData() - END");
		InitModAPI();
		MyPositionComponentBase.OnReportInvalidMatrix = (Action<VRage.ModAPI.IMyEntity>)Delegate.Combine(MyPositionComponentBase.OnReportInvalidMatrix, new Action<VRage.ModAPI.IMyEntity>(ReportInvalidMatrix));
		OnGameLoaded?.Invoke(this, null);
	}

	private void System_OnResuming()
	{
		if (!Sandbox.Engine.Platform.Game.IsDedicated && MyGameService.IsActive)
		{
			MyGameService.LobbyJoinRequested -= Matchmaking_LobbyJoinRequest;
			MyGameService.ServerChangeRequested -= Matchmaking_ServerChangeRequest;
			MyGameService.LobbyJoinRequested += Matchmaking_LobbyJoinRequest;
			MyGameService.ServerChangeRequested += Matchmaking_ServerChangeRequest;
		}
	}

	private void ReportInvalidMatrix(VRage.Game.ModAPI.Ingame.IMyEntity entity)
	{
		if (entity is MyEntity && Sandbox.Engine.Platform.Game.IsDedicated && MyPerGameSettings.SendLogToKeen)
		{
			if (MySession.Static.Players.GetEntityController((MyEntity)entity) == null)
			{
				Log.Error(entity.Name ?? string.Concat(entity, " with ID:", entity.EntityId, " has invalid world matrix! Deleted."));
				((MyEntity)entity).Close();
			}
			MyReportException ex = new MyReportException();
			MyLog.Default.WriteLineAndConsole("Exception with invalid matrix");
			MyLog.Default.WriteLine(ex.ToString());
			MyLog.Default.WriteLine(Environment.StackTrace);
			PerformNotInteractiveReport?.Invoke(includeAdditionalLogs: true);
		}
	}

	public static void StartPreload()
	{
		m_currentPreloadingTask?.WaitOrExecute();
		m_currentPreloadingTask = ParallelTasks.Parallel.Start(PerformPreloading);
	}

	public static void WaitForPreload()
	{
		m_currentPreloadingTask?.WaitOrExecute();
	}

	private static void PerformPreloading()
	{
		Log.WriteLine("MySandboxGame.PerformPreload() - START");
		ParallelTasks.Task? task = MyMultiplayer.InitOfflineReplicationLayer();
		MyMath.InitializeFastSin();
		List<Tuple<MyObjectBuilder_Definitions, string>> list = null;
		try
		{
			list = MyDefinitionManager.Static.GetSessionPreloadDefinitions();
		}
		catch (MyLoadingException ex)
		{
			string message = ex.Message;
			Log.WriteLineAndConsole(message);
			MyGuiScreenMessageBox myGuiScreenMessageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, new StringBuilder(message), MyTexts.Get(MyCommonTexts.MessageBoxCaptionError), null, null, null, null, ClosePopup);
			Vector2 value = myGuiScreenMessageBox.Size.Value;
			value.Y *= 1.5f;
			myGuiScreenMessageBox.Size = value;
			myGuiScreenMessageBox.RecreateControls(constructor: false);
			MyGuiSandbox.AddScreen(myGuiScreenMessageBox);
		}
		if (Static.Exiting)
		{
			return;
		}
		if (list != null)
		{
			if (!Sandbox.Engine.Platform.Game.IsDedicated)
			{
				MyGuiTextures.Static.Reload(new string[1] { "Textures\\GUI\\screens\\screen_loading_wheel.dds" });
			}
			Log.WriteLine("MySandboxGame.PerformPreload() - PRELOAD VANILLA SOUNDS AND VOXELS");
			List<MyObjectBuilder_AudioDefinition> sounds = new List<MyObjectBuilder_AudioDefinition>();
			List<MyObjectBuilder_VoxelMapStorageDefinition> voxels = new List<MyObjectBuilder_VoxelMapStorageDefinition>();
			foreach (Tuple<MyObjectBuilder_Definitions, string> item2 in list)
			{
				MyObjectBuilder_Definitions item = item2.Item1;
				if (item.Sounds != null && !Sandbox.Engine.Platform.Game.IsDedicated)
				{
					sounds.AddRange(item.Sounds);
				}
				if (item.VoxelMapStorages != null && MyFakes.ENABLE_ASTEROIDS)
				{
					voxels.AddRange(item.VoxelMapStorages);
				}
			}
			MyDefinitionManager.Static.ReloadVoxelMaterials();
			string defaultAsteroidGeneratorVersion = MyPlatformGameSettings.DEFAULT_PROCEDURAL_ASTEROID_GENERATOR.ToString();
			ParallelTasks.Parallel.For(0, voxels.Count + sounds.Count, (int i) =>
			{
				if (!Static.Exiting)
				{
					if (i < voxels.Count)
					{
						MyObjectBuilder_VoxelMapStorageDefinition myObjectBuilder_VoxelMapStorageDefinition = voxels[i];
						if (!string.IsNullOrEmpty(myObjectBuilder_VoxelMapStorageDefinition.StorageFile))
						{
							string[] explicitProceduralGeneratorVersions = myObjectBuilder_VoxelMapStorageDefinition.ExplicitProceduralGeneratorVersions;
							if ((explicitProceduralGeneratorVersions == null || explicitProceduralGeneratorVersions.Contains(defaultAsteroidGeneratorVersion)) && (myObjectBuilder_VoxelMapStorageDefinition.UseAsPrimaryProceduralAdditionShape || myObjectBuilder_VoxelMapStorageDefinition.UseForProceduralAdditions || myObjectBuilder_VoxelMapStorageDefinition.UseForProceduralRemovals))
							{
								MyStorageBase myStorageBase = MyStorageBase.LoadFromFile(Path.Combine(MyFileSystem.ContentPath, myObjectBuilder_VoxelMapStorageDefinition.StorageFile), null, cache: true, logInfo: false);
								if (MyVRage.Platform.System.IsMemoryLimited)
								{
									myStorageBase.ResetDataCache();
								}
							}
						}
					}
					else
					{
						MyObjectBuilder_AudioDefinition myObjectBuilder_AudioDefinition = sounds[i - voxels.Count];
						if (MyAudio.Static != null && !myObjectBuilder_AudioDefinition.StreamSound)
						{
							MyStringHash.GetOrCompute(myObjectBuilder_AudioDefinition.Id.SubtypeName);
							foreach (MyAudioWave wave in myObjectBuilder_AudioDefinition.Waves)
							{
								if (!string.IsNullOrEmpty(wave.Start))
								{
									MyAudio.Static.Preload(wave.Start);
								}
								if (!string.IsNullOrEmpty(wave.Loop))
								{
									MyAudio.Static.Preload(wave.Loop);
								}
								if (!string.IsNullOrEmpty(wave.End))
								{
									MyAudio.Static.Preload(wave.End);
								}
							}
						}
					}
				}
			}, WorkPriority.VeryLow);
			MyDefinitionManager.Static.GetAllSessionPreloadObjectBuilders();
			Log.WriteLine("MySandboxGame.PerformPreload() - END VANILLA SOUNDS AND VOXELS");
			task?.WaitOrExecute();
		}
		else if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyGuiTextures.Static.Reload();
		}
		Log.WriteLine("MySandboxGame.PerformPreload() - END");
	}

	private BoundingFrustumD GetCameraFrustum()
	{
		if (MySector.MainCamera == null)
		{
			return new BoundingFrustumD(MatrixD.Identity);
		}
		return MySector.MainCamera.BoundingFrustumFar;
	}

	protected virtual void LoadGui()
	{
		MyGuiSandbox.LoadContent();
	}

	private void WriteHavokCodeToLog()
	{
		Log.WriteLine("HkGameName: " + HkBaseSystem.GameName);
		string[] keyCodes = HkBaseSystem.GetKeyCodes();
		foreach (string text in keyCodes)
		{
			if (!string.IsNullOrWhiteSpace(text))
			{
				Log.WriteLine("HkCode: " + text);
			}
		}
	}

	private void InitModAPI()
	{
		try
		{
			if (MyVRage.Platform.Scripting.IsRuntimeCompilationSupported)
			{
				InitIlCompiler();
				InitIlChecker();
			}
		}
		catch (Exception ex)
		{
			Log.Error("Error during ModAPI initialization: {0}", ex.Message);
			ShowHotfixPopup = true;
		}
	}

	private static void OnDotNetHotfixPopupClosed(MyGuiScreenMessageBox.ResultEnum result)
	{
		Process.Start("https://support.microsoft.com/kb/3120241");
		ClosePopup(result);
	}

	private static void OnWhitelistIntegrityPopupClosed(MyGuiScreenMessageBox.ResultEnum result)
	{
		ClosePopup(result);
	}

	private static void ClosePopup(MyGuiScreenMessageBox.ResultEnum result)
	{
		Process.GetCurrentProcess().Kill();
	}

	private static void InitIlCompiler()
	{
		Log.IncreaseIndent();
		if (GameCustomIlCompiler != null)
		{
			GameCustomIlCompiler.InitIlCompiler();
		}
		Log.DecreaseIndent();
	}

	internal static void InitIlChecker()
	{
		GameCustomIlChecker?.InitIlChecker();
		using IMyScriptBlacklistBatch myScriptBlacklistBatch = MyVRage.Platform.Scripting.GetModAPIScriptingHandle().ScriptBlacklist.OpenIngameBlacklistBatch();
		myScriptBlacklistBatch.AddMembers(typeof(Path), "GetTempFileName");
		myScriptBlacklistBatch.AddMembers(typeof(CultureInfo), "DefaultThreadCurrentCulture", "DefaultThreadCurrentUICulture");
		myScriptBlacklistBatch.AddMembers(typeof(Encoding), "RegisterProvider");
		myScriptBlacklistBatch.AddMembers(typeof(Regex), "CacheSize", "internalMatchTimeout");
	}

	private void Matchmaking_LobbyJoinRequest(IMyLobby lobby, ulong invitedBy, string invitedByName)
	{
		if (!m_isPendingLobbyInvite && MyMultiplayerLobby.IsLobbyCorrectVersion(lobby) && lobby.IsValid && (MySession.Static == null || MyMultiplayer.Static == null || MyMultiplayer.Static.LobbyId != lobby.LobbyId))
		{
			m_isPendingLobbyInvite = true;
			m_invitingLobby = lobby;
			if (invitedBy == MyGameService.OnlineUserId)
			{
				OnAcceptLobbyInvite(MyGuiScreenMessageBox.ResultEnum.YES);
			}
			else
			{
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.YES_NO, messageCaption: MyTexts.Get(MyCommonTexts.InvitedToLobbyCaption), callback: OnAcceptLobbyInvite, messageText: new StringBuilder(string.Format(MyTexts.GetString(MyCommonTexts.InvitedToLobby), invitedByName))));
			}
		}
	}

	private void Matchmaking_ServerChangeRequest(string server, string password)
	{
		MyGameService.Service.RequestPermissions(Permissions.Multiplayer, attemptResolution: true, (PermissionResult granted) =>
		{
			switch (granted)
			{
			case PermissionResult.Granted:
				MyGameService.Service.RequestPermissions(Permissions.UGC, attemptResolution: true, (PermissionResult ugcGranted) =>
				{
					switch (ugcGranted)
					{
					case PermissionResult.Granted:
						MySessionLoader.UnloadAndExitToMenu();
						MyGameService.OnPingServerResponded += ServerResponded;
						MyGameService.OnPingServerFailedToRespond += ServerFailedToRespond;
						MyGameService.PingServer(server);
						break;
					case PermissionResult.Error:
						MyGuiSandbox.Show(MyCommonTexts.XBoxPermission_MultiplayerError, default, MyMessageBoxStyleEnum.Info);
						break;
					}
				});
				break;
			case PermissionResult.Error:
				MyGuiSandbox.Show(MyCommonTexts.XBoxPermission_MultiplayerError, default, MyMessageBoxStyleEnum.Info);
				break;
			}
		});
	}

	public void OnAcceptLobbyInvite(MyGuiScreenMessageBox.ResultEnum result)
	{
		if (!m_isPendingLobbyInvite)
		{
			return;
		}
		if (result == MyGuiScreenMessageBox.ResultEnum.YES)
		{
			MySessionLoader.UnloadAndExitToMenu();
			if (m_invitingLobby.ConnectionStrategy == ConnectionStrategy.ConnectImmediately)
			{
				MyJoinGameHelper.JoinGame(m_invitingLobby.LobbyId);
			}
			else
			{
				MyJoinGameHelper.JoinGame(m_invitingLobby);
			}
		}
		m_isPendingLobbyInvite = false;
	}

	private void UnloadData()
	{
		Log.WriteLine("MySandboxGame.UnloadData() - START");
		Log.IncreaseIndent();
		UnloadAudio();
		UnloadInput();
		MyAudio.UnloadData();
		Log.DecreaseIndent();
		Log.WriteLine("MySandboxGame.UnloadData() - END");
		MyModels.UnloadData();
		MyGuiSandbox.UnloadContent();
	}

	private void UnloadAudio()
	{
		if (MyAudio.Static != null)
		{
			MyAudio.Static.Mute = true;
			MyEntity3DSoundEmitter.ClearEntityEmitters();
			MyAudio.Static.ClearSounds();
			MyHud.ScreenEffects.FadeScreen(1f);
		}
	}

	private void UnloadInput()
	{
		MyInput.UnloadData();
		MyGuiGameControlsHelpers.Reset();
	}

	public static void PausePush()
	{
		UpdatePauseState(++m_pauseStackCount);
	}

	public static void PausePop()
	{
		m_pauseStackCount--;
		if (m_pauseStackCount < 0)
		{
			m_pauseStackCount = 0;
		}
		UpdatePauseState(m_pauseStackCount);
	}

	public static void PauseToggle()
	{
		if (!Sync.MultiplayerActive)
		{
			if (IsPaused)
			{
				PausePop();
			}
			else
			{
				PausePush();
			}
		}
	}

	[Conditional("DEBUG")]
	public static void AssertUpdateThread()
	{
	}

	private static void UpdatePauseState(int pauseStackCount)
	{
		if (pauseStackCount > 0)
		{
			IsPaused = true;
		}
		else
		{
			IsPaused = false;
		}
	}

	protected override void Update()
	{
		if (IsRenderUpdateSyncEnabled && GameRenderComponent != null && GameRenderComponent.RenderThread != null)
		{
			if (GameRenderComponent.RenderThread.RenderUpdateSyncEvent != null)
			{
				GameRenderComponent.RenderThread.RenderUpdateSyncEvent.Set();
				GameRenderComponent.RenderThread.RenderUpdateSyncEvent.Reset();
			}
			else
			{
				GameRenderComponent.RenderThread.RenderUpdateSyncEvent = new ManualResetEvent(initialState: false);
			}
		}
		MyVRage.Platform.Update();
		long remainingMemoryForGame = MyVRage.Platform.System.RemainingMemoryForGame;
		if (remainingMemoryForGame < 100)
		{
			if (MemoryState != MemState.Critical)
			{
				MemoryState = MemState.Critical;
				MyLog.Default.WriteLine("Game is at critically low memory");
				if (MyPlatformGameSettings.ENABLE_LOW_MEM_WORLD_LOCKDOWN && Sync.IsServer && !Sync.IsDedicated && MySession.Static != null)
				{
					foreach (MyPlayer onlinePlayer in MySession.Static.Players.GetOnlinePlayers())
					{
						if (!onlinePlayer.IsLocalPlayer)
						{
							MyMultiplayer.Static?.KickClient(onlinePlayer.Id.SteamId, kicked: true, add: false);
						}
					}
					if (!MyScreenManager.IsScreenOfTypeOpen(MyPerGameSettings.GUI.AdminMenuScreen))
					{
						MyGuiSandbox.AddScreen(MyGuiSandbox.CreateScreen(MyPerGameSettings.GUI.AdminMenuScreen));
					}
				}
			}
		}
		else if (MemoryState != MemState.Critical || remainingMemoryForGame > 150)
		{
			if (remainingMemoryForGame < 200)
			{
				MemoryState = MemState.Low;
			}
			else
			{
				MemoryState = MemState.Normal;
			}
		}
		bool isJoystickLastUsed = MyInput.Static.IsJoystickLastUsed;
		if (isJoystickLastUsed != m_joystickLastUsed)
		{
			m_joystickLastUsed = isJoystickLastUsed;
		}
		if (ShowHotfixPopup && CanShowHotfixPopup)
		{
			ShowHotfixPopup = false;
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.ErrorPopup_Hotfix_Caption), messageText: MyTexts.Get(MyCommonTexts.ErrorPopup_Hotfix_Text), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: OnDotNetHotfixPopupClosed, timeoutInMiliseconds: 0, focusedResult: MyGuiScreenMessageBox.ResultEnum.NO));
		}
		if (ShowWhitelistPopup && CanShowWhitelistPopup)
		{
			ShowHotfixPopup = false;
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.ErrorPopup_Whitelist_Caption), messageText: MyTexts.Get(MyCommonTexts.ErrorPopup_Whitelist_Text), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: OnWhitelistIntegrityPopupClosed, timeoutInMiliseconds: 0, focusedResult: MyGuiScreenMessageBox.ResultEnum.NO));
		}
		long timestamp = Stopwatch.GetTimestamp();
		long num = timestamp - m_lastFrameTimeStamp;
		m_lastFrameTimeStamp = timestamp;
		SecondsSinceLastFrame = (MyRandom.EnableDeterminism ? 0.01666666753590107 : ((double)num / (double)Stopwatch.Frequency));
		if (ShowIsBetterGCAvailableNotification)
		{
			ShowIsBetterGCAvailableNotification = false;
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.BetterGCIsAvailable), MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning)));
		}
		if (ShowGpuUnderMinimumNotification)
		{
			ShowGpuUnderMinimumNotification = false;
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.GpuUnderMinimumNotification), MyTexts.Get(MyCommonTexts.MessageBoxCaptionWarning)));
		}
		form?.UpdateMainThread();
		m_soundUpdate?.WaitOrExecute();
		m_soundUpdate = null;
		using (Stats.Generic.Measure("InvokeQueue"))
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				ProcessInvoke();
			}
		}
		MyGeneralStats.Static.Update();
		if (Config.SyncRendering)
		{
			if (IsVideoRecordingEnabled && MySession.Static != null && IsGameReady)
			{
				string pathToSave = Path.Combine(MyFileSystem.UserDataPath, "Recording", "img_" + SimulationFrameCounter.ToString("D8") + ".png");
				MyRenderProxy.TakeScreenshot(Vector2.One, pathToSave, debug: false, ignoreSprites: true, showNotification: false);
			}
			GameRenderComponent.RenderThread.TickSync();
		}
		using (Stats.Generic.Measure("RenderRequests"))
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				ProcessRenderOutput();
			}
		}
		using (Stats.Generic.Measure("Network"))
		{
			if (Sync.Layer != null)
			{
				Sync.Layer.TransportLayer.Tick();
			}
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				MyGameService.Update();
			}
			MyNetworkMonitor.Update();
			try
			{
				using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
				{
					MyNetworkReader.Process();
				}
			}
			catch (MyIncompatibleDataException)
			{
				MyMultiplayer.Static.Dispose();
				MySessionLoader.UnloadAndExitToMenu();
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.IncompatibleDataNotification), MyTexts.Get(MyCommonTexts.MessageBoxCaptionError)));
			}
		}
		if (MyMultiplayer.Static != null)
		{
			MyMultiplayer.Static.ReportReplicatedObjects();
		}
		using (Stats.Generic.Measure("GuiUpdate"))
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				MyGuiSandbox.Update(16);
			}
		}
		foreach (IHandleInputPlugin handleInputPlugin in MyPlugins.HandleInputPlugins)
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				handleInputPlugin.HandleInput();
			}
		}
		MyServiceManager.Instance.GetService<IMyTesterService>()?.Update(16);
		using (Stats.Generic.Measure("Input"))
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				MyGuiSandbox.HandleInput();
				if (!Sandbox.Engine.Platform.Game.IsDedicated)
				{
					if (MySession.Static != null)
					{
						MySession.Static.HandleInput();
					}
					CheckIfControllerIsConnected();
				}
			}
		}
		using (Stats.Generic.Measure("GameLogic"))
		{
			if (MySession.Static != null)
			{
				bool flag = true;
				if (Sandbox.Engine.Platform.Game.IsDedicated && ConfigDedicated.PauseGameWhenEmpty)
				{
					flag = Sync.Clients.Count > 1 || !MySession.Static.Ready;
				}
				if (flag)
				{
					using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
					{
						MySession.Static.Update(TotalTime);
					}
				}
			}
		}
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			using (Stats.Generic.Measure("InputAfter"))
			{
				using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
				{
					MyGuiSandbox.HandleInputAfterSimulation();
				}
			}
		}
		if (MyFakes.SIMULATE_SLOW_UPDATE)
		{
			Thread.Sleep(40);
		}
		foreach (IPlugin plugin in MyPlugins.Plugins)
		{
			using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
			{
				plugin.Update();
			}
		}
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			using (Stats.Generic.Measure("Audio"))
			{
				if (!Exiting)
				{
					if (MyPlatformGameSettings.ENABLE_PARALLEL_UPDATE_SOUND)
					{
						m_soundUpdate = ParallelTasks.Parallel.Start(UpdateSound);
					}
					else
					{
						UpdateSound();
						m_soundUpdate = null;
					}
				}
			}
		}
		base.Update();
		MySpaceAnalytics.Instance?.Update(TotalTime);
		if (m_unpauseInput && (DateTime.Now - Static.m_inputPauseTime).TotalMilliseconds >= 10.0)
		{
			Static.m_unpauseInput = false;
			Static.PauseInput = false;
		}
		if (MyMultiplayer.ReplicationLayer != null)
		{
			MyMultiplayer.ReplicationLayer.AdvanceSyncTime();
		}
		if (Sandbox.Engine.Platform.Game.IsDedicated && MySession.Static != null)
		{
			CheckAutoUpdateForDedicatedServer();
			CheckAutoRestartForDedicatedServer();
		}
		MyStatsGraph.Commit();
		OnLateUpdate?.Invoke();
	}

	private void OnExperimentalOutOfMemoryCrashMessageBox(MyGuiScreenMessageBox.ResultEnum result)
	{
		if (result == MyGuiScreenMessageBox.ResultEnum.YES)
		{
			Config.ExperimentalMode = false;
			Config.Save();
		}
	}

	private void CheckIfControllerIsConnected()
	{
		if (!m_isControllerErrorMessageBoxVisible && MyInput.Static.IsJoystickLastUsed && !MyInput.Static.IsJoystickConnected() && !string.IsNullOrEmpty(MyInput.Static.JoystickInstanceName))
		{
			m_controllerCheckFrameCounter++;
			if (m_framesToShowControllerError > m_controllerCheckFrameCounter)
			{
				return;
			}
			m_controllerCheckFrameCounter = 0;
			if (!MyScreenManager.IsScreenOfTypeOpen(typeof(MyGuiScreenMessageBox)) && !MyScreenManager.ExistsScreenOfType(typeof(MyGuiScreenLoading)))
			{
				if (MyGuiScreenGamePlay.Static != null && IsGameReady && MyGuiScreenGamePlay.Static.State == MyGuiScreenState.OPENED)
				{
					MyGuiSandbox.AddScreen(MyGuiSandbox.CreateScreen(MyPerGameSettings.GUI.MainMenu, !IsPaused));
				}
				m_isControllerErrorMessageBoxVisible = true;
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.ControllerErrorCaption), messageText: MyTexts.Get(MyCommonTexts.ControllerErrorText), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: (MyGuiScreenMessageBox.ResultEnum result) =>
				{
					m_isControllerErrorMessageBoxVisible = false;
				}));
			}
		}
		else
		{
			m_controllerCheckFrameCounter = 0;
		}
	}

	private void UpdateSound()
	{
		Vector3 listenerUp = Vector3.Up;
		Vector3 listenerFront = Vector3.Forward;
		if (MySector.MainCamera != null)
		{
			listenerUp = MySector.MainCamera.UpVector;
			listenerFront = -MySector.MainCamera.ForwardVector;
		}
		Vector3 velocity = Vector3.Zero;
		GetListenerVelocity(ref velocity);
		MyAudio.Static.Update(16, Vector3.Zero, listenerUp, listenerFront, velocity);
		if (MyMusicController.Static != null && MyMusicController.Static.Active)
		{
			MyMusicController.Static.Update();
		}
		if (!Config.EnableMuteWhenNotInFocus || form == null)
		{
			return;
		}
		if (!form.IsActive)
		{
			if (hasFocus)
			{
				MyAudio.Static.VolumeMusic = 0f;
				MyAudio.Static.VolumeGame = 0f;
				MyAudio.Static.VolumeHud = 0f;
				MyAudio.Static.VolumeVoiceChat = 0f;
				hasFocus = false;
			}
		}
		else if (!hasFocus)
		{
			MyAudio.Static.VolumeMusic = Config.MusicVolume;
			MyAudio.Static.VolumeGame = Config.GameVolume;
			MyAudio.Static.VolumeHud = Config.GameVolume;
			MyAudio.Static.VolumeVoiceChat = Config.VoiceChatVolume;
			hasFocus = true;
		}
	}

	private void CheckAutoRestartForDedicatedServer()
	{
		if (((!ConfigDedicated.AutoRestartEnabled || ConfigDedicated.AutoRestatTimeInMin <= 0) && !IsGoingToUpdate) || TotalTimeInMilliseconds <= m_lastRestartCheckInMilis)
		{
			return;
		}
		m_lastRestartCheckInMilis = TotalTimeInMilliseconds + 60000;
		int num = int.MaxValue;
		if (ConfigDedicated.AutoRestartEnabled && ConfigDedicated.AutoRestatTimeInMin > 0)
		{
			num = Math.Min(num, ConfigDedicated.AutoRestatTimeInMin);
		}
		if (IsGoingToUpdate)
		{
			num = Math.Min(num, m_autoUpdateRestartTimeInMin);
		}
		switch (AutoRestartState)
		{
		case EnumAutorestartStage.NotWarned:
			if (TotalTimeInMilliseconds >= (num - 10) * 60000)
			{
				AutoRestartWarning(10);
				m_autoRestartState = EnumAutorestartStage.Warned_10Min;
			}
			break;
		case EnumAutorestartStage.Warned_10Min:
			if (TotalTimeInMilliseconds >= (num - 5) * 60000)
			{
				AutoRestartWarning(5);
				m_autoRestartState = EnumAutorestartStage.Warned_5Min;
			}
			break;
		case EnumAutorestartStage.Warned_5Min:
			if (TotalTimeInMilliseconds >= (num - 1) * 60000)
			{
				AutoRestartWarning(1);
				m_autoRestartState = EnumAutorestartStage.Warned_1Min;
			}
			break;
		case EnumAutorestartStage.Warned_1Min:
			if (TotalTimeInMilliseconds >= num * 60000)
			{
				m_autoRestartState = EnumAutorestartStage.Restarting;
				m_lastRestartCheckInMilis = TotalTimeInMilliseconds;
			}
			break;
		case EnumAutorestartStage.Restarting:
			if (ConfigDedicated.AutoRestatTimeInMin > 60)
			{
				MyLog.Default.WriteLineAndConsole($"Automatic stop after {num / 60} hours and {num % 60} minutes");
			}
			else
			{
				MyLog.Default.WriteLineAndConsole($"Automatic stop after {num} minutes");
			}
			ExitThreadSafe();
			break;
		case EnumAutorestartStage.NoRestart:
		{
			int num2 = num - TotalTimeInMilliseconds / 60000;
			if (num2 > 10)
			{
				m_autoRestartState = EnumAutorestartStage.NotWarned;
			}
			else if (num2 > 5)
			{
				m_autoRestartState = EnumAutorestartStage.Warned_10Min;
			}
			else if (num2 > 1)
			{
				m_autoRestartState = EnumAutorestartStage.Warned_5Min;
			}
			else
			{
				if (num2 <= 0)
				{
					break;
				}
				m_autoRestartState = EnumAutorestartStage.Warned_1Min;
			}
			if (IsGoingToUpdate)
			{
				AutoUpdateWarning(num2);
			}
			else
			{
				AutoRestartWarning(num2);
			}
			break;
		}
		}
	}

	private void CheckAutoUpdateForDedicatedServer()
	{
		if (ConfigDedicated.AutoUpdateEnabled && !IsGoingToUpdate && (DateTime.UtcNow - m_lastUpdateCheckTime).TotalMinutes >= (double)ConfigDedicated.AutoUpdateCheckIntervalInMin)
		{
			m_lastUpdateCheckTime = DateTime.UtcNow;
			System.Threading.Tasks.Task.Run(() =>
			{
				DownloadChangelog();
			}).ContinueWith((System.Threading.Tasks.Task task) =>
			{
				DownloadChangelogCompleted();
			});
			if (MyGameService.IsUpdateAvailable())
			{
				StartAutoUpdateCountdown();
			}
		}
	}

	private void DownloadChangelogCompleted()
	{
		if (m_changelog != null && m_changelog.Entry.Count > 0)
		{
			MyNewsEntry myNewsEntry = m_changelog.Entry[0];
			if (int.TryParse(myNewsEntry.Version, out var result) && myNewsEntry.Public && result > (int)MyFinalBuildConstants.APP_VERSION)
			{
				StartAutoUpdateCountdown();
			}
		}
	}

	private void DownloadChangelog()
	{
		if (m_changelogSerializer == null)
		{
			m_changelogSerializer = new XmlSerializer(typeof(MyNews));
		}
		try
		{
			if (MyVRage.Platform.Http.SendRequest(MyPerGameSettings.ChangeLogUrl, null, HttpMethod.GET, out var content, predetermined: true) != HttpStatusCode.OK)
			{
				return;
			}
			using StringReader textReader = new StringReader(content);
			m_changelog = (MyNews)m_changelogSerializer.Deserialize(textReader);
			m_changelog.Entry = m_changelog.Entry.Where((MyNewsEntry x) => x.Public).ToList();
		}
		catch (Exception ex)
		{
			MyLog.Default.WriteLine("Error while downloading changelog: " + ex.ToString());
		}
	}

	private void StartAutoUpdateCountdown()
	{
		m_isGoingToUpdate = true;
		m_autoUpdateRestartTimeInMin = TotalTimeInMilliseconds / 60000 + ConfigDedicated.AutoUpdateRestartDelayInMin;
	}

	public static void WriteConsoleOutputs()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated && IsAutoRestarting)
		{
			MyLog.Default.WriteLineAndConsole("AUTORESTART");
		}
	}

	public static void AutoRestartWarning(int time)
	{
		MyLog.Default.WriteLineAndConsole(string.Format("Server will restart in {0} minute{1}", time, (time == 1) ? "" : "s"));
		MyMultiplayer.Static.SendChatMessage(string.Format(MyTexts.GetString(MyCommonTexts.Server_Restart_Warning), time, (time == 1) ? "" : "s"), ChatChannel.Global, 0L);
	}

	public static void AutoUpdateWarning(int time)
	{
		MyLog.Default.WriteLineAndConsole(string.Format("New version available. Server will restart in {0} minute{1}", time, (time == 1) ? "" : "s"));
		MyMultiplayer.Static.SendChatMessage(string.Format(MyTexts.GetString(MyCommonTexts.Server_Update_Warning), time, (time == 1) ? "" : "s"), ChatChannel.Global, 0L);
	}

	private void GetListenerVelocity(ref Vector3 velocity)
	{
		if (MySession.Static != null)
		{
			MySession.Static.ControlledEntity?.GetLinearVelocity(ref velocity, useRemoteControlVelocity: false);
		}
	}

	private void LogWriter(string text)
	{
		Log.WriteLine("Havok: " + text);
	}

	protected override void LoadData_UpdateThread()
	{
	}

	protected override void UnloadData_UpdateThread()
	{
		using (HkAccessControl.PushState(HkAccessControl.AccessState.Exclusive))
		{
			if (MySession.Static != null)
			{
				MySession.Static.Unload();
			}
			UnloadData();
		}
		if (GameRenderComponent != null)
		{
			GameRenderComponent.Stop();
			GameRenderComponent.Dispose();
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Havok memory statistics:");
		HkBaseSystem.GetMemoryStatistics(stringBuilder);
		MyLog.Default.WriteLine(stringBuilder.ToString());
		MyPhysicsDebugDraw.DebugGeometry.Dispose();
		ParallelTasks.Parallel.StartOnEachWorker(HkBaseSystem.QuitThread);
		if (MyFakes.ENABLE_HAVOK_MULTITHREADING)
		{
			HkBaseSystem.Quit();
		}
		MySimpleProfiler.LogPerformanceTestResults();
	}

	protected override void PrepareForDraw()
	{
		using (Stats.Generic.Measure("GuiPrepareDraw"))
		{
			MyGuiSandbox.Draw();
		}
		using (Stats.Generic.Measure("DebugDraw"))
		{
			MyEntities.DebugDraw();
		}
		using (Stats.Generic.Measure("Hierarchy"))
		{
			if (MyGridPhysicalHierarchy.Static != null)
			{
				MyGridPhysicalHierarchy.Static.Draw();
			}
		}
	}

	protected override void AfterDraw()
	{
		CheckDrawSceneMessageSent();
		MyRenderProxy.AfterUpdate(TotalTime, !Config.SyncRendering);
	}

	private static void CheckDrawSceneMessageSent()
	{
		bool drawSceneMessageSent = MyRenderProxy.DrawSceneMessageSent;
		MyRenderProxy.DrawSceneMessageSent = false;
		if (drawSceneMessageSent)
		{
			return;
		}
		MyGuiScreenGamePlay myGuiScreenGamePlay = MyGuiScreenGamePlay.Static;
		if (myGuiScreenGamePlay == null || !myGuiScreenGamePlay.LoadingDone || myGuiScreenGamePlay.State == MyGuiScreenState.CLOSING || myGuiScreenGamePlay.State == MyGuiScreenState.CLOSED)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (MyGuiScreenBase screen in MyScreenManager.Screens)
		{
			stringBuilder.Append(screen.GetType().Name).Append('/').Append(screen.State)
				.Append(' ');
		}
		MyGuiScreenBase screenWithFocus = MyScreenManager.GetScreenWithFocus();
		Log.WriteLine(string.Format("AfterDraw: no Draw3DScene message this tick — black world under the UI will be presented. GameplayState={0}, focus={1}, screens: {2}", myGuiScreenGamePlay.State, (screenWithFocus != null) ? screenWithFocus.GetType().Name : "null", stringBuilder));
	}

	public void Invoke(Action action, string invokerName, int startAtFrame = -1, int repeatTimes = 0)
	{
		m_invokeQueue.Enqueue(new MyInvokeData
		{
			Action = action,
			Invoker = invokerName,
			StartAtFrame = startAtFrame,
			RepeatTimes = repeatTimes
		});
	}

	public void Invoke(string invokerName, object context, Action<object> action, int startAtFrame = -1, int repeatTimes = 0)
	{
		m_invokeQueue.Enqueue(new MyInvokeData
		{
			ContextualAction = action,
			Context = context,
			Invoker = invokerName,
			StartAtFrame = startAtFrame,
			RepeatTimes = repeatTimes
		});
	}

	public bool ProcessInvoke(bool isClosing = false)
	{
		MyUtils.Swap(ref m_invokeQueue, ref m_invokeQueueExecuting);
		bool result = m_invokeQueueExecuting.Count > 0;
		MyInvokeData instance;
		while (m_invokeQueueExecuting.TryDequeue(out instance))
		{
			if (MySession.Static != null && MySession.Static.GameplayFrameCounter < instance.StartAtFrame)
			{
				if (!isClosing)
				{
					m_invokeQueue.Enqueue(instance);
				}
				continue;
			}
			if (instance.Action != null)
			{
				instance.Action();
			}
			else
			{
				instance.ContextualAction(instance.Context);
			}
			if (instance.RepeatTimes > 0)
			{
				instance.RepeatTimes--;
				m_invokeQueue.Enqueue(instance);
			}
		}
		if (MyVRage.Platform.ImeProcessor != null)
		{
			MyVRage.Platform.ImeProcessor.ProcessInvoke();
		}
		return result;
	}

	public void ClearInvokeQueue()
	{
		m_invokeQueue.Clear();
	}

	public void SetMouseVisible(bool visible)
	{
		if (!MyExternalAppBase.IsEditorActive)
		{
			IsCursorVisible = visible;
			MyVRage.Platform.Input.ShowCursor = visible;
		}
	}

	public static void ProcessRenderOutput()
	{
		MyRenderMessageBase obj;
		while (MyRenderProxy.OutputQueue.TryDequeue(out obj))
		{
			if (obj == null)
			{
				continue;
			}
			switch (obj.MessageType)
			{
			case MyRenderMessageEnum.Error:
			{
				MyRenderMessageError myRenderMessageError = (MyRenderMessageError)obj;
				ErrorConsumer.OnError("Renderer error", myRenderMessageError.Message, myRenderMessageError.Callstack);
				if (myRenderMessageError.ShouldTerminate)
				{
					ExitThreadSafe();
				}
				break;
			}
			case MyRenderMessageEnum.ParticleEffectRemoved:
				MyParticlesManager.OnRemoved(((MyRenderMessageParticleEffectRemoved)obj).Id);
				break;
			case MyRenderMessageEnum.ScreenshotTaken:
			{
				if (MySession.Static == null)
				{
					break;
				}
				MyRenderMessageScreenshotTaken myRenderMessageScreenshotTaken = (MyRenderMessageScreenshotTaken)obj;
				if (myRenderMessageScreenshotTaken.ShowNotification && !MyFakes.TESTING_TOOL_PLUGIN)
				{
					MyHudNotification myHudNotification = new MyHudNotification(myRenderMessageScreenshotTaken.Success ? MyCommonTexts.ScreenshotSaved : MyCommonTexts.ScreenshotFailed, 2000);
					if (myRenderMessageScreenshotTaken.Success)
					{
						myHudNotification.SetTextFormatArguments(Path.GetFileName(myRenderMessageScreenshotTaken.Filename));
					}
					MyHud.Notifications.Add(myHudNotification);
				}
				if (Static != null && Static.OnScreenshotTaken != null)
				{
					Static.OnScreenshotTaken(Static, null);
				}
				MyGuiBlueprintScreen_Reworked.ScreenshotTaken(myRenderMessageScreenshotTaken.Success, myRenderMessageScreenshotTaken.Filename);
				break;
			}
			case MyRenderMessageEnum.ExportToObjComplete:
				_ = (MyRenderMessageExportToObjComplete)obj;
				break;
			case MyRenderMessageEnum.CreatedDeviceSettings:
				MyVideoSettingsManager.OnCreatedDeviceSettings((MyRenderMessageCreatedDeviceSettings)obj);
				break;
			case MyRenderMessageEnum.VideoAdaptersResponse:
			{
				MyRenderMessageVideoAdaptersResponse myRenderMessageVideoAdaptersResponse = (MyRenderMessageVideoAdaptersResponse)obj;
				MyVideoSettingsManager.OnVideoAdaptersResponse(myRenderMessageVideoAdaptersResponse);
				Static.CheckGraphicsCard(myRenderMessageVideoAdaptersResponse);
				bool firstTimeRun = Config.FirstTimeRun;
				if (firstTimeRun)
				{
					Config.FirstTimeRun = false;
					Config.ExperimentalMode = false;
					MyVideoSettingsManager.WriteCurrentSettingsToConfig();
					Config.Save();
					IsFirstTimeRun = true;
				}
				if (firstTimeRun)
				{
					Config.FirstVTTimeRun = false;
					Config.Save();
				}
				if (Config.FirstVTTimeRun && !firstTimeRun && (MyVideoSettingsManager.CurrentGraphicsSettings.PerformanceSettings.RenderSettings.VoxelQuality == MyRenderQualityEnum.HIGH || MyVideoSettingsManager.CurrentGraphicsSettings.PerformanceSettings.RenderSettings.VoxelQuality == MyRenderQualityEnum.EXTREME))
				{
					Config.SetToMediumQuality();
					Config.FirstVTTimeRun = false;
					Config.Save();
					MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionInfo), messageText: MyTexts.Get(MySpaceTexts.SwitchToNormalVT)));
				}
				if (MySpaceAnalytics.Instance != null)
				{
					ulong num = InitAnalyticsUserId(out var tempId, out var oldTempId);
					if (num != 0L)
					{
						MySpaceAnalytics.Instance.StartSessionAndIdentifyPlayer(num, firstTimeRun, tempId);
					}
					else
					{
						MySpaceAnalytics.Instance.StartSessionAndIdentifyPlayer(Guid.NewGuid().ToString(), firstTimeRun, tempId: false);
					}
					if (oldTempId.HasValue)
					{
						MySpaceAnalytics.Instance.ReportAnalyticsIdChanged(oldTempId.Value, num);
					}
				}
				break;
			}
			case MyRenderMessageEnum.MainThreadCallback:
			{
				MyRenderMessageMainThreadCallback myRenderMessageMainThreadCallback = (MyRenderMessageMainThreadCallback)obj;
				if (myRenderMessageMainThreadCallback.Callback != null)
				{
					myRenderMessageMainThreadCallback.Callback();
				}
				myRenderMessageMainThreadCallback.Callback = null;
				break;
			}
			case MyRenderMessageEnum.ClipmapsReady:
				AreClipmapsReady = true;
				break;
			case MyRenderMessageEnum.TasksFinished:
				RenderTasksFinished = true;
				break;
			}
			obj.Dispose();
		}
	}

	public static void ExitThreadSafe()
	{
		IsExiting = true;
		if (Static == null)
		{
			return;
		}
		Static.Invoke(() =>
		{
			if (Static != null)
			{
				Static.Exit();
				if (!Sandbox.Engine.Platform.Game.IsDedicated)
				{
					Static.form.Hide();
				}
			}
			ParallelTasks.Parallel.Scheduler.WaitForTasksToFinish(TimeSpan.FromSeconds(10.0));
		}, "MySandboxGame::Exit");
		if (!Sandbox.Engine.Platform.Game.IsDedicated && MyPlatformGameSettings.FEEDBACK_ON_EXIT && !string.IsNullOrEmpty(MyPlatformGameSettings.FEEDBACK_URL))
		{
			MyGuiSandbox.OpenUrl(MyPlatformGameSettings.FEEDBACK_URL, UrlOpenMode.ExternalBrowser);
			MyPlatformGameSettings.FEEDBACK_URL = "";
		}
	}

	public void Dispose()
	{
		if (MySessionComponentExtDebug.Static != null)
		{
			MySessionComponentExtDebug.Static.Dispose();
			MySessionComponentExtDebug.Static = null;
		}
		if (MyMultiplayer.Static != null)
		{
			MyMultiplayer.Static.Dispose();
		}
		MyNetworkMonitor.Done();
		if (GameRenderComponent != null)
		{
			GameRenderComponent.Dispose();
			GameRenderComponent = null;
		}
		MyPlugins.Unload();
		ParallelTasks.Parallel.Scheduler?.WaitForTasksToFinish(TimeSpan.FromSeconds(10.0));
		m_windowCreatedEvent.Dispose();
		MyVRage.Platform.Scripting.ClearWhitelist();
		MyObjectBuilderType.UnregisterAssemblies();
		MyObjectBuilderSerializerKeen.UnregisterAssembliesAndSerializers();
	}

	private void UpdateDamageEffectsInScene()
	{
		foreach (MyEntity entity in MyEntities.GetEntities())
		{
			if (!(entity is MyCubeGrid { Projector: null } myCubeGrid))
			{
				continue;
			}
			foreach (MySlimBlock block in myCubeGrid.GetBlocks())
			{
				if (m_enableDamageEffects)
				{
					block.ResumeDamageEffect();
				}
				else if (block.FatBlock != null)
				{
					block.FatBlock.StopDamageEffect(stopSound: false);
				}
			}
		}
	}

	public static void ReloadDedicatedServerSession()
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyLog.Default.WriteLineAndConsole("Reloading dedicated server");
			IsReloading = true;
			Static.Exit();
		}
	}

	internal void UpdateMouseCapture()
	{
		MyVRage.Platform.Input.MouseCapture = Config.CaptureMouse && Config.WindowMode != MyWindowModeEnum.Fullscreen;
	}

	private void OverlayActivated(bool isActive)
	{
		if (isActive)
		{
			if (!Sync.MultiplayerActive)
			{
				PausePush();
			}
			Static.PauseInput = true;
			Static.m_unpauseInput = false;
		}
		else
		{
			if (!Sync.MultiplayerActive || IsPaused)
			{
				PausePop();
			}
			Static.m_unpauseInput = true;
			Static.m_inputPauseTime = DateTime.Now;
		}
	}

	private void OnSignInStateChanged(bool signInState)
	{
		if (!signInState && MyMultiplayer.Static != null)
		{
			MyAudio.Static.Mute = true;
			MyAudio.Static.StopMusic();
			MySessionLoader.UnloadAndExitToMenu();
		}
	}

	private static ulong InitAnalyticsUserId(out bool tempId, out ulong? oldTempId)
	{
		tempId = false;
		oldTempId = null;
		if (!MyPlatformGameSettings.GENERATE_ANALYTICS_ID_WHEN_USER_OFFLINE)
		{
			return MyGameService.OnlineUserId;
		}
		ulong num = MyGameService.OnlineUserId;
		if (MyGameService.OnlineUserId != 0L)
		{
			MyLog.Default.WriteLineAndConsole($"Using OnlineUserId as AnalyticsUserId \"{num}\"");
			if (Config.AnalyticsId != 0L && num != Config.AnalyticsId)
			{
				oldTempId = Config.AnalyticsId;
			}
		}
		else if (Config.AnalyticsId == 0L)
		{
			Random random = new Random();
			num = (ulong)random.Next(int.MinValue, int.MaxValue) + (ulong)random.Next(int.MinValue, int.MaxValue);
			tempId = true;
			MyLog.Default.WriteLineAndConsole($"AnalyticsId is not intialized and onlineId is 0. Generating id = {num}");
		}
		else
		{
			num = Config.AnalyticsId;
			tempId = Config.TempAnalyticsId;
			MyLog.Default.WriteLineAndConsole($"Reusing saved AnalyticsId = {num} tempId={tempId}");
		}
		if (num != Config.AnalyticsId || Config.TempAnalyticsId != tempId)
		{
			MyLog.Default.WriteLineAndConsole($"AnalyticsId changed. Old id = {Config.AnalyticsId} New id = {num}");
			Config.AnalyticsId = num;
			Config.TempAnalyticsId = tempId;
			Config.Save();
		}
		return Config.AnalyticsId;
	}
}
