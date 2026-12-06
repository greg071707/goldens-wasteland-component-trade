using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.Weapons;
using Sandbox.Game.World;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders;
using VRage.Game.ObjectBuilders.Campaign;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.Game.ObjectBuilders.VisualScripting;
using VRage.GameServices;
using VRage.Library.Utils;
using VRage.ObjectBuilders.Private;
using VRage.Utils;
using VRageMath;
using VRageRender;
using VRageRender.Messages;

namespace Sandbox.Engine.Networking;

public class MyLocalCache
{
	private class SameWorldComparer : EqualityComparer<Tuple<string, MyWorldInfo>>
	{
		private static SameWorldComparer m_static;

		public static SameWorldComparer Static
		{
			get
			{
				if (m_static == null)
				{
					m_static = new SameWorldComparer();
				}
				return m_static;
			}
		}

		public override bool Equals(Tuple<string, MyWorldInfo> t1, Tuple<string, MyWorldInfo> t2)
		{
			return Path.GetFileName(t1.Item1).Equals(Path.GetFileName(t2.Item1));
		}

		public override int GetHashCode(Tuple<string, MyWorldInfo> t)
		{
			return Path.GetFileName(t.Item1).GetHashCode();
		}
	}

	private class SameCloudWorldComparer : EqualityComparer<Tuple<string, MyWorldInfo>>
	{
		private static SameCloudWorldComparer m_static;

		public static SameCloudWorldComparer Static
		{
			get
			{
				if (m_static == null)
				{
					m_static = new SameCloudWorldComparer();
				}
				return m_static;
			}
		}

		public override bool Equals(Tuple<string, MyWorldInfo> t1, Tuple<string, MyWorldInfo> t2)
		{
			return t1.Item1.Equals(t2.Item1);
		}

		public override int GetHashCode(Tuple<string, MyWorldInfo> t)
		{
			return Path.GetFileName(t.Item1).GetHashCode();
		}
	}

	public const string CHECKPOINT_FILE = "Sandbox.sbc";

	private const string WORLD_CONFIGURATION_FILE = "Sandbox_config.sbc";

	private const string LAST_SESSION_FILE = "LastSession.sbl";

	private const string INVENTORY_FILE = "ActiveInventory.sbl";

	public static MyObjectBuilder_LastSession LastSessionOverride;

	public static string LastSessionPath => Path.Combine(MyFileSystem.SavesPath, "LastSession.sbl");

	public static string LastSessionCloudPath => "Session/cloud/LastSession.sbl";

	public static string ContentSessionsPath => "Worlds";

	public static string Scenarios => "Scenarios";

	public static string CustomWorlds => "CustomWorlds";

	private static string GetSectorPath(string sessionPath, Vector3I sectorPosition)
	{
		if (!sessionPath.EndsWith("/"))
		{
			sessionPath += "/";
		}
		return sessionPath + GetSectorName(sectorPosition) + ".sbs";
	}

	private static string GetSectorName(Vector3I sectorPosition)
	{
		return string.Format("{0}_{1}_{2}_{3}_", "SANDBOX", sectorPosition.X, sectorPosition.Y, sectorPosition.Z);
	}

	public static string GetSessionSavesPath(string sessionUniqueName, bool contentFolder, bool createIfNotExists = true, bool isCloud = false)
	{
		string text;
		if (isCloud)
		{
			text = "Worlds/cloud/" + sessionUniqueName;
			if (!text.EndsWith("/"))
			{
				text += "/";
			}
			return text;
		}
		text = ((!contentFolder) ? Path.Combine(MyFileSystem.SavesPath, sessionUniqueName) : Path.Combine(MyFileSystem.ContentPath, ContentSessionsPath, sessionUniqueName));
		if (createIfNotExists)
		{
			Directory.CreateDirectory(text);
		}
		return text;
	}

	private static MyWorldInfo LoadWorldInfoFromCloud(string containerName)
	{
		try
		{
			using Stream stream = new MemoryStream(MyGameService.LoadFromCloud(MyCloudHelper.Combine(containerName, "Sandbox.sbc"))).UnwrapGZip();
			MyWorldInfo myWorldInfo = LoadWorldInfo(stream);
			myWorldInfo.StorageSize = MyCloudHelper.GetStorageSize(containerName);
			return myWorldInfo;
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine(ex);
			return new MyWorldInfo
			{
				IsCorrupted = true
			};
		}
	}

	public static string GetSessionPathFromScenario(string path, bool forceConsoleCompatible, out bool isCompatible, string pathToContentDir = null)
	{
		string[] files = Directory.GetFiles(path, "*.scf");
		isCompatible = true;
		if (files.Length != 0 && MyObjectBuilderSerializerKeen.DeserializeXML(files[0], out MyObjectBuilder_VSFiles objectBuilder))
		{
			return GetSessionPathFromScenarioObjectBuilder(objectBuilder.Campaign, (pathToContentDir != null) ? pathToContentDir : path, forceConsoleCompatible, out isCompatible);
		}
		return null;
	}

	public static string GetSessionPathFromScenarioObjectBuilder(MyObjectBuilder_Campaign ob, string path, bool forceConsoleCompatible, out bool isCompatible)
	{
		isCompatible = true;
		MyObjectBuilder_CampaignSM myObjectBuilder_CampaignSM = null;
		if (ob.StateMachines != null)
		{
			if (ob.StateMachines.Length == 0)
			{
				isCompatible = false;
				return null;
			}
			ob.StateMachine = ob.StateMachines[0];
			if (ob.SupportedPlatforms != null && ob.SupportedPlatforms.Length != 0)
			{
				if (MyPlatformGameSettings.CONSOLE_COMPATIBLE | forceConsoleCompatible)
				{
					MyObjectBuilder_Campaign.MySupportedPlatform platform = ob.SupportedPlatforms.FirstOrDefault((MyObjectBuilder_Campaign.MySupportedPlatform x) => x.ConsoleCompatible);
					myObjectBuilder_CampaignSM = ob.StateMachines.FirstOrDefault((MyObjectBuilder_CampaignSM x) => x.Name == platform.StateMachine);
				}
				else
				{
					MyObjectBuilder_Campaign.MySupportedPlatform platform2 = ob.SupportedPlatforms.FirstOrDefault((MyObjectBuilder_Campaign.MySupportedPlatform x) => !x.ConsoleCompatible);
					myObjectBuilder_CampaignSM = ob.StateMachines.FirstOrDefault((MyObjectBuilder_CampaignSM x) => x.Name == platform2.StateMachine);
				}
			}
			else
			{
				myObjectBuilder_CampaignSM = ob.StateMachine;
			}
		}
		else
		{
			myObjectBuilder_CampaignSM = ob.StateMachine;
		}
		if (myObjectBuilder_CampaignSM != null && myObjectBuilder_CampaignSM.Nodes[0]?.SaveFilePath != null)
		{
			return Path.Combine(path, myObjectBuilder_CampaignSM.Nodes[0].SaveFilePath);
		}
		isCompatible = false;
		return null;
	}

