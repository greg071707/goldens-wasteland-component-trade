using System;
using System.IO;

namespace VRage.Game.ModAPI;

/// <summary>
/// ModAPI interface giving access to utility functions 
/// </summary>
public interface IMyUtilities
{
	/// <summary>
	/// Gets config of dedicated server
	/// </summary>
	IMyConfigDedicated ConfigDedicated { get; }

	/// <summary>
	/// Gets ModAPI interface that, giving you information about most important game paths 
	/// </summary>
	IMyGamePaths GamePaths { get; }

	/// <summary>
	/// Gets if this game instance is dedicated server
	/// </summary>
	bool IsDedicated { get; }

	/// <summary>
	/// Old handler. Use <see cref="E:VRage.Game.ModAPI.IMyUtilities.MessageEnteredSender" /> instead
	/// </summary>
	event MessageEnteredDel MessageEntered;

	/// <summary>
	/// Called when player sending message. If you change <b>SendMessageToOthers</b> to false, message won't be sent to other players and server
	/// It may be used to handle local commands like /wave
	/// </summary>
	event MessageEnteredSenderDel MessageEnteredSender;

	/// <summary>
	/// Called when message arrived from server (other player). Arguments - Player SteamId and message text. 
	/// </summary>
	event Action<ulong, string> MessageRecieved;

	/// <summary>
	/// Gets name of type
	/// </summary>
	/// <param name="type">Type</param>
	/// <returns>Name</returns>
	/// <seealso cref="T:VRage.Game.ModAPI.IMyReflection" />
	string GetTypeName(Type type);

	/// <summary>
	/// Shows notification
	/// </summary>
	/// <param name="message">Message text</param>
	/// <param name="disappearTimeMs">How long notification would stay (in milliseconds)</param>
	/// <param name="font">Font (color).</param>
	/// <seealso cref="T:VRage.Game.MyFontEnum" />
	void ShowNotification(string message, int disappearTimeMs = 2000, string font = "White");

	/// <summary>
	/// Create a notification object.
	/// The object needs to have Show() called on it to be shown.
	/// On top of that you can dynamically change the text, font and adjust the time to live.
	/// </summary>
	/// <param name="message">Message text</param>
	/// <param name="disappearTimeMs">How long notification would stay (in milliseconds)</param>
	/// <param name="font">Font (color).</param>
	/// <returns>The notification object.</returns>
	/// <seealso cref="T:VRage.Game.MyFontEnum" />
	IMyHudNotification CreateNotification(string message, int disappearTimeMs = 2000, string font = "White");

	/// <summary>
	/// Shows message for local player without sending it to other players
	/// </summary>
	/// <param name="sender">Who is sender. Example: Good.bot</param>
	/// <param name="messageText">Text of message</param>
	void ShowMessage(string sender, string messageText);

	/// <summary>
	/// Send message to other players
	/// </summary>
	/// <param name="messageText">Text of message</param>
	void SendMessage(string messageText);

	/// <summary>
	/// Checks if file exists in other mod folder
	/// </summary>
	/// <param name="file">Relative path to file</param>
	/// <param name="modItem">Mod to test</param>
	/// <returns>True if file exists</returns>
	bool FileExistsInModLocation(string file, MyObjectBuilder_Checkpoint.ModItem modItem);

	/// <summary>
	/// Checks if file exists in game content folder. (Folder where SE is installed)
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>True if file exists</returns>
	bool FileExistsInGameContent(string file);

	/// <summary>
	/// Checks if file exists in %APPDATA%/Roaming/SpaceEngineers/Storage folder. (Folder where SE is installed)
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>True if file exists</returns>
	bool FileExistsInGlobalStorage(string file);

	/// <summary>
	/// Checks if file exists in %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// Where {Assembly Scope} - callingType.Assembly.ManifestModule.ScopeName
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>True if file exists</returns>
	bool FileExistsInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Checks if file exists in world save %APPDATA%/Roaming/SpaceEngineers/Save/{SteamId}/{WorldName}/Storage/{Assembly Scope}
	/// Where {Assembly Scope} - callingType.Assembly.ManifestModule.ScopeName
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>True if file exists</returns>
	bool FileExistsInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Deletes file in global storage %APPDATA%/Roaming/SpaceEngineers/Storage
	/// </summary>
	/// <param name="file">Relative path</param>
	void DeleteFileInGlobalStorage(string file);

