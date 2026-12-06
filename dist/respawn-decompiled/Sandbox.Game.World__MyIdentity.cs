using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.GUI;
using Sandbox.Game.Gui;
using VRage;
using VRage.Audio;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.GameServices;
using VRageMath;

namespace Sandbox.Game.World;

public class MyIdentity : IMyIdentity
{
	public class Friend
	{
		public virtual MyIdentity CreateNewIdentity(string name, string model = null, Vector3? colorMask = null)
		{
			return new MyIdentity(name, MyEntityIdentifier.ID_OBJECT_TYPE.IDENTITY, model, colorMask);
		}

		public virtual MyIdentity CreateNewIdentity(string name, long identityId, string model, Vector3? colorMask)
		{
			return new MyIdentity(name, identityId, model, colorMask);
		}

		public virtual MyIdentity CreateNewIdentity(MyObjectBuilder_Identity objectBuilder)
		{
			return new MyIdentity(objectBuilder);
		}
	}

	public class BuildPlanItem
	{
		public class Component
		{
			public MyComponentDefinition ComponentDefinition;

			public int Count;

			public Component Clone()
			{
				return new Component
				{
					ComponentDefinition = ComponentDefinition,
					Count = Count
				};
			}
		}

		public MyCubeBlockDefinition BlockDefinition;

		public bool IsInProgress;

		public List<Component> Components;

		public BuildPlanItem Clone()
		{
			BuildPlanItem buildPlanItem = new BuildPlanItem();
			buildPlanItem.Components = new List<Component>();
			buildPlanItem.IsInProgress = IsInProgress;
			buildPlanItem.BlockDefinition = BlockDefinition;
			foreach (Component component in Components)
			{
				buildPlanItem.Components.Add(component.Clone());
			}
			return buildPlanItem;
		}
	}

	private MyBlockLimits m_blockLimits;

	private static readonly Dictionary<string, short> EmptyBlockTypeLimitDictionary = new Dictionary<string, short>();

	private List<BuildPlanItem> m_buildPlanner = new List<BuildPlanItem>();

	private string m_displayPlatformName;

	public List<long> RespawnShips = new List<long>();

	public List<long> ActiveContracts = new List<long>();

	public List<long> VisitedStationIds = new List<long>();

	public long IdentityId { get; private set; }

	public string DisplayName { get; private set; }

	public string DisplayPlatformName
	{
		get
		{
			string text = m_displayPlatformName;
			if (MyPlatformGameSettings.REPLACE_PS_PLATFORM_ICON && text != null)
			{
				text = text.Replace('\ue031', '\ue030');
			}
			return text;
		}
		private set
		{
			m_displayPlatformName = value;
		}
	}

	public HashSet<ulong> BlockList { get; set; }

	public MyCharacter Character { get; private set; }

	public HashSet<long> SavedCharacters { get; private set; }

	public string Model { get; private set; }

	public Vector3? ColorMask { get; private set; }

	public bool IsDead { get; private set; }

	public Vector3D? LastDeathPosition { get; private set; }

	public TimeSpan LastRespawnTime { get; private set; }

	public bool FirstSpawnDone { get; private set; }

	public DateTime LastLoginTime { get; set; }

	public DateTime LastLogoutTime { get; set; }

	public bool IsGlobalEncounterSpawner { get; set; }

	public MyBlockLimits BlockLimits
	{
		get
		{
			if (MySession.Static.Players.IdentityIsNpc(IdentityId))
			{
				if (!IsGlobalEncounterSpawner)
				{
					return MySession.Static.NPCBlockLimits.Pirate;
				}
				return MySession.Static.NPCBlockLimits.GlobalEncounter;
			}
			switch (MySession.Static.BlockLimitsEnabled)
			{
			case MyBlockLimitsEnabledEnum.GLOBALLY:
				return MySession.Static.GlobalBlockLimits;
			case MyBlockLimitsEnabledEnum.PER_FACTION:
				if (MySession.Static.Factions.TryGetPlayerFaction(IdentityId) is MyFaction myFaction)
				{
					return myFaction.BlockLimits;
				}
				return MyBlockLimits.Empty;
			default:
				return m_blockLimits;
			}
		}
	}