	public static MyWorldInfo GetWorldInfoFromScenario(string sessionPath, out bool isCompatible, bool configOnly = false)
	{
		string text = sessionPath;
		if (text.EndsWith(".sbc", StringComparison.OrdinalIgnoreCase))
		{
			text = Path.GetDirectoryName(text);
		}
		IEnumerable<string> files = MyFileSystem.GetFiles(text, "*.scf");
		isCompatible = true;
		if (files.Count() > 0 && MyObjectBuilderSerializerKeen.DeserializeXML(files.First(), out MyObjectBuilder_VSFiles objectBuilder))
		{
			MyWorldInfo myWorldInfo = new MyWorldInfo();
			myWorldInfo.SessionName = MyStatControlText.SubstituteTexts(objectBuilder.Campaign.Name);
			myWorldInfo.Description = objectBuilder.Campaign.Description;
			if (MyFileSystem.DirectoryExists(text))
			{
				try
				{
					myWorldInfo.StorageSize = MyFileSystem.GetStorageSize(text);
				}
				catch (IOException)
				{
					MyLog.Default.Warning("GetWorldInfoFromScenario GetStorageSize " + text);
				}
			}
			myWorldInfo.SessionPath = GetSessionPathFromScenarioObjectBuilder(objectBuilder.Campaign, text, forceConsoleCompatible: false, out isCompatible);
			if (!isCompatible)
			{
				return null;
			}
			if (!string.IsNullOrEmpty(myWorldInfo.SessionPath))
			{
				if (configOnly)
				{
					return LoadWorldInfoFromConfig(myWorldInfo.SessionPath);
				}
				MyWorldInfo myWorldInfo2 = LoadWorldInfoFromCheckpoint(myWorldInfo.SessionPath);
				if (myWorldInfo2 != null)
				{
					myWorldInfo.IsExperimental = myWorldInfo2.IsExperimental;
				}
			}
			MyObjectBuilder_Checkpoint myObjectBuilder_Checkpoint = LoadCheckpoint(myWorldInfo.SessionPath, out var _);
			if (myObjectBuilder_Checkpoint != null)
			{
				MyObjectBuilder_CampaignSessionComponent myObjectBuilder_CampaignSessionComponent = myObjectBuilder_Checkpoint.SessionComponents.OfType<MyObjectBuilder_CampaignSessionComponent>().FirstOrDefault();
				if (myObjectBuilder_CampaignSessionComponent != null)
				{
					myWorldInfo.IsCampaign |= MyCampaignManager.Static != null && MyCampaignManager.Static.IsCampaign(myObjectBuilder_CampaignSessionComponent);
				}
			}
			return myWorldInfo;
		}
		return null;
	}

	public static MyWorldInfo LoadWorldInfoFromFile(string sessionPath, bool configOnly = false)
	{
		MyWorldInfo worldInfoFromScenario = GetWorldInfoFromScenario(sessionPath, out var isCompatible, configOnly);
		if (worldInfoFromScenario != null || !isCompatible)
		{
			if (worldInfoFromScenario != null)
			{
				worldInfoFromScenario.SessionDirectoryPath = sessionPath;
			}
			return worldInfoFromScenario;
		}
		worldInfoFromScenario = ((!configOnly) ? LoadWorldInfoFromCheckpoint(sessionPath) : LoadWorldInfoFromConfig(sessionPath));
		if (worldInfoFromScenario != null)
		{
			worldInfoFromScenario.SessionDirectoryPath = sessionPath;
		}
		return worldInfoFromScenario;
	}

	private static MyWorldInfo LoadWorldInfoFromCheckpoint(string sessionPath)
	{
		try
		{
			sessionPath = PathUtils.Normalize(sessionPath);
			if (sessionPath.EndsWith(".sbc", StringComparison.OrdinalIgnoreCase))
			{
				sessionPath = Path.GetDirectoryName(sessionPath);
			}
			string path = Path.Combine(sessionPath, "Sandbox.sbc");
			if (!MyFileSystem.FileExists(path))
			{
				return null;
			}
			using Stream stream = MyFileSystem.OpenRead(path).UnwrapGZip();
			MyWorldInfo myWorldInfo = LoadWorldInfo(stream);
			if (File.Exists(sessionPath))
			{
				FileInfo fileInfo = new FileInfo(sessionPath);
				myWorldInfo.StorageSize = (ulong)fileInfo.Length;
			}
			else if (Directory.Exists(sessionPath))
			{
				myWorldInfo.StorageSize = MyFileSystem.GetStorageSize(sessionPath);
			}
			return myWorldInfo;
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine(ex);
			return new MyWorldInfo
			{
				IsCorrupted = true
			};
		}
	}

	private static MyWorldInfo LoadWorldInfoFromConfig(string sessionPath)
	{
		try
		{
			sessionPath = PathUtils.Normalize(sessionPath);
			if (sessionPath.EndsWith(".sbc", StringComparison.OrdinalIgnoreCase))
			{
				sessionPath = Path.GetDirectoryName(sessionPath);
			}
			string path = Path.Combine(sessionPath, "Sandbox_config.sbc");
			if (!MyFileSystem.FileExists(path))
			{
				return LoadWorldInfoFromCheckpoint(sessionPath);
			}
			using Stream stream = MyFileSystem.OpenRead(path).UnwrapGZip();
			MyWorldInfo myWorldInfo = LoadWorldInfo(stream);
			myWorldInfo.SessionPath = sessionPath;
			if (File.Exists(sessionPath))
			{
				FileInfo fileInfo = new FileInfo(sessionPath);
				myWorldInfo.StorageSize = (ulong)fileInfo.Length;
			}
			else if (MyFileSystem.DirectoryExists(sessionPath))
			{
				myWorldInfo.StorageSize = MyFileSystem.GetStorageSize(sessionPath);
			}
			return myWorldInfo;
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine(ex);
			return new MyWorldInfo
			{
				IsCorrupted = true
			};
		}
	}

	private static string TryReadAttributeValue(XmlReader reader)
	{
		reader.Read();
		if (reader.NodeType == XmlNodeType.Text && reader.Value != null)
		{
			return reader.Value;
		}
		return null;
	}

