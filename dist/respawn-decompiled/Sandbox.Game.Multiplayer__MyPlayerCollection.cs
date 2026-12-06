using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using ProtoBuf;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Platform;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Interfaces;
using VRage.Game.Models;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Serialization;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game.Multiplayer;

[StaticEventOwner]
public class MyPlayerCollection : MyIdentity.Friend, IMyPlayerCollection
{
	private class MyCameraControllerData
	{
		public MyCameraControllerEnum CameraType;

		public long EntityId;
	}

	[Serializable]
	[ProtoContract]
	public struct NewPlayerRequestParameters(ulong clientSteamId, int playerSerialId, string displayName, string characterModel, bool realPlayer = false, bool initialPlayer = false, bool isWildlifeEntity = false, string platformIcon = "", string gameAcronym = "")
	{
		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EClientSteamId_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, ulong>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in ulong value)
			{
				owner.ClientSteamId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out ulong value)
			{
				value = owner.ClientSteamId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EPlayerSerialId_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in int value)
			{
				owner.PlayerSerialId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out int value)
			{
				value = owner.PlayerSerialId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EDisplayName_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in string value)
			{
				owner.DisplayName = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out string value)
			{
				value = owner.DisplayName;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EPlatformIcon_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in string value)
			{
				owner.PlatformIcon = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out string value)
			{
				value = owner.PlatformIcon;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EGameAcronym_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in string value)
			{
				owner.GameAcronym = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out string value)
			{
				value = owner.GameAcronym;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003ECharacterModel_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in string value)
			{
				owner.CharacterModel = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out string value)
			{
				value = owner.CharacterModel;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003ERealPlayer_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in bool value)
			{
				owner.RealPlayer = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out bool value)
			{
				value = owner.RealPlayer;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EInitialPlayer_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in bool value)
			{
				owner.InitialPlayer = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out bool value)
			{
				value = owner.InitialPlayer;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EIsWildlifeEntity_003C_003EAccessor : IMemberAccessor<NewPlayerRequestParameters, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref NewPlayerRequestParameters owner, in bool value)
			{
				owner.IsWildlifeEntity = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref NewPlayerRequestParameters owner, out bool value)
			{
				value = owner.IsWildlifeEntity;
			}
		}

		private class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters_003C_003EActor : IActivator, IActivator<NewPlayerRequestParameters>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(NewPlayerRequestParameters);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed NewPlayerRequestParameters CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (NewPlayerRequestParameters)(object)default(NewPlayerRequestParameters);
			}

			NewPlayerRequestParameters IActivator<NewPlayerRequestParameters>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		public ulong ClientSteamId = clientSteamId;

		public int PlayerSerialId = playerSerialId;

		public string DisplayName = displayName;

		public string PlatformIcon = platformIcon;

		public string GameAcronym = gameAcronym;

		[Serialize(MyObjectFlags.DefaultZero)]
		public string CharacterModel = characterModel;

		public bool RealPlayer = realPlayer;

		public bool InitialPlayer = initialPlayer;

		public bool IsWildlifeEntity = isWildlifeEntity;
	}

	[Serializable]
	public struct RespawnMsg
	{
		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003EJoinGame_003C_003EAccessor : IMemberAccessor<RespawnMsg, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in bool value)
			{
				owner.JoinGame = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out bool value)
			{
				value = owner.JoinGame;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003ENewIdentity_003C_003EAccessor : IMemberAccessor<RespawnMsg, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in bool value)
			{
				owner.NewIdentity = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out bool value)
			{
				value = owner.NewIdentity;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003ERespawnEntityId_003C_003EAccessor : IMemberAccessor<RespawnMsg, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in long value)
			{
				owner.RespawnEntityId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out long value)
			{
				value = owner.RespawnEntityId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003ERespawnShipId_003C_003EAccessor : IMemberAccessor<RespawnMsg, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in string value)
			{
				owner.RespawnShipId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out string value)
			{
				value = owner.RespawnShipId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003EPlayerSerialId_003C_003EAccessor : IMemberAccessor<RespawnMsg, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in int value)
			{
				owner.PlayerSerialId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out int value)
			{
				value = owner.PlayerSerialId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003EModelName_003C_003EAccessor : IMemberAccessor<RespawnMsg, string>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in string value)
			{
				owner.ModelName = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out string value)
			{
				value = owner.ModelName;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg_003C_003EColor_003C_003EAccessor : IMemberAccessor<RespawnMsg, Color>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref RespawnMsg owner, in Color value)
			{
				owner.Color = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref RespawnMsg owner, out Color value)
			{
				value = owner.Color;
			}
		}

		public bool JoinGame;

		public bool NewIdentity;

		public long RespawnEntityId;

		[Serialize(MyObjectFlags.DefaultZero)]
		public string RespawnShipId;

		public int PlayerSerialId;

		[Serialize(MyObjectFlags.DefaultZero)]
		public string ModelName;

		public Color Color;
	}

	[ProtoContract]
	public struct AllPlayerData
	{
		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003EAllPlayerData_003C_003ESteamId_003C_003EAccessor : IMemberAccessor<AllPlayerData, ulong>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref AllPlayerData owner, in ulong value)
			{
				owner.SteamId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref AllPlayerData owner, out ulong value)
			{
				value = owner.SteamId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003EAllPlayerData_003C_003ESerialId_003C_003EAccessor : IMemberAccessor<AllPlayerData, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref AllPlayerData owner, in int value)
			{
				owner.SerialId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref AllPlayerData owner, out int value)
			{
				value = owner.SerialId;
			}
		}

		protected class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003EAllPlayerData_003C_003EPlayer_003C_003EAccessor : IMemberAccessor<AllPlayerData, MyObjectBuilder_Player>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref AllPlayerData owner, in MyObjectBuilder_Player value)
			{
				owner.Player = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref AllPlayerData owner, out MyObjectBuilder_Player value)
			{
				value = owner.Player;
			}
		}

		private class Sandbox_Game_Multiplayer_MyPlayerCollection_003C_003EAllPlayerData_003C_003EActor : IActivator, IActivator<AllPlayerData>
		{
			protected virtual sealed object CreateInstance()
			{
				return default(AllPlayerData);
			}

			object IActivator.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}

			protected virtual sealed AllPlayerData CreateInstance()
			{
				//IL_000f: Expected VT, but got Obj
				return (AllPlayerData)(object)default(AllPlayerData);
			}

			AllPlayerData IActivator<AllPlayerData>.CreateInstance()
			{
				//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
				return this.CreateInstance();
			}
		}

		[ProtoMember(1)]
		public ulong SteamId;

		[ProtoMember(4)]
		public int SerialId;

		[ProtoMember(7)]
		public MyObjectBuilder_Player Player;
	}

	public delegate void RespawnRequestedDelegate(ref RespawnMsg respawnMsg, MyNetworkClient client);

	protected sealed class OnControlChangedSuccess_003C_003ESystem_UInt64_0023System_Int32_0023System_Int64_0023System_Boolean : ICallSite<IMyEventOwner, ulong, int, long, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in long entityId, in bool justUpdateClientCache, in DBNull arg5, in DBNull arg6)
		{
			OnControlChangedSuccess(clientSteamId, playerSerialId, entityId, justUpdateClientCache);
		}
	}

	protected sealed class OnControlReleased_003C_003ESystem_Int64 : ICallSite<IMyEventOwner, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long entityId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnControlReleased(entityId);
		}
	}

	protected sealed class OnIdentityCreated_003C_003ESystem_Boolean_0023System_Int64_0023System_String : ICallSite<IMyEventOwner, bool, long, string, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in bool isNpc, in long identityId, in string displayName, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnIdentityCreated(isNpc, identityId, displayName);
		}
	}

	protected sealed class OnIdentityRemovedSuccess_003C_003ESystem_Int64_0023System_UInt64_0023System_Int32 : ICallSite<IMyEventOwner, long, ulong, int, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long identityId, in ulong steamId, in int serialId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnIdentityRemovedSuccess(identityId, steamId, serialId);
		}
	}

	protected sealed class OnPlayerIdentityChanged_003C_003ESystem_UInt64_0023System_Int32_0023System_Int64 : ICallSite<IMyEventOwner, ulong, int, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in long identityId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnPlayerIdentityChanged(clientSteamId, playerSerialId, identityId);
		}
	}

	protected sealed class OnRespawnRequestFailure_003C_003ESystem_Int32 : ICallSite<IMyEventOwner, int, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int playerSerialId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnRespawnRequestFailure(playerSerialId);
		}
	}

	protected sealed class OnSetPlayerDeadSuccess_003C_003ESystem_UInt64_0023System_Int32_0023System_Boolean_0023System_Boolean : ICallSite<IMyEventOwner, ulong, int, bool, bool, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in bool isDead, in bool resetIdentity, in DBNull arg5, in DBNull arg6)
		{
			OnSetPlayerDeadSuccess(clientSteamId, playerSerialId, isDead, resetIdentity);
		}
	}

	protected sealed class OnNewPlayerRequest_003C_003ESandbox_Game_Multiplayer_MyPlayerCollection_003C_003ENewPlayerRequestParameters : ICallSite<IMyEventOwner, NewPlayerRequestParameters, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in NewPlayerRequestParameters parameters, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnNewPlayerRequest(parameters);
		}
	}

	protected sealed class OnNewPlayerSuccess_003C_003ESystem_UInt64_0023System_Int32 : ICallSite<IMyEventOwner, ulong, int, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnNewPlayerSuccess(clientSteamId, playerSerialId);
		}
	}

	protected sealed class OnNewPlayerFailure_003C_003ESystem_UInt64_0023System_Int32 : ICallSite<IMyEventOwner, ulong, int, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnNewPlayerFailure(clientSteamId, playerSerialId);
		}
	}

	protected sealed class OnPlayerCreated_003C_003ESystem_UInt64_0023System_Int32_0023VRage_Game_MyObjectBuilder_Player : ICallSite<IMyEventOwner, ulong, int, MyObjectBuilder_Player, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in MyObjectBuilder_Player playerBuilder, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnPlayerCreated(clientSteamId, playerSerialId, playerBuilder);
		}
	}

	protected sealed class OnPlayerRemoved_003C_003ESystem_UInt64_0023System_Int32 : ICallSite<IMyEventOwner, ulong, int, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in ulong clientSteamId, in int playerSerialId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnPlayerRemoved(clientSteamId, playerSerialId);
		}
	}

	protected sealed class OnPlayerColorChangedRequest_003C_003ESystem_Int32_0023System_Int32_0023VRageMath_Vector3 : ICallSite<IMyEventOwner, int, int, Vector3, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int serialId, in int colorIndex, in Vector3 newColor, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnPlayerColorChangedRequest(serialId, colorIndex, newColor);
		}
	}

	protected sealed class OnPlayerColorsChangedRequest_003C_003ESystem_Int32_0023System_Collections_Generic_List_00601_003CVRageMath_Vector3_003E : ICallSite<IMyEventOwner, int, List<Vector3>, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int serialId, in List<Vector3> newColors, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnPlayerColorsChangedRequest(serialId, newColors);
		}
	}

	protected sealed class OnNpcIdentityRequest_003C_003E : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnNpcIdentityRequest();
		}
	}

	protected sealed class OnNpcIdentitySuccess_003C_003ESystem_Int64 : ICallSite<IMyEventOwner, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long identidyId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnNpcIdentitySuccess(identidyId);
		}
	}

	protected sealed class OnIdentityFirstSpawn_003C_003ESystem_Int64 : ICallSite<IMyEventOwner, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long identidyId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnIdentityFirstSpawn(identidyId);
		}
	}

	protected sealed class SetIdentityBlockTypesBuilt_003C_003ESandbox_Game_World_MyBlockLimits_003C_003EMyTypeLimitData : ICallSite<IMyEventOwner, MyBlockLimits.MyTypeLimitData, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in MyBlockLimits.MyTypeLimitData limits, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetIdentityBlockTypesBuilt(limits);
		}
	}

	protected sealed class SetIdentityGridBlocksBuilt_003C_003ESandbox_Game_World_MyBlockLimits_003C_003EMyGridLimitData_0023System_Int32_0023System_Int32_0023System_Int32_0023System_Int32 : ICallSite<IMyEventOwner, MyBlockLimits.MyGridLimitData, int, int, int, int, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in MyBlockLimits.MyGridLimitData limits, in int pcu, in int pcuBuilt, in int blocksBuilt, in int transferedDelta, in DBNull arg6)
		{
			SetIdentityGridBlocksBuilt(limits, pcu, pcuBuilt, blocksBuilt, transferedDelta);
		}
	}

	protected sealed class SetPCU_Client_003C_003ESystem_Int32_0023System_Int32 : ICallSite<IMyEventOwner, int, int, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in int pcu, in int transferedDelta, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetPCU_Client(pcu, transferedDelta);
		}
	}

	protected sealed class SetDampeningEntity_003C_003ESystem_Int64 : ICallSite<IMyEventOwner, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long controlledEntityId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetDampeningEntity(controlledEntityId);
		}
	}

	protected sealed class ShowDampeningToHostileGridDenied_003C_003E : ICallSite<IMyEventOwner, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			ShowDampeningToHostileGridDenied();
		}
	}

	protected sealed class ClearDampeningEntity_003C_003ESystem_Int64 : ICallSite<IMyEventOwner, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long controlledEntityId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			ClearDampeningEntity(controlledEntityId);
		}
	}

	protected sealed class SetDampeningEntityClient_003C_003ESystem_Int64_0023System_Int64 : ICallSite<IMyEventOwner, long, long, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in long controlledEntityId, in long dampeningEntityId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			SetDampeningEntityClient(controlledEntityId, dampeningEntityId);
		}
	}

	protected sealed class OnRespawnRequest_003C_003ESandbox_Game_Multiplayer_MyPlayerCollection_003C_003ERespawnMsg : ICallSite<IMyEventOwner, RespawnMsg, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner _003Cstatic_003E, in RespawnMsg msg, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			OnRespawnRequest(msg);
		}
	}

	private Dictionary<long, MyCameraControllerData> m_currentPlayerCameras = new Dictionary<long, MyCameraControllerData>();

	private readonly ConcurrentDictionary<MyPlayer.PlayerId, MyPlayer> m_players = new ConcurrentDictionary<MyPlayer.PlayerId, MyPlayer>(MyPlayer.PlayerId.Comparer);

	private List<MyPlayer> m_tmpRemovedPlayers = new List<MyPlayer>();

	private CachingDictionary<long, MyPlayer.PlayerId> m_controlledEntities = new CachingDictionary<long, MyPlayer.PlayerId>();

	private Dictionary<long, MyPlayer.PlayerId> m_previousControlledEntities = new Dictionary<long, MyPlayer.PlayerId>();

	private ConcurrentDictionary<long, MyIdentity> m_allIdentities = new ConcurrentDictionary<long, MyIdentity>();

	private readonly ConcurrentDictionary<MyPlayer.PlayerId, long> m_playerIdentityIds = new ConcurrentDictionary<MyPlayer.PlayerId, long>(MyPlayer.PlayerId.Comparer);

	private readonly Dictionary<long, MyPlayer.PlayerId> m_identityPlayerIds = new Dictionary<long, MyPlayer.PlayerId>();

	private HashSet<long> m_npcIdentities = new HashSet<long>();

	private List<EndpointId> m_tmpPlayersLinkedToBlockLimit = new List<EndpointId>();

	private Action<MyEntity> m_entityClosingHandler;

	private static Dictionary<long, MyPlayer.PlayerId> m_controlledEntitiesClientCache;

	public static Action<MyCharacter, MyDefinitionId> OnItemConsumed;

	private static long m_lastCreatedCharacter;

	public MyRespawnComponentBase RespawnComponent { get; set; }

	public DictionaryReader<long, MyPlayer.PlayerId> ControlledEntities => m_controlledEntities.Reader;

	long IMyPlayerCollection.Count => m_players.Count;

	public static event Action<ulong> OnRespawnRequestFailureEvent;

	public event Action<MyPlayer.PlayerId> NewPlayerRequestSucceeded;

	public event Action<int> NewPlayerRequestFailed;

	public event Action<int> LocalPlayerRemoved;

	public event Action<int> LocalPlayerLoaded;

	public event Action<string, Color> LocalRespawnRequested;

	public event Action<MyPlayer.PlayerId> PlayerRemoved;

	public event PlayerRequestDelegate PlayerRequesting;

	public event Action<bool, MyPlayer.PlayerId> PlayersChanged;

	public event Action<long> PlayerCharacterDied;

	public event Action IdentitiesChanged;

	public event Action<long> RealPlayerIdentityCreated;

	event Action<IMyCharacter, MyDefinitionId> IMyPlayerCollection.ItemConsumed
	{
		add
		{
			OnItemConsumed = (Action<MyCharacter, MyDefinitionId>)Delegate.Combine(OnItemConsumed, value);
		}
		remove
		{
			OnItemConsumed = (Action<MyCharacter, MyDefinitionId>)Delegate.Remove(OnItemConsumed, value);
		}
	}

	public MyPlayerCollection()
	{
		m_entityClosingHandler = EntityClosing;
		m_controlledEntitiesClientCache = ((!Sync.IsServer) ? new Dictionary<long, MyPlayer.PlayerId>() : null);
	}

	public void LoadIdentities(MyObjectBuilder_Checkpoint checkpoint, MyPlayer.PlayerId? savingPlayerId = null)
	{
		if (checkpoint.NonPlayerIdentities != null)
		{
			LoadNpcIdentities(checkpoint.NonPlayerIdentities);
		}
		if (checkpoint.AllPlayers.Count != 0)
		{
			LoadIdentitiesObsolete(checkpoint.AllPlayers, savingPlayerId);
		}
		else
		{
			LoadIdentities(checkpoint.Identities);
		}
	}

	private void LoadNpcIdentities(List<long> list)
	{
		foreach (long item in list)
		{
			MarkIdentityAsNPC(item);
		}
	}

	public List<MyObjectBuilder_Identity> SaveIdentities()
	{
		List<MyObjectBuilder_Identity> list = new List<MyObjectBuilder_Identity>();
		foreach (KeyValuePair<long, MyIdentity> allIdentity in m_allIdentities)
		{
			if (MySession.Static != null && MySession.Static.Players.TryGetPlayerId(allIdentity.Key, out var result) && MySession.Static.Players.GetPlayerById(result) != null)
			{
				allIdentity.Value.LastLogoutTime = DateTime.Now;
			}
			list.Add(allIdentity.Value.GetObjectBuilder());
		}
		return list;
	}

	public List<long> SaveNpcIdentities()
	{
		List<long> list = new List<long>();
		foreach (long npcIdentity in m_npcIdentities)
		{
			list.Add(npcIdentity);
		}
		return list;
	}

	public void LoadControlledEntities(SerializableDictionary<long, MyObjectBuilder_Checkpoint.PlayerId> controlledEntities, long controlledObject, MyPlayer.PlayerId? savingPlayerId = null)
	{
		if (controlledEntities == null)
		{
			return;
		}
		foreach (KeyValuePair<long, MyObjectBuilder_Checkpoint.PlayerId> item in controlledEntities.Dictionary)
		{
			MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(item.Value.GetClientId(), item.Value.SerialId);
			if (savingPlayerId.HasValue && playerId.SteamId == savingPlayerId.Value.SteamId)
			{
				playerId = new MyPlayer.PlayerId(Sync.MyId, playerId.SerialId);
			}
			MyPlayer playerById = Sync.Players.GetPlayerById(playerId);
			if (!Sync.IsServer)
			{
				m_controlledEntitiesClientCache[item.Key] = playerId;
			}
			if (playerById != null)
			{
				TryTakeControl(playerById, item.Key);
			}
			else
			{
				ClearControls(item.Key);
			}
		}
	}

	private void ClearControls(long controlledEntityId)
	{
		foreach (IMyEntity item in MyEntityController.GetControlChain(controlledEntityId))
		{
			if (item is Sandbox.Game.Entities.IMyControllableEntity myControllableEntity)
			{
				myControllableEntity.CleanControls();
			}
		}
	}

	private void TryTakeControl(MyPlayer player, long controlledEntityId)
	{
		MyEntities.TryGetEntityById(controlledEntityId, out var entity);
		if (entity != null)
		{
			if (entity is Sandbox.Game.Entities.IMyControllableEntity)
			{
				player.Controller.TakeControl(entity as Sandbox.Game.Entities.IMyControllableEntity);
				MyCharacter myCharacter = entity as MyCharacter;
				if (myCharacter == null && entity is IMyPilotable myPilotable)
				{
					myCharacter = myPilotable.Pilot;
				}
				if (myCharacter != null)
				{
					player.Identity.ChangeCharacter(myCharacter);
					myCharacter.SetPlayer(player, update: false);
				}
			}
			else
			{
				m_controlledEntities.Add(controlledEntityId, player.Id, immediate: true);
				if (Sync.IsServer)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, player.Id.SteamId, player.Id.SerialId, controlledEntityId, arg5: true);
				}
			}
			if (player.CachedControllerId != null)
			{
				player.CachedControllerId.Remove(controlledEntityId);
				if (player.CachedControllerId.Count == 0)
				{
					player.CachedControllerId = null;
				}
			}
		}
		else
		{
			if (player.CachedControllerId == null)
			{
				player.CachedControllerId = new List<long>();
			}
			player.CachedControllerId.Add(controlledEntityId);
		}
	}

	public SerializableDictionary<long, MyObjectBuilder_Checkpoint.PlayerId> SerializeControlledEntities()
	{
		SerializableDictionary<long, MyObjectBuilder_Checkpoint.PlayerId> serializableDictionary = new SerializableDictionary<long, MyObjectBuilder_Checkpoint.PlayerId>();
		foreach (KeyValuePair<long, MyPlayer.PlayerId> controlledEntity in m_controlledEntities)
		{
			MyObjectBuilder_Checkpoint.PlayerId value = new MyObjectBuilder_Checkpoint.PlayerId(controlledEntity.Value.SteamId, controlledEntity.Value.SerialId);
			serializableDictionary.Dictionary.Add(controlledEntity.Key, value);
		}
		return serializableDictionary;
	}

	private void ChangeDisplayNameOfPlayerAndIdentity(MyObjectBuilder_Player playerOb, string name)
	{
		playerOb.DisplayName = name;
		TryGetIdentity(playerOb.IdentityId)?.SetDisplayName(name);
	}

	public void LoadPlayers(List<AllPlayerData> allPlayersData)
	{
		if (allPlayersData == null)
		{
			return;
		}
		foreach (AllPlayerData allPlayersDatum in allPlayersData)
		{
			MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(allPlayersDatum.SteamId, allPlayersDatum.SerialId);
			LoadPlayerInternal(ref playerId, allPlayersDatum.Player);
		}
	}

	public void LoadConnectedPlayers(MyObjectBuilder_Checkpoint checkpoint, MyPlayer.PlayerId? savingPlayerId = null)
	{
		if (checkpoint.AllPlayers != null && checkpoint.AllPlayers.Count != 0)
		{
			foreach (MyObjectBuilder_Checkpoint.PlayerItem allPlayer in checkpoint.AllPlayers)
			{
				long playerId = allPlayer.PlayerId;
				MyObjectBuilder_Player playerOb = new MyObjectBuilder_Player
				{
					Connected = true,
					DisplayName = allPlayer.Name,
					IdentityId = playerId
				};
				MyPlayer.PlayerId playerId2 = new MyPlayer.PlayerId(allPlayer.SteamId, 0);
				if (savingPlayerId.HasValue)
				{
					MyPlayer.PlayerId value = playerId2;
					MyPlayer.PlayerId? playerId3 = savingPlayerId;
					if (value == playerId3)
					{
						playerId2 = new MyPlayer.PlayerId(Sync.MyId);
						ChangeDisplayNameOfPlayerAndIdentity(playerOb, MyGameService.UserName);
					}
				}
				LoadPlayerInternal(ref playerId2, playerOb, obsolete: true);
			}
		}
		else if (checkpoint.ConnectedPlayers != null && checkpoint.ConnectedPlayers.Dictionary.Count != 0)
		{
			foreach (KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player> item in checkpoint.ConnectedPlayers.Dictionary)
			{
				MyPlayer.PlayerId playerId4 = new MyPlayer.PlayerId(item.Key.GetClientId(), item.Key.SerialId);
				if (savingPlayerId.HasValue)
				{
					MyPlayer.PlayerId value = playerId4;
					MyPlayer.PlayerId? playerId3 = savingPlayerId;
					if (value == playerId3)
					{
						playerId4 = new MyPlayer.PlayerId(Sync.MyId);
						ChangeDisplayNameOfPlayerAndIdentity(item.Value, MyGameService.UserName);
					}
				}
				item.Value.Connected = true;
				LoadPlayerInternal(ref playerId4, item.Value);
			}
			foreach (KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, long> item2 in checkpoint.DisconnectedPlayers.Dictionary)
			{
				MyPlayer.PlayerId playerId5 = new MyPlayer.PlayerId(item2.Key.GetClientId(), item2.Key.SerialId);
				MyObjectBuilder_Player playerOb2 = new MyObjectBuilder_Player
				{
					Connected = false,
					IdentityId = item2.Value,
					DisplayName = null
				};
				if (savingPlayerId.HasValue)
				{
					MyPlayer.PlayerId value = playerId5;
					MyPlayer.PlayerId? playerId3 = savingPlayerId;
					if (value == playerId3)
					{
						playerId5 = new MyPlayer.PlayerId(Sync.MyId);
						ChangeDisplayNameOfPlayerAndIdentity(playerOb2, MyGameService.UserName);
					}
				}
				LoadPlayerInternal(ref playerId5, playerOb2);
			}
		}
		else if (checkpoint.AllPlayersData != null)
		{
			foreach (KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player> item3 in checkpoint.AllPlayersData.Dictionary)
			{
				MyPlayer.PlayerId playerId6 = new MyPlayer.PlayerId(item3.Key.GetClientId(), item3.Key.SerialId);
				if (savingPlayerId.HasValue && playerId6.SteamId == savingPlayerId.Value.SteamId)
				{
					playerId6 = new MyPlayer.PlayerId(Sync.MyId, playerId6.SerialId);
					if (playerId6.SerialId == 0)
					{
						ChangeDisplayNameOfPlayerAndIdentity(item3.Value, MyGameService.UserName);
					}
				}
				if (playerId6.SteamId == Sync.MyId && !item3.Value.IsWildlifeAgent)
				{
					ChangeDisplayNameOfPlayerAndIdentity(item3.Value, MyGameService.UserName);
				}
				LoadPlayerInternal(ref playerId6, item3.Value);
				MyPlayer value2 = null;
				if (m_players.TryGetValue(playerId6, out value2))
				{
					List<Vector3> value3 = null;
					if (checkpoint.AllPlayersColors != null && checkpoint.AllPlayersColors.Dictionary.TryGetValue(item3.Key, out value3))
					{
						value2.SetBuildColorSlots(value3);
					}
					else if (checkpoint.CharacterToolbar != null && checkpoint.CharacterToolbar.ColorMaskHSVList != null && checkpoint.CharacterToolbar.ColorMaskHSVList.Count > 0)
					{
						value2.SetBuildColorSlots(checkpoint.CharacterToolbar.ColorMaskHSVList);
					}
				}
			}
		}
		if (MyCubeBuilder.AllPlayersColors == null || checkpoint.AllPlayersColors == null)
		{
			return;
		}
		foreach (KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, List<Vector3>> item4 in checkpoint.AllPlayersColors.Dictionary)
		{
			MyPlayer.PlayerId key = new MyPlayer.PlayerId(item4.Key.GetClientId(), item4.Key.SerialId);
			if (!MyCubeBuilder.AllPlayersColors.ContainsKey(key))
			{
				MyCubeBuilder.AllPlayersColors.Add(key, item4.Value);
			}
		}
	}

	public void SavePlayers(MyObjectBuilder_Checkpoint checkpoint, Dictionary<ulong, AdminSettingsEnum> remoteAdminSettings, Dictionary<ulong, MyPromoteLevel> promoteLevels, HashSet<ulong> creativeTools)
	{
		checkpoint.ConnectedPlayers = new SerializableDictionary<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player>();
		checkpoint.DisconnectedPlayers = new SerializableDictionary<MyObjectBuilder_Checkpoint.PlayerId, long>();
		checkpoint.AllPlayersData = new SerializableDictionary<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player>();
		checkpoint.AllPlayersColors = new SerializableDictionary<MyObjectBuilder_Checkpoint.PlayerId, List<Vector3>>();
		foreach (MyPlayer value3 in m_players.Values)
		{
			MyObjectBuilder_Checkpoint.PlayerId key = new MyObjectBuilder_Checkpoint.PlayerId(value3.Id.SteamId, value3.Id.SerialId);
			MyObjectBuilder_Player objectBuilder = value3.GetObjectBuilder();
			checkpoint.AllPlayersData.Dictionary.Add(key, objectBuilder);
		}
		foreach (KeyValuePair<MyPlayer.PlayerId, long> playerIdentityId in m_playerIdentityIds)
		{
			if (!m_players.ContainsKey(playerIdentityId.Key))
			{
				MyObjectBuilder_Checkpoint.PlayerId key2 = new MyObjectBuilder_Checkpoint.PlayerId(playerIdentityId.Key.SteamId, playerIdentityId.Key.SerialId);
				MyIdentity myIdentity = TryGetIdentity(playerIdentityId.Value);
				MyObjectBuilder_Player myObjectBuilder_Player = new MyObjectBuilder_Player
				{
					DisplayName = myIdentity?.DisplayPlatformName,
					IdentityId = playerIdentityId.Value,
					Connected = false
				};
				if (MyCubeBuilder.AllPlayersColors != null)
				{
					MyCubeBuilder.AllPlayersColors.TryGetValue(playerIdentityId.Key, out myObjectBuilder_Player.BuildColorSlots);
				}
				checkpoint.AllPlayersData.Dictionary.Add(key2, myObjectBuilder_Player);
			}
		}
		foreach (KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player> item in checkpoint.AllPlayersData.Dictionary)
		{
			ulong clientId = item.Key.GetClientId();
			if (remoteAdminSettings.TryGetValue(clientId, out var value))
			{
				item.Value.RemoteAdminSettings = (int)value;
			}
			if (promoteLevels.TryGetValue(clientId, out var value2))
			{
				item.Value.PromoteLevel = value2;
			}
			item.Value.CreativeToolsEnabled = creativeTools.Contains(clientId);
		}
		if (MyCubeBuilder.AllPlayersColors == null)
		{
			return;
		}
		foreach (KeyValuePair<MyPlayer.PlayerId, List<Vector3>> allPlayersColor in MyCubeBuilder.AllPlayersColors)
		{
			if (!m_players.ContainsKey(allPlayersColor.Key) && !m_playerIdentityIds.ContainsKey(allPlayersColor.Key))
			{
				MyObjectBuilder_Checkpoint.PlayerId key3 = new MyObjectBuilder_Checkpoint.PlayerId(allPlayersColor.Key.SteamId, allPlayersColor.Key.SerialId);
				checkpoint.AllPlayersColors.Dictionary.Add(key3, allPlayersColor.Value);
			}
		}
	}

	public List<AllPlayerData> SavePlayers(Dictionary<ulong, AdminSettingsEnum> remoteAdminSettings, Dictionary<ulong, MyPromoteLevel> promoteLevels, HashSet<ulong> creativeTools)
	{
		List<AllPlayerData> list = new List<AllPlayerData>();
		foreach (MyPlayer value3 in m_players.Values)
		{
			AllPlayerData item = new AllPlayerData
			{
				SteamId = value3.Id.SteamId,
				SerialId = value3.Id.SerialId,
				Player = value3.GetObjectBuilder()
			};
			if (remoteAdminSettings.TryGetValue(value3.Id.SteamId, out var value))
			{
				item.Player.RemoteAdminSettings = (int)value;
			}
			if (promoteLevels.TryGetValue(value3.Id.SteamId, out var value2))
			{
				item.Player.PromoteLevel = value2;
			}
			item.Player.CreativeToolsEnabled = creativeTools.Contains(value3.Id.SteamId);
			list.Add(item);
		}
		return list;
	}

	private void RemovePlayerFromDictionary(MyPlayer.PlayerId playerId)
	{
		if (m_players.ContainsKey(playerId))
		{
			if (Sync.IsServer && MyVisualScriptLogicProvider.PlayerDisconnected != null)
			{
				MyVisualScriptLogicProvider.PlayerDisconnected(m_players[playerId].Identity.IdentityId);
			}
			m_players[playerId].Identity.LastLogoutTime = DateTime.Now;
		}
		m_players.Remove(playerId);
		OnPlayersChanged(added: false, playerId);
	}

	private void AddPlayer(MyPlayer.PlayerId playerId, MyPlayer newPlayer)
	{
		if (Sync.IsServer && MyVisualScriptLogicProvider.PlayerConnected != null)
		{
			MyVisualScriptLogicProvider.PlayerConnected(newPlayer.Identity.IdentityId);
		}
		newPlayer.Identity.LastLoginTime = DateTime.Now;
		newPlayer.Identity.BlockLimits.SetAllDirty();
		m_players.TryAdd(playerId, newPlayer);
		OnPlayersChanged(added: true, playerId);
		if (MySession.Static.LocalHumanPlayer == null || !newPlayer.IsRealPlayer || newPlayer.IsWildlifeAgent)
		{
			return;
		}
		string platformIcon = newPlayer.PlatformIcon;
		if (platformIcon == null || platformIcon.Length <= 0 || !(newPlayer.Id != MySession.Static.LocalHumanPlayer.Id))
		{
			return;
		}
		switch (newPlayer.PlatformIcon.ToCharArray()[0])
		{
		case '\ue032':
			if (!MySession.Static.LocalHumanPlayer.EncounteredXboxPlayersIDs.Contains(newPlayer.Id.SteamId))
			{
				MySession.Static.LocalHumanPlayer.EncounteredXboxPlayersIDs.Add(newPlayer.Id.SteamId);
			}
			break;
		case '\ue031':
			if (!MySession.Static.LocalHumanPlayer.EncounteredPSPlayersIDs.Contains(newPlayer.Id.SteamId))
			{
				MySession.Static.LocalHumanPlayer.EncounteredPSPlayersIDs.Add(newPlayer.Id.SteamId);
			}
			break;
		case '\ue030':
			if (!MySession.Static.LocalHumanPlayer.EncounteredPCPlayersIDs.Contains(newPlayer.Id.SteamId))
			{
				MySession.Static.LocalHumanPlayer.EncounteredPCPlayersIDs.Add(newPlayer.Id.SteamId);
			}
			break;
		}
	}

	public void RegisterEvents()
	{
		Sync.Clients.ClientRemoved += Multiplayer_ClientRemoved;
	}

	public void UnregisterEvents()
	{
		if (Sync.Clients != null)
		{
			Sync.Clients.ClientRemoved -= Multiplayer_ClientRemoved;
		}
	}

	private void OnPlayersChanged(bool added, MyPlayer.PlayerId playerId)
	{
		PlayersChanged?.Invoke(added, playerId);
	}

	public void ClearPlayers()
	{
		m_players.Clear();
		m_controlledEntities.Clear();
		m_playerIdentityIds.Clear();
		m_identityPlayerIds.Clear();
	}

	public static void ConvertIds(MyObjectBuilder_Checkpoint checkpoint, bool nowOffline)
	{
		ulong oldId;
		ulong steamId;
		if (nowOffline)
		{
			oldId = MyGameService.OnlineUserId;
			steamId = MyGameService.UserId;
		}
		else
		{
			oldId = MyGameService.UserId;
			steamId = MyGameService.OnlineUserId;
		}
		if (checkpoint.AllPlayersData != null)
		{
			KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player> keyValuePair = checkpoint.AllPlayersData.Dictionary.FirstOrDefault((KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, MyObjectBuilder_Player> pd) => pd.Key.GetClientId() == oldId);
			if (keyValuePair.Value != null)
			{
				checkpoint.AllPlayersData.Dictionary.Remove(keyValuePair.Key);
				checkpoint.AllPlayersData.Dictionary.Add(new MyObjectBuilder_Checkpoint.PlayerId(steamId, keyValuePair.Key.SerialId), keyValuePair.Value);
			}
		}
		if (checkpoint.AllPlayersColors != null)
		{
			KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, List<Vector3>> keyValuePair2 = checkpoint.AllPlayersColors.Dictionary.FirstOrDefault((KeyValuePair<MyObjectBuilder_Checkpoint.PlayerId, List<Vector3>> pd) => pd.Key.GetClientId() == oldId);
			if (keyValuePair2.Value != null)
			{
				checkpoint.AllPlayersColors.Dictionary.Remove(keyValuePair2.Key);
				checkpoint.AllPlayersColors.Dictionary.Add(new MyObjectBuilder_Checkpoint.PlayerId(steamId, keyValuePair2.Key.SerialId), keyValuePair2.Value);
			}
		}
		if (checkpoint.ControlledEntities == null)
		{
			return;
		}
		foreach (KeyValuePair<long, MyObjectBuilder_Checkpoint.PlayerId> item in checkpoint.ControlledEntities.Dictionary.ToList())
		{
			if (item.Value.GetClientId() == oldId)
			{
				checkpoint.ControlledEntities.Dictionary[item.Key] = new MyObjectBuilder_Checkpoint.PlayerId(steamId, item.Value.SerialId);
			}
		}
	}

	[Event(null, 722)]
	[Reliable]
	[Broadcast]
	private static void OnControlChangedSuccess(ulong clientSteamId, int playerSerialId, long entityId, bool justUpdateClientCache)
	{
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
		MyEntity entity = null;
		if (m_controlledEntitiesClientCache != null)
		{
			if (playerId.IsValid)
			{
				m_controlledEntitiesClientCache[entityId] = playerId;
			}
			else if (m_controlledEntitiesClientCache.ContainsKey(entityId))
			{
				m_controlledEntitiesClientCache.Remove(entityId);
			}
		}
		if (!justUpdateClientCache && MyEntities.TryGetEntityById(entityId, out entity))
		{
			Sync.Players.SetControlledEntityInternal(playerId, entity);
		}
	}

	public static void UpdateControl(MyEntity entity)
	{
		if (m_controlledEntitiesClientCache != null && m_controlledEntitiesClientCache.TryGetValue(entity.EntityId, out var value) && (!Sync.Players.m_controlledEntities.TryGetValue(entity.EntityId, out var value2) || !(value2 == value)))
		{
			Sync.Players.SetControlledEntityInternal(value, entity);
		}
	}

	[Event(null, 771)]
	[Reliable]
	[Server]
	[Broadcast]
	private static void OnControlReleased(long entityId)
	{
		if (!Sync.IsServer && m_controlledEntitiesClientCache != null && m_controlledEntitiesClientCache.ContainsKey(entityId))
		{
			m_controlledEntitiesClientCache.Remove(entityId);
		}
		if (MyEventContext.Current.IsLocallyInvoked)
		{
			return;
		}
		MyEntity entity = null;
		if (MyEntities.TryGetEntityById(entityId, out entity))
		{
			MyPlayer controllingPlayer = Sync.Players.GetControllingPlayer(entity);
			if ((!Sync.IsServer && Sync.ServerId == MyEventContext.Current.Sender.Value) || controllingPlayer.Id.SteamId == MyEventContext.Current.Sender.Value)
			{
				Sync.Players.RemoveControlledEntityInternal(entity);
			}
		}
	}

	[Event(null, 793)]
	[Reliable]
	[Broadcast]
	private static void OnIdentityCreated(bool isNpc, long identityId, string displayName)
	{
		if (isNpc)
		{
			Sync.Players.CreateNewNpcIdentity(displayName, identityId);
		}
		else
		{
			Sync.Players.CreateNewIdentity(displayName, identityId, null, null);
		}
	}

	[Event(null, 807)]
	[Reliable]
	[Broadcast]
	private static void OnIdentityRemovedSuccess(long identityId, ulong steamId, int serialId)
	{
		Sync.Players.RemoveIdentityInternal(identityId, new MyPlayer.PlayerId(steamId, serialId));
	}

	[Event(null, 813)]
	[Reliable]
	[Broadcast]
	private static void OnPlayerIdentityChanged(ulong clientSteamId, int playerSerialId, long identityId)
	{
		MyPlayer.PlayerId id = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
		MyPlayer playerById = Sync.Players.GetPlayerById(id);
		if (playerById != null)
		{
			MyIdentity value = null;
			Sync.Players.m_allIdentities.TryGetValue(identityId, out value);
			if (value != null)
			{
				playerById.Identity = value;
			}
		}
	}

	[Event(null, 830)]
	[Reliable]
	[Client]
	private static void OnRespawnRequestFailure(int playerSerialId)
	{
		if (playerSerialId == 0)
		{
			OnRespawnRequestFailureEvent.InvokeIfNotNull(Sync.MyId);
			RequestLocalRespawn();
		}
	}

	[Event(null, 842)]
	[Reliable]
	[Broadcast]
	private static void OnSetPlayerDeadSuccess(ulong clientSteamId, int playerSerialId, bool isDead, bool resetIdentity)
	{
		if (MyEventContext.Current.Sender.Value == Sync.ServerId)
		{
			Sync.Players.SetPlayerDeadInternal(clientSteamId, playerSerialId, isDead, resetIdentity);
		}
	}

	[Event(null, 854)]
	[Reliable]
	[Server]
	private static void OnNewPlayerRequest(NewPlayerRequestParameters parameters)
	{
		if (!MyEventContext.Current.IsLocallyInvoked && parameters.ClientSteamId != MyEventContext.Current.Sender.Value)
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
			return;
		}
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(parameters.ClientSteamId, parameters.PlayerSerialId);
		if (Sync.Players.m_players.ContainsKey(playerId))
		{
			return;
		}
		if (Sync.Players.PlayerRequesting != null)
		{
			PlayerRequestArgs playerRequestArgs = new PlayerRequestArgs(playerId);
			Sync.Players.PlayerRequesting(playerRequestArgs);
			if (playerRequestArgs.Cancel)
			{
				if (MyEventContext.Current.IsLocallyInvoked || parameters.IsWildlifeEntity)
				{
					OnNewPlayerFailure(parameters.ClientSteamId, parameters.PlayerSerialId);
					return;
				}
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnNewPlayerFailure, parameters.ClientSteamId, parameters.PlayerSerialId, MyEventContext.Current.Sender);
				return;
			}
		}
		MyIdentity myIdentity = Sync.Players.TryGetPlayerIdentity(playerId);
		bool flag = myIdentity == null;
		if (flag)
		{
			myIdentity = Sync.Players.RespawnComponent.CreateNewIdentity(parameters.DisplayName, playerId, parameters.CharacterModel, parameters.InitialPlayer);
		}
		MyPlayer myPlayer = Sync.Players.CreateNewPlayer(myIdentity, playerId, myIdentity.DisplayPlatformName, parameters.RealPlayer, parameters.InitialPlayer, flag, parameters.IsWildlifeEntity, parameters.PlatformIcon, parameters.GameAcronym);
		myPlayer.IsWildlifeAgent = parameters.IsWildlifeEntity;
		MySession.Static.Factions.CompatDefaultFactions(playerId);
		if (MyEventContext.Current.IsLocallyInvoked || parameters.IsWildlifeEntity)
		{
			OnNewPlayerSuccess(parameters.ClientSteamId, parameters.PlayerSerialId);
		}
		else
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnNewPlayerSuccess, parameters.ClientSteamId, parameters.PlayerSerialId, MyEventContext.Current.Sender);
		}
		if (!parameters.IsWildlifeEntity && !MyBankingSystem.Static.TryGetAccountInfo(myIdentity.IdentityId, out var _))
		{
			MyBankingSystem.Static.CreateAccount(myIdentity.IdentityId);
		}
		m_lastCreatedCharacter = ((myPlayer.Character != null) ? myPlayer.Character.EntityId : 0);
		if (flag && myPlayer.IsRealPlayer)
		{
			MySession.Static.Players.RealPlayerIdentityCreated.InvokeIfNotNull(myIdentity.IdentityId);
		}
	}

	[Event(null, 911)]
	[Reliable]
	[Client]
	private static void OnNewPlayerSuccess(ulong clientSteamId, int playerSerialId)
	{
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(Sync.MyId, 0);
		MyPlayer.PlayerId playerId2 = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
		if (playerId2 == playerId && (!MySession.Static.IsScenario || MySession.Static.OnlineMode == MyOnlineModeEnum.OFFLINE))
		{
			RequestLocalRespawn();
		}
		Sync.Players.NewPlayerRequestSucceeded?.Invoke(playerId2);
	}

	[Event(null, 927)]
	[Reliable]
	[Client]
	private static void OnNewPlayerFailure(ulong clientSteamId, int playerSerialId)
	{
		if (clientSteamId == Sync.MyId)
		{
			MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
			if (Sync.Players.NewPlayerRequestFailed != null)
			{
				Sync.Players.NewPlayerRequestFailed(playerId.SerialId);
			}
		}
	}

	public void OnInitialPlayerCreated(ulong clientSteamId, int playerSerialId, bool newIdentity, MyObjectBuilder_Player playerBuilder)
	{
		if (newIdentity)
		{
			OnIdentityCreated(isNpc: false, playerBuilder.IdentityId, playerBuilder.DisplayName);
		}
		OnPlayerCreated(clientSteamId, playerSerialId, playerBuilder);
		if (clientSteamId == Sync.MyId)
		{
			MyMultiplayer.Static.StartProcessingClientMessages();
		}
	}

	[Event(null, 954)]
	[Reliable]
	[Broadcast]
	private static void OnPlayerCreated(ulong clientSteamId, int playerSerialId, MyObjectBuilder_Player playerBuilder)
	{
		if (Sync.Players.TryGetIdentity(playerBuilder.IdentityId) == null)
		{
			return;
		}
		MyNetworkClient client = null;
		Sync.Clients.TryGetClient(clientSteamId, out client);
		if (client != null)
		{
			MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
			if (playerId.SteamId == Sync.ServerId || Sandbox.Engine.Platform.Game.IsDedicated)
			{
				MyLog.Default.WriteLine($"OnPlayerCreated - {playerId.SteamId}");
			}
			MySession.Static.PromotedUsers[playerId.SteamId] = playerBuilder.PromoteLevel;
			if (playerBuilder.CreativeToolsEnabled)
			{
				MySession.Static.CreativeTools.Add(playerId.SteamId);
			}
			else
			{
				MySession.Static.CreativeTools.Remove(playerId.SteamId);
			}
			Sync.Players.CreateNewPlayerInternal(client, playerId, playerBuilder);
		}
	}

	[Event(null, 980)]
	[Reliable]
	[Broadcast]
	private static void OnPlayerRemoved(ulong clientSteamId, int playerSerialId)
	{
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(clientSteamId, playerSerialId);
		if (clientSteamId == Sync.MyId)
		{
			Sync.Players.RaiseLocalPlayerRemoved(playerSerialId);
		}
		Sync.Players.RemovePlayerFromDictionary(playerId);
	}

	[Event(null, 992)]
	[Reliable]
	[Server]
	private static void OnPlayerColorChangedRequest(int serialId, int colorIndex, Vector3 newColor)
	{
		ulong steamId = ((!MyEventContext.Current.IsLocallyInvoked) ? MyEventContext.Current.Sender.Value : Sync.MyId);
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(steamId, serialId);
		MyPlayer playerById = Sync.Players.GetPlayerById(playerId);
		if (playerById == null)
		{
			if (MyCubeBuilder.AllPlayersColors.TryGetValue(playerId, out var value))
			{
				value[colorIndex] = newColor;
			}
		}
		else
		{
			playerById.SelectedBuildColorSlot = colorIndex;
			playerById.ChangeOrSwitchToColor(newColor);
		}
	}

	[Event(null, 1017)]
	[Reliable]
	[Server]
	private static void OnPlayerColorsChangedRequest(int serialId, [Serialize(MyObjectFlags.DefaultZero)] List<Vector3> newColors)
	{
		ulong steamId = ((!MyEventContext.Current.IsLocallyInvoked) ? MyEventContext.Current.Sender.Value : Sync.MyId);
		newColors = newColors ?? new List<Vector3>();
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(steamId, serialId);
		MyPlayer playerById = Sync.Players.GetPlayerById(playerId);
		if (playerById == null)
		{
			if (!MyCubeBuilder.AllPlayersColors.TryGetValue(playerId, out var value))
			{
				return;
			}
			value.Clear();
			{
				foreach (Vector3 newColor in newColors)
				{
					value.Add(newColor);
				}
				return;
			}
		}
		playerById.SetBuildColorSlots(newColors);
	}

	[Event(null, 1049)]
	[Reliable]
	[Server]
	private static void OnNpcIdentityRequest()
	{
		if (!MyEventContext.Current.IsLocallyInvoked && !MySession.Static.IsUserSpaceMaster(MyEventContext.Current.Sender.Value))
		{
			(MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
			return;
		}
		string name = "NPC " + MyRandom.Instance.Next(1000, 9999);
		MyIdentity myIdentity = Sync.Players.CreateNewNpcIdentity(name, 0L);
		if (myIdentity == null)
		{
			return;
		}
		long identityId = myIdentity.IdentityId;
		if (MyEventContext.Current.IsLocallyInvoked)
		{
			OnNpcIdentitySuccess(identityId);
			return;
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnNpcIdentitySuccess, identityId, MyEventContext.Current.Sender);
	}

	[Event(null, 1072)]
	[Reliable]
	[Client]
	private static void OnNpcIdentitySuccess(long identidyId)
	{
		MyIdentity myIdentity = Sync.Players.TryGetIdentity(identidyId);
		if (myIdentity != null)
		{
			MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionInfo), messageText: new StringBuilder().AppendFormat(MyTexts.GetString(MyCommonTexts.NPCIdentityAdded), myIdentity.DisplayPlatformName)));
		}
	}

	[Event(null, 1085)]
	[Reliable]
	[Broadcast]
	private static void OnIdentityFirstSpawn(long identidyId)
	{
		Sync.Players.TryGetIdentity(identidyId)?.PerformFirstSpawn();
	}

	[Event(null, 1095)]
	[Reliable]
	[Client]
	private static void SetIdentityBlockTypesBuilt(MyBlockLimits.MyTypeLimitData limits)
	{
		if (MySession.Static == null || MySession.Static.LocalHumanPlayer == null)
		{
			MyLog.Default.Error("Missing session or local player in SetIdentityBlockTypesBuilt");
			return;
		}
		MyIdentity identity = MySession.Static.LocalHumanPlayer.Identity;
		if (identity != null)
		{
			if (identity.BlockLimits == null)
			{
				MyLog.Default.Error("BlockLimits is null in SetIdentityBlockTypesBuilt");
			}
			else if (MyEventContext.Current.IsLocallyInvoked)
			{
				identity.BlockLimits.CallLimitsChanged();
			}
			else
			{
				identity.BlockLimits.SetTypeLimitsFromServer(limits);
			}
		}
	}

	[Event(null, 1122)]
	[Reliable]
	[Client]
	private static void SetIdentityGridBlocksBuilt(MyBlockLimits.MyGridLimitData limits, int pcu, int pcuBuilt, int blocksBuilt, int transferedDelta)
	{
		MyIdentity myIdentity = MySession.Static?.LocalHumanPlayer?.Identity;
		if (myIdentity != null)
		{
			if (MyEventContext.Current.IsLocallyInvoked)
			{
				myIdentity.BlockLimits?.CallLimitsChanged();
			}
			else
			{
				myIdentity.BlockLimits?.SetGridLimitsFromServer(limits, pcu, pcuBuilt, blocksBuilt, transferedDelta);
			}
		}
	}

	[Event(null, 1137)]
	[Reliable]
	[Client]
	private static void SetPCU_Client(int pcu, int transferedDelta)
	{
		MyIdentity identity = MySession.Static.LocalHumanPlayer.Identity;
		if (identity != null)
		{
			if (MyEventContext.Current.IsLocallyInvoked)
			{
				identity.BlockLimits.CallLimitsChanged();
			}
			else
			{
				identity.BlockLimits.SetPCUFromServer(pcu, transferedDelta);
			}
		}
	}

	public void RequestPlayerColorChanged(int playerSerialId, int colorIndex, Vector3 newColor)
	{
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnPlayerColorChangedRequest, playerSerialId, colorIndex, newColor);
	}

	public void RequestPlayerColorsChanged(int playerSerialId, List<Vector3> newColors)
	{
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnPlayerColorsChangedRequest, playerSerialId, newColors);
	}

	public long RequestNewPlayer(ulong steamId, int serialNumber, string playerName, string characterModel, bool realPlayer, bool initialPlayer, bool isWildlifeAgent = false)
	{
		m_lastCreatedCharacter = 0L;
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnNewPlayerRequest, new NewPlayerRequestParameters(steamId, serialNumber, playerName, characterModel, realPlayer, initialPlayer, isWildlifeAgent, MyGameService.Service.PlatformIcon.ToString(), MyPerGameSettings.BasicGameInfo.GameAcronym));
		return m_lastCreatedCharacter;
	}

	public void RequestNewNpcIdentity()
	{
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnNpcIdentityRequest);
	}

	public MyPlayer CreateNewPlayer(MyIdentity identity, MyNetworkClient steamClient, string playerName, bool realPlayer)
	{
		MyPlayer.PlayerId playerId = FindFreePlayerId(steamClient.SteamUserId);
		MyObjectBuilder_Player playerBuilder = new MyObjectBuilder_Player
		{
			DisplayName = playerName,
			IdentityId = identity.IdentityId
		};
		return CreateNewPlayerInternal(steamClient, playerId, playerBuilder);
	}

	public MyPlayer CreateNewPlayer(MyIdentity identity, MyPlayer.PlayerId id, string playerName, bool realPlayer, bool initialPlayer, bool newIdentity, bool isWildlifeAgent = false, string platformIcon = "", string gameAcronym = "")
	{
		Sync.Clients.TryGetClient(id.SteamId, out var client);
		if (client == null)
		{
			return null;
		}
		MySession.Static.RemoteAdminSettings.TryGetValue(id.SteamId, out var value);
		MyPromoteLevel userPromoteLevel = MySession.Static.GetUserPromoteLevel(id.SteamId);
		bool creativeToolsEnabled = MySession.Static.CreativeToolsEnabled(id.SteamId);
		MyObjectBuilder_Player playerBuilder = new MyObjectBuilder_Player
		{
			DisplayName = playerName,
			IdentityId = identity.IdentityId,
			ForceRealPlayer = realPlayer,
			PromoteLevel = userPromoteLevel,
			CreativeToolsEnabled = creativeToolsEnabled,
			RemoteAdminSettings = (int)value,
			IsWildlifeAgent = isWildlifeAgent,
			PlatformIcon = platformIcon,
			GameAcronym = gameAcronym
		};
		MyPlayer myPlayer = CreateNewPlayerInternal(client, id, playerBuilder);
		if (myPlayer != null)
		{
			if (!MyPlayer.IsColorsSetToDefaults(myPlayer.BuildColorSlots))
			{
				_ = myPlayer.BuildColorSlots;
			}
			playerBuilder = myPlayer.GetObjectBuilder();
			playerBuilder.PromoteLevel = userPromoteLevel;
			playerBuilder.CreativeToolsEnabled = creativeToolsEnabled;
			playerBuilder.RemoteAdminSettings = (int)value;
			if (!initialPlayer || MyMultiplayer.Static == null)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => OnPlayerCreated, id.SteamId, id.SerialId, playerBuilder);
			}
			else
			{
				PlayerDataMsg msg = new PlayerDataMsg
				{
					ClientSteamId = id.SteamId,
					PlayerSerialId = id.SerialId,
					NewIdentity = newIdentity,
					PlayerBuilder = playerBuilder
				};
				MyMultiplayer.GetReplicationServer().SendPlayerData((MyPacketDataBitStreamBase x) =>
				{
					MySerializer.Write(x.Stream, ref msg);
				});
			}
		}
		return myPlayer;
	}

	public MyPlayer InitNewPlayer(MyPlayer.PlayerId id, MyObjectBuilder_Player playerOb)
	{
		if (playerOb.IsWildlifeAgent)
		{
			return CreateNewPlayerInternal(Sync.Clients.LocalClient, id, playerOb);
		}
		Sync.Clients.TryGetClient(id.SteamId, out var client);
		if (client == null)
		{
			return null;
		}
		return CreateNewPlayerInternal(client, id, playerOb);
	}

	public void RemovePlayer(MyPlayer player, bool removeCharacter = true)
	{
		if (Sync.IsServer)
		{
			if (removeCharacter && player.Character != null && !(player.Character.Parent is MyCryoChamber))
			{
				player.Character.Close();
			}
			KillPlayer(player);
			if (player.IsLocalPlayer)
			{
				RaiseLocalPlayerRemoved(player.Id.SerialId);
			}
			if (PlayerRemoved != null)
			{
				PlayerRemoved(player.Id);
			}
			RespawnComponent.AfterRemovePlayer(player);
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnPlayerRemoved, player.Id.SteamId, player.Id.SerialId);
			RemovePlayerFromDictionary(player.Id);
		}
	}

	public MyPlayer GetPlayerById(MyPlayer.PlayerId id)
	{
		MyPlayer value = null;
		m_players.TryGetValue(id, out value);
		return value;
	}

	public MyPlayer GetPlayerByName(string name)
	{
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			if (player.Value.DisplayName.Equals(name))
			{
				return player.Value;
			}
		}
		return null;
	}

	public bool TryGetPlayerById(MyPlayer.PlayerId id, out MyPlayer player)
	{
		return m_players.TryGetValue(id, out player);
	}

	public bool TryGetPlayerBySteamId(ulong steamId, out MyPlayer player)
	{
		long identityId = TryGetIdentityId(steamId);
		if (!TryGetPlayerId(identityId, out var result))
		{
			player = null;
			return false;
		}
		return TryGetPlayerById(result, out player);
	}

	public bool TrySetControlledEntity(MyPlayer.PlayerId id, MyEntity entity)
	{
		MyPlayer controllingPlayer = GetControllingPlayer(entity);
		if (controllingPlayer == null)
		{
			SetControlledEntity(id, entity);
			return true;
		}
		return controllingPlayer.Id == id;
	}

	public void SetControlledEntity(ulong steamUserId, MyEntity entity)
	{
		MyPlayer.PlayerId id = new MyPlayer.PlayerId(steamUserId);
		SetControlledEntity(id, entity);
	}

	public void SetControlledEntityLocally(MyPlayer.PlayerId id, MyEntity entity)
	{
		SetControlledEntityInternal(id, entity, sync: false);
	}

	public void SetControlledEntity(MyPlayer.PlayerId id, MyEntity entity)
	{
		if (Sync.IsServer)
		{
			SetControlledEntityInternal(id, entity);
		}
	}

	public List<MyPlayer> GetPlayersStartingNameWith(string prefix)
	{
		List<MyPlayer> list = new List<MyPlayer>();
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			if (player.Value.IsRealPlayer)
			{
				string displayName = player.Value.DisplayName;
				if (prefix.Length == 0 || (displayName.Length >= prefix.Length && prefix.Equals(displayName.Substring(0, prefix.Length))))
				{
					list.Add(player.Value);
				}
			}
		}
		return list;
	}

	public void RemoveControlledEntity(MyEntity entity)
	{
		RemoveControlledEntityProxy(entity, immediateOnServer: true);
	}

	private void RemoveControlledEntityProxy(MyEntity entity, bool immediateOnServer)
	{
		if (Sync.IsServer)
		{
			RemoveControlledEntityInternal(entity, immediateOnServer);
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlReleased, entity.EntityId);
	}

	public void SetPlayerToCockpit(MyPlayer player, MyEntity controlledEntity)
	{
		Sync.Players.SetControlledEntityInternal(player.Id, controlledEntity);
		if (player == MySession.Static.LocalHumanPlayer && MySession.Static.GetCameraControllerEnum() == MyCameraControllerEnum.Entity && !MySession.Static.GetComponent<MySessionComponentCutscenes>().IsCutsceneRunning)
		{
			MySession.Static.SetCameraController(MyCameraControllerEnum.Entity, MySession.Static.LocalCharacter);
		}
	}

	public void SetPlayerCharacter(MyPlayer player, MyCharacter newCharacter, MyEntity spawnedBy)
	{
		newCharacter.SetPlayer(player);
		if (MyVisualScriptLogicProvider.PlayerSpawned != null && !newCharacter.IsBot && newCharacter.ControllerInfo.Controller != null)
		{
			MyVisualScriptLogicProvider.PlayerSpawned(newCharacter.ControllerInfo.Controller.Player.Identity.IdentityId);
		}
		if (spawnedBy != null)
		{
			long entityId = spawnedBy.EntityId;
			Vector3 arg = (newCharacter.WorldMatrix * MatrixD.Invert(spawnedBy.WorldMatrix)).Translation;
			MyMultiplayer.RaiseEvent(newCharacter, (MyCharacter x) => x.SpawnCharacterRelative, entityId, arg);
		}
	}

	public MyPlayer GetControllingPlayer(MyEntity entity)
	{
		if (m_controlledEntities.TryGetValue(entity.EntityId, out var value) && m_players.TryGetValue(value, out var value2))
		{
			return value2;
		}
		return null;
	}

	public MyPlayer GetPreviousControllingPlayer(MyEntity entity)
	{
		if (m_previousControlledEntities.TryGetValue(entity.EntityId, out var value) && m_players.TryGetValue(value, out var value2))
		{
			return value2;
		}
		return null;
	}

	public MyEntityController GetEntityController(MyEntity entity)
	{
		return GetControllingPlayer(entity)?.Controller;
	}

	public ICollection<MyPlayer> GetOnlinePlayers()
	{
		return m_players.Values;
	}

	public void GetOnlineHumanPlayers(List<MyPlayer> collect)
	{
		foreach (MyPlayer value in m_players.Values)
		{
			if (value.IsRealPlayer)
			{
				collect.Add(value);
			}
		}
	}

	public int GetOnlinePlayerCount()
	{
		return m_players.Values.Count;
	}

	public int GetOnlineHumanPlayerCount()
	{
		int num = 0;
		foreach (MyPlayer value in m_players.Values)
		{
			if (value.IsRealPlayer)
			{
				num++;
			}
		}
		return num;
	}

	public bool IsPlayerOnline(ref MyPlayer.PlayerId playerId)
	{
		if (m_players.ContainsKey(playerId))
		{
			return true;
		}
		return false;
	}

	public bool IsPlayerOnline(long identityId)
	{
		if (!MySession.Static.Players.TryGetPlayerId(identityId, out var result))
		{
			return false;
		}
		if (!MySession.Static.Players.IsPlayerOnline(ref result))
		{
			return false;
		}
		return true;
	}

	public ICollection<MyIdentity> GetAllIdentities()
	{
		return m_allIdentities.Values;
	}

	public IOrderedEnumerable<KeyValuePair<long, MyIdentity>> GetAllIdentitiesOrderByName(bool descending = false)
	{
		if (descending)
		{
			return m_allIdentities.OrderByDescending((KeyValuePair<long, MyIdentity> pair) => pair.Value.DisplayPlatformName);
		}
		return m_allIdentities.OrderBy((KeyValuePair<long, MyIdentity> pair) => pair.Value.DisplayPlatformName);
	}

	public HashSet<long> GetNPCIdentities()
	{
		return m_npcIdentities;
	}

	public ICollection<MyPlayer.PlayerId> GetAllPlayers()
	{
		return m_playerIdentityIds.Keys;
	}

	public void UpdatePlayerControllers(long controllerId)
	{
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			if (player.Value.CachedControllerId != null && player.Value.CachedControllerId.Contains(controllerId))
			{
				TryTakeControl(player.Value, controllerId);
			}
		}
	}

	public void SendDirtyBlockLimits()
	{
		switch (MySession.Static.BlockLimitsEnabled)
		{
		case MyBlockLimitsEnabledEnum.GLOBALLY:
			foreach (MyPlayer onlinePlayer in GetOnlinePlayers())
			{
				if (onlinePlayer.Identity != null && onlinePlayer.IsRealPlayer)
				{
					m_tmpPlayersLinkedToBlockLimit.Add(new EndpointId(onlinePlayer.Id.SteamId));
				}
			}
			SendDirtyBlockLimit(MySession.Static.GlobalBlockLimits, m_tmpPlayersLinkedToBlockLimit);
			m_tmpPlayersLinkedToBlockLimit.Clear();
			break;
		case MyBlockLimitsEnabledEnum.PER_FACTION:
			foreach (KeyValuePair<long, MyFaction> faction in MySession.Static.Factions)
			{
				foreach (MyPlayer onlinePlayer2 in GetOnlinePlayers())
				{
					if (faction.Value.IsMember(onlinePlayer2.Identity.IdentityId))
					{
						m_tmpPlayersLinkedToBlockLimit.Add(new EndpointId(onlinePlayer2.Id.SteamId));
					}
				}
				if (m_tmpPlayersLinkedToBlockLimit.Count > 0)
				{
					SendDirtyBlockLimit(faction.Value.BlockLimits, m_tmpPlayersLinkedToBlockLimit);
				}
				m_tmpPlayersLinkedToBlockLimit.Clear();
			}
			{
				foreach (MyPlayer onlinePlayer3 in GetOnlinePlayers())
				{
					if (MySession.Static.Factions.GetPlayerFaction(onlinePlayer3.Identity.IdentityId) == null)
					{
						m_tmpPlayersLinkedToBlockLimit.Add(new EndpointId(onlinePlayer3.Id.SteamId));
						SendDirtyBlockLimit(onlinePlayer3.Identity.BlockLimits, m_tmpPlayersLinkedToBlockLimit);
					}
				}
				break;
			}
		case MyBlockLimitsEnabledEnum.PER_PLAYER:
		{
			foreach (MyPlayer onlinePlayer4 in GetOnlinePlayers())
			{
				if (onlinePlayer4.Identity != null && onlinePlayer4.IsRealPlayer)
				{
					m_tmpPlayersLinkedToBlockLimit.Add(new EndpointId(onlinePlayer4.Id.SteamId));
					SendDirtyBlockLimit(onlinePlayer4.Identity.BlockLimits, m_tmpPlayersLinkedToBlockLimit);
					m_tmpPlayersLinkedToBlockLimit.Clear();
				}
			}
			break;
		}
		}
	}

	public void SendDirtyBlockLimit(MyBlockLimits blockLimit, List<EndpointId> playersToSendTo)
	{
		foreach (MyBlockLimits.MyTypeLimitData value2 in blockLimit.BlockTypeBuilt.Values)
		{
			if (Interlocked.CompareExchange(ref value2.Dirty, 0, 1) <= 0)
			{
				continue;
			}
			foreach (EndpointId item in playersToSendTo)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetIdentityBlockTypesBuilt, value2, item);
			}
		}
		foreach (MyBlockLimits.MyGridLimitData value3 in blockLimit.BlocksBuiltByGrid.Values)
		{
			if (Interlocked.CompareExchange(ref value3.Dirty, 0, 1) > 0)
			{
				foreach (EndpointId item2 in playersToSendTo)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetIdentityGridBlocksBuilt, value3, blockLimit.PCU, blockLimit.PCUBuilt, blockLimit.BlocksBuilt, blockLimit.TransferedDelta, item2);
				}
			}
			if (Interlocked.CompareExchange(ref value3.NameDirty, 0, 1) <= 0)
			{
				continue;
			}
			foreach (EndpointId item3 in playersToSendTo)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => MyBlockLimits.SetGridNameFromServer, value3.EntityId, value3.GridName, item3);
			}
		}
		if (blockLimit.CompareExchangePCUDirty())
		{
			foreach (EndpointId item4 in playersToSendTo)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetPCU_Client, blockLimit.PCU, blockLimit.TransferedDelta, item4);
			}
		}
		while (true)
		{
			long num = blockLimit.GridsRemoved.Keys.ElementAtOrDefault(0);
			if (num == 0L)
			{
				break;
			}
			if (!blockLimit.GridsRemoved.TryRemove(num, out var value))
			{
				continue;
			}
			foreach (EndpointId item5 in playersToSendTo)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => SetIdentityGridBlocksBuilt, value, blockLimit.PCU, blockLimit.PCUBuilt, blockLimit.BlocksBuilt, blockLimit.TransferedDelta, item5);
			}
		}
	}

	public void TryExtendControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity, MyEntity entityGettingControl)
	{
		MyEntityController controller = baseEntity.ControllerInfo.Controller;
		if (controller != null)
		{
			TrySetControlledEntity(controller.Player.Id, entityGettingControl);
		}
	}

	public void ExtendControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity, MyEntity entityGettingControl)
	{
		MyEntityController controller = baseEntity.ControllerInfo.Controller;
		if (controller != null)
		{
			TrySetControlledEntity(controller.Player.Id, entityGettingControl);
		}
		else
		{
			_ = baseEntity is MyRemoteControl;
		}
	}

	public bool TryReduceControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity, MyEntity entityWhichLoosesControl)
	{
		MyEntityController controller = baseEntity.ControllerInfo.Controller;
		if (controller != null && m_controlledEntities.TryGetValue(entityWhichLoosesControl.EntityId, out var value) && controller.Player.Id == value)
		{
			RemoveControlledEntity(entityWhichLoosesControl);
			return true;
		}
		return false;
	}

	public void ReduceControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity, MyEntity entityWhichLoosesControl)
	{
		if (!TryReduceControl(baseEntity, entityWhichLoosesControl))
		{
			_ = baseEntity is MyRemoteControl;
		}
	}

	public void ReduceAllControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity)
	{
		if (!m_controlledEntities.TryGetValue(baseEntity.Entity.EntityId, out var value))
		{
			return;
		}
		foreach (KeyValuePair<long, MyPlayer.PlayerId> controlledEntity in m_controlledEntities)
		{
			if (!(controlledEntity.Value != value) && controlledEntity.Key != baseEntity.Entity.EntityId)
			{
				MyEntity entity = null;
				MyEntities.TryGetEntityById(controlledEntity.Key, out entity, allowClosed: true);
				if (entity != null)
				{
					RemoveControlledEntityProxy(entity, immediateOnServer: false);
				}
			}
		}
		m_controlledEntities.ApplyRemovals();
	}

	public bool HasExtendedControl(Sandbox.Game.Entities.IMyControllableEntity baseEntity, MyEntity secondEntity)
	{
		return baseEntity.ControllerInfo.Controller == GetEntityController(secondEntity);
	}

	[Event(null, 1758)]
	[Reliable]
	[Server]
	public static void SetDampeningEntity(long controlledEntityId)
	{
		if (!(MyEntities.GetEntityByIdOrDefault(controlledEntityId) is Sandbox.Game.Entities.IMyControllableEntity { Entity: not null } myControllableEntity) || (!MyEventContext.Current.IsLocallyInvoked && MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value) != (myControllableEntity.ControllerInfo?.ControllingIdentityId ?? 0)))
		{
			return;
		}
		MatrixD headMatrix = myControllableEntity.GetHeadMatrix(includeY: true);
		Vector3D forward = headMatrix.Forward;
		Vector3D translation = headMatrix.Translation;
		Vector3D to = translation + forward * 1000.0;
		LineD line = new LineD(translation, to);
		MyIntersectionResultLineTriangleEx? intersectionWithLine = MyEntities.GetIntersectionWithLine(ref line, (MyEntity)myControllableEntity, myControllableEntity.Entity.GetTopMostParent(), ignoreChildren: false, ignoreFloatingObjects: false);
		if (intersectionWithLine.HasValue && intersectionWithLine.Value.Entity != null)
		{
			IMyEntity topMostParent = intersectionWithLine.Value.Entity.GetTopMostParent();
			if (MyEntityThrustComponent.IsDampeningToGridDenied(myControllableEntity, topMostParent as MyCubeGrid))
			{
				myControllableEntity.RelativeDampeningEntity = null;
				NotifyDampeningToHostileGridDenied(myControllableEntity);
			}
			else
			{
				myControllableEntity.RelativeDampeningEntity = (MyEntity)topMostParent;
			}
		}
		else
		{
			myControllableEntity.RelativeDampeningEntity = null;
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => SetDampeningEntityClient, myControllableEntity.Entity.EntityId, (myControllableEntity.RelativeDampeningEntity != null) ? myControllableEntity.RelativeDampeningEntity.EntityId : 0);
	}

	internal static void NotifyDampeningToHostileGridDenied(Sandbox.Game.Entities.IMyControllableEntity controlledEntity)
	{
		ulong num = MySession.Static.Players.TryGetSteamId(controlledEntity.ControllerInfo?.ControllingIdentityId ?? 0);
		if (num == 0L)
		{
			return;
		}
		if (num == Sync.MyId)
		{
			ShowDampeningToHostileGridDenied();
			return;
		}
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => ShowDampeningToHostileGridDenied, new EndpointId(num));
	}

	[Event(null, 1821)]
	[Reliable]
	[Client]
	private static void ShowDampeningToHostileGridDenied()
	{
		MyGuiAudio.PlaySound(MyGuiSounds.HudUnable);
		MyHud.Notifications.Add(new MyHudNotification(MySpaceTexts.Notification_UnableToDampenToHostileGrid, 5000, "Red"));
	}

	[Event(null, 1828)]
	[Reliable]
	[Server]
	public static void ClearDampeningEntity(long controlledEntityId)
	{
		if (MyEntities.GetEntityByIdOrDefault(controlledEntityId) is Sandbox.Game.Entities.IMyControllableEntity myControllableEntity && (MyEventContext.Current.IsLocallyInvoked || MySession.Static.Players.TryGetIdentityId(MyEventContext.Current.Sender.Value) == (myControllableEntity.ControllerInfo?.ControllingIdentityId ?? 0)))
		{
			myControllableEntity.RelativeDampeningEntity = null;
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => SetDampeningEntityClient, myControllableEntity.Entity.EntityId, 0L);
		}
	}

	[Event(null, 1847)]
	[Reliable]
	[BroadcastExcept]
	public static void SetDampeningEntityClient(long controlledEntityId, long dampeningEntityId)
	{
		if (MyEntities.GetEntityByIdOrDefault(controlledEntityId) is Sandbox.Game.Entities.IMyControllableEntity myControllableEntity)
		{
			MyEntity entityByIdOrDefault = MyEntities.GetEntityByIdOrDefault(dampeningEntityId);
			if (entityByIdOrDefault != null)
			{
				myControllableEntity.RelativeDampeningEntity = entityByIdOrDefault;
			}
			else
			{
				myControllableEntity.RelativeDampeningEntity = null;
			}
		}
	}

	public MyIdentity CreateNewNpcIdentity(string name, long identityId = 0L)
	{
		MyIdentity myIdentity = ((identityId != 0L) ? base.CreateNewIdentity(name, identityId, null, null) : base.CreateNewIdentity(name));
		if (Sync.IsServer && !MyBankingSystem.Static.TryGetAccountInfo(myIdentity.IdentityId, out var _))
		{
			MyBankingSystem.Static.CreateAccount(myIdentity.IdentityId);
		}
		AfterCreateIdentity(myIdentity, addToNpcs: true);
		return myIdentity;
	}

	public MyIdentity CreateNewIdentity(string name, string model = null, Vector3? colorMask = null, bool initialPlayer = false, bool addToNpcs = false)
	{
		MyIdentity myIdentity = base.CreateNewIdentity(name, model);
		bool sendToClients = !initialPlayer;
		AfterCreateIdentity(myIdentity, addToNpcs, sendToClients);
		return myIdentity;
	}

	public override MyIdentity CreateNewIdentity(string name, long identityId, string model, Vector3? colorMask)
	{
		bool flag = false;
		MyEntityIdentifier.ID_OBJECT_TYPE idObjectType = MyEntityIdentifier.GetIdObjectType(identityId);
		if (idObjectType == MyEntityIdentifier.ID_OBJECT_TYPE.NPC || idObjectType == MyEntityIdentifier.ID_OBJECT_TYPE.SPAWN_GROUP)
		{
			flag = (byte)((flag ? 1u : 0u) | 1u) != 0;
		}
		MyIdentity myIdentity = base.CreateNewIdentity(name, identityId, model, colorMask);
		AfterCreateIdentity(myIdentity, flag);
		return myIdentity;
	}

	public override MyIdentity CreateNewIdentity(MyObjectBuilder_Identity objectBuilder)
	{
		bool addToNpcs = false;
		MyEntityIdentifier.ID_OBJECT_TYPE idObjectType = MyEntityIdentifier.GetIdObjectType(objectBuilder.IdentityId);
		if (idObjectType == MyEntityIdentifier.ID_OBJECT_TYPE.NPC || idObjectType == MyEntityIdentifier.ID_OBJECT_TYPE.SPAWN_GROUP)
		{
			addToNpcs = true;
		}
		MyIdentity myIdentity = base.CreateNewIdentity(objectBuilder);
		AfterCreateIdentity(myIdentity, addToNpcs);
		return myIdentity;
	}

	public void RemoveIdentity(long identityId, MyPlayer.PlayerId playerId = default(MyPlayer.PlayerId))
	{
		if (Sync.IsServer && RemoveIdentityInternal(identityId, playerId))
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnIdentityRemovedSuccess, identityId, playerId.SteamId, playerId.SerialId);
		}
	}

	public bool HasIdentity(long identityId)
	{
		return m_allIdentities.ContainsKey(identityId);
	}

	public MyIdentity TryGetIdentity(long identityId)
	{
		m_allIdentities.TryGetValue(identityId, out var value);
		return value;
	}

	public bool TryGetPlayerId(long identityId, out MyPlayer.PlayerId result)
	{
		return m_identityPlayerIds.TryGetValue(identityId, out result);
	}

	public MyPlayer TryGetPlayer(long identityId)
	{
		if (TryGetPlayerId(identityId, out var result))
		{
			return GetPlayerById(result);
		}
		return null;
	}

	public MyPlayer GetPlayer(ulong steamId)
	{
		long identityId = MySession.Static.Players.TryGetIdentityId(steamId);
		MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(identityId);
		if (myIdentity?.Character == null)
		{
			return null;
		}
		return MyPlayer.GetPlayerFromCharacter(myIdentity.Character);
	}

	public MyIdentity TryGetPlayerIdentity(MyPlayer.PlayerId playerId)
	{
		return TryGetPlayerIdentity(playerId.SteamId, playerId.SerialId);
	}

	public MyIdentity TryGetPlayerIdentity(ulong steamId, int serialId = 0)
	{
		MyIdentity result = null;
		long num = TryGetIdentityId(steamId, serialId);
		if (num != 0L)
		{
			result = TryGetIdentity(num);
		}
		return result;
	}

	public long TryGetIdentityId(ulong steamId, int serialId = 0)
	{
		long value = 0L;
		MyPlayer.PlayerId key = new MyPlayer.PlayerId(steamId, serialId);
		m_playerIdentityIds.TryGetValue(key, out value);
		return value;
	}

	public ulong TryGetSteamId(long identityId)
	{
		if (!TryGetPlayerId(identityId, out var result))
		{
			return 0uL;
		}
		return result.SteamId;
	}

	public int TryGetSerialId(long identityId)
	{
		if (!TryGetPlayerId(identityId, out var result))
		{
			return 0;
		}
		return result.SerialId;
	}

	public string TryGetIdentityNameFromSteamId(ulong steamId)
	{
		MyIdentity myIdentity = TryGetIdentity(TryGetIdentityId(steamId));
		if (myIdentity != null)
		{
			return myIdentity.DisplayPlatformName;
		}
		return string.Empty;
	}

	public void MarkIdentityAsNPC(long identityId)
	{
		m_npcIdentities.Add(identityId);
	}

	public void UnmarkIdentityAsNPC(long identityId)
	{
		m_npcIdentities.Remove(identityId);
	}

	public bool IdentityIsNpc(long identityId)
	{
		return m_npcIdentities.Contains(identityId);
	}

	public void LoadIdentities(List<MyObjectBuilder_Identity> list)
	{
		if (list == null)
		{
			return;
		}
		foreach (MyObjectBuilder_Identity item in list)
		{
			MyIdentity myIdentity = CreateNewIdentity(item);
			if (Sync.IsServer && !MyBankingSystem.Static.TryGetAccountInfo(myIdentity.IdentityId, out var _))
			{
				MyBankingSystem.Static.CreateAccount(myIdentity.IdentityId);
			}
		}
	}

	public void ClearIdentities()
	{
		m_allIdentities.Clear();
		m_npcIdentities.Clear();
	}

	public void SetRespawnComponent(MyRespawnComponentBase respawnComponent)
	{
		RespawnComponent = respawnComponent;
	}

	public static void RequestLocalRespawn()
	{
		MySandboxGame.Log.WriteLine("RequestRespawn");
		if (!Sandbox.Engine.Platform.Game.IsDedicated && Sync.Players != null)
		{
			string model = null;
			Color color = Color.Red;
			MyLocalCache.GetCharacterInfoFromInventoryConfig(ref model, ref color);
			Sync.Players.LocalRespawnRequested.InvokeIfNotNull(model, color);
			if (MyMultiplayer.Static != null)
			{
				MyMultiplayer.Static.InvokeLocalRespawnRequested();
			}
		}
	}

	public static void RespawnRequest(bool joinGame, bool newIdentity, long respawnEntityId, string shipPrefabId, int playerSerialId, string modelName, Color color)
	{
		RespawnMsg arg = new RespawnMsg
		{
			JoinGame = joinGame,
			RespawnEntityId = respawnEntityId,
			NewIdentity = newIdentity,
			RespawnShipId = shipPrefabId,
			PlayerSerialId = playerSerialId,
			ModelName = modelName,
			Color = color
		};
		MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnRespawnRequest, arg);
	}

	public void KillPlayer(MyPlayer player)
	{
		SetPlayerDead(player, deadState: true, MySession.Static.Settings.PermanentDeath.Value);
	}

	public void RevivePlayer(MyPlayer player)
	{
		SetPlayerDead(player, deadState: false, resetIdentity: false);
	}

	private void SetPlayerDead(MyPlayer player, bool deadState, bool resetIdentity)
	{
		if (Sync.IsServer && SetPlayerDeadInternal(player.Id.SteamId, player.Id.SerialId, deadState, resetIdentity))
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnSetPlayerDeadSuccess, player.Id.SteamId, player.Id.SerialId, deadState, resetIdentity);
		}
	}

	public static void ReleaseControlsOnDeath(MyPlayer player, bool setNull)
	{
		if (player == null)
		{
			return;
		}
		List<IMyEntity> controlChain = player.Controller.GetControlChain();
		for (int i = 1; i < controlChain.Count; i++)
		{
			IMyEntity myEntity = controlChain[i];
			if (controlChain[i - 1] is IMyTurretControllerControllable myTurretControllerControllable)
			{
				myTurretControllerControllable.ReleaseControls();
			}
			else
			{
				player.Controller.TakeControl((Sandbox.Game.Entities.IMyControllableEntity)myEntity);
			}
		}
		for (int j = 0; j < controlChain.Count; j++)
		{
			if (controlChain[j] is Sandbox.Game.Entities.IMyControllableEntity myControllableEntity)
			{
				myControllableEntity.CleanControls();
			}
		}
		if (setNull)
		{
			player.Controller.TakeControl(null);
		}
		else
		{
			player.Controller.TakeControl(player.Character);
		}
	}

	private bool SetPlayerDeadInternal(ulong playerSteamId, int playerSerialId, bool deadState, bool resetIdentity)
	{
		MyPlayer.PlayerId id = new MyPlayer.PlayerId(playerSteamId, playerSerialId);
		MyPlayer playerById = Sync.Players.GetPlayerById(id);
		if (playerById == null)
		{
			return false;
		}
		if (playerById.Identity == null)
		{
			return false;
		}
		playerById.Identity.SetDead(resetIdentity);
		if (deadState)
		{
			ReleaseControlsOnDeath(playerById, setNull: true);
			foreach (KeyValuePair<long, MyPlayer.PlayerId> controlledEntity in m_controlledEntities)
			{
				if (controlledEntity.Value == playerById.Id)
				{
					MyEntity entity = null;
					MyEntities.TryGetEntityById(controlledEntity.Key, out entity);
					if (entity != null)
					{
						RemoveControlledEntityInternal(entity, immediate: false);
					}
				}
			}
			m_controlledEntities.ApplyRemovals();
			if (Sync.Clients.LocalClient != null && playerById == Sync.Clients.LocalClient.FirstPlayer)
			{
				RequestLocalRespawn();
			}
		}
		return true;
	}

	[Event(null, 2209)]
	[Reliable]
	[Server]
	private static void OnRespawnRequest(RespawnMsg msg)
	{
		OnRespawnRequest(msg.JoinGame, msg.NewIdentity, msg.RespawnEntityId, msg.RespawnShipId, null, null, null, null, realPlayer: true, msg.PlayerSerialId, msg.ModelName, msg.Color);
	}

	public static void OnRespawnRequest(bool joinGame, bool newIdentity, long respawnEntityId, string respawnShipId, Vector3D? spawnPosition, Vector3? direction, Vector3? up, SerializableDefinitionId? botDefinitionId, bool realPlayer, int playerSerialId, string modelName, Color color)
	{
		if (!Sync.IsServer)
		{
			return;
		}
		EndpointId targetEndpoint = ((!MyEventContext.Current.IsLocallyInvoked && (realPlayer || !MySession.Static.IsServer)) ? MyEventContext.Current.Sender : new EndpointId(Sync.MyId));
		if (Sync.Players.RespawnComponent == null)
		{
			return;
		}
		MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(targetEndpoint.Value, playerSerialId);
		if (Sync.Players.RespawnComponent.HandleRespawnRequest(joinGame, newIdentity, respawnEntityId, respawnShipId, playerId, spawnPosition, direction, up, botDefinitionId, realPlayer, modelName, color))
		{
			MyIdentity myIdentity = Sync.Players.TryGetPlayerIdentity(playerId);
			if (myIdentity != null)
			{
				if (!myIdentity.FirstSpawnDone)
				{
					MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnIdentityFirstSpawn, myIdentity.IdentityId);
					myIdentity.PerformFirstSpawn();
				}
				myIdentity.LogRespawnTime();
			}
			MyPlayer playerById = Sync.Players.GetPlayerById(playerId);
			if (playerById != null && playerById.Controller != null && playerById.Controller.ControlledEntity is MyEntity myEntity)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, playerId.SteamId, playerId.SerialId, myEntity.EntityId, arg5: true);
			}
		}
		else
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnRespawnRequestFailure, playerSerialId, targetEndpoint);
		}
	}

	private MyPlayer CreateNewPlayerInternal(MyNetworkClient steamClient, MyPlayer.PlayerId playerId, MyObjectBuilder_Player playerBuilder)
	{
		if (!m_playerIdentityIds.ContainsKey(playerId))
		{
			m_playerIdentityIds.TryAdd(playerId, playerBuilder.IdentityId);
			if (!m_identityPlayerIds.ContainsKey(playerBuilder.IdentityId))
			{
				m_identityPlayerIds.Add(playerBuilder.IdentityId, playerId);
			}
		}
		MyPlayer myPlayer = GetPlayerById(playerId);
		if (myPlayer == null)
		{
			myPlayer = new MyPlayer(steamClient, playerId);
			myPlayer.Init(playerBuilder);
			myPlayer.IdentityChanged += player_IdentityChanged;
			myPlayer.Controller.ControlledEntityChanged += controller_ControlledEntityChanged;
			AddPlayer(playerId, myPlayer);
		}
		return myPlayer;
	}

	public static void ChangePlayerCharacter(MyPlayer player, MyCharacter characterEntity, MyEntity entity)
	{
		if (player == null)
		{
			MySandboxGame.Log.WriteLine("Player not found");
			return;
		}
		if (player.Identity == null)
		{
			MySandboxGame.Log.WriteLine("Player identity was null");
		}
		player.Identity.ChangeCharacter(characterEntity);
		if (player.Controller == null || player.Controller.ControlledEntity == null)
		{
			Sync.Players.SetControlledEntityInternal(player.Id, entity, sync: false);
		}
		if (player == MySession.Static.LocalHumanPlayer && (!(MySession.Static.ControlledEntity is MyShipController myShipController) || myShipController.Pilot != characterEntity) && !MySession.Static.GetComponent<MySessionComponentCutscenes>().IsCutsceneRunning)
		{
			MySession.Static.SetCameraController(MySession.Static.LocalCharacter.IsInFirstPersonView ? MyCameraControllerEnum.Entity : MyCameraControllerEnum.ThirdPersonSpectator, MySession.Static.LocalCharacter);
		}
	}

	private void SetControlledEntityInternal(MyPlayer.PlayerId id, MyEntity entity, bool sync = true)
	{
		if (!Sync.IsServer && (!m_controlledEntitiesClientCache.TryGetValue(entity.EntityId, out var value) || !(value == id)))
		{
			return;
		}
		MyPlayer playerById = Sync.Players.GetPlayerById(id);
		RemoveControlledEntityInternal(entity);
		entity.OnClosing += m_entityClosingHandler;
		if (playerById != null && playerById.Controller != null && entity is Sandbox.Game.Entities.IMyControllableEntity)
		{
			if (entity is MyCharacter && playerById.Identity != null && entity != playerById.Identity.Character)
			{
				playerById.Identity.ChangeCharacter(entity as MyCharacter);
			}
			playerById.Controller.TakeControl((Sandbox.Game.Entities.IMyControllableEntity)entity);
		}
		else if (playerById != null)
		{
			m_controlledEntities.Add(entity.EntityId, playerById.Id, immediate: true);
		}
		if ((Sync.IsServer & sync) && playerById != null)
		{
			ulong steamId = playerById.Id.SteamId;
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, steamId, playerById.Id.SerialId, entity.EntityId, arg5: false);
		}
		if (MySession.Static.LocalHumanPlayer != null && id == MySession.Static.LocalHumanPlayer.Id && entity is IMyCameraController myCameraController && !MySession.Static.GetComponent<MySessionComponentCutscenes>().IsCutsceneRunning)
		{
			MySession.Static.SetCameraController(myCameraController.IsInFirstPersonView ? MyCameraControllerEnum.Entity : MyCameraControllerEnum.ThirdPersonSpectator, entity);
		}
	}

	private void controller_ControlledEntityChanged(Sandbox.Game.Entities.IMyControllableEntity oldEntity, Sandbox.Game.Entities.IMyControllableEntity newEntity)
	{
		if (!Sync.IsServer && oldEntity is MyCockpit myCockpit && myCockpit.CubeGrid.IsBlockTrasferInProgress && newEntity is MyCharacter myCharacter)
		{
			_ = myCharacter.IsPlayer;
		}
		MyEntityController myEntityController = ((newEntity == null) ? oldEntity.ControllerInfo.Controller : newEntity.ControllerInfo.Controller);
		if (oldEntity is MyEntity myEntity)
		{
			if (m_controlledEntities.TryGetValue(myEntity.EntityId, out var value))
			{
				m_previousControlledEntities[myEntity.EntityId] = value;
			}
			m_controlledEntities.Remove(myEntity.EntityId, immediate: true);
			if (Sync.IsServer)
			{
				MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, 0uL, 0, myEntity.EntityId, arg5: true);
			}
		}
		if (!(newEntity is MyEntity myEntity2) || myEntityController == null)
		{
			return;
		}
		m_controlledEntities.Add(myEntity2.EntityId, myEntityController.Player.Id, immediate: true);
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, myEntityController.Player.Id.SteamId, myEntityController.Player.Id.SerialId, myEntity2.EntityId, arg5: true);
		}
	}

	private void RemoveControlledEntityInternal(MyEntity entity, bool immediate = true)
	{
		entity.OnClosing -= m_entityClosingHandler;
		if (m_controlledEntities.TryGetValue(entity.EntityId, out var value))
		{
			m_previousControlledEntities[entity.EntityId] = value;
		}
		m_controlledEntities.Remove(entity.EntityId, immediate);
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlChangedSuccess, 0uL, 0, entity.EntityId, arg5: true);
		}
	}

	private void EntityClosing(MyEntity entity)
	{
		entity.OnClosing -= m_entityClosingHandler;
		if (entity is Sandbox.Game.Entities.IMyControllableEntity)
		{
			return;
		}
		m_controlledEntities.Remove(entity.EntityId, immediate: true);
		m_previousControlledEntities.Remove(entity.EntityId);
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnControlReleased, entity.EntityId);
		}
	}

	private void Multiplayer_ClientRemoved(ulong steamId)
	{
		if (!Sync.IsServer)
		{
			return;
		}
		m_tmpRemovedPlayers.Clear();
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			if (player.Key.SteamId == steamId)
			{
				m_tmpRemovedPlayers.Add(player.Value);
			}
		}
		foreach (MyPlayer tmpRemovedPlayer in m_tmpRemovedPlayers)
		{
			RemovePlayer(tmpRemovedPlayer, removeCharacter: false);
		}
		m_tmpRemovedPlayers.Clear();
	}

	private void RaiseLocalPlayerRemoved(int serialId)
	{
		LocalPlayerRemoved?.Invoke(serialId);
	}

	private bool RemoveIdentityInternal(long identityId, MyPlayer.PlayerId playerId)
	{
		if (playerId.IsValid && m_players.ContainsKey(playerId))
		{
			return false;
		}
		if (m_allIdentities.TryGetValue(identityId, out var value))
		{
			value.ChangeCharacter(null);
			value.CharacterChanged -= Identity_CharacterChanged;
		}
		m_allIdentities.Remove(identityId);
		m_npcIdentities.Remove(identityId);
		if (playerId.IsValid)
		{
			if (m_playerIdentityIds.TryGetValue(playerId, out var value2))
			{
				m_identityPlayerIds.Remove(value2);
				if (value2 == identityId)
				{
					MySession.Static.Factions.RemovePlayerFromVisibility(playerId);
					MyCubeBuilder.RemovePlayerColors(playerId);
				}
			}
			m_playerIdentityIds.Remove(playerId);
		}
		if (Sync.IsServer)
		{
			MyBankingSystem.Static.RemoveAccount(value.IdentityId);
			MySession.Static.GetComponent<MySessionComponentContainerDropSystem>()?.RemovePlayerDataForIdentity(value.IdentityId);
			MySession.Static.Gpss.RemovePlayerGpss(value.IdentityId);
		}
		MySession.Static.Factions.DeletePlayerRelations(value.IdentityId);
		IdentitiesChanged?.Invoke();
		return true;
	}

	private void LoadIdentitiesObsolete(List<MyObjectBuilder_Checkpoint.PlayerItem> playersFromSession, MyPlayer.PlayerId? savingPlayerId = null)
	{
		foreach (MyObjectBuilder_Checkpoint.PlayerItem item in playersFromSession)
		{
			MyIdentity myIdentity = CreateNewIdentity(item.Name, item.PlayerId, item.Model, null);
			MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(item.SteamId);
			if (savingPlayerId.HasValue && playerId == savingPlayerId.Value)
			{
				playerId = new MyPlayer.PlayerId(Sync.MyId);
			}
			if (!item.IsDead && !m_playerIdentityIds.ContainsKey(playerId))
			{
				m_playerIdentityIds.TryAdd(playerId, myIdentity.IdentityId);
				m_identityPlayerIds.Add(myIdentity.IdentityId, playerId);
				myIdentity.SetDead(dead: false);
			}
		}
	}

	private void AfterCreateIdentity(MyIdentity identity, bool addToNpcs = false, bool sendToClients = true)
	{
		if (addToNpcs)
		{
			MarkIdentityAsNPC(identity.IdentityId);
		}
		if (!m_allIdentities.ContainsKey(identity.IdentityId))
		{
			m_allIdentities.TryAdd(identity.IdentityId, identity);
			identity.CharacterChanged += Identity_CharacterChanged;
			if (identity.Character != null)
			{
				identity.Character.CharacterDied += Character_CharacterDied;
			}
		}
		if ((Sync.IsServer && Sync.MyId != 0) & sendToClients)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnIdentityCreated, addToNpcs, identity.IdentityId, identity.DisplayPlatformName);
		}
		IdentitiesChanged?.Invoke();
		MySession.Static.Factions.ForceRelationsOnNewIdentity(identity.IdentityId);
	}

	private void Character_CharacterDied(MyCharacter diedCharacter)
	{
		if (PlayerCharacterDied != null && diedCharacter != null && diedCharacter.ControllerInfo.ControllingIdentityId != 0L)
		{
			PlayerCharacterDied(diedCharacter.ControllerInfo.ControllingIdentityId);
		}
	}

	private void Identity_CharacterChanged(MyCharacter oldCharacter, MyCharacter newCharacter)
	{
		if (oldCharacter != null)
		{
			oldCharacter.CharacterDied -= Character_CharacterDied;
		}
		if (newCharacter != null)
		{
			newCharacter.CharacterDied += Character_CharacterDied;
		}
	}

	private void LoadPlayerInternal(ref MyPlayer.PlayerId playerId, MyObjectBuilder_Player playerOb, bool obsolete = false)
	{
		MyIdentity myIdentity = TryGetIdentity(playerOb.IdentityId);
		if (myIdentity == null || (obsolete && myIdentity.IsDead))
		{
			return;
		}
		if (playerOb.VisitedStationIds != null)
		{
			foreach (long visitedStationId in playerOb.VisitedStationIds)
			{
				myIdentity.AddVisitedStation(visitedStationId);
			}
		}
		if (Sync.IsServer && Sync.MyId != playerId.SteamId)
		{
			playerOb.Connected = Sync.Clients.HasClient(playerId.SteamId);
		}
		if (playerOb.IsWildlifeAgent)
		{
			playerOb.Connected = true;
		}
		if (!playerOb.IsWildlifeAgent && !playerOb.Connected)
		{
			if (!m_playerIdentityIds.ContainsKey(playerId))
			{
				m_playerIdentityIds.TryAdd(playerId, playerOb.IdentityId);
				m_identityPlayerIds.Add(playerOb.IdentityId, playerId);
			}
			myIdentity.SetDead(dead: true);
		}
		else if (InitNewPlayer(playerId, playerOb).IsLocalPlayer)
		{
			Sync.Players.LocalPlayerLoaded?.Invoke(playerId.SerialId);
		}
	}

	public MyPlayer.PlayerId FindFreePlayerId(ulong steamId)
	{
		MyPlayer.PlayerId playerId;
		for (playerId = new MyPlayer.PlayerId(steamId); m_playerIdentityIds.ContainsKey(playerId); ++playerId)
		{
		}
		return playerId;
	}

	private void player_IdentityChanged(MyPlayer player, MyIdentity identity)
	{
		long key = m_playerIdentityIds[player.Id];
		m_identityPlayerIds.Remove(key);
		m_playerIdentityIds[player.Id] = identity.IdentityId;
		m_identityPlayerIds[identity.IdentityId] = player.Id;
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => OnPlayerIdentityChanged, player.Id.SteamId, player.Id.SerialId, identity.IdentityId);
		}
	}

	private string GetPlayerCharacter(MyPlayer player)
	{
		if (player.Identity.Character != null)
		{
			return player.Identity.Character.Entity.ToString();
		}
		return "<empty>";
	}

	private string GetControlledEntity(MyPlayer player)
	{
		if (player.Controller.ControlledEntity != null)
		{
			return player.Controller.ControlledEntity.Entity.ToString();
		}
		return "<empty>";
	}

	[Conditional("DEBUG")]
	public void WriteDebugInfo()
	{
		StackFrame frame = new StackTrace().GetFrame(1);
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			bool isLocalPlayer = player.Value.IsLocalPlayer;
			string.Concat(frame.GetMethod().Name + (isLocalPlayer ? "; Control: [L] " : "; Control: "), player.Value.Id.ToString());
			(from s in m_controlledEntities
				where s.Value == player.Value.Id
				select s.Key.ToString("X")).ToArray();
		}
		foreach (MyEntity entity in MyEntities.GetEntities())
		{
			_ = entity;
		}
	}

	[Conditional("DEBUG")]
	public void DebugDraw()
	{
		int num = 0;
		MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "Clients:", Color.GreenYellow, 0.5f);
		foreach (MyNetworkClient client in Sync.Clients.GetClients())
		{
			MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "  Id: " + client.SteamUserId + ", Name: " + client.DisplayName, Color.LightYellow, 0.5f);
		}
		MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "Online players:", Color.GreenYellow, 0.5f);
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "  PlayerId: " + player.Key.ToString() + ", Name: " + player.Value.DisplayName, Color.LightYellow, 0.5f);
		}
		MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "Player identities:", Color.GreenYellow, 0.5f);
		foreach (KeyValuePair<MyPlayer.PlayerId, long> playerIdentityId in m_playerIdentityIds)
		{
			m_players.TryGetValue(playerIdentityId.Key, out var value);
			string text = ((value == null) ? "N.A." : value.DisplayName);
			m_allIdentities.TryGetValue(playerIdentityId.Value, out var value2);
			Color color = ((value2 == null || value2.IsDead) ? Color.Salmon : Color.LightYellow);
			string text2 = ((value2 == null) ? "N.A." : value2.DisplayName);
			MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "  PlayerId: " + playerIdentityId.Key.ToString() + ", Name: " + text + "; IdentityId: " + playerIdentityId.Value + ", Name: " + text2, color, 0.5f);
		}
		MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "All identities:", Color.GreenYellow, 0.5f);
		foreach (KeyValuePair<long, MyIdentity> allIdentity in m_allIdentities)
		{
			bool isDead = allIdentity.Value.IsDead;
			Color color2 = (isDead ? Color.Salmon : Color.LightYellow);
			MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "  IdentityId: " + allIdentity.Key + ", Name: " + allIdentity.Value.DisplayName + ", State: " + (isDead ? "DEAD" : "ALIVE"), color2, 0.5f);
		}
		MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "Control:", Color.GreenYellow, 0.5f);
		foreach (KeyValuePair<long, MyPlayer.PlayerId> controlledEntity in m_controlledEntities)
		{
			MyEntities.TryGetEntityById(controlledEntity.Key, out var entity);
			Color color3 = ((entity == null) ? Color.Salmon : Color.LightYellow);
			string text3 = ((entity == null) ? "Unknown entity" : entity.ToString());
			string text4 = ((entity == null) ? "N.A." : entity.EntityId.ToString());
			m_players.TryGetValue(controlledEntity.Value, out var value3);
			string text5 = ((value3 == null) ? "N.A." : value3.DisplayName);
			MyRenderProxy.DebugDrawText2D(new Vector2(0f, (float)num++ * 13f), "  " + text3 + " controlled by " + text5 + " (entityId = " + text4 + ", playerId = " + controlledEntity.Value.ToString() + ")", color3, 0.5f);
		}
		if (MySession.Static.ControlledEntity != null && MySession.Static.ControlledEntity is MyShipController { Parent: MyCubeGrid parent })
		{
			parent.GridSystems.ControlSystem.DebugDraw((float)(++num) * 13f);
		}
	}

	public void CameraControllerSet(MyCameraControllerEnum type, long entityId, ulong steamId)
	{
		long key = TryGetIdentityId(steamId);
		if (ValidateCameraController(type, entityId, steamId))
		{
			m_currentPlayerCameras[key] = new MyCameraControllerData
			{
				CameraType = type,
				EntityId = entityId
			};
		}
	}

	private bool ValidateCameraController(MyCameraControllerEnum type, long entityId, ulong steamId)
	{
		switch (type)
		{
		case MyCameraControllerEnum.Entity:
		{
			if (entityId == 0L)
			{
				return false;
			}
			MyEntity entityById = MyEntities.GetEntityById(entityId);
			if (entityById == null)
			{
				return false;
			}
			if (!TryGetPlayerBySteamId(steamId, out var player))
			{
				return false;
			}
			if (entityById is MyCubeBlock myCubeBlock)
			{
				if (player.Controller != null && player.Controller.ControlledEntity == myCubeBlock)
				{
					return true;
				}
				if (myCubeBlock is IMyPilotable myPilotable && (myPilotable.Pilot == player.Character || player.Character == null))
				{
					return true;
				}
				if (myCubeBlock is MyCameraBlock camera)
				{
					return MyGridCameraSystem.CameraIsInRangeAndPlayerHasAccess(player.Controller.ControlledEntity, camera);
				}
			}
			else if (entityById is MyCharacter myCharacter)
			{
				if (player.Controller == null)
				{
					return false;
				}
				bool flag = player.Controller.ControlledEntity == myCharacter;
				bool flag2 = player.Controller.ControlledEntity is IMyPilotable myPilotable2 && myPilotable2.Pilot == myCharacter;
				return flag | flag2;
			}
			break;
		}
		case MyCameraControllerEnum.Spectator:
		case MyCameraControllerEnum.ThirdPersonSpectator:
		case MyCameraControllerEnum.SpectatorDelta:
		case MyCameraControllerEnum.SpectatorFixed:
		case MyCameraControllerEnum.SpectatorOrbit:
		case MyCameraControllerEnum.SpectatorFreeMouse:
			return true;
		}
		return false;
	}

	public bool GetCameraData(ulong steamId, out MyCameraControllerEnum type, out long entityId)
	{
		type = MyCameraControllerEnum.Spectator;
		entityId = 0L;
		long identityId = TryGetIdentityId(steamId);
		return GetCameraData(identityId, out type, out entityId);
	}

	public bool GetCameraData(long identityId, out MyCameraControllerEnum type, out long entityId)
	{
		type = MyCameraControllerEnum.Spectator;
		entityId = 0L;
		if (identityId == 0L)
		{
			return false;
		}
		if (!m_currentPlayerCameras.TryGetValue(identityId, out var value))
		{
			return false;
		}
		type = value.CameraType;
		entityId = value.EntityId;
		return true;
	}

	void IMyPlayerCollection.GetPlayers(List<IMyPlayer> players, Func<IMyPlayer, bool> collect)
	{
		foreach (KeyValuePair<MyPlayer.PlayerId, MyPlayer> player in m_players)
		{
			if (collect == null || collect(player.Value))
			{
				players.Add(player.Value);
			}
		}
	}

	void IMyPlayerCollection.ExtendControl(VRage.Game.ModAPI.Interfaces.IMyControllableEntity entityWithControl, IMyEntity entityGettingControl)
	{
		Sandbox.Game.Entities.IMyControllableEntity myControllableEntity = entityWithControl as Sandbox.Game.Entities.IMyControllableEntity;
		MyEntity myEntity = entityGettingControl as MyEntity;
		if (myControllableEntity != null && myEntity != null)
		{
			ExtendControl(myControllableEntity, myEntity);
		}
	}

	bool IMyPlayerCollection.HasExtendedControl(VRage.Game.ModAPI.Interfaces.IMyControllableEntity firstEntity, IMyEntity secondEntity)
	{
		Sandbox.Game.Entities.IMyControllableEntity myControllableEntity = firstEntity as Sandbox.Game.Entities.IMyControllableEntity;
		MyEntity myEntity = secondEntity as MyEntity;
		if (myControllableEntity != null && myEntity != null)
		{
			return HasExtendedControl(myControllableEntity, myEntity);
		}
		return false;
	}

	void IMyPlayerCollection.ReduceControl(VRage.Game.ModAPI.Interfaces.IMyControllableEntity entityWhichKeepsControl, IMyEntity entityWhichLoosesControl)
	{
		Sandbox.Game.Entities.IMyControllableEntity myControllableEntity = entityWhichKeepsControl as Sandbox.Game.Entities.IMyControllableEntity;
		MyEntity myEntity = entityWhichLoosesControl as MyEntity;
		if (myControllableEntity != null && myEntity != null)
		{
			ReduceControl(myControllableEntity, myEntity);
		}
	}

	void IMyPlayerCollection.RemoveControlledEntity(IMyEntity entity)
	{
		if (entity is MyEntity entity2)
		{
			RemoveControlledEntity(entity2);
		}
	}

	void IMyPlayerCollection.SetControlledEntity(ulong steamUserId, IMyEntity entity)
	{
		if (entity is MyEntity entity2)
		{
			SetControlledEntity(steamUserId, entity2);
		}
	}

	void IMyPlayerCollection.TryExtendControl(VRage.Game.ModAPI.Interfaces.IMyControllableEntity entityWithControl, IMyEntity entityGettingControl)
	{
		Sandbox.Game.Entities.IMyControllableEntity myControllableEntity = entityWithControl as Sandbox.Game.Entities.IMyControllableEntity;
		MyEntity myEntity = entityGettingControl as MyEntity;
		if (myControllableEntity != null && myEntity != null)
		{
			TryExtendControl(myControllableEntity, myEntity);
		}
	}

	bool IMyPlayerCollection.TryReduceControl(VRage.Game.ModAPI.Interfaces.IMyControllableEntity entityWhichKeepsControl, IMyEntity entityWhichLoosesControl)
	{
		Sandbox.Game.Entities.IMyControllableEntity myControllableEntity = entityWhichKeepsControl as Sandbox.Game.Entities.IMyControllableEntity;
		MyEntity myEntity = entityWhichLoosesControl as MyEntity;
		if (myControllableEntity != null && myEntity != null)
		{
			return TryReduceControl(myControllableEntity, myEntity);
		}
		return false;
	}

	IMyPlayer IMyPlayerCollection.GetPlayerControllingEntity(IMyEntity entity)
	{
		if (entity is MyEntity entity2)
		{
			MyEntityController entityController = GetEntityController(entity2);
			if (entityController != null)
			{
				return entityController.Player;
			}
		}
		return null;
	}

	void IMyPlayerCollection.GetAllIdentites(List<IMyIdentity> identities, Func<IMyIdentity, bool> collect)
	{
		foreach (KeyValuePair<long, MyIdentity> allIdentity in m_allIdentities)
		{
			if (collect == null || collect(allIdentity.Value))
			{
				identities.Add(allIdentity.Value);
			}
		}
	}

	long IMyPlayerCollection.TryGetIdentityId(ulong steamId)
	{
		return TryGetIdentityId(steamId);
	}

	public IMyPlayer TryGetIdentityId(long identity)
	{
		return TryGetPlayer(identity);
	}

	ulong IMyPlayerCollection.TryGetSteamId(long identityId)
	{
		return TryGetSteamId(identityId);
	}

	void IMyPlayerCollection.RequestChangeBalance(long identityId, long amount)
	{
		if (MyBankingSystem.Static != null)
		{
			MyBankingSystem.ChangeBalance(identityId, amount);
		}
	}
}