	public IReadOnlyList<BuildPlanItem> BuildPlanner => m_buildPlanner;

	long IMyIdentity.PlayerId => IdentityId;

	long IMyIdentity.IdentityId => IdentityId;

	string IMyIdentity.DisplayName => DisplayName;

	string IMyIdentity.Model => Model;

	Vector3? IMyIdentity.ColorMask => ColorMask;

	bool IMyIdentity.IsDead => IsDead;

	public event Action<MyCharacter, MyCharacter> CharacterChanged;

	public event Action<MyFaction, MyFaction> FactionChanged;

	event Action<IMyCharacter, IMyCharacter> IMyIdentity.CharacterChanged
	{
		add
		{
			CharacterChanged += GetDelegate(value);
		}
		remove
		{
			CharacterChanged -= GetDelegate(value);
		}
	}

	public void AddVisitedStation(long stationId)
	{
		if (!VisitedStationIds.Contains(stationId))
		{
			VisitedStationIds.Add(stationId);
		}
	}

	private MyIdentity(string name, MyEntityIdentifier.ID_OBJECT_TYPE identityType, string model = null, Vector3? colorMask = null)
	{
		long num = MyEntityIdentifier.AllocateId(identityType, MyEntityIdentifier.ID_ALLOCATION_METHOD.SERIAL_START_WITH_1);
		if (MySession.Static != null && MySession.Static.Factions != null)
		{
			MySession.Static.Factions.GetPlayerFaction(num)?.KickMember(num, raiseChanged: false);
		}
		IdentityId = num;
		Init(name, IdentityId, model, colorMask);
	}

	private MyIdentity(string name, long identityId, string model, Vector3? colorMask)
	{
		identityId = MyEntityIdentifier.FixObsoleteIdentityType(identityId);
		Init(name, identityId, model, colorMask);
		MyEntityIdentifier.MarkIdUsed(identityId);
	}

	private MyIdentity(MyObjectBuilder_Identity objectBuilder)
	{
		Init(objectBuilder.DisplayName, MyEntityIdentifier.FixObsoleteIdentityType(objectBuilder.IdentityId), objectBuilder.Model, objectBuilder.ColorMask, objectBuilder.BlockLimitModifier, objectBuilder.TransferedPCUDelta, objectBuilder.LastLoginTime, objectBuilder.LastLogoutTime);
		MyEntityIdentifier.MarkIdUsed(IdentityId);
		if (objectBuilder.ColorMask.HasValue)
		{
			ColorMask = objectBuilder.ColorMask;
		}
		IsDead = true;
		MyEntities.TryGetEntityById(objectBuilder.CharacterEntityId, out var entity);
		if (entity is MyCharacter)
		{
			Character = entity as MyCharacter;
		}
		if (objectBuilder.SavedCharacters != null)
		{
			SavedCharacters = objectBuilder.SavedCharacters;
		}
		if (objectBuilder.RespawnShips != null)
		{
			RespawnShips = objectBuilder.RespawnShips;
		}
		if (objectBuilder.ActiveContracts != null)
		{
			ActiveContracts = objectBuilder.ActiveContracts;
		}
		if (objectBuilder.VisitedStationIds != null)
		{
			VisitedStationIds = objectBuilder.VisitedStationIds;
		}
		LastDeathPosition = objectBuilder.LastDeathPosition;
		IsGlobalEncounterSpawner = objectBuilder.IsGlobalEncounterSpawner;
	}