	private static MyWorldInfo LoadWorldInfo(Stream stream)
	{
		MyWorldInfo worldInfo = new MyWorldInfo();
		XmlReaderSettings settings = new XmlReaderSettings
		{
			CheckCharacters = false
		};
		string text = null;
		string text2 = null;
		string text3 = null;
		string serviceName = null;
		using (XmlReader xmlReader = XmlReader.Create(stream, settings))
		{
			xmlReader.MoveToContent();
			while (xmlReader.Read())
			{
				if (xmlReader.NodeType != XmlNodeType.Element)
				{
					continue;
				}
				string name = xmlReader.Name;
				string text4 = TryReadAttributeValue(xmlReader);
				switch (name)
				{
				case "SessionName":
					worldInfo.SessionName = ((text4 != null) ? MyStatControlText.SubstituteTexts(text4) : "");
					break;
				case "Description":
					worldInfo.Description = ((text4 != null) ? text4 : "");
					break;
				case "LastSaveTime":
					if (text4 != null)
					{
						DateTime.TryParse(text4, out worldInfo.LastSaveTime);
					}
					break;
				case "WorkshopId":
					text = text4;
					break;
				case "WorkshopId1":
					text2 = text4;
					break;
				case "WorkshopServiceName":
					text3 = text4;
					break;
				case "WorkshopServiceName1":
					serviceName = text4;
					break;
				case "Briefing":
					worldInfo.Briefing = ((text4 != null) ? text4 : "");
					break;
				case "Settings":
					LoadWorldInfoSettings(xmlReader, ref worldInfo);
					break;
				case "SessionComponents":
					LoadWorldInfoComponents(xmlReader, ref worldInfo);
					break;
				case "GUICategoryId":
					worldInfo.GUICategoryId = new MyDefinitionId(typeof(MyObjectBuilder_ScenarioCategoryDefinition), text4);
					break;
				case "GUIPriorityInCategoryConsole":
					worldInfo.GUIPriorityInCategoryConsole = ((text4 != null) ? Convert.ToInt32(text4) : 1000);
					break;
				case "GUIPriorityInCategoryPC":
					worldInfo.GUIPriorityInCategoryPC = ((text4 != null) ? Convert.ToInt32(text4) : 1000);
					break;
				case "DescriptionId":
					worldInfo.DescriptionId = text4;
					break;
				case "ScenarioName":
					worldInfo.ScenarioName = text4;
					break;
				}
			}
		}
		List<WorkshopId> list = new List<WorkshopId>();
		if (text != null && ulong.TryParse(text, out var result))
		{
			list.Add(new WorkshopId(result, text3 ?? MyGameService.GetDefaultUGC().ServiceName));
		}
		if (text2 != null && ulong.TryParse(text, out result))
		{
			list.Add(new WorkshopId(result, serviceName));
		}
		worldInfo.WorkshopIds = list.ToArray();
		return worldInfo;
	}

	private static void LoadWorldInfoSettings(XmlReader reader, ref MyWorldInfo worldInfo)
	{
		do
		{
			if (reader.NodeType != XmlNodeType.Element)
			{
				continue;
			}
			string name = reader.Name;
			string text = TryReadAttributeValue(reader);
			switch (name)
			{
			case "ScenarioEditMode":
				if (text != null)
				{
					bool.TryParse(text, out worldInfo.ScenarioEditMode);
				}
				break;
			case "ExperimentalMode":
				if (text != null)
				{
					bool.TryParse(text, out worldInfo.IsExperimental);
				}
				break;
			case "HasPlanets":
				if (text != null)
				{
					bool.TryParse(text, out worldInfo.HasPlanets);
				}
				break;
			}
		}
		while (reader.Read() && (reader.NodeType != XmlNodeType.EndElement || !(reader.Name == "Settings")));
	}

	private static void LoadWorldInfoComponents(XmlReader reader, ref MyWorldInfo worldInfo)
	{
		int depth = reader.Depth;
		while (reader.Depth >= depth)
		{
			if (reader.NodeType == XmlNodeType.Element && reader.Name == "MyObjectBuilder_SessionComponent" && reader.GetAttribute("xsi:type") == "MyObjectBuilder_CampaignSessionComponent")
			{
				do
				{
					if (reader.NodeType == XmlNodeType.Element)
					{
						string name = reader.Name;
						string text = TryReadAttributeValue(reader);
						if (name == "CampaignName")
						{
							if (text != null)
							{
								worldInfo.IsCampaign = true;
							}
							return;
						}
					}
					reader.Read();
				}
				while (reader.NodeType != XmlNodeType.EndElement || !(reader.Name == "MyObjectBuilder_SessionComponent"));
			}
			if (!reader.Read())
			{
				break;
			}
			reader.MoveToContent();
			if (reader.NodeType == XmlNodeType.EndElement && reader.Name == "SessionComponents")
			{
				break;
			}
		}
	}

	public static MyObjectBuilder_Checkpoint LoadCheckpointFromCloud(string fileName, out ulong sizeInBytes, MyGameModeEnum? forceGameMode = null, MyOnlineModeEnum? forceOnlineMode = null)
	{
		sizeInBytes = 0uL;
		string text = MyCloudHelper.Combine(fileName, "Sandbox.sbc");
		byte[] array = MyGameService.LoadFromCloud(text);
		if (array == null)
		{
			return null;
		}
		MyObjectBuilderSerializerKeen.DeserializeXML<MyObjectBuilder_Checkpoint>(array, out var objectBuilder, out sizeInBytes);
		if (objectBuilder != null && string.IsNullOrEmpty(objectBuilder.SessionName))
		{
			objectBuilder.SessionName = Path.GetFileNameWithoutExtension(text);
		}
		MyObjectBuilder_WorldConfiguration myObjectBuilder_WorldConfiguration = LoadWorldConfigurationFromCloud(fileName, out var sizeInBytes2);
		if (myObjectBuilder_WorldConfiguration != null)
		{
			MyLog.Default.WriteLineAndConsole("Sandbox world configuration file found, overriding checkpoint settings.");
			if (objectBuilder != null)
			{
				objectBuilder.Settings = myObjectBuilder_WorldConfiguration.Settings;
				objectBuilder.Mods = myObjectBuilder_WorldConfiguration.Mods;
				if (!string.IsNullOrEmpty(myObjectBuilder_WorldConfiguration.SessionName))
				{
					objectBuilder.SessionName = myObjectBuilder_WorldConfiguration.SessionName;
				}
			}
			sizeInBytes += sizeInBytes2;
		}
		if (objectBuilder != null)
		{
			MySession.PerformPlatformPatchBeforeLoad(objectBuilder, forceGameMode, forceOnlineMode);
			CheckExperimental(objectBuilder);
		}
		return objectBuilder;
	}

	public static MyObjectBuilder_Checkpoint LoadCheckpoint(string sessionDirectory, out ulong sizeInBytes, MyGameModeEnum? forceGameMode = null, MyOnlineModeEnum? forceOnlineMode = null)
	{
		sizeInBytes = 0uL;
		if (sessionDirectory.EndsWith(".sbc", StringComparison.OrdinalIgnoreCase))
		{
			sessionDirectory = Path.GetDirectoryName(sessionDirectory);
		}
		string path = Path.Combine(sessionDirectory, "Sandbox.sbc");
		if (!MyFileSystem.FileExists(path))
		{
			return null;
		}
		MyObjectBuilder_Checkpoint objectBuilder = null;
		MyObjectBuilderSerializerKeen.DeserializeXML(path, out objectBuilder, out sizeInBytes);
		if (objectBuilder != null)
		{
			if (string.IsNullOrEmpty(objectBuilder.SessionName))
			{
				objectBuilder.SessionName = Path.GetFileNameWithoutExtension(path);
			}
			ulong sizeInBytes2 = 0uL;
			MyObjectBuilder_WorldConfiguration myObjectBuilder_WorldConfiguration = LoadWorldConfiguration(sessionDirectory, out sizeInBytes2);
			if (myObjectBuilder_WorldConfiguration != null)
			{
				MyLog.Default.WriteLineAndConsole("Sandbox world configuration file found, overriding checkpoint settings.");
				objectBuilder.Settings = myObjectBuilder_WorldConfiguration.Settings;
				objectBuilder.Mods = myObjectBuilder_WorldConfiguration.Mods;
				if (!string.IsNullOrEmpty(myObjectBuilder_WorldConfiguration.SessionName))
				{
					objectBuilder.SessionName = myObjectBuilder_WorldConfiguration.SessionName;
				}
				sizeInBytes += sizeInBytes2;
			}
			MySession.PerformPlatformPatchBeforeLoad(objectBuilder, forceGameMode, forceOnlineMode);
			CheckExperimental(objectBuilder);
		}
		return objectBuilder;
	}

