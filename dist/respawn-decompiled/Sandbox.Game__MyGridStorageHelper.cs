using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ParallelTasks;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Utils;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.GUI;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.GameServices;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Serialization;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game;

public class MyGridStorageHelper
{
	private interface IFileSystemLayoutStrategy
	{
		string BaseDirectoryPath { get; }

		string GetItemDirectoryPath(string id);

		string GetDetailsPath(string id);

		void GetAllDetailsFiles(ref Dictionary<Guid, string> result);

		string GetSbcPath(string id);

		void DeleteContents(string id);

		List<string> CopyGridFilesTo(string currentSessionPath, string destinationPath);
	}

	private class FolderNestedLayoutStrategy : IFileSystemLayoutStrategy
	{
		private const string DETAIL_NAME = "detail";

		private const string GRID_SAVE_FOLDER = "Grids";

		public string BaseDirectoryPath => Path.Combine(MySession.Static.CurrentPath, "Grids");

		public string GetItemDirectoryPath(string id)
		{
			return Path.Combine(BaseDirectoryPath, id);
		}

		public string GetDetailsPath(string id)
		{
			return Path.Combine(GetItemDirectoryPath(id), "detail") + ".sbc";
		}

		public void GetAllDetailsFiles(ref Dictionary<Guid, string> result)
		{
			if (!Directory.Exists(BaseDirectoryPath))
			{
				return;
			}
			string[] directories = Directory.GetDirectories(BaseDirectoryPath);
			for (int i = 0; i < directories.Length; i++)
			{
				if (Guid.TryParse(Path.GetFileName(directories[i]), out var result2) && File.Exists(GetDetailsPath(result2.ToString())))
				{
					result.Add(result2, GetDetailsPath(result2.ToString()));
				}
			}
		}

		public string GetSbcPath(string id)
		{
			return Path.Combine(GetItemDirectoryPath(id), id) + ".sbc";
		}

		public void DeleteContents(string id)
		{
			string itemDirectoryPath = GetItemDirectoryPath(id);
			if (Directory.Exists(itemDirectoryPath))
			{
				MyLog.Default.Log(MyLogSeverity.Info, "GridStorage: deleting directory '" + itemDirectoryPath + "' for grid " + id);
				Directory.Delete(itemDirectoryPath, recursive: true);
			}
		}

		public List<string> CopyGridFilesTo(string currentSessionPath, string destinationPath)
		{
			throw new NotImplementedException();
		}
	}

	private class FolderFlatLayoutStrategy : IFileSystemLayoutStrategy
	{
		private const string DETAIL_NAME = "-detail";

		private const string PREFIX = "gs-";

		public string BaseDirectoryPath => MySession.Static.CurrentPath;

		public string GetItemDirectoryPath(string id)
		{
			return BaseDirectoryPath;
		}

		public string GetDetailsPath(string id)
		{
			return Path.Combine(GetItemDirectoryPath(id), "gs-" + id) + "-detail.sbc";
		}

		public void GetAllDetailsFiles(ref Dictionary<Guid, string> result)
		{
			string[] files = Directory.GetFiles(BaseDirectoryPath);
			foreach (string text in files)
			{
				if (!text.Contains("-detail"))
				{
					continue;
				}
				string fileName = Path.GetFileName(text);
				if (fileName.Substring(0, "gs-".Length) == "gs-")
				{
					int num = fileName.IndexOf("-detail", StringComparison.Ordinal);
					if (num >= 0 && Guid.TryParse(fileName.Substring("gs-".Length, num - "gs-".Length), out var result2))
					{
						result.Add(result2, text);
					}
				}
			}
		}

		public string GetSbcPath(string id)
		{
			return Path.Combine(GetItemDirectoryPath(id), "gs-" + id) + ".sbc";
		}

		public void DeleteContents(string id)
		{
			foreach (string item in from x in Directory.EnumerateFiles(BaseDirectoryPath)
				where x.Contains(id)
				select x)
			{
				MyLog.Default.Log(MyLogSeverity.Info, "GridStorage: deleting '" + item + "' for grid " + id);
				File.Delete(item);
			}
		}