	public MyObjectBuilder_Identity GetObjectBuilder()
	{
		MyObjectBuilder_Identity myObjectBuilder_Identity = new MyObjectBuilder_Identity();
		myObjectBuilder_Identity.IdentityId = IdentityId;
		myObjectBuilder_Identity.DisplayName = m_displayPlatformName;
		myObjectBuilder_Identity.CharacterEntityId = ((Character == null) ? 0 : Character.EntityId);
		myObjectBuilder_Identity.Model = Model;
		myObjectBuilder_Identity.ColorMask = ColorMask;
		myObjectBuilder_Identity.BlockLimitModifier = BlockLimits.BlockLimitModifier;
		myObjectBuilder_Identity.TransferedPCUDelta = BlockLimits.TransferedDelta;
		myObjectBuilder_Identity.LastLoginTime = LastLoginTime;
		myObjectBuilder_Identity.LastLogoutTime = LastLogoutTime;
		myObjectBuilder_Identity.SavedCharacters = new HashSet<long>();
		foreach (long savedCharacter in SavedCharacters)
		{
			if (MyEntities.GetEntityById(savedCharacter) != null)
			{
				myObjectBuilder_Identity.SavedCharacters.Add(savedCharacter);
			}
		}
		myObjectBuilder_Identity.RespawnShips = RespawnShips;
		myObjectBuilder_Identity.LastDeathPosition = LastDeathPosition;
		myObjectBuilder_Identity.ActiveContracts = ActiveContracts;
		myObjectBuilder_Identity.IsGlobalEncounterSpawner = IsGlobalEncounterSpawner;
		myObjectBuilder_Identity.VisitedStationIds = VisitedStationIds;
		return myObjectBuilder_Identity;
	}

	private void Init(string name, long identityId, string model, Vector3? colormask, int blockLimitModifier = 0, int transferedPCUDelta = 0, DateTime? loginTime = null, DateTime? logoutTime = null)
	{
		name = Regex.Replace(name, "[\\u0000-\\u001F]", string.Empty);
		DisplayName = PlatformIcon.TrimIcon(name);
		DisplayPlatformName = name;
		IdentityId = identityId;
		IsDead = true;
		Model = model;
		ColorMask = colormask;
		m_blockLimits = new MyBlockLimits(GetInitialPCU(), blockLimitModifier, transferedPCUDelta);
		if (MySession.Static.Players.IdentityIsNpc(identityId))
		{
			LastLoginTime = DateTime.Now;
		}
		else
		{
			LastLoginTime = loginTime ?? DateTime.Now;
		}
		LastLogoutTime = logoutTime ?? DateTime.Now;
		SavedCharacters = new HashSet<long>();
	}

	public int GetInitialPCU()
	{
		return MyBlockLimits.GetInitialPCU(IdentityId);
	}

	public int GetMaxPCU()
	{
		return MyBlockLimits.GetMaxPCU(this);
	}

	public void SetColorMask(Vector3 color)
	{
		ColorMask = color;
	}

	public void ChangeCharacter(MyCharacter character)
	{
		MyCharacter character2 = Character;
		if (character2 != null)
		{
			character2.OnClosing -= OnCharacterClosing;
			character2.CharacterDied -= OnCharacterDied;
		}
		Character = character;
		if (character != null)
		{
			character.OnClosing += OnCharacterClosing;
			character.CharacterDied += OnCharacterDied;
			SaveModelAndColorFromCharacter();
			IsDead = character.IsDead;
			if (!SavedCharacters.Contains(character.EntityId))
			{
				SavedCharacters.Add(character.EntityId);
				character.OnClosing += OnSavedCharacterClosing;
			}
		}
		CharacterChanged.InvokeIfNotNull(character2, Character);
	}

	private void OnCharacterDied(MyCharacter character)
	{
		LastDeathPosition = character.PositionComp.GetPosition();
	}

	private void SaveModelAndColorFromCharacter()
	{
		Model = Character.ModelName;
		ColorMask = Character.ColorMask;
	}

	public void SetDead(bool dead)
	{
		IsDead = dead;
	}

	public void PerformFirstSpawn()
	{
		FirstSpawnDone = true;
	}

	public void LogRespawnTime()
	{
		LastRespawnTime = MySession.Static.ElapsedGameTime;
	}

	public void SetDisplayName(string name)
	{
		DisplayName = PlatformIcon.TrimIcon(name);
		DisplayPlatformName = name;
	}

	private void OnCharacterClosing(MyEntity character)
	{
		LastDeathPosition = character.PositionComp.GetPosition();
		Character.OnClosing -= OnCharacterClosing;
		Character.CharacterDied -= OnCharacterDied;
		Character = null;
	}