	private static void CheckExperimental(MyObjectBuilder_Checkpoint checkpoint)
	{
		MyObjectBuilder_SessionSettings settings = checkpoint.Settings;
		if (settings != null && !settings.ExperimentalMode && (settings.IsSettingsExperimental(remote: false) || (MySandboxGame.ConfigDedicated != null && MySandboxGame.ConfigDedicated.Plugins != null && MySandboxGame.ConfigDedicated.Plugins.Count != 0) || (MySandboxGame.Config.ExperimentalMode && MySandboxGame.ConfigDedicated == null)))
		{
			settings.ExperimentalMode = true;
		}
	}

	public static MyObjectBuilder_WorldConfiguration LoadWorldConfiguration(string sessionPath)
	{
		ulong sizeInBytes = 0uL;
		MyObjectBuilder_WorldConfiguration myObjectBuilder_WorldConfiguration = LoadWorldConfiguration(sessionPath, out sizeInBytes);
		if (myObjectBuilder_WorldConfiguration != null)
		{
			return myObjectBuilder_WorldConfiguration;
		}
		MyObjectBuilder_Checkpoint myObjectBuilder_Checkpoint = LoadCheckpoint(sessionPath, out sizeInBytes);
		if (myObjectBuilder_Checkpoint != null)
		{
			return new MyObjectBuilder_WorldConfiguration
			{
				LastSaveTime = myObjectBuilder_Checkpoint.LastSaveTime,
				Mods = myObjectBuilder_Checkpoint.Mods,
				SessionName = myObjectBuilder_Checkpoint.SessionName,
				Settings = myObjectBuilder_Checkpoint.Settings,
				SubtypeName = myObjectBuilder_Checkpoint.SubtypeName
			};
		}
		return null;
	}

	public static MyObjectBuilder_WorldConfiguration LoadWorldConfiguration(string sessionPath, out ulong sizeInBytes)
	{
		if (sessionPath.EndsWith(".sbc", StringComparison.OrdinalIgnoreCase))
		{
			sessionPath = Path.GetDirectoryName(sessionPath);
		}
		else if (sessionPath.ToLower().EndsWith(".scf"))
		{
			sessionPath = Path.GetDirectoryName(sessionPath);
			foreach (string file in MyFileSystem.GetFiles(sessionPath))
			{
				if (file.Contains("Sandbox_config.sbc"))
				{
					sessionPath = Path.GetDirectoryName(file);
				}
			}
		}
		string text = Path.Combine(sessionPath, "Sandbox_config.sbc");
		if (!File.Exists(text))
		{
			sizeInBytes = 0uL;
			return null;
		}
		MyLog.Default.WriteLineAndConsole("Loading Sandbox world configuration file " + text);
		MyObjectBuilder_WorldConfiguration objectBuilder = null;
		MyObjectBuilderSerializerKeen.DeserializeXML(text, out objectBuilder, out sizeInBytes);
		MySession.PerformPlatformPatchBeforeLoad(objectBuilder, null, null);
		return objectBuilder;
	}

	private static MyObjectBuilder_WorldConfiguration LoadWorldConfigurationFromCloud(string fileName, out ulong sizeInBytes)
	{
		sizeInBytes = 0uL;
		string text = MyCloudHelper.Combine(fileName, "Sandbox_config.sbc");
		MyLog.Default.WriteLineAndConsole("Loading Sandbox world configuration file " + text);
		byte[] array = MyGameService.LoadFromCloud(text);
		if (array == null)
		{
			return null;
		}
		MyObjectBuilderSerializerKeen.DeserializeXML<MyObjectBuilder_WorldConfiguration>(array, out var objectBuilder, out sizeInBytes);
		MySession.PerformPlatformPatchBeforeLoad(objectBuilder, null, null);
		return objectBuilder;
	}

	public static MyObjectBuilder_Sector LoadSector(string sessionPath, Vector3I sectorPosition, bool allowXml, out ulong sizeInBytes, out bool needsXml)
	{
		return LoadSector(GetSectorPath(sessionPath, sectorPosition), allowXml, out sizeInBytes, out needsXml);
	}

	private static MyObjectBuilder_Sector LoadSector(string path, bool allowXml, out ulong sizeInBytes, out bool needsXml)
	{
		sizeInBytes = 0uL;
		needsXml = false;
		MyObjectBuilder_Sector objectBuilder = null;
		string path2 = path + "B5";
		if (MyFileSystem.FileExists(path2))
		{
			MyObjectBuilderSerializerKeen.DeserializePB<MyObjectBuilder_Sector>(path2, out objectBuilder, out sizeInBytes);
			if (objectBuilder == null || objectBuilder.SectorObjects == null)
			{
				if (allowXml)
				{
					MyObjectBuilderSerializerKeen.DeserializeXML(path, out objectBuilder, out sizeInBytes);
					if (objectBuilder != null)
					{
						MyObjectBuilderSerializerKeen.SerializePB(path2, compress: false, objectBuilder);
					}
				}
				else
				{
					needsXml = true;
				}
			}
		}
		else if (allowXml)
		{
			MyObjectBuilderSerializerKeen.DeserializeXML(path, out objectBuilder, out sizeInBytes);
			if (!MyFileSystem.FileExists(path2))
			{
				MyObjectBuilderSerializerKeen.SerializePB(path + "B5", compress: false, objectBuilder);
			}
		}
		else
		{
			needsXml = true;
		}
		if (objectBuilder == null)
		{
			MySandboxGame.Log.WriteLine("Incorrect save data");
			return null;
		}
		return objectBuilder;
	}

	public static MyObjectBuilder_CubeGrid LoadCubeGrid(string sessionPath, string fileName, out ulong sizeInBytes)
	{
		MyObjectBuilderSerializerKeen.DeserializeXML(Path.Combine(sessionPath, fileName), out MyObjectBuilder_CubeGrid objectBuilder, out sizeInBytes);
		if (objectBuilder == null)
		{
			MySandboxGame.Log.WriteLine("Incorrect save data");
			return null;
		}
		return objectBuilder;
	}

	public static bool SaveSector(MyObjectBuilder_Sector sector, string sessionPath, Vector3I sectorPosition, out ulong sizeInBytes, List<MyCloudFile> fileList)
	{
		string sectorPath = GetSectorPath(sessionPath, sectorPosition);
		bool result = MyObjectBuilderSerializerKeen.SerializeXML(sectorPath, MyPlatformGameSettings.GAME_SAVES_COMPRESSED_BY_DEFAULT, sector, out sizeInBytes);
		fileList.Add(new MyCloudFile(sectorPath));
		string text = sectorPath + "B5";
		MyObjectBuilderSerializerKeen.SerializePB(text, MyPlatformGameSettings.GAME_SAVES_COMPRESSED_BY_DEFAULT, sector, out sizeInBytes);
		fileList.Add(new MyCloudFile(text));
		return result;
	}

	public static CloudResult SaveCheckpointToCloud(MyObjectBuilder_Checkpoint checkpoint, string cloudPath)
	{
		List<MyCloudFile> list = new List<MyCloudFile>();
		SaveCheckpoint(checkpoint, MyFileSystem.TempPath, list);
		CloudResult result = MyGameService.SaveToCloud(cloudPath, list);
		foreach (MyCloudFile item in list)
		{
			File.Delete(item.FileName);
		}
		return result;
	}

