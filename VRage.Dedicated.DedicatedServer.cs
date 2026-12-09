using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Xml.Linq;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Sandbox;
using Sandbox.Engine.Analytics;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Platform;
using Sandbox.Game;
using Sandbox.Game.World;
using VRage.Analytics;
using VRage.Dedicated.RemoteAPI;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.ObjectBuilder;
using VRage.Plugins;
using VRage.Profiler;
using VRage.Service;
using VRage.Utils;
using VRageRender;

namespace VRage.Dedicated;

public static class DedicatedServer
{
	private const int SW_HIDE = 0;

	private const int SW_SHOW = 5;

	private static string m_serverInstanceName;

	private static bool m_startServer;

	public static readonly string DefaultInstanceName = "Default";

	private const uint GENERIC_WRITE = 1073741824u;

	private const uint GENERIC_READ = 2147483648u;

	private const uint FILE_SHARE_READ = 1u;

	private const uint FILE_SHARE_WRITE = 2u;

	private const uint OPEN_EXISTING = 3u;

	private const uint FILE_ATTRIBUTE_NORMAL = 128u;

	private const uint ERROR_ACCESS_DENIED = 5u;

	private const uint ATTACH_PARENT = uint.MaxValue;

	private static Stream m_stdInput;

	private static byte[] m_stdInputBuffer = new byte[2];

	private static bool m_exit;

	public static Action<bool> InitializeServices { get; private set; }