	/// <summary>
	/// Deletes file in local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// Where {Assembly Scope} - callingType.Assembly.ManifestModule.ScopeName
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	void DeleteFileInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Deletes file in world storage %APPDATA%/Roaming/SpaceEngineers/Save/{SteamId}/{WorldName}/Storage/{Assembly Scope}
	/// Where {Assembly Scope} - callingType.Assembly.ManifestModule.ScopeName
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	void DeleteFileInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Reads text file from the specified mod's directory.
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="modItem">The mod to read from. This can be acquired from <see cref="T:VRage.Game.ModAPI.IMySession" /> or <see cref="P:VRage.Game.MyModContext.ModItem" />.</param>
	///             <returns>Text reader</returns>
	TextReader ReadFileInModLocation(string file, MyObjectBuilder_Checkpoint.ModItem modItem);

	/// <summary>
	/// Reads text file from game content folder. (Folder where SE is installed)
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text reader</returns>
	TextReader ReadFileInGameContent(string file);

	/// <summary>
	/// Reads text file from global storage %APPDATA%/Roaming/SpaceEngineers/Storage
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text reader</returns>
	TextReader ReadFileInGlobalStorage(string file);

	/// <summary>
	/// Reads text file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text reader</returns>
	TextReader ReadFileInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Read text file from world storage %APPDATA%/Roaming/SpaceEngineers/Save/{SteamId}/{WorldName}/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text reader</returns>
	TextReader ReadFileInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Write text to file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text writer</returns>
	TextWriter WriteFileInGlobalStorage(string file);

	/// <summary>
	/// Write text to file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text writer</returns>
	TextWriter WriteFileInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Write text to file from current world's storage directory. %APPDATA%/Roaming/SpaceEngineers/Save/{SteamId}/{WorldName}/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text writer</returns>
	TextWriter WriteFileInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Serializing object to xml. See https://docs.microsoft.com/en-us/dotnet/standard/serialization/controlling-xml-serialization-using-attributes
	/// </summary>
	/// <param name="objToSerialize">Object to save</param>
	/// <typeparam name="T">Type of object to save</typeparam>
	/// <returns>Xml</returns>
	/// <remarks>Serialization is slow. You should prefer <see cref="M:VRage.Game.ModAPI.IMyUtilities.SerializeToBinary``1(``0)" /></remarks>
	string SerializeToXML<T>(T objToSerialize);

	/// <summary>
	/// Deserializing object to xml. See https://docs.microsoft.com/en-us/dotnet/standard/serialization/controlling-xml-serialization-using-attributes
	/// </summary>
	/// <param name="buffer">Xml</param>
	/// <typeparam name="T">Type of object you have been serializing to</typeparam>
	/// <returns>Object of desired T</returns>
	/// <remarks>Deserialization is slow. You should prefer <see cref="M:VRage.Game.ModAPI.IMyUtilities.SerializeFromBinary``1(System.Byte[])" />
	/// Use VRage.Serialization.SerializableDictionary instead of <see cref="T:System.Collections.Generic.Dictionary`2" /></remarks>
	T SerializeFromXML<T>(string buffer);

	/// <summary>
	/// Uses ProtoBuf to serialize an object into a byte array.
	/// You need mark class with <b>[ProtoContract]</b> and each member that you wish to serialize with <b>[ProtoMember(uniqId)]</b>
	/// </summary>
	/// <param name="obj">Object to serialize</param>
	/// <returns>Object serialized as bytes</returns>
	byte[] SerializeToBinary<T>(T obj);

	/// <summary>
	/// Uses ProtoBuf to deserialize an object from a byte array.
	/// </summary>
	/// <param name="data">Object serialized as bytes</param>
	/// <returns>Deserialized object</returns>
	T SerializeFromBinary<T>(byte[] data);

	/// <summary>
	/// Invokes action on simulation thread
	/// </summary>
	/// <param name="action">Method to call</param>
	/// <param name="invokerName">Description of caller</param>
	/// <param name="StartAt">Target frame when this action should be called (<see cref="P:VRage.Game.ModAPI.IMySession.GameplayFrameCounter" />)</param>
	/// <param name="RepeatTimes">How many times this action should be invoked</param>
	void InvokeOnGameThread(Action action, string invokerName = "ModAPI", int StartAt = -1, int RepeatTimes = 0);

	/// <summary>
	/// Shows mission screen
	/// </summary>
	/// <param name="screenTitle">Screen title</param>
	/// <param name="currentObjectivePrefix">Subtitle prefix</param>
	/// <param name="currentObjective">Subtitle</param>
	/// <param name="screenDescription">Description</param>
	/// <param name="callback">Called when player press ok button or close window</param>
	/// <param name="okButtonCaption">Ok button text</param>
	void ShowMissionScreen(string screenTitle = null, string currentObjectivePrefix = null, string currentObjective = null, string screenDescription = null, Action<ResultEnum> callback = null, string okButtonCaption = null);