	private void OnSavedCharacterClosing(MyEntity character)
	{
		character.OnClosing -= OnSavedCharacterClosing;
		SavedCharacters.Remove(character.EntityId);
	}

	public void RaiseFactionChanged(MyFaction oldFaction, MyFaction newFaction)
	{
		FactionChanged.InvokeIfNotNull(oldFaction, newFaction);
	}

	internal bool AddToBuildPlanner(MyCubeBlockDefinition block, int index = -1, List<BuildPlanItem.Component> components = null)
	{
		if (m_buildPlanner.Count >= 8 && (index == -1 || index > 7))
		{
			MyHud.Notifications.Add(MyNotificationSingletons.BuildPlannerCapacityReached);
			MyGuiAudio.PlaySound(MyGuiSounds.HudUnable);
			return false;
		}
		BuildPlanItem buildPlanItem = new BuildPlanItem();
		buildPlanItem.BlockDefinition = block;
		buildPlanItem.IsInProgress = false;
		if (components == null)
		{
			buildPlanItem.Components = new List<BuildPlanItem.Component>();
			MyCubeBlockDefinition.Component[] components2 = block.Components;
			foreach (MyCubeBlockDefinition.Component component in components2)
			{
				BuildPlanItem.Component component2 = new BuildPlanItem.Component();
				component2.ComponentDefinition = component.Definition;
				component2.Count = component.Count;
				buildPlanItem.Components.Add(component2);
			}
		}
		else
		{
			buildPlanItem.Components = components;
			buildPlanItem.IsInProgress = true;
		}
		if (index == -1 || index >= m_buildPlanner.Count)
		{
			m_buildPlanner.Add(buildPlanItem);
		}
		else if (index >= 0 && index < m_buildPlanner.Count)
		{
			m_buildPlanner.RemoveAt(index);
			m_buildPlanner.Insert(index, buildPlanItem);
		}
		return true;
	}

	internal void RemoveAtBuildPlanner(int index)
	{
		if (index >= 0 && index < m_buildPlanner.Count)
		{
			m_buildPlanner.RemoveAt(index);
		}
	}

	internal void RemoveLastFromBuildPlanner()
	{
		if (m_buildPlanner.Count != 0)
		{
			m_buildPlanner.RemoveAt(m_buildPlanner.Count - 1);
		}
	}

	internal void CleanFinishedBuildPlanner()
	{
		m_buildPlanner.RemoveAll((BuildPlanItem x) => x.Components.Count == 0);
	}

	internal void LoadBuildPlanner(MyObjectBuilder_Character.BuildPlanItem[] buildPlanner)
	{
		m_buildPlanner = new List<BuildPlanItem>();
		for (int i = 0; i < buildPlanner.Length; i++)
		{
			MyObjectBuilder_Character.BuildPlanItem buildPlanItem = buildPlanner[i];
			BuildPlanItem buildPlanItem2 = new BuildPlanItem();
			buildPlanItem2.BlockDefinition = MyDefinitionManager.Static.GetCubeBlockDefinition(buildPlanItem.BlockId);
			buildPlanItem2.IsInProgress = buildPlanItem.IsInProgress;
			buildPlanItem2.Components = new List<BuildPlanItem.Component>();
			foreach (MyObjectBuilder_Character.ComponentItem component2 in buildPlanItem.Components)
			{
				BuildPlanItem.Component component = new BuildPlanItem.Component();
				component.ComponentDefinition = MyDefinitionManager.Static.GetComponentDefinition(component2.ComponentId);
				component.Count = component2.Count;
				buildPlanItem2.Components.Add(component);
			}
			m_buildPlanner.Add(buildPlanItem2);
		}
	}

	private Action<MyCharacter, MyCharacter> GetDelegate(Action<IMyCharacter, IMyCharacter> value)
	{
		return (Action<MyCharacter, MyCharacter>)Delegate.CreateDelegate(typeof(Action<MyCharacter, MyCharacter>), value.Target, value.Method);
	}
}
