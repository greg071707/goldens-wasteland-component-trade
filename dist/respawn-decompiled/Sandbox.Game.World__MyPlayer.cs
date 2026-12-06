using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Character.Components;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.Models;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.GameServices;
using VRage.Groups;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace Sandbox.Game.World;

[StaticEventOwner]
public class MyPlayer : IMyPlayer
{
	[Serializable]
	public struct PlayerId : IComparable<PlayerId>
	{
		public class PlayerIdComparerType : IEqualityComparer<PlayerId>
		{
			public bool Equals(PlayerId left, PlayerId right)
			{
				return left == right;
			}

			public int GetHashCode(PlayerId playerId)
			{
				return playerId.GetHashCode();
			}
		}

		protected class Sandbox_Game_World_MyPlayer_003C_003EPlayerId_003C_003ESteamId_003C_003EAccessor : IMemberAccessor<PlayerId, ulong>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref PlayerId owner, in ulong value)
			{
				owner.SteamId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref PlayerId owner, out ulong value)
			{
				value = owner.SteamId;
			}
		}

		protected class Sandbox_Game_World_MyPlayer_003C_003EPlayerId_003C_003ESerialId_003C_003EAccessor : IMemberAccessor<PlayerId, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref PlayerId owner, in int value)
			{
				owner.SerialId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref PlayerId owner, out int value)
			{
				value = owner.SerialId;
			}
		}

		public ulong SteamId;

		public int SerialId;

		public static readonly PlayerIdComparerType Comparer = new PlayerIdComparerType();

		public bool IsValid => SteamId != 0;

		public PlayerId(ulong steamId)
			: this(steamId, 0)
		{
		}

		public PlayerId(ulong steamId, int serialId)
		{
			SteamId = steamId;
			SerialId = serialId;
		}

		public static bool operator ==(PlayerId a, PlayerId b)
		{
			if (a.SteamId == b.SteamId)
			{
				return a.SerialId == b.SerialId;
			}
			return false;
		}

		public static bool operator !=(PlayerId a, PlayerId b)
		{
			return !(a == b);
		}

		public override string ToString()
		{
			return SteamId + ":" + SerialId;
		}

		public override bool Equals(object obj)
		{
			if (obj is PlayerId)
			{
				return (PlayerId)obj == this;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return (SteamId.GetHashCode() * 571) ^ SerialId.GetHashCode();
		}

		public int CompareTo(PlayerId other)
		{
			if (SteamId < other.SteamId)
			{
				return -1;
			}
			if (SteamId > other.SteamId)
			{
				return 1;
			}
			if (SerialId < other.SerialId)
			{
				return -1;
			}
			if (SerialId > other.SerialId)
			{
				return 1;
			}
			return 0;
		}

		public static PlayerId operator ++(PlayerId id)
		{
			id.SerialId++;
			return id;
		}

		public static PlayerId operator --(PlayerId id)
		{
			id.SerialId--;
			return id;
		}
	}

	protected sealed class RequestMarketWatchItemsServer_003C_003EVRage_ObjectBuilders_SerializableDefinitionId_0023System_Boolean_0023System_Boolean : ICallSite<IMyEventOwner, SerializableDefinitionId, bool, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in SerializableDefinitionId filterItemId, in bool filterOrders, in bool includePlayersStores, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RequestMarketWatchItemsServer(filterItemId, filterOrders, includePlayersStores);
		}
	}

	protected sealed class ReceiveMarketWatchItemsClient_003C_003ESystem_Collections_Generic_List_00601_003CSandbox_Game_Entities_Blocks_MyMarketWatchItem_003E_0023System_Double_0023System_Boolean : ICallSite<IMyEventOwner, List<MyMarketWatchItem>, double, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in List<MyMarketWatchItem> filteredBestItems, in double lastEconomyTick, in bool throttled, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			ReceiveMarketWatchItemsClient(filteredBestItems, lastEconomyTick, throttled);
		}
	}

	public const int BUILD_COLOR_SLOTS_COUNT = 14;

	public static readonly int MARKET_WATCH_MAX_REQUESTS_PER_SECOND;

	public static readonly int MARKET_WATCH_PENALTY_TIME;

	private static readonly List<Vector3> m_buildColorDefaults;

	private bool m_isWildlifeAgent;

	private string m_platformIcon;

	private int m_lastTimeMarketWatchRequest;

	private int m_marketWatchRequestCount;

	public int LastBlueprintShareTime;

	private MyNetworkClient m_client;

	private MyIdentity m_identity;

	private int m_selectedBuildColorSlot;

	private string m_buildArmorSkin = string.Empty;

	private List<Vector3> m_buildColorHSVSlots = new List<Vector3>();

	public Dictionary<string, int> EmotesPlayed = new Dictionary<string, int>();

	public float TimeSpendMining;

	public double MaxDistanceFromSpawn;

	public float AfkTime;

	public bool DiedInCryo;

	public long TotalDamageTaken;

	private bool m_forceRealPlayer;

	private int m_leftFilterTypeIndex;

	private int m_rightFilterTypeIndex;

	private MyGuiControlRadioButtonStyleEnum m_leftFilter;

	private MyGuiControlRadioButtonStyleEnum m_rightFilter;

	public HashSet<long> Grids = new HashSet<long>();

	public List<long> CachedControllerId;

	private Action<List<MyMarketWatchItem>, double, bool> m_pendingMarketWatchItemsCallback;

	private static Dictionary<long, int> m_clusterBlocksByOwner;

	public static int SelectedColorSlot
	{
		get
		{
			if (MySession.Static.LocalHumanPlayer == null)
			{
				return 0;
			}
			return MySession.Static.LocalHumanPlayer.SelectedBuildColorSlot;
		}
	}

	public static Vector3 SelectedColor
	{
		get
		{
			if (MySession.Static.LocalHumanPlayer == null)
			{
				return m_buildColorDefaults[0];
			}
			return MySession.Static.LocalHumanPlayer.SelectedBuildColor;
		}
	}

	public static ListReader<Vector3> ColorSlots
	{
		get
		{
			if (MySession.Static.LocalHumanPlayer == null)
			{
				return new ListReader<Vector3>(m_buildColorDefaults);
			}
			return MySession.Static.LocalHumanPlayer.BuildColorSlots;
		}
	}

	public static ListReader<Vector3> DefaultBuildColorSlots => m_buildColorDefaults;

	public static string SelectedArmorSkin => MySession.Static.LocalHumanPlayer?.BuildArmorSkin ?? string.Empty;

	public List<ulong> EncounteredPCPlayersIDs { get; set; }

	public List<ulong> EncounteredXboxPlayersIDs { get; set; }

	public List<ulong> EncounteredPSPlayersIDs { get; set; }

	public string GameAcronym { get; set; }

	public bool IsWildlifeAgent
	{
		get
		{
			return m_isWildlifeAgent;
		}
		set
		{
			m_isWildlifeAgent = value;
		}
	}

	public string PlatformIcon
	{
		get
		{
			return m_platformIcon;
		}
		set
		{
			m_platformIcon = value;
		}
	}

	public MyNetworkClient Client => m_client;

	public MyIdentity Identity
	{
		get
		{
			return m_identity;
		}
		set
		{
			m_identity = value;
			if (IdentityChanged != null)
			{
				IdentityChanged(this, value);
			}
		}
	}

	public MyEntityController Controller { get; private set; }

	public string DisplayName { get; private set; }

	public string PlatformDisplayName { get; private set; }

	public int SelectedBuildColorSlot
	{
		get
		{
			return m_selectedBuildColorSlot;
		}
		set
		{
			m_selectedBuildColorSlot = MathHelper.Clamp(value, 0, m_buildColorHSVSlots.Count - 1);
			MySession.Static.InvokeLocalPlayerSkinOrColorChanged();
		}
	}

	public Vector3 SelectedBuildColor
	{
		get
		{
			return m_buildColorHSVSlots[m_selectedBuildColorSlot];
		}
		set
		{
			m_buildColorHSVSlots[m_selectedBuildColorSlot] = value;
			MySandboxGame.Config.LastUsedColor = value;
			MySandboxGame.Config.LastUsedColorIndex = m_selectedBuildColorSlot;
			MySandboxGame.Config.Save();
		}
	}

	public List<Vector3> BuildColorSlots
	{
		get
		{
			return m_buildColorHSVSlots;
		}
		set
		{
			SetBuildColorSlots(value);
		}
	}

	public string BuildArmorSkin
	{
		get
		{
			return m_buildArmorSkin;
		}
		set
		{
			m_buildArmorSkin = value;
			MySession.Static.InvokeLocalPlayerSkinOrColorChanged();
			MySandboxGame.Config.LastUsedSkin = value;
			MySandboxGame.Config.Save();
		}
	}

	public bool IsLocalPlayer => m_client == Sync.Clients.LocalClient;

	public bool IsRemotePlayer => m_client != Sync.Clients.LocalClient;

	public bool IsRealPlayer
	{
		get
		{
			if (!m_forceRealPlayer)
			{
				return Id.SerialId == 0;
			}
			return true;
		}
	}

	public bool IsBot => !IsRealPlayer;

	public int LeftFilterTypeIndex
	{
		get
		{
			return m_leftFilterTypeIndex;
		}
		set
		{
			m_leftFilterTypeIndex = value;
		}
	}

	public int RightFilterTypeIndex
	{
		get
		{
			return m_rightFilterTypeIndex;
		}
		set
		{
			m_rightFilterTypeIndex = value;
		}
	}

	public MyGuiControlRadioButtonStyleEnum LeftFilter
	{
		get
		{
			return m_leftFilter;
		}
		set
		{
			m_leftFilter = value;
		}
	}

	public MyGuiControlRadioButtonStyleEnum RightFilter
	{
		get
		{
			return m_rightFilter;
		}
		set
		{
			m_rightFilter = value;
		}
	}

	public bool IsImmortal
	{
		get
		{
			if (IsRealPlayer)
			{
				return Id.SerialId != 0;
			}
			return false;
		}
	}

	public MyCharacter Character => Identity.Character;

	public IEnumerable<MyCharacter> SavedCharacters
	{
		get
		{
			foreach (long savedCharacter in Identity.SavedCharacters)
			{
				if (MyEntities.TryGetEntityById(savedCharacter, out MyCharacter entity, false))
				{
					yield return entity;
				}
			}
		}
	}

	public PlayerId Id { get; protected set; }

	public List<long> RespawnShip
	{
		get
		{
			if (m_identity == null)
			{
				return null;
			}
			return m_identity.RespawnShips;
		}
	}

	IMyNetworkClient IMyPlayer.Client => Client;

	HashSet<long> IMyPlayer.Grids => Grids;

	IMyEntityController IMyPlayer.Controller => Controller;

	string IMyPlayer.DisplayName => DisplayName;

	ulong IMyPlayer.SteamUserId => Id.SteamId;

	IMyToolbar IMyPlayer.Toolbar => MySession.Static?.Toolbars?.TryGetPlayerToolbar(Id);

	IMyToolbar IMyPlayer.CharacterToolbar
	{
		get
		{
			if (MySession.Static == null || MySession.Static.LocalHumanPlayer != this)
			{
				return null;
			}
			return MyToolbarComponent.CharacterToolbar;
		}
	}

	IMyToolbar IMyPlayer.CurrentToolbar
	{
		get
		{
			if (MySession.Static == null || MySession.Static.LocalHumanPlayer != this)
			{
				return null;
			}
			return MyToolbarComponent.CurrentToolbar;
		}
	}

	long IMyPlayer.PlayerID => Identity.IdentityId;

	long IMyPlayer.IdentityId => Identity.IdentityId;

	bool IMyPlayer.IsAdmin => MySession.Static.IsUserAdmin(Id.SteamId);

	bool IMyPlayer.IsPromoted => MySession.Static.IsUserSpaceMaster(Id.SteamId);

	MyPromoteLevel IMyPlayer.PromoteLevel => MySession.Static.GetUserPromoteLevel(Id.SteamId);

	IMyCharacter IMyPlayer.Character => Character;

	Vector3 IMyPlayer.SelectedBuildColor
	{
		get
		{
			return SelectedBuildColor;
		}
		set
		{
			SelectedBuildColor = value;
		}
	}

	int IMyPlayer.SelectedBuildColorSlot
	{
		get
		{
			return SelectedBuildColorSlot;
		}
		set
		{
			SelectedBuildColorSlot = value;
		}
	}

	bool IMyPlayer.IsBot => IsBot;

	IMyIdentity IMyPlayer.Identity => Identity;

	ListReader<long> IMyPlayer.RespawnShip
	{
		get
		{
			if (m_identity == null)
			{
				return null;
			}
			return m_identity.RespawnShips;
		}
	}

	List<Vector3> IMyPlayer.BuildColorSlots
	{
		get
		{
			return BuildColorSlots;
		}
		set
		{
			BuildColorSlots = value;
		}
	}

	ListReader<Vector3> IMyPlayer.DefaultBuildColorSlots => DefaultBuildColorSlots;

	public event Action<MyPlayer, MyIdentity> IdentityChanged;

	event Action<IMyPlayer, IMyIdentity> IMyPlayer.IdentityChanged
	{
		add
		{
			IdentityChanged += GetDelegate(value);
		}
		remove
		{
			IdentityChanged -= GetDelegate(value);
		}
	}

	public void AddVisitedStation(long stationId)
	{
		Identity?.AddVisitedStation(stationId);
	}

	public void RequestMarketWatchItems(Action<List<MyMarketWatchItem>, double, bool> resultCallback, SerializableDefinitionId itemId, bool filterOrders, bool includePlayersStores)
	{
		if (resultCallback != null)
		{
			m_pendingMarketWatchItemsCallback = resultCallback;
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => RequestMarketWatchItemsServer, itemId, filterOrders, includePlayersStores);
		}
	}

	[Event(null, 347)]
	[Reliable]
	[Server]
	private static void RequestMarketWatchItemsServer(SerializableDefinitionId filterItemId, bool filterOrders, bool includePlayersStores)
	{
		if (!Sync.IsServer)
		{
			return;
		}
		List<MyMarketWatchItem> list = new List<MyMarketWatchItem>();
		double arg = 0.0;
		MySessionComponentEconomy component = MySession.Static.GetComponent<MySessionComponentEconomy>();
		if (component != null)
		{
			arg = component.LastEconomyTick;
		}
		long identityId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
		MyPlayer myPlayer = MySession.Static.Players.TryGetPlayer(identityId);
		if (myPlayer == null)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => ReceiveMarketWatchItemsClient, list, arg, arg4: false, MyEventContext.Current.Sender);
			return;
		}
		if (myPlayer.m_marketWatchRequestCount >= MARKET_WATCH_MAX_REQUESTS_PER_SECOND)
		{
			if (MySandboxGame.TotalGamePlayTimeInMilliseconds <= myPlayer.m_lastTimeMarketWatchRequest + MARKET_WATCH_PENALTY_TIME)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => ReceiveMarketWatchItemsClient, list, arg, arg4: true, MyEventContext.Current.Sender);
				return;
			}
			myPlayer.m_marketWatchRequestCount = 0;
		}
		if (myPlayer.m_lastTimeMarketWatchRequest + 1000 > MySandboxGame.TotalGamePlayTimeInMilliseconds)
		{
			myPlayer.m_marketWatchRequestCount++;
		}
		else
		{
			myPlayer.m_marketWatchRequestCount = 0;
		}
		myPlayer.m_lastTimeMarketWatchRequest = MySandboxGame.TotalGamePlayTimeInMilliseconds;
		GetFactionStationItems(filterItemId, filterOrders, myPlayer, component, list);
		if (includePlayersStores)
		{
			foreach (MyStoreBlock playersStoreBlock in component.GetPlayersStoreBlocks())
			{
				if (!playersStoreBlock.Searchable || playersStoreBlock.PlayerItems.Count == 0)
				{
					continue;
				}
				foreach (MyStoreItem playerItem in playersStoreBlock.PlayerItems)
				{
					MyStoreItem storeItem;
					if ((storeItem = playerItem) == null)
					{
						continue;
					}
					MyDefinitionId myDefinitionId = filterItemId;
					if (playerItem.Amount == 0 || !playerItem.Item.HasValue || (playerItem.Item.HasValue && playerItem.Item.Value != myDefinitionId))
					{
						continue;
					}
					bool flag = playerItem.StoreItemType == StoreItemTypes.Offer;
					bool flag2 = playerItem.StoreItemType == StoreItemTypes.Order;
					if (!(flag & filterOrders) && (!flag2 || filterOrders))
					{
						MyFaction playerFaction = MySession.Static.Factions.GetPlayerFaction(playersStoreBlock.OwnerId);
						string factionName = string.Empty;
						if (playerFaction != null)
						{
							factionName = playerFaction.Tag;
						}
						Vector3D position = playersStoreBlock.PositionComp.GetPosition();
						double distance = Vector3D.Distance(myPlayer.GetPosition(), position);
						MyMarketWatchItem item = new MyMarketWatchItem(storeItem, distance, position, playersStoreBlock.DisplayNameText, factionName, 1f, 1f);
						list.Add(item);
					}
				}
			}
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => ReceiveMarketWatchItemsClient, list, arg, arg4: false, MyEventContext.Current.Sender);
	}

	private static void GetFactionStationItems(MyDefinitionId filterItemId, bool filterOrders, MyPlayer player, MySessionComponentEconomy economyComponent, List<MyMarketWatchItem> storeItems)
	{
		if (player.Identity == null)
		{
			return;
		}
		foreach (long visitedStationId in player.Identity.VisitedStationIds)
		{
			IMyFactionStation stationByStationId = MySession.Static.Factions.GetStationByStationId(visitedStationId);
			if (stationByStationId == null)
			{
				continue;
			}
			double distance = Vector3D.Distance(player.GetPosition(), stationByStationId.Position);
			string name = stationByStationId.Name;
			IMyFaction myFaction = MySession.Static.Factions.TryGetFactionById(stationByStationId.FactionId);
			if (myFaction == null)
			{
				continue;
			}
			float orderBonus = 1f;
			float offerBonus = 1f;
			long playerId = MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value);
			Tuple<MyRelationsBetweenFactions, int> relationBetweenPlayerAndFaction = MySession.Static.Factions.GetRelationBetweenPlayerAndFaction(playerId, stationByStationId.FactionId);
			if (relationBetweenPlayerAndFaction.Item1 == MyRelationsBetweenFactions.Friends && economyComponent != null)
			{
				int item = relationBetweenPlayerAndFaction.Item2;
				offerBonus = economyComponent.GetOffersFriendlyBonus(item);
				orderBonus = economyComponent.GetOrdersFriendlyBonus(item);
			}
			string tag = myFaction.Tag;
			foreach (IMyStoreItem storeItem in stationByStationId.StoreItems)
			{
				if (!(storeItem is MyStoreItem myStoreItem) || storeItem.Amount == 0)
				{
					continue;
				}
				switch (storeItem.ItemType)
				{
				case ItemTypes.PhysicalItem:
					if (!storeItem.Item.HasValue || (storeItem.Item.HasValue && storeItem.Item.Value != filterItemId))
					{
						continue;
					}
					break;
				case ItemTypes.Oxygen:
					if (filterItemId != MyCharacterOxygenComponent.OxygenId)
					{
						continue;
					}
					break;
				case ItemTypes.Hydrogen:
					if (filterItemId != MyCharacterOxygenComponent.HydrogenId)
					{
						continue;
					}
					break;
				case ItemTypes.Gas:
				{
					MyGasProperties definition = null;
					if ((myStoreItem.Item.HasValue && !MyDefinitionManager.Static.TryGetGasPropertyDefinition(myStoreItem.Item.Value, out definition)) || definition.Id != filterItemId)
					{
						continue;
					}
					break;
				}
				case ItemTypes.Grid:
					continue;
				}
				bool flag = storeItem.StoreItemType == StoreItemTypes.Offer;
				bool flag2 = storeItem.StoreItemType == StoreItemTypes.Order;
				if (!(flag & filterOrders) && (!flag2 || filterOrders))
				{
					MyMarketWatchItem item2 = new MyMarketWatchItem(myStoreItem, distance, stationByStationId.Position, name, tag, offerBonus, orderBonus);
					storeItems.Add(item2);
				}
			}
		}
	}

	[Event(null, 546)]
	[Reliable]
	[Client]
	private static void ReceiveMarketWatchItemsClient(List<MyMarketWatchItem> filteredBestItems, double lastEconomyTick, bool throttled)
	{
		MyPlayer localHumanPlayer = MySession.Static.LocalHumanPlayer;
		if (localHumanPlayer != null)
		{
			Action<List<MyMarketWatchItem>, double, bool> pendingMarketWatchItemsCallback = localHumanPlayer.m_pendingMarketWatchItemsCallback;
			localHumanPlayer.m_pendingMarketWatchItemsCallback = null;
			pendingMarketWatchItemsCallback?.Invoke(filteredBestItems ?? new List<MyMarketWatchItem>(), lastEconomyTick, throttled);
		}
	}

	static MyPlayer()
	{
		MARKET_WATCH_MAX_REQUESTS_PER_SECOND = 1;
		MARKET_WATCH_PENALTY_TIME = 1000;
		m_buildColorDefaults = new List<Vector3>();
		InitDefaultColors();
	}

	public MyPlayer(MyNetworkClient client, PlayerId id)
	{
		m_client = client;
		Id = id;
		Controller = new MyEntityController(this);
		EncounteredPCPlayersIDs = new List<ulong>();
		EncounteredPSPlayersIDs = new List<ulong>();
		EncounteredXboxPlayersIDs = new List<ulong>();
		m_lastTimeMarketWatchRequest = MySandboxGame.TotalGamePlayTimeInMilliseconds;
	}

	public void GetColorPreviousCurrentNext(out Vector3 prev, out Vector3 cur, out Vector3 next)
	{
		prev = m_buildColorHSVSlots[(m_selectedBuildColorSlot + m_buildColorHSVSlots.Count - 1) % m_buildColorHSVSlots.Count];
		cur = m_buildColorHSVSlots[m_selectedBuildColorSlot];
		next = m_buildColorHSVSlots[(m_selectedBuildColorSlot + 1) % m_buildColorHSVSlots.Count];
	}

	public void Init(MyObjectBuilder_Player objectBuilder)
	{
		DisplayName = VRage.GameServices.PlatformIcon.TrimIcon(objectBuilder.DisplayName);
		PlatformDisplayName = objectBuilder.DisplayName;
		Identity = Sync.Players.TryGetIdentity(objectBuilder.IdentityId);
		m_forceRealPlayer = objectBuilder.ForceRealPlayer;
		m_isWildlifeAgent = objectBuilder.IsWildlifeAgent;
		m_platformIcon = objectBuilder.PlatformIcon;
		GameAcronym = (IsLocalPlayer ? MyPerGameSettings.BasicGameInfo.GameAcronym : objectBuilder.GameAcronym);
		m_buildArmorSkin = objectBuilder.BuildArmorSkin;
		m_selectedBuildColorSlot = objectBuilder.BuildColorSlot;
		if (m_buildColorHSVSlots.Count < 14)
		{
			int count = m_buildColorHSVSlots.Count;
			for (int i = 0; i < 14 - count; i++)
			{
				m_buildColorHSVSlots.Add(MyRenderComponentBase.OldBlackToHSV);
			}
		}
		if (objectBuilder.BuildColorSlots == null || objectBuilder.BuildColorSlots.Count == 0)
		{
			SetDefaultColors();
		}
		else if (objectBuilder.BuildColorSlots.Count == 14)
		{
			m_buildColorHSVSlots = objectBuilder.BuildColorSlots;
		}
		else if (objectBuilder.BuildColorSlots.Count > 14)
		{
			m_buildColorHSVSlots = new List<Vector3>(14);
			for (int j = 0; j < 14; j++)
			{
				m_buildColorHSVSlots.Add(objectBuilder.BuildColorSlots[j]);
			}
		}
		else
		{
			m_buildColorHSVSlots = objectBuilder.BuildColorSlots;
			for (int k = m_buildColorHSVSlots.Count - 1; k < 14; k++)
			{
				m_buildColorHSVSlots.Add(MyRenderComponentBase.OldBlackToHSV);
			}
		}
		Vector3? lastUsedColor = MySandboxGame.Config.LastUsedColor;
		Vector3 valueOrDefault = lastUsedColor.GetValueOrDefault();
		if (lastUsedColor.HasValue)
		{
			int lastUsedColorIndex = MySandboxGame.Config.LastUsedColorIndex;
			m_selectedBuildColorSlot = lastUsedColorIndex;
			m_buildColorHSVSlots[m_selectedBuildColorSlot] = valueOrDefault;
			SelectedBuildColor = valueOrDefault;
		}
		if (!string.IsNullOrEmpty(MySandboxGame.Config.LastUsedSkin))
		{
			BuildArmorSkin = MySandboxGame.Config.LastUsedSkin;
		}
		if (Sync.IsServer && Id.SerialId == 0)
		{
			if (MyCubeBuilder.AllPlayersColors == null)
			{
				MyCubeBuilder.AllPlayersColors = new Dictionary<PlayerId, List<Vector3>>();
			}
			if (!MyCubeBuilder.AllPlayersColors.ContainsKey(Id))
			{
				MyCubeBuilder.AllPlayersColors.Add(Id, m_buildColorHSVSlots);
			}
			else
			{
				MyCubeBuilder.AllPlayersColors.TryGetValue(Id, out m_buildColorHSVSlots);
			}
		}
	}

	public MyObjectBuilder_Player GetObjectBuilder()
	{
		MyObjectBuilder_Player myObjectBuilder_Player = new MyObjectBuilder_Player
		{
			DisplayName = PlatformDisplayName,
			IdentityId = Identity.IdentityId,
			Connected = true,
			ForceRealPlayer = m_forceRealPlayer
		};
		myObjectBuilder_Player.BuildArmorSkin = m_buildArmorSkin;
		myObjectBuilder_Player.BuildColorSlot = m_selectedBuildColorSlot;
		myObjectBuilder_Player.IsWildlifeAgent = m_isWildlifeAgent;
		myObjectBuilder_Player.PlatformIcon = (IsLocalPlayer ? MyGameService.Service.PlatformIcon.ToString() : PlatformIcon);
		myObjectBuilder_Player.GameAcronym = (IsLocalPlayer ? MyPerGameSettings.BasicGameInfo.GameAcronym : GameAcronym);
		if (!IsColorsSetToDefaults(m_buildColorHSVSlots))
		{
			myObjectBuilder_Player.BuildColorSlots = new List<Vector3>();
			foreach (Vector3 buildColorHSVSlot in m_buildColorHSVSlots)
			{
				myObjectBuilder_Player.BuildColorSlots.Add(buildColorHSVSlot);
			}
		}
		return myObjectBuilder_Player;
	}

	public static bool IsColorsSetToDefaults(List<Vector3> colors)
	{
		if (colors.Count != 14)
		{
			return false;
		}
		for (int i = 0; i < 14; i++)
		{
			if (colors[i] != m_buildColorDefaults[i])
			{
				return false;
			}
		}
		return true;
	}

	public void SetDefaultColors()
	{
		for (int i = 0; i < 14; i++)
		{
			m_buildColorHSVSlots[i] = m_buildColorDefaults[i];
		}
	}

	private static void InitDefaultColors()
	{
		if (m_buildColorDefaults.Count < 14)
		{
			int count = m_buildColorDefaults.Count;
			for (int i = 0; i < 14 - count; i++)
			{
				m_buildColorDefaults.Add(MyRenderComponentBase.OldBlackToHSV);
			}
		}
		m_buildColorDefaults[0] = MyRenderComponentBase.OldGrayToHSV;
		m_buildColorDefaults[1] = MyRenderComponentBase.OldRedToHSV;
		m_buildColorDefaults[2] = MyRenderComponentBase.OldGreenToHSV;
		m_buildColorDefaults[3] = MyRenderComponentBase.OldBlueToHSV;
		m_buildColorDefaults[4] = MyRenderComponentBase.OldYellowToHSV;
		m_buildColorDefaults[5] = MyRenderComponentBase.OldWhiteToHSV;
		m_buildColorDefaults[6] = MyRenderComponentBase.OldBlackToHSV;
		for (int j = 7; j < 14; j++)
		{
			m_buildColorDefaults[j] = m_buildColorDefaults[j - 7] + new Vector3(0f, 0.15f, 0.2f);
		}
	}

	public void ChangeOrSwitchToColor(Vector3 color)
	{
		for (int i = 0; i < 14; i++)
		{
			if (m_buildColorHSVSlots[i] == color)
			{
				m_selectedBuildColorSlot = i;
				return;
			}
		}
		SelectedBuildColor = color;
	}

	public void SetBuildColorSlots(List<Vector3> newColors)
	{
		for (int i = 0; i < 14; i++)
		{
			m_buildColorHSVSlots[i] = MyRenderComponentBase.OldBlackToHSV;
		}
		for (int j = 0; j < Math.Min(newColors.Count, 14); j++)
		{
			m_buildColorHSVSlots[j] = newColors[j];
		}
		if (MyCubeBuilder.AllPlayersColors != null && MyCubeBuilder.AllPlayersColors.Remove(Id))
		{
			MyCubeBuilder.AllPlayersColors.Add(Id, m_buildColorHSVSlots);
		}
	}

	public Vector3D GetPosition()
	{
		if (Controller.ControlledEntity != null && Controller.ControlledEntity.Entity != null)
		{
			return Controller.ControlledEntity.Entity.PositionComp.GetPosition();
		}
		return Vector3D.Zero;
	}

	public void SpawnAt(MatrixD worldMatrix, Vector3 velocity, MyEntity spawnedBy, MyBotDefinition botDefinition, bool findFreePlace = true, string modelName = null, Color? color = null)
	{
		if (!Sync.IsServer || Identity == null)
		{
			return;
		}
		MatrixD worldMatrix2 = worldMatrix;
		string displayPlatformName = Identity.DisplayPlatformName;
		string model = modelName ?? Identity.Model;
		Vector3? colorMask = (color.HasValue ? new Vector3?(color.Value.ToVector3()) : ((Vector3?)null));
		bool useInventory = Id.SerialId == 0;
		long identityId = Identity.IdentityId;
		MyCharacter myCharacter = MyCharacter.CreateCharacter(worldMatrix2, velocity, displayPlatformName, model, colorMask, botDefinition, findNearPos: false, AIMode: false, null, useInventory, identityId);
		if (findFreePlace)
		{
			float num = myCharacter.Render.GetModel().BoundingBox.Size.Length() / 2f;
			num *= 0.9f;
			Vector3 vector = worldMatrix.Up;
			vector.Normalize();
			Vector3 vector2 = vector * (num + 0.01f);
			MatrixD matrix = worldMatrix;
			matrix.Translation = worldMatrix.Translation + vector2;
			Vector3D? vector3D = MyEntities.FindFreePlace(ref matrix, matrix.GetDirectionVector(Base6Directions.Direction.Up), num, 200, 15, 0.2f);
			if (!vector3D.HasValue)
			{
				vector3D = MyEntities.FindFreePlace(ref matrix, matrix.GetDirectionVector(Base6Directions.Direction.Right), num, 200, 15, 0.2f);
				if (!vector3D.HasValue)
				{
					vector3D = MyEntities.FindFreePlace(worldMatrix.Translation + vector2, num, 200, 15, 0.2f);
				}
			}
			if (vector3D.HasValue)
			{
				worldMatrix.Translation = vector3D.Value - vector2;
				myCharacter.PositionComp.SetWorldMatrix(ref worldMatrix);
			}
		}
		Sync.Players.SetPlayerCharacter(this, myCharacter, spawnedBy);
		Sync.Players.RevivePlayer(this);
		MyInventory inventory;
		if (Sync.IsServer && (inventory = myCharacter.GetInventory()) != null)
		{
			inventory.IsWildlifeAgentInventory.Value = IsWildlifeAgent;
		}
	}

	public bool CanSpawnAt(MatrixD worldMatrix, Vector3 velocity, MyEntity spawnedBy, MyBotDefinition botDefinition, string modelName = null)
	{
		if (!Sync.IsServer || Identity == null)
		{
			return false;
		}
		float num = MyModels.GetModelOnlyData(modelName).BoundingBox.Size.Length() / 2f;
		num *= 0.9f;
		Vector3 vector = worldMatrix.Up;
		vector.Normalize();
		Vector3 vector2 = vector * (num + 0.01f);
		MatrixD matrix = worldMatrix;
		matrix.Translation = worldMatrix.Translation + vector2;
		Vector3D? vector3D = MyEntities.FindFreePlace(ref matrix, matrix.GetDirectionVector(Base6Directions.Direction.Up), num, 200, 15, 0.2f, allowSafezones: true);
		if (!vector3D.HasValue)
		{
			vector3D = MyEntities.FindFreePlace(ref matrix, matrix.GetDirectionVector(Base6Directions.Direction.Right), num, 200, 15, 0.2f, allowSafezones: true);
			if (!vector3D.HasValue)
			{
				vector3D = MyEntities.FindFreePlace(worldMatrix.Translation + vector2, num, 200, 15, 0.2f, null, allowSafezones: true);
			}
		}
		if (vector3D.HasValue)
		{
			return true;
		}
		return false;
	}

	public void SpawnIntoCharacter(MyCharacter character)
	{
		Sync.Players.SetPlayerCharacter(this, character, null);
		Sync.Players.RevivePlayer(this);
	}

	public static MyRelationsBetweenPlayerAndBlock GetRelationBetweenPlayers(long playerId1, long playerId2)
	{
		if (playerId1 == playerId2)
		{
			return MyRelationsBetweenPlayerAndBlock.Owner;
		}
		IMyFaction myFaction = MySession.Static.Factions.TryGetPlayerFaction(playerId1);
		IMyFaction myFaction2 = MySession.Static.Factions.TryGetPlayerFaction(playerId2);
		if (myFaction == null || myFaction2 == null)
		{
			return MyRelationsBetweenPlayerAndBlock.Enemies;
		}
		if (myFaction == myFaction2)
		{
			return MyRelationsBetweenPlayerAndBlock.FactionShare;
		}
		switch (MySession.Static.Factions.GetRelationBetweenFactions(myFaction.FactionId, myFaction2.FactionId).Item1)
		{
		case MyRelationsBetweenFactions.Neutral:
			return MyRelationsBetweenPlayerAndBlock.Neutral;
		case MyRelationsBetweenFactions.Allies:
		case MyRelationsBetweenFactions.Friends:
			return MyRelationsBetweenPlayerAndBlock.Friends;
		default:
			return MyRelationsBetweenPlayerAndBlock.Enemies;
		}
	}

	public static bool IsGridHostileToIdentity(MyCubeGrid grid, long identityId)
	{
		if (grid == null || grid.BigOwners == null || grid.BigOwners.Count == 0)
		{
			return false;
		}
		foreach (long bigOwner in grid.BigOwners)
		{
			if (GetRelationBetweenPlayers(identityId, bigOwner) == MyRelationsBetweenPlayerAndBlock.Enemies)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsGridClusterHostileToIdentity(MyCubeGrid grid, long identityId)
	{
		if (grid == null)
		{
			return false;
		}
		MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group obj = MyCubeGridGroups.Static.Physical.GetGroup(grid);
		if (obj == null)
		{
			return IsGridHostileToIdentity(grid, identityId);
		}
		using (MyUtils.ReuseCollection(ref m_clusterBlocksByOwner))
		{
			foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node node in obj.Nodes)
			{
				Dictionary<long, int> functionalBlocksByOwner = node.NodeData.FunctionalBlocksByOwner;
				if (functionalBlocksByOwner == null)
				{
					continue;
				}
				foreach (KeyValuePair<long, int> item in functionalBlocksByOwner)
				{
					m_clusterBlocksByOwner.TryGetValue(item.Key, out var value);
					m_clusterBlocksByOwner[item.Key] = value + item.Value;
				}
			}
			int num = 0;
			foreach (KeyValuePair<long, int> item2 in m_clusterBlocksByOwner)
			{
				if (item2.Value > num)
				{
					num = item2.Value;
				}
			}
			if (num == 0)
			{
				return false;
			}
			foreach (KeyValuePair<long, int> item3 in m_clusterBlocksByOwner)
			{
				if (item3.Value == num && GetRelationBetweenPlayers(identityId, item3.Key) == MyRelationsBetweenPlayerAndBlock.Enemies)
				{
					return true;
				}
			}
			return false;
		}
	}

	public MyRelationsBetweenPlayerAndBlock GetRelationTo(long playerId)
	{
		if (Identity == null)
		{
			return MyRelationsBetweenPlayerAndBlock.Enemies;
		}
		return GetRelationBetweenPlayers(Identity.IdentityId, playerId);
	}

	public static MyRelationsBetweenPlayers GetRelationsBetweenPlayers(long playerId1, long playerId2)
	{
		return MyIDModule.GetRelationPlayerPlayer(playerId1, playerId2);
	}

	public void RemoveGrid(long gridEntityId)
	{
		Grids.Remove(gridEntityId);
	}

	public void AddGrid(long gridEntityId)
	{
		Grids.Add(gridEntityId);
	}

	public static MyPlayer GetPlayerFromCharacter(MyCharacter character)
	{
		if (character == null)
		{
			return null;
		}
		if (character.ControllerInfo != null && character.ControllerInfo.Controller != null)
		{
			return character.ControllerInfo.Controller.Player;
		}
		return null;
	}

	public static MyPlayer GetPlayerFromWeapon(IMyGunBaseUser gunUser)
	{
		if (gunUser == null)
		{
			return null;
		}
		if (gunUser.Owner is MyCharacter character)
		{
			return GetPlayerFromCharacter(character);
		}
		return null;
	}

	public void ReleaseControls()
	{
		Controller.SaveCamera();
		if (Controller.ControlledEntity != null)
		{
			Controller.ControlledEntity.ControllerInfo.ReleaseControls();
		}
	}

	public void AcquireControls()
	{
		if (Controller.ControlledEntity != null)
		{
			Controller.ControlledEntity.ControllerInfo.AcquireControls();
		}
		Controller.SetCamera();
	}

	public void OnControlledEntityChanged(IMyControllableEntity oldEntity, IMyControllableEntity newEntity)
	{
		Character?.TargetLockingComp?.OnControlledEntityChanged(oldEntity, newEntity);
	}

	private Action<MyPlayer, MyIdentity> GetDelegate(Action<IMyPlayer, IMyIdentity> value)
	{
		return (Action<MyPlayer, MyIdentity>)Delegate.CreateDelegate(typeof(Action<MyPlayer, MyIdentity>), value.Target, value.Method);
	}

	MyRelationsBetweenPlayerAndBlock IMyPlayer.GetRelationTo(long playerId)
	{
		return GetRelationTo(playerId);
	}

	void IMyPlayer.RemoveGrid(long gridEntityId)
	{
		RemoveGrid(gridEntityId);
	}

	void IMyPlayer.AddGrid(long gridEntityId)
	{
		AddGrid(gridEntityId);
	}

	Vector3D IMyPlayer.GetPosition()
	{
		return GetPosition();
	}

	void IMyPlayer.ChangeOrSwitchToColor(Vector3 color)
	{
		ChangeOrSwitchToColor(color);
	}

	void IMyPlayer.SetDefaultColors()
	{
		SetDefaultColors();
	}

	void IMyPlayer.SpawnIntoCharacter(IMyCharacter character)
	{
		SpawnIntoCharacter((MyCharacter)character);
	}

	void IMyPlayer.SpawnAt(MatrixD worldMatrix, Vector3 velocity, IMyEntity spawnedBy, bool findFreePlace, string modelName, Color? color)
	{
		SpawnAt(worldMatrix, velocity, (MyEntity)spawnedBy, null, findFreePlace, modelName, color);
	}

	void IMyPlayer.SpawnAt(MatrixD worldMatrix, Vector3 velocity, IMyEntity spawnedBy)
	{
		SpawnAt(worldMatrix, velocity, (MyEntity)spawnedBy, null);
	}

	bool IMyPlayer.TryGetBalanceInfo(out long balance)
	{
		balance = 0L;
		if (MyBankingSystem.Static != null && MyBankingSystem.Static.TryGetAccountInfo(Identity.IdentityId, out var account))
		{
			balance = account.Balance;
			return true;
		}
		return false;
	}

	string IMyPlayer.GetBalanceShortString()
	{
		if (MyBankingSystem.Static == null)
		{
			return null;
		}
		return MyBankingSystem.Static.GetBalanceShortString(Identity.IdentityId);
	}

	void IMyPlayer.RequestChangeBalance(long amount)
	{
		if (MyBankingSystem.Static != null)
		{
			MyBankingSystem.ChangeBalance(Identity.IdentityId, amount);
		}
	}
}
