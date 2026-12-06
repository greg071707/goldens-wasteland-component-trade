using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using ParallelTasks;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Voxels;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.Game.World.Generator;
using Sandbox.ModAPI;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Groups;
using VRage.Input;
using VRage.Library.Utils;
using VRage.Network;
using VRage.Utils;
using VRage.Voxels;
using VRageMath;

namespace Sandbox.Game.SessionComponents;

[StaticEventOwner]
[MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, 2000)]
public class MySessionComponentTrash : MySessionComponentBase
{
	[Serializable]
	private struct ForageableItemInfo(int itemID, long sectorID, long planetID, BoundingBoxD worldAabb, Vector3D worldPos, TimeSpan removedAt) : IEquatable<ForageableItemInfo>
	{
		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003EItemID_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in int value)
			{
				owner.ItemID = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out int value)
			{
				value = owner.ItemID;
			}
		}

		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003ESectorID_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in long value)
			{
				owner.SectorID = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out long value)
			{
				value = owner.SectorID;
			}
		}

		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003EPlanetID_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in long value)
			{
				owner.PlanetID = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out long value)
			{
				value = owner.PlanetID;
			}
		}

		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003EWorldAABB_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, BoundingBoxD>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in BoundingBoxD value)
			{
				owner.WorldAABB = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out BoundingBoxD value)
			{
				value = owner.WorldAABB;
			}
		}

		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003EWorldPosition_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, Vector3D>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in Vector3D value)
			{
				owner.WorldPosition = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out Vector3D value)
			{
				value = owner.WorldPosition;
			}
		}

		protected class Sandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo_003C_003ERemovedAt_003C_003EAccessor : IMemberAccessor<ForageableItemInfo, TimeSpan>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref ForageableItemInfo owner, in TimeSpan value)
			{
				owner.RemovedAt = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref ForageableItemInfo owner, out TimeSpan value)
			{
				value = owner.RemovedAt;
			}
		}

		public int ItemID = itemID;

		public long SectorID = sectorID;

		public long PlanetID = planetID;

		public BoundingBoxD WorldAABB = worldAabb;

		public Vector3D WorldPosition = worldPos;

		public TimeSpan RemovedAt = removedAt;

		public bool Equals(ForageableItemInfo other)
		{
			if (ItemID == other.ItemID && SectorID == other.SectorID)
			{
				return PlanetID == other.PlanetID;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return ItemID.GetHashCode() ^ SectorID.GetHashCode() ^ PlanetID.GetHashCode();
		}
	}

	protected sealed class RevertForageableItem_003C_003ESandbox_Game_SessionComponents_MySessionComponentTrash_003C_003EForageableItemInfo : ICallSite<IMyEventOwner, ForageableItemInfo, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ForageableItemInfo item, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RevertForageableItem(item);
		}
	}

	protected sealed class SetPlayerAFKTimeout_Server_003C_003ESystem_Int32 : ICallSite<IMyEventOwner, int, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int min, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetPlayerAFKTimeout_Server(min);
		}
	}

	protected sealed class SetPlayerAFKTimeout_Broadcast_003C_003ESystem_Int32 : ICallSite<IMyEventOwner, int, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int min, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetPlayerAFKTimeout_Broadcast(min);
		}
	}

	protected sealed class AFKKickRequest_Server_003C_003E : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			AFKKickRequest_Server();
		}
	}

	private static MyDistributedUpdater<CachingList<MyCubeGrid>, MyCubeGrid> m_gridsToCheck = new MyDistributedUpdater<CachingList<MyCubeGrid>, MyCubeGrid>(100);

	private static float m_playerDistanceHysteresis = 0f;

	private static HashSet<long> m_entitiesInCenter = new HashSet<long>();

	private static bool m_worldHasPlanets;

	private int m_identityCheckIndex;

	private List<MyIdentity> m_allIdentities = new List<MyIdentity>();

	private int m_trashedGridsCount;

	private bool m_voxelTrash_StartFromBegining = true;

	private List<long> m_voxel_BaseIds = new List<long>();

	private int m_voxel_BaseCurrentIndex;

	private MyVoxelBase m_voxel_CurrentBase;

	private MyStorageBase m_voxel_CurrentStorage;

	private IEnumerator<KeyValuePair<Vector3I, MyTimeSpan>> m_voxel_CurrentAccessEnumerator;

	private KeyValuePair<Vector3I, MyTimeSpan>? m_voxel_CurrentChunk;

	private int m_voxel_Timer;

	private static int CONST_TIME_TO_AFK = 30;

	private static int CONST_VOXEL_WAIT_CYCLE = 600;

	private static int CONST_VOXEL_WAIT_CHUNK = 10;

	private static int FORAGEABLE_ITEM_CHECK_WAIT = 600;

	private bool m_isConsideredAfk;

	private TimeSpan m_afkTimer;

	private DateTime m_lastInputTime;

	private DateTime m_lastAfkUpdate;

	private bool m_afkTimerInitialized;

	private bool m_kicked;

	private double m_lastSecondsLeft = double.MaxValue;

	private MyHudNotification m_kickNotification;

	private TimeSpan m_stopGridsTimer;

	private static MySessionComponentTrash m_static;

	private List<MyEntity> m_entityQueryCache;

	private HashSet<ForageableItemInfo> m_forageableItemsToCheck = new HashSet<ForageableItemInfo>();

	private int m_forageableItemsCheckCountdown = FORAGEABLE_ITEM_CHECK_WAIT;

	private MyPlanetEnvironmentSessionComponent m_subscribedEnvComp;

	public Action<long> OnIdentityCleanUp;

	private static Dictionary<MyTrashRemovalFlags, MyStringId> m_names = new Dictionary<MyTrashRemovalFlags, MyStringId>
	{
		{
			MyTrashRemovalFlags.Fixed,
			MySpaceTexts.ScreenDebugAdminMenu_Stations
		},
		{
			MyTrashRemovalFlags.Stationary,
			MySpaceTexts.ScreenDebugAdminMenu_Stationary
		},
		{
			MyTrashRemovalFlags.Linear,
			MyCommonTexts.ScreenDebugAdminMenu_Linear
		},
		{
			MyTrashRemovalFlags.Accelerating,
			MyCommonTexts.ScreenDebugAdminMenu_Accelerating
		},
		{
			MyTrashRemovalFlags.Powered,
			MySpaceTexts.ScreenDebugAdminMenu_Powered
		},
		{
			MyTrashRemovalFlags.Controlled,
			MySpaceTexts.ScreenDebugAdminMenu_Controlled
		},
		{
			MyTrashRemovalFlags.WithProduction,
			MySpaceTexts.ScreenDebugAdminMenu_WithProduction
		},
		{
			MyTrashRemovalFlags.WithMedBay,
			MySpaceTexts.ScreenDebugAdminMenu_WithMedBay
		},
		{
			MyTrashRemovalFlags.RevertCloseToNPCGrids,
			MySpaceTexts.ScreenDebugAdminMenu_RevertCloseToNPCGrids
		},
		{
			MyTrashRemovalFlags.WithBlockCount,
			MyCommonTexts.ScreenDebugAdminMenu_WithBlockCount
		},
		{
			MyTrashRemovalFlags.DistanceFromPlayer,
			MyCommonTexts.ScreenDebugAdminMenu_DistanceFromPlayer
		},
		{
			MyTrashRemovalFlags.RevertMaterials,
			MyCommonTexts.ScreenDebugAdminMenu_RevertMaterials
		},
		{
			MyTrashRemovalFlags.RevertAsteroids,
			MyCommonTexts.ScreenDebugAdminMenu_RevertAsteroids
		},
		{
			MyTrashRemovalFlags.RevertWithFloatingsPresent,
			MyCommonTexts.ScreenDebugAdminMenu_RevertWithFloatingsPresent
		},
		{
			MyTrashRemovalFlags.RevertBoulders,
			MyCommonTexts.ScreenDebugAdminMenu_RevertBoulders
		}
	};

	private List<long> m_voxelIds = new List<long>();

	private int m_voxelBoulderIndex = -1;

	private bool m_clearBoulders = true;

	private MyVoxelBase m_boulderToRevert;

	public static float PlayerDistanceHysteresis => m_playerDistanceHysteresis;

	private MyTrashRemovalFlags TrashFlags
	{
		get
		{
			MyTrashRemovalFlags myTrashRemovalFlags = MySession.Static.Settings.TrashFlags;
			if (MySandboxGame.Static.MemoryState >= MySandboxGame.MemState.Low)
			{
				myTrashRemovalFlags |= MyTrashRemovalFlags.RevertAsteroids;
				myTrashRemovalFlags |= MyTrashRemovalFlags.RevertWithFloatingsPresent;
			}
			return myTrashRemovalFlags;
		}
	}

	public bool ClearBoulders
	{
		get
		{
			return m_clearBoulders;
		}
		set
		{
			if (m_clearBoulders != value)
			{
				m_clearBoulders = value;
			}
		}
	}

	public bool BoulderClearingInProgress { get; private set; }

	public override void LoadData()
	{
		m_static = this;
		if (!Sync.IsServer)
		{
			m_kickNotification = new MyHudNotification(MySpaceTexts.Trash_KickAFKWarning, 10000);
			return;
		}
		UpdateVoxelTrashRemoval();
		MyCampaignManager.OnActiveCampaignChanged += OnActiveCampaignChanged;
		MyEntities.OnEntityAdd += MyEntities_OnEntityAdd;
		MyEntities.OnEntityRemove += MyEntities_OnEntityRemove;
		MySession.Static.Players.IdentitiesChanged += Players_IdentitiesChanged;
		m_trashedGridsCount = 0;
		m_subscribedEnvComp = MySession.Static.GetComponent<MyPlanetEnvironmentSessionComponent>();
		if (m_subscribedEnvComp != null)
		{
			m_subscribedEnvComp.OnTrySpawnDisabledForagedObject += OnTrySpawnDisabledForagedObject;
		}
	}

	private void UpdateVoxelTrashRemoval()
	{
		if ((MyCampaignManager.Static.IsScenarioRunning || MyCampaignManager.Static.IsNewCampaignLevelLoading) && MyCampaignManager.Static.ActiveCampaign != null && MyCampaignManager.Static.ActiveCampaign.ForceDisableTrashRemoval)
		{
			MySession.Static.Settings.VoxelTrashRemovalEnabled = false;
		}
	}

	private void OnActiveCampaignChanged()
	{
		UpdateVoxelTrashRemoval();
	}

	protected override void UnloadData()
	{
		m_static = null;
		if (Sync.IsServer)
		{
			MyCampaignManager.OnActiveCampaignChanged -= OnActiveCampaignChanged;
			MyEntities.OnEntityAdd -= MyEntities_OnEntityAdd;
			MyEntities.OnEntityRemove -= MyEntities_OnEntityRemove;
			MySession.Static.Players.IdentitiesChanged -= Players_IdentitiesChanged;
			if (m_subscribedEnvComp != null)
			{
				m_subscribedEnvComp.OnTrySpawnDisabledForagedObject -= OnTrySpawnDisabledForagedObject;
				m_subscribedEnvComp = null;
			}
			m_trashedGridsCount = 0;
			m_entitiesInCenter.Clear();
			m_gridsToCheck.List.ClearImmediate();
			m_worldHasPlanets = false;
		}
	}

	public override void BeforeStart()
	{
		base.BeforeStart();
		m_stopGridsTimer = TimeSpan.FromMilliseconds(MySandboxGame.TotalGamePlayTimeInMilliseconds) + TimeSpan.FromMinutes(MySession.Static.Settings.StopGridsPeriodMin);
		m_worldHasPlanets = MyPlanets.GetPlanets().Count > 0;
		m_lastInputTime = DateTime.Now;
	}

	private void Players_IdentitiesChanged()
	{
		m_allIdentities = MySession.Static.Players.GetAllIdentities().ToList();
	}

	private void MyEntities_OnEntityAdd(MyEntity entity)
	{
		if (entity is MyCubeGrid)
		{
			m_gridsToCheck.List.Add(entity as MyCubeGrid);
		}
	}

	private void MyEntities_OnEntityRemove(MyEntity entity)
	{
		if (entity is MyCubeGrid myCubeGrid)
		{
			m_gridsToCheck.List.Remove(myCubeGrid);
			if (myCubeGrid.MarkedAsTrash)
			{
				m_trashedGridsCount--;
			}
		}
		else if (entity is MyForageableEntity { WasForaged: not false } myForageableEntity)
		{
			ForageableItemInfo item = new ForageableItemInfo(myForageableEntity.ItemId, myForageableEntity.SectorId, myForageableEntity.PlanetId, myForageableEntity.PositionComp.WorldAABB, myForageableEntity.PositionComp.WorldMatrixRef.Translation, MySession.Static.ElapsedPlayTime);
			m_forageableItemsToCheck.Add(item);
		}
	}

	public override void UpdateAfterSimulation()
	{
		if (MySession.Static.Ready && !m_kicked)
		{
			if (m_lastInputTime != default(DateTime) && MySession.Static.LocalHumanPlayer != null)
			{
				DateTime now = DateTime.Now;
				TimeSpan timeSpan = now - m_lastInputTime;
				if (timeSpan.TotalSeconds > (double)CONST_TIME_TO_AFK)
				{
					if (m_isConsideredAfk)
					{
						MySession.Static.LocalHumanPlayer.AfkTime += (float)(now - m_lastAfkUpdate).TotalSeconds;
					}
					else
					{
						MySession.Static.LocalHumanPlayer.AfkTime += (float)timeSpan.TotalSeconds;
					}
					m_isConsideredAfk = true;
					m_lastAfkUpdate = now;
				}
			}
			if (!Sync.IsServer)
			{
				if (MySession.Static.Settings.AFKTimeountMin <= 0)
				{
					return;
				}
				if (!m_afkTimerInitialized)
				{
					m_afkTimerInitialized = true;
					m_afkTimer = MySession.Static.ElapsedPlayTime + TimeSpan.FromMinutes(MySession.Static.Settings.AFKTimeountMin);
				}
				TimeSpan timeSpan2 = m_afkTimer - MySession.Static.ElapsedPlayTime;
				if (timeSpan2.TotalSeconds <= 60.0 && m_lastSecondsLeft > 60.0)
				{
					MyHud.Notifications.Add(m_kickNotification);
				}
				if (timeSpan2.Ticks <= 0)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => AFKKickRequest_Server);
					m_kicked = true;
				}
				m_lastSecondsLeft = timeSpan2.TotalSeconds;
				return;
			}
		}
		m_gridsToCheck.List.ApplyChanges();
		if (MySession.Static.Settings.TrashRemovalEnabled && (Sync.IsDedicated || !MySession.Static.IsCameraUserAnySpectator()))
		{
			bool trashFound = false;
			m_gridsToCheck.Update();
			m_gridsToCheck.Iterate((MyCubeGrid x) =>
			{
				if (x != null)
				{
					trashFound |= UpdateTrash(x);
				}
			});
			if (MySession.Static.Settings.OptimalGridCount > 0 && !trashFound)
			{
				if (m_gridsToCheck.List.Count - m_trashedGridsCount > MySession.Static.Settings.OptimalGridCount)
				{
					m_playerDistanceHysteresis--;
				}
				else if (m_gridsToCheck.List.Count - m_trashedGridsCount < MySession.Static.Settings.OptimalGridCount && m_playerDistanceHysteresis < 0f)
				{
					m_playerDistanceHysteresis++;
				}
				m_playerDistanceHysteresis = MathHelper.Clamp(m_playerDistanceHysteresis, 0f - MySession.Static.Settings.PlayerDistanceThreshold, 0f);
			}
			CheckIdentitiesTrash();
		}
		VoxelRevertor_Update();
		RevertForageableItems();
	}

	private void CheckIdentitiesTrash()
	{
		int index = -1;
		if (m_identityCheckIndex < m_allIdentities.Count)
		{
			index = m_identityCheckIndex++;
		}
		else
		{
			m_identityCheckIndex = 0;
		}
		CheckIdentity(index);
	}

	private void CheckIdentity(int index)
	{
		if (index >= m_allIdentities.Count || index < 0)
		{
			return;
		}
		MyIdentity myIdentity = m_allIdentities[index];
		if (MySession.Static.Players.TryGetPlayerId(myIdentity.IdentityId, out var result))
		{
			if (!MySession.Static.Players.TryGetPlayerById(result, out var _))
			{
				int num = (int)((float)(int)(DateTime.Now - myIdentity.LastLogoutTime).TotalSeconds / 60f);
				bool flag = false;
				if (MySession.Static.Settings.RemoveOldIdentitiesH > 0 && num >= MySession.Static.Settings.RemoveOldIdentitiesH * 60)
				{
					flag = TryRemoveAbandonedIdentity(myIdentity, result);
				}
				int playerCharacterRemovalThreshold = MySession.Static.Settings.PlayerCharacterRemovalThreshold;
				if (flag || (playerCharacterRemovalThreshold != 0 && num >= playerCharacterRemovalThreshold))
				{
					TryRemoveAbandonedCharacter(myIdentity);
				}
			}
		}
		else
		{
			CloseAbandonedRespawnShip(myIdentity);
		}
	}

	private void TryRemoveAbandonedCharacter(MyIdentity identity)
	{
		if (identity.Character != null)
		{
			if (RemoveCharacter(identity.Character))
			{
				CloseAbandonedRespawnShip(identity);
			}
		}
		else
		{
			CloseAbandonedRespawnShip(identity);
		}
		foreach (long savedCharacter in identity.SavedCharacters)
		{
			if (MyEntities.TryGetEntityById(savedCharacter, out MyCharacter entity, true) && (!entity.Closed || entity.MarkedForClose))
			{
				RemoveCharacter(entity);
			}
		}
	}

	private bool TryRemoveAbandonedIdentity(MyIdentity identity, MyPlayer.PlayerId playerId)
	{
		if (identity.BlockLimits.BlocksBuilt == 0)
		{
			TryRemoveAbandonedFaction(identity);
			MySession.Static.Players.RemoveIdentity(identity.IdentityId, playerId);
			m_allIdentities.Remove(identity);
			OnIdentityCleanUp.InvokeIfNotNull(identity.IdentityId);
			m_identityCheckIndex--;
			return true;
		}
		return false;
	}

	private void TryRemoveAbandonedFaction(MyIdentity identity)
	{
		MyFaction playerFaction = MySession.Static.Factions.GetPlayerFaction(identity.IdentityId);
		if (playerFaction != null)
		{
			MyFactionCollection.KickMember(playerFaction.FactionId, identity.IdentityId);
		}
	}

	public static void CloseAbandonedRespawnShip(MyIdentity identity)
	{
		if (MySession.Static.Settings.RespawnShipDelete)
		{
			CloseRespawnShip(identity);
		}
	}

	private static void CloseRespawnShip(MyIdentity identity)
	{
		if (identity.RespawnShips == null)
		{
			return;
		}
		foreach (long respawnShip in identity.RespawnShips)
		{
			if (!MyEntities.TryGetEntityById(respawnShip, out MyCubeGrid entity, false))
			{
				continue;
			}
			foreach (MySlimBlock block in entity.GetBlocks())
			{
				if (block.FatBlock is MyCockpit { Pilot: not null } myCockpit)
				{
					myCockpit.Use();
				}
			}
			MyLog.Default.Info($"CloseRespawnShip removed entity '{entity.Name}:{entity.DisplayName}' with entity id '{entity.EntityId}' Block Count: '{entity.BlockCounter}'");
			MyEntities.SendCloseRequest(entity);
		}
		identity.RespawnShips.Clear();
	}

	public static void CloseRespawnShip(MyPlayer player)
	{
		if (player.RespawnShip != null)
		{
			CloseRespawnShip(player.Identity);
		}
	}

	private bool RemoveCharacter(MyCharacter character)
	{
		if (character.UsingEntity is MyCryoChamber)
		{
			return false;
		}
		if (character.UsingEntity is MyCockpit)
		{
			(character.UsingEntity as MyCockpit).RemovePilot();
		}
		long playerIdentityId = character.GetPlayerIdentityId();
		MyLog.Default.Info($"Trash collector removed character '{playerIdentityId}' with entity id '{character.EntityId}'");
		character.Close();
		return true;
	}

	private bool UpdateTrash(MyCubeGrid grid)
	{
		if (grid == null)
		{
			return false;
		}
		if (MySession.Static == null)
		{
			return false;
		}
		if (grid.MarkedForClose)
		{
			return false;
		}
		if (!grid.InScene)
		{
			return false;
		}
		if (grid.MarkedAsTrash)
		{
			return false;
		}
		if (grid.IsPreview)
		{
			return false;
		}
		if (grid.Projector != null)
		{
			return false;
		}
		if (grid.IsGenerated)
		{
			return false;
		}
		if (!MySession.IsInsideWorld(grid.PositionComp.GetPosition()))
		{
			RemoveGrid(grid, isOutsideWorldLimits: true);
			return true;
		}
		if (MyEncounterGenerator.Static != null && MyEncounterGenerator.Static.IsEncounter(grid))
		{
			return false;
		}
		MyNeutralShipSpawner myNeutralShipSpawner = ((MySession.Static != null) ? MySession.Static.GetComponent<MyNeutralShipSpawner>() : null);
		if (myNeutralShipSpawner != null && myNeutralShipSpawner.IsEncounter(grid.EntityId))
		{
			return false;
		}
		if (grid.IsNpcSpawnedGrid && !IsClaimTimerRunning(grid))
		{
			return false;
		}
		if (m_worldHasPlanets && grid.PositionComp.GetPosition().LengthSquared() < 100.0 && !m_entitiesInCenter.Contains(grid.EntityId))
		{
			m_entitiesInCenter.Add(grid.EntityId);
			MyLog.Default.Info($"Trash cleaner reports that '{grid.Name}:{grid.DisplayName}' with entity id '{grid.EntityId}' Landed in the center of the UNIVERSE!'");
		}
		MyTrashRemovalFlags trashState = GetTrashState(grid);
		if (trashState == MyTrashRemovalFlags.None)
		{
			if (PlayerDistanceHysteresis == 0f)
			{
				RemoveGrid(grid);
			}
			else
			{
				grid.MarkAsTrash();
				m_trashedGridsCount++;
			}
			return true;
		}
		double num = m_stopGridsTimer.TotalMilliseconds - (double)MySandboxGame.TotalGamePlayTimeInMilliseconds;
		if (MySession.Static != null && MySession.Static.Settings.StopGridsPeriodMin > 0)
		{
			if (num > (double)(MySession.Static.Settings.StopGridsPeriodMin * 60 * 1000))
			{
				m_stopGridsTimer = TimeSpan.FromMilliseconds(MySandboxGame.TotalGamePlayTimeInMilliseconds) + TimeSpan.FromMinutes(MySession.Static.Settings.StopGridsPeriodMin);
			}
			if (!grid.IsStatic && grid.Physics != null && grid.Physics.IsMoving && !trashState.HasFlags(MyTrashRemovalFlags.DistanceFromPlayer) && num <= 0.0)
			{
				m_stopGridsTimer = TimeSpan.FromMilliseconds(MySandboxGame.TotalGamePlayTimeInMilliseconds) + TimeSpan.FromMinutes(MySession.Static.Settings.StopGridsPeriodMin);
				MyEntityList.ProceedEntityAction(grid, MyEntityList.EntityListAction.Stop);
			}
		}
		else if (num <= 0.0)
		{
			m_stopGridsTimer = TimeSpan.FromMilliseconds(MySandboxGame.TotalGamePlayTimeInMilliseconds);
		}
		return false;
	}

	private static bool IsClaimTimerRunning(MyCubeGrid grid)
	{
		return MySession.Static.NPCGridClaimSystem?.GetFramesElapsed(grid.EntityId).HasValue ?? false;
	}

	public static string GetName(MyTrashRemovalFlags flag)
	{
		if (m_names.TryGetValue(flag, out var value))
		{
			return MyTexts.GetString(value);
		}
		return MyEnum<MyTrashRemovalFlags>.GetName(flag);
	}

	private void VoxelRevertor_Update()
	{
		if (MySession.Static.Settings.VoxelTrashRemovalEnabled)
		{
			if (m_boulderToRevert != null)
			{
				MyPlanet.RevertBoulderServer(m_boulderToRevert);
				m_boulderToRevert = null;
			}
			BoulderReversion();
			VoxelReversion();
		}
	}

	private void VoxelReversion()
	{
		if (m_voxel_Timer >= 0)
		{
			m_voxel_Timer--;
			return;
		}
		if (m_voxelTrash_StartFromBegining)
		{
			m_voxelTrash_StartFromBegining = false;
			m_voxel_BaseIds.Clear();
			MySession.Static.VoxelMaps.GetAllIds(ref m_voxel_BaseIds);
			m_voxel_BaseCurrentIndex = -1;
			m_voxel_CurrentBase = null;
			m_voxel_CurrentStorage = null;
			m_voxel_CurrentAccessEnumerator = null;
		}
		if (!VoxelRevertor_AdvanceToNext())
		{
			m_voxelTrash_StartFromBegining = true;
		}
		else
		{
			if (!m_voxel_CurrentChunk.HasValue || !VoxelRevertor_CanRevertCurrent())
			{
				return;
			}
			if (m_voxel_CurrentBase.BoulderInfo.HasValue)
			{
				m_voxel_CurrentBase.Close();
				m_boulderToRevert = m_voxel_CurrentBase;
				return;
			}
			Vector3I pos = m_voxel_CurrentChunk.Value.Key;
			MyStorageDataTypeFlags flags = (((TrashFlags & MyTrashRemovalFlags.RevertMaterials) == 0) ? MyStorageDataTypeFlags.Content : MyStorageDataTypeFlags.ContentAndMaterial);
			MyVoxelBase currentBase = m_voxel_CurrentBase;
			MyStorageBase storage = m_voxel_CurrentStorage;
			bool isAsteroid = IsStorageAsteroid(m_voxel_CurrentStorage);
			bool placedByPlayer = currentBase.CreatedByUser;
			IMyGlobalEncounterComponent component;
			if (storage.DataProvider != null)
			{
				Parallel.Start(() =>
				{
					storage.AccessDelete(ref pos, flags, notify: false);
				}, () =>
				{
					storage.GetAccessRange(pos, out var min, out var max);
					storage.NotifyChanged(min, max, flags);
					MyMultiplayer.RaiseEvent(currentBase.RootVoxel, (MyVoxelBase x) => x.RevertVoxelAccess, pos, flags);
					if (isAsteroid)
					{
						currentBase.RevertProceduralAsteroidVoxelSettings();
						MyVoxelBase.StorageChanged OnStorageRangeChanged = null;
						OnStorageRangeChanged = (MyVoxelBase voxel, Vector3I minVoxelChanged, Vector3I maxVoxelChanged, MyStorageDataTypeFlags changedData) =>
						{
							voxel.Save = true;
							voxel.RangeChanged -= OnStorageRangeChanged;
						};
						currentBase.RangeChanged += OnStorageRangeChanged;
						if (!placedByPlayer && (!currentBase.IsSeedOpen.HasValue || !currentBase.IsSeedOpen.Value))
						{
							currentBase.Close();
						}
					}
					if (currentBase.IsGlobalEncounterAsteroid && !currentBase.Components.TryGet<IMyGlobalEncounterComponent>(out var _))
					{
						currentBase.Close();
					}
				});
			}
			else if (currentBase.IsGlobalEncounterAsteroid && !currentBase.Components.TryGet<IMyGlobalEncounterComponent>(out component))
			{
				currentBase.Close();
			}
		}
	}

	private void BoulderReversion()
	{
		if ((MySession.Static.Settings.TrashFlags & MyTrashRemovalFlags.RevertBoulders) != 0 && ClearBoulders && MySession.Static.ElapsedPlayTime.TotalMinutes > (double)MySession.Static.Settings.VoxelAgeThreshold && !BoulderClearingInProgress)
		{
			ClearBoulders = false;
			BoulderClearingInProgress = true;
			m_voxelBoulderIndex = -1;
		}
		if (!BoulderClearingInProgress)
		{
			return;
		}
		if (m_voxelBoulderIndex == -1)
		{
			MySession.Static.VoxelMaps.GetAllIds(ref m_voxelIds);
			if (m_voxelIds.Count <= 0)
			{
				BoulderClearingInProgress = false;
				return;
			}
			m_voxelBoulderIndex = 0;
		}
		while (m_voxelBoulderIndex < m_voxelIds.Count)
		{
			MyVoxelBase myVoxelBase = MyEntities.GetEntityById(m_voxelIds[m_voxelBoulderIndex]) as MyVoxelBase;
			m_voxelBoulderIndex++;
			if (CanRevertBoulder(myVoxelBase))
			{
				myVoxelBase.Close();
				m_boulderToRevert = myVoxelBase;
				break;
			}
		}
		if (m_voxelBoulderIndex >= m_voxelIds.Count)
		{
			m_voxelIds.Clear();
			m_voxelBoulderIndex = -1;
			BoulderClearingInProgress = false;
		}
	}

	private bool VoxelRevertor_CanRevertCurrent()
	{
		Vector3I coord = m_voxel_CurrentChunk.Value.Key;
		MyTimeSpan value = m_voxel_CurrentChunk.Value.Value;
		MyObjectBuilder_SessionSettings settings = MySession.Static.Settings;
		int num = settings.VoxelAgeThreshold;
		if (MySandboxGame.Static.MemoryState >= MySandboxGame.MemState.Low)
		{
			num /= 20;
		}
		if (MyTimeSpan.FromTicks(Stopwatch.GetTimestamp() - value.Ticks).Minutes < (double)num)
		{
			return false;
		}
		m_voxel_CurrentStorage.ConvertAccessCoordinates(ref coord, out var bb);
		Vector3D positionLeftBottomCorner = m_voxel_CurrentBase.PositionLeftBottomCorner;
		bb.Translate(positionLeftBottomCorner);
		if (m_voxel_CurrentBase.RootVoxel != m_voxel_CurrentBase)
		{
			bb.Translate(-positionLeftBottomCorner);
		}
		using (MyUtils.ReuseCollection(ref m_entityQueryCache))
		{
			float num2 = settings.VoxelGridDistanceThreshold;
			float num3 = settings.VoxelPlayerDistanceThreshold;
			if (MySandboxGame.Static.MemoryState >= MySandboxGame.MemState.Low)
			{
				num2 /= 10f;
				num3 /= 10f;
			}
			BoundingBoxD box = bb.GetInflated(Math.Max(num2, num3));
			MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, m_entityQueryCache);
			foreach (MyEntity item in m_entityQueryCache)
			{
				if (item is MyCubeGrid myCubeGrid)
				{
					bool flag = (settings.TrashFlags & MyTrashRemovalFlags.RevertCloseToNPCGrids) != 0 && IsGridNpc(myCubeGrid);
					double num4 = item.PositionComp.WorldAABB.DistanceSquared(ref bb);
					float num5 = (flag ? 1f : num2);
					if (num4 >= (double)(num5 * num5))
					{
						continue;
					}
					if (flag)
					{
						MyGridPhysics physics = myCubeGrid.Physics;
						if (physics == null || physics.IsStatic)
						{
							continue;
						}
						BoundingBoxD worldAABB = myCubeGrid.PositionComp.WorldAABB;
						MyVoxelCoordSystems.WorldPositionToVoxelCoord(positionLeftBottomCorner, ref worldAABB.Min, out var voxelCoord);
						MyVoxelCoordSystems.WorldPositionToVoxelCoord(positionLeftBottomCorner, ref worldAABB.Max, out var voxelCoord2);
						BoundingBoxI box2 = new BoundingBoxI(voxelCoord, voxelCoord2);
						if (!m_voxel_CurrentStorage.IsRangeModified(ref box2))
						{
							continue;
						}
					}
					return false;
				}
				if (item is MyCharacter)
				{
					if (bb.DistanceSquared(item.PositionComp.WorldMatrixRef.Translation) < (double)(num3 * num3))
					{
						return false;
					}
				}
				else if ((settings.TrashFlags & MyTrashRemovalFlags.RevertWithFloatingsPresent) == 0 && (item is MyFloatingObject || item is MyInventoryBagEntity))
				{
					Vector3D point = item.PositionComp.WorldMatrixRef.Translation;
					bb.Contains(ref point, out var result);
					if (result != ContainmentType.Disjoint)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private bool CanRevertBoulder(MyVoxelBase voxels)
	{
		MyObjectBuilder_SessionSettings settings = MySession.Static.Settings;
		if ((settings.TrashFlags & MyTrashRemovalFlags.RevertBoulders) == 0 || voxels == null || !voxels.BoulderInfo.HasValue || !voxels.Save)
		{
			return false;
		}
		BoundingBoxD other = voxels.PositionComp.WorldAABB;
		using (MyUtils.ReuseCollection(ref m_entityQueryCache))
		{
			float num = settings.VoxelGridDistanceThreshold;
			float num2 = settings.VoxelPlayerDistanceThreshold;
			if (MySandboxGame.Static.MemoryState >= MySandboxGame.MemState.Low)
			{
				num /= 10f;
				num2 /= 10f;
			}
			BoundingBoxD box = other.GetInflated(Math.Max(num, num2));
			MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, m_entityQueryCache);
			foreach (MyEntity item in m_entityQueryCache)
			{
				if (item is MyCubeGrid)
				{
					if (item.PositionComp.WorldAABB.DistanceSquared(ref other) < (double)(num * num))
					{
						return false;
					}
				}
				else if (item is MyCharacter)
				{
					if (other.DistanceSquared(item.PositionComp.WorldMatrixRef.Translation) < (double)(num2 * num2))
					{
						return false;
					}
				}
				else if ((settings.TrashFlags & MyTrashRemovalFlags.RevertWithFloatingsPresent) == 0 && (item is MyFloatingObject || item is MyInventoryBagEntity))
				{
					Vector3D point = item.PositionComp.WorldMatrixRef.Translation;
					other.Contains(ref point, out var result);
					if (result != ContainmentType.Disjoint)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private bool VoxelRevertor_AdvanceToNext()
	{
		try
		{
			while (true)
			{
				if (m_voxel_CurrentBase == null || m_voxel_CurrentStorage == null)
				{
					m_voxel_BaseCurrentIndex++;
					if (m_voxel_BaseCurrentIndex >= m_voxel_BaseIds.Count)
					{
						m_voxel_Timer = CONST_VOXEL_WAIT_CYCLE;
						return false;
					}
					MyVoxelBase myVoxelBase = MySession.Static.VoxelMaps.TryGetVoxelBaseById(m_voxel_BaseIds[m_voxel_BaseCurrentIndex]);
					if (!(myVoxelBase?.Storage is MyStorageBase myStorageBase) || !VoxelsAreSuitableForReversion(myVoxelBase, myStorageBase))
					{
						continue;
					}
					m_voxel_CurrentBase = myVoxelBase;
					m_voxel_CurrentStorage = myStorageBase;
					m_voxel_CurrentAccessEnumerator = null;
					m_voxel_CurrentChunk = null;
				}
				if (m_voxel_CurrentBase != null && m_voxel_CurrentStorage != null)
				{
					if (m_voxel_CurrentAccessEnumerator == null)
					{
						m_voxel_CurrentAccessEnumerator = m_voxel_CurrentStorage.AccessEnumerator;
					}
					if (m_voxel_CurrentAccessEnumerator.MoveNext())
					{
						break;
					}
					m_voxel_CurrentBase = null;
					m_voxel_CurrentStorage = null;
					m_voxel_CurrentChunk = null;
				}
			}
			m_voxel_CurrentChunk = m_voxel_CurrentAccessEnumerator.Current;
			m_voxel_Timer = CONST_VOXEL_WAIT_CHUNK;
			return true;
		}
		finally
		{
		}
	}

	private bool IsStorageAsteroid(MyStorageBase storage)
	{
		return storage.DataProvider is MyCompositeShapeProvider;
	}

	private bool VoxelsAreSuitableForReversion(MyVoxelBase vox, MyStorageBase storage)
	{
		bool flag = vox.BoulderInfo.HasValue && (TrashFlags & MyTrashRemovalFlags.RevertBoulders) != 0;
		if (vox.Closed || (storage.DataProvider == null && !flag && !vox.IsGlobalEncounterAsteroid))
		{
			return false;
		}
		if (vox.RootVoxel != vox)
		{
			return false;
		}
		_ = storage.DataProvider;
		if (IsStorageAsteroid(storage) && (TrashFlags & MyTrashRemovalFlags.RevertAsteroids) == 0)
		{
			return false;
		}
		if (vox.IsGlobalEncounterAsteroid && vox.Components.TryGet<IMyGlobalEncounterComponent>(out var _))
		{
			return false;
		}
		return true;
	}

	private void RevertForageableItems()
	{
		if (!MySession.Static.Settings.ResetForageableItems || --m_forageableItemsCheckCountdown > 0)
		{
			return;
		}
		m_forageableItemsCheckCountdown = FORAGEABLE_ITEM_CHECK_WAIT;
		List<ForageableItemInfo> list = new List<ForageableItemInfo>();
		foreach (ForageableItemInfo item in m_forageableItemsToCheck)
		{
			if (CanRevertForageableItem(item))
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => RevertForageableItem, item);
				list.Add(item);
			}
		}
		foreach (ForageableItemInfo item2 in list)
		{
			m_forageableItemsToCheck.Remove(item2);
		}
	}

	private bool CanRevertForageableItem(ForageableItemInfo itemInfo)
	{
		MyObjectBuilder_SessionSettings settings = MySession.Static.Settings;
		if (itemInfo.RemovedAt + TimeSpan.FromMinutes(settings.ResetForageableItemsTimeM) > MySession.Static.ElapsedPlayTime)
		{
			return false;
		}
		BoundingBoxD worldAABB = itemInfo.WorldAABB;
		using (MyUtils.ReuseCollection(ref m_entityQueryCache))
		{
			double num = Math.Pow(settings.ResetForageableItemsDistance, 2.0);
			BoundingBoxD box = worldAABB.GetInflated(settings.ResetForageableItemsDistance);
			MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, m_entityQueryCache);
			foreach (MyEntity item in m_entityQueryCache)
			{
				if (item is MyCharacter && worldAABB.DistanceSquared(item.PositionComp.WorldMatrixRef.Translation) < num)
				{
					return false;
				}
			}
		}
		BoundingSphereD sphere = new BoundingSphereD(itemInfo.WorldPosition, 1.0);
		return MySession.Static.VoxelMaps.GetOverlappingWithSphere(ref sphere) != null;
	}

	[Event(null, 1138)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	private static void RevertForageableItem(ForageableItemInfo item)
	{
		if (MyEntities.GetEntityById(item.PlanetID) is MyPlanet myPlanet)
		{
			myPlanet.Components.Get<MyPlanetEnvironmentComponent>()?.RevertItem(item.PlanetID, item.SectorID, item.ItemID);
		}
	}

	public static void RemoveGrid(MyCubeGrid grid, bool isOutsideWorldLimits = false)
	{
		MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group obj = MyCubeGridGroups.Static.Physical.GetGroup(grid);
		if (obj != null)
		{
			foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in obj.Nodes)
			{
				node.NodeData.DismountAllCockpits();
				node.NodeData.Close();
				if (isOutsideWorldLimits)
				{
					int valueOrDefault = node.NodeData.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_MedicalRoom));
					int valueOrDefault2 = node.NodeData.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_SurvivalKit));
					if (valueOrDefault > 0 || valueOrDefault2 > 0)
					{
						MyRespawnComponentBase.IsRespawnPointOutsideWorldLimits = true;
					}
				}
			}
		}
		MyLog.Default.Info($"Trash collector removed grid '{grid.Name}:{grid.DisplayName}' with entity id '{grid.EntityId}'");
		grid.Close();
		if (grid.BigOwners.Count > 0)
		{
			long identityId = grid.BigOwners[0];
			MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(identityId);
			if (MySession.Static.Players.TryGetPlayerId(identityId, out var result) && MySession.Static.Players.TryGetPlayerById(result, out var player) && !MySession.Static.Players.GetOnlinePlayers().Contains(player) && myIdentity != null && myIdentity.BlockLimits.BlocksBuilt == 0)
			{
				MySession.Static.Players.RemoveIdentity(identityId);
			}
		}
	}

	public MyTrashRemovalFlags GetTrashState(MyCubeGrid grid)
	{
		float metric;
		return GetTrashState(grid, out metric, checkGroup: true);
	}

	private MyTrashRemovalFlags GetTrashState(MyCubeGrid grid, out float metric, bool checkGroup = false)
	{
		metric = -1f;
		if ((float)grid.GridGeneralDamageModifier == 0f)
		{
			return MyTrashRemovalFlags.Indestructible;
		}
		float num = grid.GetOwnerLogoutTimeSeconds() / 3600f;
		if (num > 0f && MySession.Static.Settings.PlayerInactivityThreshold > 0f && num > MySession.Static.Settings.PlayerInactivityThreshold)
		{
			if (checkGroup)
			{
				float metric2 = 0f;
				return GetPhysicalGroupTrashState(grid, ref metric2);
			}
			return MyTrashRemovalFlags.None;
		}
		MyTrashRemovalFlags myTrashRemovalFlags = MyTrashRemovalFlags.None;
		if (IsCloseToPlayerOrCamera(grid, MySession.Static.Settings.PlayerDistanceThreshold + PlayerDistanceHysteresis))
		{
			metric = MySession.Static.Settings.PlayerDistanceThreshold;
			myTrashRemovalFlags = MyTrashRemovalFlags.DistanceFromPlayer;
		}
		if (PlayerDistanceHysteresis == 0f)
		{
			bool flag = false;
			bool flag2 = false;
			bool flag3 = true;
			if (grid.Physics == null)
			{
				return MyTrashRemovalFlags.Default | myTrashRemovalFlags;
			}
			flag3 = grid.Physics.AngularVelocity.AbsMax() < 0.05f && grid.Physics.LinearVelocity.AbsMax() < 0.05f;
			flag = !flag3 && (grid.Physics.AngularAcceleration.AbsMax() > 0.05f || grid.Physics.LinearAcceleration.AbsMax() > 0.05f);
			flag2 = !flag && !flag3;
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Stationary) & flag3)
			{
				return MyTrashRemovalFlags.Stationary | myTrashRemovalFlags;
			}
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Linear) & flag2)
			{
				return MyTrashRemovalFlags.Linear | myTrashRemovalFlags;
			}
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Accelerating) & flag)
			{
				return MyTrashRemovalFlags.Accelerating | myTrashRemovalFlags;
			}
		}
		HashSet<MySlimBlock> blocks = grid.GetBlocks();
		if (PlayerDistanceHysteresis == 0f)
		{
			if (blocks != null && blocks.Count >= MySession.Static.Settings.BlockCountThreshold)
			{
				metric = MySession.Static.Settings.BlockCountThreshold;
				return MyTrashRemovalFlags.WithBlockCount | myTrashRemovalFlags;
			}
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Fixed) && grid.IsStatic)
			{
				return MyTrashRemovalFlags.Fixed | myTrashRemovalFlags;
			}
			if (grid.GridSystems?.ResourceDistributor != null)
			{
				bool flag4 = grid.GridSystems.ResourceDistributor.ResourceStateByType(MyResourceDistributorComponent.ElectricityId) != MyResourceStateEnum.NoPower;
				if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Powered) & flag4)
				{
					bool flag5 = true;
					long piratesId = MyPirateAntennas.GetPiratesId();
					MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(piratesId);
					if (myIdentity != null && !myIdentity.BlockLimits.HasRemainingPCU && grid.BigOwners.Contains(piratesId) && grid.Save)
					{
						bool flag6 = false;
						foreach (long smallOwner in grid.SmallOwners)
						{
							if (!MySession.Static.Players.IdentityIsNpc(smallOwner))
							{
								flag6 = true;
								break;
							}
						}
						if (!flag6)
						{
							flag5 = false;
						}
					}
					if (flag5)
					{
						return MyTrashRemovalFlags.Powered | myTrashRemovalFlags;
					}
				}
			}
		}
		if (grid.GridSystems != null)
		{
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.Controlled) && grid.GridSystems.ControlSystem != null && grid.GridSystems.ControlSystem.IsControlled)
			{
				return MyTrashRemovalFlags.Controlled | myTrashRemovalFlags;
			}
			if (!TrashFlags.HasFlags(MyTrashRemovalFlags.WithProduction) && (grid.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_ProductionBlock)) > 0 || grid.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_Assembler)) > 0 || grid.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_Refinery)) > 0))
			{
				return MyTrashRemovalFlags.WithProduction | myTrashRemovalFlags;
			}
		}
		if (!TrashFlags.HasFlags(MyTrashRemovalFlags.WithMedBay))
		{
			int valueOrDefault = grid.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_MedicalRoom));
			int valueOrDefault2 = grid.BlocksCounters.GetValueOrDefault(typeof(MyObjectBuilder_SurvivalKit));
			if (valueOrDefault > 0 || valueOrDefault2 > 0)
			{
				return MyTrashRemovalFlags.WithMedBay;
			}
		}
		if (checkGroup && MyCubeGridGroups.Static.Physical != null)
		{
			myTrashRemovalFlags |= GetPhysicalGroupTrashState(grid, ref metric);
		}
		return myTrashRemovalFlags;
	}

	private MyTrashRemovalFlags GetPhysicalGroupTrashState(MyCubeGrid grid, ref float metric)
	{
		MyTrashRemovalFlags myTrashRemovalFlags = MyTrashRemovalFlags.None;
		MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group obj = MyCubeGridGroups.Static.Physical.GetGroup(grid);
		if (obj != null)
		{
			foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in obj.Nodes)
			{
				if (node.NodeData != null && node.NodeData.Physics != null && node.NodeData.Physics.Shape != null && node.NodeData != grid)
				{
					MyTrashRemovalFlags trashState = GetTrashState(node.NodeData, out metric);
					if (trashState != MyTrashRemovalFlags.None)
					{
						return trashState | myTrashRemovalFlags;
					}
				}
			}
		}
		return myTrashRemovalFlags;
	}

	public static bool IsCloseToPlayerOrCamera(MyEntity entity, float distanceThreshold)
	{
		Vector3D translation = entity.WorldMatrix.Translation;
		float num = distanceThreshold * distanceThreshold;
		if (Sync.Players.GetOnlinePlayers().Count > 0)
		{
			int num2 = 0;
			foreach (MyPlayer onlinePlayer in Sync.Players.GetOnlinePlayers())
			{
				IMyControllableEntity controlledEntity = onlinePlayer.Controller.ControlledEntity;
				if (controlledEntity != null)
				{
					num2++;
					if (Vector3D.DistanceSquared(controlledEntity.Entity.WorldMatrix.Translation, translation) < (double)num)
					{
						return true;
					}
				}
			}
			if (num2 > 0)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsGridNpc(MyCubeGrid grid)
	{
		if (grid.SmallOwners.Count == 0)
		{
			return false;
		}
		MyPlayerCollection players = MySession.Static.Players;
		foreach (long smallOwner in grid.SmallOwners)
		{
			if (!players.IdentityIsNpc(smallOwner))
			{
				return false;
			}
		}
		return true;
	}

	public void SetPlayerAFKTimeout(int min)
	{
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetPlayerAFKTimeout_Server, min);
	}

	[Event(null, 1440)]
	[Reliable]
	[Server(ValidationType.SpaceMasterOnly)]
	public static void SetPlayerAFKTimeout_Server(int min)
	{
		if (MySession.Static.Settings.AFKTimeountMin != min)
		{
			MyLog.Default.Info($"Trash AFK Timeount changed by {MyEventContext.Current.Sender} to {min}");
		}
		MySession.Static.Settings.AFKTimeountMin = min;
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetPlayerAFKTimeout_Broadcast, min);
	}

	[Event(null, 1454)]
	[Reliable]
	[Broadcast]
	public static void SetPlayerAFKTimeout_Broadcast(int min)
	{
		MySession.Static.Settings.AFKTimeountMin = min;
		if (!Sync.IsServer)
		{
			if (min > 0)
			{
				m_static.m_afkTimer = MySession.Static.ElapsedPlayTime + TimeSpan.FromMinutes(MySession.Static.Settings.AFKTimeountMin);
			}
			else
			{
				m_static.m_afkTimer = TimeSpan.MaxValue;
			}
		}
	}

	[Event(null, 1472)]
	[Reliable]
	[Server]
	private static void AFKKickRequest_Server()
	{
		MyMultiplayer.Static.KickClient(MyEventContext.Current.Sender.Value, kicked: true, add: false);
	}

	public override void HandleInput()
	{
		base.HandleInput();
		if (MyInput.Static.IsAnyKeyPress() || MyInput.Static.IsAnyNewMousePressed() || MyInput.Static.GetMouseX() != 0 || MyInput.Static.GetMouseY() != 0 || !MyInput.Static.IsJoystickIdle())
		{
			m_lastInputTime = DateTime.Now;
			m_isConsideredAfk = false;
		}
		if (!Sync.IsServer && MySession.Static.Settings.AFKTimeountMin > 0 && (MyInput.Static.IsAnyKeyPress() || MyInput.Static.IsAnyNewMousePressed() || MyInput.Static.GetMouseX() != 0 || MyInput.Static.GetMouseY() != 0 || !MyInput.Static.IsJoystickIdle()))
		{
			m_afkTimer = MySession.Static.ElapsedPlayTime + TimeSpan.FromMinutes(MySession.Static.Settings.AFKTimeountMin);
			MyHud.Notifications.Remove(m_kickNotification);
		}
	}

	private void OnTrySpawnDisabledForagedObject(int itemId, long sectorId, long planetId, BoundingBoxD worldAabb, Vector3D worldPos)
	{
		m_forageableItemsToCheck.Add(new ForageableItemInfo(itemId, sectorId, planetId, worldAabb, worldPos, MySession.Static.ElapsedPlayTime));
	}
}