	public static bool SaveCheckpoint(MyObjectBuilder_Checkpoint checkpoint, string sessionPath, List<MyCloudFile> fileList = null)
	{
		ulong sizeInBytes;
		return SaveCheckpoint(checkpoint, sessionPath, out sizeInBytes, fileList);
	}

	public static bool SaveCheckpoint(MyObjectBuilder_Checkpoint checkpoint, string sessionPath, out ulong sizeInBytes, List<MyCloudFile> fileList)
	{
		string text = Path.Combine(sessionPath, "Sandbox.sbc");
		bool flag = MyObjectBuilderSerializerKeen.SerializeXML(text, MyPlatformGameSettings.GAME_SAVES_COMPRESSED_BY_DEFAULT, checkpoint, out sizeInBytes);
		fileList?.Add(new MyCloudFile(text));
		MyObjectBuilder_WorldConfiguration myObjectBuilder_WorldConfiguration = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_WorldConfiguration>();
		myObjectBuilder_WorldConfiguration.Settings = checkpoint.Settings;
		myObjectBuilder_WorldConfiguration.Mods = checkpoint.Mods;
		myObjectBuilder_WorldConfiguration.SessionName = checkpoint.SessionName;
		myObjectBuilder_WorldConfiguration.LastSaveTime = checkpoint.LastSaveTime;
		ulong sizeInBytes2 = 0uL;
		bool result = flag & SaveWorldConfiguration(myObjectBuilder_WorldConfiguration, sessionPath, out sizeInBytes2, fileList);
		sizeInBytes += sizeInBytes2;
		return result;
	}

	public static bool SaveWorldConfiguration(MyObjectBuilder_WorldConfiguration configuration, string sessionPath, List<MyCloudFile> fileList)
	{
		ulong sizeInBytes;
		return SaveWorldConfiguration(configuration, sessionPath, out sizeInBytes, fileList);
	}

	private static bool SaveWorldConfiguration(MyObjectBuilder_WorldConfiguration configuration, string sessionPath, out ulong sizeInBytes, List<MyCloudFile> fileList)
	{
		string text = Path.Combine(sessionPath, "Sandbox_config.sbc");
		MyLog.Default.WriteLineAndConsole("Saving Sandbox world configuration file " + text);
		fileList?.Add(new MyCloudFile(text));
		return MyObjectBuilderSerializerKeen.SerializeXML(text, compress: false, configuration, out sizeInBytes);
	}

	public static bool SaveRespawnShip(MyObjectBuilder_CubeGrid cubegrid, string sessionPath, string fileName, out ulong sizeInBytes)
	{
		return MyObjectBuilderSerializerKeen.SerializeXML(Path.Combine(sessionPath, fileName), MyPlatformGameSettings.GAME_SAVES_COMPRESSED_BY_DEFAULT, cubegrid, out sizeInBytes);
	}

	public static List<MyWorldInfo> GetAllWorldInfos()
	{
		List<MyWorldInfo> list = new List<MyWorldInfo>();
		List<Tuple<string, MyWorldInfo>> list2 = new List<Tuple<string, MyWorldInfo>>();
		GetWorldInfoFromDirectory(Path.Combine(MyFileSystem.ContentPath, CustomWorlds), list2, configOnly: true);
		foreach (Tuple<string, MyWorldInfo> item in list2)
		{
			if (item.Item2 != null)
			{
				list.Add(item.Item2);
			}
		}
		IEnumerable<MyObjectBuilder_Campaign> campaigns = MyCampaignManager.Static.Campaigns;
		List<string> foldersToSearchForCampaigns = new List<string>();
		foreach (MyObjectBuilder_Campaign item2 in campaigns)
		{
			list.AddList(GetWorldInfoFromCampaign(item2, ref foldersToSearchForCampaigns));
		}
		return list;
	}

	public static List<MyWorldInfo> GetWorldInfoFromCampaign(MyObjectBuilder_Campaign campaign, ref List<string> foldersToSearchForCampaigns)
	{
		List<MyWorldInfo> list = new List<MyWorldInfo>();
		MyObjectBuilder_CampaignSM myObjectBuilder_CampaignSM = (MyPlatformGameSettings.CONSOLE_COMPATIBLE ? campaign.GetCrossPlatformStateMachine() : campaign.GetStateMachine());
		if (myObjectBuilder_CampaignSM != null)
		{
			MyObjectBuilder_CampaignSMNode myObjectBuilder_CampaignSMNode = MyCampaignManager.Static.FindStartingState(myObjectBuilder_CampaignSM);
			if (myObjectBuilder_CampaignSMNode != null)
			{
				string fullName = Directory.GetParent(Path.Combine(MyFileSystem.ContentPath, Path.GetDirectoryName(myObjectBuilder_CampaignSMNode.SaveFilePath))).FullName;
				if ((campaign.IsLocalMod || !campaign.IsVanilla) && !string.IsNullOrEmpty(campaign.ModFolderPath) && !Directory.Exists(fullName))
				{
					fullName = Directory.GetParent(Path.Combine(campaign.ModFolderPath, Path.GetDirectoryName(myObjectBuilder_CampaignSMNode.SaveFilePath))).FullName;
				}
				if (!foldersToSearchForCampaigns.Contains(fullName))
				{
					foldersToSearchForCampaigns.Add(fullName);
					List<Tuple<string, MyWorldInfo>> list2 = new List<Tuple<string, MyWorldInfo>>();
					GetWorldInfoFromDirectory(fullName, list2, configOnly: true);
					if (list2.Count > 0)
					{
						foreach (Tuple<string, MyWorldInfo> item in list2)
						{
							if (item.Item2 != null)
							{
								item.Item2.ScfPath = campaign.CampaignPath;
								list.Add(item.Item2);
							}
						}
					}
				}
			}
		}
		return list;
	}

	public static List<Tuple<string, MyWorldInfo>> GetAvailableWorldInfos(List<string> customPaths = null, bool configOnly = false)
	{
		MySandboxGame.Log.WriteLine("Loading available saves - START");
		List<Tuple<string, MyWorldInfo>> result = new List<Tuple<string, MyWorldInfo>>();
		using (MySandboxGame.Log.IndentUsing(LoggingOptions.ALL))
		{
			if (customPaths == null)
			{
				GetWorldInfoFromDirectory(MyFileSystem.SavesPath, result, configOnly);
			}
			else
			{
				foreach (string customPath in customPaths)
				{
					GetWorldInfoFromDirectory(customPath, result, configOnly);
				}
			}
		}
		MySandboxGame.Log.WriteLine("Loading available saves - END");
		return result;
	}

	public static List<Tuple<string, MyWorldInfo>> GetAvailableWorldInfosFromCloud(List<string> customPaths = null)
	{
		MySandboxGame.Log.WriteLine("Loading available saves - START");
		List<Tuple<string, MyWorldInfo>> list = new List<Tuple<string, MyWorldInfo>>();
		using (MySandboxGame.Log.IndentUsing(LoggingOptions.ALL))
		{
			if (customPaths == null)
			{
				GetWorldInfoFromCloud(string.Empty, list);
			}
			else
			{
				foreach (string customPath in customPaths)
				{
					GetWorldInfoFromCloud(customPath, list);
				}
			}
		}
		list = list.Distinct(SameCloudWorldComparer.Static).ToList();
		MySandboxGame.Log.WriteLine("Loading available saves - END");
		return list;
	}

