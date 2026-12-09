using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EmptyKeys.UserInterface.Mvvm;
using Sandbox;
using Sandbox.Engine.Analytics;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Platform.VideoMode;
using Sandbox.Engine.Utils;
using Sandbox.Engine.Voxels;
using Sandbox.Game;
using Sandbox.Game.AI.Pathfinding.RecastDetour;
using Sandbox.Game.Entities;
using Sandbox.Game.Screens;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using SpaceEngineers.Game.AI;
using SpaceEngineers.Game.GUI;
using SpaceEngineers.Game.Multiplayer;
using SpaceEngineers.Game.VoiceChat;
using VRage;
using VRage.Analytics;
using VRage.Data.Audio;
using VRage.FileSystem;
using VRage.Game;
using VRage.Utils;
using VRageMath;
using VRageRender;
using VRageRender.Messages;
using World;

namespace SpaceEngineers.Game;

public class SpaceEngineersGame : MySandboxGame
{
	public const int SE_VERSION = 1211019;

	public const int CLIENT_BUILD_NUMBER = 1;

	public const int SERVER_BUILD_NUMBER = 0;

	private Vector2I m_initializedScreenSize;

	public SpaceEngineersGame(string[] commandlineArgs)
		: base(commandlineArgs, (IntPtr)0)
	{
		FillCredits();
	}

	private void OnRenderInitialized(Vector2I size)
	{
		OnScreenSize = (Action<Vector2I>)Delegate.Remove(OnScreenSize, new Action<Vector2I>(OnRenderInitialized));
		m_initializedScreenSize = size;
		MySandboxGame.m_windowCreatedEvent.Set();
	}

	protected override void InitializeRender(IntPtr windowHandle)
	{
		OnScreenSize = (Action<Vector2I>)Delegate.Combine(OnScreenSize, new Action<Vector2I>(OnRenderInitialized));
		base.InitializeRender(windowHandle);
		StartIntroVideo();
	}

	private void StartIntroVideo()
	{
		if (MyPlatformGameSettings.ENABLE_LOGOS && MyPlatformGameSettings.ENABLE_LOGOS_ASAP)
		{
			ProcessInvoke();
			MyRenderProxy.Settings.RenderThreadHighPriority = true;
			MyRenderProxy.SwitchRenderSettings(MyRenderProxy.Settings);
			string videoFile = Path.Combine(MyFileSystem.ContentPath, "Videos\\KSH.wmv");
			IntroVideoId = MyRenderProxy.PlayVideo(videoFile, 1f);
			MyRenderProxy.UpdateVideo(IntroVideoId);
			MyRenderProxy.DrawVideo(IntroVideoId, new Rectangle(0, 0, m_initializedScreenSize.X, m_initializedScreenSize.Y), Color.White, MyVideoRectangleFitMode.AutoFit, ignoreBounds: true);
			MyScreenManager.AddScreen(MyGuiScreenInitialLoading.Instance);
			MyRenderProxy.AfterUpdate(null);
			MyRenderProxy.BeforeUpdate();
			MyVRage.Platform.Windows.Window.ShowAndFocus();
		}
	}

