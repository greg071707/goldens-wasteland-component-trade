using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using ParallelTasks;
using Sandbox.Engine.Networking;
using Sandbox.Game.Multiplayer;
using VRage;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.Voxels;
using VRage.GameServices;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.World;

public class MySessionSnapshot
{
	private static FastResourceLock m_savingLock = new FastResourceLock();

	public string TargetDir;

	public string SavingDir;

	public MyObjectBuilder_Checkpoint CheckpointSnapshot;

	public MyObjectBuilder_Sector SectorSnapshot;

	public Task VicinityGatherTask;

	public const int MAX_WINDOWS_PATH = 260;

	public Dictionary<string, byte[]> CompressedVoxelSnapshots { get; set; }

	public Dictionary<string, byte[]> VoxelSnapshots { get; set; }

	public Dictionary<string, IMyStorage> VoxelStorageNameCache { get; set; }

	public ulong SavedSizeInBytes { get; private set; }

	public bool SavingSuccess { get; private set; }

	public bool TooLongPath { get; private set; }

	public CloudResult CloudResult { get; private set; }

	public bool Save(Func<bool> screenshotTaken, string thumbName, Action<SaveProgress> progress = null)
	{
		VicinityGatherTask.WaitOrExecute();
		bool useCloudToSaveGame = MySandboxGame.Config.UseCloudToSaveGame;
		bool flag = true;
		using (m_savingLock.AcquireExclusiveUsing())
		{
			try
			{
				MySandboxGame.Log.WriteLine("Session snapshot save - START");
				using (MySandboxGame.Log.IndentUsing())
				{
					Directory.CreateDirectory(TargetDir);
					if (MyPlatformGameSettings.FORCE_REMOVE_READONLY)
					{
						RemoveReadonly();
					}
					else
					{
						MySandboxGame.Log.WriteLine("Checking file access for files in target dir.");
						if (!CheckAccessToFiles())
						{
							SavingSuccess = false;
							return false;
						}
					}
					string savingDir = SavingDir;
					if (Directory.Exists(savingDir))
					{
						Directory.Delete(savingDir, recursive: true);
					}
					Directory.CreateDirectory(savingDir);
					List<MyCloudFile> list = new List<MyCloudFile>();
					if (thumbName != null)
					{
						list.Add(new MyCloudFile(thumbName));
					}
					try
					{
						ulong sizeInBytes = 0uL;
						ulong sizeInBytes2 = 0uL;
						ulong num = 0uL;
						TooLongPath = false;
						flag = MyLocalCache.SaveSector(SectorSnapshot, SavingDir, Vector3I.Zero, out sizeInBytes, list) && MyLocalCache.SaveCheckpoint(CheckpointSnapshot, SavingDir, out sizeInBytes2, list);
						if (flag)
						{
							foreach (KeyValuePair<string, byte[]> voxelSnapshot in VoxelSnapshots)
							{
								if (Path.Combine(SavingDir, voxelSnapshot.Key).Length > 260)
								{
									TooLongPath = true;
									flag = false;
									break;
								}
								ulong size = 0uL;
								flag = flag && SaveVoxelSnapshot(voxelSnapshot.Key, voxelSnapshot.Value, compress: true, out size, list);
								if (flag)
								{
									num += size;
								}
							}
							VoxelSnapshots.Clear();
							VoxelStorageNameCache.Clear();
							foreach (KeyValuePair<string, byte[]> compressedVoxelSnapshot in CompressedVoxelSnapshots)
							{
								if (Path.Combine(SavingDir, compressedVoxelSnapshot.Key).Length > 260)
								{
									TooLongPath = true;
									flag = false;
									break;
								}
								ulong size2 = 0uL;
								flag = flag && SaveVoxelSnapshot(compressedVoxelSnapshot.Key, compressedVoxelSnapshot.Value, compress: false, out size2, list);
								if (flag)
								{
									num += size2;
								}
							}
							CompressedVoxelSnapshots.Clear();
						}
						progress?.Invoke(SaveProgress.SnapshotVoxels);
						if (flag && Sync.IsServer)
						{
							flag = MyLocalCache.SaveLastSessionInfo(TargetDir, isOnline: false, isLobby: false, MySession.Static.Name, null, 0);
						}
						MyGridStorageHelper.Instance.CopyGridFilesTo(savingDir, list);
						if (flag)
						{
							SavedSizeInBytes = sizeInBytes + sizeInBytes2 + num;
							if (screenshotTaken != null)
							{
								while (!screenshotTaken())
								{
									Thread.Sleep(10);
								}
							}
							if (useCloudToSaveGame)
							{
								string containerName = MyCloudHelper.LocalToCloudWorldPath(TargetDir);
								CloudResult = MyGameService.SaveToCloud(containerName, list);
								flag = CloudResult == CloudResult.Ok;
							}
						}
						progress?.Invoke(SaveProgress.SnapshotScreenshot);
						if (flag)
						{
							HashSet<string> hashSet = new HashSet<string>();
							string[] files = Directory.GetFiles(savingDir);
							foreach (string obj in files)
							{
								string fileName = Path.GetFileName(obj);
								string destFileName = Path.Combine(TargetDir, fileName);
								File.Copy(obj, destFileName, overwrite: true);
								hashSet.Add(fileName);
							}
							try
							{
								files = Directory.GetFiles(TargetDir);
								foreach (string path in files)
								{
									string fileName2 = Path.GetFileName(path);
									if (!hashSet.Contains(fileName2) && !(fileName2 == MyTextConstants.SESSION_THUMB_NAME_AND_EXTENSION))
									{
										if (fileName2.StartsWith("gs-"))
										{
											MySandboxGame.Log.Log(MyLogSeverity.Warning, "Session save cleanup removing grid storage file '" + fileName2 + "' not present in staging folder (source: '" + SavingDir + "')");
										}
										File.Delete(path);
									}
								}
								Directory.Delete(savingDir, recursive: true);
							}
							catch (Exception ex)
							{
								MySandboxGame.Log.WriteLine("There was an error while cleaning the snapshot.");
								MySandboxGame.Log.WriteLine(ex);
							}
							Backup(TargetDir, TargetDir);
						}
					}
					catch (Exception ex2)
					{
						MySandboxGame.Log.WriteLine("There was an error while saving snapshot.");
						MySandboxGame.Log.WriteLine(ex2);
						flag = false;
					}
					if (!flag)
					{
						try
						{
							if (Directory.Exists(savingDir))
							{
								Directory.Delete(savingDir, recursive: true);
							}
						}
						catch (Exception ex3)
						{
							MySandboxGame.Log.WriteLine("There was an error while cleaning snapshot.");
							MySandboxGame.Log.WriteLine(ex3);
						}
					}
				}
				MySandboxGame.Log.WriteLine("Session snapshot save - END");
			}
			catch (IOException e)
			{
				if (e.DiskIsFull())
				{
					MyGameService.DeleteUnnecessaryFilesFromTempFolder();
				}
				throw;
			}
		}
		SavingSuccess = flag;
		progress?.Invoke(SaveProgress.SnapshotFinished);
		return flag;
	}