	private static List<Tuple<string, MyWorldInfo>> GetAvailableInfosFromDirectory(string worldCategory, string worldDirectoryPath)
	{
		string text = "Loading available " + worldCategory;
		MySandboxGame.Log.WriteLine(text + " - START");
		List<Tuple<string, MyWorldInfo>> result = new List<Tuple<string, MyWorldInfo>>();
		using (MySandboxGame.Log.IndentUsing(LoggingOptions.ALL))
		{
			GetWorldInfoFromDirectory(Path.Combine(MyFileSystem.ContentPath, worldDirectoryPath), result);
		}
		MySandboxGame.Log.WriteLine(text + " - END");
		return result;
	}

	public static void GetWorldInfoFromDirectory(string path, List<Tuple<string, MyWorldInfo>> result, bool configOnly = false)
	{
		bool flag = Directory.Exists(path);
		MySandboxGame.Log.WriteLine($"GetWorldInfoFromDirectory (Exists: {flag}) '{path}'");
		if (!flag)
		{
			return;
		}
		string[] directories = Directory.GetDirectories(path, "*", SearchOption.TopDirectoryOnly);
		foreach (string text in directories)
		{
			MyWorldInfo myWorldInfo = LoadWorldInfoFromFile(text, configOnly);
			string text2 = text;
			if (myWorldInfo != null)
			{
				if (string.IsNullOrEmpty(myWorldInfo.SessionName))
				{
					myWorldInfo.SessionName = Path.GetFileName(text);
				}
				if (!string.IsNullOrEmpty(myWorldInfo.SessionPath))
				{
					text2 = myWorldInfo.SessionPath;
				}
			}
			if (myWorldInfo != null)
			{
				myWorldInfo.SessionDirectoryPath = text2;
				result.Add(Tuple.Create(text2, myWorldInfo));
			}
		}
	}

	public static void GetWorldInfoFromCloud(string path, List<Tuple<string, MyWorldInfo>> result)
	{
		MySandboxGame.Log.WriteLine($"GetWorldInfoFromCloud '{path}'");
		List<MyCloudFileInfo> cloudFiles = MyGameService.GetCloudFiles(GetSessionSavesPath(path, contentFolder: false, createIfNotExists: false, isCloud: true));
		if (cloudFiles == null)
		{
			return;
		}
		foreach (MyCloudFileInfo item in cloudFiles)
		{
			if (item.Name.EndsWith("Sandbox.sbc", StringComparison.OrdinalIgnoreCase))
			{
				string text = MyStringUtils.Replace(item.Name, "Sandbox.sbc", "", StringComparison.OrdinalIgnoreCase);
				MyWorldInfo myWorldInfo = LoadWorldInfoFromCloud(text);
				if (myWorldInfo != null && string.IsNullOrEmpty(myWorldInfo.SessionName))
				{
					myWorldInfo.SessionName = Path.GetFileName(text);
				}
				result.Add(Tuple.Create(text, myWorldInfo));
			}
		}
	}

	public static string GetLastSessionPath()
	{
		return CheckLastSession(GetLastSession());
	}

	private static string CheckLastSession(MyObjectBuilder_LastSession lastSession)
	{
		if (lastSession == null)
		{
			return null;
		}
		if (CheckLastSessionPath(lastSession, lastSession.RelativePath, out var path))
		{
			return path;
		}
		if (CheckLastSessionPath(lastSession, lastSession.Path, out path))
		{
			return path;
		}
		return null;
	}

	private static bool CheckLastSessionPath(MyObjectBuilder_LastSession session, string sessionPath, out string path)
	{
		if (!string.IsNullOrEmpty(sessionPath))
		{
			string fullPath = session.GetFullPath(sessionPath);
			if (MySandboxGame.Config.UseCloudToSaveGame || Directory.Exists(fullPath))
			{
				path = fullPath;
				return true;
			}
		}
		path = null;
		return false;
	}

	public static void UpdateLastSessionFromCloud()
	{
		if (MySandboxGame.Config.UseCloudToSaveLastSession)
		{
			byte[] array = MyGameService.LoadFromCloud(LastSessionCloudPath);
			if (array != null)
			{
				File.WriteAllBytes(LastSessionPath, array);
			}
			else
			{
				File.Delete(LastSessionPath);
			}
		}
	}

	public static MyObjectBuilder_LastSession GetLastSession()
	{
		if (LastSessionOverride != null && CheckLastSession(LastSessionOverride) != null)
		{
			return LastSessionOverride;
		}
		if (!File.Exists(LastSessionPath))
		{
			return null;
		}
		MyObjectBuilder_LastSession objectBuilder = null;
		MyObjectBuilderSerializerKeen.DeserializeXML(LastSessionPath, out objectBuilder);
		return objectBuilder;
	}

	public static bool SaveLastSessionInfo(string sessionPath, bool isOnline, bool isLobby, string gameName, string serverIP, int serverPort)
	{
		MyObjectBuilder_LastSession myObjectBuilder_LastSession = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_LastSession>();
		myObjectBuilder_LastSession.IsOnline = isOnline;
		myObjectBuilder_LastSession.IsLobby = isLobby;
		if (isOnline)
		{
			if (isLobby)
			{
				myObjectBuilder_LastSession.GameName = gameName;
				myObjectBuilder_LastSession.ServerIP = serverIP;
			}
			else
			{
				myObjectBuilder_LastSession.GameName = gameName;
				myObjectBuilder_LastSession.ServerIP = serverIP;
				myObjectBuilder_LastSession.ServerPort = serverPort;
			}
		}
		else
		{
			SaveLastSessionInfoLocalGame(myObjectBuilder_LastSession, sessionPath, gameName);
		}
		bool flag = MyObjectBuilderSerializerKeen.SerializeXML(LastSessionPath, compress: false, myObjectBuilder_LastSession, out var _);
		if (flag && MySandboxGame.Config.UseCloudToSaveLastSession)
		{
			MyGameService.SaveToCloud(LastSessionCloudPath, File.ReadAllBytes(LastSessionPath));
		}
		return flag;
	}

	public static bool SaveLastSessionInfo(string sessionPath, bool isOnline, bool isLobby, string gameName, string serverConnectionString)
	{
		MyObjectBuilder_LastSession myObjectBuilder_LastSession = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_LastSession>();
		myObjectBuilder_LastSession.IsOnline = isOnline;
		myObjectBuilder_LastSession.IsLobby = isLobby;
		if (isOnline)
		{
			myObjectBuilder_LastSession.GameName = gameName;
			myObjectBuilder_LastSession.ConnectionString = serverConnectionString;
		}
		else
		{
			SaveLastSessionInfoLocalGame(myObjectBuilder_LastSession, sessionPath, gameName);
		}
		bool flag = MyObjectBuilderSerializerKeen.SerializeXML(LastSessionPath, compress: false, myObjectBuilder_LastSession, out var _);
		if (flag && MySandboxGame.Config.UseCloudToSaveLastSession)
		{
			MyGameService.SaveToCloud(LastSessionCloudPath, File.ReadAllBytes(LastSessionPath));
		}
		return flag;
	}