	public static void SetupBasicGameInfo()
	{
		MyPerGameSettings.BasicGameInfo.GameVersion = 1211019;
		MyPerGameSettings.BasicGameInfo.ClientBuildNumber = 1;
		MyPerGameSettings.BasicGameInfo.ServerBuildNumber = 0;
		MyPerGameSettings.BasicGameInfo.GameName = "Space Engineers";
		MyPerGameSettings.BasicGameInfo.GameNameSafe = "SpaceEngineers";
		MyPerGameSettings.BasicGameInfo.ApplicationName = "SpaceEngineers";
		MyPerGameSettings.BasicGameInfo.GameAcronym = "SE";
		MyPerGameSettings.BasicGameInfo.MinimumRequirementsWeb = "https://www.spaceengineersgame.com";
		MyPerGameSettings.BasicGameInfo.SplashScreenImage = "..\\Content\\Textures\\Logo\\splashscreen.png";
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MyPerGameSettings.BasicGameInfo.AnalyticId = MyPerGameSettings.BasicGameInfo.GameAcronym + "DS";
		}
		else
		{
			MyPerGameSettings.BasicGameInfo.AnalyticId = MyPerGameSettings.BasicGameInfo.GameAcronym;
		}
	}

	public static void SetupPerGameSettings()
	{
		MyPerGameSettings.Game = GameEnum.SE_GAME;
		MyPerGameSettings.GameIcon = "SpaceEngineers.ico";
		MyPerGameSettings.EnableGlobalGravity = false;
		MyPerGameSettings.GameModAssembly = "SpaceEngineers.Game.dll";
		MyPerGameSettings.GameModObjBuildersAssembly = "SpaceEngineers.ObjectBuilders.dll";
		MyPerGameSettings.OffsetVoxelMapByHalfVoxel = true;
		MyPerGameSettings.EnablePregeneratedAsteroidHack = true;
		if (Sandbox.Engine.Platform.Game.IsDedicated)
		{
			MySandboxGame.ConfigDedicated = new MyConfigDedicated<MyObjectBuilder_SessionSettings>("SpaceEngineers-Dedicated.cfg");
		}
		MySandboxGame.GameCustomIlCompiler = new MySpaceGameDefaultIlCompiler();
		if (MyFakes.USE_CUSTOM_IL_CHECKER_WHITELIST)
		{
			MySandboxGame.GameCustomIlChecker = new MySpaceGameCustomIlChecker();
		}
		else
		{
			MySandboxGame.GameCustomIlChecker = new MySpaceGameDefaultIlChecker();
		}
		MyPerGameSettings.ShowObfuscationStatus = false;
		MyPerGameSettings.UseNewDamageEffects = true;
		MyPerGameSettings.EnableResearch = true;
		MyPerGameSettings.UseVolumeLimiter = MyFakes.ENABLE_NEW_SOUNDS && MyFakes.ENABLE_REALISTIC_LIMITER;
		MyPerGameSettings.UseSameSoundLimiter = true;
		MyPerGameSettings.UseMusicController = true;
		MyPerGameSettings.UseReverbEffect = true;
		MyPerGameSettings.MainMenuTrack = new MyMusicTrack
		{
			TransitionCategory = MyStringId.GetOrCompute("NoRandom"),
			MusicCategory = MyStringId.GetOrCompute("MusicMenu")
		};
		MyPerGameSettings.BallFriendlyPhysics = false;
		MyPerGameSettings.PathfindingType = typeof(MyRDPathfinding);
		MyPerGameSettings.BotFactoryType = typeof(MySpaceBotFactory);
		MyPerGameSettings.ControlMenuInitializerType = typeof(MySpaceControlMenuInitializer);
		MyPerGameSettings.EnableScenarios = true;
		MyPerGameSettings.EnableJumpDrive = true;
		MyPerGameSettings.EnableShipSoundSystem = true;
		MyFakes.ENABLE_PLANETS_JETPACK_LIMIT_IN_CREATIVE = true;
		MyFakes.ENABLE_DRIVING_PARTICLES = true;
		MyPerGameSettings.EnablePathfinding = false;
		MyPerGameSettings.CharacterGravityMultiplier = 2f;
		MyDebugDrawSettings.DEBUG_DRAW_MOUNT_POINTS_AXIS_HELPERS = true;
		MyPerGameSettings.EnableRagdollInJetpack = true;
		MyPerGameSettings.GUI.OptionsScreen = typeof(MyGuiScreenOptionsSpace);
		MyPerGameSettings.GUI.PerformanceWarningScreen = typeof(MyGuiScreenPerformanceWarnings);
		MyPerGameSettings.GUI.CreateFactionScreen = typeof(MyGuiScreenCreateOrEditFactionSpace);
		MyPerGameSettings.GUI.MainMenu = typeof(MyGuiScreenMainMenu);
		MyPerGameSettings.DefaultGraphicsRenderer = MySandboxGame.DirectX11RendererKey;
		MyPerGameSettings.EnableWelderAutoswitch = true;
		MyPerGameSettings.CompatHelperType = typeof(MySpaceSessionCompatHelper);
		MyPerGameSettings.GUI.MainMenuBackgroundVideos = new string[13]
		{
			"Videos\\Background01.wmv", "Videos\\Background02.wmv", "Videos\\Background03.wmv", "Videos\\Background04.wmv", "Videos\\Background05.wmv", "Videos\\Background06.wmv", "Videos\\Background07.wmv", "Videos\\Background08.wmv", "Videos\\Background09.wmv", "Videos\\Background10.wmv",
			"Videos\\Background11.wmv", "Videos\\Background12.wmv", "Videos\\Background13.wmv"
		};
		MyPerGameSettings.VoiceChatEnabled = true;
		MyPerGameSettings.VoiceChatLogic = typeof(MyVoiceChatLogic);
		MyPerGameSettings.ClientStateType = typeof(MySpaceClientState);
		MyVoxelPhysicsBody.UseLod1VoxelPhysics = false;
		MyPerGameSettings.EnableAi = true;
		MyPerGameSettings.EnablePathfinding = true;
		MyPerGameSettings.UpdateOrchestratorType = typeof(MyParallelEntityUpdateOrchestrator);
		MyFakesLocal.SetupLocalPerGameSettings();
	}

	private static void FillCredits()
	{
		MyCreditsDepartment myCreditsDepartment = new MyCreditsDepartment("{LOCG:Department_ExecutiveProducer}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment);
		myCreditsDepartment.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment.Persons.Add(new MyCreditsPerson("MAREK ROSA"));
		MyCreditsDepartment myCreditsDepartment2 = new MyCreditsDepartment("{LOCG:Department_LeadProducer}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment2);
		myCreditsDepartment2.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment2.Persons.Add(new MyCreditsPerson("PETR MINARIK"));
		MyCreditsDepartment myCreditsDepartment3 = new MyCreditsDepartment("{LOCG:Department_TeamOperations}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment3);
		myCreditsDepartment3.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment3.Persons.Add(new MyCreditsPerson("VLADISLAV POLGAR"));
		MyCreditsDepartment myCreditsDepartment4 = new MyCreditsDepartment("{LOCG:Department_LiveOpsProducer}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment4);
		myCreditsDepartment4.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment4.Persons.Add(new MyCreditsPerson("LUCIE HORNOFOVA"));
		MyCreditsDepartment myCreditsDepartment5 = new MyCreditsDepartment("{LOCG:Department_TechnicalDirector}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment5);
		myCreditsDepartment5.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment5.Persons.Add(new MyCreditsPerson("JAN \"CENDA\" HLOUSEK"));
		MyCreditsDepartment myCreditsDepartment6 = new MyCreditsDepartment("{LOCG:Department_LiveOpsTechLead}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment6);
		myCreditsDepartment6.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment6.Persons.Add(new MyCreditsPerson("FILIP DUSEK"));
		MyCreditsDepartment myCreditsDepartment7 = new MyCreditsDepartment("{LOCG:Department_LeadProgrammers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment7);
		myCreditsDepartment7.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment7.Persons.Add(new MyCreditsPerson("FILIP DUSEK"));
		myCreditsDepartment7.Persons.Add(new MyCreditsPerson("JAN \"CENDA\" HLOUSEK"));
		myCreditsDepartment7.Persons.Add(new MyCreditsPerson("PETR MINARIK"));
		MyCreditsDepartment myCreditsDepartment8 = new MyCreditsDepartment("{LOCG:Department_Programmers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment8);
		myCreditsDepartment8.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("PETR BERANEK"));
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("DANIEL ILHA"));
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("JIRI MAREK"));
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("MARTIN PAVLICEK"));
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("JAKUB SADIL"));
		myCreditsDepartment8.Persons.Add(new MyCreditsPerson("GREGORY SMIRNOV"));
		MyCreditsDepartment myCreditsDepartment9 = new MyCreditsDepartment("{LOCG:Department_LiveOpsProgrammers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment9);
		myCreditsDepartment9.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment9.Persons.Add(new MyCreditsPerson("LIBOR BLAZEK"));
		myCreditsDepartment9.Persons.Add(new MyCreditsPerson("ALEXANDER CHIRKIN"));
		myCreditsDepartment9.Persons.Add(new MyCreditsPerson("JAKUB SADIL"));
		myCreditsDepartment9.Persons.Add(new MyCreditsPerson("GREGORY SMIRNOV"));
		myCreditsDepartment9.Persons.Add(new MyCreditsPerson("TOMAS OPLATEK"));
		MyCreditsDepartment myCreditsDepartment10 = new MyCreditsDepartment("{LOCG:Department_LeadDesigner}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment10);
		myCreditsDepartment10.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment10.Persons.Add(new MyCreditsPerson("JOACHIM KOOLHOF"));
		MyCreditsDepartment myCreditsDepartment11 = new MyCreditsDepartment("{LOCG:Department_Designers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment11);
		myCreditsDepartment11.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment11.Persons.Add(new MyCreditsPerson("ALES KOZAK"));
		MyCreditsDepartment myCreditsDepartment12 = new MyCreditsDepartment("{LOCG:Department_LiveOpsLeadDesigner}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment12);
		myCreditsDepartment12.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment12.Persons.Add(new MyCreditsPerson("SANDER DE VISSER"));
		MyCreditsDepartment myCreditsDepartment13 = new MyCreditsDepartment("{LOCG:Department_LiveOpsDesigners}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment13);
		myCreditsDepartment13.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment13.Persons.Add(new MyCreditsPerson("JOACHIM KOOLHOF"));
		myCreditsDepartment13.Persons.Add(new MyCreditsPerson("RYAN KEEL"));
		MyCreditsDepartment myCreditsDepartment14 = new MyCreditsDepartment("{LOCG:Department_LiveOpsWriter}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment14);
		myCreditsDepartment14.Persons.Add(new MyCreditsPerson("WILL AXELROD"));
		MyCreditsDepartment myCreditsDepartment15 = new MyCreditsDepartment("{LOCG:Department_LeadArtist}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment15);
		myCreditsDepartment15.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment15.Persons.Add(new MyCreditsPerson("NATIQ AGHAYEV"));
		MyCreditsDepartment myCreditsDepartment16 = new MyCreditsDepartment("{LOCG:Department_Artists}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment16);
		myCreditsDepartment16.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment16.Persons.Add(new MyCreditsPerson("JAN GOLMIC"));
		myCreditsDepartment16.Persons.Add(new MyCreditsPerson("JAN TRAUSKE"));
		myCreditsDepartment16.Persons.Add(new MyCreditsPerson("VLADIMIR VDOVIN"));
		MyCreditsDepartment myCreditsDepartment17 = new MyCreditsDepartment("{LOCG:Department_LiveOpsLeadArtist}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment17);
		myCreditsDepartment17.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment17.Persons.Add(new MyCreditsPerson("FELIX OSTWALD"));
		MyCreditsDepartment myCreditsDepartment18 = new MyCreditsDepartment("{LOCG:Department_LiveOpsArtists}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment18);
		myCreditsDepartment18.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("ALESSIO CANELLA"));
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("ALEXANDAR SERAFIMOVSKI"));
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("FILIP KRATKY"));
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("JANUSZ IDZIASZCZYK"));
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("SWAPNANEEL ROY"));
		myCreditsDepartment18.Persons.Add(new MyCreditsPerson("VLADIMIR VDOVIN"));
		MyCreditsDepartment myCreditsDepartment19 = new MyCreditsDepartment("{LOCG:Department_SoundDesign}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment19);
		myCreditsDepartment19.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment19.Persons.Add(new MyCreditsPerson("LUKAS TVRDON"));
		MyCreditsDepartment myCreditsDepartment20 = new MyCreditsDepartment("{LOCG:Department_Music}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment20);
		myCreditsDepartment20.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("KAREL ANTONIN"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("ANNA KALHAUSOVA (cello)"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("MARIE SVOBODOVA (vocals)"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Colossus On Fire - Dave Rodriguez"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Designing The Fleet - Limnull"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Entropy - Epicarmina"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("EXODUS - Gordon Saverimuthu"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Growing Wild - Timo Letsch"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Into the Asteroid Field - Lynxi Ft Umbria"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Last Day on Triton - Aaron Schxfer"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Sands of the Slave Princess - Windflower Falls"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Sector 347 - Jan Altherr"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Angels - Musicfonts"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Elevator - Gordon Saverimuthu"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Engineers Main Theme - KhydroDjent"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Pirates - Bart Zeal Ruben Isarin"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("SpaceItOut - SWAUSAGE"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("The City Lies - Exelan"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Timeless Space - Marcin Klysewicz"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Aye - LunixiaLIVE"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("ClangDrive - Black5heep"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Clang the Conqueror - Utho Riley"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Memory - LOKI"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("New order - Schxfer"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Outnumbered - KhydroDjent"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Oxygen - HarkaH"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Quasar - Amenopali"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Engineers Main Theme Remix - Happy"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Funk - KoskenKolistaja"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Space Guardians - Bart Zeal ft. Sanne Carolyn"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("The Day of Battle - DEUS NEBULA"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("The Hunt - NEUROKLAST"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("The Motherload - Jonny Marko"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("To the Moon - PHAROZEN"));
		myCreditsDepartment20.Persons.Add(new MyCreditsPerson("Voyage to Andromeda - Allpline"));
		MyCreditsDepartment myCreditsDepartment21 = new MyCreditsDepartment("{LOCG:Department_Video}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment21);
		myCreditsDepartment21.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment21.Persons.Add(new MyCreditsPerson("JOEL \"XOCLIW\" WILCOX"));
		MyCreditsDepartment myCreditsDepartment22 = new MyCreditsDepartment("{LOCG:Department_LeadTester}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment22);
		myCreditsDepartment22.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment22.Persons.Add(new MyCreditsPerson("ONDREJ NAHALKA"));
		MyCreditsDepartment myCreditsDepartment23 = new MyCreditsDepartment("{LOCG:Department_Testers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment23);
		myCreditsDepartment23.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("ALES KOZAK"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("ARTUR KUSHUKOV"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("JAN HRIVNAC"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("JAN PETRZILKA"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("KATERINA CERVENA"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("LAURA KNIGHT"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("ONDREJ BORZ"));
		myCreditsDepartment23.Persons.Add(new MyCreditsPerson("VOJTECH NEORAL"));
		MyCreditsDepartment myCreditsDepartment24 = new MyCreditsDepartment("{LOCG:Department_LiveOpsLeadTester}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment24);
		myCreditsDepartment24.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment24.Persons.Add(new MyCreditsPerson("LUDMILA DANILCHENKO"));
		MyCreditsDepartment myCreditsDepartment25 = new MyCreditsDepartment("{LOCG:Department_LiveOpsTesters}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment25);
		myCreditsDepartment25.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("ARTHUR LOCKE"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("JAN PETRZILKA"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("NEERAJ SHARMA"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("ONDREJ BORZ"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("VOJTECH NEORAL"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("KSENIIA TRAKHANOVA"));
		myCreditsDepartment25.Persons.Add(new MyCreditsPerson("MARIIA MILKA"));
		MyCreditsDepartment myCreditsDepartment26 = new MyCreditsDepartment("{LOCG:Department_CommunityPr}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment26);
		myCreditsDepartment26.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment26.Persons.Add(new MyCreditsPerson("VACLAV NOVOTNY"));
		myCreditsDepartment26.Persons.Add(new MyCreditsPerson("ARRON TAWN"));
		MyCreditsDepartment myCreditsDepartment27 = new MyCreditsDepartment("{LOCG:Department_GameAnalytics}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment27);
		myCreditsDepartment27.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment27.Persons.Add(new MyCreditsPerson("ENRICA LORIA"));
		MyCreditsDepartment myCreditsDepartment28 = new MyCreditsDepartment("{LOCG:Department_XboxPort}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment28);
		myCreditsDepartment28.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment28.Persons.Add(new MyCreditsPerson("JAN HLOUSEK"));
		myCreditsDepartment28.Persons.Add(new MyCreditsPerson("MARTIN PAVLICEK"));
		myCreditsDepartment28.Persons.Add(new MyCreditsPerson("DANIEL IILHA"));
		myCreditsDepartment28.Persons.Add(new MyCreditsPerson("FILIP DUSEK"));
		myCreditsDepartment28.Persons.Add(new MyCreditsPerson("PETR BERANEK"));
		MyCreditsDepartment myCreditsDepartment29 = new MyCreditsDepartment("{LOCG:Department_PlaystationPort}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment29);
		myCreditsDepartment29.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("JAN HLOUSEK"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("SICKHEAD GAMES, LLC"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("MICHAL KUCIS"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("VLADIMIR IVANOV"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("VLADISLAV POLGAR"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("ONDREJ NAHALKA"));
		myCreditsDepartment29.Persons.Add(new MyCreditsPerson("VOJTECH NEORAL"));
		MyCreditsDepartment myCreditsDepartment30 = new MyCreditsDepartment("Frostbite scenario");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment30);
		myCreditsDepartment30.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Petr Minarik"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Jan Vanecek"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Joachim Koolhof"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Mikko Saari"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Timothy Gatton"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Pepijn van Duijn"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Jesse Baule"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Dusan Repik"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Joel Wilcox"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Natiq Aghayev"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Jan Trauske"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Jan Golmic"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Kristiaan Renaerts"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Pavel Konfrst"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Lukas Tvrdon"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Satoko Yamaoko"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Nicole Draper"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Victor Hugo Monaco"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Chris Bayne a.k.a DirectedEnergy"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Lela Kovalenko a.k.a.Naburine"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Nathan \"Silverbane\" Steen"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Skyler \"Gorhamian\" Gorham"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Jacob \"wearsglasses\" Ruttenberg"));
		myCreditsDepartment30.Persons.Add(new MyCreditsPerson("Yang Yafang"));
		MyCreditsDepartment myCreditsDepartment31 = new MyCreditsDepartment("{LOCG:Department_Office}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment31);
		myCreditsDepartment31.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment31.Persons.Add(new MyCreditsPerson("LUCIE KRESTOVA"));
		myCreditsDepartment31.Persons.Add(new MyCreditsPerson("VACLAV NOVOTNY"));
		myCreditsDepartment31.Persons.Add(new MyCreditsPerson("TOMAS STROUHAL"));
		MyCreditsDepartment myCreditsDepartment32 = new MyCreditsDepartment("{LOCG:Department_CommunityManagers}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment32);
		myCreditsDepartment32.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("Dr Vagax"));
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("Conrad Larson"));
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("Dan2D3D"));
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("RayvenQ"));
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("Redphoenix"));
		myCreditsDepartment32.Persons.Add(new MyCreditsPerson("TodesRitter"));
		MyCreditsDepartment myCreditsDepartment33 = new MyCreditsDepartment("{LOCG:Department_ModContributors}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment33);
		myCreditsDepartment33.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Tyrsis"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Daniel \"Gwindalmir\" Osborne"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Morten \"Malware\" Aune Lyrstad"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Arindel"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Darth Biomech"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Night Lone"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Mexmer"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("JD.Horx"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("John \"Jimmacle\" Gross"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Logan Tyran"));
		myCreditsDepartment33.Persons.Add(new MyCreditsPerson("Joshua \"Whiplash141\" Banks"));
		MyCreditsDepartment myCreditsDepartment34 = new MyCreditsDepartment("{LOCG:Department_Translators}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment34);
		myCreditsDepartment34.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Damian \"Truzaku\" Komarek"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Julian Tomaszewski"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("George Grivas"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Олег \"AaLeSsHhKka\" Цюпка"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Maxim \"Ma)(imuM\" Lyashuk"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Axazel"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Baly94"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Dyret"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("gon.gged"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Huberto"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("HunterNephilim"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("nintendo22"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Quellix"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("raviool"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Dr. Bell"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Dominik Frydl"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Daniel Hloušek"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Andre Camara Marchi"));
		myCreditsDepartment34.Persons.Add(new MyCreditsPerson("Ociotek Traducciones"));
		myCreditsDepartment34.LogoTexture = "Textures\\Logo\\TranslatorsCN.dds";
		myCreditsDepartment34.LogoScale = 0.85f;
		myCreditsDepartment34.LogoTextureSize = MyRenderProxy.GetTextureSize(myCreditsDepartment34.LogoTexture);
		myCreditsDepartment34.LogoOffsetPost = 0.11f;
		MyCreditsDepartment myCreditsDepartment35 = new MyCreditsDepartment("{LOCG:Department_SpecialThanks}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment35);
		myCreditsDepartment35.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ABDULAZIZ ALDIGS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("DUSAN ANDRAS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ONDREJ ANGELOVIC"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("IVAN BARAN"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ANTON \"TOTAL\" BAUER"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JESSE BAULE"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ALES BRICH"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JOAO CARIAS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("THEO ESCAMEZ"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ALEX FLOREA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MIRO FARKAS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JAN GOLMIC"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MARIANNA HIRCAKOVA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("CESTMIR HOUSKA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JAKUB HRNCIR"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("LUKAS CHRAPEK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("LUKAS JANDIK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MARKETA JAROSOVA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JESSE SKY KING"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MARTIN KOCISEK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JOELLEN KOESTER"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("GREGORY KONTADAKIS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MARKO KORHONEN"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("TOMAS KOSEK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("RADOVAN KOTRLA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MARTIN KROSLAK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MICHAL KUCIS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("DANIEL LEIMBACH"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("SANDRA LENARDOVA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("RADKA LISA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("PERCY LIU"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("GEORGE MAMAKOS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JIRI MAREK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("BRANT MARTIN"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MATE MESZAROS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JAN NEKVAPIL"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MAREK OBRSAL"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("PAVEL OCOVAJ"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("PREMYSL PASKA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ONDREJ PETRZILKA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("FRANCESKO PRETTO"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("TOMAS PSENICKA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("DOMINIK RAGANCIK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("TOMAS RAMPAS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("KRISTIAAN RENAERTS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("DUSAN REPIK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("VILEM SOULAK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("RASTKO STANOJEVIC"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("SLOBODAN STEVIC"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("TIM TOXOPEUS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ERIN TRUITT"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("JAN VEBERSIK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("LUKAS VILIM"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MATEJ VLK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("ADAM WILLIAMS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("CHARLES WINTERS"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MICHAL WROBEL"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MICHAL ZAK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("MICHAL ZAVADAK"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("GRZEGORZ ZADROGA"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("PINGLE STUDIO"));
		myCreditsDepartment35.Persons.Add(new MyCreditsPerson("PETR KREJCI"));
		MyCreditsDepartment myCreditsDepartment36 = new MyCreditsDepartment("{LOCG:Department_MoreInfo}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment36);
		myCreditsDepartment36.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment36.Persons.Add(new MyCreditsPerson("{LOCG:Person_Web}"));
		myCreditsDepartment36.Persons.Add(new MyCreditsPerson("{LOCG:Person_FB}"));
		myCreditsDepartment36.Persons.Add(new MyCreditsPerson("{LOCG:Person_Twitter}"));
		MyCreditsDepartment myCreditsDepartment37 = new MyCreditsDepartment("{LOCG:Department_Licenses}");
		MyPerGameSettings.Credits.Departments.Add(myCreditsDepartment37);
		myCreditsDepartment37.Persons = new List<MyCreditsPerson>();
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("C# / XNA  port of Bullet - Copyright (c) 2011 Mark Neale <xexuxjy@hotmail.com>"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Bullet Physics Library - Copyright (c) 2003-2008 Erwin Coumans http://www.bulletphysics.com/"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Empty Keys UI - Copyright (c) 2020 Filip Dusek, Empty Keys"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("mod.io - Copyright (c) 2020 mod.io"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("FXAA - Copyright (c) 2010 NVIDIA Corporation. All rights reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("HBAO+ - Copyright (c) 2010 NVIDIA Corporation. All rights reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("StringBuilderExt - Copyright (c) Gavin Pugh 2010 - Released under the zlib license"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("SharpDX - Copyright (c) 2010-2012 SharpDX - Alexandre Mutel"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Parallel Tasks - Microsoft Public License (Ms-PL), http://paralleltasks.codeplex.com/"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Perlin's Improved Noise - http://mrl.nyu.edu/~perlin/noise/"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Trace Tool - Common Public License Version 1.0 (CPL)"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("GImpact - Copyright  (c) 2006 , Francisco León."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("RestSharp - Copyright © 2009-2020 John Sheehan, Andrew Young, Alexey Zimarev and RestSharp community"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("LitJson - Unlicensed"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Fody - Copyright (c) Simon Cropp"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("ProtoBuf - Copyright 2008 Google Inc.  All rights reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("ProtoBuf.Net - Copyright 2008 Marc Gravell"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("ImageSharp - Copyright (c) Six Labors"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Opus codec - Copyright (c) 2010-2011 Xiph.Org Foundation, Skype Limited; Written by Jean-Marc Valin and Koen Vos"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("RecastDetour - Copyright (c) 2009-2010 Mikko Mononen memon@inside.org"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Open Asset Import Library - Copyright (c) 2006-2010, Assimp Development Team"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Steamworks - Copyright (c) 1996-2014, Valve Corporation, All rights reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Steamworks.NET - Copyright (c) 2013-2019 Riley Labrecque"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Epic Online Services - Copyright Epic Games, Inc. All Rights Reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Xamarin - Copyright 2011-2016 Xamarin, Copyright 2016-2019 Microsoft Inc"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Havok - (C) Copyright 1999-2014 Telekinesys Research Limited t/a Havok. All Rights Reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Telerik - Copyright © 2020, Progress Software Corporation and/or its subsidiaries or affiliates. All Rights Reserved."));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("DirectShow Net Library - Copyright (C) 2007 directshownet"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("GameAnalytics - Copyright 2020 GameAnalytics"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("NLog - Copyright (c) 2004-2020 Jaroslaw Kowalski <jaak@jkowalski.net>, Kim Christensen, Julian Verdurmen"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("XamlBehaviors - Copyright (c) 2015 Microsoft"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("Newtonsoft.Json - Copyright (c) 2007 James Newton-King"));
		myCreditsDepartment37.Persons.Add(new MyCreditsPerson("SMAA - Copyright(c) 2013 Jorge Jimenez, Jose I.Echevarria, Belen Masia, Fernando Navarro and Diego Gutierrez"));
		MyCreditsNotice myCreditsNotice = new MyCreditsNotice();
		myCreditsNotice.LogoScale = 0.8f;
		myCreditsNotice.LogoTexture = "Textures\\Logo\\vrage_logo_2_0_small.dds";
		myCreditsNotice.LogoTextureSize = MyRenderProxy.GetTextureSize(myCreditsNotice.LogoTexture);
		myCreditsNotice.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_01}"));
		myCreditsNotice.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_02}"));
		myCreditsNotice.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_03}"));
		myCreditsNotice.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_04}"));
		MyPerGameSettings.Credits.CreditNotices.Add(myCreditsNotice);
		MyCreditsNotice myCreditsNotice2 = new MyCreditsNotice();
		myCreditsNotice2.LogoTexture = "Textures\\Logo\\havok.dds";
		myCreditsNotice2.LogoScale = 0.65f;
		myCreditsNotice2.LogoTextureSize = MyRenderProxy.GetTextureSize(myCreditsNotice2.LogoTexture);
		myCreditsNotice2.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_05}"));
		myCreditsNotice2.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_06}"));
		myCreditsNotice2.CreditNoticeLines.Add(new StringBuilder("{LOCG:NoticeLine_07}"));
		MyPerGameSettings.Credits.CreditNotices.Add(myCreditsNotice2);
		SetupSecrets();
	}

	private static void SetupSecrets()
	{
		MyPerGameSettings.GA_Public_GameKey = "27bae5ba5219bcd64ddbf83113eabb30";
		MyPerGameSettings.GA_Public_SecretKey = "d04e0431f97f90fae73b9d6ea99fc9746695bd11";
		MyPerGameSettings.GA_Dev_GameKey = "3a6b6ebdc48552beba3efe173488d8ba";
		MyPerGameSettings.GA_Dev_SecretKey = "caecaaa4a91f6b2598cf8ffb931b3573f20b4343";
		MyPerGameSettings.GA_Pirate_GameKey = "41827f7c8bfed902495e0e27cb57c495";
		MyPerGameSettings.GA_Pirate_SecretKey = "493b7cb3f0a472f940c0ba0c38efbb49e902cbec";
		MyPerGameSettings.GA_Other_GameKey = "4f02769277e62b4344da70967e99a2a0";
		MyPerGameSettings.GA_Other_SecretKey = "7fa773c228ce9534181adcfebf30d18bc6807d2b";
	}

	protected override void CheckGraphicsCard(MyRenderMessageVideoAdaptersResponse msgVideoAdapters)
	{
		base.CheckGraphicsCard(msgVideoAdapters);
		MyAdapterInfo myAdapterInfo = msgVideoAdapters.Adapters[MyVideoSettingsManager.CurrentDeviceSettings.AdapterOrdinal];
		MyPerformanceSettings defaults = MyGuiScreenOptionsGraphics.GetPreset(myAdapterInfo.Quality);
		if (myAdapterInfo.VRAM < 512000000)
		{
			defaults.RenderSettings.TextureQuality = (defaults.RenderSettings.VoxelTextureQuality = MyTextureQuality.LOW);
		}
		else if (myAdapterInfo.VRAM < 2000000000 && myAdapterInfo.Quality == MyRenderPresetEnum.HIGH)
		{
			defaults.RenderSettings.TextureQuality = (defaults.RenderSettings.VoxelTextureQuality = MyTextureQuality.MEDIUM);
		}
		bool force = myAdapterInfo.Quality > MyRenderPresetEnum.CUSTOM;
		if (MyPlatformGameSettings.FORCE_CLAMP_GRASS_DENSITY_FACTOR && myAdapterInfo.VRAM < MyPlatformGameSettings.GRASS_VRAM_SETTINGS_LIMIT)
		{
			float? grassDensityFactor = MySandboxGame.Config.GrassDensityFactor;
			if (grassDensityFactor.HasValue)
			{
				MySandboxGame.Config.GrassDensityFactor = MathHelper.Clamp(grassDensityFactor.Value, 0f, MyPlatformGameSettings.GRASS_DENSITY_FACTOR_FORCED_MAX);
			}
			float? grassDrawDistance = MySandboxGame.Config.GrassDrawDistance;
			if (grassDrawDistance.HasValue)
			{
				MySandboxGame.Config.GrassDrawDistance = MathHelper.Clamp(grassDrawDistance.Value, 0f, MyPlatformGameSettings.GRASS_DRAW_DISTANCE_FORCED_MAX);
			}
		}
		MyVideoSettingsManager.UpdateRenderSettingsFromConfig(ref defaults, force);
	}

	public static void SetupAnalytics()
	{
		MyLog.Default.WriteLine("SpaceEngineersGame.SetupAnalytics - START");
		string text;
		string apiKeyId;
		string apiKey;
		if (MyGameService.BranchName == null || MyGameService.BranchName == "RETAIL" || MyGameService.BranchName == "default")
		{
			text = "events-se-prod.ds";
			apiKeyId = "5R4Vi5IBdjFk_f9hvLm8";
			apiKey = "nBZypT7SQhOoXU8biukmaQ";
		}
		else
		{
			text = "events-se-dev.ds";
			apiKeyId = "CXsUi5IBf0lt-gW0zV1W";
			apiKey = "mEj2YP_AQYOozHu_WaPYOQ";
		}
		string eventStoragePath = Path.Combine(MyFileSystem.TempPath, "ElasticAnalyticsEvents");
		int maxStoredEvents = 1000;
		string apiUrl = "https://9de1fbe0eed74ab49772fa5324e02c8c.eu-central-1.aws.cloud.es.io:9243/" + text + "/_doc";
		MySpaceAnalytics.Instance.RegisterAnalyticsTracker(new MyElasticAnalytics(apiUrl, apiKeyId, apiKey, eventStoragePath, maxStoredEvents));
		string text2 = "se-heartbeat";
		string apiKeyId2 = "wh86i5IBdjFk_f9hAYo7";
		string apiKey2 = "vRQUvA8ZQzuCr7x16dXmHA";
		MyElasticAnalytics heartbeatTracker = new MyElasticAnalytics("https://9de1fbe0eed74ab49772fa5324e02c8c.eu-central-1.aws.cloud.es.io:9243/" + text2 + "/_doc", apiKeyId2, apiKey2, null, 0);
		MySpaceAnalytics.Instance.RegisterHeartbeatTracker(heartbeatTracker, TimeSpan.FromMinutes(5.0));
		MyVRage.Platform.System.OnSuspending += MySpaceAnalytics.Instance.OnSuspending;
		MyVRage.Platform.System.OnResuming += MySpaceAnalytics.Instance.OnResuming;
		MyLog.Default.WriteLine("SpaceEngineersGame.SetupAnalytics - END");
	}

	protected override void InitServices()
	{
		base.InitServices();
		ServiceManager.Instance.AddService((IMyGuiScreenFactoryService)new MyGuiScreenFactoryService());
	}
}