	/// <summary>
	/// Gets objectives interface
	/// </summary>
	/// <returns>Interface to work with objectives</returns>
	IMyHudObjectiveLine GetObjectiveLine();

	/// <summary>
	/// Reads text file from the specified mod's directory.
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="modItem">The mod to read from. This can be acquired from <see cref="T:VRage.Game.ModAPI.IMySession" /> or <see cref="P:VRage.Game.MyModContext.ModItem" />.</param>
	///             <returns>Text reader</returns>
	BinaryReader ReadBinaryFileInModLocation(string file, MyObjectBuilder_Checkpoint.ModItem modItem);

	/// <summary>
	/// Reads text file from game content folder. (Folder where SE is installed)
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text reader</returns>
	BinaryReader ReadBinaryFileInGameContent(string file);

	/// <summary>
	/// Reads text file from global storage %APPDATA%/Roaming/SpaceEngineers/Storage
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text reader</returns>
	BinaryReader ReadBinaryFileInGlobalStorage(string file);

	/// <summary>
	/// Reads binary file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text reader</returns>
	BinaryReader ReadBinaryFileInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Read binary file from world storage %APPDATA%/Roaming/SpaceEngineers/Save/{SteamId}/{WorldName}/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text reader</returns>
	BinaryReader ReadBinaryFileInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Write bytes to file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <returns>Text writer</returns>
	BinaryWriter WriteBinaryFileInGlobalStorage(string file);

	/// <summary>
	/// Write bytes to file from local storage %APPDATA%/Roaming/SpaceEngineers/Storage/{Assembly Scope}
	/// </summary>
	/// <param name="file">Relative file path</param>
	/// <param name="callingType">Use any of your mod classes</param>
	/// <returns>Text writer</returns>
	BinaryWriter WriteBinaryFileInLocalStorage(string file, Type callingType);

	/// <summary>
	/// Write file to the current world's Storage directory.
	/// </summary>
	/// <param name="file"></param>
	/// <param name="callingType"></param>
	/// <returns></returns>
	BinaryWriter WriteBinaryFileInWorldStorage(string file, Type callingType);

	/// <summary>
	/// Registers variable in game. It would be saved and loaded through game restarts
	/// </summary>
	/// <param name="name">Name of variable</param>
	/// <param name="value">Value of variable</param>
	/// <typeparam name="T">Type of variable</typeparam>
	void SetVariable<T>(string name, T value);

	/// <summary>
	/// Gets registered variable. 
	/// </summary>
	/// <param name="name">Name of variable</param>
	/// <param name="value">Returned value</param>
	/// <typeparam name="T">Type of variable</typeparam>
	/// <returns>True if variable exists</returns>
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.SetVariable``1(System.String,``0)" />
	bool GetVariable<T>(string name, out T value);

	/// <summary>
	/// Unregisters variable
	/// </summary>
	/// <param name="name">Name of variable</param>
	/// <returns>True if it existed before this call</returns>
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.SetVariable``1(System.String,``0)" />
	bool RemoveVariable(string name);

	/// <summary>
	/// Adds a handler to the mod message system.
	/// </summary>
	/// <param name="id">Id of handler</param>
	/// <param name="messageHandler">Function that would be called</param>
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.UnregisterMessageHandler(System.Int64,System.Action{System.Object})" />
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.SendModMessage(System.Int64,System.Object)" />
	void RegisterMessageHandler(long id, Action<object> messageHandler);

	/// <summary>
	/// Removes a handler from the mod message system.
	/// </summary>
	/// <param name="id">Id of handler</param>
	/// <param name="messageHandler">Function was used as messageHandler</param>
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.RegisterMessageHandler(System.Int64,System.Action{System.Object})" />
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.SendModMessage(System.Int64,System.Object)" />
	void UnregisterMessageHandler(long id, Action<object> messageHandler);

	/// <summary>
	/// Allows passing data between mods on the same client.
	/// </summary>
	/// <param name="id">Id of handler</param>
	/// <param name="payload">Message that would be sent. Can be any type</param>
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.RegisterMessageHandler(System.Int64,System.Action{System.Object})" />
	/// <seealso cref="M:VRage.Game.ModAPI.IMyUtilities.UnregisterMessageHandler(System.Int64,System.Action{System.Object})" />
	void SendModMessage(long id, object payload);
}