	private void Backup(string targetDir, string backupDir)
	{
		if (MySession.Static.MaxBackupSaves > 0)
		{
			string path = DateTime.Now.ToString("yyyy-MM-dd HHmmss");
			string text = Path.Combine(backupDir, MyTextConstants.SESSION_SAVE_BACKUP_FOLDER, path);
			Directory.CreateDirectory(text);
			string[] files = Directory.GetFiles(targetDir);
			foreach (string text2 in files)
			{
				string text3 = Path.Combine(text, Path.GetFileName(text2));
				if (text3.Length < 260 && text2.Length < 260)
				{
					File.Copy(text2, text3, overwrite: true);
				}
			}
			string[] directories = Directory.GetDirectories(Path.Combine(backupDir, MyTextConstants.SESSION_SAVE_BACKUP_FOLDER));
			if (!IsSorted(directories))
			{
				Array.Sort(directories);
			}
			if (directories.Length > MySession.Static.MaxBackupSaves)
			{
				int num = directories.Length - MySession.Static.MaxBackupSaves;
				for (int j = 0; j < num; j++)
				{
					Directory.Delete(directories[j], recursive: true);
				}
			}
		}
		else if (MySession.Static.MaxBackupSaves == 0 && Directory.Exists(Path.Combine(backupDir, MyTextConstants.SESSION_SAVE_BACKUP_FOLDER)))
		{
			Directory.Delete(Path.Combine(backupDir, MyTextConstants.SESSION_SAVE_BACKUP_FOLDER), recursive: true);
		}
	}