	private static void SaveLastSessionInfoLocalGame(MyObjectBuilder_LastSession lastSession, string sessionPath, string gameName)
	{
		if (sessionPath != null)
		{
			lastSession.Path = sessionPath;
			lastSession.GameName = gameName;
			lastSession.IsContentWorlds = sessionPath.StartsWith(MyFileSystem.ContentPath, StringComparison.InvariantCultureIgnoreCase);
			lastSession.RelativePath = sessionPath.Substring(Math.Min(lastSession.RootPath.Length, sessionPath.Length)).Trim(new char[1] { Path.DirectorySeparatorChar });
		}
	}

	public static void ClearLastSessionInfo()
	{
		string lastSessionPath = LastSessionPath;
		if (File.Exists(lastSessionPath))
		{
			File.Delete(lastSessionPath);
		}
		if (MySandboxGame.Config.UseCloudToSaveLastSession)
		{
			MyGameService.DeleteFromCloud(LastSessionCloudPath);
		}
	}

	private static string GetInventoryFile(MyCharacter character)
	{
		long index = 0L;
		if (character.EntityId != MySession.Static.LocalCharacter?.EntityId)
		{
			index = character.EntityId;
		}
		return GetInventoryFile(index);
	}

	public static string GetInventoryFile(long index)
	{
		string text = Path.GetFileNameWithoutExtension("ActiveInventory.sbl");
		string path = MyFileSystem.SavesPath;
		if (index > 0)
		{
			text = text + "-" + index;
			path = MySession.Static.CurrentPath;
		}
		text += Path.GetExtension("ActiveInventory.sbl");
		return Path.Combine(path, text);
	}

	public static MyObjectBuilder_SkinInventory GetInventoryBuilder(string filename)
	{
		if (!MyFileSystem.FileExists(filename))
		{
			return null;
		}
		if (!MyObjectBuilderSerializerKeen.DeserializeXML(filename, out MyObjectBuilder_SkinInventory objectBuilder))
		{
			return null;
		}
		return objectBuilder;
	}

	public static void PreloadLocalInventoryConfig()
	{
		if (!MyGameService.IsActive)
		{
			return;
		}
		List<MyGameInventoryItem> list = new List<MyGameInventoryItem>();
		try
		{
			MyObjectBuilder_SkinInventory inventoryBuilder = GetInventoryBuilder(GetInventoryFile(0L));
			if (inventoryBuilder == null)
			{
				return;
			}
			if (inventoryBuilder.Character != null)
			{
				foreach (ulong itemId in inventoryBuilder.Character)
				{
					MyGameInventoryItem myGameInventoryItem = MyGameService.InventoryItems.FirstOrDefault((MyGameInventoryItem i) => i.ID == itemId);
					if (myGameInventoryItem != null)
					{
						list.Add(myGameInventoryItem);
					}
				}
			}
			if (inventoryBuilder.Tools != null)
			{
				foreach (ulong itemId2 in inventoryBuilder.Tools)
				{
					MyGameInventoryItem myGameInventoryItem2 = MyGameService.InventoryItems.FirstOrDefault((MyGameInventoryItem i) => i.ID == itemId2);
					if (myGameInventoryItem2 != null)
					{
						list.Add(myGameInventoryItem2);
					}
				}
			}
		}
		catch (Exception ex)
		{
			MyLog.Default.WriteLine(ex);
			return;
		}
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		List<string> list4 = new List<string>();
		List<string> list5 = new List<string>();
		foreach (MyGameInventoryItem item in list)
		{
			MyDefinitionManager.MyAssetModifiers assetModifierDefinitionForRender = MyDefinitionManager.Static.GetAssetModifierDefinitionForRender(item.ItemDefinition.AssetModifierId);
			if (assetModifierDefinitionForRender.SkinTextureChanges == null)
			{
				continue;
			}
			foreach (KeyValuePair<MyStringId, MyTextureChange> skinTextureChange in assetModifierDefinitionForRender.SkinTextureChanges)
			{
				if (!string.IsNullOrEmpty(skinTextureChange.Value.ColorMetalFileName))
				{
					list2.Add(skinTextureChange.Value.ColorMetalFileName);
				}
				if (!string.IsNullOrEmpty(skinTextureChange.Value.NormalGlossFileName))
				{
					list3.Add(skinTextureChange.Value.NormalGlossFileName);
				}
				if (!string.IsNullOrEmpty(skinTextureChange.Value.ExtensionsFileName))
				{
					list4.Add(skinTextureChange.Value.ExtensionsFileName);
				}
				if (!string.IsNullOrEmpty(skinTextureChange.Value.AlphamaskFileName))
				{
					list5.Add(skinTextureChange.Value.AlphamaskFileName);
				}
			}
		}
		if (list2.Count > 0)
		{
			MyRenderProxy.PreloadTextures(list2, TextureType.ColorMetal);
		}
		if (list3.Count > 0)
		{
			MyRenderProxy.PreloadTextures(list3, TextureType.NormalGloss);
		}
		if (list4.Count > 0)
		{
			MyRenderProxy.PreloadTextures(list4, TextureType.Extensions);
		}
		if (list5.Count > 0)
		{
			MyRenderProxy.PreloadTextures(list5, TextureType.AlphaMask);
		}
	}

	public static void LoadInventoryConfig(MyCharacter character, bool setModel = true, bool setColor = true)
	{
		if (character == null)
		{
			throw new ArgumentNullException("character");
		}
		if (!MyGameService.IsActive)
		{
			return;
		}
		MyObjectBuilder_SkinInventory inventoryBuilder = GetInventoryBuilder(GetInventoryFile(character));
		if (inventoryBuilder == null)
		{
			ResetAllInventorySlots(character);
			return;
		}
		if (inventoryBuilder.Character != null && MyGameService.InventoryItems != null)
		{
			List<MyGameInventoryItem> list = new List<MyGameInventoryItem>();
			List<MyGameInventoryItemSlot> list2 = Enum.GetValues(typeof(MyGameInventoryItemSlot)).Cast<MyGameInventoryItemSlot>().ToList();
			list2.Remove(MyGameInventoryItemSlot.None);
			Dictionary<MyGameInventoryItemSlot, MyGameInventoryItem> dictionary = new Dictionary<MyGameInventoryItemSlot, MyGameInventoryItem>();
			bool flag = false;
			foreach (ulong itemId in inventoryBuilder.Character)
			{
				MyGameInventoryItem myGameInventoryItem = MyGameService.InventoryItems.FirstOrDefault((MyGameInventoryItem i) => i.ID == itemId);
				if (myGameInventoryItem != null)
				{
					if (!dictionary.ContainsKey(myGameInventoryItem.ItemDefinition.ItemSlot))
					{
						dictionary.Add(myGameInventoryItem.ItemDefinition.ItemSlot, myGameInventoryItem);
					}
					else
					{
						flag = true;
					}
				}
			}
			if (flag)
			{
				MyLog.Default.Error("Error loading inventory config - multiple items per slot detected.");
				ResetAllInventorySlots(character);
				return;
			}
			foreach (MyGameInventoryItem value in dictionary.Values)
			{
				value.UsingCharacters.Add(character.EntityId);
				list.Add(value);
				list2.Remove(value.ItemDefinition.ItemSlot);
			}
			foreach (ulong itemId2 in inventoryBuilder.Tools)
			{
				MyGameInventoryItem myGameInventoryItem2 = MyGameService.InventoryItems.FirstOrDefault((MyGameInventoryItem i) => i.ID == itemId2);
				if (myGameInventoryItem2 != null)
				{
					myGameInventoryItem2.UsingCharacters.Add(character.EntityId);
					list.Add(myGameInventoryItem2);
					list2.Remove(myGameInventoryItem2.ItemDefinition.ItemSlot);
				}
			}
			if (character.Components.TryGet<MyAssetModifierComponent>(out var comp))
			{
				MyGameService.GetItemsCheckData(list, (byte[] checkDataResult) =>
				{
					comp.TryAddAssetModifier(checkDataResult);
				});
				foreach (MyGameInventoryItemSlot item in list2)
				{
					comp.ResetSlot(item);
				}
			}
		}
		else
		{
			ResetAllInventorySlots(character);
		}
		if (setModel && !string.IsNullOrEmpty(inventoryBuilder.Model))
		{
			character.ModelName = inventoryBuilder.Model;
		}
		if (setColor)
		{
			character.ColorMask = inventoryBuilder.Color;
		}
	}