		public List<string> CopyGridFilesTo(string currentSessionPath, string destinationPath)
		{
			int num = 0;
			List<string> list = new List<string>();
			foreach (string item in from x in Directory.EnumerateFiles(currentSessionPath)
				where x.Contains("gs-")
				select x)
			{
				string fileName = Path.GetFileName(item);
				string text = Path.Combine(destinationPath, fileName);
				File.Copy(item, text, overwrite: true);
				list.Add(text);
				num++;
			}
			MyLog.Default.Log(MyLogSeverity.Info, $"GridStorage: copied {num} grid file(s) from '{currentSessionPath}' to '{destinationPath}'");
			return list;
		}
	}

	public enum MyGridLoadStatus
	{
		None,
		Success,
		Fail_Unspecified,
		Fail_DetailLoadFailed,
		Fail_GridLoadFailed,
		Fail_NotEnoughPCU,
		Fail_NotEnoughBlockLimits,
		Fail_CannotPlace,
		Fail_IdentityNotFound
	}

	public class MyGridLoadFuture
	{
		public bool FailedOnSecondCheck;

		public bool IsFinished;

		public MyGridLoadStatus Status;

		public void FailOn(MyGridLoadStatus status, bool secondCheck = false)
		{
			if (status != MyGridLoadStatus.None && status != MyGridLoadStatus.Success)
			{
				FailedOnSecondCheck = secondCheck;
				Status = status;
				IsFinished = true;
			}
		}
	}

	private class LoadData : WorkData
	{
		public MyObjectBuilder_Definitions Builder;

		public MyObjectBuilder_SavedGridDetails Detail;

		public MyGridLoadFuture Future;

		public long NewOwner;

		public Action<MyGridLoadFuture> OnCompletion;

		public string PathBlueprint;

		public string PathDetail;

		public string PathFolder;

		public Vector3D FinalPosition;

		public float BoundingRadius;

		public Quaternion Orientation;

		public Vector3D BasePosition;

		public Vector3D? DesiredPosition;

		public bool PrecisePlacementRequired;

		public Dictionary<MyObjectBuilder_CubeGrid, MyPositionAndOrientation> GridLocalPositionsAndOrientations;
	}

	private const int PLACEMENT_IN_SPACE_MAX_ATTEMPTS = 40;

	private const int PLACEMENT_IN_SPACE_TESTS_PER_DISTANCE = 10;

	private const float PLACEMENT_MAX_DISTANCE_FROM_INITIAL_POINT = 250f;

	private const string STORAGE_EXTENSION = "sbc";

	private IFileSystemLayoutStrategy FSS = new FolderFlatLayoutStrategy();

	private static readonly Lazy<MyGridStorageHelper> m_lazy = new Lazy<MyGridStorageHelper>(() => new MyGridStorageHelper());

	private static readonly List<MyEntity> m_potentialPenetrations = new List<MyEntity>();

	private string m_prevSessionSavePath;

	public static MyGridStorageHelper Instance => m_lazy.Value;

	private string GetProtoBufPath(string id)
	{
		return FSS.GetSbcPath(id) + "B5";
	}

	private MyGridStorageHelper()
	{
	}