	public static bool AddDateToLog
	{
		get
		{
			try
			{
				RegistryKey currentKey = Registry.LocalMachine.TryOpenKey("Software");
				RegistryKey registryKey = (Environment.Is64BitProcess ? currentKey.TryOpenKey("Wow6432Node").TryOpenKey("KeenSoftwareHouse").TryOpenKey(MyPerServerSettings.GameDSName) : currentKey.TryOpenKey("KeenSoftwareHouse").TryOpenKey(MyPerServerSettings.GameDSName));
				if (registryKey != null && registryKey.GetValue("AddDateToLog") != null)
				{
					return Convert.ToBoolean(registryKey.GetValue("AddDateToLog"));
				}
				return true;
			}
			catch
			{
				return true;
			}
		}
		set
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("Software", writable: true);
			using RegistryKey registryKey2 = (Environment.Is64BitProcess ? registryKey.OpenSubKey("Wow6432Node", writable: true) : registryKey);
			using RegistryKey registryKey3 = registryKey2.CreateSubKey("KeenSoftwareHouse", RegistryKeyPermissionCheck.ReadWriteSubTree);
			using RegistryKey registryKey4 = registryKey3.CreateSubKey(MyPerServerSettings.GameDSName, RegistryKeyPermissionCheck.ReadWriteSubTree);
			registryKey4.SetValue("AddDateToLog", value);
		}
	}

	public static bool SendLogToKeen
	{
		get
		{
			try
			{
				RegistryKey currentKey = Registry.LocalMachine.TryOpenKey("Software");
				RegistryKey registryKey = (Environment.Is64BitProcess ? currentKey.TryOpenKey("Wow6432Node").TryOpenKey("KeenSoftwareHouse").TryOpenKey(MyPerServerSettings.GameDSName) : currentKey.TryOpenKey("KeenSoftwareHouse").TryOpenKey(MyPerServerSettings.GameDSName));
				if (registryKey != null && registryKey.GetValue("SendLogToKeen") != null)
				{
					return Convert.ToBoolean(registryKey.GetValue("SendLogToKeen"));
				}
				return true;
			}
			catch
			{
				return true;
			}
		}
		set
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("Software", writable: true);
			using RegistryKey registryKey2 = (Environment.Is64BitProcess ? registryKey.OpenSubKey("Wow6432Node", writable: true) : registryKey);
			using RegistryKey registryKey3 = registryKey2.CreateSubKey("KeenSoftwareHouse", RegistryKeyPermissionCheck.ReadWriteSubTree);
			using RegistryKey registryKey4 = registryKey3.CreateSubKey(MyPerServerSettings.GameDSName, RegistryKeyPermissionCheck.ReadWriteSubTree);
			registryKey4.SetValue("SendLogToKeen", value);
		}
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetConsoleWindow();

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	public static void Run(string[] args, Action<bool> initializeServices)
	{
		InitializeServices = initializeServices;
		if (!ProcessArgs(args))
		{
			if (Environment.UserInteractive)
			{
				MyPlugins.RegisterGameAssemblyFile(MyPerGameSettings.GameModAssembly);
				MyPlugins.RegisterGameObjectBuildersAssemblyFile(MyPerGameSettings.GameModObjBuildersAssembly);
				MyPlugins.RegisterSandboxAssemblyFile(MyPerGameSettings.SandboxAssembly);
				MyPlugins.RegisterSandboxGameAssemblyFile(MyPerGameSettings.SandboxGameAssembly);
				MyPlugins.RegisterFromArgs(args);
				MyPlugins.Load();
				MyGlobalTypeMetadata.Static.Init();
				ShowWindow(GetConsoleWindow(), 0);
				MyConfigurator.Start(m_serverInstanceName, m_startServer);
				MyPlugins.Unload();
			}
			else
			{
				MyServiceBase.Run(new WindowsService());
			}
		}
	}

	[DllImport("kernel32.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Auto, SetLastError = true)]
	private static extern int AllocConsole();

	[DllImport("kernel32.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Auto, SetLastError = true)]
	private static extern uint AttachConsole(uint dwProcessId);

	[DllImport("kernel32.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Auto, SetLastError = true)]
	private static extern IntPtr CreateFileW(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

	private static string GetUserDataPath(bool isService, string instanceName)
	{
		if (!isService)
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), MyPerServerSettings.GameDSName);
		}
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), MyPerServerSettings.GameDSName, instanceName);
	}

	internal static void RunMain(string instanceName, string customPath, bool isService, bool showConsole = true, bool checkAlive = false)
	{
		MyRenderProfiler.ShallowProfileOnly = true;
		MySimpleProfiler.ENABLE_SIMPLE_PROFILER = false;
		string userDataPath = (string.IsNullOrEmpty(customPath) ? GetUserDataPath(isService, instanceName) : customPath);
		if (showConsole && Environment.UserInteractive)
		{
			MySandboxGame.IsConsoleVisible = true;
			if (AttachConsole(uint.MaxValue) == 0 && (long)Marshal.GetLastWin32Error() != 5 && AllocConsole() != 0)
			{
				InitializeInStream();
				InitializeOutStream();
			}
		}
		MyConsolePipeWriter myConsolePipeWriter = null;
		if (isService)
		{
			myConsolePipeWriter = new MyConsolePipeWriter(MyPerServerSettings.GameName + "_ConsolePipe_" + instanceName);
			Console.SetOut(myConsolePipeWriter);
		}
		if (checkAlive)
		{
			StartParentProcessIsAliveCheckingThread();
		}
		MyInitializer.InvokeBeforeRun(MyPerServerSettings.AppId, MyPerServerSettings.GameDSName, null, userDataPath, AddDateToLog);
		ulong totalPhysicalMemory = MyVRage.Platform.System.GetTotalPhysicalMemory();
		if (Environment.ProcessorCount < 3 || MySandboxGame.CPUFrequency < 3200 || totalPhysicalMemory < 6000000000L)
		{
			MySandboxGame.InsufficientHardware = true;
			Console.WriteLine("Computer does not meet minimum requirements, forcing Experimental mode");
		}
		if (!IsVcRedist2019Installed())
		{
			Console.WriteLine("Please install latest C++ redistributable package for 2015-2019 x64");
			MyLog.Default.Error("Please install latest C++ redistributable package for 2015-2019 x64");
			ExitCleanup(myConsolePipeWriter);
		}
		else
		{
			do
			{
				RunInternal(instanceName);
			}
			while (MySandboxGame.IsReloading);
			ExitCleanup(myConsolePipeWriter);
		}
	}

	private static void ExitCleanup(MyConsolePipeWriter consoleWriter)
	{
		MyInitializer.InvokeAfterRun();
		consoleWriter?.Close();
		if (m_stdInput != null)
		{
			m_exit = true;
			m_stdInput.Close();
		}
	}

	public static bool IsVcRedist2019Installed()
	{
		RegistryKey currentKey = Registry.LocalMachine.TryOpenKey("SOFTWARE").TryOpenKey("Classes").TryOpenKey("Installer")
			.TryOpenKey("Dependencies");
		RegistryKey registryKey = currentKey.TryOpenKey("Microsoft.VS.VC_RuntimeAdditionalVSU_amd64,v14");
		if (registryKey == null)
		{
			registryKey = currentKey.TryOpenKey("Microsoft.VS.VC_RuntimeMinimumVSU_amd64,v14");
		}
		return registryKey != null;
	}

	public static void InitConsoleCompatibility()
	{
		MyPlatformGameSettings.CONSOLE_COMPATIBLE = MySandboxGame.ConfigDedicated.ConsoleCompatibility;
	}

	private static void InitializeOutStream()
	{
		FileStream fileStream = CreateFileStream("CONOUT$", 1073741824u, 2u, FileAccess.Write);
		if (fileStream != null)
		{
			StreamWriter streamWriter = new StreamWriter(fileStream)
			{
				AutoFlush = true
			};
			Console.SetOut(streamWriter);
			Console.SetError(streamWriter);
		}
	}

	private static void InitializeInStream()
	{
		FileStream fileStream = CreateFileStream("CONIN$", 2147483648u, 1u, FileAccess.Read);
		if (fileStream != null)
		{
			Console.SetIn(new StreamReader(fileStream));
		}
	}

	private static FileStream CreateFileStream(string name, uint win32DesiredAccess, uint win32ShareMode, FileAccess dotNetFileAccess)
	{
		SafeFileHandle safeFileHandle = new SafeFileHandle(CreateFileW(name, win32DesiredAccess, win32ShareMode, IntPtr.Zero, 3u, 128u, IntPtr.Zero), ownsHandle: true);
		if (!safeFileHandle.IsInvalid)
		{
			return new FileStream(safeFileHandle, dotNetFileAccess);
		}
		return null;
	}

	public static XDocument CreateUpdateConfiguration(string branchName, string branchPassword, string serverDirectory, string serverExecutable, string serverInstance)
	{
		return new XDocument(new XElement("UpdateConfiguration", new XAttribute("BranchName", branchName), new XAttribute("BranchPassword", branchPassword), new XAttribute("ServerDirectory", serverDirectory), new XAttribute("ServerExecutable", serverExecutable), new XAttribute("ServerInstance", serverInstance)));
	}

	private static void StartParentProcessIsAliveCheckingThread()
	{
		Thread thread = new Thread(CheckIfParentProcessIsAlive);
		thread.IsBackground = true;
		thread.Start();
	}

	private static void CheckIfParentProcessIsAlive()
	{
		if (m_stdInput == null)
		{
			m_stdInput = Console.OpenStandardInput();
		}
		m_exit = false;
		while (!m_exit)
		{
			if (MySandboxGame.Static == null || MySession.Static == null || !MySession.Static.Ready)
			{
				Thread.Sleep(10000);
				continue;
			}
			m_stdInput.BeginRead(m_stdInputBuffer, 0, m_stdInputBuffer.Length, (IAsyncResult result) =>
			{
				if (result.IsCompleted && !m_exit)
				{
					int num = 0;
					try
					{
						num = m_stdInput.EndRead(result);
					}
					catch (NotSupportedException)
					{
						return;
					}
					if (num == 0)
					{
						MySandboxGame.ExitThreadSafe();
						m_exit = true;
					}
				}
			}, null);
		}
	}

	private static void RunInternal(string instanceName)
	{
		if (!MySandboxGame.IsReloading)
		{
			MyFileSystem.InitUserSpecific(null);
		}
		MySandboxGame.IsReloading = false;
		MyRenderProxy.Initialize(new MyNullRender());
		int? gameVersion = MyPerGameSettings.BasicGameInfo.GameVersion;
		MyFinalBuildConstants.APP_VERSION = (gameVersion.HasValue ? ((MyVersion)gameVersion.GetValueOrDefault()) : null);
		MyNetworkMonitor.Init();
		MySandboxGame.ConfigDedicated.Load();
		if (Environment.GetCommandLineArgs().Contains("-consoleCompatibility"))
		{
			MySandboxGame.ConfigDedicated.ConsoleCompatibility = true;
		}
		InitConsoleCompatibility();
		InitializeServices(obj: true);
		MyServerWatcher myServerWatcher = null;
		using (MySandboxGame mySandboxGame = NewGame())
		{
			if (!MyGameService.HasGameServer)
			{
				MyLog.Default.WriteLineAndConsole(MyGameService.Networking.ServiceName + " service is not running! Please reinstall dedicated server.");
				return;
			}
			if (mySandboxGame != null)
			{
				MyLog.Default.WriteLineAndConsole("Server Name: " + MySandboxGame.ConfigDedicated.ServerName);
				MyLog.Default.WriteLineAndConsole("World Name: " + MySandboxGame.ConfigDedicated.WorldName);
				MyRemoteServer myRemoteServer = null;
				if (MySandboxGame.ConfigDedicated.RemoteApiEnabled && !string.IsNullOrEmpty(MySandboxGame.ConfigDedicated.RemoteSecurityKey))
				{
					myRemoteServer = new MyRemoteServer(MySandboxGame.ConfigDedicated.RemoteApiIP, MySandboxGame.ConfigDedicated.RemoteApiPort, MySandboxGame.ConfigDedicated.RemoteSecurityKey);
				}
				SetupAnalytics();
				if (MySandboxGame.ConfigDedicated.AutoRestartEnabled)
				{
					MyLog.Default.WriteLineAndConsole("Auto Restart Enabled");
					int milisecondsCheckAliveInterval = (int)(MySandboxGame.ConfigDedicated.WatcherInterval * 1000f);
					uint intervalFrameLimit = (uint)(MySandboxGame.ConfigDedicated.WatcherInterval * 60f * MySandboxGame.ConfigDedicated.WatcherSimulationSpeedMinimum);
					myServerWatcher = new MyServerWatcher(milisecondsCheckAliveInterval, intervalFrameLimit, TimeSpan.FromMinutes(1.0));
					myServerWatcher.Start();
				}
				mySandboxGame.Run();
				if (MySandboxGame.ConfigDedicated.RemoteApiEnabled && myRemoteServer != null && myRemoteServer.IsRunning)
				{
					myRemoteServer.Stop();
				}
				if (mySandboxGame.IsRestartingForUpdate)
				{
					string fullName = new FileInfo(MyFileSystem.ExePath).Directory.FullName;
					string path = AppDomain.CurrentDomain.FriendlyName.Replace(".vshost", string.Empty);
					string serverExecutable = Path.Combine(MyFileSystem.ExePath, path);
					XDocument xDocument = CreateUpdateConfiguration(MySandboxGame.ConfigDedicated.AutoUpdateSteamBranch, MySandboxGame.ConfigDedicated.AutoUpdateBranchPassword, fullName, serverExecutable, instanceName);
					string text = Path.Combine(MyFileSystem.UserDataPath, "Updater");
					MyFileSystem.EnsureDirectoryExists(text);
					string fileName = Path.Combine(text, "UpdateConfiguration.xml");
					xDocument.Save(fileName);
				}
			}
		}
		MyGameService.ShutDown();
		myServerWatcher?.Stop();
		if (MySandboxGame.IsConsoleVisible && !MySandboxGame.IsReloading && !Console.IsInputRedirected)
		{
			Console.WriteLine("Server stopped, press any key to close this window");
			Console.ReadKey(intercept: false);
		}
	}

	private static MySandboxGame NewGame()
	{
		MySandboxGame result = null;
		try
		{
			result = new MySandboxGame(Environment.GetCommandLineArgs().Skip(1).ToArray(), (IntPtr)0);
		}
		catch (FileNotFoundException ex)
		{
			Console.WriteLine("ERROR: Could not find necessary assembly dependencies. C# redistributable may be missing. Affected file: " + ex.FileName);
		}
		catch (FileLoadException ex2)
		{
			Console.WriteLine("ERROR: Could not load necessary assembly dependencies. C# redistributable may be missing. Affected file: " + ex2.FileName);
		}
		catch (InvalidOperationException ex3)
		{
			if (!(ex3.InnerException is UnauthorizedAccessException ex4))
			{
				throw;
			}
			Console.WriteLine("ERROR: " + ex4.Message);
		}
		return result;
	}

	public static void SetupAnalytics()
	{
		MyPerGameSettings.BasicGameInfo.AnalyticId = (MySandboxGame.ConfigDedicated.ConsoleCompatibility ? "SEXDS" : "SEDS");
		string text = "events-seds-prod.ds";
		string apiKeyId = "rR4Wi5IBdjFk_f9hUbyP";
		string apiKey = "JXwh4gIWQDCtoBoU_Fgm4A";
		string eventStoragePath = Path.Combine(MyFileSystem.TempPath, "ElasticAnalyticsEvents");
		int maxStoredEvents = 1000;
		string apiUrl = "https://9de1fbe0eed74ab49772fa5324e02c8c.eu-central-1.aws.cloud.es.io:9243/" + text + "/_doc";
		MySpaceAnalytics.Instance.RegisterAnalyticsTracker(new MyElasticAnalytics(apiUrl, apiKeyId, apiKey, eventStoragePath, maxStoredEvents));
		MyVRage.Platform.Render.OnSuspending += MySpaceAnalytics.Instance.OnSuspending;
		MyVRage.Platform.Render.OnResuming += MySpaceAnalytics.Instance.OnResuming;
		MyLog.Default.WriteLine("SpaceEngineersGame.SetupAnalytics - END");
	}

	public static bool ProcessArgs(string[] args)
	{
		if (MyVRage.Platform.CrashReporting.ExtractCrashAnalyticsReport(args, out var _, out var info, out var _, out var _))
		{
			MyInitializer.InitFileSystem(GetUserDataPath(isService: false, null));
			MyErrorReporter.ReportNotInteractive(args[1], info.AnalyticId, includeAdditionalLogs: true, null, isCrash: true, null, null, info);
			return true;
		}
		Sandbox.Engine.Platform.Game.IsDedicated = true;
		string customPath = null;
		if (args.Contains("-ignorelastsession"))
		{
			Sandbox.Engine.Platform.Game.IgnoreLastSession = true;
		}
		Environment.SetEnvironmentVariable("SteamAppId", MyPerServerSettings.AppId.ToString());
		if (args.Contains("-maxPlayers"))
		{
			int num = args.ToList().IndexOf("-maxPlayers");
			if (num + 1 < args.Length)
			{
				string s = args[num + 1];
				int result = 0;
				if (int.TryParse(s, out result))
				{
					MyDedicatedServerOverrides.MaxPlayers = result;
				}
			}
		}
		if (args.Contains("-ip"))
		{
			int num2 = args.ToList().IndexOf("-ip");
			if (num2 + 1 < args.Length)
			{
				IPAddress.TryParse(args[num2 + 1], out MyDedicatedServerOverrides.IpAddress);
			}
		}
		if (args.Contains("-port"))
		{
			int num3 = args.ToList().IndexOf("-port");
			if (num3 + 1 < args.Length && int.TryParse(args[num3 + 1], out var result2))
			{
				MyDedicatedServerOverrides.Port = result2;
			}
		}
		if (args.Contains("-path"))
		{
			int num4 = args.ToList().IndexOf("-path");
			if (num4 + 1 >= args.Length)
			{
				return true;
			}
			string text = args[num4 + 1];
			text = text.Trim('"');
			if (text.Length > 1 && text[1] == ':')
			{
				if (!Directory.Exists(text))
				{
					return true;
				}
			}
			else
			{
				text = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), text);
				if (!Directory.Exists(text))
				{
					return true;
				}
			}
			customPath = text;
		}
		bool checkAlive = args.Contains("-checkAlive");
		foreach (string text2 in args)
		{
			string text3 = "-session:";
			if (text2.StartsWith(text3))
			{
				string text4 = text2.Substring(text3.Length);
				int num5 = text4.LastIndexOfAny("\\/".ToCharArray());
				string gameName = "Unknown";
				if (num5 != -1)
				{
					gameName = text4.Substring(num5 + 1);
				}
				MyLocalCache.LastSessionOverride = new MyObjectBuilder_LastSession
				{
					Path = text4,
					GameName = gameName
				};
				break;
			}
		}
		if (args.Contains("-console"))
		{
			RunMain(DefaultInstanceName, customPath, isService: false, showConsole: true, checkAlive);
			return true;
		}
		if (args.Contains("-noconsole"))
		{
			RunMain(DefaultInstanceName, customPath, isService: false, showConsole: false, checkAlive);
			return true;
		}
		if (args.Contains("-selectInstance"))
		{
			int num6 = args.ToList().IndexOf("-selectInstance");
			if (num6 + 1 < args.Length)
			{
				m_serverInstanceName = args[num6 + 1];
			}
		}
		if (args.Contains("-start"))
		{
			m_startServer = true;
		}
		return false;
	}

	private static RegistryKey TryOpenKey(this RegistryKey currentKey, string subkey)
	{
		return currentKey?.OpenSubKey(subkey);
	}

	public static string GetArguments()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		bool flag = true;
		string text = "";
		string[] array = commandLineArgs;
		foreach (string text2 in array)
		{
			if (flag)
			{
				flag = false;
			}
			else
			{
				text = text + text2 + " ";
			}
		}
		return text;
	}
}