	public static bool IsSorted(string[] arr)
	{
		for (int i = 1; i < arr.Length; i++)
		{
			if (arr[i - 1].CompareTo(arr[i]) > 0)
			{
				return false;
			}
		}
		return true;
	}

	private bool SaveVoxelSnapshot(string storageName, byte[] snapshotData, bool compress, out ulong size, List<MyCloudFile> fileList)
	{
		string path = storageName + ".vx2";
		string text = Path.Combine(SavingDir, path);
		fileList.Add(new MyCloudFile(text));
		try
		{
			if (compress)
			{
				using MemoryStream memoryStream = new MemoryStream(16384);
				using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionMode.Compress))
				{
					gZipStream.Write(snapshotData, 0, snapshotData.Length);
				}
				byte[] array = memoryStream.ToArray();
				File.WriteAllBytes(text, array);
				size = (ulong)array.Length;
				if (VoxelStorageNameCache != null)
				{
					IMyStorage value = null;
					if (VoxelStorageNameCache.TryGetValue(storageName, out value) && !value.Closed)
					{
						value.SetDataCache(array, compressed: true);
					}
				}
			}
			else
			{
				File.WriteAllBytes(text, snapshotData);
				size = (ulong)snapshotData.Length;
			}
		}
		catch (Exception ex)
		{
			MySandboxGame.Log.WriteLine($"Failed to write voxel file '{text}'");
			MySandboxGame.Log.WriteLine(ex);
			size = 0uL;
			return false;
		}
		return true;
	}

	private bool CheckAccessToFiles()
	{
		string[] files = Directory.GetFiles(TargetDir, "*", SearchOption.TopDirectoryOnly);
		foreach (string text in files)
		{
			if (!(text == MySession.Static.ThumbPath) && !MyFileSystem.CheckFileWriteAccess(text))
			{
				MySandboxGame.Log.WriteLine($"Couldn't access file '{Path.GetFileName(text)}'.");
				return false;
			}
		}
		return true;
	}

	private void RemoveReadonly()
	{
		string[] files = Directory.GetFiles(TargetDir, "*", SearchOption.TopDirectoryOnly);
		foreach (string text in files)
		{
			if (!(text == MySession.Static.ThumbPath))
			{
				FileAttributes attributes = File.GetAttributes(text);
				if (attributes.HasFlag(FileAttributes.ReadOnly))
				{
					File.SetAttributes(text, attributes & ~FileAttributes.ReadOnly);
				}
			}
		}
	}

	public void SaveParallel(Func<bool> screenshotTaken, string screenshotPath, Action completionCallback = null)
	{
		Action action = () =>
		{
			Save(screenshotTaken, screenshotPath);
		};
		if (completionCallback != null)
		{
			Parallel.Start(action, completionCallback, WorkPriority.Low);
		}
		else
		{
			Parallel.Start(action, WorkPriority.Low);
		}
	}

	public static void WaitForSaving()
	{
		int num = 0;
		do
		{
			using (m_savingLock.AcquireExclusiveUsing())
			{
				num = m_savingLock.ExclusiveWaiters;
			}
		}
		while (num > 0);
	}
}