	public static void ResetAllInventorySlots(MyCharacter character)
	{
		if (!character.Components.TryGet<MyAssetModifierComponent>(out var component))
		{
			return;
		}
		foreach (MyGameInventoryItemSlot value in Enum.GetValues(typeof(MyGameInventoryItemSlot)))
		{
			if (value != MyGameInventoryItemSlot.None)
			{
				component.ResetSlot(value);
			}
		}
	}

	public static void LoadInventoryConfig(MyCharacter character, MyEntity toolEntity, MyAssetModifierComponent skinComponent)
	{
		if (toolEntity == null)
		{
			throw new ArgumentNullException("toolEntity");
		}
		if (skinComponent == null)
		{
			throw new ArgumentNullException("skinComponent");
		}
		if (!MyGameService.IsActive)
		{
			return;
		}
		string inventoryFile = GetInventoryFile(character);
		if (!MyFileSystem.FileExists(inventoryFile) || !MyObjectBuilderSerializerKeen.DeserializeXML(inventoryFile, out MyObjectBuilder_SkinInventory objectBuilder) || objectBuilder.Tools == null || MyGameService.InventoryItems == null)
		{
			return;
		}
		IMyHandheldGunObject<MyDeviceBase> myHandheldGunObject = toolEntity as IMyHandheldGunObject<MyDeviceBase>;
		MyPhysicalItemDefinition physicalItemDefinition = myHandheldGunObject.PhysicalItemDefinition;
		MyGameInventoryItemSlot myGameInventoryItemSlot = MyGameInventoryItemSlot.None;
		if (myHandheldGunObject is MyHandDrill)
		{
			myGameInventoryItemSlot = MyGameInventoryItemSlot.Drill;
		}
		else if (myHandheldGunObject is MyAutomaticRifleGun)
		{
			myGameInventoryItemSlot = MyGameInventoryItemSlot.Rifle;
		}
		else if (myHandheldGunObject is MyWelder)
		{
			myGameInventoryItemSlot = MyGameInventoryItemSlot.Welder;
		}
		else if (myHandheldGunObject is MyAngleGrinder)
		{
			myGameInventoryItemSlot = MyGameInventoryItemSlot.Grinder;
		}
		if (myGameInventoryItemSlot == MyGameInventoryItemSlot.None)
		{
			return;
		}
		List<MyGameInventoryItem> list = new List<MyGameInventoryItem>();
		foreach (ulong itemId in objectBuilder.Tools)
		{
			MyGameInventoryItem myGameInventoryItem = MyGameService.InventoryItems.FirstOrDefault((MyGameInventoryItem i) => i.ID == itemId);
			if (myGameInventoryItem != null && physicalItemDefinition != null && (physicalItemDefinition == null || myGameInventoryItem.ItemDefinition.ItemSlot == myGameInventoryItemSlot))
			{
				myGameInventoryItem.UsingCharacters.Add(character.EntityId);
				list.Add(myGameInventoryItem);
			}
		}
		MyGameService.GetItemsCheckData(list, (byte[] checkDataResult) =>
		{
			skinComponent.TryAddAssetModifier(checkDataResult);
		});
	}

	public static bool GetCharacterInfoFromInventoryConfig(ref string model, ref Color color)
	{
		if (!MyGameService.IsActive)
		{
			return false;
		}
		string path = Path.Combine(MyFileSystem.SavesPath, "ActiveInventory.sbl");
		if (!MyFileSystem.FileExists(path))
		{
			return false;
		}
		if (!MyObjectBuilderSerializerKeen.DeserializeXML(path, out MyObjectBuilder_SkinInventory objectBuilder))
		{
			return false;
		}
		model = objectBuilder.Model;
		color = new Color(objectBuilder.Color.X, objectBuilder.Color.Y, objectBuilder.Color.Z);
		return true;
	}

	public static void SaveInventoryConfig(MyCharacter character)
	{
		if (character == null || !MyGameService.IsActive)
		{
			return;
		}
		MyObjectBuilder_SkinInventory myObjectBuilder_SkinInventory = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_SkinInventory>();
		myObjectBuilder_SkinInventory.Character = new List<ulong>();
		myObjectBuilder_SkinInventory.Color = character.ColorMask;
		myObjectBuilder_SkinInventory.Model = character.ModelName;
		myObjectBuilder_SkinInventory.Tools = new List<ulong>();
		bool flag = false;
		if (MyGameService.InventoryItems != null)
		{
			HashSet<MyGameInventoryItemSlot> hashSet = new HashSet<MyGameInventoryItemSlot>();
			foreach (MyGameInventoryItem inventoryItem in MyGameService.InventoryItems)
			{
				if (inventoryItem.UsingCharacters.Contains(character.EntityId))
				{
					switch (inventoryItem.ItemDefinition.ItemSlot)
					{
					case MyGameInventoryItemSlot.None:
					case MyGameInventoryItemSlot.Face:
					case MyGameInventoryItemSlot.Helmet:
					case MyGameInventoryItemSlot.Gloves:
					case MyGameInventoryItemSlot.Boots:
					case MyGameInventoryItemSlot.Suit:
						flag |= !hashSet.Add(inventoryItem.ItemDefinition.ItemSlot);
						myObjectBuilder_SkinInventory.Character.Add(inventoryItem.ID);
						break;
					case MyGameInventoryItemSlot.Rifle:
					case MyGameInventoryItemSlot.Welder:
					case MyGameInventoryItemSlot.Grinder:
					case MyGameInventoryItemSlot.Drill:
						flag |= !hashSet.Add(inventoryItem.ItemDefinition.ItemSlot);
						myObjectBuilder_SkinInventory.Tools.Add(inventoryItem.ID);
						break;
					}
				}
			}
		}
		if (flag)
		{
			MyLog.Default.Error("Error saving inventory config - multiple items per slot detected.");
		}
		else
		{
			MyObjectBuilderSerializerKeen.SerializeXML(GetInventoryFile(character), compress: false, myObjectBuilder_SkinInventory, out var _);
		}
	}
}