	public (Guid?, MyObjectBuilder_SavedGridDetails) StoreGrid(MyCubeGrid rootGrid, string name = null, ulong? creator = null, bool takeAll = true)
	{
		if (!Sync.IsServer)
		{
			return (null, null);
		}
		if (!creator.HasValue)
		{
			EndpointId sender = MyEventContext.Current.Sender;
			creator = (sender.IsValid ? sender.Value : ulong.MaxValue);
		}
		MyGridClipboard myGridClipboard = new MyGridClipboard(MyClipboardComponent.ClipboardDefinition.PastingSettings);
		myGridClipboard.CopyGroup(rootGrid, takeAll ? GridLinkTypeEnum.Physical : GridLinkTypeEnum.Logical);
		Guid value = Guid.NewGuid();
		string text = value.ToString();
		string itemDirectoryPath = FSS.GetItemDirectoryPath(text);
		string sbcPath = FSS.GetSbcPath(text);
		string detailsPath = FSS.GetDetailsPath(text);
		string protoBufPath = GetProtoBufPath(text);
		Directory.CreateDirectory(itemDirectoryPath);
		MyObjectBuilder_ShipBlueprintDefinition myObjectBuilder_ShipBlueprintDefinition = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_ShipBlueprintDefinition>();
		myObjectBuilder_ShipBlueprintDefinition.Id = new MyDefinitionId(new MyObjectBuilderType(typeof(MyObjectBuilder_ShipBlueprintDefinition)), MyUtils.StripInvalidChars(text));
		myObjectBuilder_ShipBlueprintDefinition.CubeGrids = myGridClipboard.CopiedGrids.ToArray();
		myObjectBuilder_ShipBlueprintDefinition.RespawnShip = false;
		myObjectBuilder_ShipBlueprintDefinition.OwnerSteamId = creator.Value;
		if (string.IsNullOrEmpty(name))
		{
			name = rootGrid.DisplayName;
		}
		if (!string.IsNullOrEmpty(name))
		{
			myObjectBuilder_ShipBlueprintDefinition.DisplayName = name;
			myObjectBuilder_ShipBlueprintDefinition.CubeGrids[0].DisplayName = name;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		MyBlockLimits.GetBlockLimits(myGridClipboard.CopiedGrids, dictionary, out var pcu, out var totalBlocks, out var _);
		MatrixD matrixD = MatrixD.Transpose(rootGrid.PositionComp.WorldMatrix);
		BoundingBox boundingBox = BoundingBox.CreateInvalid();
		MyObjectBuilder_CubeGrid[] cubeGrids = myObjectBuilder_ShipBlueprintDefinition.CubeGrids;
		foreach (MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid in cubeGrids)
		{
			boundingBox.Include(myObjectBuilder_CubeGrid.CalculateBoundingBox());
			if (myObjectBuilder_CubeGrid.PositionAndOrientation.HasValue)
			{
				Vector3D translation = Vector3D.Rotate(myObjectBuilder_CubeGrid.PositionAndOrientation.Value.Position - rootGrid.PositionComp.GetPosition(), matrixD);
				MatrixD matrix = MatrixD.CreateFromQuaternion(myObjectBuilder_CubeGrid.PositionAndOrientation.Value.Orientation) * matrixD;
				matrix.Translation = translation;
				myObjectBuilder_CubeGrid.PositionAndOrientation = new MyPositionAndOrientation(matrix);
			}
		}
		MyObjectBuilder_SavedGridDetails myObjectBuilder_SavedGridDetails = new MyObjectBuilder_SavedGridDetails
		{
			PcuCount = pcu,
			AABB_min = boundingBox.Min,
			AABB_max = boundingBox.Max,
			BlockCount = totalBlocks,
			BlockLimits = new SerializableDictionary<string, int>(dictionary),
			DisplayName = name,
			GridType = rootGrid.GridSizeEnum
		};
		MyObjectBuilder_Definitions myObjectBuilder_Definitions = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_Definitions>();
		myObjectBuilder_Definitions.ShipBlueprints = new MyObjectBuilder_ShipBlueprintDefinition[1];
		myObjectBuilder_Definitions.ShipBlueprints[0] = myObjectBuilder_ShipBlueprintDefinition;
		try
		{
			if (MyObjectBuilderSerializerKeen.SerializeXML(sbcPath, compress: false, myObjectBuilder_Definitions))
			{
				MyObjectBuilderSerializerKeen.SerializePB(protoBufPath, compress: false, myObjectBuilder_Definitions);
				return MyObjectBuilderSerializerKeen.SerializeXML(detailsPath, compress: false, myObjectBuilder_SavedGridDetails) ? (value, myObjectBuilder_SavedGridDetails) : ((Guid)null, (MyObjectBuilder_SavedGridDetails)null);
			}
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine("Failed to write prefab at file " + sbcPath + ", message: " + ex.Message + ", stack:" + ex.StackTrace);
		}
		return (null, null);
	}

	public MyGridLoadFuture TestFunctionLoad(MyPositionAndOrientation transform, Action<MyGridLoadFuture> onCompletion = null)
	{
		EndpointId sender = MyEventContext.Current.Sender;
		ulong steamId = (sender.IsValid ? sender.Value : ulong.MaxValue);
		MyPlayer player = MySession.Static.Players.GetPlayer(steamId);
		if (player != null)
		{
			Dictionary<Guid, string> result = new Dictionary<Guid, string>();
			FSS.GetAllDetailsFiles(ref result);
			if (result.Count > 0)
			{
				Guid key = result.First().Key;
				return LoadGrid(key, transform.Orientation, transform.Position, transform.Position, 0f, player.Identity.IdentityId, onCompletion);
			}
		}
		MyGridLoadFuture myGridLoadFuture = new MyGridLoadFuture();
		myGridLoadFuture.FailOn(MyGridLoadStatus.Fail_Unspecified);
		return myGridLoadFuture;
	}

	public Dictionary<Guid, MyObjectBuilder_SavedGridDetails> GetDetails(List<Guid> selector)
	{
		Dictionary<Guid, MyObjectBuilder_SavedGridDetails> dictionary = new Dictionary<Guid, MyObjectBuilder_SavedGridDetails>();
		Dictionary<Guid, string> result = new Dictionary<Guid, string>();
		FSS.GetAllDetailsFiles(ref result);
		foreach (KeyValuePair<Guid, string> item in result)
		{
			if (MyObjectBuilderSerializerKeen.DeserializeXML(item.Value, out MyObjectBuilder_SavedGridDetails objectBuilder))
			{
				dictionary.Add(item.Key, objectBuilder);
			}
			else
			{
				MyLog.Default.Log(MyLogSeverity.Warning, $"GridStorage: failed to deserialize detail file '{item.Value}' for grid {item.Key}");
			}
		}
		return dictionary;
	}

	public void Delete(Guid id)
	{
		FSS.DeleteContents(id.ToString());
	}

	public void OnSessionSaveStart()
	{
		m_prevSessionSavePath = MySession.Static.CurrentPath;
	}

	public void CopyGridFilesTo(string dirPath, List<MyCloudFile> fileList)
	{
		List<string> list = FSS.CopyGridFilesTo(m_prevSessionSavePath, dirPath);
		if (fileList == null)
		{
			return;
		}
		foreach (string item in list)
		{
			fileList.Add(new MyCloudFile(item));
		}
	}

	public MyGridLoadFuture LoadGrid(Guid guid, Quaternion orientation, Vector3D basePos, Vector3D desiredPos, float placementTolerance, long owner, Action<MyGridLoadFuture> onCompletion)
	{
		MyGridLoadFuture myGridLoadFuture = new MyGridLoadFuture();
		if (!Sync.IsServer)
		{
			myGridLoadFuture.FailOn(MyGridLoadStatus.Fail_Unspecified);
			return myGridLoadFuture;
		}
		if (!MySession.Static.Players.TryGetPlayerId(owner, out var _))
		{
			myGridLoadFuture.FailOn(MyGridLoadStatus.Fail_Unspecified);
			return myGridLoadFuture;
		}
		if (guid == Guid.Empty)
		{
			myGridLoadFuture.FailOn(MyGridLoadStatus.Fail_Unspecified);
			return myGridLoadFuture;
		}
		LoadData loadData = new LoadData();
		string id = guid.ToString();
		loadData.PathDetail = FSS.GetDetailsPath(id);
		loadData.PathBlueprint = FSS.GetSbcPath(id);
		loadData.NewOwner = owner;
		loadData.Orientation = orientation;
		loadData.DesiredPosition = desiredPos;
		loadData.BasePosition = basePos;
		loadData.Future = myGridLoadFuture;
		loadData.PrecisePlacementRequired = placementTolerance == 0f && loadData.DesiredPosition.HasValue;
		loadData.OnCompletion = onCompletion;
		Action<WorkData> action = (WorkData workData1) =>
		{
			if (workData1 is LoadData data)
			{
				LoadGrid_Internal_Phase1(data);
			}
		};
		Action<WorkData> completionCallback = (WorkData workData2) =>
		{
			if (workData2 is LoadData data)
			{
				LoadGrid_Internal_Phase2(data);
			}
		};
		Parallel.Start(action, completionCallback, loadData);
		return myGridLoadFuture;
	}

	private static void LoadGrid_Internal_Phase1(LoadData data)
	{
		if (data != null)
		{
			if (!MyObjectBuilderSerializerKeen.DeserializeXML(data.PathDetail, out MyObjectBuilder_SavedGridDetails objectBuilder))
			{
				CompleteWithFailure(data, MyGridLoadStatus.Fail_DetailLoadFailed);
			}
			else
			{
				data.Detail = objectBuilder;
			}
		}
	}

	private void LoadGrid_Internal_Phase2(LoadData data)
	{
		if (data == null || data.Future.IsFinished)
		{
			return;
		}
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(data.NewOwner);
		Vector3 vector = data.Detail.AABB_min;
		Vector3 vector2 = data.Detail.AABB_max;
		data.BoundingRadius = 0.5f * (vector2 - vector).Length();
		if (myIdentity == null)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_IdentityNotFound);
			return;
		}
		if (MySession.Static.TotalPCU > 0 && myIdentity.BlockLimits.PCU < data.Detail.PcuCount)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_NotEnoughPCU);
			return;
		}
		Action<WorkData> action = (WorkData workData3) =>
		{
			if (workData3 is LoadData data2)
			{
				LoadGrid_Internal_Phase3(data2);
			}
		};
		Action<WorkData> completionCallback = (WorkData workData4) =>
		{
			if (workData4 is LoadData data2)
			{
				LoadGrid_Internal_Phase4(data2);
			}
		};
		Parallel.Start(action, completionCallback, data);
	}

	private static void LoadGrid_Internal_Phase3(LoadData data)
	{
		if (data != null)
		{
			MyObjectBuilder_Definitions myObjectBuilder_Definitions = MyBlueprintUtils.LoadPrefab(data.PathBlueprint);
			if (myObjectBuilder_Definitions == null)
			{
				CompleteWithFailure(data, MyGridLoadStatus.Fail_GridLoadFailed);
			}
			else
			{
				data.Builder = myObjectBuilder_Definitions;
			}
		}
	}

	private void LoadGrid_Internal_Phase4(LoadData data)
	{
		if (data.Future.IsFinished)
		{
			return;
		}
		if (data.Builder == null)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_GridLoadFailed);
			return;
		}
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(data.NewOwner);
		if (myIdentity == null)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_IdentityNotFound);
			return;
		}
		if (MySession.Static.TotalPCU > 0 && myIdentity.BlockLimits.PCU < data.Detail.PcuCount)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_NotEnoughPCU, secondCheck: true);
			return;
		}
		Dictionary<string, int> failedBlockTypesResult = new Dictionary<string, int>();
		if (MySession.Static.IsWithinWorldLimits(data.Detail.BlockLimits.Dictionary, failedBlockTypesResult, data.NewOwner, data.Detail.PcuCount, data.Detail.BlockCount) != MySession.LimitResult.Passed)
		{
			CompleteWithFailure(data, MyGridLoadStatus.Fail_NotEnoughBlockLimits, secondCheck: true);
			return;
		}
		BoundingBox aabb = new BoundingBox(data.Detail.AABB_min, data.Detail.AABB_max);
		data.FinalPosition = data.DesiredPosition ?? data.BasePosition;
		if (IsInsideVoxels(data))
		{
			if (data.PrecisePlacementRequired)
			{
				CompleteWithFailure(data, MyGridLoadStatus.Fail_CannotPlace);
				return;
			}
			Vector3D? spawnPlacementLikeStoreBlockDoes = GetSpawnPlacementLikeStoreBlockDoes(aabb, data.BasePosition, data.FinalPosition);
			if (!spawnPlacementLikeStoreBlockDoes.HasValue)
			{
				CompleteWithFailure(data, MyGridLoadStatus.Fail_CannotPlace);
				return;
			}
			data.FinalPosition = spawnPlacementLikeStoreBlockDoes.Value;
		}
		data.GridLocalPositionsAndOrientations = new Dictionary<MyObjectBuilder_CubeGrid, MyPositionAndOrientation>();
		MyObjectBuilder_CubeGrid[] cubeGrids = data.Builder.ShipBlueprints[0].CubeGrids;
		foreach (MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid in cubeGrids)
		{
			if (myObjectBuilder_CubeGrid.PositionAndOrientation.HasValue)
			{
				data.GridLocalPositionsAndOrientations[myObjectBuilder_CubeGrid] = myObjectBuilder_CubeGrid.PositionAndOrientation.Value;
			}
		}
		List<MyObjectBuilder_CubeGrid> grids = PrepareGridBuilders(data);
		MyCubeGrid.RelativeOffset offset = new MyCubeGrid.RelativeOffset
		{
			Use = false,
			RelativeToEntity = false,
			SpawnerId = 0L,
			OriginalSpawnPoint = Vector3D.Zero
		};
		MyCubeGrid.MyPasteGridParameters pasteParams = new MyCubeGrid.MyPasteGridParameters(grids, detectDisconnects: false, Vector3.Zero, instantBuild: true, offset, null);
		pasteParams.SkipDlcAndSkinChecks = true;
		pasteParams.OnPasteFinished = (bool success, List<MyCubeGrid> pastedGrids) =>
		{
			if (success)
			{
				LogPasteSuccess(pastedGrids);
				CompleteWithSuccess(data, MyGridLoadStatus.Success);
			}
			else if (data.PrecisePlacementRequired)
			{
				CompleteWithFailure(data, MyGridLoadStatus.Fail_CannotPlace);
			}
			else
			{
				Vector3D? spawnPlacementLikeStoreBlockDoes2 = GetSpawnPlacementLikeStoreBlockDoes(aabb, data.BasePosition, data.FinalPosition);
				if (spawnPlacementLikeStoreBlockDoes2.HasValue)
				{
					data.FinalPosition = spawnPlacementLikeStoreBlockDoes2.Value;
					grids = PrepareGridBuilders(data);
					pasteParams.OnPasteFinished = (bool result, List<MyCubeGrid> grids2) =>
					{
						if (result)
						{
							LogPasteSuccess(grids2);
							CompleteWithSuccess(data, MyGridLoadStatus.Success);
						}
						else
						{
							CompleteWithFailure(data, MyGridLoadStatus.Fail_CannotPlace);
						}
					};
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => MyCubeGrid.TryPasteGrid_Implementation, pasteParams);
				}
				else
				{
					CompleteWithFailure(data, MyGridLoadStatus.Fail_CannotPlace);
				}
			}
		};
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => MyCubeGrid.TryPasteGrid_Implementation, pasteParams);
	}

	private List<MyObjectBuilder_CubeGrid> PrepareGridBuilders(LoadData data)
	{
		MatrixD matrixD = MatrixD.CreateFromQuaternion(data.Orientation);
		MyObjectBuilder_CubeGrid[] cubeGrids = data.Builder.ShipBlueprints[0].CubeGrids;
		List<MyObjectBuilder_CubeGrid> list = new List<MyObjectBuilder_CubeGrid>();
		MyObjectBuilder_CubeGrid[] array = cubeGrids;
		foreach (MyObjectBuilder_CubeGrid myObjectBuilder_CubeGrid in array)
		{
			if (data.GridLocalPositionsAndOrientations.TryGetValue(myObjectBuilder_CubeGrid, out var value))
			{
				Vector3D vector3D = value.Position;
				Vector3D translation = data.Orientation * vector3D + data.FinalPosition;
				MatrixD matrix = MatrixD.CreateFromQuaternion(data.Orientation * value.Orientation);
				matrix.Translation = translation;
				myObjectBuilder_CubeGrid.PositionAndOrientation = new MyPositionAndOrientation(ref matrix);
				myObjectBuilder_CubeGrid.PositionAndOrientation.Value.Orientation.Normalize();
			}
			foreach (MyObjectBuilder_CubeBlock cubeBlock in myObjectBuilder_CubeGrid.CubeBlocks)
			{
				cubeBlock.Owner = data.NewOwner;
				cubeBlock.ShareMode = MyOwnershipShareModeEnum.None;
				cubeBlock.BuiltBy = data.NewOwner;
			}
			list.Add(myObjectBuilder_CubeGrid);
		}
		if (Sync.IsServer && MyFakes.GRID_STORAGE_DRAW_SPAWN_OOBB)
		{
			MatrixD transform = matrixD;
			transform.Translation = data.FinalPosition;
			MyRenderProxy.DebugDrawOBB(new MyOrientedBoundingBoxD(new BoundingBox(data.Detail.AABB_min, data.Detail.AABB_max), transform), Color.Goldenrod, 0.1f, depthRead: true, smooth: true, persistent: true);
			MyRenderProxy.DebugDrawSphere(data.FinalPosition, 0.1f, Color.Green, 1f, depthRead: false, smooth: false, cull: true, persistent: true);
		}
		return list;
	}

	private static void LogPasteSuccess(List<MyCubeGrid> grids)
	{
		if (grids == null || grids.Count == 0)
		{
			return;
		}
		MyLog.Default.Log(MyLogSeverity.Info, $"Grids pasted by grid storage system: {grids.Count}");
		MyCubeGrid myCubeGrid = null;
		foreach (MyCubeGrid grid in grids)
		{
			if (myCubeGrid == null || grid.CubeBlocks.Count > myCubeGrid.CubeBlocks.Count)
			{
				myCubeGrid = grid;
			}
		}
		MyLog.Default.Log(MyLogSeverity.Info, $"The largest grid is '{myCubeGrid?.DisplayName}' ({myCubeGrid?.EntityId})");
	}

	private static void CompleteWithSuccess(LoadData data, MyGridLoadStatus status)
	{
		if (data?.Future == null || data.Future.IsFinished)
		{
			return;
		}
		data.Future.Status = MyGridLoadStatus.Success;
		data.Future.IsFinished = true;
		if (data.OnCompletion == null)
		{
			return;
		}
		if (MySandboxGame.Static != null)
		{
			MySandboxGame.Static.Invoke(() =>
			{
				data.OnCompletion(data.Future);
			}, "MyGridStorageHelper");
		}
		else
		{
			data.OnCompletion(data.Future);
		}
	}

	private static void CompleteWithFailure(LoadData data, MyGridLoadStatus status, bool secondCheck = false)
	{
		if (data?.Future == null || data.Future.IsFinished)
		{
			return;
		}
		data.Future.FailOn(status, secondCheck);
		if (data.OnCompletion == null)
		{
			return;
		}
		if (MySandboxGame.Static != null)
		{
			MySandboxGame.Static.Invoke(() =>
			{
				data.OnCompletion(data.Future);
			}, "MyGridStorageHelper");
		}
		else
		{
			data.OnCompletion(data.Future);
		}
	}

	public void TestFunctionStore(List<MyGuiControlListbox.Item> selectedItems)
	{
		if (selectedItems.Count > 0 && MyEntities.GetEntityById(((MyEntityList.MyEntityListInfoItem)selectedItems[0].UserData).EntityId) is MyCubeGrid myCubeGrid && StoreGrid(myCubeGrid).Item1.HasValue)
		{
			myCubeGrid.Close();
		}
	}

	private Vector3D? GetSpawnPlacementLikeStoreBlockDoes(BoundingBox boundingBox, Vector3D basePos, Vector3D desiredPosition)
	{
		BoundingSphereD boundingSphereD = BoundingSphereD.CreateFromBoundingBox(boundingBox);
		float num = Math.Min((float)boundingSphereD.Radius * 3f, 60f);
		if (MyPlanets.Static.GetHeightFromSurface(basePos) > 300f)
		{
			_ = 40f * num / 10f;
			_ = 250f;
			return MyEntities.FindFreePlaceCustom(basePos, num, 40, 10, 1f, 0f, null, allowSafezones: true);
		}
		MyPlanet closestPlanet = MyPlanets.Static.GetClosestPlanet(basePos);
		SpawnInfo info = new SpawnInfo
		{
			CollisionRadius = (float)boundingSphereD.Radius,
			Planet = closestPlanet,
			PlanetDeployAltitude = (float)boundingSphereD.Radius * 1.05f
		};
		return FindPositionAbovePlanet(basePos, desiredPosition, ref info, num, 70f);
	}

	private Vector3D? FindPositionAbovePlanet(Vector3D basePosition, Vector3D desiredPosition, ref SpawnInfo info, float distanceIteration, float optimalDistance)
	{
		MyPlanet planet = info.Planet;
		float collisionRadius = info.CollisionRadius;
		Vector3D planetCenter = planet.PositionComp.WorldAABB.Center;
		Vector3D axis = Vector3D.Normalize(basePosition - planetCenter);
		desiredPosition = planet.GetClosestSurfacePointGlobal(ref desiredPosition);
		if (IsTerrainSuitable(desiredPosition))
		{
			Vector3D vector3D = Vector3D.Normalize(desiredPosition - planetCenter);
			Vector3D? vector3D2 = MyEntities.FindFreePlaceCustom(desiredPosition + vector3D * info.PlanetDeployAltitude, collisionRadius, 0, 0, 1f, 0f, null, allowSafezones: true);
			if (vector3D2.HasValue)
			{
				return vector3D2.Value;
			}
		}
		int num = (int)Math.Ceiling(4.0);
		float num2 = 0f;
		for (int i = 0; i < num; i++)
		{
			num2 += distanceIteration * (float)i;
			for (int j = 0; j < 10; j++)
			{
				Vector3 vector = MyUtils.GetRandomPerpendicularVector(ref axis);
				Vector3D globalPos = basePosition + vector * (optimalDistance + num2);
				globalPos = planet.GetClosestSurfacePointGlobal(ref globalPos);
				if (IsTerrainSuitable(globalPos))
				{
					Vector3D vector3D3 = Vector3D.Normalize(globalPos - planetCenter);
					Vector3D? vector3D4 = MyEntities.FindFreePlaceCustom(globalPos + vector3D3 * info.PlanetDeployAltitude, collisionRadius, 0, 0, 1f, 0f, null, allowSafezones: true);
					if (vector3D4.HasValue)
					{
						return vector3D4.Value;
					}
				}
			}
		}
		return null;
		bool IsTerrainSuitable(Vector3D landingPosition)
		{
			Vector3 axis2 = Vector3D.Normalize(landingPosition - planetCenter);
			Vector3 randomPerpendicularVector = MyUtils.GetRandomPerpendicularVector(in axis2);
			Vector3 vector2 = randomPerpendicularVector * collisionRadius;
			Vector3 vector3 = Vector3.Cross(vector2, axis2);
			MyOrientedBoundingBoxD myOrientedBoundingBoxD = new MyOrientedBoundingBoxD(landingPosition, new Vector3D(collisionRadius * 2f, Math.Min(10f, collisionRadius * 0.5f), collisionRadius * 2f), Quaternion.CreateFromForwardUp(randomPerpendicularVector, axis2));
			int num3 = -1;
			for (int k = 0; k < 4; k++)
			{
				num3 = -num3;
				int num4 = ((k <= 1) ? 1 : (-1));
				Vector3D point = planet.GetClosestSurfacePointGlobal(landingPosition + vector2 * num3 + vector3 * num4);
				if (!myOrientedBoundingBoxD.Contains(ref point))
				{
					return false;
				}
			}
			return true;
		}
	}

	private bool IsInsideVoxels(LoadData data)
	{
		MatrixD transform = MatrixD.CreateFromQuaternion(data.Orientation);
		transform.Translation = data.FinalPosition;
		MyOrientedBoundingBoxD obb = new MyOrientedBoundingBoxD(new BoundingBox(data.Detail.AABB_min, data.Detail.AABB_max), transform);
		MyGamePruningStructure.GetAllEntitiesInOBB(ref obb, m_potentialPenetrations, MyEntityQueryType.Static);
		foreach (MyEntity potentialPenetration in m_potentialPenetrations)
		{
			if (!(potentialPenetration is MyVoxelBase) || !(potentialPenetration is MyVoxelPhysics { ParentPlanet: not null } myVoxelPhysics))
			{
				continue;
			}
			Vector3D[] array = new Vector3D[8];
			obb.GetCorners(array, 0);
			Vector3D vector = data.FinalPosition - myVoxelPhysics.ParentPlanet.PositionComp.GetPosition();
			bool flag = false;
			for (int i = 0; i < 8; i++)
			{
				Vector3D globalPos = array[i];
				Vector3D closestSurfacePointGlobal = myVoxelPhysics.ParentPlanet.GetClosestSurfacePointGlobal(ref globalPos);
				if (Vector3D.Dot(vector, globalPos - closestSurfacePointGlobal) < 0.0)
				{
					flag = true;
					if (i != 0)
					{
						array[i] = array[0];
						array[0] = globalPos;
					}
					break;
				}
			}
			if (flag && myVoxelPhysics.IsAnyOfPointInside(array))
			{
				return true;
			}
		}
		m_potentialPenetrations.Clear();
		return false;
	}
}
