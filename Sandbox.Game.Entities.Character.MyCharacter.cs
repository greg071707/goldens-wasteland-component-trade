using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Havok;
using ParallelTasks;
using Sandbox.Definitions;
using Sandbox.Engine.Analytics;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Physics;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Engine.Voxels;
using Sandbox.Game.AI;
using Sandbox.Game.Audio;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character.Components;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Inventory;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GUI;
using Sandbox.Game.GameSystems;
using Sandbox.Game.GameSystems.Electricity;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Replication.ClientStates;
using Sandbox.Game.Screens;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.Weapons;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage;
using VRage.Audio;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Components.Interfaces;
using VRage.Game.Definitions.Animation;
using VRage.Game.Entity;
using VRage.Game.Entity.UseObject;
using VRage.Game.Graphics;
using VRage.Game.Gui;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Interfaces;
using VRage.Game.Models;
using VRage.Game.ObjectBuilders;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.Game.ObjectBuilders.Components;
using VRage.Game.Utils;
using VRage.GameServices;
using VRage.Generics;
using VRage.Input;
using VRage.Library.Collections;
using VRage.Library.Utils;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRage.Profiler;
using VRage.Serialization;
using VRage.Sync;
using VRage.Utils;
using VRageMath;
using VRageRender;
using VRageRender.Animations;
using VRageRender.Import;

namespace Sandbox.Game.Entities.Character;

[MyEntityType(typeof(MyObjectBuilder_Character), true)]
public class MyCharacter : MySkinnedEntity, IMyCameraController, IMyControllableEntity, VRage.Game.ModAPI.Interfaces.IMyControllableEntity, IMyInventoryOwner, IMyUseObject, IMyDestroyableObject, IMyDecalProxy, IMyCharacter, VRage.ModAPI.IMyEntity, VRage.Game.ModAPI.Ingame.IMyEntity, IMyEventProxy, IMyEventOwner, IMyComponentOwner<MyIDModule>, IMySyncedEntity, IMyTrackTrails, IMyTargetLockingCapableEntity, IMyParallelUpdateable
{
	[Serializable]
	protected struct TrailContactProperties
	{
		protected class Sandbox_Game_Entities_Character_MyCharacter<>TrailContactProperties<>ContactEntityId<>Accessor : IMemberAccessor<TrailContactProperties, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref TrailContactProperties owner, in long value)
			{
				owner.ContactEntityId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref TrailContactProperties owner, out long value)
			{
				value = owner.ContactEntityId;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>TrailContactProperties<>ContactPosition<>Accessor : IMemberAccessor<TrailContactProperties, Vector3>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref TrailContactProperties owner, in Vector3 value)
			{
				owner.ContactPosition = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref TrailContactProperties owner, out Vector3 value)
			{
				value = owner.ContactPosition;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>TrailContactProperties<>PhysicalMaterial<>Accessor : IMemberAccessor<TrailContactProperties, MyStringHash>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref TrailContactProperties owner, in MyStringHash value)
			{
				owner.PhysicalMaterial = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref TrailContactProperties owner, out MyStringHash value)
			{
				value = owner.PhysicalMaterial;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>TrailContactProperties<>VoxelMaterial<>Accessor : IMemberAccessor<TrailContactProperties, MyStringHash>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref TrailContactProperties owner, in MyStringHash value)
			{
				owner.VoxelMaterial = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref TrailContactProperties owner, out MyStringHash value)
			{
				value = owner.VoxelMaterial;
			}
		}

		public long ContactEntityId;

		public Vector3 ContactPosition;

		public MyStringHash PhysicalMaterial;

		public MyStringHash VoxelMaterial;
	}

	[Serializable]
	public struct MyTargetData
	{
		protected class Sandbox_Game_Entities_Character_MyCharacter<>MyTargetData<>TargetId<>Accessor : IMemberAccessor<MyTargetData, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyTargetData owner, in long value)
			{
				owner.TargetId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyTargetData owner, out long value)
			{
				value = owner.TargetId;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>MyTargetData<>IsTargetLocked<>Accessor : IMemberAccessor<MyTargetData, bool>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyTargetData owner, in bool value)
			{
				owner.IsTargetLocked = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyTargetData owner, out bool value)
			{
				value = owner.IsTargetLocked;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>MyTargetData<>LockingProgress<>Accessor : IMemberAccessor<MyTargetData, float>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyTargetData owner, in float value)
			{
				owner.LockingProgress = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyTargetData owner, out float value)
			{
				value = owner.LockingProgress;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>MyTargetData<>RaycastFailedTimes<>Accessor : IMemberAccessor<MyTargetData, int>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyTargetData owner, in int value)
			{
				owner.RaycastFailedTimes = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyTargetData owner, out int value)
			{
				value = owner.RaycastFailedTimes;
			}
		}

		protected class Sandbox_Game_Entities_Character_MyCharacter<>MyTargetData<>ControlledBlockId<>Accessor : IMemberAccessor<MyTargetData, long>
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Set(ref MyTargetData owner, in long value)
			{
				owner.ControlledBlockId = value;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public virtual sealed void Get(ref MyTargetData owner, out long value)
			{
				value = owner.ControlledBlockId;
			}
		}

		public static readonly MyTargetData EmptyTargetData = new MyTargetData
		{
			TargetId = 0L,
			IsTargetLocked = false,
			LockingProgress = 0f,
			ControlledBlockId = 0L
		};

		public long TargetId;

		public bool IsTargetLocked;

		public float LockingProgress;

		public int RaycastFailedTimes;

		public long ControlledBlockId;
	}

	public delegate void ControlStateChanged(bool hasControl);

	protected sealed class SynchronizeBuildPlanner_Implementation<>VRage_Game_MyObjectBuilder_Character<>BuildPlanItem<#> : ICallSite<MyCharacter, MyObjectBuilder_Character.BuildPlanItem[], DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyObjectBuilder_Character.BuildPlanItem[] buildPlanner, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SynchronizeBuildPlanner_Implementation(buildPlanner);
		}
	}

	protected sealed class SyncCapacitySuccess<>System_Single : ICallSite<MyCharacter, float, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in float remainingCapacity, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SyncCapacitySuccess(remainingCapacity);
		}
	}

	protected sealed class EnableLightsCallback<>System_Boolean : ICallSite<MyCharacter, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool enable, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.EnableLightsCallback(enable);
		}
	}

	protected sealed class EnableBroadcasting<>System_Boolean : ICallSite<MyCharacter, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool enable, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.EnableBroadcasting(enable);
		}
	}

	protected sealed class EnableBroadcastingCallback<>System_Boolean : ICallSite<MyCharacter, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool enable, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.EnableBroadcastingCallback(enable);
		}
	}

	protected sealed class OnSuicideRequest<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSuicideRequest();
		}
	}

	protected sealed class RefreshAssetModifiers<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.RefreshAssetModifiers();
		}
	}

	protected sealed class SendSkinData<>System_Byte<#> : ICallSite<MyCharacter, byte[], DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in byte[] checkDataResult, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SendSkinData(checkDataResult);
		}
	}

	protected sealed class ChangeModel_Implementation<>System_String#VRageMath_Vector3#System_Boolean : ICallSite<MyCharacter, string, Vector3, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in string model, in Vector3 colorMaskHSV, in bool resetToDefault, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ChangeModel_Implementation(model, colorMaskHSV, resetToDefault);
		}
	}

	protected sealed class UpdateStoredGas_Implementation<>VRage_ObjectBuilders_SerializableDefinitionId#System_Single : ICallSite<MyCharacter, SerializableDefinitionId, float, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in SerializableDefinitionId gasId, in float fillLevel, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.UpdateStoredGas_Implementation(gasId, fillLevel);
		}
	}

	protected sealed class OnUpdateOxygen<>System_Single : ICallSite<MyCharacter, float, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in float oxygenAmount, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnUpdateOxygen(oxygenAmount);
		}
	}

	protected sealed class OnRefillFromBottle<>VRage_ObjectBuilders_SerializableDefinitionId : ICallSite<MyCharacter, SerializableDefinitionId, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in SerializableDefinitionId gasId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnRefillFromBottle(gasId);
		}
	}

	protected sealed class OnSecondarySoundPlay<>VRage_Audio_MyCueId : ICallSite<MyCharacter, MyCueId, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyCueId soundId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSecondarySoundPlay(soundId);
		}
	}

	protected sealed class EnablePhysics<>System_Boolean : ICallSite<MyCharacter, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool enabled, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.EnablePhysics(enabled);
		}
	}

	protected sealed class OnKillCharacter<>VRage_Game_ModAPI_MyDamageInformation#VRageMath_Vector3 : ICallSite<MyCharacter, MyDamageInformation, Vector3, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyDamageInformation damageInfo, in Vector3 lastLinearVelocity, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnKillCharacter(damageInfo, lastLinearVelocity);
		}
	}

	protected sealed class SpawnCharacterRelative<>System_Int64#VRageMath_Vector3 : ICallSite<MyCharacter, long, Vector3, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in long RelatedEntity, in Vector3 DeltaPosition, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SpawnCharacterRelative(RelatedEntity, DeltaPosition);
		}
	}

	protected sealed class ShootBeginCallback<>VRageMath_Vector3#VRage_Game_ModAPI_MyShootActionEnum#System_Boolean : ICallSite<MyCharacter, Vector3, MyShootActionEnum, bool, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in Vector3 direction, in MyShootActionEnum action, in bool doubleClick, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShootBeginCallback(direction, action, doubleClick);
		}
	}

	protected sealed class ShootEndCallback<>VRage_Game_ModAPI_MyShootActionEnum : ICallSite<MyCharacter, MyShootActionEnum, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyShootActionEnum action, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShootEndCallback(action);
		}
	}

	protected sealed class GunDoubleClickedCallback<>VRage_Game_ModAPI_MyShootActionEnum : ICallSite<MyCharacter, MyShootActionEnum, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyShootActionEnum action, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.GunDoubleClickedCallback(action);
		}
	}

	protected sealed class ShootDirectionChangeCallback<>VRageMath_Vector3 : ICallSite<MyCharacter, Vector3, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in Vector3 direction, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ShootDirectionChangeCallback(direction);
		}
	}

	protected sealed class OnSwitchAmmoMagazineRequest<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchAmmoMagazineRequest();
		}
	}

	protected sealed class OnSwitchAmmoMagazineSuccess<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchAmmoMagazineSuccess();
		}
	}

	protected sealed class SwitchToWeaponMessage<>System_Nullable`1<VRage_ObjectBuilders_SerializableDefinitionId>#System_Nullable`1<System_UInt32> : ICallSite<MyCharacter, SerializableDefinitionId?, uint?, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in SerializableDefinitionId? weapon, in uint? inventoryItemId, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SwitchToWeaponMessage(weapon, inventoryItemId);
		}
	}

	protected sealed class OnSwitchToWeaponSuccess<>System_Nullable`1<VRage_ObjectBuilders_SerializableDefinitionId>#System_Nullable`1<System_UInt32>#System_Int64 : ICallSite<MyCharacter, SerializableDefinitionId?, uint?, long, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in SerializableDefinitionId? weapon, in uint? inventoryItemId, in long weaponEntityId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchToWeaponSuccess(weapon, inventoryItemId, weaponEntityId);
		}
	}

	protected sealed class OnAnimationCommand<>Sandbox_Game_Entities_MyAnimationCommand : ICallSite<MyCharacter, MyAnimationCommand, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in MyAnimationCommand command, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnAnimationCommand(command);
		}
	}

	protected sealed class OnAnimationEvent<>System_String#System_String<#> : ICallSite<MyCharacter, string, string[], DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in string eventName, in string[] layers, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnAnimationEvent(eventName, layers);
		}
	}

	protected sealed class OnRagdollTransformsUpdate<>System_Int32#VRageMath_Vector3<#>#VRageMath_Quaternion<#>#VRageMath_Quaternion#VRageMath_Vector3 : ICallSite<MyCharacter, int, Vector3[], Quaternion[], Quaternion, Vector3, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in int transformsCount, in Vector3[] transformsPositions, in Quaternion[] transformsOrientations, in Quaternion worldOrientation, in Vector3 worldPosition, in DBNull arg6)
		{
			@this.OnRagdollTransformsUpdate(transformsCount, transformsPositions, transformsOrientations, worldOrientation, worldPosition);
		}
	}

	protected sealed class OnSwitchHelmet<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.OnSwitchHelmet();
		}
	}

	protected sealed class SwitchJetpack<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.SwitchJetpack();
		}
	}

	protected sealed class DamageDone<>System_Int32 : ICallSite<MyCharacter, int, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in int damageDone, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DamageDone(damageDone);
		}
	}

	protected sealed class IsDrillingAnObjectSync<>System_Boolean : ICallSite<MyCharacter, bool, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool isDrilling, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.IsDrillingAnObjectSync(isDrilling);
		}
	}

	protected sealed class EnableIronsightCallback<>System_Boolean#System_Boolean#System_Boolean#System_Boolean#System_Boolean : ICallSite<MyCharacter, bool, bool, bool, bool, bool, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in bool enable, in bool newKeyPress, in bool changeCamera, in bool hideCrosshairWhenAiming, in bool forceChangeCamera, in DBNull arg6)
		{
			@this.EnableIronsightCallback(enable, newKeyPress, changeCamera, hideCrosshairWhenAiming, forceChangeCamera);
		}
	}

	protected sealed class Jump<>VRageMath_Vector3 : ICallSite<MyCharacter, Vector3, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in Vector3 moveIndicator, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.Jump(moveIndicator);
		}
	}

	protected sealed class UnequipWeapon<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.UnequipWeapon();
		}
	}

	protected sealed class ActivateSnap<>System_Int64 : ICallSite<MyCharacter, long, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in long targetId, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ActivateSnap(targetId);
		}
	}

	protected sealed class ReloadServer<> : ICallSite<MyCharacter, DBNull, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in DBNull arg1, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.ReloadServer();
		}
	}

	protected sealed class CreateBurrowingParticleFX_Client<>VRageMath_Vector3D : ICallSite<MyCharacter, Vector3D, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in Vector3D position, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.CreateBurrowingParticleFX_Client(position);
		}
	}

	protected sealed class DeleteBurrowingParticleFX_Client<>VRageMath_Vector3D : ICallSite<MyCharacter, Vector3D, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in Vector3D position, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.DeleteBurrowingParticleFX_Client(position);
		}
	}

	protected sealed class TriggerAnimationEvent<>System_String : ICallSite<MyCharacter, string, DBNull, DBNull, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in MyCharacter @this, in string eventName, in DBNull arg2, in DBNull arg3, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			@this.TriggerAnimationEvent(eventName);
		}
	}

	protected class m_dynamicRangeDistance<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType dynamicRangeDistance;
			ISyncType result = (dynamicRangeDistance = new Sync<MyDynamicRangePair, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_dynamicRangeDistance = (Sync<MyDynamicRangePair, SyncDirection.FromServer>)dynamicRangeDistance;
			return result;
		}
	}

	protected class m_recoilData<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType recoilData;
			ISyncType result = (recoilData = new Sync<MyRecoilDataCollection, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_recoilData = (Sync<MyRecoilDataCollection, SyncDirection.FromServer>)recoilData;
			return result;
		}
	}

	protected class m_enableBroadcastingPlayerToggle<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType enableBroadcastingPlayerToggle;
			ISyncType result = (enableBroadcastingPlayerToggle = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_enableBroadcastingPlayerToggle = (Sync<bool, SyncDirection.FromServer>)enableBroadcastingPlayerToggle;
			return result;
		}
	}

	protected class m_bootsState<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType bootsState;
			ISyncType result = (bootsState = new Sync<MyBootsState, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_bootsState = (Sync<MyBootsState, SyncDirection.FromServer>)bootsState;
			return result;
		}
	}

	protected class m_currentAmmoCount<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentAmmoCount;
			ISyncType result = (currentAmmoCount = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_currentAmmoCount = (Sync<int, SyncDirection.FromServer>)currentAmmoCount;
			return result;
		}
	}

	protected class m_currentMagazineAmmoCount<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType currentMagazineAmmoCount;
			ISyncType result = (currentMagazineAmmoCount = new Sync<int, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_currentMagazineAmmoCount = (Sync<int, SyncDirection.FromServer>)currentMagazineAmmoCount;
			return result;
		}
	}

	protected class m_aimedGrid<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType aimedGrid;
			ISyncType result = (aimedGrid = new Sync<long, SyncDirection.BothWays>(P_1, P_2));
			((MyCharacter)P_0).m_aimedGrid = (Sync<long, SyncDirection.BothWays>)aimedGrid;
			return result;
		}
	}

	protected class m_aimedBlock<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType aimedBlock;
			ISyncType result = (aimedBlock = new Sync<Vector3I, SyncDirection.BothWays>(P_1, P_2));
			((MyCharacter)P_0).m_aimedBlock = (Sync<Vector3I, SyncDirection.BothWays>)aimedBlock;
			return result;
		}
	}

	protected class m_controlInfo<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType controlInfo;
			ISyncType result = (controlInfo = new Sync<MyPlayer.PlayerId, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_controlInfo = (Sync<MyPlayer.PlayerId, SyncDirection.FromServer>)controlInfo;
			return result;
		}
	}

	protected class m_canSprint<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType canSprint;
			ISyncType result = (canSprint = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_canSprint = (Sync<bool, SyncDirection.FromServer>)canSprint;
			return result;
		}
	}

	protected class m_characterSpeedDebuff<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType characterSpeedDebuff;
			ISyncType result = (characterSpeedDebuff = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_characterSpeedDebuff = (Sync<float, SyncDirection.FromServer>)characterSpeedDebuff;
			return result;
		}
	}

	protected class m_targetData<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType targetData;
			ISyncType result = (targetData = new Sync<MyTargetData, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).m_targetData = (Sync<MyTargetData, SyncDirection.FromServer>)targetData;
			return result;
		}
	}

	protected class m_localHeadPosition<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType localHeadPosition;
			ISyncType result = (localHeadPosition = new Sync<Vector3, SyncDirection.BothWays>(P_1, P_2));
			((MyCharacter)P_0).m_localHeadPosition = (Sync<Vector3, SyncDirection.BothWays>)localHeadPosition;
			return result;
		}
	}

	protected class m_animLeaning<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType animLeaning;
			ISyncType result = (animLeaning = new Sync<float, SyncDirection.BothWays>(P_1, P_2));
			((MyCharacter)P_0).m_animLeaning = (Sync<float, SyncDirection.BothWays>)animLeaning;
			return result;
		}
	}

	protected class EnvironmentOxygenLevelSync<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType environmentOxygenLevelSync;
			ISyncType result = (environmentOxygenLevelSync = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).EnvironmentOxygenLevelSync = (Sync<float, SyncDirection.FromServer>)environmentOxygenLevelSync;
			return result;
		}
	}

	protected class OxygenLevelAtCharacterLocation<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType oxygenLevelAtCharacterLocation;
			ISyncType result = (oxygenLevelAtCharacterLocation = new Sync<float, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).OxygenLevelAtCharacterLocation = (Sync<float, SyncDirection.FromServer>)oxygenLevelAtCharacterLocation;
			return result;
		}
	}

	protected class OxygenSourceGridEntityId<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType oxygenSourceGridEntityId;
			ISyncType result = (oxygenSourceGridEntityId = new Sync<long, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).OxygenSourceGridEntityId = (Sync<long, SyncDirection.FromServer>)oxygenSourceGridEntityId;
			return result;
		}
	}

	protected class IsReloading<>SyncComposer : ISyncComposer
	{
		public virtual sealed ISyncType Compose(object P_0, int P_1, ISerializerInfo P_2)
		{
			ISyncType isReloading;
			ISyncType result = (isReloading = new Sync<bool, SyncDirection.FromServer>(P_1, P_2));
			((MyCharacter)P_0).IsReloading = (Sync<bool, SyncDirection.FromServer>)isReloading;
			return result;
		}
	}

	private class Sandbox_Game_Entities_Character_MyCharacter<>Actor : IActivator, IActivator<MyCharacter>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyCharacter();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyCharacter CreateInstance()
		{
			return new MyCharacter();
		}

		MyCharacter IActivator<MyCharacter>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	private bool m_isInFirstPersonView = true;

	private MyZoomModeEnum m_zoomMode;

	private bool m_forceFirstPersonCamera;

	private static readonly Vector3[] m_defaultColors = new Vector3[7]
	{
		new Vector3(0f, -1f, 0f),
		new Vector3(0f, -0.96f, -0.5f),
		new Vector3(0.575f, 0.15f, 0.2f),
		new Vector3(0.333f, -0.33f, -0.05f),
		new Vector3(0f, 0f, 0.05f),
		new Vector3(0f, -0.8f, 0.6f),
		new Vector3(0.122f, 0.05f, 0.46f)
	};

	public static readonly string DefaultModel = "Default_Astronaut";

	private static readonly float ROTATION_SPEED_CLASSIC = 1f;

	private static readonly float ROTATION_SPEED_IRONSIGHTS = 0.6f;

	private const string ANIM_EVENT_NAME_MAGAZINE_PLUG = "MagazinePlug";

	private const string ANIM_EVENT_NAME_MAGAZINE_UNPLUG = "MagazineUnplug";

	private static readonly float DYNAMIC_RANGE_MAX_DISTANCE = 20f;

	private static List<VertexArealBoneIndexWeight> m_boneIndexWeightTmp;

	[ThreadStatic]
	private static MyCharacterHitInfo m_hitInfoTmp;

	public const float CAMERA_NEAR_DISTANCE = 60f;

	internal const float CHARACTER_X_ROTATION_SPEED = 0.13f;

	private const float CHARACTER_Y_ROTATION_FACTOR = 0.02f;

	private const float WALK_THRESHOLD = 0.4f;

	private const float SPRINT_THRESHOLD = 1.6f;

	private const float SPRINT_X_TOLERANCE = 0.1f;

	public const float MINIMAL_SPEED = 0.001f;

	private const float JUMP_DURATION = 0.55f;

	private const float JUMP_TIME = 1f;

	private const float JUMPING_SUPPORT_DISTANCE = 0f;

	private const float LANDING_SUPPORT_DISTANCE = 0.1f;

	private const float SHOT_TIME = 0.1f;

	private const float FALL_TIME = 0.3f;

	private const float RESPAWN_TIME = 5f;

	internal const float MIN_HEAD_LOCAL_X_ANGLE = -89.9f;

	internal const float MAX_HEAD_LOCAL_X_ANGLE = 89f;

	private const float FOOTPRINT_DISTANCE = 5.6f;

	private bool m_forceStandingFootprints;

	internal const float MIN_HEAD_LOCAL_Y_ANGLE_ON_LADDER = -89.9f;

	internal const float MAX_HEAD_LOCAL_Y_ANGLE_ON_LADDER = 89f;

	public const int HK_CHARACTER_FLYING = 5;

	private const float AERIAL_CONTROL_FORCE_MULTIPLIER = 0.062f;

	public static float MAX_SHAKE_DAMAGE = 90f;

	public const float REFLECTOR_RANGE = 35f;

	public const float REFLECTOR_CONE_ANGLE = 0.373f;

	public const float REFLECTOR_BILLBOARD_LENGTH = 40f;

	public const float REFLECTOR_BILLBOARD_THICKNESS = 6f;

	public static Vector4 REFLECTOR_COLOR = Vector4.One;

	public static float REFLECTOR_FALLOFF = 1f;

	public static float REFLECTOR_GLOSS_FACTOR = 1f;

	public static float REFLECTOR_DIFFUSE_FACTOR = 3.14f;

	public static float REFLECTOR_INTENSITY = 25f;

	public static Vector4 POINT_COLOR = Vector4.One;

	public static float POINT_FALLOFF = 0.3f;

	public static float POINT_GLOSS_FACTOR = 1f;

	public static float POINT_DIFFUSE_FACTOR = 3.14f;

	public static float POINT_LIGHT_INTENSITY = 0.5f;

	public static float POINT_LIGHT_RANGE = 1.08f;

	public static bool LIGHT_PARAMETERS_CHANGED = false;

	public const float LIGHT_GLARE_MAX_DISTANCE_SQR = 1600f;

	private static MyStringId m_stringIdHit = MyStringId.GetOrCompute("Hit");

	public static MyHudNotification OutOfAmmoNotification;

	private static readonly List<uint> m_tmpIds = new List<uint>();

	private float m_currentShotTime;

	private float m_currentShootPositionTime;

	private float m_cameraDistance;

	private float m_currentSpeed;

	private Vector3 m_currentMovementDirection = Vector3.Zero;

	private float m_currentDecceleration;

	private float m_currentJumpTime;

	private float m_frictionBeforeJump = 1.3f;

	private bool m_assetModifiersLoaded;

	private Color m_relationMarkColor = Color.White;

	private int m_headBoneIndex = -1;

	private int m_camera3rdBoneIndex = -1;

	private int m_leftHandIKStartBone = -1;

	private int m_leftHandIKEndBone = -1;

	private int m_rightHandIKStartBone = -1;

	private int m_rightHandIKEndBone = -1;

	private int m_leftUpperarmBone = -1;

	private int m_leftForearmBone = -1;

	private int m_rightUpperarmBone = -1;

	private int m_rightForearmBone = -1;

	private int m_leftHandItemBone = -1;

	private int m_rightHandItemBone = -1;

	private int m_spineBone = -1;

	protected bool m_characterBoneCapsulesReady;

	private bool m_animationCommandsEnabled = true;

	private float m_currentAnimationChangeDelay;

	private float SAFE_DELAY_FOR_ANIMATION_BLEND = 0.1f;

	private MyEntity m_leftHandItem;

	private MyHandItemDefinition m_handItemDefinition;

	private float m_currentWalkDelay;

	private float m_canPlayImpact;

	private MyStringHash m_physicalMaterialHash;

	private long m_deadPlayerIdentityId = -1L;

	private Vector3 m_gravity = Vector3.Zero;

	private bool m_resolveHighlightOverlap;

	private bool m_parallelDynamicRangeRunning;

	private Vector3D m_dynamicRangeStart = Vector3D.Zero;

	private Vector3D m_positionPreviousFrame;

	private int m_weaponBone = -1;

	private float m_currentHandItemWalkingBlend;

	private float m_currentHandItemShootBlend;

	private float m_currentLootingCounter;

	private MyEntityCameraSettings m_cameraSettingsWhenAlive;

	private bool m_useAnimationForWeapon = true;

	private long m_relativeDampeningEntityInit;

	private MyCharacterDefinition m_characterDefinition;

	private bool m_targetFromCamera;

	private MyCharacterBreath m_breath;

	private MyGuiScreenBase m_InventoryScreen;

	private MyCharacterClientState m_lastClientState;

	private MyEntity m_relativeDampeningEntity;

	private IMyHandheldGunObject<MyDeviceBase> m_currentWeapon;

	private bool m_usingByPrimary;

	private float m_headLocalXAngle;

	private float m_headLocalYAngle;

	private bool m_headRenderingEnabled = true;

	private bool m_moveAndRotateStopped;

	private bool m_moveAndRotateCalled;

	private readonly Sync<MyDynamicRangePair, SyncDirection.FromServer> m_dynamicRangeDistance;

	private readonly Sync<MyRecoilDataCollection, SyncDirection.FromServer> m_recoilData;

	private readonly Sync<bool, SyncDirection.FromServer> m_enableBroadcastingPlayerToggle;

	private readonly Sync<MyBootsState, SyncDirection.FromServer> m_bootsState;

	private readonly Sync<int, SyncDirection.FromServer> m_currentAmmoCount;

	private readonly Sync<int, SyncDirection.FromServer> m_currentMagazineAmmoCount;

	private readonly Sync<long, SyncDirection.BothWays> m_aimedGrid;

	private readonly Sync<Vector3I, SyncDirection.BothWays> m_aimedBlock;

	private readonly Sync<MyPlayer.PlayerId, SyncDirection.FromServer> m_controlInfo;

	private readonly Sync<bool, SyncDirection.FromServer> m_canSprint;

	private readonly Sync<float, SyncDirection.FromServer> m_characterSpeedDebuff;

	private readonly Sync<MyTargetData, SyncDirection.FromServer> m_targetData;

	private readonly Sync<Vector3, SyncDirection.BothWays> m_localHeadPosition;

	private readonly Sync<float, SyncDirection.BothWays> m_animLeaning;

	private float m_botLeaning;

	internal readonly Sync<float, SyncDirection.FromServer> EnvironmentOxygenLevelSync;

	internal readonly Sync<float, SyncDirection.FromServer> OxygenLevelAtCharacterLocation;

	internal readonly Sync<long, SyncDirection.FromServer> OxygenSourceGridEntityId;

	public Sync<bool, SyncDirection.FromServer> IsReloading;

	private bool m_lastGetViewWasDead;

	private MatrixD m_getViewAliveWorldMatrix = Matrix.Identity;

	private Vector3D m_crosshairPoint;

	private Vector3D m_aimedPoint;

	public bool UpdateRotationsOverride;

	public Vector3D? OriginalSpawnPoint;

	public MyStringHash CauseOfDeath = MyDamageType.Unknown;

	public MyStringHash? DeathMessage;

	public ulong TimeOfDeath = MySandboxGame.Static.SimulationFrameCounter;

	public float CharacterGeneralDamageModifier = 1f;

	public float RotationSpeed = 0.13f;

	private const double MIN_FORCE_PREDICTION_DURATION = 10.0;

	private bool m_forceDisablePrediction;

	private double m_forceDisablePredictionTime;

	public float WeldingSpeedMultiplier = 1f;

	public float GrindingSpeedMultiplier = 1f;

	public float MovementSpeedMultiplier = 1f;

	private CapsuleD[] m_bodyCapsules = new CapsuleD[1];

	private MatrixD m_headMatrix = MatrixD.CreateTranslation(0.0, 1.65, 0.0);

	private MyHudNotification m_pickupObjectNotification;

	private HkCharacterStateType m_currentCharacterState;

	private bool m_isFalling;

	private bool m_isFallingAnimationPlayed;

	private float m_currentFallingTime;

	private bool m_crouchAfterFall;

	private string m_characterModel;

	private MyBattery m_suitBattery;

	private MyResourceDistributorComponent m_suitResourceDistributor;

	private float m_outsideTemperature;

	private bool m_jetpackRunning;

	private List<MyPhysics.HitInfo> m_hitList = new List<MyPhysics.HitInfo>();

	public string Gender;

	private MyResourceSinkComponent m_sinkComp;

	private MyEntity m_topGrid;

	private VRage.ModAPI.IMyEntity m_usingEntity;

	private bool m_enableBag = true;

	private float m_currentLightPower;

	private float m_lightPowerFromProducer;

	private float m_lightTurningOnSpeed = 0.05f;

	private float m_lightTurningOffSpeed = 0.05f;

	private bool m_lightEnabled = true;

	private float m_currentHeadAnimationCounter;

	private float m_currentLocalHeadAnimation = -1f;

	private float m_localHeadAnimationLength = -1f;

	private Vector2? m_localHeadAnimationX;

	private Vector2? m_localHeadAnimationY;

	private List<MyBoneCapsuleInfo> m_bodyCapsuleInfo = new List<MyBoneCapsuleInfo>();

	private HashSet<uint> m_shapeContactPoints = new HashSet<uint>();

	private float m_currentRespawnCounter;

	private MyHudNotification m_respawnNotification;

	private MyHudNotification m_notEnoughStatNotification;

	private MyStringHash manipulationToolId = MyStringHash.GetOrCompute("ManipulationTool");

	private Queue<Vector3> m_bobQueue = new Queue<Vector3>();

	private bool m_dieAfterSimulation;

	private Vector3? m_deathLinearVelocityFromSever;

	private MyMagneticBootsOnGridSmoothing m_magBootsOnGridSmoothing;

	public IMyBot m_botLogic;

	private List<IMyNetworkCommand> m_cachedCommands;

	private Vector3 m_previousLinearVelocity;

	private Vector3D m_previousPosition;

	private bool m_stepLeft;

	private bool[] m_isShooting;

	private bool[] m_shootAwaitsReloadSync;

	public Vector3 ShootDirection = Vector3.One;

	private bool m_shootDoubleClick;

	private long m_lastShootDirectionUpdate;

	private long m_closestParentId;

	private MyIDModule m_idModule = new MyIDModule(0L, MyOwnershipShareModeEnum.Faction);

	private MyDefinitionId? m_equippedSeedItemId;

	private float? m_savedHealth;

	private float m_characterFeetOffset;

	private float m_targetCharacterFeetOffset;

	private readonly MyStringHash m_footStepStringHash = MyStringHash.GetOrCompute("Footprint");

	private readonly MyStringHash m_footStepMirroredStringHash = MyStringHash.GetOrCompute("Footprintmirrored");

	private const float DEAD_BODY_PLACEMENT_Y_INCREMENTS = 0.1f;

	private bool m_wasInFirstPerson;

	private bool m_isInFirstPerson;

	private bool m_wasInThirdPersonBeforeIronSight;

	private List<HkBodyCollision> m_physicsCollisionResults;

	private List<MyEntity> m_supportedEntitiesTmp = new List<MyEntity>();

	private bool m_needsUpdateBoots;

	private MyControllerInfo m_info = new MyControllerInfo();

	private MyDefinitionId? m_endShootAutoswitch;

	private MyDefinitionId? m_autoswitch;

	private MatrixD m_lastCorrectSpectatorCamera;

	private float m_squeezeDamageTimer;

	private const float m_weaponMinAmp = 1.1237783f;

	private const float m_weaponMaxAmp = 1.217867f;

	private const float m_weaponMedAmp = 1.1708226f;

	private const float m_weaponRunMedAmp = 1.1287668f;

	private Quaternion m_weaponMatrixOrientationBackup;

	public Action<VRage.ModAPI.IMyEntity, VRage.ModAPI.IMyEntity> IsUsingChanged;

	private MyCharacterMovementFlags m_movementFlags;

	private MyCharacterMovementFlags m_netMovementFlags;

	private MyCharacterMovementFlags m_previousMovementFlags;

	private bool m_movementsFlagsChanged;

	private MyCharacterMovementEnum m_currentMovementState;

	private MyCharacterMovementEnum m_previousMovementState;

	private MyCharacterMovementEnum m_previousNetworkMovementState;

	private List<HkBodyCollision> m_penetrationList = new List<HkBodyCollision>();

	private float m_headMovementXOffset;

	private float m_headMovementYOffset;

	private float m_maxHeadMovementOffset = 3f;

	private float m_headMovementStep = 0.1f;

	private List<MyPhysics.HitInfo> m_enemyIndicatorHitInfos = new List<MyPhysics.HitInfo>();

	private bool m_parallelEnemyIndicatorRunning;

	private Vector3D m_lastProceduralGeneratorPosition = Vector3D.PositiveInfinity;

	public static readonly string TRACK_KEY_RELOAD = "reload";

	private List<MyCharacterComponent> m_characterComponents = new List<MyCharacterComponent>();

	private bool m_characterComponentsNeedUpdateBefore = true;

	private bool m_characterComponentsNeedUpdateBeforeParallel = true;

	private bool m_shouldPositionMagazine;

	private bool m_arePlayerMarkersSet;

	private static List<MyEntity> m_supportingEntities;

	private static readonly string MAGAZINE_DUMMY_BONE_NAME = "MagazineDummy_01";

	private static readonly string CHEST_DUMMY_BONE_NAME = "SE_RigSpine4";

	private static string TopBody = "LeftHand RightHand LeftFingers RightFingers Head Spine";

	private bool m_resetWeaponAnimationState;

	private Quaternion m_lastRotation;

	private static Dictionary<Vector3D, MyParticleEffect> m_burrowEffectTable = new Dictionary<Vector3D, MyParticleEffect>();

	private int m_magazineDummyBone;

	private int m_chestDummyBone;

	private int m_wasOnLadder;

	private readonly Vector3[] m_animationSpeedFilter = new Vector3[4];

	private int m_animationSpeedFilterCursor;

	private float m_walkRunSpeed = 4f;

	private float m_runSprintSpeed = 8.5f;

	private bool m_reloadHandSimulationState = true;

	private bool m_isReloadingPrevious;

	private bool m_shouldPositionHandPrevious;

	public IReadOnlyList<MyIdentity.BuildPlanItem> BuildPlanner
	{
		get
		{
			if (GetIdentity() == null)
			{
				return null;
			}
			return GetIdentity().BuildPlanner;
		}
	}

	public MyZoomModeEnum ZoomMode
	{
		get
		{
			return m_zoomMode;
		}
		set
		{
			if (m_zoomMode != value)
			{
				m_zoomMode = value;
				if (m_zoomMode == MyZoomModeEnum.IronSight && AimAssistComponent != null)
				{
					AimAssistComponent.IsAimAssistSnapAllowed = true;
				}
			}
		}
	}

	public bool IsInFirstPersonView
	{
		get
		{
			return m_isInFirstPersonView;
		}
		set
		{
			if (!value && !MySession.Static.Settings.Enable3rdPersonView)
			{
				m_isInFirstPersonView = true;
			}
			else if (Definition.EnableFirstPersonView)
			{
				m_isInFirstPersonView = value;
				ResetHeadRotation();
				if (!m_isInFirstPersonView && ZoomMode == MyZoomModeEnum.IronSight)
				{
					EnableIronsight(enable: false, newKeyPress: false, changeCamera: true);
				}
				SwitchCameraIronSightChanges();
			}
			else
			{
				m_isInFirstPersonView = false;
			}
		}
	}

	public bool EnableFirstPersonView
	{
		get
		{
			return Definition.EnableFirstPersonView;
		}
		set
		{
		}
	}

	public bool ForceFirstPersonCamera
	{
		get
		{
			if (!IsDead)
			{
				if (!m_forceFirstPersonCamera)
				{
					return MyThirdPersonSpectator.Static.IsCameraForced();
				}
				return true;
			}
			return false;
		}
		set
		{
			m_forceFirstPersonCamera = !IsDead & value;
		}
	}

	bool IMyCameraController.IsInFirstPersonView
	{
		get
		{
			return IsInFirstPersonView;
		}
		set
		{
			IsInFirstPersonView = value;
		}
	}

	bool IMyCameraController.ForceFirstPersonCamera
	{
		get
		{
			return ForceFirstPersonCamera;
		}
		set
		{
			ForceFirstPersonCamera = value;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ForceFirstPersonCamera
	{
		get
		{
			return ForceFirstPersonCamera;
		}
		set
		{
			ForceFirstPersonCamera = value;
		}
	}

	bool IMyCameraController.AllowCubeBuilding => true;

	public Vector3D AimedPoint
	{
		get
		{
			return m_aimedPoint;
		}
		set
		{
			m_aimedPoint = value;
		}
	}

	public MyEntity ManipulatedEntity { get; set; }

	public float CurrentJump => m_currentJumpTime;

	public MyToolbarType ToolbarType => MyToolbarType.Character;

	public bool CanSwitchLandingGears => false;

	public bool UseDamageSystem { get; private set; }

	public MyCharacterBreath Breath => m_breath;

	public float CharacterAccumulatedDamage { get; set; }

	public MyTrailProperties LastTrail { get; set; }

	internal Sandbox.Game.Entities.Character.Components.IMyCharacterAimAssistComponent AimAssistComponent
	{
		get
		{
			if (Components.TryGet<Sandbox.ModAPI.IMyCharacterAimAssistComponent>(out var component))
			{
				return component as Sandbox.Game.Entities.Character.Components.IMyCharacterAimAssistComponent;
			}
			return null;
		}
	}

	internal bool CanJump { get; set; }

	internal float CurrentWalkDelay
	{
		get
		{
			return m_currentWalkDelay;
		}
		set
		{
			m_currentWalkDelay = value;
		}
	}

	public bool IsCrouching => m_currentMovementState.GetMode() == 2;

	public bool IsSprinting => m_currentMovementState == MyCharacterMovementEnum.Sprinting;

	public bool IsFalling
	{
		get
		{
			MyCharacterMovementEnum currentMovementState = GetCurrentMovementState();
			if (m_isFalling)
			{
				return currentMovementState != MyCharacterMovementEnum.Flying;
			}
			return false;
		}
	}

	public bool ShouldRecoilRotate
	{
		get
		{
			MyCharacterMovementEnum currentMovementState = GetCurrentMovementState();
			if (currentMovementState != MyCharacterMovementEnum.Flying)
			{
				if (currentMovementState == MyCharacterMovementEnum.Falling && Physics != null && Physics.CharacterProxy != null)
				{
					return Physics.CharacterProxy.Gravity.LengthSquared() < 0.001f;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsJumping => m_currentMovementState == MyCharacterMovementEnum.Jump;

	public bool IsMagneticBootsEnabled
	{
		get
		{
			if (!IsJumping && !IsOnLadder && !IsFalling && Physics != null && Physics.CharacterProxy != null && Physics.CharacterProxy.Gravity.LengthSquared() < 0.001f)
			{
				return !JetpackRunning;
			}
			return false;
		}
	}

	public bool IsMagneticBootsActive
	{
		get
		{
			if (IsMagneticBootsEnabled)
			{
				return (MyBootsState)m_bootsState == MyBootsState.Enabled;
			}
			return false;
		}
	}

	public long DeadPlayerIdentityId => m_deadPlayerIdentityId;

	public Vector3 ColorMask
	{
		get
		{
			return base.Render.ColorMaskHsv;
		}
		set
		{
			ChangeModelAndColor(ModelName, value);
		}
	}

	public string ModelName
	{
		get
		{
			return m_characterModel;
		}
		set
		{
			ChangeModelAndColor(value, ColorMask);
		}
	}

	public IMyHandheldGunObject<MyDeviceBase> CurrentWeapon => m_currentWeapon;

	public IMyHandheldGunObject<MyDeviceBase> LeftHandItem => m_leftHandItem as IMyHandheldGunObject<MyDeviceBase>;

	public IMyControllableEntity CurrentRemoteControl { get; set; }

	public MyBattery SuitBattery => m_suitBattery;

	public override string DisplayNameText => DisplayName;

	public static bool CharactersCanDie
	{
		get
		{
			if (MySession.Static.CreativeMode)
			{
				return MyFakes.CHARACTER_CAN_DIE_EVEN_IN_CREATIVE_MODE;
			}
			return true;
		}
	}

	public bool CharacterCanDie
	{
		get
		{
			if (!CharactersCanDie)
			{
				if (ControllerInfo.Controller != null)
				{
					return ControllerInfo.Controller.Player.Id.SerialId != 0;
				}
				return false;
			}
			return true;
		}
	}

	public override Vector3D LocationForHudMarker => base.LocationForHudMarker + WorldMatrix.Up * 2.1;

	public new MyPhysicsBody Physics
	{
		get
		{
			return base.Physics as MyPhysicsBody;
		}
		set
		{
			base.Physics = value;
		}
	}

	public MyPhysicsBody AimAssistPhysics => AimAssistComponent?.AimAssistPhysics;

	public bool CanSprint
	{
		get
		{
			return m_canSprint;
		}
		set
		{
			m_canSprint.Value = value;
		}
	}

	public Vector3 Gravity => m_gravity;

	public int LastFrameWhenDrilling { get; set; }

	public override UpdateDurationType UpdateDuration => UpdateDurationType.LongTime;

	public bool IsIronSighted => ZoomMode == MyZoomModeEnum.IronSight;

	public int WeaponBone => m_weaponBone;

	public bool IsClientPredicted { get; private set; }

	public bool ForceDisablePrediction
	{
		get
		{
			return m_forceDisablePrediction;
		}
		set
		{
			m_forceDisablePrediction = value;
			m_forceDisablePredictionTime = MySandboxGame.Static.SimulationTime.Seconds;
		}
	}

	public bool AlwaysDisablePrediction { get; set; }

	public bool HeadRenderingEnabled => m_headRenderingEnabled;

	public float HeadLocalXAngle
	{
		get
		{
			if (!m_headLocalXAngle.IsValid())
			{
				return 0f;
			}
			return m_headLocalXAngle;
		}
		set
		{
			m_headLocalXAngle = (value.IsValid() ? MathHelper.Clamp(value, -89.9f, 89f) : 0f);
		}
	}

	public float HeadLocalYAngle
	{
		get
		{
			return m_headLocalYAngle;
		}
		set
		{
			if (IsOnLadder && IsInFirstPersonView)
			{
				m_headLocalYAngle = MathHelper.Clamp(value, -89.9f, 89f);
			}
			else
			{
				m_headLocalYAngle = value;
			}
		}
	}

	public MyHandItemDefinition HandItemDefinition => m_handItemDefinition;

	public bool ShouldSupressShootAnimation
	{
		get
		{
			if (m_currentWeapon == null)
			{
				return false;
			}
			return m_currentWeapon.SupressShootAnimation();
		}
	}

	public HkCharacterStateType CharacterGroundState => m_currentCharacterState;

	public bool JetpackRunning
	{
		get
		{
			if (JetpackComp != null)
			{
				return JetpackComp.Running;
			}
			return false;
		}
	}

	public bool DampenersEnabled
	{
		get
		{
			if (JetpackComp != null)
			{
				return JetpackComp.DampenersEnabled;
			}
			return false;
		}
	}

	internal MyResourceDistributorComponent SuitRechargeDistributor
	{
		get
		{
			return m_suitResourceDistributor;
		}
		set
		{
			if (Components.Contains(typeof(MyResourceDistributorComponent)))
			{
				Components.Remove<MyResourceDistributorComponent>();
			}
			Components.Add(value);
			m_suitResourceDistributor = value;
		}
	}

	public MyResourceSinkComponent SinkComp
	{
		get
		{
			return m_sinkComp;
		}
		set
		{
			m_sinkComp = value;
		}
	}

	public bool IsElectricityDisrupted
	{
		get
		{
			if (Components.TryGet<MyEmpCharacterComponent>(out var component))
			{
				return component.IsDisrupted;
			}
			return false;
		}
	}

	public bool EnabledBag => m_enableBag;

	public SyncType SyncType { get; set; }

	public float CurrentLightPower => m_currentLightPower;

	public float CurrentRespawnCounter => m_currentRespawnCounter;

	internal MyRadioReceiver RadioReceiver
	{
		get
		{
			return (MyRadioReceiver)Components.Get<MyDataReceiver>();
		}
		private set
		{
			Components.Add((MyDataReceiver)value);
		}
	}

	public MyRadioBroadcaster RadioBroadcaster
	{
		get
		{
			return (MyRadioBroadcaster)Components.Get<MyDataBroadcaster>();
		}
		private set
		{
			Components.Add((MyDataBroadcaster)value);
		}
	}

	public StringBuilder CustomNameWithFaction { get; private set; }

	public IMyBot BotLogic
	{
		get
		{
			return m_botLogic;
		}
		set
		{
			if (m_botLogic != value)
			{
				IMyBot botLogic = m_botLogic;
				m_botLogic = value;
				OnBotLogicChanged.InvokeIfNotNull(botLogic, value);
			}
		}
	}

	internal new MyRenderComponentCharacter Render
	{
		get
		{
			return base.Render as MyRenderComponentCharacter;
		}
		set
		{
			base.Render = value;
		}
	}

	public MyCharacterSoundComponent SoundComp
	{
		get
		{
			return Components.Get<MyCharacterSoundComponent>();
		}
		set
		{
			if (Components.Has<MyCharacterSoundComponent>())
			{
				Components.Remove<MyCharacterSoundComponent>();
			}
			Components.Add(value);
		}
	}

	public MyTargetFocusComponent TargetFocusComp => Components.Get<MyTargetFocusComponent>();

	public MyTargetLockingComponent TargetLockingComp => Components.Get<MyTargetLockingComponent>();

	public bool IsHandWeaponTargetLockingCapable
	{
		get
		{
			if (!IsDead && UsingEntity == null)
			{
				return CurrentWeapon?.IsTargetLockingCapable ?? false;
			}
			return false;
		}
	}

	public bool IsHandWeaponTargetLockingActive
	{
		get
		{
			if (IsHandWeaponTargetLockingCapable)
			{
				return ZoomMode == MyZoomModeEnum.IronSight;
			}
			return false;
		}
	}

	public MyAtmosphereDetectorComponent AtmosphereDetectorComp
	{
		get
		{
			return Components.Get<MyAtmosphereDetectorComponent>();
		}
		set
		{
			if (Components.Has<MyAtmosphereDetectorComponent>())
			{
				Components.Remove<MyAtmosphereDetectorComponent>();
			}
			Components.Add(value);
		}
	}

	public MyEntityReverbDetectorComponent ReverbDetectorComp
	{
		get
		{
			return Components.Get<MyEntityReverbDetectorComponent>();
		}
		set
		{
			if (Components.Has<MyEntityReverbDetectorComponent>())
			{
				Components.Remove<MyEntityReverbDetectorComponent>();
			}
			Components.Add(value);
		}
	}

	public MyCharacterStatComponent StatComp
	{
		get
		{
			return Components.Get<MyCharacterStatComponent>();
		}
		set
		{
			if (Components.Has<MyCharacterStatComponent>())
			{
				Components.Remove<MyCharacterStatComponent>();
			}
			Components.Add(value);
		}
	}

	public MyCharacterJetpackComponent JetpackComp
	{
		get
		{
			return Components.Get<MyCharacterJetpackComponent>();
		}
		set
		{
			if (Components.Has<MyCharacterJetpackComponent>())
			{
				Components.Remove<MyCharacterJetpackComponent>();
			}
			Components.Add(value);
		}
	}

	internal MyCharacterLadderComponent LadderComponent => Components.Get<MyCharacterLadderComponent>();

	public bool IsOnLadder => LadderComponent?.IsOnLadder ?? false;

	public MyLadder Ladder => LadderComponent?.Ladder;

	float IMyCharacter.BaseMass => BaseMass;

	float IMyCharacter.CurrentMass => CurrentMass;

	public float BaseMass => Definition.Mass;

	public float CurrentMass
	{
		get
		{
			float num = 0f;
			if (ManipulatedEntity != null && ManipulatedEntity.Physics != null)
			{
				num = ManipulatedEntity.Physics.Mass;
			}
			if (this.GetInventory() != null)
			{
				return BaseMass + (float)this.GetInventory().CurrentMass + num;
			}
			return BaseMass + num;
		}
	}

	public MyCharacterDefinition Definition => m_characterDefinition;

	MyDefinitionBase IMyCharacter.Definition => m_characterDefinition;

	public bool TargetFromCamera
	{
		get
		{
			if (MySession.Static.ControlledEntity == this)
			{
				return MySession.Static.GetCameraControllerEnum() == MyCameraControllerEnum.ThirdPersonSpectator;
			}
			if (Sandbox.Engine.Platform.Game.IsDedicated)
			{
				return false;
			}
			return m_targetFromCamera;
		}
		set
		{
			m_targetFromCamera = value;
		}
	}

	public MyToolbar Toolbar => MyToolbarComponent.CharacterToolbar;

	public bool IsCameraNear
	{
		get
		{
			if (MyFakes.ENABLE_PERMANENT_SIMULATIONS_COMPUTATION)
			{
				return true;
			}
			if (Render.IsVisible())
			{
				return m_cameraDistance <= 60f;
			}
			return false;
		}
	}

	public MyInventoryAggregate InventoryAggregate
	{
		get
		{
			return Components.Get<MyInventoryBase>() as MyInventoryAggregate;
		}
		set
		{
			if (Components.Has<MyInventoryBase>())
			{
				Components.Remove<MyInventoryBase>();
			}
			Components.Add((MyInventoryBase)value);
		}
	}

	public MyCharacterOxygenComponent OxygenComponent { get; private set; }

	public MyCharacterWeaponPositionComponent WeaponPosition { get; private set; }

	public Vector3 MoveIndicator { get; set; }

	public Vector2 RotationIndicator { get; set; }

	public bool IsRotating { get; set; }

	public float RollIndicator { get; set; }

	public Vector3 RotationCenterIndicator { get; set; }

	public long AimedGrid
	{
		get
		{
			return m_aimedGrid.Value;
		}
		set
		{
			m_aimedGrid.Value = value;
		}
	}

	public Vector3I AimedBlock
	{
		get
		{
			return m_aimedBlock.Value;
		}
		set
		{
			m_aimedBlock.Value = value;
		}
	}

	public ulong ControlSteamId
	{
		get
		{
			if (m_controlInfo == null)
			{
				return 0uL;
			}
			return m_controlInfo.Value.SteamId;
		}
	}

	public MyPlayer.PlayerId ControlInfo
	{
		get
		{
			if (m_controlInfo == null)
			{
				return default;
			}
			return m_controlInfo.Value;
		}
	}

	public MyPromoteLevel PromoteLevel
	{
		get
		{
			MyPlayer.PlayerId value = m_controlInfo.Value;
			return MySession.Static.GetUserPromoteLevel(value.SteamId);
		}
	}

	public long ClosestParentId
	{
		get
		{
			return m_closestParentId;
		}
		set
		{
			if (m_closestParentId != value || !MyGridPhysicalHierarchy.Static.NonGridLinkExists(value, this))
			{
				if (MyEntities.TryGetEntityById(m_closestParentId, out MyCubeGrid entity, true))
				{
					MyGridPhysicalHierarchy.Static.RemoveNonGridNode(entity, this);
				}
				if (MyEntities.TryGetEntityById(value, out entity, false))
				{
					m_closestParentId = value;
					MyGridPhysicalHierarchy.Static.AddNonGridNode(entity, this);
				}
				else
				{
					m_closestParentId = 0L;
				}
			}
		}
	}

	public bool IsPersistenceCharacter { get; set; }

	public bool? IsClientOnline { get; set; }

	public bool IsAutopilotControlled => false;

	public MyDefinitionId? EquippedSeedItemId
	{
		get
		{
			return m_equippedSeedItemId;
		}
		set
		{
			UnequipWeapon();
			m_equippedSeedItemId = value;
		}
	}

	public Sync<MyTargetData, SyncDirection.FromServer> TargetLockData => m_targetData;

	public bool SpawnedInCockpit { get; private set; }

	public bool InheritRotation
	{
		get
		{
			if (!JetpackRunning && !IsFalling)
			{
				return !IsJumping;
			}
			return false;
		}
	}

	public bool NeedsPerFrameUpdate
	{
		get
		{
			if (GetCurrentMovementState() != MyCharacterMovementEnum.Sitting)
			{
				return true;
			}
			if (!(UsingEntity is MyCryoChamber))
			{
				return true;
			}
			if (Sync.Players.IsPlayerOnline(ControllerInfo.ControllingIdentityId))
			{
				return true;
			}
			if (MySession.Static.LocalCharacter == this)
			{
				return true;
			}
			if (StatComp != null && StatComp.Health != null && StatComp.Health.Value < MySpaceStatEffect.MAX_REGEN_HEALTH_RATIO)
			{
				return true;
			}
			return false;
		}
	}

	public override bool IsTransparentForJumpDrive => false;

	public bool LightEnabled => m_lightEnabled;

	bool IMyCharacter.IsDead => IsDead;

	public MyEntity Entity => this;

	public MyControllerInfo ControllerInfo => m_info;

	public bool IsDead => m_currentMovementState == MyCharacterMovementEnum.Died;

	public bool IsSitting => m_currentMovementState == MyCharacterMovementEnum.Sitting;

	VRage.ModAPI.IMyEntity IMyUseObject.Owner => this;

	IMyModelDummy IMyUseObject.Dummy => null;

	float IMyUseObject.InteractiveDistance => 5f;

	MatrixD IMyUseObject.ActivationMatrix
	{
		get
		{
			if (PositionComp == null)
			{
				return MatrixD.Zero;
			}
			if (IsDead && Physics != null && Definition.DeadBodyShape != null)
			{
				float num = 0.8f;
				MatrixD worldMatrix = WorldMatrix;
				worldMatrix.Forward *= (double)num;
				worldMatrix.Up *= (double)(Definition.CharacterCollisionHeight * num);
				worldMatrix.Right *= (double)num;
				worldMatrix.Translation = PositionComp.WorldAABB.Center;
				worldMatrix.Translation += 0.5 * worldMatrix.Right * Definition.DeadBodyShape.RelativeShapeTranslation.X;
				worldMatrix.Translation += 0.5 * worldMatrix.Up * Definition.DeadBodyShape.RelativeShapeTranslation.Y;
				worldMatrix.Translation += 0.5 * worldMatrix.Forward * Definition.DeadBodyShape.RelativeShapeTranslation.Z;
				return worldMatrix;
			}
			float num2 = 0.75f;
			MatrixD worldMatrix2 = WorldMatrix;
			worldMatrix2.Forward *= (double)num2;
			worldMatrix2.Up *= (double)(Definition.CharacterCollisionHeight * num2);
			worldMatrix2.Right *= (double)num2;
			worldMatrix2.Translation = PositionComp.WorldAABB.Center;
			return worldMatrix2;
		}
	}

	MatrixD IMyUseObject.WorldMatrix => WorldMatrix;

	uint IMyUseObject.RenderObjectID => base.Render.GetRenderObjectID();

	int IMyUseObject.InstanceID => -1;

	bool IMyUseObject.ShowOverlay => false;

	UseActionEnum IMyUseObject.SupportedActions
	{
		get
		{
			if (IsDead && !Definition.EnableSpawnInventoryAsContainer)
			{
				return UseActionEnum.OpenTerminal | UseActionEnum.OpenInventory;
			}
			return UseActionEnum.None;
		}
	}

	UseActionEnum IMyUseObject.PrimaryAction
	{
		get
		{
			if (IsDead && !Definition.EnableSpawnInventoryAsContainer)
			{
				return UseActionEnum.OpenInventory;
			}
			return UseActionEnum.None;
		}
	}

	UseActionEnum IMyUseObject.SecondaryAction
	{
		get
		{
			if (IsDead && !Definition.EnableSpawnInventoryAsContainer)
			{
				return UseActionEnum.OpenTerminal;
			}
			return UseActionEnum.None;
		}
	}

	bool IMyUseObject.ContinuousUsage => false;

	bool IMyUseObject.PlayIndicatorSound => true;

	bool IMyUseObject.ShouldUpdateTooltips => false;

	public float Integrity
	{
		get
		{
			float result = 100f;
			if (StatComp != null && StatComp.Health != null)
			{
				result = StatComp.Health.Value;
			}
			return result;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledThrusts
	{
		get
		{
			if (JetpackComp != null)
			{
				return JetpackComp.TurnedOn;
			}
			return false;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledDamping
	{
		get
		{
			if (JetpackComp != null)
			{
				return JetpackComp.DampenersTurnedOn;
			}
			return false;
		}
	}

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledLights => LightEnabled;

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledLeadingGears => false;

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledReactors => false;

	bool IMyControllableEntity.EnabledBroadcasting => RadioBroadcaster.Enabled;

	bool VRage.Game.ModAPI.Interfaces.IMyControllableEntity.EnabledHelmet => OxygenComponent?.HelmetEnabled ?? false;

	float IMyDestroyableObject.Integrity => Integrity;

	public bool PrimaryLookaround
	{
		get
		{
			if (IsOnLadder)
			{
				return !IsInFirstPersonView;
			}
			return false;
		}
	}

	public MyStringId ControlContext
	{
		get
		{
			MyStringId myStringId = MyStringId.NullOrEmpty;
			MyStringId controlContext;
			if (MySession.Static.CameraController == MySpectator.Static)
			{
				controlContext = MySpaceBindingCreator.CX_SPECTATOR;
			}
			else
			{
				controlContext = ((!JetpackRunning) ? MySpaceBindingCreator.CX_CHARACTER : MySpaceBindingCreator.CX_JETPACK);
			}
			if (MyCubeBuilder.Static.IsActivated)
			{
				if (MyCubeBuilder.Static.IsSymmetrySetupMode())
				{
					myStringId = MySpaceBindingCreator.AX_SYMMETRY;
				}
				else if (MyCubeBuilder.Static.IsBuildToolActive())
				{
					myStringId = MySpaceBindingCreator.AX_BUILD;
				}
				else if (MyCubeBuilder.Static.IsOnlyColorToolActive())
				{
					myStringId = MySpaceBindingCreator.AX_COLOR_PICKER;
				}
			}
			if (myStringId == MyStringId.NullOrEmpty)
			{
				if (MySessionComponentVoxelHand.Static.Enabled)
				{
					myStringId = MySpaceBindingCreator.AX_VOXEL;
				}
				else
				{
					myStringId = ((!MyClipboardComponent.Static.IsActive) ? MySpaceBindingCreator.AX_TOOLS : MySpaceBindingCreator.AX_CLIPBOARD);
				}
			}
			return MyControllerHelper.GetParentedContext(controlContext, myStringId);
		}
	}

	public float EnvironmentOxygenLevel => EnvironmentOxygenLevelSync;

	public float OxygenLevel => OxygenLevelAtCharacterLocation;

	public float SuitEnergyLevel => SuitBattery.ResourceSource.RemainingCapacityByType(MyResourceDistributorComponent.ElectricityId) / 1E-05f;

	public bool IsPlayer => !MySession.Static.Players.IdentityIsNpc(GetPlayerIdentityId());

	public bool IsBot => !IsPlayer;

	public int SpineBoneIndex => m_spineBone;

	public int HeadBoneIndex => m_headBoneIndex;

	public VRage.ModAPI.IMyEntity EquippedTool => m_currentWeapon as VRage.ModAPI.IMyEntity;

	public MyEntity RelativeDampeningEntity
	{
		get
		{
			return m_relativeDampeningEntity;
		}
		set
		{
			if (m_relativeDampeningEntity != value)
			{
				if (m_relativeDampeningEntity != null)
				{
					m_relativeDampeningEntity.OnClose -= relativeDampeningEntityClosed;
				}
				if (value != null && !MyEntityThrustComponent.IsInRangeOfRelativeDampening(this, value))
				{
					m_relativeDampeningEntity = null;
				}
				else
				{
					m_relativeDampeningEntity = value;
				}
				if (m_relativeDampeningEntity != null)
				{
					m_relativeDampeningEntity.OnClose += relativeDampeningEntityClosed;
				}
			}
		}
	}

	public VRage.ModAPI.IMyEntity UsingEntity
	{
		get
		{
			return m_usingEntity;
		}
		set
		{
			if (m_usingEntity != value)
			{
				VRage.ModAPI.IMyEntity usingEntity = m_usingEntity;
				m_usingEntity = value;
				IsUsingChanged.InvokeIfNotNull(usingEntity, m_usingEntity);
			}
		}
	}

	public float InteractiveDistance => MyConstants.DEFAULT_INTERACTIVE_DISTANCE;

	public MyCharacterMovementEnum CurrentMovementState
	{
		get
		{
			return m_currentMovementState;
		}
		set
		{
			SetCurrentMovementState(value);
		}
	}

	public MyCharacterMovementEnum PreviousMovementState => m_previousMovementState;

	public MyCharacterMovementFlags MovementFlags
	{
		get
		{
			return m_movementFlags;
		}
		internal set
		{
			m_movementFlags = value;
		}
	}

	public MyCharacterMovementFlags PreviousMovementFlags => m_previousMovementFlags;

	public bool WantsJump
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.Jump) == MyCharacterMovementFlags.Jump;
		}
		private set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.Jump;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.Jump;
			}
		}
	}

	public bool WantsSprint
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.Sprint) == MyCharacterMovementFlags.Sprint;
		}
		set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.Sprint;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.Sprint;
			}
		}
	}

	public bool WantsWalk
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.Walk) == MyCharacterMovementFlags.Walk;
		}
		private set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.Walk;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.Walk;
			}
		}
	}

	private bool WantsFlyUp
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.FlyUp) == MyCharacterMovementFlags.FlyUp;
		}
		set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.FlyUp;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.FlyUp;
			}
		}
	}

	private bool WantsFlyDown
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.FlyDown) == MyCharacterMovementFlags.FlyDown;
		}
		set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.FlyDown;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.FlyDown;
			}
		}
	}

	private bool WantsCrouch
	{
		get
		{
			return (m_movementFlags & MyCharacterMovementFlags.Crouch) == MyCharacterMovementFlags.Crouch;
		}
		set
		{
			if (value)
			{
				m_movementFlags |= MyCharacterMovementFlags.Crouch;
			}
			else
			{
				m_movementFlags &= ~MyCharacterMovementFlags.Crouch;
			}
		}
	}

	public bool IsIdle
	{
		get
		{
			if (m_currentMovementState != MyCharacterMovementEnum.Standing)
			{
				return m_currentMovementState == MyCharacterMovementEnum.Crouching;
			}
			return true;
		}
	}

	internal float HeadMovementXOffset => m_headMovementXOffset;

	internal float HeadMovementYOffset => m_headMovementYOffset;

	public bool ShouldPositionMagazine
	{
		get
		{
			return m_shouldPositionMagazine;
		}
		set
		{
			if (value != m_shouldPositionMagazine)
			{
				m_shouldPositionMagazine = value;
				if (!value)
				{
					ResetMagazinePosition();
				}
			}
		}
	}

	VRage.ModAPI.IMyEntity VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Entity => Entity;

	public Vector3 LastMotionIndicator { get; set; }

	public Vector3 LastRotationIndicator { get; set; }

	IMyControllerInfo VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ControllerInfo => ControllerInfo;

	float VRage.Game.ModAPI.Interfaces.IMyControllableEntity.RelativeDampeningDistance
	{
		get
		{
			return (Components?.Get<MyJetpackThrustComponent>())?.RelativeDampeningDistance ?? MyEntityThrustComponent.MAX_DISTANCE_RELATIVE_DAMPENING;
		}
		set
		{
			MyJetpackThrustComponent myJetpackThrustComponent = Components?.Get<MyJetpackThrustComponent>();
			if (myJetpackThrustComponent != null)
			{
				myJetpackThrustComponent.RelativeDampeningDistance = value;
			}
		}
	}

	VRage.ModAPI.IMyEntity VRage.Game.ModAPI.Interfaces.IMyControllableEntity.RelativeDampeningTarget
	{
		get
		{
			return RelativeDampeningEntity;
		}
		set
		{
			RelativeDampeningEntity = value as MyEntity;
		}
	}

	int IMyInventoryOwner.InventoryCount => InventoryCount;

	long IMyInventoryOwner.EntityId => EntityId;

	bool IMyInventoryOwner.HasInventory => HasInventory;

	bool IMyInventoryOwner.UseConveyorSystem
	{
		get
		{
			return false;
		}
		set
		{
			throw new NotImplementedException();
		}
	}

	float IMyCharacter.CharacterGeneralDamageModifier
	{
		get
		{
			return CharacterGeneralDamageModifier;
		}
		set
		{
			CharacterGeneralDamageModifier = value;
		}
	}

	public static event Action<MyCharacter> OnCharacterDied;

	public event Action<IMyHandheldGunObject<MyDeviceBase>> WeaponEquiped;

	public event Action<IMyBot, IMyBot> OnBotLogicChanged;

	public event EventHandler OnWeaponChanged;

	public event Action<MyCharacter> CharacterDied;

	event Action<IMyCharacter> IMyCharacter.CharacterDied
	{
		add
		{
			CharacterDied += GetDelegate(value);
		}
		remove
		{
			CharacterDied -= GetDelegate(value);
		}
	}

	[Obsolete("OnMovementStateChanged is deprecated, use MovementStateChanged")]
	public event CharacterMovementStateDelegate OnMovementStateChanged;

	public event CharacterMovementStateChangedDelegate MovementStateChanged;

	public event ControlStateChanged OnControlStateChanged;

	public bool AddToBuildPlanner(MyCubeBlockDefinition block, int index = -1, List<MyIdentity.BuildPlanItem.Component> components = null)
	{
		if (GetIdentity().AddToBuildPlanner(block, index, components))
		{
			UpdateBuildPlanner();
			return true;
		}
		return false;
	}

	public void RemoveAtBuildPlanner(int index)
	{
		GetIdentity().RemoveAtBuildPlanner(index);
		UpdateBuildPlanner();
	}

	public void RemoveLastFromBuildPlanner()
	{
		GetIdentity().RemoveLastFromBuildPlanner();
		UpdateBuildPlanner();
	}

	public void CleanFinishedBuildPlanner()
	{
		GetIdentity().CleanFinishedBuildPlanner();
		UpdateBuildPlanner();
	}

	private void LoadBuildPlanner(MyObjectBuilder_Character.BuildPlanItem[] buildPlanner)
	{
		MyIdentity identity = GetIdentity();
		if (identity != null)
		{
			identity.LoadBuildPlanner(buildPlanner);
			UpdateBuildPlanner(synchronize: false);
		}
	}

	private void UpdateBuildPlanner(bool synchronize = true)
	{
		MyBlueprintClassDefinition blueprintClass = MyDefinitionManager.Static.GetBlueprintClass("BuildPlanner");
		if (blueprintClass == null)
		{
			return;
		}
		blueprintClass.ClearBlueprints();
		foreach (MyIdentity.BuildPlanItem item in BuildPlanner)
		{
			if (item.BlockDefinition != null)
			{
				MyDefinitionId blueprintId = new MyDefinitionId(typeof(MyObjectBuilder_BlueprintDefinition), item.BlockDefinition.Id.ToString().Replace("MyObjectBuilder_", ""));
				MyBlueprintDefinitionBase blueprintDefinition = MyDefinitionManager.Static.GetBlueprintDefinition(blueprintId);
				if (blueprintDefinition != null && !blueprintClass.ContainsBlueprint(blueprintDefinition))
				{
					blueprintClass.AddBlueprint(blueprintDefinition);
				}
			}
		}
		if (synchronize)
		{
			SynchronizeBuildPlanner();
		}
	}

	private MyObjectBuilder_Character.BuildPlanItem[] SaveBuildPlanner()
	{
		List<MyObjectBuilder_Character.BuildPlanItem> list = new List<MyObjectBuilder_Character.BuildPlanItem>();
		foreach (MyIdentity.BuildPlanItem item3 in GetIdentity().BuildPlanner)
		{
			if (item3.BlockDefinition == null)
			{
				continue;
			}
			MyObjectBuilder_Character.BuildPlanItem item = new MyObjectBuilder_Character.BuildPlanItem
			{
				BlockId = item3.BlockDefinition.Id,
				IsInProgress = item3.IsInProgress,
				Components = new List<MyObjectBuilder_Character.ComponentItem>()
			};
			foreach (MyIdentity.BuildPlanItem.Component component in item3.Components)
			{
				MyObjectBuilder_Character.ComponentItem item2 = new MyObjectBuilder_Character.ComponentItem
				{
					ComponentId = component.ComponentDefinition.Id,
					Count = component.Count
				};
				item.Components.Add(item2);
			}
			list.Add(item);
		}
		return list.ToArray();
	}

	internal void SynchronizeBuildPlanner()
	{
		if (!Sync.IsServer)
		{
			MyObjectBuilder_Character.BuildPlanItem[] arg = SaveBuildPlanner();
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.SynchronizeBuildPlanner_Implementation, arg);
		}
	}

	[Event(null, 129)]
	[Reliable]
	[Server(ValidationType.Access | ValidationType.Ownership)]
	private void SynchronizeBuildPlanner_Implementation(MyObjectBuilder_Character.BuildPlanItem[] buildPlanner)
	{
		GetIdentity().LoadBuildPlanner(buildPlanner);
		UpdateBuildPlanner(synchronize: false);
	}

	public void OnAssumeControl(IMyCameraController previousCameraController)
	{
		OnControlStateChanged?.Invoke(hasControl: true);
	}

	public void OnReleaseControl(IMyCameraController newCameraController)
	{
		OnControlStateChanged?.Invoke(hasControl: false);
	}

	public MatrixD? GetOverridingFocusMatrix()
	{
		if (IsHandWeaponTargetLockingCapable)
		{
			return MySector.MainCamera.WorldMatrix;
		}
		return null;
	}

	void IMyCameraController.ControlCamera(MyCamera currentCamera)
	{
		MatrixD viewMatrix = GetViewMatrix();
		currentCamera.SetViewMatrix(viewMatrix);
		currentCamera.CameraSpring.Enabled = !IsInFirstPersonView && !ForceFirstPersonCamera;
		EnableHead(!ControllerInfo.IsLocallyControlled() || (!IsInFirstPersonView && !ForceFirstPersonCamera));
	}

	void IMyCameraController.Rotate(Vector2 rotationIndicator, float rollIndicator)
	{
		Rotate(rotationIndicator, rollIndicator);
	}

	void IMyCameraController.RotateStopped()
	{
		RotateStopped();
	}

	void IMyCameraController.OnAssumeControl(IMyCameraController previousCameraController)
	{
		OnAssumeControl(previousCameraController);
	}

	void IMyCameraController.OnReleaseControl(IMyCameraController newCameraController)
	{
		OnReleaseControl(newCameraController);
		if (InScene)
		{
			EnableHead(enabled: true);
		}
	}

	bool IMyCameraController.HandleUse()
	{
		return false;
	}

	bool IMyCameraController.HandlePickUp()
	{
		return false;
	}

	internal static void ResetOnCharacterDiedEvent()
	{
		OnCharacterDied = null;
	}

	public bool TryGetTargetLockOrigin(out MyEntity shooter, out Vector3D from)
	{
		if (UsingEntity is MyCubeBlock myCubeBlock)
		{
			shooter = myCubeBlock.CubeGrid;
			from = myCubeBlock.WorldMatrix.Translation;
			return true;
		}
		if (IsHandWeaponTargetLockingCapable)
		{
			shooter = this;
			from = GetHeadMatrix(includeY: true).Translation;
			return true;
		}
		shooter = null;
		from = Vector3D.Zero;
		return false;
	}

	public bool UpdateCalled()
	{
		bool result = m_actualUpdateFrame != m_actualDrawFrame;
		m_actualDrawFrame = m_actualUpdateFrame;
		return result;
	}

	public bool IsShooting(MyShootActionEnum action)
	{
		return m_isShooting[(uint)action];
	}

	public MyShootActionEnum? GetShootingAction()
	{
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum myShootActionEnum in values)
		{
			if (m_isShooting[(uint)myShootActionEnum])
			{
				return myShootActionEnum;
			}
		}
		return null;
	}

	bool IMyComponentOwner<MyIDModule>.GetComponent(out MyIDModule module)
	{
		module = m_idModule;
		return true;
	}

	public static MyObjectBuilder_Character Random()
	{
		return new MyObjectBuilder_Character
		{
			CharacterModel = DefaultModel,
			SubtypeName = DefaultModel,
			ColorMaskHSV = m_defaultColors[MyUtils.GetRandomInt(0, m_defaultColors.Length)]
		};
	}

	public MyCharacter()
	{
		ControllerInfo.ControlAcquired += OnControlAcquired;
		ControllerInfo.ControlReleased += OnControlReleased;
		CustomNameWithFaction = new StringBuilder();
		PositionComp = new MyCharacterPosition();
		(PositionComp as MyPositionComponent).WorldPositionChanged = WorldPositionChanged;
		Render = new MyRenderComponentCharacter();
		Render.EnableColorMaskHsv = true;
		Render.NeedsDraw = true;
		Render.CastShadows = true;
		Render.NeedsResolveCastShadow = false;
		Render.SkipIfTooSmall = false;
		Render.DrawInAllCascades = true;
		Render.MetalnessColorable = true;
		SinkComp = new MyResourceSinkComponent();
		SyncType = SyncHelpers.Compose(this);
		AddDebugRenderComponent(new MyDebugRenderComponentCharacter(this));
		if (MyPerGameSettings.CharacterDetectionComponent != null)
		{
			Components.Add((MyCharacterDetectorComponent)Activator.CreateInstance(MyPerGameSettings.CharacterDetectionComponent));
		}
		else if (MyFakes.ENABLE_AREA_INTERACTIONS)
		{
			Components.Add((MyCharacterDetectorComponent)new MyCharacterClosestDetectorComponent());
		}
		else
		{
			Components.Add(new MyCharacterRaycastDetectorComponent());
		}
		if (MyFakes.ENABLE_CHARACTER_IK_FEET_OFFSET)
		{
			AnimationController.Controller.IkFeetOffset = MyPerGameSettings.PhysicsConvexRadius;
		}
		m_currentAmmoCount.AlwaysReject();
		m_currentMagazineAmmoCount.AlwaysReject();
		m_controlInfo.ValueChanged += (SyncBase x) =>
		{
			ControlChanged();
		};
		m_controlInfo.AlwaysReject();
		m_isShooting = new bool[(uint)(MyEnum<MyShootActionEnum>.Range.Max + 1)];
		m_shootAwaitsReloadSync = new bool[m_isShooting.Length];
		OnClose += MyCharacter_OnClose;
		OnClosing += MyEntity_OnClosing;
		TargetLockData.ValueChanged += TargetLockDataOnValueChanged;
	}

	private void TargetLockDataOnValueChanged(SyncBase obj)
	{
		if (UsingEntity is MyCubeBlock { CubeGrid: { GridSystems: { GridLockingSystem: { } gridLockingSystem } } })
		{
			gridLockingSystem.OnLockChanged(this);
		}
	}

	private void MyCharacter_OnClose(MyEntity obj)
	{
		if (Render != null)
		{
			Render.CleanLights();
		}
	}

	private void MyEntity_OnClosing(MyEntity entity)
	{
		if ((entity as MyCharacter).DeadPlayerIdentityId == MySession.Static.LocalPlayerId)
		{
			RadioReceiver.Clear();
		}
	}

	private static string GetRealModel(string asset, ref Vector3 colorMask)
	{
		if (!string.IsNullOrEmpty(asset) && MyObjectBuilder_Character.CharacterModels.ContainsKey(asset))
		{
			SerializableVector3 serializableVector = MyObjectBuilder_Character.CharacterModels[asset];
			if (serializableVector.X > -1f || serializableVector.Y > -1f || serializableVector.Z > -1f)
			{
				colorMask = serializableVector;
			}
			asset = DefaultModel;
		}
		return asset;
	}

	public override void Init(MyObjectBuilder_EntityBase objectBuilder)
	{
		RadioReceiver = new MyRadioReceiver();
		Components.Add((MyDataBroadcaster)new MyRadioBroadcaster());
		RadioBroadcaster.BroadcastRadius = 200f;
		SyncFlag = true;
		MyObjectBuilder_Character myObjectBuilder_Character = (MyObjectBuilder_Character)objectBuilder;
		if (myObjectBuilder_Character.OwningPlayerIdentityId.HasValue)
		{
			m_idModule.Owner = myObjectBuilder_Character.OwningPlayerIdentityId.Value;
		}
		Render.ColorMaskHsv = myObjectBuilder_Character.ColorMaskHSV;
		Vector3 colorMask = Render.ColorMaskHsv;
		GetModelAndDefinition(myObjectBuilder_Character, out m_characterModel, out m_characterDefinition, ref colorMask);
		Gender = m_characterDefinition.Gender;
		m_physicalMaterialHash = MyStringHash.GetOrCompute(m_characterDefinition.PhysicalMaterial);
		UseNewAnimationSystem = m_characterDefinition.UseNewAnimationSystem;
		if (UseNewAnimationSystem && (!Sandbox.Engine.Platform.Game.IsDedicated || !MyPerGameSettings.DisableAnimationsOnDS))
		{
			AnimationController.Clear();
			MyStringHash orCompute = MyStringHash.GetOrCompute(m_characterDefinition.AnimationController);
			MyAnimationControllerDefinition definition = MyDefinitionManager.Static.GetDefinition<MyAnimationControllerDefinition>(orCompute);
			if (definition != null)
			{
				AnimationController.InitFromDefinition(definition);
			}
		}
		if (Render.ColorMaskHsv != colorMask)
		{
			Render.ColorMaskHsv = colorMask;
		}
		myObjectBuilder_Character.SubtypeName = m_characterDefinition.Id.SubtypeName;
		base.Init(objectBuilder);
		m_recoilData.SetLocalValue(new MyRecoilDataCollection
		{
			Id = 0,
			VerticalValue = 0f,
			HorizontalValue = 0f
		});
		m_currentAnimationChangeDelay = 0f;
		SoundComp = new MyCharacterSoundComponent();
		RadioBroadcaster.WantsToBeEnabled = myObjectBuilder_Character.EnableBroadcasting && Definition.VisibleOnHud;
		Init(new StringBuilder(myObjectBuilder_Character.DisplayName), m_characterDefinition.Model, null, null);
		NeedsUpdate = MyEntityUpdateEnum.EACH_FRAME | MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.SIMULATE;
		SetStandingLocalAABB();
		m_currentLootingCounter = myObjectBuilder_Character.LootingCounter;
		if (m_currentLootingCounter <= 0f)
		{
			UpdateCharacterPhysics();
		}
		m_currentMovementState = myObjectBuilder_Character.MovementState;
		if (Physics != null && Physics.CharacterProxy != null)
		{
			switch (m_currentMovementState)
			{
			case MyCharacterMovementEnum.Flying:
			case MyCharacterMovementEnum.Falling:
				Physics.CharacterProxy.SetState(HkCharacterStateType.HK_CHARACTER_IN_AIR);
				break;
			case MyCharacterMovementEnum.Jump:
				Physics.CharacterProxy.SetState(HkCharacterStateType.HK_CHARACTER_JUMPING);
				break;
			case MyCharacterMovementEnum.Ladder:
			case MyCharacterMovementEnum.LadderUp:
			case MyCharacterMovementEnum.LadderDown:
			case MyCharacterMovementEnum.LadderOut:
				Physics.CharacterProxy.SetState(HkCharacterStateType.HK_CHARACTER_CLIMBING);
				break;
			default:
				Physics.CharacterProxy.SetState(HkCharacterStateType.HK_CHARACTER_ON_GROUND);
				break;
			}
		}
		InitAnimations();
		ValidateBonesProperties();
		CalculateTransforms(0f);
		InitAnimationCorrection();
		if (m_currentLootingCounter > 0f)
		{
			InitDeadBodyPhysics();
			if (m_currentMovementState != MyCharacterMovementEnum.Died)
			{
				SetCurrentMovementState(MyCharacterMovementEnum.Died);
			}
			SwitchAnimation(MyCharacterMovementEnum.Died, checkState: false);
		}
		InitInventory(myObjectBuilder_Character);
		if (myObjectBuilder_Character.BuildPlanner != null)
		{
			LoadBuildPlanner(myObjectBuilder_Character.BuildPlanner.ToArray());
		}
		Physics.Enabled = true;
		SetHeadLocalXAngle(myObjectBuilder_Character.HeadAngle.X);
		SetHeadLocalYAngle(myObjectBuilder_Character.HeadAngle.Y);
		Render.InitLight(m_characterDefinition);
		Render.InitJetpackThrusts(m_characterDefinition);
		m_lightEnabled = myObjectBuilder_Character.LightEnabled;
		Physics.LinearVelocity = myObjectBuilder_Character.LinearVelocity;
		if (Physics.CharacterProxy != null)
		{
			Physics.CharacterProxy.ContactPointCallbackEnabled = true;
			Physics.CharacterProxy.ContactPointCallback += RigidBody_ContactPointCallback;
		}
		Render.UpdateLightProperties(m_currentLightPower);
		IsInFirstPersonView = !MySession.Static.Settings.Enable3rdPersonView || myObjectBuilder_Character.IsInFirstPersonView;
		m_breath = new MyCharacterBreath(this);
		m_notEnoughStatNotification = new MyHudNotification(MyCommonTexts.NotificationStatNotEnough, 1000, "Red", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 0, MyNotificationLevel.Important);
		if (InventoryAggregate != null)
		{
			InventoryAggregate.Init();
		}
		UseDamageSystem = true;
		if (myObjectBuilder_Character.EnabledComponents == null)
		{
			myObjectBuilder_Character.EnabledComponents = new List<string>();
		}
		foreach (string componentName in m_characterDefinition.EnabledComponents)
		{
			if (myObjectBuilder_Character.EnabledComponents.All((string x) => x != componentName))
			{
				myObjectBuilder_Character.EnabledComponents.Add(componentName);
			}
		}
		foreach (string enabledComponent in myObjectBuilder_Character.EnabledComponents)
		{
			if (MyCharacterComponentTypes.CharacterComponents.TryGetValue(MyStringId.GetOrCompute(enabledComponent), out var value))
			{
				MyEntityComponentBase component = Activator.CreateInstance(value.Item1) as MyEntityComponentBase;
				Components.Add(value.Item2, component);
			}
		}
		if (m_characterDefinition.UsesAtmosphereDetector)
		{
			AtmosphereDetectorComp = new MyAtmosphereDetectorComponent();
			AtmosphereDetectorComp.InitComponent(onlyLocalPlayer: true, this);
		}
		if (m_characterDefinition.UsesReverbDetector)
		{
			ReverbDetectorComp = new MyEntityReverbDetectorComponent();
			ReverbDetectorComp.InitComponent(this, sendInformationToAudio: true);
		}
		bool flag = Definition.SuitResourceStorage.Count > 0;
		List<MyResourceSinkInfo> list = new List<MyResourceSinkInfo>();
		List<MyResourceSourceInfo> list2 = new List<MyResourceSourceInfo>();
		if (flag)
		{
			OxygenComponent = new MyCharacterOxygenComponent();
			Components.Add(OxygenComponent);
			OxygenComponent.Init(myObjectBuilder_Character);
			OxygenComponent.AppendSinkData(list);
			OxygenComponent.AppendSourceData(list2);
		}
		m_suitBattery = new MyBattery(this);
		m_suitBattery.Init(myObjectBuilder_Character.Battery, list, list2);
		if (flag)
		{
			OxygenComponent.CharacterGasSink = m_suitBattery.ResourceSink;
			OxygenComponent.CharacterGasSource = m_suitBattery.ResourceSource;
		}
		list.Clear();
		list.Add(new MyResourceSinkInfo
		{
			ResourceTypeId = MyResourceDistributorComponent.ElectricityId,
			MaxRequiredInput = 1.19999995E-05f,
			RequiredInputFunc = ComputeRequiredPower
		});
		if (flag)
		{
			list.Add(new MyResourceSinkInfo
			{
				ResourceTypeId = MyCharacterOxygenComponent.OxygenId,
				MaxRequiredInput = (OxygenComponent.OxygenCapacity + ((!OxygenComponent.NeedsOxygenFromSuit) ? OxygenComponent.OxygenConsumptionRate : 0f)) * 60f / 100f,
				RequiredInputFunc = () => (OxygenComponent.HelmetEnabled ? OxygenComponent.OxygenConsumptionRate : 0f) * 60f / 100f
			});
		}
		SinkComp.Init(MyStringHash.GetOrCompute("Utility"), list, null);
		SinkComp.CurrentInputChanged += delegate
		{
			SetPowerInput(SinkComp.CurrentInputByType(MyResourceDistributorComponent.ElectricityId));
		};
		SinkComp.TemporaryConnectedEntity = this;
		SuitRechargeDistributor = new MyResourceDistributorComponent(ToString());
		SuitRechargeDistributor.AddSource(m_suitBattery.ResourceSource);
		SuitRechargeDistributor.AddSink(SinkComp);
		SinkComp.Update();
		if (m_characterDefinition.Jetpack != null)
		{
			JetpackComp = new MyCharacterJetpackComponent();
			JetpackComp.Init(myObjectBuilder_Character);
		}
		WeaponPosition = new MyCharacterWeaponPositionComponent();
		Components.Add(WeaponPosition);
		WeaponPosition.Init(myObjectBuilder_Character);
		InitWeapon(myObjectBuilder_Character.HandWeapon);
		if (Definition.RagdollBonesMappings.Count > 0)
		{
			CreateBodyCapsulesForHits(Definition.RagdollBonesMappings);
		}
		else
		{
			m_bodyCapsuleInfo.Clear();
		}
		PlayCharacterAnimation(Definition.InitialAnimation, MyBlendOption.Immediate, MyFrameOption.JustFirstFrame, 0f);
		m_savedHealth = myObjectBuilder_Character.Health;
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		m_previousLinearVelocity = myObjectBuilder_Character.LinearVelocity;
		ControllerInfo.IsLocallyControlled();
		CheckExistingStatComponent();
		CharacterGeneralDamageModifier = myObjectBuilder_Character.CharacterGeneralDamageModifier;
		m_resolveHighlightOverlap = true;
		IsPersistenceCharacter = myObjectBuilder_Character.IsPersistenceCharacter;
		m_bootsState.ValueChanged += OnBootsStateChanged;
		if (Sync.IsServer)
		{
			m_bootsState.Value = MyBootsState.Init;
			m_characterFeetOffset = myObjectBuilder_Character.CharacterFeetOffset;
		}
		m_relativeDampeningEntityInit = myObjectBuilder_Character.RelativeDampeningEntity;
		ReadLadderDataFromObjectBuilder(myObjectBuilder_Character);
		m_magBootsOnGridSmoothing = new MyMagneticBootsOnGridSmoothing(this);
		if (Sync.IsServer)
		{
			m_enableBroadcastingPlayerToggle.Value = myObjectBuilder_Character.EnableBroadcastingPlayerToggle;
		}
		else
		{
			m_enableBroadcastingPlayerToggle.SetLocalValue(myObjectBuilder_Character.EnableBroadcastingPlayerToggle);
		}
		Physics?.CharacterProxy?.GetHitRigidBody()?.SetProperty(253, 0f);
		AnimationController.AttachAnimationEventCallback(AnimationEventHandler);
		IsReloading.ValueChanged += OnReloadingValueChanged;
		m_dynamicRangeDistance.SetLocalValue(new MyDynamicRangePair
		{
			Distance = -1f,
			HitPosition = Vector3D.Zero
		});
		m_characterSpeedDebuff.SetLocalValue(myObjectBuilder_Character.CharacterSpeedDebuff);
		if (m_characterSpeedDebuff.Validate == null)
		{
			m_characterSpeedDebuff.ValidateRange(-1f, 0f);
		}
		m_canSprint.SetLocalValue(newValue: true);
		if (Sync.IsServer && m_characterFeetOffset != 0f)
		{
			MatrixD worldMatrix = WorldMatrix;
			worldMatrix.Translation -= worldMatrix.Up * m_characterFeetOffset;
			PositionComp.SetWorldMatrix(ref worldMatrix, Physics);
		}
	}

	public void GetOnLadder(MyLadder ladder)
	{
		LadderComponent?.GetOnLadder(ladder);
	}

	public void GetOffLadder()
	{
		LadderComponent?.GetOffLadder();
	}

	internal void GetOffLadderLocal()
	{
		LadderComponent?.GetOffLadder_Implementation();
	}

	internal Vector3 ProceedLadderMovement(Vector3 moveIndicator)
	{
		if (LadderComponent != null)
		{
			return LadderComponent.ProceedLadderMovement(moveIndicator);
		}
		return moveIndicator;
	}

	internal Vector3 GetLadderIncrementToBase()
	{
		return LadderComponent?.LadderIncrementToBase ?? Vector3.Zero;
	}

	internal void SetLadderIncrementToBaseServer(Vector3 value)
	{
		LadderComponent?.SetLadderIncrementToBaseServer(value);
	}

	internal MatrixD GetLadderWorldMatrix()
	{
		return LadderComponent?.GetLadderWorldMatrix() ?? MatrixD.Identity;
	}

	internal void ReadLadderDataFromObjectBuilder(MyObjectBuilder_Character objectBuilder)
	{
		LadderComponent?.ReadLadderDataFromObjectBuilder(objectBuilder);
	}

	internal bool ShouldCollideWith(MyLadder ladder)
	{
		if (ladder != null)
		{
			return Ladder != ladder;
		}
		return true;
	}

	private void OnReloadingValueChanged(SyncBase obj)
	{
		if ((bool)IsReloading)
		{
			PlayReloadAnimation(forceAnimation: true);
		}
		Sync<bool, SyncDirection.FromServer> sync = (Sync<bool, SyncDirection.FromServer>)obj;
		if (!Sync.IsServer && !sync.Value)
		{
			m_isReloadingPrevious = false;
			m_shouldPositionHandPrevious = false;
			m_reloadHandSimulationState = true;
			ShouldPositionMagazine = false;
		}
	}

	public void AnimationEventHandler(List<string> events)
	{
		foreach (string @event in events)
		{
			if (!(@event == "MagazinePlug"))
			{
				if (@event == "MagazineUnplug")
				{
					ShouldPositionMagazine = true;
				}
			}
			else
			{
				ShouldPositionMagazine = false;
			}
		}
	}

	private void CheckExistingStatComponent()
	{
		if (StatComp != null)
		{
			return;
		}
		bool flag = false;
		MyContainerDefinition definition = null;
		MyComponentContainerExtension.TryGetContainerDefinition(m_characterDefinition.Id.TypeId, m_characterDefinition.Id.SubtypeId, out definition);
		if (definition != null)
		{
			foreach (MyContainerDefinition.DefaultComponent defaultComponent in definition.DefaultComponents)
			{
				if (defaultComponent.BuilderType == typeof(MyObjectBuilder_CharacterStatComponent))
				{
					flag = true;
					break;
				}
			}
		}
		string msg = string.Concat("Stat component has not been created for character: ", m_characterDefinition.Id, ", container defined: ", (definition != null).ToString(), ", stat component defined: ", flag.ToString());
		MyLog.Default.WriteLine(msg);
	}

	private void InitAnimationCorrection()
	{
		if (IsDead && UseNewAnimationSystem)
		{
			AnimationController.Variables.SetValue(MyAnimationVariableStorageHints.StrIdDead, 1f);
		}
	}

	public static void GetModelAndDefinition(MyObjectBuilder_Character characterOb, out string characterModel, out MyCharacterDefinition characterDefinition, ref Vector3 colorMask)
	{
		characterModel = GetRealModel(characterOb.CharacterModel, ref colorMask);
		characterDefinition = null;
		if (string.IsNullOrEmpty(characterModel) || !MyDefinitionManager.Static.Characters.TryGetValue(characterModel, out characterDefinition))
		{
			characterDefinition = MyDefinitionManager.Static.Characters.First();
			characterModel = characterDefinition.Model;
		}
	}

	private void InitInventory(MyObjectBuilder_Character characterOb)
	{
		if (this.GetInventory() == null)
		{
			if (m_characterDefinition.InventoryDefinition == null)
			{
				m_characterDefinition.InventoryDefinition = new MyObjectBuilder_InventoryDefinition();
			}
			MyInventory myInventory = new MyInventory(m_characterDefinition.InventoryDefinition, (MyInventoryFlags)0);
			myInventory.Init(null);
			if (InventoryAggregate != null)
			{
				InventoryAggregate.AddComponent(myInventory);
			}
			else
			{
				Components.Add((MyInventoryBase)myInventory);
			}
			myInventory.Init(characterOb.Inventory);
			MyCubeBuilder.BuildComponent.AfterCharacterCreate(this);
			if (MyFakes.ENABLE_MEDIEVAL_INVENTORY && InventoryAggregate != null)
			{
				if (InventoryAggregate.GetInventory(MyStringHash.GetOrCompute("Internal")) is MyInventoryAggregate aggregate)
				{
					aggregate.AddComponent(myInventory);
				}
				else
				{
					InventoryAggregate.AddComponent(myInventory);
				}
			}
		}
		else if (MyPerGameSettings.ConstrainInventory())
		{
			MyInventory inventory = this.GetInventory();
			if (inventory.IsConstrained)
			{
				inventory.FixInventoryVolume(m_characterDefinition.InventoryDefinition.InventoryVolume);
			}
		}
		this.GetInventory().ContentsChanged -= inventory_OnContentsChanged;
		this.GetInventory().BeforeRemovedFromContainer -= inventory_OnRemovedFromContainer;
		this.GetInventory().ContentsChanged += inventory_OnContentsChanged;
		this.GetInventory().BeforeRemovedFromContainer += inventory_OnRemovedFromContainer;
	}

	private void CreateBodyCapsulesForHits(Dictionary<string, MyCharacterDefinition.RagdollBoneSet> bonesMappings)
	{
		m_bodyCapsuleInfo.Clear();
		m_bodyCapsules = new CapsuleD[bonesMappings.Count];
		foreach (KeyValuePair<string, MyCharacterDefinition.RagdollBoneSet> bonesMapping in bonesMappings)
		{
			try
			{
				string[] bones = bonesMapping.Value.Bones;
				MyCharacterBone myCharacterBone = AnimationController.FindBone(bones.First(), out var index);
				MyCharacterBone myCharacterBone2 = AnimationController.FindBone(bones.Last(), out var index2);
				if (myCharacterBone != null && myCharacterBone2 != null)
				{
					if (myCharacterBone.Depth > myCharacterBone2.Depth)
					{
						int num = index;
						index = index2;
						index2 = num;
					}
					m_bodyCapsuleInfo.Add(new MyBoneCapsuleInfo
					{
						Bone1 = myCharacterBone.Index,
						Bone2 = myCharacterBone2.Index,
						AscendantBone = index,
						DescendantBone = index2,
						Radius = bonesMapping.Value.CollisionRadius
					});
				}
			}
			catch (Exception)
			{
			}
		}
		for (int i = 0; i < m_bodyCapsuleInfo.Count; i++)
		{
			if (m_bodyCapsuleInfo[i].Bone1 == m_headBoneIndex)
			{
				m_bodyCapsuleInfo.Move(i, 0);
				break;
			}
		}
	}

	private void Toolbar_ItemChanged(MyToolbar toolbar, MyToolbar.IndexArgs index, bool isGamepad)
	{
		if (index.Batched)
		{
			return;
		}
		MyToolbarItem itemAtIndex = toolbar.GetItemAtIndex(index.ItemIndex);
		if (itemAtIndex != null)
		{
			if (itemAtIndex is MyToolbarItemDefinition myToolbarItemDefinition)
			{
				MyDefinitionId id = myToolbarItemDefinition.Definition.Id;
				if (id.TypeId != typeof(MyObjectBuilder_PhysicalGunObject))
				{
					MyToolBarCollection.RequestChangeSlotItem(MySession.Static.LocalHumanPlayer.Id, index.ItemIndex, id);
				}
				else
				{
					MyToolBarCollection.RequestChangeSlotItem(MySession.Static.LocalHumanPlayer.Id, index.ItemIndex, itemAtIndex.GetObjectBuilder());
				}
			}
		}
		else if (MySandboxGame.IsGameReady)
		{
			MyToolBarCollection.RequestClearSlot(MySession.Static.LocalHumanPlayer.Id, index.ItemIndex);
		}
	}

	private void inventory_OnRemovedFromContainer(IMyEntityComponentBase component)
	{
		this.GetInventory().BeforeRemovedFromContainer -= inventory_OnRemovedFromContainer;
		this.GetInventory().ContentsChanged -= inventory_OnContentsChanged;
	}

	private void inventory_OnContentsChanged(MyInventoryBase inventory)
	{
		if (this == MySession.Static.LocalCharacter)
		{
			Toolbar.CharacterInventory_OnContentsChanged(inventory);
			if (m_currentWeapon != null && WeaponTakesBuilderFromInventory(m_currentWeapon.DefinitionId) && inventory != null && inventory is MyInventory && !(inventory as MyInventory).ContainItems(1, m_currentWeapon.PhysicalObject) && !inventory.IsInModifyInventory)
			{
				SwitchToWeapon((MyToolbarItemWeapon)null);
			}
			if (LeftHandItem != null && !CanSwitchToWeapon(LeftHandItem.DefinitionId))
			{
				LeftHandItem.OnControlReleased();
				m_leftHandItem.Close();
				m_leftHandItem = null;
			}
		}
	}

	private void RigidBody_ContactPointCallback(ref HkContactPointEvent value)
	{
		if (IsDead || Physics == null || Physics.CharacterProxy == null || MySession.Static == null)
		{
			return;
		}
		HkRigidBody bodyA = value.Base.BodyA;
		HkRigidBody bodyB = value.Base.BodyB;
		if (bodyA == null || bodyB == null || bodyA.UserObject == null || bodyB.UserObject == null)
		{
			return;
		}
		MyVoxelPhysicsBody otherPhysicsBody = value.GetOtherEntity(this).Physics as MyVoxelPhysicsBody;
		Vector3 contactPointPosition = value.ContactPoint.Position;
		Vector3 contactPointNormal = value.ContactPoint.Normal;
		if (otherPhysicsBody != null)
		{
			MySandboxGame.Static.Invoke(() =>
			{
				if (Render != null)
				{
					Render.TrySpawnWalkingParticles(otherPhysicsBody, contactPointPosition, contactPointNormal);
				}
			}, "MyCharacter.RigidBody_ContactPointCallback.TrySpawnWalkingParticles");
			MyVoxelBase myVoxelBase = (MyVoxelBase)value.GetOtherEntity(this);
			if (CanProcessTrails(myVoxelBase))
			{
				Vector3D worldPosition = Physics.ClusterToWorld(value.ContactPoint.Position);
				MyVoxelMaterialDefinition materialAt = myVoxelBase.GetMaterialAt(ref worldPosition);
				if (materialAt != null)
				{
					TrailContactProperties contactProperties = new TrailContactProperties
					{
						ContactEntityId = myVoxelBase.EntityId,
						ContactPosition = worldPosition,
						VoxelMaterial = materialAt.Id.SubtypeId,
						PhysicalMaterial = materialAt.MaterialTypeNameHash
					};
					ProcessTrails(contactProperties);
				}
			}
		}
		MyPhysicsBody body = bodyA.GetBody();
		MyPhysicsBody body2 = bodyB.GetBody();
		int bodyIdx = 0;
		MyEntity other = body.Entity as MyEntity;
		HkRigidBody hkRigidBody = bodyA;
		Vector3 vector = value.ContactPoint.Normal;
		if (other == this)
		{
			bodyIdx = 1;
			other = body2.Entity as MyEntity;
			hkRigidBody = bodyB;
			vector = -vector;
		}
		if (other is MyCharacter { Physics: not null, IsDead: false } myCharacter && (myCharacter.Physics.CharacterProxy == null || (Physics.CharacterProxy.Supported && myCharacter.Physics.CharacterProxy.Supported)))
		{
			return;
		}
		if (other is MyCubeGrid myCubeGrid)
		{
			if (IsOnLadder)
			{
				uint shapeKey = value.GetShapeKey(bodyIdx);
				bool flag = shapeKey == uint.MaxValue;
				if (!flag)
				{
					MySlimBlock blockFromShapeKey = myCubeGrid.Physics.Shape.GetBlockFromShapeKey(shapeKey);
					if (blockFromShapeKey != null)
					{
						flag = blockFromShapeKey.FatBlock is MyLadder ladder && !ShouldCollideWith(ladder);
					}
				}
				if (flag)
				{
					HkContactPointProperties contactProperties2 = value.ContactProperties;
					contactProperties2.IsDisabled = true;
				}
			}
			if (MyFakes.ENABLE_REALISTIC_ON_TOUCH && SoundComp != null)
			{
				SoundComp.UpdateEntityEmitters(myCubeGrid);
			}
		}
		if (Math.Abs(value.SeparatingVelocity) < 3f)
		{
			return;
		}
		Vector3 linearVelocity = Physics.LinearVelocity;
		if ((linearVelocity - m_previousLinearVelocity).Length() > 10f)
		{
			return;
		}
		Vector3 velocityAtPoint = hkRigidBody.GetVelocityAtPoint(value.ContactPoint.Position);
		float num = linearVelocity.Length();
		float num2 = velocityAtPoint.Length();
		Vector3 vector2 = ((num > 0f) ? Vector3.Normalize(linearVelocity) : Vector3.Zero);
		Vector3 vector3 = ((num2 > 0f) ? Vector3.Normalize(velocityAtPoint) : Vector3.Zero);
		float num3 = ((num > 0f) ? Vector3.Dot(vector2, vector) : 0f);
		float num4 = ((num2 > 0f) ? (0f - Vector3.Dot(vector3, vector)) : 0f);
		num *= num3;
		num2 *= num4;
		float num5 = Math.Min(num + num2, Math.Abs(value.SeparatingVelocity) - 17f);
		if (num5 >= -8f && m_canPlayImpact <= 0f)
		{
			m_canPlayImpact = 0.3f;
			HkContactPointEvent hkContactPointEvent = value;
			Func<bool> canHear = () =>
			{
				if (MySession.Static.ControlledEntity != null)
				{
					MyEntity topMostParent = MySession.Static.ControlledEntity.Entity.GetTopMostParent();
					if (topMostParent != hkContactPointEvent.GetPhysicsBody(0).Entity)
					{
						return topMostParent == hkContactPointEvent.GetPhysicsBody(1).Entity;
					}
					return true;
				}
				return false;
			};
			Vector3D vector3D = Physics.ClusterToWorld(value.ContactPoint.Position);
			MyStringHash materialAt2 = body2.GetMaterialAt(vector3D - value.ContactPoint.Normal * 0.1f);
			float volume = ((Math.Abs(value.SeparatingVelocity) < 15f) ? (0.5f + Math.Abs(value.SeparatingVelocity) / 30f) : 1f);
			MyAudioComponent.PlayContactSound(Entity.EntityId, m_stringIdHit, vector3D, m_physicalMaterialHash, materialAt2, volume, canHear);
		}
		if (!Sync.IsServer || num5 < 0f)
		{
			return;
		}
		float mass = Physics.Mass;
		float mass2 = hkRigidBody.Mass;
		float num6;
		if (mass > mass2 && !hkRigidBody.IsFixedOrKeyframed)
		{
			num6 = mass2;
		}
		else
		{
			num6 = 70f;
			if (Physics.CharacterProxy.Supported && !hkRigidBody.IsFixedOrKeyframed)
			{
				num6 += Math.Abs(Vector3.Dot(Vector3.Normalize(velocityAtPoint), Physics.CharacterProxy.SupportNormal)) * mass2 / 10f;
			}
		}
		float impact = num6 * num5 * num5 / 2f;
		if (num2 > 2f)
		{
			impact -= 400f;
		}
		else if (num2 == 0f && impact > 100f)
		{
			impact /= 80f;
		}
		impact /= 10f;
		if (!(impact >= 1f) || !Sync.IsServer)
		{
			return;
		}
		VRage.ModAPI.IMyEntity entity = value.GetPhysicsBody(0).Entity;
		if (entity == this)
		{
			entity = value.GetPhysicsBody(1).Entity;
		}
		if (entity is MyMissile myMissile)
		{
			if (MySession.Static.Settings.EnableFriendlyFire)
			{
				if (!myMissile.IsCharacterIdFriendly(GetIdentity().IdentityId))
				{
					MyStringHash sn = myMissile.AmmoDefinition.Id.SubtypeId;
					MySandboxGame.Static.Invoke(() =>
					{
						DoDamage(impact, MyDamageType.Rocket, updateSync: true, (other != null) ? other.EntityId : 0, sn);
					}, "MyCharacter.DoDamage");
				}
			}
			else
			{
				MyStringHash sn2 = myMissile.AmmoDefinition.Id.SubtypeId;
				MySandboxGame.Static.Invoke(() =>
				{
					DoDamage(impact, MyDamageType.Rocket, updateSync: true, (other != null) ? other.EntityId : 0, sn2);
				}, "MyCharacter.DoDamage");
			}
		}
		else
		{
			MySandboxGame.Static.Invoke(() =>
			{
				DoDamage(impact, MyDamageType.Environment, updateSync: true, (other != null) ? other.EntityId : 0);
			}, "MyCharacter.DoDamage");
		}
	}

	private bool CanProcessTrails(MyVoxelBase otherEntity)
	{
		if (otherEntity != null && !JetpackRunning && IsPlayer)
		{
			_ = Definition.FootprintDecal;
			return !string.IsNullOrEmpty(Definition.FootprintDecal.String);
		}
		return false;
	}

	private void ProcessTrails(TrailContactProperties contactProperties)
	{
		if (Sync.IsDedicated)
		{
			return;
		}
		float movementMultiplierForMovementState = GetMovementMultiplierForMovementState(m_currentMovementState);
		float num = 5.6f * (IsCrouching ? 0.2f : 1f) * movementMultiplierForMovementState;
		if (!m_forceStandingFootprints && LastTrail != null && (LastTrail.Position - contactProperties.ContactPosition).LengthSquared() < (double)num)
		{
			return;
		}
		IReadOnlyList<MyDecalMaterial> decalMaterials = null;
		bool flag = false;
		flag = MyDecalMaterials.TryGetDecalMaterial(m_footStepStringHash.String, contactProperties.PhysicalMaterial.String, out decalMaterials, contactProperties.VoxelMaterial);
		if (!flag)
		{
			flag = MyDecalMaterials.TryGetDecalMaterial(m_footStepStringHash.String, "GenericMaterial", out decalMaterials, contactProperties.VoxelMaterial);
		}
		if (!flag || decalMaterials == null || decalMaterials.Count <= 0)
		{
			return;
		}
		MyPhysics.HitInfo? hitInfo = MyPhysics.CastRay(contactProperties.ContactPosition + WorldMatrix.Up, contactProperties.ContactPosition - WorldMatrix.Up, 28);
		if (hitInfo.HasValue)
		{
			if (m_forceStandingFootprints)
			{
				if (LastTrail == null || (LastTrail.Position - contactProperties.ContactPosition + WorldMatrix.Up * 0.05000000074505806).LengthSquared() > 0.5599999904632569)
				{
					LastTrail = null;
					((IMyTrackTrails)this).AddTrails(hitInfo.Value.Position, (Vector3D)hitInfo.Value.HkHitInfo.Normal, (Vector3D)m_lastRotation.Forward, contactProperties.ContactEntityId, decalMaterials[0].Target, contactProperties.VoxelMaterial);
					LastTrail = null;
					((IMyTrackTrails)this).AddTrails(hitInfo.Value.Position, (Vector3D)hitInfo.Value.HkHitInfo.Normal, (Vector3D)m_lastRotation.Forward, contactProperties.ContactEntityId, decalMaterials[0].Target, contactProperties.VoxelMaterial);
				}
				else
				{
					LastTrail = null;
					((IMyTrackTrails)this).AddTrails(hitInfo.Value.Position, (Vector3D)hitInfo.Value.HkHitInfo.Normal, (Vector3D)m_lastRotation.Forward, contactProperties.ContactEntityId, decalMaterials[0].Target, contactProperties.VoxelMaterial);
				}
			}
			else
			{
				((IMyTrackTrails)this).AddTrails(hitInfo.Value.Position, (Vector3D)hitInfo.Value.HkHitInfo.Normal, (Vector3D)m_lastRotation.Forward, contactProperties.ContactEntityId, decalMaterials[0].Target, contactProperties.VoxelMaterial);
			}
		}
		m_forceStandingFootprints = false;
	}

	private void InitWeapon(MyObjectBuilder_EntityBase weapon)
	{
		if (weapon == null)
		{
			return;
		}
		if ((m_rightHandItemBone == -1 || weapon != null) && m_currentWeapon != null)
		{
			DisposeWeapon();
		}
		MyPhysicalItemDefinition physicalItemForHandItem = MyDefinitionManager.Static.GetPhysicalItemForHandItem(weapon.GetId());
		bool flag = physicalItemForHandItem != null && (!MySession.Static.SurvivalMode || this.GetInventory().GetItemAmount(physicalItemForHandItem.Id) > 0);
		if ((m_rightHandItemBone != -1) & flag)
		{
			m_currentWeapon = CreateGun(weapon);
			if (m_currentWeapon is MyEntity myEntity)
			{
				myEntity.Render.DrawInAllCascades = true;
			}
		}
	}

	private void ValidateBonesProperties()
	{
		if (m_rightHandItemBone == -1 && m_currentWeapon != null)
		{
			DisposeWeapon();
		}
	}

	private void DisposeWeapon()
	{
		if (m_currentWeapon is MyEntity myEntity)
		{
			myEntity.EntityId = 0L;
			myEntity.Close();
			m_currentWeapon = null;
		}
	}

	public override MyObjectBuilder_EntityBase GetObjectBuilder(bool copy = false)
	{
		MyObjectBuilder_Character myObjectBuilder_Character = (MyObjectBuilder_Character)base.GetObjectBuilder(copy);
		myObjectBuilder_Character.CharacterModel = m_characterModel;
		myObjectBuilder_Character.ColorMaskHSV = ColorMask;
		if (this.GetInventory() != null && !MyFakes.ENABLE_MEDIEVAL_INVENTORY)
		{
			myObjectBuilder_Character.Inventory = this.GetInventory().GetObjectBuilder();
		}
		else
		{
			myObjectBuilder_Character.Inventory = null;
		}
		if (m_currentWeapon != null)
		{
			myObjectBuilder_Character.HandWeapon = ((MyEntity)m_currentWeapon).GetObjectBuilder();
		}
		myObjectBuilder_Character.Battery = m_suitBattery.GetObjectBuilder();
		myObjectBuilder_Character.LightEnabled = m_lightEnabled;
		myObjectBuilder_Character.HeadAngle = new Vector2(m_headLocalXAngle, m_headLocalYAngle);
		myObjectBuilder_Character.LinearVelocity = ((Physics != null) ? Physics.LinearVelocity : Vector3.Zero);
		myObjectBuilder_Character.Health = null;
		myObjectBuilder_Character.LootingCounter = m_currentLootingCounter;
		myObjectBuilder_Character.DisplayName = DisplayName;
		myObjectBuilder_Character.CharacterGeneralDamageModifier = CharacterGeneralDamageModifier;
		myObjectBuilder_Character.IsInFirstPersonView = Sandbox.Engine.Platform.Game.IsDedicated || m_isInFirstPersonView;
		myObjectBuilder_Character.EnableBroadcasting = RadioBroadcaster.WantsToBeEnabled;
		myObjectBuilder_Character.MovementState = m_currentMovementState;
		if (Components != null)
		{
			if (myObjectBuilder_Character.EnabledComponents == null)
			{
				myObjectBuilder_Character.EnabledComponents = new List<string>();
			}
			foreach (MyComponentBase component in Components)
			{
				foreach (KeyValuePair<MyStringId, Tuple<Type, Type>> characterComponent in MyCharacterComponentTypes.CharacterComponents)
				{
					if (characterComponent.Value.Item2 == component.GetType() && !myObjectBuilder_Character.EnabledComponents.Contains(characterComponent.Key.ToString()))
					{
						myObjectBuilder_Character.EnabledComponents.Add(characterComponent.Key.ToString());
					}
				}
			}
			if (JetpackComp != null)
			{
				JetpackComp.GetObjectBuilder(myObjectBuilder_Character);
			}
			if (OxygenComponent != null)
			{
				OxygenComponent.GetObjectBuilder(myObjectBuilder_Character);
			}
		}
		if (m_idModule.Owner != 0L)
		{
			myObjectBuilder_Character.OwningPlayerIdentityId = m_idModule.Owner;
		}
		else
		{
			myObjectBuilder_Character.OwningPlayerIdentityId = Sync.Players.TryGetIdentityId(m_controlInfo.Value.SteamId, m_controlInfo.Value.SerialId);
		}
		myObjectBuilder_Character.IsPersistenceCharacter = IsPersistenceCharacter;
		myObjectBuilder_Character.RelativeDampeningEntity = ((RelativeDampeningEntity != null) ? RelativeDampeningEntity.EntityId : 0);
		if (GetIdentity() != null && GetIdentity().BuildPlanner.Count > 0)
		{
			myObjectBuilder_Character.BuildPlanner = SaveBuildPlanner().ToList();
		}
		myObjectBuilder_Character.EnableBroadcastingPlayerToggle = m_enableBroadcastingPlayerToggle;
		myObjectBuilder_Character.CharacterSpeedDebuff = m_characterSpeedDebuff;
		myObjectBuilder_Character.CharacterFeetOffset = m_characterFeetOffset;
		return myObjectBuilder_Character;
	}

	protected override void Closing()
	{
		CloseInternal();
		if (m_breath != null)
		{
			m_breath.Close();
		}
		base.Closing();
	}

	private void CloseInternal()
	{
		if (m_currentWeapon != null)
		{
			((MyEntity)m_currentWeapon).Close();
			m_currentWeapon = null;
		}
		if (m_leftHandItem != null)
		{
			m_leftHandItem.Close();
			m_leftHandItem = null;
		}
		if (m_magBootsOnGridSmoothing != null)
		{
			m_magBootsOnGridSmoothing = null;
		}
		RemoveNotifications();
		RadioBroadcaster.Enabled = false;
		if (MyToolbarComponent.CharacterToolbar != null)
		{
			MyToolbarComponent.CharacterToolbar.ItemChanged -= Toolbar_ItemChanged;
		}
		AimAssistComponent?.CloseAimAssistPhysics();
	}

	public void UpdatePredictionFlag()
	{
		if (Sync.IsServer || IsDead)
		{
			IsClientPredicted = true;
			return;
		}
		if (ForceDisablePrediction && MySandboxGame.Static.SimulationTime.Seconds > m_forceDisablePredictionTime + 10.0)
		{
			ForceDisablePrediction = false;
		}
		bool flag = MySession.Static.TopMostControlledEntity == this;
		bool flag2 = (MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_CHARACTER & flag) && !IsDead && (!JetpackRunning || MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_CHARACTER_IN_JETPACK) && !ForceDisablePrediction && !AlwaysDisablePrediction;
		if (ControllerInfo.IsLocallyControlled())
		{
			HkShape shape = HkShape.Empty;
			MyCharacterProxy characterProxy = Physics.CharacterProxy;
			if (characterProxy != null)
			{
				shape = characterProxy.GetCollisionShape();
			}
			if (!shape.IsZero)
			{
				using (MyUtils.ReuseCollection(ref m_physicsCollisionResults))
				{
					MatrixD matrix = Physics.GetWorldMatrix();
					matrix.Translation += Vector3D.TransformNormal(Physics.Center, ref matrix);
					Vector3D translation = matrix.Translation;
					Quaternion rotation = Quaternion.CreateFromRotationMatrix(in matrix);
					MyPhysics.GetPenetrationsShape(shape, ref translation, ref rotation, m_physicsCollisionResults, 30);
					foreach (HkBodyCollision physicsCollisionResult in m_physicsCollisionResults)
					{
						if (!(physicsCollisionResult.Body.UserObject is MyGridPhysics myGridPhysics))
						{
							continue;
						}
						if (IsOnLadder)
						{
							MySlimBlock blockFromShapeKey = myGridPhysics.Shape.GetBlockFromShapeKey(physicsCollisionResult.ShapeKey);
							if (blockFromShapeKey != null && blockFromShapeKey.FatBlock is MyLadder && !ShouldCollideWith(blockFromShapeKey.FatBlock as MyLadder))
							{
								ForceDisablePrediction = false;
								flag2 = true;
								continue;
							}
						}
						ForceDisablePrediction = true;
						flag2 = false;
						break;
					}
				}
			}
		}
		if (IsClientPredicted != flag2)
		{
			IsClientPredicted = flag2;
		}
		MyEntities.InvokeLater(UpdateCharacterPhysics);
	}

	private void UpdateFirstPerson()
	{
		m_isInFirstPerson = MySession.Static.CameraController == this && IsInFirstPersonView;
		bool flag = ControllerInfo.IsLocallyControlled() && MySession.Static.CameraController == this;
		bool flag2 = (m_isInFirstPerson || ForceFirstPersonCamera) & flag;
		if (m_wasInFirstPerson != flag2 && m_currentMovementState != MyCharacterMovementEnum.Sitting)
		{
			MySector.MainCamera.Zoom.ApplyToFov = flag2;
			UpdateNearFlag();
		}
		if (flag2 && JetpackRunning && (!m_headLocalXAngle.IsZero() || !m_headLocalYAngle.IsZero()) && !MyInput.Static.IsGameControlPressed(MyControlsSpace.LOOKAROUND))
		{
			SetLocalHeadAnimation(0f, 0f, 0.3f);
		}
		m_wasInFirstPerson = flag2;
	}

	public override void Simulate()
	{
		base.Simulate();
		SimulateCachedCommands(beforeMoveAndRotate: true);
		MoveAndRotateInternal();
		SimulateCachedCommands(beforeMoveAndRotate: false);
		SimulateComponents();
		if (JetpackComp == null)
		{
			UpdateMovement();
		}
	}

	internal void UpdateMovement()
	{
		if (IsDead || m_currentMovementState == MyCharacterMovementEnum.Sitting || MySandboxGame.IsPaused || Physics.CharacterProxy == null)
		{
			return;
		}
		Vector3 linearVelocity = Physics.LinearVelocity;
		Vector3 angularVelocity = Physics.AngularVelocity;
		if (!JetpackRunning)
		{
			bool supported = Physics.CharacterProxy.Supported;
			Physics.CharacterProxy.GetSupportingEntities(m_supportedEntitiesTmp);
			Physics.CharacterProxy.StepSimulation(1f / 60f);
			bool supported2 = Physics.CharacterProxy.Supported;
			if (((!Sync.IsServer && !supported2) & supported) && m_supportedEntitiesTmp.Count > 0 && m_supportedEntitiesTmp[0].Physics?.RigidBody != null)
			{
				Vector3D worldPos = WorldMatrix.Translation;
				m_supportedEntitiesTmp[0].Physics.GetVelocityAtPointLocal(ref worldPos, out var linearVelocity2);
				Vector3 vector = Physics.LinearVelocity - Physics.LinearVelocityLocal;
				Physics.LinearVelocity = Physics.LinearVelocityLocal + linearVelocity2 - vector;
			}
			m_supportedEntitiesTmp.Clear();
		}
		else
		{
			Physics.CharacterProxy.UpdateSupport(1f / 60f);
			Physics.CharacterProxy.ApplyGravity(Physics.Gravity);
			MyCharacterDefinition definition = Definition;
			Vector3 angularVelocity2 = Physics.CharacterProxy.AngularVelocity;
			float num = angularVelocity2.Length();
			if (num < definition.RecoilJetpackDampeningRadPerFrame || m_currentWeapon == null || !m_currentWeapon.IsRecoiling)
			{
				Physics.CharacterProxy.AngularVelocity = Vector3.Zero;
			}
			else if (num != 0f)
			{
				Physics.CharacterProxy.AngularVelocity = (num - definition.RecoilJetpackDampeningRadPerFrame) / num * angularVelocity2;
			}
		}
		if (!Sync.IsServer && !IsClientPredicted)
		{
			Physics.LinearVelocity = linearVelocity;
			Physics.AngularVelocity = angularVelocity;
		}
	}

	private void MoveAndRotateInternal()
	{
		if (ControllerInfo.IsLocallyControlled() || ((UsingEntity == null || IsOnLadder) && m_cachedCommands != null && m_cachedCommands.Count == 0) || (Parent == null && MySessionComponentReplay.Static.IsEntityBeingReplayed(EntityId)))
		{
			MoveAndRotateInternal(MoveIndicator, RotationIndicator, RollIndicator, RotationCenterIndicator);
		}
	}

	private void SimulateCachedCommands(bool beforeMoveAndRotate)
	{
		if (m_cachedCommands == null)
		{
			return;
		}
		if ((UsingEntity != null && !IsOnLadder) || IsDead)
		{
			m_cachedCommands.Clear();
		}
		foreach (IMyNetworkCommand cachedCommand in m_cachedCommands)
		{
			if (cachedCommand.ExecuteBeforeMoveAndRotate == beforeMoveAndRotate)
			{
				cachedCommand.Apply();
			}
		}
		if (!beforeMoveAndRotate)
		{
			m_cachedCommands.Clear();
		}
	}

	private bool TryGetEmpHeadlampFlickerPower(out float power)
	{
		if (Components.TryGet<MyEmpCharacterComponent>(out var component))
		{
			return component.TryGetHeadlampFlickerPower(out power);
		}
		power = 0f;
		return false;
	}

	public void UpdateLightPower(bool chargeImmediately = false)
	{
		float currentLightPower = m_currentLightPower;
		float power;
		if (m_lightPowerFromProducer > 0f && m_lightEnabled && !IsElectricityDisrupted)
		{
			if (chargeImmediately)
			{
				m_currentLightPower = 1f;
			}
			else
			{
				m_currentLightPower = MathHelper.Clamp(m_currentLightPower + m_lightTurningOnSpeed, 0f, 1f);
			}
		}
		else if (!chargeImmediately && TryGetEmpHeadlampFlickerPower(out power))
		{
			m_currentLightPower = power;
		}
		else
		{
			m_currentLightPower = (chargeImmediately ? 0f : MathHelper.Clamp(m_currentLightPower - m_lightTurningOffSpeed, 0f, 1f));
		}
		if (Render != null)
		{
			Render.UpdateLight(m_currentLightPower, currentLightPower != m_currentLightPower, LIGHT_PARAMETERS_CHANGED);
		}
	}

	public override void UpdateBeforeSimulation10()
	{
		base.UpdateBeforeSimulation10();
		SuitRechargeDistributor.UpdateBeforeSimulation();
		RadioReceiver.UpdateBroadcastersInRange();
		if (this == MySession.Static.LocalCharacter)
		{
			RadioReceiver.UpdateHud();
		}
	}

	public bool HasAccessToLogicalGroup(MyGridLogicalGroupData group)
	{
		return RadioReceiver.HasAccessToLogicalGroup(group);
	}

	public override void UpdateBeforeSimulation100()
	{
		base.UpdateBeforeSimulation100();
		if (Sync.IsServer)
		{
			m_suitBattery.UpdateOnServer100();
			MyMultiplayer.RaiseEvent(this, (MyCharacter s) => s.SyncCapacitySuccess, m_suitBattery.ResourceSource.RemainingCapacityByType(MyResourceDistributorComponent.ElectricityId));
			if (!m_suitBattery.ResourceSource.HasCapacityRemaining)
			{
				MyTemperatureLevel myTemperatureLevel = MySectorWeatherComponent.TemperatureToLevel(GetOutsideTemperature());
				float num = 0f;
				switch (myTemperatureLevel)
				{
				case MyTemperatureLevel.ExtremeFreeze:
				case MyTemperatureLevel.ExtremeHot:
					num = 5f;
					break;
				case MyTemperatureLevel.Freeze:
				case MyTemperatureLevel.Hot:
					num = 2f;
					break;
				}
				if (num > 0f)
				{
					DoDamage(num, MyDamageType.Temperature, updateSync: true, 0L);
				}
			}
		}
		UpdateComponentsBeforeSimulation100();
		if (m_relativeDampeningEntityInit != 0L && JetpackComp != null && !JetpackComp.DampenersTurnedOn)
		{
			m_relativeDampeningEntityInit = 0L;
		}
		if (RelativeDampeningEntity == null && m_relativeDampeningEntityInit != 0L)
		{
			RelativeDampeningEntity = MyEntities.GetEntityByIdOrDefault(m_relativeDampeningEntityInit);
			if (RelativeDampeningEntity != null)
			{
				m_relativeDampeningEntityInit = 0L;
			}
		}
		if (RelativeDampeningEntity != null)
		{
			MyEntityThrustComponent.UpdateRelativeDampeningEntity(this, RelativeDampeningEntity);
		}
	}

	[Event(null, 2621)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void SyncCapacitySuccess(float remainingCapacity)
	{
		if (!Sync.IsServer)
		{
			m_suitBattery.ResourceSource.SetRemainingCapacityByType(MyResourceDistributorComponent.ElectricityId, remainingCapacity);
		}
	}

	public override void UpdateAfterSimulation10()
	{
		base.UpdateAfterSimulation10();
		UpdateComponentsAfterSimulation10();
		UpdateCameraDistance();
		if (Sync.IsServer)
		{
			UpdateBootsStateAndEmmisivity();
		}
	}

	private void UpdateBootsStateAndEmmisivity()
	{
		m_needsUpdateBoots = false;
		if (IsMagneticBootsEnabled && !IsDead && !IsSitting && Physics.CharacterProxy.Supported)
		{
			m_bootsState.Value = MyBootsState.Enabled;
		}
		else if ((JetpackRunning || IsFalling || IsJumping) && Physics.CharacterProxy != null && Physics.CharacterProxy.Supported && m_gravity.LengthSquared() < 0.001f)
		{
			m_bootsState.Value = MyBootsState.Proximity;
		}
		else
		{
			m_bootsState.Value = MyBootsState.Disabled;
		}
	}

	private void OnBootsStateChanged(SyncBase obj)
	{
		if (!Sync.IsDedicated && SoundComp != null && Render != null)
		{
			switch (m_bootsState.Value)
			{
			case MyBootsState.Enabled:
				MyRenderProxy.UpdateColorEmissivity(Render.RenderObjectIDs[0], 0, "Emissive", Color.ForestGreen, 1f);
				SoundComp.PlayMagneticBootsStart();
				break;
			case MyBootsState.Proximity:
				MyRenderProxy.UpdateColorEmissivity(Render.RenderObjectIDs[0], 0, "Emissive", Color.Yellow, 1f);
				SoundComp.PlayMagneticBootsProximity();
				break;
			case MyBootsState.Disabled:
				MyRenderProxy.UpdateColorEmissivity(Render.RenderObjectIDs[0], 0, "Emissive", Color.White, 0f);
				SoundComp.PlayMagneticBootsEnd();
				break;
			}
		}
		m_movementsFlagsChanged = true;
	}

	private void UpdateCameraDistance()
	{
		m_cameraDistance = (float)Vector3D.Distance(MySector.MainCamera.Position, WorldMatrix.Translation);
	}

	public void DrawHud(IMyCameraController camera, long playerId)
	{
		MyHud.Crosshair.Recenter();
		if (m_currentWeapon != null)
		{
			m_currentWeapon.DrawHud(camera, playerId);
		}
	}

	private void UpdateCharacterStateChange()
	{
		if (!IsDead && Physics.CharacterProxy != null)
		{
			OnCharacterStateChanged(Physics.CharacterProxy.GetState());
		}
	}

	private void UpdateRespawnAndLooting()
	{
		if (m_currentRespawnCounter > 0f)
		{
			MyPlayer myPlayer = TryGetPlayer();
			m_currentRespawnCounter -= 1f / 60f;
			if (m_respawnNotification != null)
			{
				m_respawnNotification.SetTextFormatArguments((int)m_currentRespawnCounter);
			}
			if (m_currentRespawnCounter <= 0f && Sync.IsServer && myPlayer != null)
			{
				Sync.Players.KillPlayer(myPlayer);
			}
		}
		UpdateLooting(1f / 60f);
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		UpdateAssetModifiers();
		UpdateOutsideTemperature();
		if (MyMultiplayer.Static != null && Sync.IsServer)
		{
			IsClientOnline = Sync.Players.IsPlayerOnline(GetPlayerIdentityId());
		}
		else
		{
			IsClientOnline = null;
		}
	}

	private bool UpdateLooting(float amount)
	{
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && MyDebugDrawSettings.DEBUG_DRAW_CHARACTER_MISC)
		{
			MyRenderProxy.DebugDrawText3D(WorldMatrix.Translation, m_currentLootingCounter.ToString("n1"), Color.Green, 1f, depthRead: false);
		}
		if (m_currentLootingCounter > 0f)
		{
			m_currentLootingCounter -= amount;
			if (m_currentLootingCounter <= 0f && Sync.IsServer)
			{
				Close();
				Save = false;
				return true;
			}
		}
		return false;
	}

	private void UpdateBobQueue()
	{
		int num = (IsInFirstPersonView ? m_headBoneIndex : m_camera3rdBoneIndex);
		if (num != -1)
		{
			m_bobQueue.Enqueue(BoneAbsoluteTransforms[num].Translation);
			int num2 = ((m_currentMovementState == MyCharacterMovementEnum.Standing || m_currentMovementState == MyCharacterMovementEnum.Sitting || m_currentMovementState == MyCharacterMovementEnum.Crouching || m_currentMovementState == MyCharacterMovementEnum.RotatingLeft || m_currentMovementState == MyCharacterMovementEnum.RotatingRight || m_currentMovementState == MyCharacterMovementEnum.Died) ? 5 : 20);
			if (WantsCrouch)
			{
				num2 = 3;
			}
			while (m_bobQueue.Count > num2)
			{
				m_bobQueue.Dequeue();
			}
		}
	}

	private void UpdateFallAndSpine()
	{
		MyCharacterJetpackComponent jetpackComp = JetpackComp;
		if (JetpackComp != null)
		{
			JetpackComp.UpdateFall();
		}
		if (m_isFalling && !JetpackRunning)
		{
			m_currentFallingTime += 1f / 60f;
			if (m_currentFallingTime > 0.3f && !m_isFallingAnimationPlayed)
			{
				SwitchAnimation(MyCharacterMovementEnum.Falling, checkState: false);
				m_isFallingAnimationPlayed = true;
			}
		}
		if ((!JetpackRunning || (jetpackComp.Running && ((IsLocalHeadAnimationInProgress() && !IsBotControlled()) || Definition.VerticalPositionFlyingOnly))) && !IsDead && !IsSitting && !IsOnLadder)
		{
			float num = (IsInFirstPersonView ? m_characterDefinition.BendMultiplier1st : m_characterDefinition.BendMultiplier3rd);
			if (UseNewAnimationSystem)
			{
				float num2 = MathHelper.Clamp(0f - m_headLocalXAngle, -89.9f, 89f);
				float num3 = m_characterDefinition.BendMultiplier3rd * num2;
				if (IsBotControlled())
				{
					m_botLeaning = num3;
				}
				else if (MySession.Static.LocalCharacter == this && (!MyInput.Static.IsLookAround() || IsInFirstPersonView || ForceFirstPersonCamera || CurrentWeapon != null))
				{
					m_animLeaning.Value = num3;
				}
			}
			else
			{
				float num4 = MathHelper.Clamp(0f - m_headLocalXAngle, -45f, 89f);
				Quaternion rotation = Quaternion.CreateFromAxisAngle(Vector3.Backward, MathHelper.ToRadians(num * num4));
				Quaternion rotationForClients = Quaternion.CreateFromAxisAngle(Vector3.Backward, MathHelper.ToRadians(m_characterDefinition.BendMultiplier3rd * num4));
				SetSpineAdditionalRotation(rotation, rotationForClients);
			}
		}
		else if (UseNewAnimationSystem)
		{
			if (IsBotControlled())
			{
				m_botLeaning = 0f;
			}
			else if (MySession.Static.LocalCharacter == this)
			{
				m_animLeaning.Value = 0f;
			}
		}
		else
		{
			SetSpineAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Backward, 0f), Quaternion.CreateFromAxisAngle(Vector3.Backward, 0f));
		}
		if (m_currentWeapon != null || IsDead || JetpackRunning || IsSitting)
		{
			SetHandAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Forward, MathHelper.ToRadians(0f)));
			SetUpperHandAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Forward, MathHelper.ToRadians(0f)));
		}
	}

	private bool IsBotControlled()
	{
		return TryGetPlayer()?.IsBot ?? false;
	}

	private void UpdateShooting()
	{
		if (IsClientOnline.HasValue && !IsClientOnline.Value)
		{
			return;
		}
		if (m_currentWeapon != null)
		{
			if (MySession.Static.LocalCharacter == this && !(MyScreenManager.GetScreenWithFocus() is MyGuiScreenGamePlay) && MyScreenManager.IsAnyScreenOpening() && (MyInput.Static.IsGameControlPressed(MyControlsSpace.PRIMARY_TOOL_ACTION) || MyInput.Static.IsGameControlPressed(MyControlsSpace.SECONDARY_TOOL_ACTION)))
			{
				EndShootAll();
			}
			UpdateAmmoState();
			if (m_currentWeapon.IsShooting)
			{
				m_currentShootPositionTime = 0.1f;
			}
			ShootInternal();
			if (m_currentWeapon != null)
			{
				if (Sync.IsServer && m_currentWeapon.CanReload() && m_currentWeapon.NeedsReload)
				{
					if (!m_currentWeapon.IsReloading)
					{
						m_currentWeapon.Reload();
						PlayReloadAnimation();
					}
				}
				else if (IsIronSighted && m_currentWeapon.IsReloading)
				{
					EnableIronsight(enable: false, newKeyPress: true, changeCamera: true, hideCrosshairWhenAiming: true, forceChange: true);
				}
			}
		}
		else if (m_usingByPrimary)
		{
			if (!MyControllerHelper.IsControl(MySession.Static.ControlledEntity?.ControlContext ?? MySpaceBindingCreator.CX_BASE, MyControlsSpace.PRIMARY_TOOL_ACTION, MyControlStateType.PRESSED))
			{
				m_usingByPrimary = false;
			}
			UseContinues();
		}
		if (m_currentShotTime > 0f)
		{
			m_currentShotTime -= 1f / 60f;
			if (m_currentShotTime <= 0f)
			{
				m_currentShotTime = 0f;
			}
		}
		if (m_currentShootPositionTime > 0f)
		{
			m_currentShootPositionTime -= 1f / 60f;
			if (m_currentShootPositionTime <= 0f)
			{
				m_currentShootPositionTime = 0f;
			}
		}
	}

	private bool CanControlledBlockShoot()
	{
		return true;
	}

	internal void UpdatePhysicalMovement()
	{
		if (!MySandboxGame.IsGameReady || Physics == null || !Physics.Enabled || !MySession.Static.Ready || Physics.HavokWorld == null)
		{
			return;
		}
		MyCharacterJetpackComponent jetpackComp = JetpackComp;
		bool flag = jetpackComp?.UpdatePhysicalMovement() ?? false;
		bool flag2 = MyGravityProviderSystem.IsGravityReady();
		m_gravity = MyGravityProviderSystem.CalculateTotalGravityInPoint(PositionComp.WorldAABB.Center) + Physics.HavokWorld.Gravity;
		if (m_gravity.Length() > 100f)
		{
			m_gravity.Normalize();
			m_gravity *= 100f;
		}
		MatrixD worldMatrix = WorldMatrix;
		bool flag3 = false;
		bool flag4 = true;
		MatrixD worldMatrix2 = Physics.GetWorldMatrix();
		MyPhysics.HitInfo? hitInfo = MyPhysics.CastRay(worldMatrix2.Translation + worldMatrix2.Up, worldMatrix2.Translation + worldMatrix2.Down * 0.5, 30);
		if ((!flag || Definition.VerticalPositionFlyingOnly || IsMagneticBootsEnabled) && !IsDead && !IsOnLadder)
		{
			Vector3 chUp = worldMatrix.Up;
			Vector3 chForward = worldMatrix.Forward;
			if (Physics.CharacterProxy != null)
			{
				if (!Physics.CharacterProxy.Up.IsValid() || !Physics.CharacterProxy.Forward.IsValid())
				{
					Physics.CharacterProxy.SetForwardAndUp(worldMatrix.Forward, worldMatrix.Up);
				}
				chUp = Physics.CharacterProxy.Up;
				chForward = Physics.CharacterProxy.Forward;
				if (!flag)
				{
					Physics.CharacterProxy.Gravity = m_gravity * MyPerGameSettings.CharacterGravityMultiplier;
				}
				else
				{
					Physics.CharacterProxy.Gravity = Vector3.Zero;
				}
			}
			if (MyFakes.ENABLE_CHARACTER_IK_FEET_OFFSET)
			{
				if (SoundComp.StandingOnGrid != null)
				{
					if (hitInfo.HasValue)
					{
						double num = Vector3D.Dot(worldMatrix2.Translation - hitInfo.Value.Position, worldMatrix2.Up);
						m_targetCharacterFeetOffset = 0f - (float)num;
					}
					else
					{
						m_targetCharacterFeetOffset = MyPerGameSettings.PhysicsConvexRadius * 0.5f;
					}
				}
				else if (SoundComp.StandingOnVoxel != null)
				{
					m_targetCharacterFeetOffset = (0f - MyPerGameSettings.PhysicsConvexRadius) * 0.5f;
				}
				else
				{
					m_targetCharacterFeetOffset = 0f;
				}
				m_characterFeetOffset = MathHelper.Lerp(m_characterFeetOffset, m_targetCharacterFeetOffset, 0.2f);
			}
			else
			{
				m_characterFeetOffset = 0f;
			}
			if (m_gravity.LengthSquared() > 0.1f && chUp != Vector3.Zero && m_gravity.IsValid())
			{
				UpdateStandup(ref m_gravity, ref chUp, ref chForward);
				if (jetpackComp != null)
				{
					jetpackComp.CurrentAutoEnableDelay = 0f;
				}
			}
			else
			{
				if (IsMagneticBootsEnabled)
				{
					Vector3 gravity = ((MyFakes.ENABLE_MAGBOOTS_ON_GRID_SMOOTHING && SoundComp.StandingOnVoxel == null && m_magBootsOnGridSmoothing != null && m_magBootsOnGridSmoothing.CanUseRayCastNormal()) ? (-m_magBootsOnGridSmoothing.SupportNormal) : (-Physics.CharacterProxy.SupportNormal));
					UpdateStandup(ref gravity, ref chUp, ref chForward);
					if (!IsMagneticBootsActive && Sync.IsServer)
					{
						m_needsUpdateBoots = true;
					}
				}
				else if (!IsJumping && !IsFalling && !JetpackRunning && Physics.CharacterProxy == null && hitInfo.HasValue)
				{
					Vector3 gravity2 = -hitInfo.Value.HkHitInfo.Normal;
					UpdateStandup(ref gravity2, ref chUp, ref chForward);
				}
				if ((jetpackComp != null && jetpackComp.CurrentAutoEnableDelay != -1f && !IsMagneticBootsActive) & flag2)
				{
					jetpackComp.CurrentAutoEnableDelay += 1f / 60f;
				}
			}
			if (Physics.CharacterProxy != null)
			{
				Physics.CharacterProxy.SetForwardAndUp(chForward, chUp);
			}
			else
			{
				flag4 = false;
				worldMatrix = MatrixD.CreateWorld(worldMatrix.Translation, chForward, chUp);
			}
		}
		else if (IsDead)
		{
			if (Physics.HasRigidBody && Physics.RigidBody.IsActive)
			{
				MyPlayer myPlayer;
				int num2;
				if ((myPlayer = TryGetPlayer()) != null)
				{
					_ = myPlayer.Id;
					num2 = (myPlayer.IsWildlifeAgent ? 1 : 0);
				}
				else
				{
					num2 = 0;
				}
				Vector3 gravity3 = m_gravity;
				if (num2 == 0 && Sync.IsDedicated && MyFakes.ENABLE_RAGDOLL && !MyFakes.ENABLE_RAGDOLL_CLIENT_SYNC)
				{
					gravity3 = Vector3.Zero;
				}
				Physics.RigidBody.Gravity = gravity3;
			}
		}
		else if (IsOnLadder && Physics.CharacterProxy != null)
		{
			Physics.CharacterProxy.Gravity = Vector3.Zero;
			MatrixD ladderWorldMatrix = GetLadderWorldMatrix();
			Physics.CharacterProxy.SetForwardAndUp(ladderWorldMatrix.Forward, ladderWorldMatrix.Up);
		}
		if (flag4)
		{
			worldMatrix = Physics.GetWorldMatrix();
		}
		if (Sync.IsServer)
		{
			worldMatrix.Translation += worldMatrix.Up * m_characterFeetOffset;
		}
		Vector3D vector3D = worldMatrix.Translation - WorldMatrix.Translation;
		if (vector3D.LengthSquared() > 9.999999747378752E-06 || Vector3D.DistanceSquared(WorldMatrix.Forward, worldMatrix.Forward) > 1.0000000116860974E-07 || Vector3D.DistanceSquared(WorldMatrix.Up, worldMatrix.Up) > 9.999999747378752E-06)
		{
			PositionComp.SetWorldMatrix(ref worldMatrix, (flag3 || !flag4) ? null : Physics);
		}
		else
		{
			vector3D = Vector3D.Zero;
		}
		MyCharacterProxy characterProxy = Physics.CharacterProxy;
		if (characterProxy != null)
		{
			HkCharacterRigidBody characterRigidBody = characterProxy.CharacterRigidBody;
			if (characterRigidBody != null)
			{
				characterRigidBody.InterpolatedVelocity = vector3D / 0.01666666753590107;
			}
		}
		if (IsClientPredicted || Sync.IsServer)
		{
			Physics.UpdateAccelerations();
		}
	}

	private void UpdateStandup(ref Vector3 gravity, ref Vector3 chUp, ref Vector3 chForward)
	{
		Vector3 vector = -Vector3.Normalize(gravity);
		Vector3 vector2 = vector;
		if (Physics != null)
		{
			Vector3 v = Physics.SupportNormal;
			if (Definition.RotationToSupport == MyEnumCharacterRotationToSupport.OneAxis)
			{
				float num = vector.Dot(ref v);
				if (!MyUtils.IsZero(num - 1f) && !MyUtils.IsZero(num + 1f))
				{
					Vector3 vector3 = vector.Cross(v);
					vector3.Normalize();
					vector2 = Vector3.Lerp(v, vector, Math.Abs(vector3.Dot(WorldMatrix.Forward)));
				}
			}
			else if (Definition.RotationToSupport == MyEnumCharacterRotationToSupport.Full)
			{
				vector2 = ((m_currentCharacterState == HkCharacterStateType.HK_CHARACTER_ON_GROUND) ? v : vector2);
			}
		}
		float num2 = Vector3.Dot(chUp, vector2);
		float num3 = chUp.Length() * vector2.Length();
		float num4 = num2 / num3;
		if (float.IsNaN(num4) || float.IsNegativeInfinity(num4) || float.IsPositiveInfinity(num4))
		{
			num4 = 1f;
		}
		num4 = MathHelper.Clamp(num4, -1f, 1f);
		if (!MyUtils.IsZero(num4 - 1f, 1E-08f))
		{
			float num5 = 0f;
			num5 = ((!MyUtils.IsZero(num4 + 1f, 1E-08f)) ? ((float)Math.Acos(num4)) : 0.1f);
			num5 = Math.Min(Math.Abs(num5), 0.04f) * (float)Math.Sign(num5);
			Vector3 value = Vector3.Cross(chUp, vector2);
			if (value.LengthSquared() > 0f)
			{
				value = Vector3.Normalize(value);
				chUp = Vector3.TransformNormal(chUp, Matrix.CreateFromAxisAngle(value, num5));
				chForward = Vector3.TransformNormal(chForward, Matrix.CreateFromAxisAngle(value, num5));
			}
		}
	}

	private void UpdateShake()
	{
		if (MySession.Static.LocalHumanPlayer == null || this != MySession.Static.LocalHumanPlayer.Identity.Character)
		{
			return;
		}
		if (m_currentMovementState == MyCharacterMovementEnum.Standing || m_currentMovementState == MyCharacterMovementEnum.Crouching || m_currentMovementState == MyCharacterMovementEnum.Flying)
		{
			m_currentHeadAnimationCounter += 1f / 60f;
		}
		else
		{
			m_currentHeadAnimationCounter = 0f;
		}
		if (m_currentLocalHeadAnimation >= 0f)
		{
			m_currentLocalHeadAnimation += 1f / 60f;
			float amount = m_currentLocalHeadAnimation / m_localHeadAnimationLength;
			if (m_currentLocalHeadAnimation > m_localHeadAnimationLength)
			{
				m_currentLocalHeadAnimation = -1f;
				amount = 1f;
			}
			if (m_localHeadAnimationX.HasValue)
			{
				SetHeadLocalXAngle(MathHelper.Lerp(m_localHeadAnimationX.Value.X, m_localHeadAnimationX.Value.Y, amount));
			}
			if (m_localHeadAnimationY.HasValue)
			{
				SetHeadLocalYAngle(MathHelper.Lerp(m_localHeadAnimationY.Value.X, m_localHeadAnimationY.Value.Y, amount));
			}
		}
	}

	public void UpdateZeroMovement()
	{
		if (ControllerInfo.IsLocallyControlled() && !m_moveAndRotateCalled)
		{
			MoveAndRotate(Vector3.Zero, Vector2.Zero, 0f);
		}
	}

	private void UpdateDying()
	{
		if (m_dieAfterSimulation)
		{
			m_bootsState.ValueChanged -= OnBootsStateChanged;
			DieInternal();
			m_dieAfterSimulation = false;
		}
	}

	public void SetHeadLocalXAngle(float angle)
	{
		HeadLocalXAngle = angle;
	}

	internal void SetHeadLocalYAngle(float angle)
	{
		HeadLocalYAngle = angle;
	}

	private bool ShouldUseAnimatedHeadRotation()
	{
		return false;
	}

	private Vector3D GetAimedPointFromHead()
	{
		MatrixD headMatrix = GetHeadMatrix(includeY: true);
		return headMatrix.Translation + headMatrix.Forward * 10.0;
	}

	private Vector3D GetAimedPointFromCamera()
	{
		if (!TargetFromCamera)
		{
			return GetAimedPointFromHead();
		}
		MatrixD matrix = GetViewMatrix();
		MatrixD.Invert(ref matrix, out var result);
		Vector3D forward = result.Forward;
		forward.Normalize();
		Vector3D translation = result.Translation;
		Vector3D translation2 = GetHeadMatrix(includeY: false, includeX: false).Translation;
		translation += forward * (translation2 - translation).Dot(forward);
		Vector3D result2 = ((WeaponPosition != null) ? (WeaponPosition.LogicalPositionWorld + forward * 25000.0) : (translation + forward * 25000.0));
		if (MySession.Static.ControlledEntity == this && CurrentWeapon != null)
		{
			float num = Math.Min(CurrentWeapon.MaximumShotLength, 100f);
			MyPhysics.HitInfo? hitInfo = MyPhysics.CastRay(translation, translation + forward * num, 30);
			if (hitInfo.HasValue)
			{
				result2 = hitInfo.Value.Position;
			}
		}
		return result2;
	}

	private MatrixD GetHeadMatrixInternal(int headBone, bool includeY, bool includeX = true, bool forceHeadAnim = false, bool forceHeadBone = false)
	{
		if (PositionComp == null)
		{
			return MatrixD.Identity;
		}
		MatrixD matrixD = MatrixD.Identity;
		bool flag = (ShouldUseAnimatedHeadRotation() && (!JetpackRunning || IsLocalHeadAnimationInProgress())) | forceHeadAnim;
		if (includeX && !flag)
		{
			matrixD = MatrixD.CreateFromAxisAngle(Vector3D.Right, MathHelper.ToRadians(m_headLocalXAngle));
		}
		if (includeY)
		{
			matrixD *= Matrix.CreateFromAxisAngle(Vector3.Up, MathHelper.ToRadians(m_headLocalYAngle));
		}
		Vector3 translation = Vector3.Zero;
		if (headBone != -1)
		{
			translation = BoneAbsoluteTransforms[headBone].Translation;
			float num = 1f - (float)Math.Cos(MathHelper.ToRadians(m_headLocalXAngle));
			translation.Y += num * AnimationController.InverseKinematics.RootBoneVerticalOffset;
		}
		if (flag && headBone != -1 && BoneAbsoluteTransforms[headBone].Right.LengthSquared() > float.Epsilon && BoneAbsoluteTransforms[headBone].Up.LengthSquared() > float.Epsilon && BoneAbsoluteTransforms[headBone].Forward.LengthSquared() > float.Epsilon)
		{
			Matrix identity = Matrix.Identity;
			identity.Translation = translation;
			m_headMatrix = MatrixD.CreateRotationX(-Math.PI / 2.0) * identity;
		}
		else
		{
			m_headMatrix = MatrixD.CreateTranslation(0.0, translation.Y, translation.Z);
		}
		if (IsInFirstPersonView && !MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_CHARACTER)
		{
			float num2 = Math.Abs(m_headMovementXOffset);
			float num3 = 0.03f;
			if (num2 > 0f && num2 < m_maxHeadMovementOffset / 2f)
			{
				m_headMatrix.Translation += num3 * m_headMatrix.Up * num2 * (Math.Sin(10.0 * MySandboxGame.Static.SimulationTime.Seconds) + 3.0);
			}
			else if (num2 > 0f)
			{
				m_headMatrix.Translation += num3 * m_headMatrix.Up * (m_maxHeadMovementOffset - num2) * (Math.Sin(10.0 * MySandboxGame.Static.SimulationTime.Seconds) + 3.0);
			}
			float num4 = Math.Abs(m_headMovementYOffset);
			if (num4 > 0f && num4 < m_maxHeadMovementOffset / 2f)
			{
				m_headMatrix.Translation += num3 * m_headMatrix.Up * num4 * (Math.Sin(10.0 * MySandboxGame.Static.SimulationTime.Seconds) + 3.0);
			}
			else if (num4 > 0f)
			{
				m_headMatrix.Translation += num3 * m_headMatrix.Up * (m_maxHeadMovementOffset - num4) * (Math.Sin(10.0 * MySandboxGame.Static.SimulationTime.Seconds) + 3.0);
			}
		}
		MatrixD matrixD2 = matrixD * m_headMatrix * WorldMatrix;
		MatrixD matrixD3 = MatrixD.CreateFromDir(WorldMatrix.Forward, WorldMatrix.Up);
		MatrixD result = m_headMatrix * matrixD * matrixD3;
		result.Translation = matrixD2.Translation;
		return result;
	}

	public MatrixD GetHeadMatrix(bool includeY, bool includeX = true, bool forceHeadAnim = false, bool forceHeadBone = false, bool preferLocalOverSync = false)
	{
		int headBone = ((IsInFirstPersonView | forceHeadBone) ? m_headBoneIndex : m_camera3rdBoneIndex);
		return GetHeadMatrixInternal(headBone, includeY, includeX, forceHeadAnim, forceHeadBone);
	}

	public MatrixD Get3rdCameraMatrix(bool includeY, bool includeX = true)
	{
		return Matrix.Invert(Get3rdBoneMatrix(includeY, includeX));
	}

	public MatrixD Get3rdBoneMatrix(bool includeY, bool includeX = true)
	{
		return GetHeadMatrixInternal(m_camera3rdBoneIndex, includeY, includeX);
	}

	public override MatrixD GetViewMatrix()
	{
		if (IsDead && MyPerGameSettings.SwitchToSpectatorCameraAfterDeath)
		{
			m_isInFirstPersonView = false;
			if (m_lastCorrectSpectatorCamera == MatrixD.Zero)
			{
				m_lastCorrectSpectatorCamera = MatrixD.CreateLookAt(WorldMatrix.Translation + 2f * Vector3.Up - 2f * Vector3.Forward, WorldMatrix.Translation, Vector3.Up);
			}
			Vector3D translation = MatrixD.Invert(m_lastCorrectSpectatorCamera).Translation;
			Vector3 vector = WorldMatrix.Translation;
			if (m_headBoneIndex != -1)
			{
				vector = Vector3.Transform(AnimationController.CharacterBones[m_headBoneIndex].AbsoluteTransform.Translation, WorldMatrix);
			}
			MatrixD matrixD = MatrixD.CreateLookAt(translation, vector, Vector3.Up);
			if (!matrixD.IsValid() || !(matrixD != MatrixD.Zero))
			{
				return m_lastCorrectSpectatorCamera;
			}
			return matrixD;
		}
		if (IsDead)
		{
			MySpectator.Static.SetTarget(PositionComp.GetPosition() + WorldMatrix.Up, WorldMatrix.Up);
		}
		if ((!ForceFirstPersonCamera || !IsDead) && !m_isInFirstPersonView)
		{
			_ = ForceFirstPersonCamera;
			bool flag = !MyThirdPersonSpectator.Static.IsCameraForced();
			if (!ForceFirstPersonCamera & flag)
			{
				return MyThirdPersonSpectator.Static.GetViewMatrix();
			}
		}
		MatrixD headMatrix = GetHeadMatrix(includeY: true, includeX: true, forceHeadAnim: false, ForceFirstPersonCamera, preferLocalOverSync: true);
		if (IsDead)
		{
			Vector3D translation2 = headMatrix.Translation;
			Vector3D vector3D = -MyGravityProviderSystem.CalculateTotalGravityInPoint(translation2);
			if (!Vector3D.IsZero(vector3D))
			{
				Vector3 halfExtents = new Vector3(Definition.CharacterHeadSize * 0.5f);
				m_penetrationList.Clear();
				MyPhysics.GetPenetrationsBox(ref halfExtents, ref translation2, ref Quaternion.Identity, m_penetrationList, 0);
				foreach (HkBodyCollision penetration in m_penetrationList)
				{
					VRage.ModAPI.IMyEntity collisionEntity = penetration.GetCollisionEntity();
					if (collisionEntity is MyVoxelBase || collisionEntity is MyCubeGrid)
					{
						vector3D.Normalize();
						headMatrix.Translation += vector3D;
						m_forceFirstPersonCamera = false;
						m_isInFirstPersonView = false;
						m_isInFirstPerson = false;
						break;
					}
				}
			}
		}
		m_lastCorrectSpectatorCamera = MatrixD.Zero;
		if (IsDead && m_lastGetViewWasDead)
		{
			MatrixD getViewAliveWorldMatrix = m_getViewAliveWorldMatrix;
			getViewAliveWorldMatrix.Translation = headMatrix.Translation;
			return MatrixD.Invert(getViewAliveWorldMatrix);
		}
		m_getViewAliveWorldMatrix = headMatrix;
		m_getViewAliveWorldMatrix.Translation = Vector3.Zero;
		m_lastGetViewWasDead = IsDead;
		return MatrixD.Invert(headMatrix);
	}

	public MatrixD GetSpineInvertedWorldMatrix()
	{
		return GetHeadMatrixInternal(m_spineBone, includeY: true);
	}

	public override bool GetIntersectionWithLine(ref LineD line, out MyIntersectionResultLineTriangleEx? tri, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		bool intersectionWithLine = GetIntersectionWithLine(ref line, ref m_hitInfoTmp, flags);
		if (intersectionWithLine)
		{
			tri = m_hitInfoTmp.Triangle;
			return intersectionWithLine;
		}
		tri = null;
		return intersectionWithLine;
	}

	public void DebugCapsuleDraw()
	{
		for (int i = 0; i < m_bodyCapsules.Length; i++)
		{
			CapsuleD capsuleD = m_bodyCapsules[i];
			MyRenderProxy.DebugDrawCapsule(capsuleD.P0, capsuleD.P1, capsuleD.Radius, Definition.WeakPointBoneIndices.Contains(i) ? Color.Yellow : Color.Green, depthRead: false, shaded: true);
		}
	}

	public bool GetIntersectionWithLine(ref LineD line, ref MyCharacterHitInfo info, IntersectionFlags flags = IntersectionFlags.ALL_TRIANGLES)
	{
		if (info == null)
		{
			info = new MyCharacterHitInfo();
		}
		info.Reset();
		if (!UpdateCapsuleBones())
		{
			return false;
		}
		double num = double.MaxValue;
		Vector3D p = Vector3D.Zero;
		Vector3D p2 = Vector3D.Zero;
		Vector3 n = Vector3.Zero;
		Vector3 n2 = Vector3.Zero;
		int num2 = -1;
		for (int i = 0; i < m_bodyCapsules.Length; i++)
		{
			CapsuleD capsuleD = m_bodyCapsules[i];
			if (capsuleD.Intersect(line, ref p, ref p2, ref n, ref n2))
			{
				double num3 = Vector3D.Distance(p, line.From);
				if (!(num3 >= num))
				{
					num = num3;
					num2 = i;
				}
			}
		}
		if (num2 != -1)
		{
			MatrixD worldMatrix = PositionComp.WorldMatrixRef;
			int num4 = FindBestBone(num2, ref p, ref worldMatrix);
			MatrixD matrix = PositionComp.WorldMatrixNormalizedInv;
			Vector3 vector = Vector3D.Transform(line.From, ref matrix);
			Vector3 vector2 = Vector3D.Transform(line.To, ref matrix);
			Line inputLineInObjectSpace = new Line(vector, vector2);
			MyCharacterBone obj = AnimationController.CharacterBones[num4];
			obj.ComputeAbsoluteTransform();
			Matrix absoluteTransform = obj.AbsoluteTransform;
			Matrix m = obj.SkinTransform * absoluteTransform;
			Matrix matrix2 = Matrix.Invert(m);
			vector = Vector3.Transform(vector, ref matrix2);
			vector2 = Vector3.Transform(vector2, ref matrix2);
			LineD line2 = new LineD(Vector3D.Transform(vector, ref worldMatrix), Vector3D.Transform(vector2, ref worldMatrix));
			if (base.GetIntersectionWithLine(ref line2, out var t, flags))
			{
				MyIntersectionResultLineTriangleEx value = t.Value;
				info.CapsuleIndex = num2;
				info.BoneIndex = num4;
				info.Capsule = m_bodyCapsules[info.CapsuleIndex];
				info.HitHead = Definition.WeakPointBoneIndices.Contains(info.CapsuleIndex) && m_bodyCapsules.Length > 1;
				info.HitPositionBindingPose = value.IntersectionPointInObjectSpace;
				info.HitNormalBindingPose = value.NormalInObjectSpace;
				info.BindingTransformation = m;
				MyTriangle_Vertices triangle = new MyTriangle_Vertices
				{
					Vertex0 = Vector3.Transform(value.Triangle.InputTriangle.Vertex0, ref m),
					Vertex1 = Vector3.Transform(value.Triangle.InputTriangle.Vertex1, ref m),
					Vertex2 = Vector3.Transform(value.Triangle.InputTriangle.Vertex2, ref m)
				};
				Vector3 triangleNormal = Vector3.TransformNormal(value.Triangle.InputTriangleNormal, m);
				MyIntersectionResultLineTriangle triangle2 = new MyIntersectionResultLineTriangle(value.Triangle.TriangleIndex, ref triangle, ref value.Triangle.BoneWeights, ref triangleNormal, value.Triangle.Distance);
				Vector3 vector3 = Vector3.Transform(value.IntersectionPointInObjectSpace, ref m);
				Vector3 vector4 = Vector3.TransformNormal(value.NormalInObjectSpace, m);
				value = new MyIntersectionResultLineTriangleEx
				{
					Triangle = triangle2,
					IntersectionPointInObjectSpace = vector3,
					NormalInObjectSpace = vector4,
					IntersectionPointInWorldSpace = Vector3D.Transform(vector3, ref worldMatrix),
					NormalInWorldSpace = Vector3.TransformNormal(vector4, worldMatrix),
					InputLineInObjectSpace = inputLineInObjectSpace,
					Entity = t.Value.Entity
				};
				info.Triangle = value;
				if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && MyDebugDrawSettings.DEBUG_DRAW_CHARACTER_MISC)
				{
					MyRenderProxy.DebugClearPersistentMessages();
					MyRenderProxy.DebugDrawCapsule(info.Capsule.P0, info.Capsule.P1, info.Capsule.Radius, Color.Aqua, depthRead: false, shaded: false, persistent: true);
					Vector3 position = Vector3D.Transform(info.Capsule.P0, ref matrix);
					Vector3 position2 = Vector3D.Transform(info.Capsule.P1, ref matrix);
					Vector3 vector5 = Vector3.Transform(position, ref matrix2);
					Vector3 vector6 = Vector3.Transform(position2, ref matrix2);
					MyRenderProxy.DebugDrawCapsule(Vector3D.Transform(vector5, ref worldMatrix), Vector3D.Transform(vector6, ref worldMatrix), info.Capsule.Radius, Color.Brown, depthRead: false, shaded: false, persistent: true);
					MyRenderProxy.DebugDrawLine3D(line.From, line.To, Color.Blue, Color.Red, depthRead: false, persistent: true);
					MyRenderProxy.DebugDrawLine3D(line2.From, line2.To, Color.Green, Color.Yellow, depthRead: false, persistent: true);
					MyRenderProxy.DebugDrawSphere(value.IntersectionPointInWorldSpace, 0.02f, Color.Red, 1f, depthRead: false, smooth: false, cull: true, persistent: true);
					MyRenderProxy.DebugDrawAxis((MatrixD)m * WorldMatrix, 0.1f, depthRead: false, skipScale: true, persistent: true);
				}
				return true;
			}
		}
		return false;
	}

	private int FindBestBone(int capsuleIndex, ref Vector3D hitPosition, ref MatrixD worldMatrix)
	{
		MyBoneCapsuleInfo myBoneCapsuleInfo = m_bodyCapsuleInfo[capsuleIndex];
		CapsuleD capsuleD = m_bodyCapsules[capsuleIndex];
		MyCharacterBone myCharacterBone = AnimationController.CharacterBones[myBoneCapsuleInfo.AscendantBone];
		MyCharacterBone obj = AnimationController.CharacterBones[myBoneCapsuleInfo.DescendantBone];
		Vector3D vector = Vector3.Normalize(capsuleD.P0 - capsuleD.P1);
		double num = vector.Length();
		double num2 = Vector3D.Dot(hitPosition - capsuleD.P1, vector) / num;
		int index = obj.Index;
		double num3 = 0.0;
		MyCharacterBone parent = obj.Parent;
		while (!(num2 < num3) && index != myCharacterBone.Index)
		{
			num3 = Vector3D.Dot(Vector3D.Transform(parent.AbsoluteTransform.Translation, ref worldMatrix) - capsuleD.P1, vector) / num;
			index = parent.Index;
			parent = parent.Parent;
			if (parent == null)
			{
				break;
			}
		}
		return index;
	}

	public bool CanStartConstruction(MyCubeBlockDefinition blockDefinition)
	{
		if (blockDefinition == null)
		{
			return false;
		}
		MyInventoryBase builderInventory = MyCubeBuilder.BuildComponent.GetBuilderInventory(this);
		if (builderInventory == null)
		{
			return false;
		}
		return builderInventory.GetItemAmount(blockDefinition.Components[0].Definition.Id) >= 1;
	}

	public bool CanStartConstruction(Dictionary<MyDefinitionId, int> constructionCost)
	{
		MyInventoryBase builderInventory = MyCubeBuilder.BuildComponent.GetBuilderInventory(this);
		foreach (KeyValuePair<MyDefinitionId, int> item in constructionCost)
		{
			if (builderInventory.GetItemAmount(item.Key) < item.Value)
			{
				return false;
			}
		}
		return true;
	}

	private void SetPowerInput(float input)
	{
		if (LightEnabled && input >= 2E-06f)
		{
			m_lightPowerFromProducer = 2E-06f;
			input -= 2E-06f;
		}
		else
		{
			m_lightPowerFromProducer = 0f;
		}
	}

	private float ComputeRequiredPower()
	{
		float num = 1E-05f;
		if (OxygenComponent != null && OxygenComponent.NeedsOxygenFromSuit)
		{
			num = 1E-06f;
		}
		if (m_lightEnabled)
		{
			num += 2E-06f;
		}
		float num2 = Math.Abs((GetOutsideTemperature() * 2f - 1f) * (Definition.SuitConsumptionInTemperatureExtreme / 100000f));
		return num + num2;
	}

	internal void RecalculatePowerRequirement(bool chargeImmediatelly = false)
	{
		SinkComp.Update();
		UpdateLightPower(chargeImmediatelly);
	}

	public void EnableLights(bool enable)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.EnableLightsCallback, enable);
		if (!Sync.IsServer)
		{
			EnableLightsCallback(enable);
		}
	}

	[Event(null, 3820)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	private void EnableLightsCallback(bool enable)
	{
		if (m_lightEnabled != enable)
		{
			m_lightEnabled = enable;
			RecalculatePowerRequirement();
			if (Render != null)
			{
				Render.UpdateLightPosition();
			}
		}
	}

	public void EnableBroadcastingPlayerToggle(bool enable)
	{
		if (Sync.IsServer)
		{
			m_enableBroadcastingPlayerToggle.Value = enable;
		}
	}

	public void RequestEnableBroadcasting(bool enable)
	{
		if ((bool)m_enableBroadcastingPlayerToggle)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.EnableBroadcasting, enable);
		}
	}

	[Event(null, 3849)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	public void EnableBroadcasting(bool enable)
	{
		if ((bool)m_enableBroadcastingPlayerToggle || MyEventContext.Current.IsLocallyInvoked)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.EnableBroadcastingCallback, enable);
		}
	}

	[Event(null, 3858)]
	[Reliable]
	[ServerInvoked]
	[Broadcast]
	public void EnableBroadcastingCallback(bool enable)
	{
		EnableBroadcastingInternal(enable);
	}

	private void EnableBroadcastingInternal(bool enable)
	{
		if (RadioBroadcaster != null && RadioBroadcaster.WantsToBeEnabled != enable)
		{
			RadioBroadcaster.WantsToBeEnabled = enable;
			RadioBroadcaster.Enabled = enable;
		}
	}

	public void Sit(bool enableFirstPerson, bool playerIsPilot, bool enableBag, string animation)
	{
		EndShootAll();
		SwitchToWeaponInternal(null, updateSync: false, null, 0L);
		Render.NearFlag = false;
		m_isFalling = false;
		m_currentJumpTime = 0f;
		ResetSupportDistanceAndFriction();
		PlayCharacterAnimation(animation, MyBlendOption.Immediate, MyFrameOption.Loop, 0f);
		StopUpperCharacterAnimation(0f);
		StopFingersAnimation(0f);
		SetHandAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Forward, MathHelper.ToRadians(0f)));
		SetUpperHandAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Forward, MathHelper.ToRadians(0f)));
		if (UseNewAnimationSystem)
		{
			AnimationController.Variables.SetValue(MyAnimationVariableStorageHints.StrIdLean, 0f);
		}
		SetSpineAdditionalRotation(Quaternion.CreateFromAxisAngle(Vector3.Forward, 0f), Quaternion.CreateFromAxisAngle(Vector3.Forward, 0f));
		SetHeadAdditionalRotation(Quaternion.Identity, updateSync: false);
		FlushAnimationQueue();
		SinkComp.Update();
		UpdateLightPower(chargeImmediately: true);
		EnableBag(enableBag);
		if (Sync.IsServer)
		{
			m_bootsState.Value = MyBootsState.Init;
		}
		SetCurrentMovementState(MyCharacterMovementEnum.Sitting);
		if (!Sandbox.Engine.Platform.Game.IsDedicated && UseNewAnimationSystem)
		{
			TriggerCharacterAnimationEvent("sit", sync: false);
			if (!string.IsNullOrEmpty(animation))
			{
				string value = string.Empty;
				if (!Definition.AnimationNameToSubtypeName.TryGetValue(animation, out value))
				{
					value = animation;
				}
				TriggerCharacterAnimationEvent(value, sync: false);
			}
		}
		UpdateAnimation(0f);
	}

	public void EnableBag(bool enabled)
	{
		m_enableBag = enabled;
		if (InScene && Render.RenderObjectIDs[0] != uint.MaxValue)
		{
			MyRenderProxy.UpdateModelProperties(Render.RenderObjectIDs[0], "Backpack", enabled ? RenderFlags.Visible : RenderFlags.SkipInDepth, enabled ? RenderFlags.SkipInDepth : RenderFlags.Visible, null, null);
		}
	}

	public void EnableHead(bool enabled)
	{
		if (InScene && m_headRenderingEnabled != enabled)
		{
			UpdateHeadModelProperties(enabled);
		}
	}

	private void UpdateHeadModelProperties(bool enabled)
	{
		if (m_characterDefinition.MaterialsDisabledIn1st == null)
		{
			return;
		}
		m_headRenderingEnabled = enabled;
		if (Render.RenderObjectIDs[0] != uint.MaxValue)
		{
			string[] materialsDisabledIn1st = m_characterDefinition.MaterialsDisabledIn1st;
			foreach (string materialName in materialsDisabledIn1st)
			{
				MyRenderProxy.UpdateModelProperties(Render.RenderObjectIDs[0], materialName, enabled ? RenderFlags.Visible : ((RenderFlags)0), (!enabled) ? RenderFlags.Visible : ((RenderFlags)0), null, null);
			}
		}
	}

	public void Stand()
	{
		PlayCharacterAnimation("Idle", MyBlendOption.Immediate, MyFrameOption.Loop, 0f);
		Render.NearFlag = false;
		StopUpperCharacterAnimation(0f);
		RecalculatePowerRequirement();
		EnableBag(enabled: true);
		UpdateHeadModelProperties(m_headRenderingEnabled);
		SetCurrentMovementState(MyCharacterMovementEnum.Standing);
		m_wasInFirstPerson = false;
		UsingEntity = null;
		if (Sync.IsServer)
		{
			m_bootsState.Value = MyBootsState.Init;
		}
		if (Physics.CharacterProxy != null)
		{
			Physics.CharacterProxy.Stand();
		}
	}

	public void ForceUpdateBreath()
	{
		if (m_breath != null)
		{
			m_breath.ForceUpdate();
		}
	}

	public long GetPlayerIdentityId()
	{
		return m_idModule.Owner;
	}

	public bool HasPlayerFlag(AdminSettingsEnum flag)
	{
		if (!GetPlayerId(out var playerId) || playerId.SerialId != 0)
		{
			return false;
		}
		if (MySession.Static.RemoteAdminSettings.TryGetValue(playerId.SteamId, out var value))
		{
			return (value & flag) == flag;
		}
		return false;
	}

	private MyPlayer TryGetPlayer()
	{
		return ControllerInfo.Controller?.Player;
	}

	public MyIdentity GetIdentity()
	{
		MyPlayer myPlayer = TryGetPlayer();
		if (myPlayer != null)
		{
			return myPlayer.Identity;
		}
		return MySession.Static.Players.TryGetIdentity(GetPlayerIdentityId());
	}

	public MyPlayer.PlayerId GetClientIdentity()
	{
		MyPlayer myPlayer = TryGetPlayer();
		if (myPlayer != null)
		{
			return myPlayer.Id;
		}
		MySession.Static.Players.TryGetPlayerId(GetPlayerIdentityId(), out var result);
		return result;
	}

	private static bool IsSelfExplosionDamageAllowed(MyStringHash damageType)
	{
		if (damageType == MyDamageType.Explosion)
		{
			return MySession.Static.Settings.EnableFriendlyFire;
		}
		return false;
	}

	public bool DoDamage(float damage, MyStringHash damageType, bool updateSync, long attackerId = 0L, MyStringHash? extraInfo = null)
	{
		int num = (Sync.IsServer ? (ControllerInfo?.Controller?.Player?.Id.SerialId ?? 0) : 0);
		damage = ((!(damageType == MyDamageType.Suicide)) ? (damage * CharacterGeneralDamageModifier) : (StatComp.Health.Value * 2f));
		damage *= ((damageType == MyDamageType.Environment) ? MySession.Static.Settings.EnvironmentDamageMultiplier : 1f);
		if (damage < 0f)
		{
			return false;
		}
		if (damageType != MyDamageType.Suicide && (MySessionComponentSafeZones.AllowedActions & MySafeZoneAction.Damage) == 0)
		{
			return false;
		}
		if (damageType != MyDamageType.Suicide && damageType != MyDamageType.Asphyxia && damageType != MyDamageType.LowPressure && damageType != MyDamageType.Temperature && damageType != MyDamageType.Radioactivity && damageType != MyDamageType.Hunger && damageType != MyDamageType.Weather && !MySessionComponentSafeZones.IsActionAllowed(this, MySafeZoneAction.Damage, 0L, 0uL))
		{
			return false;
		}
		MyPlayer.PlayerId clientIdentity = GetClientIdentity();
		if (clientIdentity.SerialId == 0 && MySession.Static.RemoteAdminSettings.TryGetValue(clientIdentity.SteamId, out var value) && value.HasFlag(AdminSettingsEnum.Invulnerable) && damageType != MyDamageType.Suicide)
		{
			return false;
		}
		if (damageType != MyDamageType.Suicide && ControllerInfo.IsLocallyControlled() && MySession.Static.CameraController == this && MAX_SHAKE_DAMAGE > 0f)
		{
			float shakePower = MySector.MainCamera.CameraShake.MaxShake * MathHelper.Clamp(damage, 0f, MAX_SHAKE_DAMAGE) / MAX_SHAKE_DAMAGE;
			MySector.MainCamera.CameraShake.AddShake(shakePower);
		}
		if (updateSync)
		{
			TriggerCharacterAnimationEvent("hurt", sync: true);
		}
		else
		{
			AnimationController.TriggerAction(MyAnimationVariableStorageHints.StrIdActionHurt);
		}
		if ((!CharacterCanDie && (!(damageType == MyDamageType.Suicide) || !MyPerGameSettings.CharacterSuicideEnabled)) || StatComp == null)
		{
			return false;
		}
		MyPlayer playerFromCharacter = MyPlayer.GetPlayerFromCharacter(this);
		MyPlayer myPlayer = null;
		bool flag = false;
		if (damageType != MyDamageType.Suicide && damageType != MyDamageType.OutOfBounds && MyEntities.TryGetEntityById(attackerId, out var entity))
		{
			if (entity == this)
			{
				if (!IsSelfExplosionDamageAllowed(damageType))
				{
					return false;
				}
			}
			else if (entity is MyCharacter)
			{
				myPlayer = MyPlayer.GetPlayerFromCharacter(entity as MyCharacter);
			}
			else if (entity is IMyGunBaseUser)
			{
				myPlayer = MyPlayer.GetPlayerFromWeapon(entity as IMyGunBaseUser);
			}
			else if (entity is MyHandDrill)
			{
				myPlayer = MyPlayer.GetPlayerFromCharacter((entity as MyHandDrill).Owner);
			}
			else if (entity is MyMissile)
			{
				flag = true;
			}
			if (playerFromCharacter != null && myPlayer != null && MySession.Static.Factions.TryGetPlayerFaction(playerFromCharacter.Identity.IdentityId) is MyFaction { EnableFriendlyFire: false } myFaction && myFaction.IsMember(myPlayer.Identity.IdentityId))
			{
				return false;
			}
			if (damage >= 0f && MySession.Static != null && MyMusicController.Static != null)
			{
				if (this == MySession.Static.LocalCharacter && !(entity is MyVoxelPhysics) && !(entity is MyCubeGrid))
				{
					MyMusicController.Static.Fighting(heavy: false, (int)damage * 3);
				}
				else if (entity == MySession.Static.LocalCharacter)
				{
					MyMusicController.Static.Fighting(heavy: false, (int)damage * 2);
				}
				else if (entity is IMyGunBaseUser && (entity as IMyGunBaseUser).Owner as MyCharacter == MySession.Static.LocalCharacter)
				{
					MyMusicController.Static.Fighting(heavy: false, (int)damage * 2);
				}
				else if (MySession.Static.ControlledEntity == entity)
				{
					MyMusicController.Static.Fighting(heavy: false, (int)damage);
				}
			}
		}
		NeedsUpdate = MyEntityUpdateEnum.EACH_FRAME | MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.SIMULATE;
		MyDamageInformation info = new MyDamageInformation(isDeformation: false, damage, damageType, attackerId, extraInfo);
		if (UseDamageSystem && !m_dieAfterSimulation && !IsDead)
		{
			MyDamageSystem.Static.RaiseBeforeDamageApplied(this, ref info);
			damage = info.Amount;
		}
		if (info.Amount <= 0f)
		{
			return false;
		}
		if (num != 0)
		{
			MyAIComponent.Static?.RaiseBotDamaged(num, this, attackerId);
		}
		StatComp.DoDamage(damage, info);
		if (Sync.IsServer && IsPlayer)
		{
			MyControllerInfo controllerInfo = ControllerInfo;
			if (controllerInfo != null && (controllerInfo.Controller?.Player?.Id).HasValue && (flag || damageType == MyDamageType.Drill || damageType == MyDamageType.Weapon || damageType == MyDamageType.Weld || damageType == MyDamageType.Rocket || damageType == MyDamageType.Grind || damageType == MyDamageType.Bullet || damageType == MyDamageType.Explosion))
			{
				MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.DamageDone, (int)info.Amount, new EndpointId(ControllerInfo.Controller.Player.Id.SteamId));
			}
		}
		bool flag2 = false;
		if (StatComp.Health.Value - StatComp.Health.MinValue < 0.001f)
		{
			MyIdentity myIdentity = null;
			if (playerFromCharacter != null)
			{
				myIdentity = MySession.Static.Players.TryGetPlayerIdentity(playerFromCharacter.Id);
			}
			else
			{
				long playerIdentityId = GetPlayerIdentityId();
				if (playerIdentityId != 0L)
				{
					myIdentity = MySession.Static.Players.TryGetIdentity(playerIdentityId);
				}
			}
			if (myIdentity != null)
			{
				if (myPlayer != null)
				{
					MyIdentity myIdentity2 = MySession.Static.Players.TryGetPlayerIdentity(myPlayer.Id);
					if (myIdentity2 != null)
					{
						if (Sync.IsServer && myIdentity2.IdentityId != myIdentity.IdentityId)
						{
							bool flag3 = GetPlayerId(out var playerId) && playerId.SerialId != 0;
							if (!flag3 || myPlayer.IsRealPlayer)
							{
								MySession.Static.Factions.DamageFactionPlayerReputation(myIdentity2.IdentityId, myIdentity.IdentityId, flag3 ? MyReputationDamageType.KillingNpc : MyReputationDamageType.Killing);
							}
						}
						MySession.Static.Factions.PlayerKilledByPlayer?.Invoke(myIdentity.IdentityId, myIdentity2.IdentityId);
						flag2 = true;
					}
				}
				if (!flag2)
				{
					MySession.Static.Factions.PlayerKilledByUnknown?.Invoke(myIdentity.IdentityId);
				}
			}
		}
		MySpaceAnalytics.Instance.SetLastDamageInformation(info);
		if (UseDamageSystem)
		{
			MyDamageSystem.Static.RaiseAfterDamageApplied(this, info);
		}
		return true;
	}

	void IMyDecalProxy.AddDecals(ref MyHitInfo hitInfo, MyStringHash source, Vector3 forwardDirection, object customdata, IMyDecalHandler decalHandler, MyStringHash physicalMaterial, MyStringHash voxelMaterial, bool isTrail, MyDecalFlags flags, int aliveUntil, List<uint> decals)
	{
		if (!(customdata is MyCharacterHitInfo { BoneIndex: not -1 } myCharacterHitInfo))
		{
			return;
		}
		MyDecalRenderInfo renderInfo = new MyDecalRenderInfo
		{
			Position = myCharacterHitInfo.Triangle.IntersectionPointInObjectSpace,
			Normal = myCharacterHitInfo.Triangle.NormalInObjectSpace,
			RenderObjectIds = Render.RenderObjectIDs,
			Source = source,
			Forward = forwardDirection,
			AliveUntil = aliveUntil,
			Flags = flags,
			IsTrail = isTrail
		};
		if (physicalMaterial.GetHashCode() == 0)
		{
			renderInfo.PhysicalMaterial = MyStringHash.GetOrCompute(m_characterDefinition.PhysicalMaterial);
		}
		else
		{
			renderInfo.PhysicalMaterial = physicalMaterial;
		}
		renderInfo.VoxelMaterial = ((voxelMaterial == MyStringHash.NullOrEmpty) ? physicalMaterial : voxelMaterial);
		VertexBoneIndicesWeights? affectingBoneIndicesWeights = myCharacterHitInfo.Triangle.GetAffectingBoneIndicesWeights(ref m_boneIndexWeightTmp);
		renderInfo.BoneIndices = affectingBoneIndicesWeights.Value.Indices;
		renderInfo.BoneWeights = affectingBoneIndicesWeights.Value.Weights;
		renderInfo.Binding = new MyDecalBindingInfo
		{
			Position = myCharacterHitInfo.HitPositionBindingPose,
			Normal = myCharacterHitInfo.HitNormalBindingPose,
			Transformation = myCharacterHitInfo.BindingTransformation
		};
		m_tmpIds.Clear();
		decalHandler.AddDecal(ref renderInfo, m_tmpIds);
		foreach (uint tmpId in m_tmpIds)
		{
			AddBoneDecal(tmpId, myCharacterHitInfo.BoneIndex);
		}
	}

	void IMyCharacter.Kill(object statChangeData)
	{
		MyDamageInformation damageInfo = default;
		if (statChangeData != null)
		{
			damageInfo = (MyDamageInformation)statChangeData;
		}
		Kill(sync: true, damageInfo);
	}

	void IMyCharacter.TriggerCharacterAnimationEvent(string eventName, bool sync)
	{
		TriggerCharacterAnimationEvent(eventName, sync);
	}

	private Action<MyCharacter> GetDelegate(Action<IMyCharacter> value)
	{
		return (Action<MyCharacter>)Delegate.CreateDelegate(typeof(Action<MyCharacter>), value.Target, value.Method);
	}

	public void Kill(bool sync, MyDamageInformation damageInfo)
	{
		if (m_dieAfterSimulation || IsDead || (MyFakes.DEVELOPMENT_PRESET && damageInfo.Type != MyDamageType.Suicide))
		{
			return;
		}
		Vector3D? vector3D = PositionComp?.GetPosition();
		if (sync)
		{
			KillCharacter(damageInfo);
			return;
		}
		CauseOfDeath = damageInfo.Type;
		MyPlayer myPlayer;
		if ((myPlayer = TryGetPlayer()) != null)
		{
			_ = myPlayer.Id;
			if (!myPlayer.IsWildlifeAgent)
			{
				if (Sync.IsServer && vector3D.HasValue)
				{
					MyLog.Default.WriteLine("Player " + myPlayer.DisplayName + " died by damage type " + CauseOfDeath.String + " at coordinates: " + vector3D.Value);
				}
				if (myPlayer.IsLocalPlayer && myPlayer.Id.SteamId == MySession.Static.LocalHumanPlayer.Id.SteamId)
				{
					MySpaceAnalytics.Instance.ReportDeath(CauseOfDeath.String);
				}
			}
		}
		DeathMessage = null;
		if (damageInfo.ExtraInfo.HasValue && (damageInfo.Type == MyDamageType.Bullet || damageInfo.Type == MyDamageType.Rocket))
		{
			MyAmmoDefinition ammoDefinition = MyDefinitionManager.Static.GetAmmoDefinition(MyDefinitionId.Parse("MyObjectBuilder_AmmoDefinition/" + damageInfo.ExtraInfo.Value));
			if (ammoDefinition != null)
			{
				DeathMessage = ammoDefinition.DeathMessage;
			}
		}
		TimeOfDeath = MySandboxGame.Static.SimulationFrameCounter;
		long playerIdentityId = GetPlayerIdentityId();
		if (Sync.IsServer && Parent != null && Parent is MyCryoChamber myCryoChamber && MySession.Static.Players.TryGetPlayerId(playerIdentityId, out var result) && MySession.Static.Players.GetPlayerById(result) == null && !MySession.Static.PlayersDeadInCryopods.Dictionary.ContainsKey(ControlSteamId))
		{
			MySession.Static.PlayersDeadInCryopods.Dictionary.Add(ControlSteamId, myCryoChamber.EntityId);
		}
		if (UseDamageSystem)
		{
			MyDamageSystem.Static.RaiseDestroyed(this, damageInfo);
		}
		MySpaceAnalytics.Instance.SetLastDamageInformation(damageInfo);
		StatComp.LastDamage = damageInfo;
		m_dieAfterSimulation = true;
	}

	public void Die()
	{
		if ((!CharacterCanDie && !MyPerGameSettings.CharacterSuicideEnabled) || IsDead)
		{
			return;
		}
		MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.YES_NO, messageCaption: MyTexts.Get(MyCommonTexts.MessageBoxCaptionPleaseConfirm), messageText: MyTexts.Get(MyCommonTexts.MessageBoxTextSuicide), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: (MyGuiScreenMessageBox.ResultEnum retval) =>
		{
			if (retval == MyGuiScreenMessageBox.ResultEnum.YES)
			{
				MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSuicideRequest);
			}
		}, timeoutInMiliseconds: 0, focusedResult: MyGuiScreenMessageBox.ResultEnum.NO));
	}

	[Event(null, 4410)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	private void OnSuicideRequest()
	{
		DoDamage(1000f, MyDamageType.Suicide, updateSync: true, EntityId);
	}

	private void ReleaseControlsOnDeath()
	{
		MyPlayerCollection.ReleaseControlsOnDeath(MySession.Static.Players.GetPlayerById(m_controlInfo.Value), setNull: false);
		if (Parent is MyCockpit)
		{
			MyCockpit myCockpit = Parent as MyCockpit;
			if (myCockpit.Pilot == this)
			{
				myCockpit.RemovePilot();
			}
		}
		if (ControllerInfo != null && ControllerInfo.IsLocallyHumanControlled())
		{
			if (MyGuiScreenTerminal.IsOpen)
			{
				MyGuiScreenTerminal.Hide();
			}
			if (MyGuiScreenGamePlay.ActiveGameplayScreen != null)
			{
				MyGuiScreenGamePlay.ActiveGameplayScreen.CloseScreen();
				MyGuiScreenGamePlay.ActiveGameplayScreen = null;
			}
			if (MyGuiScreenGamePlay.TmpGameplayScreenHolder != null)
			{
				MyGuiScreenGamePlay.TmpGameplayScreenHolder.CloseScreen();
				MyGuiScreenGamePlay.TmpGameplayScreenHolder = null;
			}
			if (ControllerInfo.Controller != null)
			{
				ControllerInfo.Controller.SaveCamera();
			}
		}
	}

	private void DieInternal()
	{
		if (!CharacterCanDie && !MyPerGameSettings.CharacterSuicideEnabled)
		{
			return;
		}
		MyPlayer myPlayer = TryGetPlayer();
		if (myPlayer != null && myPlayer.IsImmortal)
		{
			return;
		}
		bool flag = MySession.Static.LocalCharacter == this;
		SoundComp.PlayDeathSound((StatComp != null) ? StatComp.LastDamage.Type : MyStringHash.NullOrEmpty);
		if (UseNewAnimationSystem)
		{
			AnimationController.Variables.SetValue(MyAnimationVariableStorageHints.StrIdDead, 1f);
		}
		if (m_InventoryScreen != null)
		{
			m_InventoryScreen.CloseScreen();
		}
		if (StatComp != null && StatComp.Health != null)
		{
			StatComp.Health.OnStatChanged -= StatComp.OnHealthChanged;
		}
		if (m_breath != null)
		{
			m_breath.CurrentState = MyCharacterBreath.State.NoBreath;
		}
		if (IsOnLadder)
		{
			GetOffLadder();
		}
		ReleaseControlsOnDeath();
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			StartRespawn(0.1f, myPlayer);
			return;
		}
		ulong endpointId = 0uL;
		if (ControllerInfo.Controller != null && ControllerInfo.Controller.Player != null)
		{
			endpointId = ControllerInfo.Controller.Player.Id.SteamId;
			if (!MySession.Static.Cameras.TryGetCameraSettings(ControllerInfo.Controller.Player.Id, EntityId, ControllerInfo.Controller.ControlledEntity is MyCharacter && MySession.Static.LocalCharacter == ControllerInfo.Controller.ControlledEntity, out m_cameraSettingsWhenAlive) && ControllerInfo.IsLocallyHumanControlled())
			{
				m_cameraSettingsWhenAlive = new MyEntityCameraSettings
				{
					Distance = MyThirdPersonSpectator.Static.GetViewerDistance(),
					IsFirstPerson = IsInFirstPersonView,
					HeadAngle = new Vector2(HeadLocalXAngle, HeadLocalYAngle)
				};
			}
			if (ControllerInfo.Controller.Player.IsWildlifeAgent && Sync.IsServer)
			{
				long identityId = ControllerInfo.Controller.Player.Identity.IdentityId;
				MySession.Static.Factions.GetPlayerFaction(identityId)?.KickMember(identityId);
			}
		}
		MySandboxGame.Log.WriteLine("Player character died. Id : " + EndpointId.Format(endpointId));
		m_deadPlayerIdentityId = GetPlayerIdentityId();
		UsingEntity = null;
		Save = false;
		m_isFalling = false;
		SetCurrentMovementState(MyCharacterMovementEnum.Died);
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.UnequipWeapon);
		}
		StopUpperAnimation(0.5f);
		m_animationCommandsEnabled = true;
		if (m_isInFirstPerson)
		{
			PlayCharacterAnimation("DiedFps", MyBlendOption.Immediate, MyFrameOption.PlayOnce, 0.5f);
		}
		else
		{
			PlayCharacterAnimation("Died", MyBlendOption.Immediate, MyFrameOption.PlayOnce, 0.5f);
		}
		InitDeadBodyPhysics();
		StartRespawn(5f, myPlayer);
		m_currentLootingCounter = m_characterDefinition.LootingTime;
		if (flag)
		{
			EnableLights(enable: false);
		}
		if (CharacterDied != null)
		{
			CharacterDied(this);
		}
		foreach (MyComponentBase component in Components)
		{
			if (component is IMyCharacterComponent myCharacterComponent)
			{
				myCharacterComponent.OnCharacterDead();
			}
		}
		if (GetInventoryBase() is MyInventory myInventory && Definition.SpawnInventoryOnBodyRemoval)
		{
			myInventory.Clear();
		}
		JetpackComp = null;
		if (!Components.Has<MyCharacterRagdollComponent>())
		{
			SyncFlag = true;
		}
		OnCharacterDied?.Invoke(this);
		AimAssistComponent?.CloseAimAssistPhysics();
	}

	private void StartRespawn(float respawnTime, MyPlayer player)
	{
		if (player != null)
		{
			if (MyVisualScriptLogicProvider.PlayerDied != null && !IsBot)
			{
				MyVisualScriptLogicProvider.PlayerDied(player.Identity.IdentityId);
			}
			if (MyVisualScriptLogicProvider.NPCDied != null && IsBot)
			{
				MyVisualScriptLogicProvider.NPCDied(DefinitionId.HasValue ? DefinitionId.Value.SubtypeName : "");
			}
		}
		if (m_currentRespawnCounter != -1f)
		{
			if (MySession.Static != null && this == MySession.Static.ControlledEntity)
			{
				MyGuiScreenTerminal.Hide();
				m_respawnNotification = new MyHudNotification(MyCommonTexts.NotificationRespawn, 5000, "Blue", MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, 5);
				m_respawnNotification.Level = MyNotificationLevel.Important;
				m_respawnNotification.SetTextFormatArguments((int)m_currentRespawnCounter);
				MyHud.Notifications.Add(m_respawnNotification);
			}
			m_currentRespawnCounter = respawnTime;
			NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME;
		}
	}

	internal void DeactivateRespawn()
	{
		m_currentRespawnCounter = -1f;
	}

	private void InitDeadBodyPhysics()
	{
		Vector3 linearVelocity = Vector3.Zero;
		EnableBag(enabled: false);
		RadioBroadcaster.BroadcastRadius = 5f;
		if (Physics != null)
		{
			linearVelocity = Physics.LinearVelocity;
			Physics.Enabled = false;
			Physics.Close();
			Physics = null;
		}
		if (m_deathLinearVelocityFromSever.HasValue)
		{
			linearVelocity = m_deathLinearVelocityFromSever.Value;
		}
		HkMassProperties hkMassProperties = new HkMassProperties
		{
			Mass = 500f
		};
		MyPlayer myPlayer;
		int num;
		if ((myPlayer = TryGetPlayer()) != null)
		{
			_ = myPlayer.Id;
			num = (myPlayer.IsWildlifeAgent ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag = (byte)num != 0;
		int collisionFilter = ((flag || !Sync.IsDedicated || !MyFakes.ENABLE_RAGDOLL || MyFakes.ENABLE_RAGDOLL_CLIENT_SYNC) ? 23 : 19);
		HkShape shape;
		if (Definition.DeadBodyShape != null)
		{
			HkBoxShape hkBoxShape = new HkBoxShape(PositionComp.LocalAABB.HalfExtents * Definition.DeadBodyShape.BoxShapeScale);
			hkMassProperties = HkInertiaTensorComputer.ComputeBoxVolumeMassProperties(hkBoxShape.HalfExtents, hkMassProperties.Mass);
			hkMassProperties.CenterOfMass = hkBoxShape.HalfExtents * Definition.DeadBodyShape.RelativeCenterOfMass;
			shape = hkBoxShape;
			Physics = new MyPhysicsBody(this, RigidBodyFlag.RBF_DEFAULT);
			Vector3D vector3D = PositionComp.LocalAABB.HalfExtents * Definition.DeadBodyShape.RelativeShapeTranslation;
			Vector3D center = Vector3D.Transform(PositionComp.LocalVolume.Center + vector3D, PositionComp.WorldMatrixRef);
			Quaternion orientation = Quaternion.CreateFromRotationMatrix(PositionComp.GetOrientation());
			MyOrientedBoundingBoxD myOrientedBoundingBoxD = new MyOrientedBoundingBoxD(center, PositionComp.LocalAABB.HalfExtents * Definition.DeadBodyShape.BoxShapeScale, orientation);
			BoundingSphereD sphere = BoundingSphereD.CreateFromBoundingBox(myOrientedBoundingBoxD.GetAABB());
			MyVoxelBase overlappingWithSphere = MySession.Static.VoxelMaps.GetOverlappingWithSphere(ref sphere);
			if (overlappingWithSphere != null)
			{
				bool flag2 = true;
				Vector3D[] array = new Vector3D[8];
				float num2 = 0.1f;
				while (flag2)
				{
					myOrientedBoundingBoxD.GetCorners(array, 0);
					flag2 = overlappingWithSphere.IsAnyOfPointInside(array);
					if (flag2)
					{
						center = Vector3D.Transform(PositionComp.LocalVolume.Center + vector3D + new Vector3(0f, num2, 0f), PositionComp.WorldMatrixRef);
						myOrientedBoundingBoxD = new MyOrientedBoundingBoxD(center, PositionComp.LocalAABB.HalfExtents * Definition.DeadBodyShape.BoxShapeScale, orientation);
					}
					else
					{
						Vector3D pos = Vector3D.Transform(new Vector3(0f, num2, 0f), PositionComp.WorldMatrixRef);
						PositionComp.SetPosition(pos);
					}
					num2 += 0.1f;
				}
			}
			Physics.CreateFromCollisionObject(shape, PositionComp.LocalVolume.Center + vector3D, MatrixD.CreateTranslation(vector3D), hkMassProperties, collisionFilter);
			Physics.Friction = Definition.DeadBodyShape.Friction;
			Physics.RigidBody.MaxAngularVelocity = 1.570796f;
			Physics.LinearVelocity = linearVelocity;
		}
		else
		{
			Vector3 halfExtents = PositionComp.LocalAABB.HalfExtents;
			halfExtents.X *= 0.7f;
			halfExtents.Z *= 0.7f;
			HkBoxShape hkBoxShape2 = new HkBoxShape(halfExtents);
			hkMassProperties = HkInertiaTensorComputer.ComputeBoxVolumeMassProperties(hkBoxShape2.HalfExtents, hkMassProperties.Mass);
			hkMassProperties.CenterOfMass = new Vector3(halfExtents.X, 0f, 0f);
			shape = hkBoxShape2;
			Physics = new MyPhysicsBody(this, RigidBodyFlag.RBF_DEFAULT);
			Physics.CreateFromCollisionObject(shape, PositionComp.LocalAABB.Center, MatrixD.Identity, hkMassProperties, collisionFilter);
			Physics.Friction = 0.5f;
			Physics.RigidBody.MaxAngularVelocity = 1.570796f;
			Physics.LinearVelocity = linearVelocity;
		}
		if (flag)
		{
			Physics.RigidBody.Quality = HkCollidableQualityType.Critical;
			Physics.RigidBody.SetProperty(255, 0f);
		}
		shape.RemoveReference();
		Physics.Enabled = true;
		HkMassChangerUtil.Create(Physics.RigidBody, 65536, 1f, 0f);
		NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
	}

	public override void UpdateOnceBeforeFrame()
	{
		RecalculatePowerRequirement(chargeImmediatelly: true);
		MyEntityStat myEntityStat = ((StatComp != null) ? StatComp.Health : null);
		if (myEntityStat != null)
		{
			if (m_savedHealth.HasValue)
			{
				myEntityStat.Value = m_savedHealth.Value;
			}
			myEntityStat.OnStatChanged += StatComp.OnHealthChanged;
		}
		if (m_breath != null)
		{
			m_breath.ForceUpdate();
		}
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			Physics.ForceActivate();
		}
		base.UpdateOnceBeforeFrame();
		if (m_currentWeapon != null)
		{
			MyEntities.Remove((MyEntity)m_currentWeapon);
			EquipWeapon(m_currentWeapon);
		}
		if (ControllerInfo.Controller == null && GetPlayerId(out var playerId) && Sync.IsServer)
		{
			m_controlInfo.Value = playerId;
		}
		if (m_relativeDampeningEntityInit != 0L)
		{
			RelativeDampeningEntity = MyEntities.GetEntityByIdOrDefault(m_relativeDampeningEntityInit);
		}
		UpdateAssetModifiers();
		AimAssistComponent?.SetPhysicsEnabled(Physics.Enabled);
	}

	private void UpdateAssetModifiers()
	{
		if (m_assetModifiersLoaded || Sandbox.Engine.Platform.Game.IsDedicated || MySession.Static.LocalHumanPlayer == null)
		{
			return;
		}
		long identityId = MySession.Static.LocalHumanPlayer.Identity.IdentityId;
		long playerIdentityId = GetPlayerIdentityId();
		if (playerIdentityId == identityId)
		{
			if (!IsDead && !IsBot)
			{
				MyLocalCache.LoadInventoryConfig(this, setModel: false);
				m_assetModifiersLoaded = true;
			}
		}
		else if (playerIdentityId != -1)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.RefreshAssetModifiers);
			if (!Sync.IsServer)
			{
				m_assetModifiersLoaded = true;
			}
		}
	}

	[Event(null, 4802)]
	[Reliable]
	[Server]
	[BroadcastExcept]
	public void RefreshAssetModifiers()
	{
		if (MySession.Static.LocalCharacter != this || MyGameService.InventoryItems == null)
		{
			return;
		}
		List<MyGameInventoryItem> list = new List<MyGameInventoryItem>();
		foreach (MyGameInventoryItem inventoryItem in MyGameService.InventoryItems)
		{
			if (inventoryItem.UsingCharacters.Contains(EntityId))
			{
				list.Add(inventoryItem);
			}
		}
		MyGameService.GetItemsCheckData(list, (byte[] checkDataResult) =>
		{
			if (checkDataResult != null)
			{
				MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.SendSkinData, checkDataResult);
			}
		});
	}

	[Event(null, 4831)]
	[Reliable]
	[Server]
	[BroadcastExcept]
	public void SendSkinData(byte[] checkDataResult)
	{
		if (MySession.Static.LocalCharacter != this)
		{
			if (Components.TryGet<MyAssetModifierComponent>(out var _))
			{
				MyAssetModifierComponent.ApplyAssetModifierInternal(EntityId, checkDataResult, addToList: true);
			}
			if (CurrentWeapon is MyEntity myEntity && CurrentWeapon != null && CurrentWeapon.IsSkinnable)
			{
				MyAssetModifierComponent.ApplyAssetModifierInternal(myEntity.EntityId, checkDataResult, addToList: true);
			}
			m_assetModifiersLoaded = true;
		}
	}

	public void SetLocalHeadAnimation(float? targetX, float? targetY, float length)
	{
		if (length > 0f)
		{
			if (m_headLocalYAngle < 0f)
			{
				m_headLocalYAngle = 0f - m_headLocalYAngle;
				m_headLocalYAngle = (m_headLocalYAngle + 180f) % 360f - 180f;
				m_headLocalYAngle = 0f - m_headLocalYAngle;
			}
			else
			{
				m_headLocalYAngle = (m_headLocalYAngle + 180f) % 360f - 180f;
			}
		}
		m_currentLocalHeadAnimation = 0f;
		m_localHeadAnimationLength = length;
		if (targetX.HasValue)
		{
			m_localHeadAnimationX = new Vector2(m_headLocalXAngle, targetX.Value);
		}
		else
		{
			m_localHeadAnimationX = null;
		}
		if (targetY.HasValue)
		{
			m_localHeadAnimationY = new Vector2(m_headLocalYAngle, targetY.Value);
		}
		else
		{
			m_localHeadAnimationY = null;
		}
	}

	public bool IsLocalHeadAnimationInProgress()
	{
		return m_currentLocalHeadAnimation >= 0f;
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		AimAssistComponent?.SetPhysicsEnabled(Physics.Enabled);
		if (UsingEntity is MyCockpit)
		{
			_ = !(UsingEntity as MyCockpit).BlockDefinition.EnableFirstPerson;
		}
		else
			_ = 0;
		if (m_currentMovementState == MyCharacterMovementEnum.Sitting)
		{
			EnableBag(m_enableBag);
		}
		if (m_currentWeapon != null)
		{
			MyEntities.Remove((MyEntity)m_currentWeapon);
			MyEntities.Add((MyEntity)m_currentWeapon);
		}
		UpdateShadowIgnoredObjects();
		if (Render != null)
		{
			Render.UpdateLight(m_currentLightPower, updateRenderObject: true, LIGHT_PARAMETERS_CHANGED);
		}
		if (!IsBot)
		{
			OriginalSpawnPoint = PositionComp.GetPosition();
		}
		MyPlayerCollection.UpdateControl(this);
	}

	public static MyCharacter CreateCharacter(MatrixD worldMatrix, Vector3 velocity, string characterName, string model, Vector3? colorMask, MyBotDefinition botDefinition, bool findNearPos = true, bool AIMode = false, MyCockpit cockpit = null, bool useInventory = true, long identityId = 0L, bool addDefaultItems = true)
	{
		Vector3D? vector3D = null;
		if (findNearPos)
		{
			vector3D = MyEntities.FindFreePlace(worldMatrix.Translation, 2f, 200, 5, 0.5f);
			if (!vector3D.HasValue)
			{
				vector3D = MyEntities.FindFreePlace(worldMatrix.Translation, 2f, 200, 5, 5f);
			}
		}
		if (vector3D.HasValue)
		{
			worldMatrix.Translation = vector3D.Value;
		}
		return CreateCharacterBase(worldMatrix, ref velocity, characterName, model, colorMask, AIMode, useInventory, botDefinition, identityId, addDefaultItems, cockpit != null);
	}

	private static MyCharacter CreateCharacterBase(MatrixD worldMatrix, ref Vector3 velocity, string characterName, string model, Vector3? colorMask, bool AIMode, bool useInventory = true, MyBotDefinition botDefinition = null, long identityId = 0L, bool addDefaultItems = true, bool spawningInCockpit = false)
	{
		MyCharacter myCharacter = new MyCharacter();
		myCharacter.SpawnedInCockpit = spawningInCockpit;
		MyObjectBuilder_Character myObjectBuilder_Character = Random();
		myObjectBuilder_Character.CharacterModel = model ?? myObjectBuilder_Character.CharacterModel;
		if (colorMask.HasValue)
		{
			myObjectBuilder_Character.ColorMaskHSV = colorMask.Value;
		}
		myObjectBuilder_Character.JetpackEnabled = MySession.Static.CreativeMode;
		myObjectBuilder_Character.AIMode = AIMode;
		myObjectBuilder_Character.DisplayName = characterName;
		myObjectBuilder_Character.LinearVelocity = velocity;
		myObjectBuilder_Character.PositionAndOrientation = new MyPositionAndOrientation(worldMatrix);
		myObjectBuilder_Character.CharacterGeneralDamageModifier = 1f;
		myObjectBuilder_Character.OwningPlayerIdentityId = identityId;
		myCharacter.Init(myObjectBuilder_Character);
		MyEntities.RaiseEntityCreated(myCharacter);
		MyEntities.Add(myCharacter);
		MyInventory inventory = myCharacter.GetInventory();
		if (useInventory)
		{
			if ((inventory != null) & addDefaultItems)
			{
				MyWorldGenerator.InitInventoryWithDefaults(inventory);
			}
		}
		else
		{
			botDefinition?.AddItems(myCharacter);
		}
		if (velocity.Length() > 0f)
		{
			myCharacter.JetpackComp?.EnableDampeners(enable: false);
		}
		return myCharacter;
	}

	public override string ToString()
	{
		return m_characterModel;
	}

	public void ShowOutOfAmmoNotification()
	{
		if (OutOfAmmoNotification == null)
		{
			OutOfAmmoNotification = new MyHudNotification(MyCommonTexts.OutOfAmmo, 2000, "Red");
		}
		MyHud.Notifications.Add(OutOfAmmoNotification);
	}

	public void UpdateCharacterPhysics()
	{
		UpdateCharacterPhysics(forceUpdate: false);
	}

	public void UpdateCharacterPhysics(bool forceUpdate)
	{
		if (Physics != null && !Physics.Enabled)
		{
			return;
		}
		float num = 2f * MyPerGameSettings.PhysicsConvexRadius + 0.03f;
		float maxSpeedRelativeToShip = Math.Max(Definition.MaxSprintSpeed, Math.Max(Definition.MaxRunSpeed, Definition.MaxBackrunSpeed));
		if (Sync.IsServer || (IsClientPredicted && !ForceDisablePrediction))
		{
			if ((Physics == null || Physics.IsStatic) | forceUpdate)
			{
				Vector3 linearVelocity = Vector3.Zero;
				if (Physics != null)
				{
					linearVelocity = Physics.LinearVelocityLocal;
					Physics.Close();
				}
				MyPhysicsHelper.InitCharacterPhysics(center: new Vector3(0f, Definition.CharacterCollisionHeight / 2f, 0f), entity: this, materialType: MyMaterialType.CHARACTER, characterWidth: Definition.CharacterCollisionWidth * Definition.CharacterCollisionScale, characterHeight: Definition.CharacterCollisionHeight - Definition.CharacterCollisionWidth * Definition.CharacterCollisionScale - num, crouchHeight: Definition.CharacterCollisionCrouchHeight - Definition.CharacterCollisionWidth, ladderHeight: Definition.CharacterCollisionWidth - num, headSize: Definition.CharacterHeadSize * Definition.CharacterCollisionScale, headHeight: Definition.CharacterHeadHeight, linearDamping: 0.7f, angularDamping: 0.7f, collisionLayer: 18, rbFlag: RigidBodyFlag.RBF_DEFAULT, mass: Definition.Mass, isOnlyVertical: Definition.VerticalPositionFlyingOnly, maxSlope: Definition.MaxSlope, maxImpulse: Definition.ImpulseLimit, maxSpeedRelativeToShip: maxSpeedRelativeToShip, networkProxy: false, maxForce: Definition.MaxForce);
				if (Physics.CharacterProxy != null)
				{
					Physics.CharacterProxy.ContactPointCallback -= RigidBody_ContactPointCallback;
					Physics.CharacterProxy.ContactPointCallbackEnabled = true;
					Physics.CharacterProxy.ContactPointCallback += RigidBody_ContactPointCallback;
				}
				Physics.Enabled = true;
				Physics.LinearVelocity = linearVelocity;
				UpdateCrouchState();
			}
		}
		else if ((Physics == null || !Physics.IsStatic) | forceUpdate)
		{
			if (Physics != null)
			{
				Physics.Close();
			}
			float num2 = 1f;
			int num3 = 22;
			MyPhysicsHelper.InitCharacterPhysics(center: new Vector3(0f, Definition.CharacterCollisionHeight / 2f, 0f), entity: this, materialType: MyMaterialType.CHARACTER, characterWidth: Definition.CharacterCollisionWidth * Definition.CharacterCollisionScale * num2, characterHeight: Definition.CharacterCollisionHeight - Definition.CharacterCollisionWidth * Definition.CharacterCollisionScale * num2 - num, crouchHeight: Definition.CharacterCollisionCrouchHeight - Definition.CharacterCollisionWidth, ladderHeight: Definition.CharacterCollisionWidth - num, headSize: Definition.CharacterHeadSize * Definition.CharacterCollisionScale * num2, headHeight: Definition.CharacterHeadHeight, linearDamping: 0.7f, angularDamping: 0.7f, collisionLayer: (ushort)num3, rbFlag: RigidBodyFlag.RBF_STATIC, mass: 0f, isOnlyVertical: Definition.VerticalPositionFlyingOnly, maxSlope: Definition.MaxSlope, maxImpulse: Definition.ImpulseLimit, maxSpeedRelativeToShip: maxSpeedRelativeToShip, networkProxy: true, maxForce: Definition.MaxForce);
			Physics.Enabled = true;
		}
		Physics?.CharacterProxy?.GetHitRigidBody()?.SetProperty(253, 0f);
	}

	private void UpdateLeftHandItemPosition()
	{
		MatrixD worldMatrix = AnimationController.CharacterBones[m_leftHandItemBone].AbsoluteTransform * WorldMatrix;
		Vector3D up = worldMatrix.Up;
		worldMatrix.Up = worldMatrix.Forward;
		worldMatrix.Forward = up;
		worldMatrix.Right = Vector3D.Cross(worldMatrix.Forward, worldMatrix.Up);
		m_leftHandItem.WorldMatrix = worldMatrix;
	}

	internal void SetCurrentJumpTime(float value)
	{
		m_currentJumpTime = value;
	}

	public void ChangeModelAndColor(string model, Vector3 colorMaskHSV, bool resetToDefault = false)
	{
		if (ResponsibleForUpdate(Sync.Clients.LocalClient))
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ChangeModel_Implementation, model, colorMaskHSV, resetToDefault);
		}
	}

	[Event(null, 5149)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	private void ChangeModel_Implementation(string model, Vector3 colorMaskHSV, bool resetToDefault)
	{
		if (!colorMaskHSV.IsValid())
		{
			return;
		}
		bool flag = m_characterModel != model;
		ChangeModelAndColorInternal(model, colorMaskHSV);
		if (!ResponsibleForUpdate(Sync.Clients.LocalClient))
		{
			return;
		}
		MyGuiScreenLoadInventory.ResetOnFinish(model, resetToDefault);
		if (!flag || m_characterDefinition == null || !(m_characterDefinition.Skeleton == "Humanoid"))
		{
			return;
		}
		MyLocalCache.LoadInventoryConfig(this, setModel: false, setColor: false);
		if (CurrentWeapon is MyEntity myEntity)
		{
			MyAssetModifierComponent myAssetModifierComponent = myEntity.Components.Get<MyAssetModifierComponent>();
			if (myAssetModifierComponent != null)
			{
				MyLocalCache.LoadInventoryConfig(this, myEntity, myAssetModifierComponent);
			}
		}
	}

	public void UpdateStoredGas(MyDefinitionId gasId, float fillLevel)
	{
		MyMultiplayer.RaiseEvent(this, (Func<MyCharacter, Action<SerializableDefinitionId, float>>)((MyCharacter x) => x.UpdateStoredGas_Implementation), (SerializableDefinitionId)gasId, fillLevel, default(EndpointId));
	}

	[Event(null, 5182)]
	[Reliable]
	[Broadcast]
	private void UpdateStoredGas_Implementation(SerializableDefinitionId gasId, float fillLevel)
	{
		if (OxygenComponent != null)
		{
			MyDefinitionId gasId2 = gasId;
			OxygenComponent.UpdateStoredGasLevel(ref gasId2, fillLevel);
		}
	}

	public void UpdateOxygen(float oxygenAmount)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnUpdateOxygen, oxygenAmount);
	}

	[Event(null, 5197)]
	[Reliable]
	[Broadcast]
	private void OnUpdateOxygen(float oxygenAmount)
	{
		if (OxygenComponent != null)
		{
			OxygenComponent.SuitOxygenAmount = oxygenAmount;
		}
	}

	public void SendRefillFromBottle(MyDefinitionId gasId)
	{
		MyMultiplayer.RaiseEvent(this, (Func<MyCharacter, Action<SerializableDefinitionId>>)((MyCharacter x) => x.OnRefillFromBottle), (SerializableDefinitionId)gasId, default(EndpointId));
	}

	[Event(null, 5211)]
	[Reliable]
	[Broadcast]
	private void OnRefillFromBottle(SerializableDefinitionId gasId)
	{
		if (this == MySession.Static.LocalCharacter)
		{
			_ = OxygenComponent;
		}
	}

	public void PlaySecondarySound(MyCueId soundId)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSecondarySoundPlay, soundId);
	}

	[Event(null, 5225)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	private void OnSecondarySoundPlay(MyCueId soundId)
	{
		if (!Sandbox.Engine.Platform.Game.IsDedicated)
		{
			SoundComp.StartSecondarySound(soundId);
		}
	}

	internal void ChangeModelAndColorInternal(string model, Vector3 colorMaskHSV)
	{
		if (Closed)
		{
			return;
		}
		if (model != m_characterModel && MyDefinitionManager.Static.Characters.TryGetValue(model, out var result) && !string.IsNullOrEmpty(result.Model))
		{
			MyObjectBuilder_Character myObjectBuilder_Character = (MyObjectBuilder_Character)GetObjectBuilder();
			Components.Remove<MyInventoryBase>();
			Components.Remove<MyCharacterJetpackComponent>();
			Components.Remove<MyCharacterRagdollComponent>();
			AnimationController.Clear();
			MyModel modelOnlyData = MyModels.GetModelOnlyData(result.Model);
			if (modelOnlyData == null)
			{
				return;
			}
			if (MySandboxGame.Static.UpdateThread == Thread.CurrentThread)
			{
				Render.CleanLights();
			}
			CloseInternal();
			if (!MyEntities.Remove(this))
			{
				MyEntities.UnregisterForUpdate(this);
				Render.RemoveRenderObjects();
			}
			if (Physics != null)
			{
				Physics.Close();
				Physics = null;
			}
			m_characterModel = model;
			Render.ModelStorage = modelOnlyData;
			myObjectBuilder_Character.CharacterModel = model;
			myObjectBuilder_Character.EntityId = 0L;
			if (myObjectBuilder_Character.HandWeapon != null)
			{
				myObjectBuilder_Character.HandWeapon.EntityId = 0L;
			}
			if (m_breath != null)
			{
				m_breath.Close();
				m_breath = null;
			}
			Dictionary<MyStringHash, float> dictionary = new Dictionary<MyStringHash, float>();
			if (StatComp != null)
			{
				foreach (MyEntityStat stat in StatComp.Stats)
				{
					dictionary[stat.StatId] = stat.CurrentRatio;
				}
			}
			float headLocalXAngle = m_headLocalXAngle;
			float headLocalYAngle = m_headLocalYAngle;
			MatrixD worldMatrix = PositionComp.WorldMatrixRef;
			myObjectBuilder_Character.PositionAndOrientation = null;
			for (int num = myObjectBuilder_Character.ComponentContainer.Components.Count - 1; num >= 0; num--)
			{
				if (myObjectBuilder_Character.ComponentContainer.Components[num].Component is MyObjectBuilder_CharacterStatComponent)
				{
					myObjectBuilder_Character.ComponentContainer.Components.RemoveAt(num);
				}
			}
			Init(myObjectBuilder_Character);
			PositionComp.SetWorldMatrix(ref worldMatrix);
			this.GetInventory().ResetVolume();
			InitInventory(myObjectBuilder_Character);
			m_headLocalXAngle = headLocalXAngle;
			m_headLocalYAngle = headLocalYAngle;
			if (StatComp != null)
			{
				foreach (MyEntityStat stat2 in StatComp.Stats)
				{
					if (dictionary.TryGetValue(stat2.StatId, out var value))
					{
						stat2.Value = stat2.MaxValue * value;
					}
					else
					{
						stat2.Value = stat2.DefaultValue;
					}
				}
			}
			SwitchAnimation(myObjectBuilder_Character.MovementState, checkState: false);
			if (m_currentWeapon != null)
			{
				m_currentWeapon.OnControlAcquired(this);
			}
			if (Parent == null)
			{
				MyEntities.Add(this);
			}
			else if (!InScene)
			{
				OnAddedToScene(this);
			}
			MyPlayer myPlayer = TryGetPlayer();
			if (myPlayer != null && myPlayer.Identity != null)
			{
				myPlayer.Identity.ChangeCharacter(this);
			}
			SuitRechargeDistributor.UpdateBeforeSimulation();
		}
		Render.ColorMaskHsv = colorMaskHSV;
		if (MySession.Static.LocalHumanPlayer != null)
		{
			MySession.Static.LocalHumanPlayer.Identity.SetColorMask(colorMaskHSV);
		}
	}

	public void SetPhysicsEnabled(bool enabled)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.EnablePhysics, enabled);
	}

	[Event(null, 5378)]
	[Reliable]
	[Broadcast]
	private void EnablePhysics(bool enabled)
	{
		Physics.Enabled = enabled;
	}

	public MyRelationsBetweenPlayerAndBlock GetRelationTo(long playerId)
	{
		return MyPlayer.GetRelationBetweenPlayers(GetPlayerIdentityId(), playerId);
	}

	void IMyUseObject.SetRenderID(uint id)
	{
	}

	void IMyUseObject.SetInstanceID(int id)
	{
	}

	void IMyUseObject.Use(UseActionEnum actionEnum, VRage.ModAPI.IMyEntity entity)
	{
		MyCharacter myCharacter = entity as MyCharacter;
		if (MyPerGameSettings.TerminalEnabled)
		{
			MyGuiScreenTerminal.Show(MyTerminalPageEnum.Inventory, myCharacter, this);
		}
		if (MyPerGameSettings.GUI.InventoryScreen != null && IsDead)
		{
			MyInventoryAggregate myInventoryAggregate = Components.Get<MyInventoryAggregate>();
			if (myInventoryAggregate != null)
			{
				myCharacter.ShowAggregateInventoryScreen(myInventoryAggregate);
			}
		}
	}

	MyActionDescription IMyUseObject.GetActionInfo(UseActionEnum actionEnum)
	{
		MyStringId context = MySession.Static.ControlledEntity?.ControlContext ?? MySpaceBindingCreator.CX_BASE;
		return new MyActionDescription
		{
			Text = MySpaceTexts.NotificationHintPressToOpenInventory,
			FormatParams = new object[2]
			{
				string.Concat("[", MyInput.Static.GetGameControl(MyControlsSpace.INVENTORY), "]"),
				DisplayName
			},
			IsTextControlHint = true,
			JoystickText = MyCommonTexts.NotificationHintJoystickPressToOpenInventory,
			JoystickFormatParams = new object[2]
			{
				MyControllerHelper.GetCodeForControl(context, MyControlsSpace.INVENTORY),
				DisplayName
			},
			ShowForGamepad = true
		};
	}

	void IMyUseObject.OnSelectionLost()
	{
	}

	public void SwitchLandingGears()
	{
	}

	public void SwitchHandbrake()
	{
	}

	public void OnInventoryBreak()
	{
	}

	public void OnDestroy()
	{
		Die();
	}

	MatrixD VRage.Game.ModAPI.Interfaces.IMyControllableEntity.GetHeadMatrix(bool includeY, bool includeX, bool forceHeadAnim, bool forceHeadBone)
	{
		return GetHeadMatrix(includeY, includeX, forceHeadAnim);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.MoveAndRotate(Vector3 moveIndicator, Vector2 rotationIndicator, float rollIndicator)
	{
		MoveAndRotate(moveIndicator, rotationIndicator, rollIndicator);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.MoveAndRotateStopped()
	{
		MoveAndRotateStopped();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Use()
	{
		Use();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.UseContinues()
	{
		UseContinues();
	}

	void IMyControllableEntity.UseFinished()
	{
		UseFinished();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.PickUp()
	{
		PickUp();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.PickUpContinues()
	{
		PickUpContinues();
	}

	void IMyControllableEntity.PickUpFinished()
	{
		PickUpFinished();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Jump(Vector3 moveIndicator)
	{
		Jump(moveIndicator);
		if (!Sync.IsServer)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.Jump, moveIndicator);
		}
	}

	void IMyControllableEntity.Sprint(bool enabled)
	{
		Sprint(enabled);
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Up()
	{
		Up();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Crouch()
	{
		Crouch();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Down()
	{
		Down();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ShowInventory()
	{
		ShowInventory();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.ShowTerminal()
	{
		ShowTerminal();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchThrusts()
	{
		MyCharacterJetpackComponent jetpackComp = JetpackComp;
		if (jetpackComp != null && HasEnoughSpaceToStandUp())
		{
			jetpackComp.SwitchThrusts();
		}
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchDamping()
	{
		MyCharacterJetpackComponent jetpackComp = JetpackComp;
		if (jetpackComp != null)
		{
			jetpackComp.SwitchDamping();
			if (!jetpackComp.DampenersEnabled)
			{
				RelativeDampeningEntity = null;
			}
		}
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchLights()
	{
		SwitchLights();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchLandingGears()
	{
		SwitchLandingGears();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchHandbrake()
	{
		SwitchHandbrake();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchReactors()
	{
		SwitchReactors();
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.SwitchHelmet()
	{
		if (Sync.IsServer || MySession.Static.LocalCharacter == this)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSwitchHelmet);
		}
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.Die()
	{
		Die();
	}

	void IMyDestroyableObject.OnDestroy()
	{
		OnDestroy();
	}

	bool IMyDestroyableObject.DoDamage(float damage, MyStringHash damageType, bool sync, MyHitInfo? hitInfo, long attackerId, long realHitEntityId, bool shouldDetonateAmmo, MyStringHash? extraInfo)
	{
		return DoDamage(damage, damageType, sync, attackerId, extraInfo);
	}

	public static void Preload(WorkPriority priority)
	{
		ListReader<MyAnimationDefinition> animationDefinitions = MyDefinitionManager.Static.GetAnimationDefinitions();
		WorkOptions value = Parallel.DefaultOptions.WithDebugInfo(MyProfiler.TaskType.Loading, "CharacterLoadAnimations");
		value.MaximumThreads = int.MaxValue;
		Parallel.ForEach(animationDefinitions, (MyAnimationDefinition animation) =>
		{
			string animationModel = animation.AnimationModel;
			if (!string.IsNullOrEmpty(animationModel))
			{
				MyModels.GetModelOnlyAnimationData(animationModel);
			}
		}, priority, value);
		if (!MyModelImporter.LINEAR_KEYFRAME_REDUCTION_STATS)
		{
			return;
		}
		Dictionary<string, List<MyModelImporter.ReductionInfo>> reductionStats = MyModelImporter.ReductionStats;
		List<float> list = new List<float>();
		foreach (KeyValuePair<string, List<MyModelImporter.ReductionInfo>> item in reductionStats)
		{
			foreach (MyModelImporter.ReductionInfo item2 in item.Value)
			{
				list.Add((float)item2.OptimizedKeys / (float)item2.OriginalKeys);
			}
		}
		list.Average();
	}

	bool IMyUseObject.HandleInput()
	{
		MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
		if (detectorComponent != null && detectorComponent.UseObject != null)
		{
			return detectorComponent.UseObject.HandleInput();
		}
		return false;
	}

	public MyEntityCameraSettings GetCameraEntitySettings()
	{
		return m_cameraSettingsWhenAlive;
	}

	private void ResetMovement()
	{
		MoveIndicator = Vector3.Zero;
		RotationIndicator = Vector2.Zero;
		RollIndicator = 0f;
	}

	public float GetSuitGasFillLevel(MyDefinitionId gasDefinitionId)
	{
		return OxygenComponent.GetGasFillLevel(gasDefinitionId);
	}

	private void KillCharacter(MyDamageInformation damageInfo)
	{
		Kill(sync: false, damageInfo);
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnKillCharacter, damageInfo, Physics.LinearVelocity);
	}

	[Event(null, 5980)]
	[Reliable]
	[Broadcast]
	private void OnKillCharacter(MyDamageInformation damageInfo, Vector3 lastLinearVelocity)
	{
		m_deathLinearVelocityFromSever = lastLinearVelocity;
		Kill(sync: false, damageInfo);
	}

	[Event(null, 5987)]
	[Reliable]
	[Broadcast]
	public void SpawnCharacterRelative(long RelatedEntity, Vector3 DeltaPosition)
	{
		if (RelatedEntity != 0L && MyEntities.TryGetEntityById(RelatedEntity, out var entity))
		{
			Physics.LinearVelocity = entity.Physics.LinearVelocity;
			Physics.AngularVelocity = entity.Physics.AngularVelocity;
			MatrixD matrixD = Matrix.CreateTranslation(DeltaPosition) * entity.WorldMatrix;
			PositionComp.SetPosition(matrixD.Translation);
		}
	}

	public void SetPlayer(MyPlayer player, bool update = true)
	{
		if (Sync.IsServer)
		{
			m_controlInfo.Value = player.Id;
			if (update)
			{
				MyPlayerCollection.ChangePlayerCharacter(player, this, this);
			}
		}
	}

	private void ControlChanged()
	{
		if (Sync.IsServer || IsDead)
		{
			return;
		}
		if (m_controlInfo.Value.SteamId != 0L && (ControllerInfo.Controller == null || ControllerInfo.Controller.Player.Id != m_controlInfo.Value))
		{
			MyPlayer playerById = Sync.Players.GetPlayerById(m_controlInfo.Value);
			if (playerById != null)
			{
				MyPlayerCollection.ChangePlayerCharacter(playerById, this, this);
				if (playerById.Controller != null && playerById.Controller.ControlledEntity != null)
				{
					UsingEntity = playerById.Controller.ControlledEntity as MyEntity;
				}
				if (m_usingEntity is MyEntity entity && playerById != null && Sync.Players.GetControllingPlayer(entity) != playerById)
				{
					Sync.Players.SetControlledEntityLocally(playerById.Id, entity);
				}
			}
		}
		if (!IsDead && this == MySession.Static.LocalCharacter)
		{
			MySpectatorCameraController.Static.Position = PositionComp.GetPosition();
		}
	}

	public bool ResponsibleForUpdate(MyNetworkClient player)
	{
		if (Sync.Players == null)
		{
			return false;
		}
		MyPlayer controllingPlayer = Sync.Players.GetControllingPlayer(this);
		if (controllingPlayer == null && CurrentRemoteControl != null)
		{
			controllingPlayer = Sync.Players.GetControllingPlayer(CurrentRemoteControl as MyEntity);
		}
		if (controllingPlayer == null)
		{
			return player.IsGameServer();
		}
		return controllingPlayer.Client == player;
	}

	private MyGunStatusEnum StartShooting(Vector3 direction, MyShootActionEnum action, bool doubleClick, bool relayedByServer = false)
	{
		ShootDirection = direction;
		m_shootDoubleClick = doubleClick;
		return TryBeginShoot(action, relayedByServer);
	}

	public void BeginShootSync(Vector3 direction, MyShootActionEnum action = MyShootActionEnum.PrimaryAction, bool doubleClick = false)
	{
		MyGunStatusEnum myGunStatusEnum = StartShooting(direction, action, doubleClick);
		if (!Sync.IsServer || myGunStatusEnum != MyGunStatusEnum.Reloading)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ShootBeginCallback, direction, action, doubleClick);
		}
		if (MyFakes.SIMULATE_QUICK_TRIGGER)
		{
			EndShootInternal(action);
		}
	}

	[Event(null, 6085)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	private void ShootBeginCallback(Vector3 direction, MyShootActionEnum action, bool doubleClick)
	{
		if (!Sync.IsServer || !MyEventContext.Current.IsLocallyInvoked)
		{
			MyGunStatusEnum myGunStatusEnum = StartShooting(direction, action, doubleClick, !Sync.IsServer);
			if (Sync.IsServer && myGunStatusEnum == MyGunStatusEnum.Reloading)
			{
				MyEventContext.ValidationFailed();
			}
		}
	}

	private void StopShooting(MyShootActionEnum action)
	{
		m_isShooting[(uint)action] = false;
		OnEndShoot(action);
	}

	private void GunDoubleClicked(MyShootActionEnum action)
	{
		OnGunDoubleClicked(action);
	}

	public void EndShootSync(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		if (!MyFakes.SIMULATE_QUICK_TRIGGER)
		{
			EndShootInternal(action);
		}
	}

	public void GunDoubleClickedSync(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		GunDoubleClickedInternal(action);
	}

	private void EndShootInternal(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ShootEndCallback, action);
		StopShooting(action);
	}

	private void GunDoubleClickedInternal(MyShootActionEnum action = MyShootActionEnum.PrimaryAction)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.GunDoubleClickedCallback, action);
		GunDoubleClicked(action);
	}

	[Event(null, 6134)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	private void ShootEndCallback(MyShootActionEnum action)
	{
		if (!Sync.IsServer || !MyEventContext.Current.IsLocallyInvoked)
		{
			StopShooting(action);
		}
	}

	[Event(null, 6144)]
	[Reliable]
	[Server]
	[BroadcastExcept]
	private void GunDoubleClickedCallback(MyShootActionEnum action)
	{
		if (!Sync.IsServer || !MyEventContext.Current.IsLocallyInvoked)
		{
			GunDoubleClicked(action);
		}
	}

	public void UpdateShootDirection(bool forceUpdate, bool shootStraight = false)
	{
		int shootDirectionUpdateTime = m_currentWeapon.ShootDirectionUpdateTime;
		if (shootDirectionUpdateTime == 0)
		{
			return;
		}
		int totalGamePlayTimeInMilliseconds = MySandboxGame.TotalGamePlayTimeInMilliseconds;
		if (!forceUpdate && (totalGamePlayTimeInMilliseconds - m_lastShootDirectionUpdate <= shootDirectionUpdateTime || (!m_currentWeapon.IsShooting && !m_currentWeapon.NeedsShootDirectionWhileAiming)))
		{
			return;
		}
		m_aimedPoint = GetAimedPointFromCamera();
		Vector3 vector = m_currentWeapon.DirectionToTarget(m_aimedPoint);
		MatrixD headMatrix = GetHeadMatrix(includeY: false, !JetpackRunning);
		if (shootStraight)
		{
			if (!Sync.IsServer && IsBotControlled())
			{
				return;
			}
			vector = headMatrix.Forward;
			if (BotLogic is MyAgentBot { Navigation: var navigation })
			{
				vector = navigation.GetShotDirection(vector, WorldMatrix.Up);
			}
		}
		if (ControllerInfo != null && ControllerInfo.IsLocallyControlled())
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ShootDirectionChangeCallback, vector);
		}
		ShootDirection = vector;
		m_lastShootDirectionUpdate = totalGamePlayTimeInMilliseconds;
	}

	[Event(null, 6195)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	private void ShootDirectionChangeCallback(Vector3 direction)
	{
		if (ControllerInfo == null || !ControllerInfo.IsLocallyControlled())
		{
			ShootDirection = direction;
		}
	}

	[Event(null, 6204)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	private void OnSwitchAmmoMagazineRequest()
	{
		if (((IMyControllableEntity)this).CanSwitchAmmoMagazine())
		{
			SwitchAmmoMagazineSuccess();
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSwitchAmmoMagazineSuccess);
		}
	}

	[Event(null, 6216)]
	[Reliable]
	[Broadcast]
	private void OnSwitchAmmoMagazineSuccess()
	{
		SwitchAmmoMagazineSuccess();
	}

	private void RequestSwitchToWeapon(MyDefinitionId? weapon, uint? inventoryItemId)
	{
		SerializableDefinitionId? arg = weapon;
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.SwitchToWeaponMessage, arg, inventoryItemId);
	}

	[Event(null, 6228)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	private void SwitchToWeaponMessage(SerializableDefinitionId? weapon, uint? inventoryItemId)
	{
		if (!CanSwitchToWeapon(weapon))
		{
			return;
		}
		if ((bool)IsReloading)
		{
			m_isReloadingPrevious = false;
			m_shouldPositionHandPrevious = false;
			m_reloadHandSimulationState = true;
			ShouldPositionMagazine = false;
			if (Sync.IsServer)
			{
				IsReloading.Value = false;
			}
		}
		if (inventoryItemId.HasValue)
		{
			MyInventory inventory = this.GetInventory();
			if (inventory == null)
			{
				return;
			}
			MyPhysicalInventoryItem? itemByID = inventory.GetItemByID(inventoryItemId.Value);
			if (!itemByID.HasValue)
			{
				return;
			}
			MyDefinitionId? myDefinitionId = MyDefinitionManager.Static.ItemIdFromWeaponId(weapon.Value);
			if (myDefinitionId.HasValue && itemByID.Value.Content.GetObjectId() == myDefinitionId.Value)
			{
				long num = MyEntityIdentifier.AllocateId();
				SwitchToWeaponSuccess(weapon, inventoryItemId, num);
				MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSwitchToWeaponSuccess, weapon, inventoryItemId, num);
			}
		}
		else if (weapon.HasValue)
		{
			long num2 = MyEntityIdentifier.AllocateId();
			SwitchToWeaponSuccess(weapon, inventoryItemId, num2);
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSwitchToWeaponSuccess, weapon, inventoryItemId, num2);
		}
		else
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.UnequipWeapon);
		}
	}

	[Event(null, 6277)]
	[Reliable]
	[Broadcast]
	private void OnSwitchToWeaponSuccess(SerializableDefinitionId? weapon, uint? inventoryItemId, long weaponEntityId)
	{
		SwitchToWeaponSuccess(weapon, inventoryItemId, weaponEntityId);
	}

	public void SendAnimationCommand(ref MyAnimationCommand command)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnAnimationCommand, command);
	}

	[Event(null, 6288)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	private void OnAnimationCommand(MyAnimationCommand command)
	{
		AddCommand(command);
	}

	public void SendAnimationEvent(string eventName, string[] layers = null)
	{
		MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnAnimationEvent, eventName, layers);
	}

	[Event(null, 6299)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	private void OnAnimationEvent(string eventName, [VRage.Serialization.Nullable] string[] layers)
	{
		if (UseNewAnimationSystem)
		{
			if (this == MySession.Static.LocalCharacter)
			{
				CountEmoteAsPlayedOnce(eventName);
			}
			AnimationController.TriggerAction(MyStringId.GetOrCompute(eventName), layers);
		}
	}

	private void CountEmoteAsPlayedOnce(string emoteName)
	{
		MyPlayer myPlayer;
		if (IsPlayer && (myPlayer = TryGetPlayer()) != null && MySession.Static.LocalHumanPlayer.Id.SteamId == myPlayer.Id.SteamId)
		{
			if (!myPlayer.EmotesPlayed.ContainsKey(emoteName))
			{
				myPlayer.EmotesPlayed.Add(emoteName, 1);
			}
			else
			{
				myPlayer.EmotesPlayed[emoteName]++;
			}
		}
	}

	public void SendRagdollTransforms(Matrix world, Matrix[] localBodiesTransforms)
	{
		if (ResponsibleForUpdate(Sync.Clients.LocalClient))
		{
			Vector3 translation = world.Translation;
			int num = localBodiesTransforms.Length;
			Quaternion arg = Quaternion.CreateFromRotationMatrix(world.GetOrientation());
			Vector3[] array = new Vector3[num];
			Quaternion[] array2 = new Quaternion[num];
			for (int i = 0; i < localBodiesTransforms.Length; i++)
			{
				array[i] = localBodiesTransforms[i].Translation;
				array2[i] = Quaternion.CreateFromRotationMatrix(localBodiesTransforms[i].GetOrientation());
			}
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnRagdollTransformsUpdate, num, array, array2, arg, translation);
		}
	}

	[Event(null, 6340)]
	[Reliable]
	[Broadcast]
	private void OnRagdollTransformsUpdate(int transformsCount, Vector3[] transformsPositions, Quaternion[] transformsOrientations, Quaternion worldOrientation, Vector3 worldPosition)
	{
		MyCharacterRagdollComponent myCharacterRagdollComponent = Components.Get<MyCharacterRagdollComponent>();
		if (myCharacterRagdollComponent != null && Physics != null && Physics.Ragdoll != null && myCharacterRagdollComponent.RagdollMapper != null && Physics.Ragdoll.InWorld && myCharacterRagdollComponent.RagdollMapper.IsActive && transformsOrientations != null && transformsPositions != null)
		{
			Matrix worldMatrix = Matrix.CreateFromQuaternion(worldOrientation);
			worldMatrix.Translation = worldPosition;
			Matrix[] array = new Matrix[transformsCount];
			for (int i = 0; i < transformsCount; i++)
			{
				array[i] = Matrix.CreateFromQuaternion(transformsOrientations[i]);
				array[i].Translation = transformsPositions[i];
			}
			myCharacterRagdollComponent.RagdollMapper.UpdateRigidBodiesTransformsSynced(transformsCount, worldMatrix, array);
		}
	}

	[Event(null, 6375)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	private void OnSwitchHelmet()
	{
		if (OxygenComponent != null)
		{
			OxygenComponent.SwitchHelmet();
			if (m_currentWeapon != null)
			{
				m_currentWeapon.UpdateSoundEmitter();
			}
		}
	}

	public Vector3 GetLocalWeaponPosition()
	{
		return WeaponPosition.LogicalPositionLocalSpace;
	}

	public void SyncHeadToolTransform(ref MatrixD headMatrix)
	{
		if (ControllerInfo.IsLocallyControlled())
		{
			MyTransform myTransform = new MyTransform(headMatrix * PositionComp.WorldMatrixInvScaled);
			myTransform.Rotation = Quaternion.Normalize(myTransform.Rotation);
		}
	}

	[Event(null, 6403)]
	[Reliable]
	[Client]
	public void SwitchJetpack()
	{
		if (JetpackComp != null)
		{
			JetpackComp.SwitchThrusts();
		}
	}

	[Event(null, 6412)]
	[Reliable]
	[Client]
	public void DamageDone(int damageDone)
	{
		MyPlayer playerById;
		if (IsPlayer && GetPlayerId(out var playerId) && (playerById = MySession.Static.Players.GetPlayerById(playerId)) != null)
		{
			playerById.TotalDamageTaken += damageDone;
		}
	}

	public Quaternion GetRotation()
	{
		if (JetpackRunning)
		{
			MatrixD matrix = WorldMatrix;
			Quaternion.CreateFromRotationMatrix(ref matrix, out var result);
			return result;
		}
		if (Physics?.CharacterProxy != null)
		{
			return Quaternion.CreateFromForwardUp(Physics.CharacterProxy.Forward, Physics.CharacterProxy.Up);
		}
		return Quaternion.CreateFromForwardUp(WorldMatrix.Forward, WorldMatrix.Up);
	}

	public void ApplyRotation(Quaternion rot)
	{
		if (!IsOnLadder)
		{
			MatrixD other = MatrixD.CreateFromQuaternion(rot);
			if (JetpackRunning && Physics.CharacterProxy != null)
			{
				float y = ModelCollision.BoundingBoxSizeHalf.Y;
				Vector3D vector3D = Physics.GetWorldMatrix().Translation + WorldMatrix.Up * y;
				other.Translation = vector3D - other.Up * y;
				IsRotating = !WorldMatrix.EqualsFast(ref other);
				WorldMatrix = other;
				ClearShapeContactPoints();
			}
			else if (Physics.CharacterProxy != null)
			{
				Physics.CharacterProxy.SetForwardAndUp(other.Forward, other.Up);
			}
		}
	}

	public override void SerializeControls(BitStream stream)
	{
		if (!IsDead)
		{
			stream.WriteBool(value: true);
			GetNetState(out var state);
			state.Serialize(stream);
			if (MyCompilationSymbols.EnableNetworkPositionTracking)
			{
				MoveIndicator.Equals(Vector3.Zero, 0.001f);
			}
		}
		else
		{
			stream.WriteBool(value: false);
		}
	}

	public override void DeserializeControls(BitStream stream, bool outOfOrder)
	{
		if (stream.ReadBool())
		{
			MyCharacterClientState lastClientState = new MyCharacterClientState(stream);
			if (!outOfOrder)
			{
				m_lastClientState = lastClientState;
				SetNetState(ref m_lastClientState);
			}
		}
		else
		{
			m_lastClientState.Valid = false;
		}
	}

	public override void ResetControls()
	{
		ResetMovement();
		m_lastClientState.Valid = false;
	}

	public override void ApplyLastControls()
	{
		if (m_lastClientState.Valid && (Sync.IsServer || !ControllerInfo.IsLocallyControlled()))
		{
			CacheMove(ref m_lastClientState.MoveIndicator, ref m_lastClientState.Rotation);
		}
	}

	public void CleanControls()
	{
	}

	private void relativeDampeningEntityClosed(MyEntity entity)
	{
		m_relativeDampeningEntity = null;
	}

	internal void SetRelativeDampening(MyEntity entity)
	{
		RelativeDampeningEntity = entity;
		JetpackComp.EnableDampeners(enable: true);
		JetpackComp.TurnOnJetpack(newState: true);
		if (Sync.IsServer)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner s) => MyPlayerCollection.SetDampeningEntityClient, EntityId, RelativeDampeningEntity.EntityId);
		}
	}

	private void UpdateOutsideTemperature()
	{
		if (Parent is MyCockpit myCockpit && myCockpit.BlockDefinition.IsPressurized && myCockpit.IsWorking)
		{
			m_outsideTemperature = 0.5f;
			return;
		}
		float temperatureInPoint = MySectorWeatherComponent.GetTemperatureInPoint(PositionComp.GetPosition());
		float outsideTemperature = temperatureInPoint;
		if ((long)OxygenSourceGridEntityId != 0L)
		{
			outsideTemperature = MathHelper.Lerp(temperatureInPoint, 0.5f, OxygenLevelAtCharacterLocation);
		}
		float outsideTemperature2 = m_outsideTemperature;
		m_outsideTemperature = outsideTemperature;
		if (MySectorWeatherComponent.TemperatureToLevel(m_outsideTemperature) != MySectorWeatherComponent.TemperatureToLevel(outsideTemperature2))
		{
			RecalculatePowerRequirement();
		}
	}

	public float GetOutsideTemperature()
	{
		return m_outsideTemperature;
	}

	public override void OnReplicationStarted()
	{
		base.OnReplicationStarted();
		MySession.Static.GetComponent<MyPhysics>()?.InformReplicationStarted(this);
	}

	public override void OnReplicationEnded()
	{
		base.OnReplicationEnded();
		MySession.Static.GetComponent<MyPhysics>()?.InformReplicationEnded(this);
	}

	void IMyTrackTrails.AddTrails(MyTrailProperties properties)
	{
		((IMyTrackTrails)this).AddTrails(properties.Position, properties.Normal, properties.ForwardDirection, properties.EntityId, properties.PhysicalMaterial, properties.VoxelMaterial);
	}

	void IMyTrackTrails.AddTrails(Vector3D position, Vector3D normal, Vector3D forwardDirection, long m_entity, MyStringHash physicalMaterial, MyStringHash voxelMaterial)
	{
		float movementMultiplierForMovementState = GetMovementMultiplierForMovementState(m_currentMovementState);
		float num = 5.6f * (IsCrouching ? 0.2f : 1f) * movementMultiplierForMovementState;
		if (LastTrail == null)
		{
			LastTrail = new MyTrailProperties();
		}
		else if ((LastTrail.Position - position).LengthSquared() < (double)num)
		{
			return;
		}
		LastTrail.Position = position;
		LastTrail.Normal = normal;
		LastTrail.ForwardDirection = forwardDirection;
		LastTrail.EntityId = m_entity;
		LastTrail.PhysicalMaterial = physicalMaterial;
		LastTrail.VoxelMaterial = voxelMaterial;
		Vector3D vector3D = Vector3D.Cross(normal, forwardDirection) * (m_stepLeft ? (-0.1f) : 0.1f);
		Vector3D position2 = position + vector3D;
		MyHitInfo hitInfo = new MyHitInfo
		{
			Position = position2,
			Normal = normal
		};
		MyStringHash source;
		if (!m_stepLeft)
		{
			_ = Definition.FootprintMirroredDecal;
			source = Definition.FootprintMirroredDecal;
		}
		else
		{
			source = Definition.FootprintDecal;
		}
		m_stepLeft = !m_stepLeft;
		MyDecals.HandleAddDecal(MyEntities.GetEntityById(m_entity), hitInfo, forwardDirection, physicalMaterial, source, null, 30f, voxelMaterial, isTrail: true);
	}

	public bool GetPlayerId(out MyPlayer.PlayerId playerId)
	{
		return Sync.Players.TryGetPlayerId(GetPlayerIdentityId(), out playerId);
	}

	public bool IsConnected(out bool isRealPlayer)
	{
		isRealPlayer = true;
		MyFaction playerFaction = MySession.Static.Factions.GetPlayerFaction(GetPlayerIdentityId());
		if ((playerFaction != null && !playerFaction.AcceptHumans) || IsDead)
		{
			isRealPlayer = false;
			return false;
		}
		if (GetPlayerId(out var playerId))
		{
			isRealPlayer = playerId.SerialId == 0;
			if (MySession.Static.Players.TryGetPlayerById(playerId, out var _))
			{
				return true;
			}
		}
		return false;
	}

	[Event(null, 6680)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[Broadcast]
	public void IsDrillingAnObjectSync(bool isDrilling)
	{
		if (EquippedTool is MyHandDrill myHandDrill)
		{
			myHandDrill.IsDrillingAnObject = isDrilling;
		}
	}

	public void NotifyCharacterAboutDrilling()
	{
		if (LastFrameWhenDrilling != MySession.Static.GameplayFrameCounter && GetPlayerId(out var playerId) && MySession.Static.Players.TryGetPlayerById(playerId, out var player))
		{
			LastFrameWhenDrilling = MySession.Static.GameplayFrameCounter;
			player.TimeSpendMining += 0.016f;
		}
	}

	public bool TryGetBotMemory<T>(MyStringId key, out T result) where T : MyBBMemoryValue
	{
		if (BotLogic?.BotMemory?.CurrentTreeBotMemory == null)
		{
			result = null;
			return false;
		}
		if (BotLogic.BotMemory.CurrentTreeBotMemory.TryGetFromBlackboard<T>(key, out result))
		{
			return true;
		}
		result = null;
		return false;
	}

	public void RegisterRecoilDataChange(Action<SyncBase> callback)
	{
		m_recoilData.ValueChanged -= callback;
		m_recoilData.ValueChanged += callback;
	}

	public void UnregisterRecoilDataChange(Action<SyncBase> callback)
	{
		m_recoilData.ValueChanged -= callback;
	}

	public void GetRecoilData(out float verticalValue, out float horizontalValue)
	{
		verticalValue = m_recoilData.Value.VerticalValue;
		horizontalValue = m_recoilData.Value.HorizontalValue;
	}

	public void SetRecoilData(float verticalValue, float horizontalValue)
	{
		if (Sync.IsServer)
		{
			MyRecoilDataCollection value = m_recoilData.Value;
			MyRecoilDataCollection value2 = new MyRecoilDataCollection
			{
				Id = value.Id + 1,
				VerticalValue = verticalValue,
				HorizontalValue = horizontalValue
			};
			m_recoilData.Value = value2;
		}
	}

	public void BeginShoot(MyShootActionEnum action)
	{
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			return;
		}
		if (m_currentWeapon == null)
		{
			if (action == MyShootActionEnum.SecondaryAction)
			{
				if (!MyControllerHelper.IsControl(ControlContext, MyControlsSpace.BUILD_PLANNER, MyControlStateType.PRESSED))
				{
					UseTerminal();
				}
				return;
			}
			Use();
			m_usingByPrimary = true;
			if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
			{
				PerFrameData data = new PerFrameData
				{
					UseData = new UseData
					{
						Use = true
					}
				};
				MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data);
			}
			return;
		}
		MyShootActionEnum? shootingAction = GetShootingAction();
		if (shootingAction.HasValue && action != shootingAction.Value && (shootingAction != MyShootActionEnum.PrimaryAction || action != MyShootActionEnum.SecondaryAction) && (action != MyShootActionEnum.PrimaryAction || shootingAction != MyShootActionEnum.SecondaryAction))
		{
			EndShoot(shootingAction.Value);
		}
		if (!m_currentWeapon.EnabledInWorldRules)
		{
			MyHud.Notifications.Add(MyNotificationSingletons.WeaponDisabledInWorldSettings);
			return;
		}
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
		{
			PerFrameData data2 = new PerFrameData
			{
				ShootData = new ShootData
				{
					Begin = true,
					ShootAction = (byte)action
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data2);
		}
		UpdateShootDirection(forceUpdate: true, m_currentWeapon is MyUserControllableGun || m_currentWeapon is MyAutomaticRifleGun);
		BeginShootSync(ShootDirection, action, MyGuiScreenGamePlay.DoubleClickDetected != null && MyGuiScreenGamePlay.DoubleClickDetected[(uint)action]);
	}

	public void OnBeginShoot(MyShootActionEnum action)
	{
		TryBeginShoot(action, relayedByServer: false);
	}

	private MyGunStatusEnum TryBeginShoot(MyShootActionEnum action, bool relayedByServer)
	{
		if (ControllerInfo == null)
		{
			return MyGunStatusEnum.OK;
		}
		if (m_currentWeapon == null)
		{
			return MyGunStatusEnum.OK;
		}
		if (m_isShooting[(uint)action])
		{
			return MyGunStatusEnum.OK;
		}
		MyGunStatusEnum status = MyGunStatusEnum.OK;
		m_currentWeapon.CanShoot(action, ControllerInfo.ControllingIdentityId, out status);
		if (m_shootDoubleClick && status == MyGunStatusEnum.Cooldown)
		{
			status = MyGunStatusEnum.OK;
			m_shootDoubleClick = false;
		}
		m_shootAwaitsReloadSync[(uint)action] = relayedByServer && status == MyGunStatusEnum.Reloading;
		if (m_shootAwaitsReloadSync[(uint)action])
		{
			status = MyGunStatusEnum.OK;
		}
		m_isShooting[(uint)action] = status == MyGunStatusEnum.OK;
		if (status != MyGunStatusEnum.OK && status != MyGunStatusEnum.Cooldown)
		{
			ShootBeginFailed(action, status);
		}
		else
		{
			m_currentWeapon.BeginShoot(action);
		}
		return status;
	}

	private void UpdateAmmoState()
	{
		if (ControllerInfo != null)
		{
			if (Sync.IsServer)
			{
				m_currentAmmoCount.Value = m_currentWeapon.CurrentMagazineAmmunition;
				m_currentMagazineAmmoCount.Value = m_currentWeapon.CurrentMagazineAmount;
			}
			else
			{
				m_currentWeapon.CurrentMagazineAmmunition = m_currentAmmoCount;
				m_currentWeapon.CurrentMagazineAmount = m_currentMagazineAmmoCount;
			}
		}
	}

	private void ShootInternal()
	{
		MyGunStatusEnum status = MyGunStatusEnum.OK;
		if (ControllerInfo == null)
		{
			return;
		}
		if (!Sync.IsServer && MySession.Static.LocalCharacter == this && m_currentWeapon is MyEngineerToolBase myEngineerToolBase)
		{
			MySlimBlock targetBlock = myEngineerToolBase.GetTargetBlock();
			if (targetBlock != null)
			{
				AimedGrid = targetBlock.CubeGrid.EntityId;
				AimedBlock = targetBlock.Position;
			}
			else
			{
				AimedGrid = 0L;
			}
		}
		UpdateShootDirection(forceUpdate: true, m_currentWeapon is MyUserControllableGun || m_currentWeapon is MyAutomaticRifleGun);
		Vector3 vector = ShootDirection;
		if (MyFakes.ENABLE_DYNAMIC_EFFECTIVE_RANGE && IsInFirstPersonView && m_dynamicRangeDistance.Value.Distance > 0f)
		{
			_ = m_dynamicRangeDistance.Value;
			Vector3D vector3D = m_dynamicRangeDistance.Value.HitPosition + PositionComp.GetPosition();
			Vector3D vector3D2 = (Sync.IsDedicated ? WeaponPosition.LogicalPositionWorld : m_currentWeapon.GetMuzzlePosition());
			vector = Vector3.Normalize(vector3D - vector3D2);
		}
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && MyDebugDrawSettings.DEBUG_DRAW_CHARACTER_TOOLS)
		{
			m_aimedPoint = GetAimedPointFromCamera();
			float num = 20f;
			MatrixD matrix = GetViewMatrix();
			matrix = MatrixD.Invert(ref matrix);
			MyRenderProxy.DebugDrawLine3D(matrix.Translation, matrix.Translation + matrix.Forward * num, Color.LightGreen, Color.LightGreen, depthRead: false);
			MyDebugDrawHelper.DrawNamedPoint(matrix.Translation + matrix.Forward * 5.0, "crosshair", Color.LightGreen);
			MyRenderProxy.DebugDrawLine3D(WeaponPosition.LogicalPositionWorld, WeaponPosition.LogicalPositionWorld + vector * num, Color.Red, Color.Red, depthRead: false);
			MyDebugDrawHelper.DrawNamedPoint(WeaponPosition.LogicalPositionWorld + vector * 5f, "shootdir", Color.Red);
			MyDebugDrawHelper.DrawNamedPoint(m_aimedPoint, "aimed", Color.White);
		}
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum myShootActionEnum in values)
		{
			if (!IsShooting(myShootActionEnum))
			{
				continue;
			}
			if (m_currentWeapon.CanShoot(myShootActionEnum, ControllerInfo.ControllingIdentityId, out status))
			{
				if (Sandbox.Engine.Platform.Game.IsDedicated)
				{
					m_currentWeapon.Shoot(myShootActionEnum, MyFakes.SHOOT_AT_CROSSHAIR ? vector : ShootDirection, WeaponPosition.LogicalPositionWorld);
				}
				else
				{
					m_currentWeapon.Shoot(myShootActionEnum, MyFakes.SHOOT_AT_CROSSHAIR ? vector : ShootDirection, null);
				}
			}
			if (m_currentWeapon != null)
			{
				if (MySession.Static.ControlledEntity == this)
				{
					if (status != MyGunStatusEnum.OK && status != MyGunStatusEnum.Cooldown)
					{
						ShootFailedLocal(myShootActionEnum, status);
					}
					else if (m_currentWeapon.IsShooting && status == MyGunStatusEnum.OK)
					{
						ShootSuccessfulLocal(myShootActionEnum);
					}
				}
				m_shootAwaitsReloadSync[(uint)myShootActionEnum] &= status == MyGunStatusEnum.Reloading;
				if (status != MyGunStatusEnum.OK && status != MyGunStatusEnum.Cooldown && !m_shootAwaitsReloadSync[(uint)myShootActionEnum])
				{
					m_isShooting[(uint)myShootActionEnum] = false;
				}
			}
			if (m_autoswitch.HasValue)
			{
				SwitchToWeapon(m_autoswitch);
				m_autoswitch = null;
			}
		}
	}

	private void ShootFailedLocal(MyShootActionEnum action, MyGunStatusEnum status)
	{
		if (status == MyGunStatusEnum.OutOfAmmo)
		{
			ShowOutOfAmmoNotification();
		}
		m_currentWeapon.ShootFailReactionLocal(action, status);
	}

	private void ShootBeginFailed(MyShootActionEnum action, MyGunStatusEnum status)
	{
		m_currentWeapon.BeginFailReaction(action, status);
		m_isShooting[(uint)action] = false;
		if (MySession.Static.ControlledEntity == this)
		{
			m_currentWeapon.BeginFailReactionLocal(action, status);
		}
	}

	private void ShootSuccessfulLocal(MyShootActionEnum action)
	{
		m_currentShotTime = 0.1f;
		WeaponPosition.AddBackkick(m_currentWeapon.BackkickForcePerSecond * (1f / 60f));
		_ = JetpackComp;
		if (m_currentWeapon.BackkickForcePerSecond > 0f && (JetpackRunning || m_isFalling))
		{
			Physics.AddForce(MyPhysicsForceType.APPLY_WORLD_IMPULSE_AND_WORLD_ANGULAR_IMPULSE, (0f - m_currentWeapon.BackkickForcePerSecond) * (Vector3)(m_currentWeapon as MyEntity).WorldMatrix.Forward, (Vector3)PositionComp.GetPosition(), null);
		}
	}

	public void SetupAutoswitch(MyDefinitionId? switchToNow, MyDefinitionId? switchOnEndShoot)
	{
		m_autoswitch = switchToNow;
		m_endShootAutoswitch = switchOnEndShoot;
	}

	private void EndShootAll()
	{
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum action in values)
		{
			if (IsShooting(action))
			{
				EndShoot(action);
			}
		}
	}

	public void EndShoot(MyShootActionEnum action)
	{
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
		{
			PerFrameData data = new PerFrameData
			{
				ShootData = new ShootData
				{
					Begin = false,
					ShootAction = (byte)action
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data);
		}
		if (MySession.Static.LocalCharacter == this && m_currentMovementState != MyCharacterMovementEnum.Died && m_currentWeapon != null)
		{
			if (MyGuiScreenGamePlay.DoubleClickDetected != null && MyGuiScreenGamePlay.DoubleClickDetected[(uint)action] && m_currentWeapon.CanDoubleClickToStick(action))
			{
				GunDoubleClickedSync(action);
			}
			else
			{
				EndShootSync(action);
			}
		}
		if (m_usingByPrimary)
		{
			m_usingByPrimary = false;
			UseFinished();
		}
	}

	public void OnEndShoot(MyShootActionEnum action)
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died && m_currentWeapon != null)
		{
			m_currentWeapon.EndShoot(action);
			if (m_endShootAutoswitch.HasValue)
			{
				SwitchToWeapon(m_endShootAutoswitch);
				m_endShootAutoswitch = null;
			}
		}
	}

	public void OnGunDoubleClicked(MyShootActionEnum action)
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died && m_currentWeapon != null)
		{
			m_currentWeapon.DoubleClicked(action);
		}
	}

	public bool ShouldEndShootingOnPause(MyShootActionEnum action)
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died && m_currentWeapon != null)
		{
			return m_currentWeapon.ShouldEndShootOnPause(action);
		}
		return true;
	}

	public void Zoom(bool newKeyPress, bool hideCrosshairWhenAiming = true)
	{
		switch (ZoomMode)
		{
		case MyZoomModeEnum.Classic:
			if (Definition.CanIronsight && m_currentWeapon != null && (MySession.Static.CameraController == this || !ControllerInfo.IsLocallyControlled()))
			{
				if (!IsInFirstPersonView)
				{
					MyGuiScreenGamePlay.Static.SwitchCamera();
					m_wasInThirdPersonBeforeIronSight = true;
				}
				SoundComp.PlaySecondarySound(CharacterSoundsEnum.IRONSIGHT_ACT_SOUND, stopPrevious: true);
				EnableIronsight(enable: true, newKeyPress, changeCamera: true, hideCrosshairWhenAiming);
			}
			break;
		case MyZoomModeEnum.IronSight:
			if (MySession.Static.CameraController == this || !ControllerInfo.IsLocallyControlled())
			{
				SoundComp.PlaySecondarySound(CharacterSoundsEnum.IRONSIGHT_DEACT_SOUND, stopPrevious: true);
				EnableIronsight(enable: false, newKeyPress, changeCamera: true);
				if (m_wasInThirdPersonBeforeIronSight)
				{
					MyGuiScreenGamePlay.Static.SwitchCamera();
				}
			}
			break;
		}
	}

	public void EnableIronsight(bool enable, bool newKeyPress, bool changeCamera, bool hideCrosshairWhenAiming = true, bool forceChange = false)
	{
		if (Sync.IsServer || MySession.Static.LocalCharacter == this)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.EnableIronsightCallback, enable, newKeyPress, changeCamera, hideCrosshairWhenAiming, forceChange);
		}
		if (!Sync.IsServer)
		{
			EnableIronsightCallback(enable, newKeyPress, changeCamera, hideCrosshairWhenAiming, forceChangeCamera: true);
		}
	}

	public void Shoot(MyShootActionEnum action, Vector3 shootDirection)
	{
		m_currentWeapon.Shoot(action, shootDirection, null);
	}

	[Event(null, 475)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	public void EnableIronsightCallback(bool enable, bool newKeyPress, bool changeCamera, bool hideCrosshairWhenAiming = true, bool forceChangeCamera = false)
	{
		if (enable)
		{
			if (m_currentWeapon == null || ZoomMode == MyZoomModeEnum.IronSight)
			{
				return;
			}
			ZoomMode = MyZoomModeEnum.IronSight;
			if (!changeCamera || !(MyEventContext.Current.IsLocallyInvoked | forceChangeCamera))
			{
				return;
			}
			float headLocalXAngle = m_headLocalXAngle;
			float headLocalYAngle = m_headLocalYAngle;
			MySession.Static.SetCameraController(MyCameraControllerEnum.Entity, this);
			m_headLocalXAngle = headLocalXAngle;
			m_headLocalYAngle = headLocalYAngle;
			if (MySession.Static.LocalCharacter == this)
			{
				if (hideCrosshairWhenAiming)
				{
					MyHud.Crosshair.HideDefaultSprite();
				}
				MySector.MainCamera.Zoom.SetZoom(MyCameraZoomOperationType.ZoomingIn);
			}
			return;
		}
		ZoomMode = MyZoomModeEnum.Classic;
		ForceFirstPersonCamera = false;
		if (changeCamera && (MyEventContext.Current.IsLocallyInvoked | forceChangeCamera))
		{
			if (MySession.Static.LocalCharacter == this)
			{
				MyHud.Crosshair.ResetToDefault();
				MySector.MainCamera.Zoom.SetZoom(MyCameraZoomOperationType.ZoomingOut);
			}
			float headLocalXAngle2 = m_headLocalXAngle;
			float headLocalYAngle2 = m_headLocalYAngle;
			m_headLocalXAngle = headLocalXAngle2;
			m_headLocalYAngle = headLocalYAngle2;
		}
	}

	private void SwitchCameraIronSightChanges()
	{
		m_wasInThirdPersonBeforeIronSight = false;
		if (ZoomMode == MyZoomModeEnum.IronSight)
		{
			if (m_isInFirstPersonView)
			{
				MyHud.Crosshair.HideDefaultSprite();
			}
			else
			{
				MyHud.Crosshair.ResetToDefault();
			}
		}
	}

	public static IMyHandheldGunObject<MyDeviceBase> CreateGun(MyObjectBuilder_EntityBase gunEntity, uint? inventoryItemId = null)
	{
		if (gunEntity != null)
		{
			MyEntity myEntity = MyEntityFactory.CreateEntity(gunEntity);
			try
			{
				myEntity.Init(gunEntity);
			}
			catch (Exception)
			{
				return null;
			}
			myEntity.Render.DynamicCaster = true;
			IMyHandheldGunObject<MyDeviceBase> myHandheldGunObject = (IMyHandheldGunObject<MyDeviceBase>)myEntity;
			if (myHandheldGunObject != null && myHandheldGunObject.GunBase != null && !myHandheldGunObject.GunBase.InventoryItemId.HasValue && inventoryItemId.HasValue)
			{
				myHandheldGunObject.GunBase.InventoryItemId = inventoryItemId.Value;
			}
			return myHandheldGunObject;
		}
		return null;
	}

	public MyPhysicalInventoryItem? FindWeaponItemByDefinition(MyDefinitionId weaponDefinition)
	{
		MyPhysicalInventoryItem? result = null;
		MyDefinitionId? myDefinitionId = MyDefinitionManager.Static.ItemIdFromWeaponId(weaponDefinition);
		if (myDefinitionId.HasValue && this.GetInventory() != null)
		{
			return this.GetInventory().FindUsableItem(myDefinitionId.Value);
		}
		return result;
	}

	public bool CanSwitchToWeapon(MyDefinitionId? weaponDefinition)
	{
		if (weaponDefinition.HasValue && weaponDefinition.Value.TypeId == typeof(MyObjectBuilder_CubePlacer) && !MySessionComponentSafeZones.IsActionAllowed(this, MySafeZoneAction.Building, 0L, 0uL))
		{
			return false;
		}
		if (IsOnLadder)
		{
			return false;
		}
		if (!WeaponTakesBuilderFromInventory(weaponDefinition))
		{
			return true;
		}
		if (FindWeaponItemByDefinition(weaponDefinition.Value).HasValue)
		{
			return true;
		}
		return false;
	}

	public bool WeaponTakesBuilderFromInventory(MyDefinitionId? weaponDefinition)
	{
		if (!weaponDefinition.HasValue)
		{
			return false;
		}
		if (weaponDefinition.Value.TypeId == typeof(MyObjectBuilder_CubePlacer) || (weaponDefinition.Value.TypeId == typeof(MyObjectBuilder_PhysicalGunObject) && weaponDefinition.Value.SubtypeId == manipulationToolId))
		{
			return false;
		}
		if (!MySession.Static.CreativeMode)
		{
			return !MyFakes.ENABLE_SURVIVAL_SWITCHING;
		}
		return false;
	}

	public void SwitchToWeapon(MyDefinitionId weaponDefinition)
	{
		SwitchToWeapon(weaponDefinition, true);
	}

	public void SwitchAmmoMagazine()
	{
		SwitchAmmoMagazineInternal(sync: true);
	}

	public bool CanSwitchAmmoMagazine()
	{
		if (m_currentWeapon != null && m_currentWeapon.GunBase != null)
		{
			return m_currentWeapon.GunBase.CanSwitchAmmoMagazine();
		}
		return false;
	}

	private void SwitchAmmoMagazineInternal(bool sync)
	{
		if (sync)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.OnSwitchAmmoMagazineRequest);
		}
		else if (!IsDead && CurrentWeapon != null)
		{
			CurrentWeapon.GunBase.SwitchAmmoMagazineToNextAvailable();
		}
	}

	private void SwitchAmmoMagazineSuccess()
	{
		SwitchAmmoMagazineInternal(sync: false);
	}

	public void SwitchToWeapon(MyDefinitionId? weaponDefinition, bool sync = true)
	{
		if (weaponDefinition.HasValue && m_rightHandItemBone == -1)
		{
			return;
		}
		if (WeaponTakesBuilderFromInventory(weaponDefinition))
		{
			MyPhysicalInventoryItem? myPhysicalInventoryItem = FindWeaponItemByDefinition(weaponDefinition.Value);
			if (myPhysicalInventoryItem.HasValue)
			{
				if (myPhysicalInventoryItem.Value.Content == null)
				{
					MySandboxGame.Log.WriteLine("item.Value.Content was null in MyCharacter.SwitchToWeapon");
					MySandboxGame.Log.WriteLine("item.Value = " + myPhysicalInventoryItem.Value);
					MySandboxGame.Log.WriteLine("weaponDefinition.Value = " + weaponDefinition);
				}
				else
				{
					SwitchToWeaponInternal(weaponDefinition, sync, myPhysicalInventoryItem.Value.ItemId, 0L);
				}
			}
		}
		else
		{
			SwitchToWeaponInternal(weaponDefinition, sync, null, 0L);
		}
	}

	public void SwitchToWeapon(MyToolbarItemWeapon weapon)
	{
		SwitchToWeapon(weapon, null);
	}

	public void SwitchToWeapon(MyToolbarItemWeapon weapon, uint? inventoryItemId, bool sync = true)
	{
		MyDefinitionId? myDefinitionId = null;
		if (weapon != null)
		{
			myDefinitionId = weapon.Definition.Id;
		}
		if (myDefinitionId.HasValue && m_rightHandItemBone == -1)
		{
			return;
		}
		if (WeaponTakesBuilderFromInventory(myDefinitionId))
		{
			MyPhysicalInventoryItem? myPhysicalInventoryItem = null;
			if (inventoryItemId.HasValue)
			{
				myPhysicalInventoryItem = this.GetInventory().GetItemByID(inventoryItemId.Value);
			}
			else if (myDefinitionId.HasValue)
			{
				myPhysicalInventoryItem = FindWeaponItemByDefinition(myDefinitionId.Value);
			}
			if (myPhysicalInventoryItem.HasValue)
			{
				if (myPhysicalInventoryItem.Value.Content == null)
				{
					MySandboxGame.Log.WriteLine("item.Value.Content was null in MyCharacter.SwitchToWeapon");
					MySandboxGame.Log.WriteLine("item.Value = " + myPhysicalInventoryItem.Value);
					MySandboxGame.Log.WriteLine("weaponDefinition.Value = " + myDefinitionId);
				}
				else
				{
					SwitchToWeaponInternal(myDefinitionId, sync, myPhysicalInventoryItem.Value.ItemId, 0L);
				}
			}
		}
		else
		{
			SwitchToWeaponInternal(myDefinitionId, sync, null, 0L);
		}
	}

	public void SwitchToWeapon(uint inventoryItemId, bool sync = true)
	{
		MyPhysicalInventoryItem? itemByID = this.GetInventory().GetItemByID(inventoryItemId);
		if (itemByID.HasValue)
		{
			if (itemByID.Value.Content == null)
			{
				MySandboxGame.Log.WriteLine("item.Value.Content was null in MyCharacter.SwitchToWeapon");
				MySandboxGame.Log.WriteLine("item.Value = " + itemByID.Value);
			}
			else
			{
				SwitchToWeaponInternal(itemByID.GetDefinitionId(), sync, itemByID.Value.ItemId, 0L);
			}
		}
	}

	private void SwitchToWeaponInternal(MyDefinitionId? weaponDefinition, bool updateSync, uint? inventoryItemId, long weaponEntityId)
	{
		EquippedSeedItemId = null;
		if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
		{
			PerFrameData data = new PerFrameData
			{
				SwitchWeaponData = new SwitchWeaponData
				{
					WeaponDefinition = weaponDefinition,
					InventoryItemId = inventoryItemId,
					WeaponEntityId = weaponEntityId
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data);
		}
		if (updateSync)
		{
			UnequipWeapon();
			RequestSwitchToWeapon(weaponDefinition, inventoryItemId);
			return;
		}
		UnequipWeapon();
		StopCurrentWeaponShooting();
		if (weaponDefinition.HasValue && weaponDefinition.Value.TypeId != MyObjectBuilderType.Invalid)
		{
			IMyHandheldGunObject<MyDeviceBase> newWeapon = CreateGun(GetObjectBuilderForWeapon(weaponDefinition, ref inventoryItemId, weaponEntityId), inventoryItemId);
			EquipWeapon(newWeapon);
			UpdateShadowIgnoredObjects();
		}
	}

	private MyObjectBuilder_EntityBase GetObjectBuilderForWeapon(MyDefinitionId? weaponDefinition, ref uint? inventoryItemId, long weaponEntityId)
	{
		MyObjectBuilder_EntityBase myObjectBuilder_EntityBase = null;
		if (inventoryItemId.HasValue && (Sync.IsServer || ControllerInfo.IsLocallyControlled()))
		{
			MyPhysicalInventoryItem? itemByID = this.GetInventory().GetItemByID(inventoryItemId.Value);
			if (itemByID.HasValue)
			{
				MyObjectBuilder_PhysicalGunObject myObjectBuilder_PhysicalGunObject = itemByID.Value.Content as MyObjectBuilder_PhysicalGunObject;
				if (myObjectBuilder_PhysicalGunObject != null)
				{
					myObjectBuilder_EntityBase = myObjectBuilder_PhysicalGunObject.GunEntity;
				}
				if (myObjectBuilder_EntityBase == null)
				{
					MyHandItemDefinition myHandItemDefinition = MyDefinitionManager.Static.TryGetHandItemForPhysicalItem(myObjectBuilder_PhysicalGunObject.GetId());
					if (myHandItemDefinition != null)
					{
						myObjectBuilder_EntityBase = (MyObjectBuilder_EntityBase)MyObjectBuilderSerializerKeen.CreateNewObject(myHandItemDefinition.Id);
						myObjectBuilder_EntityBase.EntityId = weaponEntityId;
					}
				}
				else
				{
					myObjectBuilder_EntityBase.EntityId = weaponEntityId;
				}
				if (myObjectBuilder_PhysicalGunObject != null)
				{
					myObjectBuilder_PhysicalGunObject.GunEntity = myObjectBuilder_EntityBase;
				}
			}
		}
		else
		{
			bool flag = (!Sync.IsServer && ControllerInfo.IsRemotelyControlled()) || !WeaponTakesBuilderFromInventory(weaponDefinition);
			if (!weaponDefinition.HasValue)
			{
				EquipWeapon(null);
			}
			else if (flag && weaponDefinition.Value.TypeId == typeof(MyObjectBuilder_PhysicalGunObject))
			{
				MyHandItemDefinition myHandItemDefinition2 = MyDefinitionManager.Static.TryGetHandItemForPhysicalItem(weaponDefinition.Value);
				if (myHandItemDefinition2 != null)
				{
					myObjectBuilder_EntityBase = (MyObjectBuilder_EntityBase)MyObjectBuilderSerializerKeen.CreateNewObject(myHandItemDefinition2.Id);
					myObjectBuilder_EntityBase.EntityId = weaponEntityId;
				}
			}
			else
			{
				myObjectBuilder_EntityBase = MyObjectBuilderSerializerKeen.CreateNewObject(weaponDefinition.Value.TypeId, weaponDefinition.Value.SubtypeName) as MyObjectBuilder_EntityBase;
				if (myObjectBuilder_EntityBase != null)
				{
					myObjectBuilder_EntityBase.EntityId = weaponEntityId;
					if (WeaponTakesBuilderFromInventory(weaponDefinition))
					{
						MyPhysicalInventoryItem? myPhysicalInventoryItem = FindWeaponItemByDefinition(weaponDefinition.Value);
						if (myPhysicalInventoryItem.HasValue)
						{
							if (myPhysicalInventoryItem.Value.Content is MyObjectBuilder_PhysicalGunObject myObjectBuilder_PhysicalGunObject2)
							{
								myObjectBuilder_PhysicalGunObject2.GunEntity = myObjectBuilder_EntityBase;
							}
							inventoryItemId = myPhysicalInventoryItem.Value.ItemId;
						}
					}
				}
			}
		}
		if (myObjectBuilder_EntityBase != null && myObjectBuilder_EntityBase is IMyObjectBuilder_GunObject<MyObjectBuilder_DeviceBase> { DeviceBase: not null } myObjectBuilder_GunObject)
		{
			myObjectBuilder_GunObject.DeviceBase.InventoryItemId = inventoryItemId;
		}
		return myObjectBuilder_EntityBase;
	}

	private void StopCurrentWeaponShooting()
	{
		if (m_currentWeapon == null)
		{
			return;
		}
		MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
		foreach (MyShootActionEnum action in values)
		{
			if (IsShooting(action))
			{
				m_currentWeapon.EndShoot(action);
			}
		}
	}

	private void UpdateShadowIgnoredObjects()
	{
		if (Render != null)
		{
			Render.UpdateShadowIgnoredObjects();
			if (m_currentWeapon != null)
			{
				UpdateShadowIgnoredObjects((MyEntity)m_currentWeapon);
			}
			if (m_leftHandItem != null)
			{
				UpdateShadowIgnoredObjects(m_leftHandItem);
			}
		}
	}

	private void UpdateShadowIgnoredObjects(VRage.ModAPI.IMyEntity parent)
	{
		Render.UpdateShadowIgnoredObjects(parent);
		foreach (MyHierarchyComponentBase child in parent.Hierarchy.Children)
		{
			UpdateShadowIgnoredObjects(child.Container.Entity);
		}
	}

	public void Use()
	{
		if (IsOnLadder)
		{
			if (GetCurrentMovementState() != MyCharacterMovementEnum.LadderOut)
			{
				Vector3D pos = PositionComp.GetPosition() + (Ladder?.WorldMatrix.Forward ?? Vector3D.Forward) * 1.2000000476837158;
				GetOffLadder();
				PositionComp.SetPosition(pos);
			}
		}
		else
		{
			if (IsDead)
			{
				return;
			}
			MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
			if (detectorComponent == null)
			{
				return;
			}
			if (detectorComponent.UseObject != null)
			{
				if (detectorComponent.UseObject.PrimaryAction != UseActionEnum.None)
				{
					if (detectorComponent.UseObject.PlayIndicatorSound)
					{
						MyGuiAudio.PlaySound(MyGuiSounds.HudUse);
						SoundComp.StopStateSound();
					}
					detectorComponent.RaiseObjectUsed();
					detectorComponent.UseObject.Use(detectorComponent.UseObject.PrimaryAction, this);
				}
				else if (detectorComponent.UseObject.SecondaryAction != UseActionEnum.None)
				{
					if (detectorComponent.UseObject.PlayIndicatorSound)
					{
						MyGuiAudio.PlaySound(MyGuiSounds.HudUse);
						SoundComp.StopStateSound();
					}
					detectorComponent.RaiseObjectUsed();
					detectorComponent.UseObject.Use(detectorComponent.UseObject.SecondaryAction, this);
				}
			}
			else if (detectorComponent.DetectedEntity is MyEntity myEntity && (!(myEntity is MyCharacter) || (myEntity as MyCharacter).IsDead))
			{
				MyInventoryBase inventoryBase = null;
				if (myEntity.TryGetInventory(out inventoryBase))
				{
					ShowAggregateInventoryScreen(inventoryBase);
				}
			}
		}
	}

	public void UseContinues()
	{
		if (!IsDead)
		{
			MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
			if (detectorComponent != null && detectorComponent.UseObject != null && detectorComponent.UseObject.IsActionSupported(UseActionEnum.Manipulate) && detectorComponent.UseObject.ContinuousUsage)
			{
				detectorComponent.UseObject.Use(UseActionEnum.Manipulate, this);
			}
		}
	}

	public void UseTerminal()
	{
		if (IsDead)
		{
			return;
		}
		MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
		if (detectorComponent.UseObject != null && detectorComponent.UseObject.IsActionSupported(UseActionEnum.OpenTerminal))
		{
			if (detectorComponent.UseObject.PlayIndicatorSound)
			{
				MyGuiAudio.PlaySound(MyGuiSounds.HudUse);
				SoundComp.StopStateSound();
			}
			detectorComponent.UseObject.Use(UseActionEnum.OpenTerminal, this);
			detectorComponent.UseContinues();
		}
	}

	public void UseFinished()
	{
		if (!IsDead)
		{
			MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
			if (detectorComponent.UseObject != null && detectorComponent.UseObject.IsActionSupported(UseActionEnum.UseFinished))
			{
				detectorComponent.UseObject.Use(UseActionEnum.UseFinished, this);
			}
		}
	}

	public MyCharacterDetectorComponent GetDetectorComponent()
	{
		MyCharacterDetectorComponent myCharacterDetectorComponent = Components.Get<MyCharacterDetectorComponent>();
		if (myCharacterDetectorComponent == null)
		{
			myCharacterDetectorComponent = ((!MyFakes.ENABLE_AREA_INTERACTIONS) ? Components.Get<MyCharacterRaycastDetectorComponent>() : Components.Get<MyCharacterClosestDetectorComponent>());
		}
		return myCharacterDetectorComponent;
	}

	public void PickUp()
	{
		if (!IsDead)
		{
			Components.Get<MyCharacterPickupComponent>()?.PickUp();
		}
	}

	public void PickUpContinues()
	{
		if (!IsDead)
		{
			Components.Get<MyCharacterPickupComponent>()?.PickUpContinues();
		}
	}

	public void PickUpFinished()
	{
		if (!IsDead)
		{
			Components.Get<MyCharacterPickupComponent>()?.PickUpFinished();
		}
	}

	private bool HasEnoughSpaceToStandUp()
	{
		if (!IsCrouching)
		{
			return true;
		}
		Vector3D vector3D = WorldMatrix.Translation + Definition.CharacterCollisionCrouchHeight * WorldMatrix.Up;
		float num = Definition.CharacterCollisionHeight - Definition.CharacterCollisionCrouchHeight;
		if (MyPhysics.CastRay(vector3D, vector3D + num * WorldMatrix.Up, 18).HasValue)
		{
			return false;
		}
		return true;
	}

	public void Crouch()
	{
		if (!IsDead && Definition.CanCrouch && !JetpackRunning && !m_isFalling && HasEnoughSpaceToStandUp())
		{
			WantsCrouch = !WantsCrouch;
		}
	}

	public void Down()
	{
		if (WantsFlyUp)
		{
			WantsFlyDown = false;
			WantsFlyUp = false;
		}
		else
		{
			WantsFlyDown = true;
		}
	}

	public void Up()
	{
		if (WantsFlyDown)
		{
			WantsFlyUp = false;
			WantsFlyDown = false;
		}
		else
		{
			WantsFlyUp = true;
		}
	}

	public void Sprint(bool enabled)
	{
		if (WantsSprint != enabled)
		{
			WantsSprint = enabled && ZoomMode != MyZoomModeEnum.IronSight;
		}
	}

	public void SwitchWalk()
	{
		WantsWalk = !WantsWalk;
	}

	public void Walk()
	{
		WantsWalk = true;
	}

	public void Run()
	{
		WantsWalk = false;
	}

	[Event(null, 1226)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	public void Jump(Vector3 moveIndicator)
	{
		if (m_currentMovementState == MyCharacterMovementEnum.Died || !HasEnoughSpaceToStandUp())
		{
			return;
		}
		if (StatComp != null && !StatComp.CanDoAction("Jump", out var message, m_currentMovementState == MyCharacterMovementEnum.Jump))
		{
			if (MySession.Static != null && MySession.Static.LocalCharacter == this && message.Item1 == 4 && message.Item2.String.CompareTo("Stamina") == 0 && m_notEnoughStatNotification != null)
			{
				m_notEnoughStatNotification.SetTextFormatArguments(message.Item2);
				MyHud.Notifications.Add(m_notEnoughStatNotification);
			}
		}
		else if (IsMagneticBootsActive)
		{
			if (Sync.IsServer || IsClientPredicted)
			{
				Physics.AddForce(MyPhysicsForceType.APPLY_WORLD_IMPULSE_AND_WORLD_ANGULAR_IMPULSE, 1000f * Physics.SupportNormal, null, null);
			}
			StartFalling();
		}
		else if (IsOnLadder)
		{
			if (Sync.IsServer)
			{
				GetOffLadder();
			}
			else
			{
				GetOffLadderLocal();
			}
			if (Sync.IsServer || IsClientPredicted)
			{
				Vector3 jumpDirection = WorldMatrix.Backward;
				if (MoveIndicator.X > 0f)
				{
					jumpDirection = WorldMatrix.Right;
				}
				else if (MoveIndicator.X < 0f)
				{
					jumpDirection = WorldMatrix.Left;
				}
				MySandboxGame.Static.Invoke(() =>
				{
					Physics.AddForce(MyPhysicsForceType.APPLY_WORLD_IMPULSE_AND_WORLD_ANGULAR_IMPULSE, 1000f * jumpDirection, null, null);
				}, "Ladder jump");
			}
		}
		else
		{
			WantsJump = true;
		}
	}

	public void ShowInventory()
	{
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			return;
		}
		MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
		if (detectorComponent.UseObject != null && detectorComponent.UseObject.IsActionSupported(UseActionEnum.OpenInventory))
		{
			detectorComponent.UseObject.Use(UseActionEnum.OpenInventory, this);
		}
		else if (MyPerGameSettings.TerminalEnabled)
		{
			MyGuiScreenTerminal.Show(MyTerminalPageEnum.Inventory, this, null);
		}
		else if (HasInventory)
		{
			MyInventory inventory = this.GetInventory();
			if (inventory != null)
			{
				ShowAggregateInventoryScreen(inventory);
			}
		}
	}

	public MyGuiScreenBase ShowAggregateInventoryScreen(MyInventoryBase rightSelectedInventory = null)
	{
		if (MyPerGameSettings.GUI.InventoryScreen != null && InventoryAggregate != null)
		{
			InventoryAggregate.Init();
			m_InventoryScreen = MyGuiSandbox.CreateScreen(MyPerGameSettings.GUI.InventoryScreen, InventoryAggregate, rightSelectedInventory);
			MyGuiSandbox.AddScreen(m_InventoryScreen);
			m_InventoryScreen.Closed += (MyGuiScreenBase scr, bool isUnloading) =>
			{
				if (InventoryAggregate != null)
				{
					InventoryAggregate.DetachCallbacks();
				}
				m_InventoryScreen = null;
			};
		}
		return m_InventoryScreen;
	}

	public void ShowTerminal()
	{
		ShowTerminal(remoteAccessMenu: false);
	}

	private void ShowTerminal(bool remoteAccessMenu)
	{
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			return;
		}
		MyCharacterDetectorComponent detectorComponent = GetDetectorComponent();
		if (MyToolbarComponent.CharacterToolbar == null || !(MyToolbarComponent.CharacterToolbar.SelectedItem is MyToolbarItemVoxelHand))
		{
			if (detectorComponent.UseObject != null && detectorComponent.UseObject.IsActionSupported(UseActionEnum.OpenTerminal))
			{
				detectorComponent.UseObject.Use(UseActionEnum.OpenTerminal, this);
			}
			else if (MyPerGameSettings.TerminalEnabled)
			{
				MyGuiScreenTerminal.Show(MyTerminalPageEnum.Inventory, this, null, isRemote: false, remoteAccessMenu);
			}
			else if (MyFakes.ENABLE_QUICK_WARDROBE)
			{
				MyGuiSandbox.AddScreen(MyGuiScreenGamePlay.ActiveGameplayScreen = new MyGuiScreenWardrobe(this));
			}
			else if (MyPerGameSettings.GUI.GameplayOptionsScreen != null && !MySession.Static.SurvivalMode)
			{
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateScreen(MyPerGameSettings.GUI.GameplayOptionsScreen));
			}
		}
	}

	public void ShowRemoteAccessMenu()
	{
		ShowTerminal(remoteAccessMenu: true);
	}

	public void SwitchLights()
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died)
		{
			EnableLights(!LightEnabled);
			RecalculatePowerRequirement();
		}
	}

	public void SwitchReactors()
	{
	}

	public void SwitchReactorsLocal()
	{
	}

	public void SwitchBroadcasting()
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died && (bool)m_enableBroadcastingPlayerToggle)
		{
			RequestEnableBroadcasting(!RadioBroadcaster.WantsToBeEnabled);
		}
	}

	public override void OnRemovedFromScene(object source)
	{
		MyHighlightSystem highlightSystem = MySession.Static.GetComponent<MyHighlightSystem>();
		if (highlightSystem != null)
		{
			Render.RenderObjectIDs.ForEach((uint id) =>
			{
				highlightSystem.RemoveHighlightOverlappingModel(id);
			});
		}
		base.OnRemovedFromScene(source);
		AimAssistComponent?.SetPhysicsEnabled(Physics != null && Physics.Enabled);
		if (m_currentWeapon != null)
		{
			if (highlightSystem != null)
			{
				((MyEntity)m_currentWeapon).Render.RenderObjectIDs.ForEach((uint id) =>
				{
					highlightSystem.RemoveHighlightOverlappingModel(id);
				});
			}
			((MyEntity)m_currentWeapon).OnRemovedFromScene(source);
		}
		if (m_leftHandItem != null)
		{
			m_leftHandItem.OnRemovedFromScene(source);
		}
		m_resolveHighlightOverlap = true;
	}

	[Event(null, 47)]
	[Reliable]
	[Server(ValidationType.Controlled)]
	[BroadcastExcept]
	public void UnequipWeapon()
	{
		for (int i = 0; i < m_isShooting.Length; i++)
		{
			m_isShooting[i] = false;
		}
		if (m_leftHandItem != null && m_leftHandItem is IMyHandheldGunObject<MyDeviceBase>)
		{
			(m_leftHandItem as IMyHandheldGunObject<MyDeviceBase>).OnControlReleased();
			m_leftHandItem.Close();
			m_leftHandItem = null;
			bool sync = this == MySession.Static.LocalCharacter;
			TriggerCharacterAnimationEvent("unequip_left_tool", sync);
		}
		if (m_currentWeapon != null)
		{
			if (ControllerInfo.IsLocallyControlled())
			{
				MyHighlightSystem highlightSystem = MySession.Static.GetComponent<MyHighlightSystem>();
				if (highlightSystem != null)
				{
					MyEntity myEntity = (MyEntity)m_currentWeapon;
					myEntity.Render.RenderObjectIDs.ForEach((uint id) =>
					{
						if (id != uint.MaxValue)
						{
							highlightSystem.RemoveHighlightOverlappingModel(id);
						}
					});
					if (myEntity.Subparts != null)
					{
						foreach (KeyValuePair<string, MyEntitySubpart> subpart in myEntity.Subparts)
						{
							subpart.Value.Render.RenderObjectIDs.ForEach((uint id) =>
							{
								if (id != uint.MaxValue)
								{
									highlightSystem.RemoveHighlightOverlappingModel(id);
								}
							});
						}
					}
				}
			}
			if (MySession.Static.LocalCharacter == this && !MyInput.Static.IsGameControlPressed(MyControlsSpace.PRIMARY_TOOL_ACTION) && !MyInput.Static.IsGameControlPressed(MyControlsSpace.SECONDARY_TOOL_ACTION))
			{
				EndShootAll();
			}
			else if (Sync.IsServer)
			{
				MyShootActionEnum[] values = MyEnum<MyShootActionEnum>.Values;
				foreach (MyShootActionEnum action in values)
				{
					if (IsShooting(action))
					{
						m_currentWeapon.EndShoot(action);
					}
				}
			}
			MyEntity obj = m_currentWeapon as MyEntity;
			if (UseNewAnimationSystem && m_handItemDefinition != null && !string.IsNullOrEmpty(m_handItemDefinition.Id.SubtypeName))
			{
				AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.TypeId.ToString().ToLower()), 0f);
				AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.SubtypeName.ToLower()), 0f);
				AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.WeaponType.ToString().ToLower()), 0f);
			}
			m_currentWeapon.OnControlReleased();
			if (ZoomMode == MyZoomModeEnum.IronSight)
			{
				bool isInFirstPersonView = IsInFirstPersonView;
				EnableIronsight(enable: false, newKeyPress: true, MySession.Static.CameraController == this);
				IsInFirstPersonView = isInFirstPersonView;
			}
			MyResourceSinkComponent myResourceSinkComponent = obj.Components.Get<MyResourceSinkComponent>();
			if (myResourceSinkComponent != null)
			{
				SuitRechargeDistributor.RemoveSink(myResourceSinkComponent);
			}
			obj.SetFadeOut(state: false);
			obj.OnClose -= gunEntity_OnClose;
			MyEntities.Remove(obj);
			obj.Close();
			m_currentWeapon = null;
			if (ControllerInfo.IsLocallyHumanControlled() && MySector.MainCamera != null)
			{
				MySector.MainCamera.Zoom.ResetZoom();
			}
			if (UseNewAnimationSystem)
			{
				bool sync2 = this == MySession.Static.LocalCharacter;
				TriggerCharacterAnimationEvent("unequip_left_tool", sync2);
				TriggerCharacterAnimationEvent("unequip_right_tool", sync2);
			}
			else
			{
				StopUpperAnimation(0.2f);
				SwitchAnimation(m_currentMovementState, checkState: false);
			}
			AnimationController.Variables.SetValue(MyAnimationVariableStorageHints.StrIdShooting, 0f);
			if (!Sync.IsDedicated)
			{
				if (AnimationController.Entity is IMySkinnedEntity mySkinnedEntity)
				{
					mySkinnedEntity.UpdateControl(0f);
				}
				AnimationController.Update();
			}
		}
		if (m_currentShotTime <= 0f)
		{
			StopUpperAnimation(0f);
			StopFingersAnimation(0f);
		}
		m_currentWeapon = null;
		StopFingersAnimation(0f);
	}

	private void EquipWeapon(IMyHandheldGunObject<MyDeviceBase> newWeapon, bool showNotification = false)
	{
		if (newWeapon == null)
		{
			return;
		}
		MyEntity myEntity = (MyEntity)newWeapon;
		myEntity.Render.CastShadows = true;
		myEntity.Render.NeedsResolveCastShadow = false;
		myEntity.Save = false;
		myEntity.OnClose += gunEntity_OnClose;
		MyAssetModifierComponent myAssetModifierComponent = new MyAssetModifierComponent();
		myEntity.Components.Add(myAssetModifierComponent);
		MyEntities.Add(myEntity);
		if (!Sandbox.Engine.Platform.Game.IsDedicated && MySession.Static.SavedCharacters.Contains(this))
		{
			MyLocalCache.LoadInventoryConfig(this, myEntity, myAssetModifierComponent);
		}
		m_handItemDefinition = null;
		m_currentWeapon = newWeapon;
		m_currentWeapon.OnControlAcquired(this);
		((MyEntity)m_currentWeapon).Render.DrawInAllCascades = true;
		if (ControllerInfo.IsLocallyControlled())
		{
			MyHighlightSystem highlightSystem = MySession.Static.GetComponent<MyHighlightSystem>();
			if (m_currentWeapon != null && highlightSystem != null)
			{
				MyEntity myEntity2 = (MyEntity)m_currentWeapon;
				myEntity2.Render.RenderObjectIDs.ForEach((uint num) =>
				{
					if (num != uint.MaxValue)
					{
						highlightSystem.AddHighlightOverlappingModel(num);
					}
				});
				if (myEntity2.Subparts != null)
				{
					foreach (KeyValuePair<string, MyEntitySubpart> subpart in myEntity2.Subparts)
					{
						subpart.Value.Render.RenderObjectIDs.ForEach((uint num) =>
						{
							if (num != uint.MaxValue)
							{
								highlightSystem.AddHighlightOverlappingModel(num);
							}
						});
					}
				}
			}
		}
		if (WeaponEquiped != null)
		{
			WeaponEquiped(m_currentWeapon);
		}
		if (MyVisualScriptLogicProvider.ToolEquipped != null && ControllerInfo != null)
		{
			long controllingIdentityId = ControllerInfo.ControllingIdentityId;
			MyVisualScriptLogicProvider.ToolEquipped(controllingIdentityId, newWeapon.DefinitionId.TypeId.ToString(), newWeapon.DefinitionId.SubtypeName);
		}
		if (m_currentWeapon.PhysicalObject != null)
		{
			MyDefinitionId id = m_currentWeapon.PhysicalObject.GetId();
			m_handItemDefinition = MyDefinitionManager.Static.TryGetHandItemForPhysicalItem(id);
		}
		else if (m_currentWeapon.DefinitionId.TypeId == typeof(MyObjectBuilder_CubePlacer))
		{
			MyDefinitionId id2 = new MyDefinitionId(typeof(MyObjectBuilder_CubePlacer));
			m_handItemDefinition = MyDefinitionManager.Static.TryGetHandItemDefinition(ref id2);
		}
		if (m_handItemDefinition != null && !string.IsNullOrEmpty(m_handItemDefinition.FingersAnimation))
		{
			if (!m_characterDefinition.AnimationNameToSubtypeName.TryGetValue(m_handItemDefinition.FingersAnimation, out var value))
			{
				value = m_handItemDefinition.FingersAnimation;
			}
			MyAnimationDefinition myAnimationDefinition = MyDefinitionManager.Static.TryGetAnimationDefinition(value);
			if (!myAnimationDefinition.LeftHandItem.TypeId.IsNull)
			{
				m_currentWeapon.OnControlReleased();
				(m_currentWeapon as MyEntity).Close();
				m_currentWeapon = null;
			}
			PlayCharacterAnimation(m_handItemDefinition.FingersAnimation, MyBlendOption.Immediate, (!myAnimationDefinition.Loop) ? MyFrameOption.PlayOnce : MyFrameOption.Loop, 1f);
			if (UseNewAnimationSystem)
			{
				bool sync = this == MySession.Static.LocalCharacter;
				TriggerCharacterAnimationEvent("equip_left_tool", sync);
				TriggerCharacterAnimationEvent("equip_right_tool", sync);
				TriggerCharacterAnimationEvent(m_handItemDefinition.Id.SubtypeName.ToLower(), sync);
				TriggerCharacterAnimationEvent(m_handItemDefinition.FingersAnimation.ToLower(), sync);
				if (!string.IsNullOrEmpty(m_handItemDefinition.Id.SubtypeName))
				{
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.TypeId.ToString().ToLower()), 1f);
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.SubtypeName.ToLower()), 1f);
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.WeaponType.ToString().ToLower()), 1f);
				}
			}
			if (!myAnimationDefinition.LeftHandItem.TypeId.IsNull)
			{
				if (m_leftHandItem != null)
				{
					(m_leftHandItem as IMyHandheldGunObject<MyDeviceBase>).OnControlReleased();
					m_leftHandItem.Close();
				}
				long weaponEntityId = MyEntityIdentifier.AllocateId();
				uint? inventoryItemId = null;
				IMyHandheldGunObject<MyDeviceBase> myHandheldGunObject = CreateGun(GetObjectBuilderForWeapon(myAnimationDefinition.LeftHandItem, ref inventoryItemId, weaponEntityId), inventoryItemId);
				if (myHandheldGunObject != null)
				{
					m_leftHandItem = myHandheldGunObject as MyEntity;
					m_leftHandItem.Render.DrawInAllCascades = true;
					myHandheldGunObject.OnControlAcquired(this);
					UpdateLeftHandItemPosition();
					MyEntities.Add(m_leftHandItem);
				}
			}
		}
		else if (m_handItemDefinition != null)
		{
			if (UseNewAnimationSystem)
			{
				bool sync2 = this == MySession.Static.LocalCharacter;
				TriggerCharacterAnimationEvent("equip_left_tool", sync2);
				TriggerCharacterAnimationEvent("equip_right_tool", sync2);
				TriggerCharacterAnimationEvent(m_handItemDefinition.Id.SubtypeName.ToLower(), sync2);
				if (!string.IsNullOrEmpty(m_handItemDefinition.Id.SubtypeName))
				{
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.TypeId.ToString().ToLower()), 1f);
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.Id.SubtypeName.ToLower()), 1f);
					AnimationController.Variables.SetValue(MyStringId.GetOrCompute(m_handItemDefinition.WeaponType.ToString().ToLower()), 1f);
				}
			}
		}
		else
		{
			StopFingersAnimation(0f);
		}
		MyResourceSinkComponent myResourceSinkComponent = myEntity.Components.Get<MyResourceSinkComponent>();
		if (myResourceSinkComponent != null && SuitRechargeDistributor != null)
		{
			SuitRechargeDistributor.AddSink(myResourceSinkComponent);
		}
		if (showNotification)
		{
			MyHudNotification myHudNotification = new MyHudNotification(MySpaceTexts.NotificationUsingWeaponType, 2000);
			myHudNotification.SetTextFormatArguments(MyDefinitionManager.Static.GetDefinition(newWeapon.DefinitionId).DisplayNameText);
			MyHud.Notifications.Add(myHudNotification);
		}
		Static_CameraAttachedToChanged(null, null);
		if (!(UsingEntity is MyCockpit) && TryGetPlayer() == MySession.Static.LocalHumanPlayer)
		{
			MyHud.Crosshair.ResetToDefault(clear: false);
		}
	}

	private void gunEntity_OnClose(MyEntity obj)
	{
		if (m_currentWeapon == obj)
		{
			m_currentWeapon = null;
		}
	}

	public void Rotate(Vector2 rotationIndicator, float roll)
	{
		if (!IsInFirstPersonView)
		{
			RotateHead(rotationIndicator, 0.5f);
			MyThirdPersonSpectator.Static.Rotate(rotationIndicator, roll);
		}
		else
		{
			rotationIndicator.Y = 0f;
			RotateHead(rotationIndicator, 0.2f);
		}
	}

	public void RotateStopped()
	{
	}

	public void MoveAndRotateStopped()
	{
	}

	public void MoveAndRotate(Vector3 moveIndicator, Vector2 rotationIndicator, float rollIndicator)
	{
		float num = 1f;
		switch (ZoomMode)
		{
		case MyZoomModeEnum.Classic:
			num = ROTATION_SPEED_CLASSIC;
			break;
		case MyZoomModeEnum.IronSight:
			num = ROTATION_SPEED_IRONSIGHTS * (AimAssistComponent?.GetSensitivityMultiplier() ?? 1f);
			break;
		}
		LastMotionIndicator = moveIndicator;
		LastRotationIndicator = new Vector3(rotationIndicator, rollIndicator);
		if (moveIndicator == Vector3.Zero && rotationIndicator == Vector2.Zero && rollIndicator == 0f)
		{
			if (!(MoveIndicator == moveIndicator) || !(rotationIndicator == RotationIndicator) || RollIndicator != rollIndicator)
			{
				MoveIndicator = Vector3.Zero;
				RotationIndicator = Vector2.Zero;
				RollIndicator = 0f;
				m_moveAndRotateStopped = true;
			}
			return;
		}
		MoveIndicator = moveIndicator;
		RotationIndicator = rotationIndicator * num;
		RollIndicator = rollIndicator * num;
		m_moveAndRotateCalled = true;
		if (this == MySession.Static.LocalCharacter && MyInput.Static.IsAnyCtrlKeyPressed() && MyInput.Static.IsAnyAltKeyPressed())
		{
			if (MyInput.Static.PreviousMouseScrollWheelValue() < MyInput.Static.MouseScrollWheelValue())
			{
				RotationSpeed = Math.Min(RotationSpeed * 1.5f, 0.13f);
			}
			else if (MyInput.Static.PreviousMouseScrollWheelValue() > MyInput.Static.MouseScrollWheelValue())
			{
				RotationSpeed = Math.Max(RotationSpeed / 1.5f, 0.01f);
			}
		}
	}

	public void CacheMove(ref Vector3 moveIndicator, ref Quaternion rotate)
	{
		if (m_cachedCommands == null)
		{
			m_cachedCommands = new List<IMyNetworkCommand>();
		}
		m_cachedCommands.Add(new MyMoveNetCommand(this, ref moveIndicator, ref rotate));
	}

	public void CacheMoveDelta(ref Vector3D moveDeltaIndicator)
	{
		if (m_cachedCommands == null)
		{
			m_cachedCommands = new List<IMyNetworkCommand>();
		}
		m_cachedCommands.Add(new MyDeltaNetCommand(this, ref moveDeltaIndicator));
	}

	internal void MoveAndRotateInternal(Vector3 moveIndicator, Vector2 rotationIndicator, float roll, Vector3 rotationCenter)
	{
		if (Physics == null)
		{
			return;
		}
		if (Physics.CharacterProxy == null && IsDead && !JetpackRunning)
		{
			moveIndicator = Vector3.Zero;
			rotationIndicator = Vector2.Zero;
			roll = 0f;
		}
		if (MySessionComponentReplay.Static.IsEntityBeingReplayed(EntityId, out var perFrameData))
		{
			if (perFrameData.MovementData.HasValue)
			{
				moveIndicator = perFrameData.MovementData.Value.MoveVector;
				rotationIndicator = new Vector2(perFrameData.MovementData.Value.RotateVector.X, perFrameData.MovementData.Value.RotateVector.Y);
				roll = perFrameData.MovementData.Value.RotateVector.Z;
				MovementFlags = (MyCharacterMovementFlags)perFrameData.MovementData.Value.MovementFlags;
			}
		}
		else if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
		{
			perFrameData = new PerFrameData
			{
				MovementData = new MovementData
				{
					MoveVector = moveIndicator,
					RotateVector = new SerializableVector3(rotationIndicator.X, rotationIndicator.Y, roll),
					MovementFlags = (byte)MovementFlags
				}
			};
			MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, perFrameData);
		}
		if (m_movementFlags == MyCharacterMovementFlags.Crouch)
		{
			WantsSprint = false;
		}
		else
		{
			WantsSprint = (WantsSprint || MoveIndicator.X * MoveIndicator.X + MoveIndicator.Z * MoveIndicator.Z > 2.5600002f) && ZoomMode != MyZoomModeEnum.IronSight;
		}
		if (WantsSprint && !HasEnoughSpaceToStandUp())
		{
			WantsSprint = false;
		}
		bool flag = moveIndicator.Z != 0f && WantsSprint;
		bool walk = WantsWalk || Math.Abs(moveIndicator.X) + Math.Abs(moveIndicator.Z) < 0.4f;
		bool wantsJump = WantsJump;
		bool flag2 = !JetpackRunning && ((m_currentCharacterState != HkCharacterStateType.HK_CHARACTER_IN_AIR && m_currentCharacterState != (HkCharacterStateType)5) || !(m_currentJumpTime <= 0f)) && m_currentMovementState != MyCharacterMovementEnum.Died && !IsFalling;
		bool flag3 = (JetpackRunning || (m_currentCharacterState != HkCharacterStateType.HK_CHARACTER_IN_AIR && m_currentCharacterState != (HkCharacterStateType)5) || !(m_currentJumpTime <= 0f)) && m_currentMovementState != MyCharacterMovementEnum.Died;
		bool flag4 = !m_isFalling && m_currentJumpTime <= 0f && Physics.CharacterProxy != null && Physics.CharacterProxy.GetState() == HkCharacterStateType.HK_CHARACTER_IN_AIR;
		if (IsOnLadder)
		{
			moveIndicator = ProceedLadderMovement(moveIndicator);
		}
		float acceleration = 0f;
		_ = m_currentSpeed;
		if (JetpackRunning)
		{
			JetpackComp.MoveAndRotate(ref moveIndicator, ref rotationIndicator, roll, flag3);
		}
		else if ((flag2 || m_movementsFlagsChanged) | flag4)
		{
			if (moveIndicator.LengthSquared() > 0f)
			{
				moveIndicator = Vector3.Normalize(moveIndicator);
			}
			MyCharacterMovementEnum newMovementState = GetNewMovementState(ref moveIndicator, ref rotationIndicator, ref acceleration, flag, walk, flag2, m_movementsFlagsChanged);
			SwitchAnimation(newMovementState);
			m_movementsFlagsChanged = false;
			SetCurrentMovementState(newMovementState);
			if (newMovementState == MyCharacterMovementEnum.Sprinting && StatComp != null)
			{
				StatComp.ApplyModifier("Sprint");
			}
			if (!IsIdle)
			{
				m_currentWalkDelay = MathHelper.Clamp(m_currentWalkDelay - 1f / 60f, 0f, m_currentWalkDelay);
			}
			if (flag2)
			{
				m_currentSpeed = LimitMaxSpeed(m_currentSpeed + ((m_currentWalkDelay <= 0f) ? (acceleration * (1f / 60f)) : 0f), m_currentMovementState);
			}
			if (Physics.CharacterProxy != null)
			{
				Physics.CharacterProxy.PosX = ((m_currentMovementState != MyCharacterMovementEnum.Sprinting) ? (0f - moveIndicator.X) : 0f);
				Physics.CharacterProxy.PosY = moveIndicator.Z;
				Physics.CharacterProxy.Elevate = 0f;
			}
			if (flag2 && m_currentMovementState != MyCharacterMovementEnum.Jump)
			{
				int num = Math.Sign(m_currentSpeed);
				m_currentSpeed += (float)(-num) * m_currentDecceleration * (1f / 60f);
				if (Math.Sign(num) != Math.Sign(m_currentSpeed))
				{
					m_currentSpeed = 0f;
				}
			}
			if (Physics.CharacterProxy != null)
			{
				Physics.CharacterProxy.Speed = ((m_currentMovementState != MyCharacterMovementEnum.Died) ? m_currentSpeed : 0f);
			}
			m_currentMovementDirection = moveIndicator;
			if (Physics.CharacterProxy != null && Physics.CharacterProxy.GetHitRigidBody() != null)
			{
				if (wantsJump && m_currentMovementState != MyCharacterMovementEnum.Jump)
				{
					PlayCharacterAnimation("Jump", MyBlendOption.Immediate, MyFrameOption.StayOnLastFrame, 0f, 1.3f);
					if (UseNewAnimationSystem)
					{
						TriggerCharacterAnimationEvent("jump", sync: true);
					}
					if (StatComp != null)
					{
						StatComp.DoAction("Jump");
						StatComp.ApplyModifier("Jump");
					}
					m_currentJumpTime = 0.55f;
					SetCurrentMovementState(MyCharacterMovementEnum.Jump);
					CanJump = false;
					m_frictionBeforeJump = Physics.CharacterProxy.GetHitRigidBody().Friction;
					Physics.CharacterProxy.SetSupportDistance(0f);
					Physics.CharacterProxy.Jump = true;
				}
				if (m_currentJumpTime > 0f)
				{
					m_currentJumpTime -= 1f / 60f;
					Physics.CharacterProxy.GetHitRigidBody().Friction = 0f;
					Physics.CharacterProxy.SetSupportDistance(0f);
				}
				if (m_currentJumpTime <= 0f && m_currentMovementState == MyCharacterMovementEnum.Jump)
				{
					ResetSupportDistanceAndFriction();
					if (m_currentCharacterState != HkCharacterStateType.HK_CHARACTER_ON_GROUND)
					{
						StartFalling();
					}
					else
					{
						MyCharacterMovementEnum myCharacterMovementEnum = MyCharacterMovementEnum.Standing;
						if (Physics.CharacterProxy != null && (Physics.CharacterProxy.GetState() == HkCharacterStateType.HK_CHARACTER_IN_AIR || Physics.CharacterProxy.GetState() == (HkCharacterStateType)5))
						{
							StartFalling();
						}
						else if (!IsFalling)
						{
							if (moveIndicator.X != 0f || moveIndicator.Z != 0f)
							{
								if (!WantsCrouch)
								{
									if (moveIndicator.Z < 0f)
									{
										if (flag)
										{
											myCharacterMovementEnum = MyCharacterMovementEnum.Sprinting;
											PlayCharacterAnimation("Sprint", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.2f);
										}
										else
										{
											myCharacterMovementEnum = MyCharacterMovementEnum.Walking;
											PlayCharacterAnimation("Walk", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.5f);
										}
									}
									else
									{
										myCharacterMovementEnum = MyCharacterMovementEnum.BackWalking;
										PlayCharacterAnimation("WalkBack", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.5f);
									}
								}
								else if (moveIndicator.Z < 0f)
								{
									myCharacterMovementEnum = MyCharacterMovementEnum.CrouchWalking;
									PlayCharacterAnimation("CrouchWalk", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.2f);
								}
								else
								{
									myCharacterMovementEnum = MyCharacterMovementEnum.CrouchBackWalking;
									PlayCharacterAnimation("CrouchWalkBack", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.2f);
								}
							}
							else
							{
								myCharacterMovementEnum = MyCharacterMovementEnum.Standing;
								PlayCharacterAnimation("Idle", MyBlendOption.WaitForPreviousEnd, MyFrameOption.Loop, 0.2f);
							}
							if (!CanJump)
							{
								SoundComp.PlayFallSound();
							}
							CanJump = true;
							SetCurrentMovementState(myCharacterMovementEnum);
						}
					}
					m_currentJumpTime = 0f;
				}
			}
		}
		else if (Physics.CharacterProxy != null)
		{
			Physics.CharacterProxy.Elevate = 0f;
		}
		UpdateHeadOffset();
		if (!JetpackRunning && !IsOnLadder)
		{
			if (rotationIndicator.Y != 0f && (flag3 || m_isFalling || m_currentJumpTime > 0f))
			{
				if (Physics.CharacterProxy != null)
				{
					MatrixD matrixD = MatrixD.CreateRotationY((0f - rotationIndicator.Y) * RotationSpeed * 0.02f);
					MatrixD matrixD2 = MatrixD.CreateWorld(Physics.CharacterProxy.Position, Physics.CharacterProxy.Forward, Physics.CharacterProxy.Up);
					matrixD2 = matrixD * matrixD2;
					Physics.CharacterProxy.SetForwardAndUp(matrixD2.Forward, matrixD2.Up);
				}
				else
				{
					MatrixD matrixD3 = MatrixD.CreateRotationY((0f - rotationIndicator.Y) * RotationSpeed * 0.02f);
					MatrixD worldMatrix = WorldMatrix;
					worldMatrix = matrixD3 * worldMatrix;
					worldMatrix.Translation = WorldMatrix.Translation;
					PositionComp.SetWorldMatrix(ref worldMatrix);
				}
			}
			if (rotationIndicator.X != 0f && ((m_currentMovementState == MyCharacterMovementEnum.Died && !m_isInFirstPerson) || m_currentMovementState != MyCharacterMovementEnum.Died))
			{
				float num2 = rotationIndicator.X * RotationSpeed;
				SetHeadLocalXAngle(m_headLocalXAngle - num2);
				if (CurrentWeapon is MyAutomaticRifleGun myAutomaticRifleGun)
				{
					myAutomaticRifleGun.ChangeRecoilVertAngles(0f - num2);
				}
				int num3 = (IsInFirstPersonView ? m_headBoneIndex : m_camera3rdBoneIndex);
				if (num3 != -1)
				{
					m_bobQueue.Clear();
					m_bobQueue.Enqueue(BoneAbsoluteTransforms[num3].Translation);
				}
			}
		}
		if (Physics.CharacterProxy != null && Physics.CharacterProxy.LinearVelocity.LengthSquared() > 0.1f)
		{
			m_shapeContactPoints.Clear();
		}
		WantsJump = false;
		WantsFlyUp = false;
		WantsFlyDown = false;
	}

	private void ResetSupportDistanceAndFriction()
	{
		if (Physics.CharacterProxy != null)
		{
			Physics.CharacterProxy.SetSupportDistance(0.1f);
			HkRigidBody hitRigidBody = Physics.CharacterProxy.GetHitRigidBody();
			if (hitRigidBody != null)
			{
				hitRigidBody.Friction = m_frictionBeforeJump;
			}
		}
	}

	private void RotateHead(Vector2 rotationIndicator, float sensitivity)
	{
		if (rotationIndicator.X != 0f)
		{
			SetHeadLocalXAngle(m_headLocalXAngle - rotationIndicator.X * sensitivity);
		}
		if (rotationIndicator.Y != 0f)
		{
			float num = (0f - rotationIndicator.Y) * sensitivity;
			SetHeadLocalYAngle(m_headLocalYAngle + num);
		}
	}

	public bool CanPlaceCharacter(ref MatrixD worldMatrix, bool useCharacterCenter = false, bool checkCharacters = false, MyEntity ignoreEntity = null)
	{
		Vector3D translation = worldMatrix.Translation;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(in worldMatrix);
		if (Physics == null || (Physics.CharacterProxy == null && Physics.RigidBody == null))
		{
			return true;
		}
		m_penetrationList.Clear();
		if (!useCharacterCenter)
		{
			Vector3D vector3D = Vector3D.TransformNormal(Physics.Center, worldMatrix);
			translation += vector3D;
		}
		m_penetrationList.Clear();
		MyPhysics.GetPenetrationsShape((Physics.CharacterProxy != null) ? Physics.CharacterProxy.GetCollisionShape() : Physics.RigidBody.GetShape(), ref translation, ref rotation, m_penetrationList, 18);
		bool flag = false;
		foreach (HkBodyCollision penetration in m_penetrationList)
		{
			VRage.ModAPI.IMyEntity collisionEntity = penetration.GetCollisionEntity();
			if (ignoreEntity == collisionEntity)
			{
				continue;
			}
			if (collisionEntity != null)
			{
				if (collisionEntity.Physics == null)
				{
					MyLog.Default.WriteLine("CanPlaceCharacter found Entity with no physics: " + collisionEntity);
				}
				else if (!collisionEntity.Physics.IsPhantom)
				{
					flag = true;
					break;
				}
			}
			else if (checkCharacters)
			{
				flag = true;
				break;
			}
		}
		if (MySession.Static.VoxelMaps == null)
		{
			return true;
		}
		if (!flag)
		{
			BoundingSphereD sphere = new BoundingSphereD(worldMatrix.Translation, 0.75);
			flag = MySession.Static.VoxelMaps.GetOverlappingWithSphere(ref sphere) != null;
		}
		return !flag;
	}

	public MyCharacterMovementEnum GetCurrentMovementState()
	{
		return m_currentMovementState;
	}

	public MyCharacterMovementEnum GetPreviousMovementState()
	{
		return m_previousMovementState;
	}

	public MyCharacterMovementEnum GetNetworkMovementState()
	{
		return m_previousNetworkMovementState;
	}

	public void SetPreviousMovementState(MyCharacterMovementEnum previousMovementState)
	{
		m_previousMovementState = previousMovementState;
	}

	private void SetStandingLocalAABB()
	{
		float num = Definition.CharacterCollisionWidth / 2f;
		PositionComp.LocalAABB = new BoundingBox(-new Vector3(num, 0f, num), new Vector3(num, GetLocalAABBHeight(Definition, crouching: false), num));
	}

	private void SetCrouchingLocalAABB()
	{
		float num = Definition.CharacterCollisionWidth / 2f;
		PositionComp.LocalAABB = new BoundingBox(-new Vector3(num, 0f, num), new Vector3(num, GetLocalAABBHeight(Definition, crouching: true), num));
	}

	internal static float GetLocalAABBHeight(MyCharacterDefinition definition, bool crouching)
	{
		if (!crouching)
		{
			return definition.CharacterCollisionHeight;
		}
		return definition.CharacterCollisionHeight / 2f;
	}

	public void SetCurrentMovementState(MyCharacterMovementEnum state)
	{
		if (state == MyCharacterMovementEnum.Died)
		{
			Breath?.Close();
		}
		if (m_currentMovementState != state)
		{
			if (!CanSprint && state == MyCharacterMovementEnum.Sprinting)
			{
				state = MyCharacterMovementEnum.Running;
			}
			m_previousMovementState = m_currentMovementState;
			m_currentMovementState = state;
			UpdateCrouchState();
			if (OnMovementStateChanged != null)
			{
				OnMovementStateChanged(m_previousMovementState, m_currentMovementState);
			}
			if (MovementStateChanged != null)
			{
				MovementStateChanged(this, m_previousMovementState, m_currentMovementState);
			}
		}
	}

	private void UpdateCrouchState()
	{
		bool isCrouching = IsCrouching;
		bool flag = m_previousMovementState.GetMode() == 2;
		MyCharacterProxy characterProxy = Physics.CharacterProxy;
		if (characterProxy != null && characterProxy.IsCrouching != isCrouching)
		{
			characterProxy.SetShapeForCrouch(Physics.HavokWorld, isCrouching);
		}
		if (isCrouching != flag)
		{
			if (isCrouching)
			{
				SetCrouchingLocalAABB();
			}
			else
			{
				SetStandingLocalAABB();
			}
			if (characterProxy == null)
			{
				UpdateCharacterPhysics(forceUpdate: true);
			}
		}
	}

	private float GetMovementAcceleration(MyCharacterMovementEnum movement)
	{
		switch (movement)
		{
		case MyCharacterMovementEnum.Standing:
		case MyCharacterMovementEnum.Crouching:
			return MyPerGameSettings.CharacterMovement.WalkAcceleration;
		case MyCharacterMovementEnum.Walking:
		case MyCharacterMovementEnum.CrouchWalking:
		case MyCharacterMovementEnum.BackWalking:
		case MyCharacterMovementEnum.CrouchBackWalking:
		case MyCharacterMovementEnum.WalkingLeftFront:
		case MyCharacterMovementEnum.CrouchWalkingLeftFront:
		case MyCharacterMovementEnum.WalkingLeftBack:
		case MyCharacterMovementEnum.CrouchWalkingLeftBack:
		case MyCharacterMovementEnum.WalkingRightFront:
		case MyCharacterMovementEnum.CrouchWalkingRightFront:
		case MyCharacterMovementEnum.WalkingRightBack:
		case MyCharacterMovementEnum.CrouchWalkingRightBack:
		case MyCharacterMovementEnum.Running:
		case MyCharacterMovementEnum.Backrunning:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunningRightFront:
		case MyCharacterMovementEnum.RunningRightBack:
			return MyPerGameSettings.CharacterMovement.WalkAcceleration;
		case MyCharacterMovementEnum.Sprinting:
			return MyPerGameSettings.CharacterMovement.SprintAcceleration;
		case MyCharacterMovementEnum.Jump:
			return 0f;
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.CrouchStrafingLeft:
		case MyCharacterMovementEnum.RunStrafingLeft:
			return MyPerGameSettings.CharacterMovement.WalkAcceleration;
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.CrouchStrafingRight:
		case MyCharacterMovementEnum.RunStrafingRight:
			return MyPerGameSettings.CharacterMovement.WalkAcceleration;
		default:
			return 0f;
		}
	}

	private void SlowDownX()
	{
		if (Math.Abs(m_headMovementXOffset) > 0f)
		{
			m_headMovementXOffset += (float)Math.Sign(0f - m_headMovementXOffset) * m_headMovementStep;
			if (Math.Abs(m_headMovementXOffset) < m_headMovementStep)
			{
				m_headMovementXOffset = 0f;
			}
		}
	}

	private void SlowDownY()
	{
		if (Math.Abs(m_headMovementYOffset) > 0f)
		{
			m_headMovementYOffset += (float)Math.Sign(0f - m_headMovementYOffset) * m_headMovementStep;
			if (Math.Abs(m_headMovementYOffset) < m_headMovementStep)
			{
				m_headMovementYOffset = 0f;
			}
		}
	}

	private void AccelerateX(float sign)
	{
		m_headMovementXOffset += sign * m_headMovementStep;
		if (sign > 0f)
		{
			if (m_headMovementXOffset > m_maxHeadMovementOffset)
			{
				m_headMovementXOffset = m_maxHeadMovementOffset;
			}
		}
		else if (m_headMovementXOffset < 0f - m_maxHeadMovementOffset)
		{
			m_headMovementXOffset = 0f - m_maxHeadMovementOffset;
		}
	}

	private void AccelerateY(float sign)
	{
		m_headMovementYOffset += sign * m_headMovementStep;
		if (sign > 0f)
		{
			if (m_headMovementYOffset > m_maxHeadMovementOffset)
			{
				m_headMovementYOffset = m_maxHeadMovementOffset;
			}
		}
		else if (m_headMovementYOffset < 0f - m_maxHeadMovementOffset)
		{
			m_headMovementYOffset = 0f - m_maxHeadMovementOffset;
		}
	}

	private void UpdateHeadOffset()
	{
		switch (m_currentMovementState)
		{
		case (MyCharacterMovementEnum)67:
		case (MyCharacterMovementEnum)68:
		case (MyCharacterMovementEnum)69:
		case (MyCharacterMovementEnum)70:
		case (MyCharacterMovementEnum)71:
		case (MyCharacterMovementEnum)72:
		case (MyCharacterMovementEnum)73:
		case (MyCharacterMovementEnum)74:
		case (MyCharacterMovementEnum)75:
		case (MyCharacterMovementEnum)76:
		case (MyCharacterMovementEnum)77:
		case (MyCharacterMovementEnum)78:
		case (MyCharacterMovementEnum)79:
		case (MyCharacterMovementEnum)81:
		case MyCharacterMovementEnum.CrouchWalkingLeftFront:
			_ = 82;
			break;
		case (MyCharacterMovementEnum)83:
		case (MyCharacterMovementEnum)84:
		case (MyCharacterMovementEnum)85:
		case (MyCharacterMovementEnum)86:
		case (MyCharacterMovementEnum)87:
		case (MyCharacterMovementEnum)88:
		case (MyCharacterMovementEnum)89:
		case (MyCharacterMovementEnum)90:
		case (MyCharacterMovementEnum)91:
		case (MyCharacterMovementEnum)92:
		case (MyCharacterMovementEnum)93:
		case (MyCharacterMovementEnum)94:
		case (MyCharacterMovementEnum)95:
		case (MyCharacterMovementEnum)97:
		case MyCharacterMovementEnum.CrouchWalkingLeftBack:
			_ = 98;
			break;
		case (MyCharacterMovementEnum)131:
		case (MyCharacterMovementEnum)132:
		case (MyCharacterMovementEnum)133:
		case (MyCharacterMovementEnum)134:
		case (MyCharacterMovementEnum)135:
		case (MyCharacterMovementEnum)136:
		case (MyCharacterMovementEnum)137:
		case (MyCharacterMovementEnum)138:
		case (MyCharacterMovementEnum)139:
		case (MyCharacterMovementEnum)140:
		case (MyCharacterMovementEnum)141:
		case (MyCharacterMovementEnum)142:
		case (MyCharacterMovementEnum)143:
		case (MyCharacterMovementEnum)145:
		case MyCharacterMovementEnum.CrouchWalkingRightFront:
			_ = 146;
			break;
		case (MyCharacterMovementEnum)1089:
		case (MyCharacterMovementEnum)1090:
		case (MyCharacterMovementEnum)1091:
		case (MyCharacterMovementEnum)1092:
		case (MyCharacterMovementEnum)1093:
		case (MyCharacterMovementEnum)1094:
		case (MyCharacterMovementEnum)1095:
		case (MyCharacterMovementEnum)1096:
		case (MyCharacterMovementEnum)1097:
		case (MyCharacterMovementEnum)1098:
		case (MyCharacterMovementEnum)1099:
		case (MyCharacterMovementEnum)1100:
		case (MyCharacterMovementEnum)1101:
		case (MyCharacterMovementEnum)1102:
		case (MyCharacterMovementEnum)1103:
		case (MyCharacterMovementEnum)1105:
		case (MyCharacterMovementEnum)1106:
		case (MyCharacterMovementEnum)1107:
		case (MyCharacterMovementEnum)1108:
		case (MyCharacterMovementEnum)1109:
		case (MyCharacterMovementEnum)1110:
		case (MyCharacterMovementEnum)1111:
		case (MyCharacterMovementEnum)1112:
		case (MyCharacterMovementEnum)1113:
		case (MyCharacterMovementEnum)1114:
		case (MyCharacterMovementEnum)1115:
		case (MyCharacterMovementEnum)1116:
		case (MyCharacterMovementEnum)1117:
		case (MyCharacterMovementEnum)1118:
		case (MyCharacterMovementEnum)1119:
		case MyCharacterMovementEnum.RunningLeftBack:
			_ = 1120;
			break;
		case (MyCharacterMovementEnum)1121:
		case (MyCharacterMovementEnum)1122:
		case (MyCharacterMovementEnum)1123:
		case (MyCharacterMovementEnum)1124:
		case (MyCharacterMovementEnum)1125:
		case (MyCharacterMovementEnum)1126:
		case (MyCharacterMovementEnum)1127:
		case (MyCharacterMovementEnum)1128:
		case (MyCharacterMovementEnum)1129:
		case (MyCharacterMovementEnum)1130:
		case (MyCharacterMovementEnum)1131:
		case (MyCharacterMovementEnum)1132:
		case (MyCharacterMovementEnum)1133:
		case (MyCharacterMovementEnum)1134:
		case (MyCharacterMovementEnum)1135:
		case (MyCharacterMovementEnum)1136:
		case (MyCharacterMovementEnum)1137:
		case (MyCharacterMovementEnum)1138:
		case (MyCharacterMovementEnum)1139:
		case (MyCharacterMovementEnum)1140:
		case (MyCharacterMovementEnum)1141:
		case (MyCharacterMovementEnum)1142:
		case (MyCharacterMovementEnum)1143:
		case (MyCharacterMovementEnum)1144:
		case (MyCharacterMovementEnum)1145:
		case (MyCharacterMovementEnum)1146:
		case (MyCharacterMovementEnum)1147:
		case (MyCharacterMovementEnum)1148:
		case (MyCharacterMovementEnum)1149:
		case (MyCharacterMovementEnum)1150:
		case (MyCharacterMovementEnum)1151:
		case (MyCharacterMovementEnum)1153:
		case (MyCharacterMovementEnum)1154:
		case (MyCharacterMovementEnum)1155:
		case (MyCharacterMovementEnum)1156:
		case (MyCharacterMovementEnum)1157:
		case (MyCharacterMovementEnum)1158:
		case (MyCharacterMovementEnum)1159:
		case (MyCharacterMovementEnum)1160:
		case (MyCharacterMovementEnum)1161:
		case (MyCharacterMovementEnum)1162:
		case (MyCharacterMovementEnum)1163:
		case (MyCharacterMovementEnum)1164:
		case (MyCharacterMovementEnum)1165:
		case (MyCharacterMovementEnum)1166:
		case (MyCharacterMovementEnum)1167:
		case MyCharacterMovementEnum.RunningRightFront:
			_ = 1168;
			break;
		case MyCharacterMovementEnum.Standing:
		case MyCharacterMovementEnum.Crouching:
		case MyCharacterMovementEnum.Falling:
		case MyCharacterMovementEnum.Jump:
		case MyCharacterMovementEnum.RotatingLeft:
		case MyCharacterMovementEnum.CrouchRotatingLeft:
		case MyCharacterMovementEnum.RotatingRight:
		case MyCharacterMovementEnum.CrouchRotatingRight:
			SlowDownX();
			SlowDownY();
			break;
		case MyCharacterMovementEnum.Walking:
		case MyCharacterMovementEnum.CrouchWalking:
		case MyCharacterMovementEnum.Running:
		case MyCharacterMovementEnum.Sprinting:
			AccelerateX(-1f);
			SlowDownY();
			break;
		case MyCharacterMovementEnum.BackWalking:
		case MyCharacterMovementEnum.CrouchBackWalking:
		case MyCharacterMovementEnum.Backrunning:
			AccelerateX(1f);
			SlowDownY();
			break;
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.CrouchStrafingLeft:
		case MyCharacterMovementEnum.RunStrafingLeft:
			SlowDownX();
			AccelerateY(1f);
			break;
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.CrouchStrafingRight:
		case MyCharacterMovementEnum.RunStrafingRight:
			SlowDownX();
			AccelerateY(-1f);
			break;
		}
	}

	public static bool IsWalkingState(MyCharacterMovementEnum state)
	{
		switch (state)
		{
		case MyCharacterMovementEnum.Walking:
		case MyCharacterMovementEnum.CrouchWalking:
		case MyCharacterMovementEnum.BackWalking:
		case MyCharacterMovementEnum.CrouchBackWalking:
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.CrouchStrafingLeft:
		case MyCharacterMovementEnum.WalkingLeftFront:
		case MyCharacterMovementEnum.CrouchWalkingLeftFront:
		case MyCharacterMovementEnum.WalkingLeftBack:
		case MyCharacterMovementEnum.CrouchWalkingLeftBack:
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.CrouchStrafingRight:
		case MyCharacterMovementEnum.WalkingRightFront:
		case MyCharacterMovementEnum.CrouchWalkingRightFront:
		case MyCharacterMovementEnum.WalkingRightBack:
		case MyCharacterMovementEnum.CrouchWalkingRightBack:
		case MyCharacterMovementEnum.Running:
		case MyCharacterMovementEnum.Backrunning:
		case MyCharacterMovementEnum.RunStrafingLeft:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunStrafingRight:
		case MyCharacterMovementEnum.RunningRightFront:
		case MyCharacterMovementEnum.RunningRightBack:
		case MyCharacterMovementEnum.Sprinting:
			return true;
		default:
			return false;
		}
	}

	public static bool IsRunningState(MyCharacterMovementEnum state)
	{
		switch (state)
		{
		case MyCharacterMovementEnum.Running:
		case MyCharacterMovementEnum.Backrunning:
		case MyCharacterMovementEnum.RunStrafingLeft:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunStrafingRight:
		case MyCharacterMovementEnum.RunningRightFront:
		case MyCharacterMovementEnum.RunningRightBack:
		case MyCharacterMovementEnum.Sprinting:
			return true;
		default:
			return false;
		}
	}

	public float GetMovementMultiplierForMovementState(MyCharacterMovementEnum movementState)
	{
		float characterSpeed = GetCharacterSpeed();
		if (ZoomMode == MyZoomModeEnum.IronSight && m_handItemDefinition != null)
		{
			return m_handItemDefinition.AimingSpeedMultiplier * characterSpeed;
		}
		switch (movementState)
		{
		case MyCharacterMovementEnum.Flying:
		case MyCharacterMovementEnum.Running:
			return (m_handItemDefinition?.RunSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.Walking:
			return (m_handItemDefinition?.WalkSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.BackWalking:
		case MyCharacterMovementEnum.WalkingLeftBack:
		case MyCharacterMovementEnum.WalkingRightBack:
			return (m_handItemDefinition?.BackwalkSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.WalkingLeftFront:
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.WalkingRightFront:
			return (m_handItemDefinition?.WalkStrafingSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.Backrunning:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunningRightBack:
			return (m_handItemDefinition?.BackrunSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.RunStrafingLeft:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunStrafingRight:
		case MyCharacterMovementEnum.RunningRightFront:
			return (m_handItemDefinition?.RunStrafingSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.CrouchWalking:
			return (m_handItemDefinition?.CrouchWalkSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.CrouchStrafingLeft:
		case MyCharacterMovementEnum.CrouchWalkingLeftFront:
		case MyCharacterMovementEnum.CrouchStrafingRight:
		case MyCharacterMovementEnum.CrouchWalkingRightFront:
			return (m_handItemDefinition?.CrouchStrafingSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.CrouchBackWalking:
		case MyCharacterMovementEnum.CrouchWalkingLeftBack:
		case MyCharacterMovementEnum.CrouchWalkingRightBack:
			return (m_handItemDefinition?.CrouchBackwalkSpeedMultiplier ?? 1f) * characterSpeed;
		case MyCharacterMovementEnum.Sprinting:
			return (m_handItemDefinition?.SprintSpeedMultiplier ?? 1f) * characterSpeed;
		default:
			return 1f;
		}
	}

	private float GetCharacterSpeed()
	{
		float num = MySession.Static.Settings.CharacterSpeedMultiplier;
		if (MySession.Static.Settings.FoodConsumptionRate > 0f)
		{
			num += m_characterSpeedDebuff.Value;
		}
		return num * MovementSpeedMultiplier;
	}

	public void SetCharacterSpeedDebuff(float debuffValue)
	{
		m_characterSpeedDebuff.Value = debuffValue;
	}

	public void SwitchAnimation(MyCharacterMovementEnum movementState, bool checkState = true)
	{
		if ((!Sandbox.Engine.Platform.Game.IsDedicated || !MyPerGameSettings.DisableAnimationsOnDS) && (!checkState || m_currentMovementState != movementState))
		{
			if (!CanSprint && movementState == MyCharacterMovementEnum.Sprinting)
			{
				movementState = MyCharacterMovementEnum.Running;
			}
			bool flag = IsWalkingState(m_currentMovementState);
			bool flag2 = IsWalkingState(movementState);
			if (flag != flag2)
			{
				m_currentHandItemWalkingBlend = 0f;
			}
			switch (movementState)
			{
			case MyCharacterMovementEnum.Walking:
				PlayCharacterAnimation("Walk", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.1f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.BackWalking:
				PlayCharacterAnimation("WalkBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkingLeftBack:
				PlayCharacterAnimation("WalkLeftBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkingRightBack:
				PlayCharacterAnimation("WalkRightBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkStrafingLeft:
				PlayCharacterAnimation("StrafeLeft", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkStrafingRight:
				PlayCharacterAnimation("StrafeRight", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkingLeftFront:
				PlayCharacterAnimation("WalkLeftFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.WalkingRightFront:
				PlayCharacterAnimation("WalkRightFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Running:
				PlayCharacterAnimation("Run", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Backrunning:
				PlayCharacterAnimation("RunBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunningLeftBack:
				PlayCharacterAnimation("RunLeftBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunningRightBack:
				PlayCharacterAnimation("RunRightBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunStrafingLeft:
				PlayCharacterAnimation("RunLeft", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunStrafingRight:
				PlayCharacterAnimation("RunRight", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunningLeftFront:
				PlayCharacterAnimation("RunLeftFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RunningRightFront:
				PlayCharacterAnimation("RunRightFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchWalking:
				PlayCharacterAnimation("CrouchWalk", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchWalkingLeftFront:
				PlayCharacterAnimation("CrouchWalkLeftFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchWalkingRightFront:
				PlayCharacterAnimation("CrouchWalkRightFront", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchBackWalking:
				PlayCharacterAnimation("CrouchWalkBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchWalkingLeftBack:
				PlayCharacterAnimation("CrouchWalkLeftBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchWalkingRightBack:
				PlayCharacterAnimation("CrouchWalkRightBack", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchStrafingLeft:
				PlayCharacterAnimation("CrouchStrafeLeft", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchStrafingRight:
				PlayCharacterAnimation("CrouchStrafeRight", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Sprinting:
				PlayCharacterAnimation("Sprint", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.1f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Standing:
				PlayCharacterAnimation("Idle", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Crouching:
				PlayCharacterAnimation("CrouchIdle", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.1f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Flying:
				PlayCharacterAnimation("Jetpack", AdjustSafeAnimationEnd(MyBlendOption.Immediate), MyFrameOption.Loop, AdjustSafeAnimationBlend(0f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Jump:
				PlayCharacterAnimation("Jump", AdjustSafeAnimationEnd(MyBlendOption.Immediate), MyFrameOption.Default, AdjustSafeAnimationBlend(0f), 1.3f);
				break;
			case MyCharacterMovementEnum.Falling:
				PlayCharacterAnimation("FreeFall", AdjustSafeAnimationEnd(MyBlendOption.Immediate), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchRotatingLeft:
				PlayCharacterAnimation("CrouchLeftTurn", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.CrouchRotatingRight:
				PlayCharacterAnimation("CrouchRightTurn", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RotatingLeft:
				PlayCharacterAnimation("StandLeftTurn", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.RotatingRight:
				PlayCharacterAnimation("StandRightTurn", AdjustSafeAnimationEnd(MyBlendOption.WaitForPreviousEnd), MyFrameOption.Loop, AdjustSafeAnimationBlend(0.2f), GetMovementMultiplierForMovementState(movementState));
				break;
			case MyCharacterMovementEnum.Died:
				PlayCharacterAnimation("Died", AdjustSafeAnimationEnd(MyBlendOption.Immediate), MyFrameOption.Default, AdjustSafeAnimationBlend(0.5f), GetMovementMultiplierForMovementState(movementState));
				break;
			}
		}
	}

	private MyCharacterMovementEnum GetNewMovementState(ref Vector3 moveIndicator, ref Vector2 rotationIndicator, ref float acceleration, bool sprint, bool walk, bool canMove, bool movementFlagsChanged)
	{
		if (m_currentMovementState == MyCharacterMovementEnum.Died)
		{
			return MyCharacterMovementEnum.Died;
		}
		MyCharacterMovementEnum myCharacterMovementEnum = m_currentMovementState;
		if (Definition.UseOnlyWalking)
		{
			walk = true;
		}
		if (m_currentJumpTime > 0f)
		{
			return MyCharacterMovementEnum.Jump;
		}
		if (JetpackRunning)
		{
			return MyCharacterMovementEnum.Flying;
		}
		bool flag = true;
		bool flag2 = true;
		bool flag3 = true;
		bool flag4 = true;
		bool continuous = false;
		bool continuous2 = false;
		bool continuous3 = false;
		switch (m_currentMovementState)
		{
		case MyCharacterMovementEnum.Walking:
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.WalkingLeftFront:
		case MyCharacterMovementEnum.WalkingLeftBack:
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.WalkingRightFront:
		case MyCharacterMovementEnum.WalkingRightBack:
			continuous = true;
			break;
		case MyCharacterMovementEnum.Running:
		case MyCharacterMovementEnum.RunStrafingLeft:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunStrafingRight:
		case MyCharacterMovementEnum.RunningRightFront:
		case MyCharacterMovementEnum.RunningRightBack:
			continuous2 = true;
			break;
		case MyCharacterMovementEnum.Sprinting:
			continuous3 = true;
			break;
		case MyCharacterMovementEnum.Ladder:
		case MyCharacterMovementEnum.LadderUp:
		case MyCharacterMovementEnum.LadderDown:
		case MyCharacterMovementEnum.LadderOut:
			return myCharacterMovementEnum;
		}
		if (StatComp != null)
		{
			flag = StatComp.CanDoAction("Walk", out var message, continuous);
			flag2 = StatComp.CanDoAction("Run", out message, continuous2);
			flag3 = StatComp.CanDoAction("Sprint", out message, continuous3);
			if (MySession.Static != null && MySession.Static.LocalCharacter == this && message.Item1 == 4 && message.Item2.String.CompareTo("Stamina") == 0)
			{
				m_notEnoughStatNotification.SetTextFormatArguments(message.Item2);
				MyHud.Notifications.Add(m_notEnoughStatNotification);
			}
			flag4 = flag | flag2 | flag3;
		}
		bool flag5 = (moveIndicator.X != 0f || moveIndicator.Z != 0f) & canMove & flag4;
		bool flag6 = rotationIndicator.X != 0f || rotationIndicator.Y != 0f;
		if (flag5 | movementFlagsChanged)
		{
			if (sprint & flag3)
			{
				myCharacterMovementEnum = GetSprintState(ref moveIndicator);
			}
			else if (flag5)
			{
				if (walk & flag)
				{
					myCharacterMovementEnum = GetWalkingState(ref moveIndicator);
				}
				else
				{
					myCharacterMovementEnum = ((!flag2) ? GetWalkingState(ref moveIndicator) : GetRunningState(ref moveIndicator));
				}
			}
			else
			{
				myCharacterMovementEnum = GetIdleState();
			}
			acceleration = GetMovementAcceleration(myCharacterMovementEnum);
			m_currentDecceleration = 0f;
		}
		else if (flag6)
		{
			if (Math.Abs(rotationIndicator.Y) > 20f && (m_currentMovementState == MyCharacterMovementEnum.Standing || m_currentMovementState == MyCharacterMovementEnum.Crouching))
			{
				if (WantsCrouch)
				{
					myCharacterMovementEnum = ((!(rotationIndicator.Y > 0f)) ? MyCharacterMovementEnum.CrouchRotatingLeft : MyCharacterMovementEnum.CrouchRotatingRight);
				}
				else
				{
					myCharacterMovementEnum = ((!(rotationIndicator.Y > 0f)) ? MyCharacterMovementEnum.RotatingLeft : MyCharacterMovementEnum.RotatingRight);
				}
			}
		}
		else
		{
			switch (m_currentMovementState)
			{
			case MyCharacterMovementEnum.Walking:
			case MyCharacterMovementEnum.CrouchWalking:
			case MyCharacterMovementEnum.BackWalking:
			case MyCharacterMovementEnum.CrouchBackWalking:
			case MyCharacterMovementEnum.WalkStrafingLeft:
			case MyCharacterMovementEnum.CrouchStrafingLeft:
			case MyCharacterMovementEnum.WalkingLeftFront:
			case MyCharacterMovementEnum.CrouchWalkingLeftFront:
			case MyCharacterMovementEnum.WalkingLeftBack:
			case MyCharacterMovementEnum.CrouchWalkingLeftBack:
			case MyCharacterMovementEnum.WalkStrafingRight:
			case MyCharacterMovementEnum.CrouchStrafingRight:
			case MyCharacterMovementEnum.WalkingRightFront:
			case MyCharacterMovementEnum.CrouchWalkingRightFront:
			case MyCharacterMovementEnum.WalkingRightBack:
			case MyCharacterMovementEnum.CrouchWalkingRightBack:
			case MyCharacterMovementEnum.Running:
			case MyCharacterMovementEnum.Backrunning:
			case MyCharacterMovementEnum.RunStrafingLeft:
			case MyCharacterMovementEnum.RunningLeftFront:
			case MyCharacterMovementEnum.RunningLeftBack:
			case MyCharacterMovementEnum.RunStrafingRight:
			case MyCharacterMovementEnum.RunningRightFront:
			case MyCharacterMovementEnum.RunningRightBack:
				myCharacterMovementEnum = GetIdleState();
				m_currentDecceleration = MyPerGameSettings.CharacterMovement.WalkDecceleration;
				break;
			case MyCharacterMovementEnum.Sprinting:
				myCharacterMovementEnum = GetIdleState();
				m_currentDecceleration = MyPerGameSettings.CharacterMovement.SprintDecceleration;
				break;
			case MyCharacterMovementEnum.Standing:
				if (WantsCrouch)
				{
					myCharacterMovementEnum = GetIdleState();
				}
				m_currentDecceleration = MyPerGameSettings.CharacterMovement.WalkDecceleration;
				break;
			case MyCharacterMovementEnum.Crouching:
				if (!WantsCrouch)
				{
					myCharacterMovementEnum = GetIdleState();
				}
				m_currentDecceleration = MyPerGameSettings.CharacterMovement.WalkDecceleration;
				break;
			case MyCharacterMovementEnum.RotatingLeft:
			case MyCharacterMovementEnum.CrouchRotatingLeft:
			case MyCharacterMovementEnum.RotatingRight:
			case MyCharacterMovementEnum.CrouchRotatingRight:
				myCharacterMovementEnum = GetIdleState();
				m_currentDecceleration = MyPerGameSettings.CharacterMovement.WalkDecceleration;
				break;
			}
		}
		return myCharacterMovementEnum;
	}

	internal float LimitMaxSpeed(float currentSpeed, MyCharacterMovementEnum movementState)
	{
		float result = currentSpeed;
		float movementMultiplierForMovementState = GetMovementMultiplierForMovementState(movementState);
		switch (movementState)
		{
		case MyCharacterMovementEnum.Flying:
		case MyCharacterMovementEnum.Running:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxRunSpeed) * movementMultiplierForMovementState, Definition.MaxRunSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.Walking:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxWalkSpeed) * movementMultiplierForMovementState, Definition.MaxWalkSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.BackWalking:
		case MyCharacterMovementEnum.WalkingLeftBack:
		case MyCharacterMovementEnum.WalkingRightBack:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxWalkStrafingSpeed) * movementMultiplierForMovementState, Definition.MaxWalkStrafingSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.WalkStrafingLeft:
		case MyCharacterMovementEnum.WalkingLeftFront:
		case MyCharacterMovementEnum.WalkStrafingRight:
		case MyCharacterMovementEnum.WalkingRightFront:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxWalkStrafingSpeed) * movementMultiplierForMovementState, Definition.MaxWalkStrafingSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.Backrunning:
		case MyCharacterMovementEnum.RunningLeftBack:
		case MyCharacterMovementEnum.RunningRightBack:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxBackrunSpeed) * movementMultiplierForMovementState, Definition.MaxBackrunSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.RunStrafingLeft:
		case MyCharacterMovementEnum.RunningLeftFront:
		case MyCharacterMovementEnum.RunStrafingRight:
		case MyCharacterMovementEnum.RunningRightFront:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxRunStrafingSpeed) * movementMultiplierForMovementState, Definition.MaxRunStrafingSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.CrouchWalking:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxCrouchWalkSpeed) * movementMultiplierForMovementState, Definition.MaxCrouchWalkSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.CrouchStrafingLeft:
		case MyCharacterMovementEnum.CrouchWalkingLeftFront:
		case MyCharacterMovementEnum.CrouchStrafingRight:
		case MyCharacterMovementEnum.CrouchWalkingRightFront:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxCrouchStrafingSpeed) * movementMultiplierForMovementState, Definition.MaxCrouchStrafingSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.CrouchBackWalking:
		case MyCharacterMovementEnum.CrouchWalkingLeftBack:
		case MyCharacterMovementEnum.CrouchWalkingRightBack:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxCrouchBackwalkSpeed) * movementMultiplierForMovementState, Definition.MaxCrouchBackwalkSpeed * movementMultiplierForMovementState);
			break;
		case MyCharacterMovementEnum.Sprinting:
			result = MathHelper.Clamp(currentSpeed, (0f - Definition.MaxSprintSpeed) * movementMultiplierForMovementState, Definition.MaxSprintSpeed * movementMultiplierForMovementState);
			break;
		}
		return result;
	}

	private float AdjustSafeAnimationBlend(float idealBlend)
	{
		float result = 0f;
		if (m_currentAnimationChangeDelay > SAFE_DELAY_FOR_ANIMATION_BLEND)
		{
			result = idealBlend;
		}
		m_currentAnimationChangeDelay = 0f;
		return result;
	}

	private MyBlendOption AdjustSafeAnimationEnd(MyBlendOption idealEnd)
	{
		MyBlendOption result = MyBlendOption.Immediate;
		if (m_currentAnimationChangeDelay > SAFE_DELAY_FOR_ANIMATION_BLEND)
		{
			result = idealEnd;
		}
		return result;
	}

	private MyCharacterMovementEnum GetWalkingState(ref Vector3 moveIndicator)
	{
		double num = Math.Tan(MathHelper.ToRadians(23f));
		if ((double)Math.Abs(moveIndicator.X) < num * (double)Math.Abs(moveIndicator.Z))
		{
			if (moveIndicator.Z < 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.Walking;
				}
				return MyCharacterMovementEnum.CrouchWalking;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.BackWalking;
			}
			return MyCharacterMovementEnum.CrouchBackWalking;
		}
		if ((double)Math.Abs(moveIndicator.X) * num > (double)Math.Abs(moveIndicator.Z))
		{
			if (moveIndicator.X > 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.WalkStrafingRight;
				}
				return MyCharacterMovementEnum.CrouchStrafingRight;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.WalkStrafingLeft;
			}
			return MyCharacterMovementEnum.CrouchStrafingLeft;
		}
		if (moveIndicator.X > 0f)
		{
			if (moveIndicator.Z < 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.WalkingRightFront;
				}
				return MyCharacterMovementEnum.CrouchWalkingRightFront;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.WalkingRightBack;
			}
			return MyCharacterMovementEnum.CrouchWalkingRightBack;
		}
		if (moveIndicator.Z < 0f)
		{
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.WalkingLeftFront;
			}
			return MyCharacterMovementEnum.CrouchWalkingLeftFront;
		}
		if (!WantsCrouch)
		{
			return MyCharacterMovementEnum.WalkingLeftBack;
		}
		return MyCharacterMovementEnum.CrouchWalkingLeftBack;
	}

	private MyCharacterMovementEnum GetRunningState(ref Vector3 moveIndicator)
	{
		double num = Math.Tan(MathHelper.ToRadians(23f));
		if ((double)Math.Abs(moveIndicator.X) < num * (double)Math.Abs(moveIndicator.Z))
		{
			if (moveIndicator.Z < 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.Running;
				}
				return MyCharacterMovementEnum.CrouchWalking;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.Backrunning;
			}
			return MyCharacterMovementEnum.CrouchBackWalking;
		}
		if ((double)Math.Abs(moveIndicator.X) * num > (double)Math.Abs(moveIndicator.Z))
		{
			if (moveIndicator.X > 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.RunStrafingRight;
				}
				return MyCharacterMovementEnum.CrouchStrafingRight;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.RunStrafingLeft;
			}
			return MyCharacterMovementEnum.CrouchStrafingLeft;
		}
		if (moveIndicator.X > 0f)
		{
			if (moveIndicator.Z < 0f)
			{
				if (!WantsCrouch)
				{
					return MyCharacterMovementEnum.RunningRightFront;
				}
				return MyCharacterMovementEnum.CrouchWalkingRightFront;
			}
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.RunningRightBack;
			}
			return MyCharacterMovementEnum.CrouchWalkingRightBack;
		}
		if (moveIndicator.Z < 0f)
		{
			if (!WantsCrouch)
			{
				return MyCharacterMovementEnum.RunningLeftFront;
			}
			return MyCharacterMovementEnum.CrouchWalkingLeftFront;
		}
		if (!WantsCrouch)
		{
			return MyCharacterMovementEnum.RunningLeftBack;
		}
		return MyCharacterMovementEnum.CrouchWalkingLeftBack;
	}

	private MyCharacterMovementEnum GetSprintState(ref Vector3 moveIndicator)
	{
		if (Math.Abs(moveIndicator.X) < 0.1f && moveIndicator.Z < 0f && !IsShooting(MyShootActionEnum.PrimaryAction))
		{
			return MyCharacterMovementEnum.Sprinting;
		}
		return GetRunningState(ref moveIndicator);
	}

	private MyCharacterMovementEnum GetIdleState()
	{
		if (!WantsCrouch)
		{
			return MyCharacterMovementEnum.Standing;
		}
		return MyCharacterMovementEnum.Crouching;
	}

	private bool UpdateCapsuleBones()
	{
		if (m_characterBoneCapsulesReady)
		{
			return true;
		}
		if (m_bodyCapsuleInfo == null || m_bodyCapsuleInfo.Count == 0)
		{
			return false;
		}
		MyCharacterBone[] characterBones = AnimationController.CharacterBones;
		if (Physics.Ragdoll != null && Components.Has<MyCharacterRagdollComponent>())
		{
			MyCharacterRagdollComponent myCharacterRagdollComponent = Components.Get<MyCharacterRagdollComponent>();
			for (int i = 0; i < m_bodyCapsuleInfo.Count; i++)
			{
				MyBoneCapsuleInfo myBoneCapsuleInfo = m_bodyCapsuleInfo[i];
				if (characterBones == null || myBoneCapsuleInfo.Bone1 >= characterBones.Length || myBoneCapsuleInfo.Bone2 >= characterBones.Length)
				{
					continue;
				}
				HkRigidBody bodyBindedToBone = myCharacterRagdollComponent.RagdollMapper.GetBodyBindedToBone(characterBones[myBoneCapsuleInfo.Bone1]);
				MatrixD matrix = characterBones[myBoneCapsuleInfo.Bone1].AbsoluteTransform * WorldMatrix;
				HkShape shape = bodyBindedToBone.GetShape();
				m_bodyCapsules[i].P0 = matrix.Translation;
				m_bodyCapsules[i].P1 = (characterBones[myBoneCapsuleInfo.Bone2].AbsoluteTransform * WorldMatrix).Translation;
				Vector3 vector = m_bodyCapsules[i].P0 - m_bodyCapsules[i].P1;
				if (vector.LengthSquared() < 0.05f)
				{
					if (shape.ShapeType == HkShapeType.Capsule)
					{
						HkCapsuleShape hkCapsuleShape = (HkCapsuleShape)shape;
						m_bodyCapsules[i].P0 = Vector3.Transform(hkCapsuleShape.VertexA, matrix);
						m_bodyCapsules[i].P1 = Vector3.Transform(hkCapsuleShape.VertexB, matrix);
						m_bodyCapsules[i].Radius = hkCapsuleShape.Radius * 0.8f;
					}
					else
					{
						shape.GetLocalAABB(0.0001f, out var min, out var max);
						float num = Math.Max(Math.Max(max.X - min.X, max.Y - min.Y), max.Z - min.Z) * 0.5f;
						m_bodyCapsules[i].P0 = matrix.Translation + matrix.Left * num * 0.25;
						m_bodyCapsules[i].P1 = matrix.Translation + matrix.Left * num * 0.5;
						m_bodyCapsules[i].Radius = num * 0.25f;
					}
				}
				else if (myBoneCapsuleInfo.Radius != 0f)
				{
					m_bodyCapsules[i].Radius = myBoneCapsuleInfo.Radius;
				}
				else if (shape.ShapeType == HkShapeType.Capsule)
				{
					HkCapsuleShape hkCapsuleShape2 = (HkCapsuleShape)shape;
					m_bodyCapsules[i].Radius = hkCapsuleShape2.Radius;
				}
				else
				{
					m_bodyCapsules[i].Radius = vector.Length() * 0.28f;
				}
			}
		}
		else
		{
			for (int j = 0; j < m_bodyCapsuleInfo.Count; j++)
			{
				MyBoneCapsuleInfo myBoneCapsuleInfo2 = m_bodyCapsuleInfo[j];
				if (characterBones != null && myBoneCapsuleInfo2.Bone1 < characterBones.Length && myBoneCapsuleInfo2.Bone2 < characterBones.Length)
				{
					m_bodyCapsules[j].P0 = (characterBones[myBoneCapsuleInfo2.Bone1].AbsoluteTransform * WorldMatrix).Translation;
					m_bodyCapsules[j].P1 = (characterBones[myBoneCapsuleInfo2.Bone2].AbsoluteTransform * WorldMatrix).Translation;
					Vector3 vector2 = m_bodyCapsules[j].P0 - m_bodyCapsules[j].P1;
					if (myBoneCapsuleInfo2.Radius != 0f)
					{
						m_bodyCapsules[j].Radius = myBoneCapsuleInfo2.Radius;
					}
					else if (vector2.LengthSquared() < 0.05f)
					{
						m_bodyCapsules[j].P1 = m_bodyCapsules[j].P0 + (characterBones[myBoneCapsuleInfo2.Bone1].AbsoluteTransform * WorldMatrix).Left * 0.10000000149011612;
						m_bodyCapsules[j].Radius = 0.1f;
					}
					else
					{
						m_bodyCapsules[j].Radius = vector2.Length() * 0.3f;
					}
				}
			}
		}
		m_characterBoneCapsulesReady = true;
		return true;
	}

	private void CalculateHandIK(int upperarmIndex, int forearmIndex, int palmIndex, ref MatrixD targetTransform)
	{
		MyCharacterBone[] characterBones = AnimationController.CharacterBones;
		MatrixD worldMatrixNormalizedInv = PositionComp.WorldMatrixNormalizedInv;
		Matrix finalTransform = targetTransform * worldMatrixNormalizedInv;
		_ = finalTransform.Translation;
		if (MyDebugDrawSettings.ENABLE_DEBUG_DRAW && MyDebugDrawSettings.DEBUG_DRAW_CHARACTER_IK_IKSOLVERS)
		{
			MyRenderProxy.DebugDrawText3D(targetTransform.Translation, "Hand target transform", Color.Purple, 1f, depthRead: false);
			MyRenderProxy.DebugDrawSphere(targetTransform.Translation, 0.03f, Color.Purple, 1f, depthRead: false);
			MyRenderProxy.DebugDrawAxis(targetTransform, 0.03f, depthRead: false);
		}
		if (characterBones.IsValidIndex(upperarmIndex) && characterBones.IsValidIndex(forearmIndex) && characterBones.IsValidIndex(palmIndex))
		{
			MatrixD worldMatrix = PositionComp.WorldMatrixRef;
			MyInverseKinematics.SolveTwoJointsIkCCD(characterBones, upperarmIndex, forearmIndex, palmIndex, ref finalTransform, ref worldMatrix, characterBones[palmIndex]);
		}
	}

	public void GetNetState(out MyCharacterClientState state)
	{
		state.HeadX = HeadLocalXAngle;
		state.HeadY = HeadLocalYAngle;
		state.MovementState = GetCurrentMovementState();
		state.MovementFlags = MovementFlags;
		bool flag = JetpackComp != null;
		state.Jetpack = flag && JetpackComp.TurnedOn;
		state.Dampeners = flag && JetpackComp.DampenersTurnedOn;
		state.TargetFromCamera = TargetFromCamera;
		state.MoveIndicator = MoveIndicator;
		Quaternion rotation = Quaternion.CreateFromRotationMatrix(Entity.WorldMatrix);
		state.Rotation = rotation;
		state.CharacterState = m_currentCharacterState;
		ref Vector3 supportNormal = ref state.SupportNormal;
		Vector3 vector;
		if (IsOnLadder)
		{
			vector = GetLadderIncrementToBase();
		}
		else
		{
			vector = ((Physics != null && Physics.CharacterProxy != null) ? Physics.CharacterProxy.SupportNormal : Vector3.Zero);
		}
		supportNormal = vector;
		state.MovementSpeed = m_currentSpeed;
		state.MovementDirection = m_currentMovementDirection;
		state.IsOnLadder = IsOnLadder;
		state.Valid = true;
	}

	public void SetNetState(ref MyCharacterClientState state)
	{
		if (IsDead || (UsingEntity != null && !IsOnLadder) || Closed)
		{
			return;
		}
		bool flag = ControllerInfo.IsLocallyControlled();
		if (Sync.IsServer || !flag)
		{
			if ((state.MovementState == MyCharacterMovementEnum.LadderUp || state.MovementState == MyCharacterMovementEnum.LadderOut) && GetCurrentMovementState() == MyCharacterMovementEnum.Ladder && state.IsOnLadder)
			{
				state.MoveIndicator.Z = -1f;
			}
			if (state.MovementState == MyCharacterMovementEnum.LadderDown && GetCurrentMovementState() == MyCharacterMovementEnum.Ladder && state.IsOnLadder)
			{
				state.MoveIndicator.Z = 1f;
			}
			SetHeadLocalXAngle(state.HeadX);
			SetHeadLocalYAngle(state.HeadY);
			MyCharacterJetpackComponent jetpackComp = JetpackComp;
			if (jetpackComp != null && !IsOnLadder)
			{
				if (state.Jetpack != JetpackComp.TurnedOn)
				{
					jetpackComp.TurnOnJetpack(state.Jetpack, fromInit: true);
				}
				if (state.Dampeners != JetpackComp.DampenersTurnedOn)
				{
					jetpackComp.EnableDampeners(state.Dampeners);
				}
			}
			if (GetCurrentMovementState() != state.MovementState && state.MovementState == MyCharacterMovementEnum.LadderOut)
			{
				TriggerCharacterAnimationEvent("LadderOut", sync: false);
			}
			if ((IsOnLadder && state.IsOnLadder) || (!IsOnLadder && !state.IsOnLadder))
			{
				CacheMove(ref state.MoveIndicator, ref state.Rotation);
				if (IsOnLadder)
				{
					SetLadderIncrementToBaseServer(state.SupportNormal);
				}
			}
			MovementFlags = state.MovementFlags | (MovementFlags & MyCharacterMovementFlags.Jump);
			if (!IsOnLadder && !WantsJump)
			{
				SetCurrentMovementState(state.MovementState);
			}
		}
		if (Sync.IsServer)
		{
			TargetFromCamera = state.TargetFromCamera;
		}
		if (!Sync.IsServer && (!IsClientPredicted || !flag))
		{
			if (m_previousMovementState == MyCharacterMovementEnum.Jump && state.CharacterState == HkCharacterStateType.HK_CHARACTER_ON_GROUND)
			{
				StopFalling();
			}
			m_currentSpeed = state.MovementSpeed;
			m_currentMovementDirection = state.MovementDirection;
			OnCharacterStateChanged(state.CharacterState);
			if (!IsOnLadder)
			{
				Physics.SupportNormal = state.SupportNormal;
			}
		}
	}

	public void UpdateMovementAndFlags(MyCharacterMovementEnum movementState, MyCharacterMovementFlags flags)
	{
		if (m_currentMovementState != movementState && Physics != null)
		{
			m_movementFlags = flags;
			SwitchAnimation(movementState);
			SetCurrentMovementState(movementState);
		}
	}

	private void SwitchToWeaponSuccess(MyDefinitionId? weapon, uint? inventoryItemId, long weaponEntityId)
	{
		if (!Closed)
		{
			if (!IsDead)
			{
				SwitchToWeaponInternal(weapon, updateSync: false, inventoryItemId, weaponEntityId);
			}
			if (OnWeaponChanged != null)
			{
				OnWeaponChanged(this, null);
			}
		}
	}

	private Vector3D DynamicEffectiveRangeStart(MatrixD? headMatrix = null)
	{
		MatrixD matrixD = headMatrix ?? GetHeadMatrix(includeY: true);
		if (IsCrouching)
		{
			_ = ref PositionComp.WorldMatrixRef;
			return WorldMatrix.Translation + WorldMatrix.Up * Definition.CrouchHeadServerOffset;
		}
		return matrixD.Translation;
	}

	private void UpdateDynamicRange()
	{
		if (Sync.IsServer && MyFakes.ENABLE_DYNAMIC_EFFECTIVE_RANGE && !m_parallelDynamicRangeRunning)
		{
			MatrixD headMatrix = GetHeadMatrix(includeY: true);
			Vector3D zero = Vector3D.Zero;
			zero = DynamicEffectiveRangeStart(headMatrix);
			Vector3D vector3D = (JetpackRunning ? PositionComp.WorldMatrixRef.Forward : headMatrix.Forward);
			Vector3D to = zero + vector3D * DYNAMIC_RANGE_MAX_DISTANCE;
			m_parallelDynamicRangeRunning = true;
			m_dynamicRangeStart = zero;
			m_hitList.Clear();
			MyPhysics.CastRayParallel(ref zero, ref to, m_hitList, 18, OnHitRaycastDynamicRange);
		}
	}

	private void OnHitRaycastDynamicRange(List<MyPhysics.HitInfo> hitInfos)
	{
		MySandboxGame.Static.Invoke(() =>
		{
			ProcessHitDynamicRange(hitInfos);
			m_parallelDynamicRangeRunning = false;
		}, "Dynamic Range");
	}

	private bool ProcessHitDynamicRange(List<MyPhysics.HitInfo> hitInfos)
	{
		if (MarkedForClose)
		{
			return false;
		}
		if (hitInfos.Count > 0)
		{
			foreach (MyPhysics.HitInfo hitInfo in hitInfos)
			{
				if (hitInfo.HkHitInfo.GetHitEntity() as MyEntity != this)
				{
					Vector3D vector3D = DynamicEffectiveRangeStart();
					Vector3D vector3D2 = hitInfo.Position - m_dynamicRangeStart;
					Vector3D hitPosition = vector3D + vector3D2 - PositionComp.GetPosition();
					m_dynamicRangeDistance.Value = new MyDynamicRangePair
					{
						Distance = (float)vector3D2.Normalize(),
						HitPosition = hitPosition
					};
					return true;
				}
			}
		}
		m_dynamicRangeDistance.Value = new MyDynamicRangePair
		{
			Distance = -1f,
			HitPosition = Vector3D.Zero
		};
		return true;
	}

	private void UpdateCharacterMarkers()
	{
		if (!m_parallelEnemyIndicatorRunning && ControllerInfo != null && ControllerInfo.Controller != null)
		{
			m_parallelEnemyIndicatorRunning = true;
			Vector3D position = MySector.MainCamera.Position;
			float enemyTargetIndicatorDistance = MySession.Static.Settings.EnemyTargetIndicatorDistance;
			Vector3D aimedPointFromCamera = GetAimedPointFromCamera();
			Vector3D vector3D = Vector3.Normalize(aimedPointFromCamera - position);
			Vector3D vector3D2 = position + vector3D * enemyTargetIndicatorDistance;
			Vector3D from = position;
			if (!MySession.Static.CameraController.IsInFirstPersonView)
			{
				double num = Vector3D.Distance(MySession.Static.ControlledEntity.Entity.PositionComp.GetPosition(), MySector.MainCamera.Position);
				from = position + vector3D * num;
			}
			vector3D = Vector3D.Normalize(aimedPointFromCamera - from);
			vector3D2 = from + vector3D * enemyTargetIndicatorDistance;
			MyPhysics.CastRayParallel(ref from, ref vector3D2, 18, OnHitRaycastEnemyIndicator);
		}
	}

	private void ProcessHitsEnemyIndicator(List<MyPhysics.HitInfo> infos)
	{
		MySandboxGame.Static.Invoke(() =>
		{
			using (m_enemyIndicatorHitInfos.GetClearToken())
			{
				foreach (MyPhysics.HitInfo info in infos)
				{
					if (ProcessHitEnemyIndicator(info))
					{
						break;
					}
				}
			}
			m_parallelEnemyIndicatorRunning = false;
		}, "Enemy Indicator");
	}

	private bool ProcessHitEnemyIndicator(MyPhysics.HitInfo hitInfo)
	{
		if (MyGuiScreenHudSpace.Static == null)
		{
			return false;
		}
		if (hitInfo.HkHitInfo.GetHitEntity() is MyCharacter myCharacter && MySession.Static.ControlledEntity != myCharacter)
		{
			long controllingIdentityId = ControllerInfo.ControllingIdentityId;
			long playerIdentityId = myCharacter.GetPlayerIdentityId();
			MySession.Static.Players.TryGetPlayerId(playerIdentityId, out var result);
			MyPlayer playerById = MySession.Static.Players.GetPlayerById(result);
			if (playerById == null || playerById.IsWildlifeAgent)
			{
				return false;
			}
			MyRelationsBetweenPlayers relationPlayerPlayer = MyIDModule.GetRelationPlayerPlayer(controllingIdentityId, playerIdentityId);
			MyGuiScreenHudSpace.Static.AddPlayerMarker(myCharacter, relationPlayerPlayer, isAlwaysVisible: false);
			return true;
		}
		return false;
	}

	private void OnHitRaycastEnemyIndicator(MyPhysics.HitInfo? hitInfo)
	{
		if (hitInfo.HasValue)
		{
			MySandboxGame.Static.Invoke(() =>
			{
				ProcessHitEnemyIndicator(hitInfo.Value);
				m_parallelEnemyIndicatorRunning = false;
			}, "Enemy Indicator");
		}
		else
		{
			m_parallelEnemyIndicatorRunning = false;
		}
	}

	public void RemoveNotification(ref MyHudNotification notification)
	{
		if (notification != null)
		{
			MyHud.Notifications.Remove(notification);
			notification = null;
		}
	}

	private void RemoveNotifications()
	{
		RemoveNotification(ref m_pickupObjectNotification);
		RemoveNotification(ref m_respawnNotification);
	}

	private void OnControlAcquired(MyEntityController controller)
	{
		MyPlayer player = controller.Player;
		m_idModule.Owner = player.Identity.IdentityId;
		SetPlayer(controller.Player);
		if (MyMultiplayer.Static != null && Sync.IsServer)
		{
			IsPersistenceCharacter = true;
		}
		if (player.IsLocalPlayer)
		{
			if (player == MySession.Static.LocalHumanPlayer)
			{
				MyHighlightSystem highlightSystem = MySession.Static.GetComponent<MyHighlightSystem>();
				if (highlightSystem != null)
				{
					Render.RenderObjectIDs.ForEach((uint id) =>
					{
						highlightSystem.AddHighlightOverlappingModel(id);
					});
					m_resolveHighlightOverlap = false;
				}
				MyHud.SetHudDefinition(Definition.HUD);
				MyHud.HideAll();
				MyHud.Crosshair.ResetToDefault();
				MyHud.Crosshair.Recenter();
				if (MyGuiScreenGamePlay.Static != null)
				{
					MySession.Static.CameraAttachedToChanged += Static_CameraAttachedToChanged;
				}
				if (MySession.Static.CameraController is MyEntity && !MySession.Static.GetComponent<MySessionComponentCutscenes>().IsCutsceneRunning)
				{
					MySession.Static.SetCameraController(IsInFirstPersonView ? MyCameraControllerEnum.Entity : MyCameraControllerEnum.ThirdPersonSpectator, this);
				}
				MyHud.GravityIndicator.Entity = this;
				MyHud.GravityIndicator.Show(null);
				MyHud.OreMarkers.Visible = true;
				MyHud.LargeTurretTargets.Visible = true;
				if (MySession.Static.IsScenario)
				{
					MyHud.ScenarioInfo.Show(null);
				}
			}
			MyCharacterJetpackComponent jetpackComp = JetpackComp;
			jetpackComp?.TurnOnJetpack(jetpackComp.TurnedOn);
			m_suitBattery.OwnedByLocalPlayer = true;
			DisplayName = player.Identity.DisplayPlatformName;
		}
		else
		{
			DisplayName = player.Identity.DisplayPlatformName;
			UpdateHudMarker();
		}
		if (StatComp != null && StatComp.Health != null && StatComp.Health.Value <= 0f)
		{
			m_dieAfterSimulation = true;
			return;
		}
		if (m_currentWeapon != null)
		{
			m_currentWeapon.OnControlAcquired(this);
		}
		UpdateCharacterPhysics();
		if (this == MySession.Static.ControlledEntity && MyToolbarComponent.CharacterToolbar != null)
		{
			MyToolbarComponent.CharacterToolbar.ItemChanged -= Toolbar_ItemChanged;
			MyToolbarComponent.CharacterToolbar.ItemChanged += Toolbar_ItemChanged;
		}
	}

	private void UpdateHudMarker()
	{
		if (!MyFakes.ENABLE_RADIO_HUD)
		{
			MyHud.LocationMarkers.RegisterMarker(this, new MyHudEntityParams
			{
				FlagsEnum = MyHudIndicatorFlagsEnum.SHOW_TEXT,
				Text = new StringBuilder(GetIdentity().DisplayPlatformName),
				ShouldDraw = MyHud.CheckShowPlayerNamesOnHud
			});
		}
	}

	public StringBuilder UpdateCustomNameWithFaction()
	{
		CustomNameWithFaction.Clear();
		MyIdentity identity = GetIdentity();
		if (identity == null)
		{
			CustomNameWithFaction.Append(DisplayName);
		}
		else
		{
			IMyFaction myFaction = MySession.Static.Factions.TryGetPlayerFaction(identity.IdentityId);
			if (myFaction != null)
			{
				CustomNameWithFaction.Append(myFaction.Tag);
				CustomNameWithFaction.Append('.');
			}
			CustomNameWithFaction.Append(identity.DisplayPlatformName);
		}
		return CustomNameWithFaction;
	}

	internal void ClearShapeContactPoints()
	{
		m_shapeContactPoints.Clear();
	}

	public override List<MyHudEntityParams> GetHudParams(bool allowBlink)
	{
		UpdateCustomNameWithFaction();
		m_hudParams.Clear();
		if (MySession.Static.LocalHumanPlayer == null)
		{
			return m_hudParams;
		}
		m_hudParams.Add(new MyHudEntityParams
		{
			FlagsEnum = MyHudIndicatorFlagsEnum.SHOW_TEXT,
			Text = CustomNameWithFaction,
			ShouldDraw = MyHud.CheckShowPlayerNamesOnHud,
			Owner = GetPlayerIdentityId(),
			Share = MyOwnershipShareModeEnum.Faction,
			Entity = this
		});
		return m_hudParams;
	}

	private void OnControlReleased(MyEntityController controller)
	{
		if (!Closed)
		{
			Static_CameraAttachedToChanged(null, null);
		}
		if (MySession.Static.LocalHumanPlayer == controller.Player)
		{
			MyHud.SelectedObjectHighlight.RemoveHighlight();
			RemoveNotifications();
			if (MyGuiScreenGamePlay.Static != null)
			{
				MySession.Static.CameraAttachedToChanged -= Static_CameraAttachedToChanged;
			}
			MyHud.GravityIndicator.Hide();
			MyHud.LargeTurretTargets.Visible = false;
			MyHud.OreMarkers.Visible = false;
			if (MyGuiScreenGamePlay.ActiveGameplayScreen != null)
			{
				MyGuiScreenGamePlay.ActiveGameplayScreen.CloseScreen();
			}
			MyCubeBuilder.Static.Deactivate();
			if (!Closed)
			{
				RadioReceiver.Clear();
				ResetMovement();
				m_suitBattery.OwnedByLocalPlayer = false;
			}
		}
		else if (!MyFakes.ENABLE_RADIO_HUD)
		{
			MyHud.LocationMarkers.UnregisterMarker(this);
		}
		MyToolbarComponent.CharacterToolbar.ItemChanged -= Toolbar_ItemChanged;
		if (!Closed)
		{
			SoundComp.StopStateSound();
		}
	}

	private void Static_CameraAttachedToChanged(IMyCameraController oldController, IMyCameraController newController)
	{
		if (!Closed)
		{
			if (oldController != newController && MySession.Static.ControlledEntity == this && newController != this)
			{
				ResetMovement();
				EndShootAll();
			}
			UpdateNearFlag();
			if ((Render.NearFlag || MySector.MainCamera == null) && oldController != newController)
			{
				ResetHeadRotation();
			}
		}
	}

	public void ResetHeadRotation()
	{
		if (m_actualUpdateFrame != 0)
		{
			m_headLocalYAngle = 0f;
			m_headLocalXAngle = 0f;
		}
	}

	internal void UpdateNearFlag()
	{
		bool flag = ControllerInfo.IsLocallyControlled() && MySession.Static.CameraController == this && (m_isInFirstPerson || ForceFirstPersonCamera) && !IsOnLadder;
		flag &= CurrentMovementState != MyCharacterMovementEnum.Sitting;
		if (m_currentWeapon != null)
		{
			((MyEntity)m_currentWeapon).Render.NearFlag = flag;
		}
		if (m_leftHandItem != null)
		{
			m_leftHandItem.Render.NearFlag = flag;
		}
		Render.NearFlag = flag;
		m_bobQueue.Clear();
	}

	private void WorldPositionChanged(object source)
	{
		if (RadioBroadcaster != null)
		{
			RadioBroadcaster.MoveBroadcaster();
		}
		Render.UpdateLightPosition();
		if (OriginalSpawnPoint.HasValue && GetPlayerId(out var playerId) && MySession.Static.Players.TryGetPlayerById(playerId, out var player) && player.IsLocalPlayer && player.MaxDistanceFromSpawn < (PositionComp.GetPosition() - OriginalSpawnPoint.Value).Length())
		{
			player.MaxDistanceFromSpawn = (PositionComp.GetPosition() - OriginalSpawnPoint.Value).Length();
		}
	}

	private void OnCharacterStateChanged(HkCharacterStateType newState)
	{
		if (m_currentCharacterState == newState)
		{
			return;
		}
		if (m_currentMovementState != MyCharacterMovementEnum.Died)
		{
			if (!JetpackRunning && !IsOnLadder)
			{
				if ((m_currentJumpTime <= 0f && newState == HkCharacterStateType.HK_CHARACTER_IN_AIR) || newState == (HkCharacterStateType)5)
				{
					StartFalling();
				}
				else if (m_isFalling)
				{
					StopFalling();
				}
			}
			if (JetpackRunning)
			{
				m_currentJumpTime = 0f;
				ResetSupportDistanceAndFriction();
			}
		}
		m_currentCharacterState = newState;
	}

	internal void StartFalling()
	{
		if (!JetpackRunning && m_currentMovementState != MyCharacterMovementEnum.Died && m_currentMovementState != MyCharacterMovementEnum.Sitting)
		{
			if (m_currentCharacterState == HkCharacterStateType.HK_CHARACTER_JUMPING)
			{
				m_currentFallingTime = -1f;
			}
			else
			{
				m_currentFallingTime = 0f;
				m_currentJumpTime = 0f;
				ResetSupportDistanceAndFriction();
			}
			m_isFalling = true;
			m_crouchAfterFall = WantsCrouch;
			WantsCrouch = false;
			SetCurrentMovementState(MyCharacterMovementEnum.Falling);
		}
	}

	internal void StopFalling()
	{
		if (m_currentMovementState != MyCharacterMovementEnum.Died)
		{
			MyCharacterJetpackComponent jetpackComp = JetpackComp;
			if (m_isFalling && (jetpackComp == null || !jetpackComp.TurnedOn || !jetpackComp.IsPowered))
			{
				SoundComp.PlayFallSound();
			}
			if (m_isFalling)
			{
				m_forceStandingFootprints = true;
				m_movementsFlagsChanged = true;
			}
			m_isFalling = false;
			m_isFallingAnimationPlayed = false;
			m_currentFallingTime = 0f;
			m_currentJumpTime = 0f;
			ResetSupportDistanceAndFriction();
			CanJump = true;
			WantsCrouch = m_crouchAfterFall;
			m_crouchAfterFall = false;
		}
	}

	public override void UpdateBeforeSimulationParallel()
	{
		base.UpdateBeforeSimulationParallel();
		if (MySession.Static != null)
		{
			AnimationController.UpdateTransformations();
			UpdatePredictionFlag();
			m_previousMovementFlags = m_movementFlags;
			m_previousNetworkMovementState = GetCurrentMovementState();
			UpdateZeroMovement();
			m_moveAndRotateCalled = false;
			m_actualUpdateFrame++;
			UpdateFirstPerson();
			UpdateLightPower();
			m_currentAnimationChangeDelay += 1f / 60f;
			UpdateComponentsBeforeSimulation(parallel: true);
			if (m_canPlayImpact > 0f)
			{
				m_canPlayImpact -= 1f / 60f;
			}
		}
	}

	public override void UpdateBeforeSimulation()
	{
		base.UpdateBeforeSimulation();
		if (RadioBroadcaster != null)
		{
			if (RadioBroadcaster.WantsToBeEnabled && m_suitBattery != null)
			{
				RadioBroadcaster.Enabled = m_suitBattery.ResourceSource.CurrentOutput > 0f;
			}
			else
			{
				RadioBroadcaster.Enabled = false;
			}
		}
		if (Sync.IsServer && !IsDead && !MySession.IsInsideWorld(PositionComp.GetPosition()) && MySession.Static.SurvivalMode)
		{
			DoDamage(1000f, MyDamageType.OutOfBounds, updateSync: true, EntityId);
		}
		UpdateComponentsBeforeSimulation(parallel: false);
		if (m_resolveHighlightOverlap)
		{
			if (ControllerInfo.IsLocallyControlled() && !(Parent is MyCockpit))
			{
				MyHighlightSystem highlightSystem = MySession.Static.GetComponent<MyHighlightSystem>();
				if (highlightSystem != null)
				{
					Render.RenderObjectIDs.ForEach((uint id) =>
					{
						highlightSystem.AddHighlightOverlappingModel(id);
					});
				}
			}
			m_resolveHighlightOverlap = false;
		}
		if (MySessionComponentReplay.Static.IsEntityBeingReplayed(EntityId, out var perFrameData))
		{
			if (perFrameData.SwitchWeaponData.HasValue)
			{
				SwitchToWeaponInternal(perFrameData.SwitchWeaponData.Value.WeaponDefinition, updateSync: false, perFrameData.SwitchWeaponData.Value.InventoryItemId, perFrameData.SwitchWeaponData.Value.WeaponEntityId);
			}
			if (perFrameData.ShootData.HasValue)
			{
				if (perFrameData.ShootData.Value.Begin)
				{
					BeginShoot((MyShootActionEnum)perFrameData.ShootData.Value.ShootAction);
				}
				else
				{
					EndShoot((MyShootActionEnum)perFrameData.ShootData.Value.ShootAction);
				}
			}
			if (perFrameData.AnimationData.HasValue)
			{
				TriggerCharacterAnimationEvent(perFrameData.AnimationData.Value.Animation, sync: false);
				if (!string.IsNullOrEmpty(perFrameData.AnimationData.Value.Animation2))
				{
					TriggerCharacterAnimationEvent(perFrameData.AnimationData.Value.Animation2, sync: false);
				}
			}
			if (perFrameData.ControlSwitchesData.HasValue)
			{
				if (perFrameData.ControlSwitchesData.Value.SwitchDamping)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchDamping();
				}
				if (perFrameData.ControlSwitchesData.Value.SwitchHelmet)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchHelmet();
				}
				if (perFrameData.ControlSwitchesData.Value.SwitchLandingGears)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchLandingGears();
				}
				if (perFrameData.ControlSwitchesData.Value.SwitchLights)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchLights();
				}
				if (perFrameData.ControlSwitchesData.Value.SwitchReactors)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchReactors();
				}
				if (perFrameData.ControlSwitchesData.Value.SwitchThrusts)
				{
					((VRage.Game.ModAPI.Interfaces.IMyControllableEntity)this).SwitchThrusts();
				}
			}
			if (perFrameData.UseData.HasValue)
			{
				if (perFrameData.UseData.Value.Use)
				{
					Use();
				}
				else if (perFrameData.UseData.Value.UseContinues)
				{
					UseContinues();
				}
				else if (perFrameData.UseData.Value.UseFinished)
				{
					UseFinished();
				}
			}
		}
		ShowFactionMemberNames();
	}

	private void ShowFactionMemberNames()
	{
		if (m_arePlayerMarkersSet || !MySession.Static.Settings.EnableFactionPlayerNames || MyGuiScreenHudSpace.Static == null || MySession.Static.LocalHumanPlayer == null)
		{
			return;
		}
		m_arePlayerMarkersSet = true;
		long playerIdentityId = GetPlayerIdentityId();
		MySession.Static.Players.TryGetPlayerId(playerIdentityId, out var result);
		MyPlayer playerById = MySession.Static.Players.GetPlayerById(result);
		if (playerById == null || playerById.IsWildlifeAgent)
		{
			return;
		}
		IMyFaction myFaction = MySession.Static.Factions.TryGetPlayerFaction(MySession.Static.LocalPlayerId);
		if (myFaction == null)
		{
			return;
		}
		if (playerIdentityId == MySession.Static.LocalPlayerId)
		{
			foreach (long key in myFaction.Members.Keys)
			{
				if (key != MySession.Static.LocalPlayerId)
				{
					MyIdentity myIdentity = MySession.Static.Players.TryGetIdentity(key);
					if (myIdentity.Character != null && !myIdentity.Character.IsDead)
					{
						MyGuiScreenHudSpace.Static.AddPlayerMarker(myIdentity.Character, MyRelationsBetweenPlayers.Allies, isAlwaysVisible: true);
					}
				}
			}
			return;
		}
		IMyFaction myFaction2 = MySession.Static.Factions.TryGetPlayerFaction(playerIdentityId);
		if (myFaction2 != null && myFaction2 == myFaction)
		{
			MyGuiScreenHudSpace.Static.AddPlayerMarker(this, MyRelationsBetweenPlayers.Allies, isAlwaysVisible: true);
		}
	}

	public override void UpdateAfterSimulationParallel()
	{
		base.UpdateAfterSimulationParallel();
		if ((!Sandbox.Engine.Platform.Game.IsDedicated || !MyPerGameSettings.DisableAnimationsOnDS) && !IsDead)
		{
			UpdateShake();
		}
		if (JetpackRunning)
		{
			JetpackComp.ClearMovement();
		}
		if (!Sandbox.Engine.Platform.Game.IsDedicated || !MyPerGameSettings.DisableAnimationsOnDS)
		{
			MyCharacterRagdollComponent myCharacterRagdollComponent = Components.Get<MyCharacterRagdollComponent>();
			if (myCharacterRagdollComponent != null)
			{
				myCharacterRagdollComponent.Distance = m_cameraDistance;
			}
			Render.UpdateLightPosition();
			UpdateBobQueue();
		}
		else if (m_currentWeapon != null && WeaponPosition != null)
		{
			WeaponPosition.Update();
		}
		UpdateComponentsAfterSimulation(parallel: true);
		m_characterBoneCapsulesReady = false;
		if (Physics != null)
		{
			m_previousLinearVelocity = Physics.LinearVelocity;
		}
		m_previousPosition = WorldMatrix.Translation;
	}

	public override void UpdateAfterSimulation()
	{
		base.UpdateAfterSimulation();
		LIGHT_PARAMETERS_CHANGED = false;
		UpdateHeadAndWeapon();
		UpdateDying();
		if (IsDead || (!IsClientPredicted && !Sync.IsServer && MySession.Static.TopMostControlledEntity == this))
		{
			UpdatePhysicalMovement();
		}
		if (!IsDead && !Sync.IsDedicated)
		{
			UpdateFallAndSpine();
		}
		if (m_needsUpdateBoots)
		{
			UpdateBootsStateAndEmmisivity();
		}
		UpdateCharacterStateChange();
		UpdateRespawnAndLooting();
		UpdateShooting();
		UpdateComponentsAfterSimulation(parallel: false);
		if (Physics != null && Physics.CharacterProxy == null)
		{
			Render.UpdateWalkParticles();
		}
		if (MySession.Static.ControlledEntity == this)
		{
			UpdateCharacterMarkers();
		}
		if (Sync.IsServer)
		{
			UpdateDynamicRange();
		}
		if (MySession.Static.LocalCharacter == this && m_currentWeapon != null && m_currentWeapon.CanReload())
		{
			MyInput.Static.SetEnabledOnControl(MyControlsSpace.RELOAD, enabled: true);
			if (MyControllerHelper.IsControl(ControlContext, MyControlsSpace.RELOAD))
			{
				if (Sync.IsServer)
				{
					m_currentWeapon.Reload();
				}
				else
				{
					MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ReloadServer);
				}
				PlayReloadAnimation();
			}
		}
		else
		{
			MyInput.Static.SetEnabledOnControl(MyControlsSpace.RELOAD, enabled: false);
		}
		if (ShouldPositionMagazine)
		{
			RealignMagazineWithHand();
		}
	}

	public void ActivateSnapFromComponent(long targetId)
	{
		if (ControllerInfo?.Controller?.Player != null)
		{
			MyMultiplayer.RaiseEvent(this, (MyCharacter x) => x.ActivateSnap, targetId, new EndpointId(ControllerInfo.Controller.Player.Id.SteamId));
		}
	}

	[Event(null, 419)]
	[Reliable]
	[Client]
	public void ActivateSnap(long targetId)
	{
		AimAssistComponent?.SetSnapTarget(targetId);
	}

	public Vector3D GetAimAssistSnapPoint()
	{
		MyCharacterBone chestBone = GetChestBone();
		if (chestBone != null)
		{
			return (chestBone.AbsoluteTransform * WorldMatrix).Translation;
		}
		return PositionComp.WorldAABB.Center;
	}

	public void PlayReloadAnimation(bool forceAnimation = false)
	{
		bool sync = this == MySession.Static.LocalCharacter;
		TriggerCharacterAnimationEvent("reload_weapon", sync);
		if (m_currentWeapon == null || (!forceAnimation && !m_currentWeapon.CanReload()))
		{
			return;
		}
		float num = m_currentWeapon.GetReloadDuration();
		if (num == 0f)
		{
			num = 1f;
		}
		List<MyAnimationTreeNode> keyedAnimationTracks = AnimationController.GetKeyedAnimationTracks(TRACK_KEY_RELOAD);
		if (keyedAnimationTracks != null && keyedAnimationTracks.Count > 0)
		{
			foreach (MyAnimationTreeNode item in keyedAnimationTracks)
			{
				if (item is MyAnimationTreeNodeTrack myAnimationTreeNodeTrack)
				{
					float num2 = (float)myAnimationTreeNodeTrack.GetClipDuration();
					myAnimationTreeNodeTrack.Speed = num2 / num;
				}
			}
		}
		m_currentWeapon.PlayReloadSound();
	}

	[Event(null, 467)]
	[Reliable]
	[Server]
	public void ReloadServer()
	{
		ulong controlSteamId = ControlSteamId;
		if (controlSteamId != 0 && controlSteamId == MyEventContext.Current.Sender.Value && m_currentWeapon != null && m_currentWeapon.CanReload())
		{
			m_currentWeapon.Reload();
		}
	}

	private void ResetMagazinePosition()
	{
		if (m_currentWeapon != null && m_currentWeapon is MyAutomaticRifleGun myAutomaticRifleGun)
		{
			myAutomaticRifleGun.ResetMagazinePosition();
		}
	}

	private void RealignMagazineWithHand()
	{
		if (m_currentWeapon != null && m_currentWeapon is MyAutomaticRifleGun myAutomaticRifleGun)
		{
			MyCharacterBone leftHandBone = GetLeftHandBone();
			if (leftHandBone != null)
			{
				MatrixD magazinePosition = leftHandBone.AbsoluteTransform * WorldMatrix;
				myAutomaticRifleGun.SetMagazinePosition(magazinePosition);
			}
		}
	}

	internal void RegisterCharacterComponent(MyCharacterComponent component)
	{
		if (component != null)
		{
			m_characterComponents.Add(component);
		}
	}

	internal void UnregisterCharacterComponent(MyCharacterComponent component)
	{
		if (component != null)
		{
			m_characterComponents.Remove(component);
		}
	}

	internal void EnableCharacterComponentsUpdateBefore()
	{
		m_characterComponentsNeedUpdateBefore = true;
	}

	internal void EnableCharacterComponentsUpdateBeforeParallel()
	{
		m_characterComponentsNeedUpdateBeforeParallel = true;
	}

	private void UpdateComponentsBeforeSimulation(bool parallel)
	{
		if (parallel)
		{
			if (!m_characterComponentsNeedUpdateBeforeParallel)
			{
				return;
			}
		}
		else if (!m_characterComponentsNeedUpdateBefore)
		{
			return;
		}
		bool flag = false;
		foreach (MyCharacterComponent characterComponent in m_characterComponents)
		{
			if (parallel && characterComponent.NeedsUpdateBeforeSimulationParallel)
			{
				characterComponent.UpdateBeforeSimulationParallel();
				flag = true;
			}
			else if (!parallel && characterComponent.NeedsUpdateBeforeSimulation)
			{
				characterComponent.UpdateBeforeSimulation();
				flag = true;
			}
		}
		if (parallel)
		{
			m_characterComponentsNeedUpdateBeforeParallel = flag;
		}
		else
		{
			m_characterComponentsNeedUpdateBefore = flag;
		}
	}

	private void UpdateComponentsAfterSimulation(bool parallel)
	{
		foreach (MyCharacterComponent characterComponent in m_characterComponents)
		{
			if (parallel && characterComponent.NeedsUpdateAfterSimulationParallel)
			{
				characterComponent.UpdateAfterSimulationParallel();
			}
			else if (!parallel && characterComponent.NeedsUpdateAfterSimulation)
			{
				characterComponent.UpdateAfterSimulation();
			}
		}
	}

	private void UpdateComponentsBeforeSimulation100()
	{
		foreach (MyCharacterComponent characterComponent in m_characterComponents)
		{
			if (characterComponent.NeedsUpdateBeforeSimulation100)
			{
				characterComponent.UpdateBeforeSimulation100();
			}
		}
	}

	private void SimulateComponents()
	{
		foreach (MyCharacterComponent characterComponent in m_characterComponents)
		{
			if (characterComponent.NeedsUpdateSimulation)
			{
				characterComponent.Simulate();
			}
		}
	}

	private void UpdateComponentsAfterSimulation10()
	{
		foreach (MyCharacterComponent characterComponent in m_characterComponents)
		{
			if (characterComponent.NeedsUpdateAfterSimulation10)
			{
				characterComponent.UpdateAfterSimulation10();
			}
		}
	}

	private void InitAnimations()
	{
		m_animationSpeedFilterCursor = 0;
		for (int i = 0; i < m_animationSpeedFilter.Length; i++)
		{
			m_animationSpeedFilter[i] = Vector3.Zero;
		}
		foreach (KeyValuePair<string, string[]> boneSet in m_characterDefinition.BoneSets)
		{
			AddAnimationPlayer(boneSet.Key, boneSet.Value);
		}
		SetBoneLODs(m_characterDefinition.BoneLODs);
		AnimationController.FindBone(m_characterDefinition.HeadBone, out m_headBoneIndex);
		AnimationController.FindBone(m_characterDefinition.Camera3rdBone, out m_camera3rdBoneIndex);
		if (m_camera3rdBoneIndex == -1)
		{
			m_camera3rdBoneIndex = m_headBoneIndex;
		}
		AnimationController.FindBone(m_characterDefinition.LeftHandIKStartBone, out m_leftHandIKStartBone);
		AnimationController.FindBone(m_characterDefinition.LeftHandIKEndBone, out m_leftHandIKEndBone);
		AnimationController.FindBone(m_characterDefinition.RightHandIKStartBone, out m_rightHandIKStartBone);
		AnimationController.FindBone(m_characterDefinition.RightHandIKEndBone, out m_rightHandIKEndBone);
		AnimationController.FindBone(m_characterDefinition.LeftUpperarmBone, out m_leftUpperarmBone);
		AnimationController.FindBone(m_characterDefinition.LeftForearmBone, out m_leftForearmBone);
		AnimationController.FindBone(m_characterDefinition.RightUpperarmBone, out m_rightUpperarmBone);
		AnimationController.FindBone(m_characterDefinition.RightForearmBone, out m_rightForearmBone);
		AnimationController.FindBone(m_characterDefinition.WeaponBone, out m_weaponBone);
		AnimationController.FindBone(m_characterDefinition.LeftHandItemBone, out m_leftHandItemBone);
		AnimationController.FindBone(m_characterDefinition.RighHandItemBone, out m_rightHandItemBone);
		AnimationController.FindBone(m_characterDefinition.SpineBone, out m_spineBone);
		AnimationController.Variables.GetValue(MyAnimationVariableStorageHints.StrIdSpeedLt, out m_walkRunSpeed);
		AnimationController.Variables.GetValue(MyAnimationVariableStorageHints.StrIdSpeedUt, out m_runSprintSpeed);
		AnimationController.FindBone(MAGAZINE_DUMMY_BONE_NAME, out m_magazineDummyBone);
		AnimationController.FindBone(CHEST_DUMMY_BONE_NAME, out m_chestDummyBone);
		UpdateAnimation(0f);
	}

	protected override void CalculateTransforms(float distance)
	{
		base.CalculateTransforms(distance);
		if (IsOnLadder)
		{
			m_wasOnLadder = 100;
		}
		else if (m_wasOnLadder > 0)
		{
			m_wasOnLadder--;
		}
		if (Entity.InScene && m_wasOnLadder == 0 && MySession.Static.HighSimulationQuality)
		{
			AnimationController.UpdateInverseKinematics();
		}
	}

	private void UpdateHeadAndWeapon()
	{
		bool flag = IsInFirstPersonView && MySession.Static.CameraController == this;
		Vector3 vector = Vector3.Zero;
		if (((m_headBoneIndex >= 0 && AnimationController.CharacterBones != null) & flag) && MySession.Static.CameraController == this && !IsBot && !IsOnLadder)
		{
			vector = AnimationController.CharacterBones[m_headBoneIndex].AbsoluteTransform.Translation;
			vector.Y = 0f;
			MyCharacterBone.TranslateAllBones(AnimationController.CharacterBones, -vector);
		}
		if (m_leftHandItem != null)
		{
			UpdateLeftHandItemPosition();
		}
		if (m_currentWeapon != null && WeaponPosition != null && m_handItemDefinition != null)
		{
			WeaponPosition.Update();
			bool flag2 = m_currentWeapon.IsReloading != m_isReloadingPrevious;
			bool flag3 = ShouldPositionMagazine != m_shouldPositionHandPrevious;
			m_isReloadingPrevious = m_currentWeapon.IsReloading;
			m_shouldPositionHandPrevious = ShouldPositionMagazine;
			if (flag2 && m_currentWeapon.IsReloading)
			{
				m_reloadHandSimulationState = false;
			}
			if (flag3 && !ShouldPositionMagazine)
			{
				m_reloadHandSimulationState = true;
			}
			if (!Sync.IsDedicated || MyFakes.ENABLE_HAND_ANIMATIONS_CALCULATION_ON_DS)
			{
				UpdateHandBones(vector);
			}
		}
	}

	private void UpdateHandBones(Vector3 headHorizontalTranslation)
	{
		bool flag = (IsInFirstPersonView && MySession.Static.CameraController == this) || ForceFirstPersonCamera;
		bool flag2 = false;
		bool num = (flag ? m_handItemDefinition.SimulateLeftHandFps : m_handItemDefinition.SimulateLeftHand) & m_reloadHandSimulationState;
		bool flag3 = (flag ? m_handItemDefinition.SimulateRightHandFps : m_handItemDefinition.SimulateRightHand);
		if (num && m_leftHandIKStartBone != -1 && m_leftHandIKEndBone != -1)
		{
			MatrixD targetTransform = (MatrixD)m_handItemDefinition.LeftHand * ((MyEntity)m_currentWeapon).WorldMatrix;
			CalculateHandIK(m_leftHandIKStartBone, m_leftForearmBone, m_leftHandIKEndBone, ref targetTransform);
			flag2 = true;
		}
		if (m_rightHandIKStartBone != -1 && m_rightHandIKEndBone != -1 && !IsSitting)
		{
			if (flag3)
			{
				MatrixD targetTransform2 = (MatrixD)m_handItemDefinition.RightHand * ((MyEntity)m_currentWeapon).WorldMatrix;
				CalculateHandIK(m_rightHandIKStartBone, m_rightForearmBone, m_rightHandIKEndBone, ref targetTransform2);
			}
			else if ((m_handItemDefinition.SimulateRightHand && !m_handItemDefinition.SimulateRightHandFps) & flag)
			{
				Matrix absoluteMatrix = AnimationController.CharacterBones[SpineBoneIndex].GetAbsoluteRigTransform();
				absoluteMatrix.Translation -= 2f * headHorizontalTranslation;
				AnimationController.CharacterBones[m_rightHandIKEndBone].SetCompleteBindTransform();
				AnimationController.CharacterBones[m_rightForearmBone].SetCompleteBindTransform();
				AnimationController.CharacterBones[m_rightHandIKStartBone].SetCompleteTransformFromAbsoluteMatrix(ref absoluteMatrix, onlyRotation: false);
			}
			flag2 = true;
		}
		if (flag2)
		{
			AnimationController.UpdateTransformations();
		}
	}

	public MyCharacterBone GetLeftHandBone()
	{
		if (m_magazineDummyBone < 0 || m_magazineDummyBone >= AnimationController.CharacterBones.Length)
		{
			return null;
		}
		return AnimationController.CharacterBones[m_magazineDummyBone];
	}

	public MyCharacterBone GetChestBone()
	{
		if (m_chestDummyBone < 0 || m_chestDummyBone >= AnimationController.CharacterBones.Length)
		{
			return null;
		}
		return AnimationController.CharacterBones[m_chestDummyBone];
	}

	public override void UpdateControl(float distance)
	{
		base.UpdateControl(distance);
		if (distance < MyFakes.ANIMATION_UPDATE_DISTANCE && !Sandbox.Engine.Platform.Game.IsDedicated && UseNewAnimationSystem)
		{
			UpdateAnimationNewSystem();
		}
	}

	public override void UpdateAnimation(float distance)
	{
		if (Sandbox.Engine.Platform.Game.IsDedicated && MyPerGameSettings.DisableAnimationsOnDS)
		{
			return;
		}
		if (distance < MyFakes.ANIMATION_UPDATE_DISTANCE)
		{
			base.UpdateAnimation(distance);
			if (TryGetAnimationPlayer("LeftHand", out var player) && player.GetState() == MyAnimationPlayerBlendPair.AnimationBlendState.Stopped && m_leftHandItem != null && !UseNewAnimationSystem)
			{
				m_leftHandItem.Close();
				m_leftHandItem = null;
			}
			Render.UpdateThrustMatrices(BoneAbsoluteTransforms);
			if (m_resetWeaponAnimationState)
			{
				m_resetWeaponAnimationState = false;
			}
		}
		else
		{
			WeaponPosition.Update();
		}
	}

	private void GetSpeeds(out float localSpeedX, out float localSpeedY, out float localSpeedZ, out float speed, out Vector3 localSpeedWorldRot)
	{
		Vector3 vector = Physics.LinearVelocity * Vector3.TransformNormal(m_currentMovementDirection, WorldMatrix);
		Vector3 vector2 = vector;
		Vector3 vector3 = vector2;
		MyCharacterProxy characterProxy = Physics.CharacterProxy;
		if (Sync.IsServer || MyFakes.MULTIPLAYER_CLIENT_SIMULATE_CONTROLLED_CHARACTER)
		{
			if (characterProxy != null)
			{
				vector = Physics.LinearVelocityLocal;
				Vector3 groundVelocity = characterProxy.GroundVelocity;
				Vector3 interpolatedVelocity = characterProxy.CharacterRigidBody.InterpolatedVelocity;
				vector2 = ((!((interpolatedVelocity - groundVelocity).LengthSquared() < (vector - groundVelocity).LengthSquared())) ? vector : interpolatedVelocity);
				vector3 = vector2 - groundVelocity;
				if (GetCurrentMovementState() == MyCharacterMovementEnum.Standing)
				{
					float num = characterProxy.Up.Dot(vector3);
					if (num < 0f)
					{
						vector3 -= characterProxy.Up * num;
					}
				}
			}
			else
			{
				vector3 = Physics.LinearVelocityLocal;
			}
		}
		localSpeedWorldRot = FilterLocalSpeed(vector3);
		MatrixD worldMatrixRef = PositionComp.WorldMatrixRef;
		localSpeedX = localSpeedWorldRot.Dot(worldMatrixRef.Right);
		localSpeedY = localSpeedWorldRot.Dot(worldMatrixRef.Up);
		localSpeedZ = localSpeedWorldRot.Dot(worldMatrixRef.Forward);
		speed = (float)Math.Sqrt(localSpeedX * localSpeedX + localSpeedZ * localSpeedZ);
	}

	private void UpdateAnimationNewSystem()
	{
		IMyVariableStorage<float> variables = AnimationController.Variables;
		MyCharacterMovementEnum currentMovementState = GetCurrentMovementState();
		if (Physics != null)
		{
			GetSpeeds(out var localSpeedX, out var localSpeedY, out var localSpeedZ, out var speed, out var localSpeedWorldRot);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeed, speed);
			float num = GetCharacterSpeed() * MyFakes.CHARACTER_ANIMATION_SPEED;
			AnimationController.MainLayerAnimationSpeed = num;
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedLt, m_walkRunSpeed * num);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedUt, m_runSprintSpeed * num);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedX, localSpeedX);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedY, localSpeedY);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedZ, localSpeedZ);
			float num2;
			for (num2 = ((localSpeedWorldRot.LengthSquared() > 0.0025000002f) ? ((float)((0.0 - Math.Atan2(localSpeedZ, localSpeedX)) * 180.0 / Math.PI) + 90f) : 0f); num2 < 0f; num2 += 360f)
			{
			}
			variables.SetValue(MyAnimationVariableStorageHints.StrIdSpeedAngle, num2);
			if (Physics.CharacterProxy != null)
			{
				Vector3 axis = Vector3.Zero;
				if (Sync.IsServer)
				{
					axis = Physics.CharacterProxy.GroundAngularVelocity;
				}
				else
				{
					using (MyUtils.ReuseCollection(ref m_supportingEntities))
					{
						int num3 = 0;
						Physics.CharacterProxy.GetSupportingEntities(m_supportingEntities);
						foreach (MyEntity supportingEntity in m_supportingEntities)
						{
							MyPhysicsComponentBase physics = supportingEntity.Physics;
							if (physics != null)
							{
								num3++;
								axis += physics.AngularVelocityLocal;
							}
						}
						if (num3 != 0)
						{
							axis /= (float)num3;
						}
					}
				}
				m_lastRotation *= Quaternion.CreateFromAxisAngle(axis, 1f / 60f);
			}
			Quaternion rotation = GetRotation();
			float newValue = (Quaternion.Inverse(rotation) * m_lastRotation).Y / 0.0012999999f * 180f / (float)Math.PI;
			variables.SetValue(MyAnimationVariableStorageHints.StrIdTurningSpeed, newValue);
			m_lastRotation = rotation;
			if (OxygenComponent != null)
			{
				variables.SetValue(MyAnimationVariableStorageHints.StrIdHelmetOpen, OxygenComponent.HelmetEnabled ? 0f : 1f);
			}
			if (Parent is MyCockpit || IsOnLadder)
			{
				variables.SetValue(MyAnimationVariableStorageHints.StrIdLean, 0f);
			}
			else
			{
				variables.SetValue(MyAnimationVariableStorageHints.StrIdLean, IsBotControlled() ? m_botLeaning : m_animLeaning.Value);
			}
		}
		bool flag = MySession.Static.CameraController == this;
		bool flag2 = (m_isInFirstPerson || ForceFirstPersonCamera) & flag;
		if (JetpackComp != null)
		{
			variables.SetValue(MyAnimationVariableStorageHints.StrIdFlying, JetpackComp.Running ? 1f : 0f);
		}
		variables.SetValue(MyAnimationVariableStorageHints.StrIdFlying, (currentMovementState == MyCharacterMovementEnum.Flying) ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdFalling, (IsFalling || currentMovementState == MyCharacterMovementEnum.Falling) ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdCrouch, (WantsCrouch && !WantsSprint) ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdSitting, (currentMovementState == MyCharacterMovementEnum.Sitting) ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdJumping, (currentMovementState == MyCharacterMovementEnum.Jump) ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdFirstPerson, flag2 ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdForcedFirstPerson, ForceFirstPersonCamera ? 1f : 0f);
		variables.SetValue(MyAnimationVariableStorageHints.StrIdHoldingTool, (m_currentWeapon != null) ? 1f : 0f);
		if (WeaponPosition != null)
		{
			variables.SetValue(MyAnimationVariableStorageHints.StrIdShooting, (m_currentWeapon != null && WeaponPosition.IsShooting && !WeaponPosition.ShouldSupressShootAnimation) ? 1f : 0f);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdIronsight, WeaponPosition.IsInIronSight ? 1f : 0f);
		}
		else
		{
			variables.SetValue(MyAnimationVariableStorageHints.StrIdShooting, 0f);
			variables.SetValue(MyAnimationVariableStorageHints.StrIdIronsight, 0f);
		}
		variables.SetValue(MyAnimationVariableStorageHints.StrIdLadder, IsOnLadder ? 1f : 0f);
	}

	private Vector3 FilterLocalSpeed(Vector3 localSpeedWorldRotUnfiltered)
	{
		return localSpeedWorldRotUnfiltered;
	}

	protected override void OnAnimationPlay(MyAnimationDefinition animDefinition, MyAnimationCommand command, ref string bonesArea, ref MyFrameOption frameOption, ref bool useFirstPersonVersion)
	{
		MyCharacterMovementEnum currentMovementState = GetCurrentMovementState();
		if (currentMovementState != MyCharacterMovementEnum.Standing && currentMovementState != MyCharacterMovementEnum.RotatingLeft && currentMovementState != MyCharacterMovementEnum.RotatingRight && command.ExcludeLegsWhenMoving)
		{
			bonesArea = TopBody;
			frameOption = ((frameOption != MyFrameOption.JustFirstFrame) ? MyFrameOption.PlayOnce : frameOption);
		}
		useFirstPersonVersion = IsInFirstPersonView;
		if (animDefinition.AllowWithWeapon)
		{
			m_resetWeaponAnimationState = true;
		}
	}

	internal void StopUpperAnimation(float blendTime)
	{
		PlayerStop("Head", blendTime);
		PlayerStop("Spine", blendTime);
		PlayerStop("LeftHand", blendTime);
		PlayerStop("RightHand", blendTime);
	}

	private void StopFingersAnimation(float blendTime)
	{
		PlayerStop("LeftFingers", blendTime);
		PlayerStop("RightFingers", blendTime);
	}

	public override void AddCommand(MyAnimationCommand command, bool sync = false)
	{
		if (!UseNewAnimationSystem)
		{
			base.AddCommand(command, sync);
			if (sync)
			{
				SendAnimationCommand(ref command);
			}
		}
	}

	public void SetSpineAdditionalRotation(Quaternion rotation, Quaternion rotationForClients, bool updateSync = true)
	{
		if (!string.IsNullOrEmpty(Definition.SpineBone) && GetAdditionalRotation(Definition.SpineBone) != rotation)
		{
			m_additionalRotations[Definition.SpineBone] = rotation;
		}
	}

	public void SetHeadAdditionalRotation(Quaternion rotation, bool updateSync = true)
	{
		if (!string.IsNullOrEmpty(Definition.HeadBone) && GetAdditionalRotation(Definition.HeadBone) != rotation)
		{
			m_additionalRotations[Definition.HeadBone] = rotation;
		}
	}

	public void SetHandAdditionalRotation(Quaternion rotation, bool updateSync = true)
	{
		if (!string.IsNullOrEmpty(Definition.LeftForearmBone) && GetAdditionalRotation(Definition.LeftForearmBone) != rotation)
		{
			m_additionalRotations[Definition.LeftForearmBone] = rotation;
			m_additionalRotations[Definition.RightForearmBone] = Quaternion.Inverse(rotation);
		}
	}

	public void SetUpperHandAdditionalRotation(Quaternion rotation, bool updateSync = true)
	{
		if (!string.IsNullOrEmpty(Definition.LeftUpperarmBone) && GetAdditionalRotation(Definition.LeftUpperarmBone) != rotation)
		{
			m_additionalRotations[Definition.LeftUpperarmBone] = rotation;
			m_additionalRotations[Definition.RightUpperarmBone] = Quaternion.Inverse(rotation);
		}
	}

	public bool HasAnimation(string animationName)
	{
		return Definition.AnimationNameToSubtypeName.ContainsKey(animationName);
	}

	public void DisableAnimationCommands()
	{
		m_animationCommandsEnabled = false;
	}

	public void EnableAnimationCommands()
	{
		m_animationCommandsEnabled = true;
	}

	public void TriggerCharacterAnimationEvent(string eventName, bool sync)
	{
		if (UseNewAnimationSystem && !string.IsNullOrEmpty(eventName))
		{
			if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
			{
				PerFrameData data = new PerFrameData
				{
					AnimationData = new AnimationData
					{
						Animation = eventName
					}
				};
				MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data);
			}
			if (sync)
			{
				SendAnimationEvent(eventName);
			}
			else
			{
				AnimationController.TriggerAction(MyStringId.GetOrCompute(eventName));
			}
		}
	}

	public void TriggerCharacterAnimationEvent(string eventName, bool sync, string[] layers)
	{
		if (UseNewAnimationSystem && !string.IsNullOrEmpty(eventName) && !IsDead)
		{
			if (MySessionComponentReplay.Static.IsEntityBeingRecorded(EntityId))
			{
				PerFrameData data = new PerFrameData
				{
					AnimationData = new AnimationData
					{
						Animation = eventName
					}
				};
				MySessionComponentReplay.Static.ProvideEntityRecordData(EntityId, data);
			}
			if (sync)
			{
				SendAnimationEvent(eventName, layers);
			}
			else
			{
				AnimationController.TriggerAction(MyStringId.GetOrCompute(eventName), layers);
			}
		}
	}

	public void PlayCharacterAnimation(string animationName, MyBlendOption blendOption, MyFrameOption frameOption, float blendTime, float timeScale = 1f, bool sync = false, string influenceArea = null, bool excludeLegsWhenMoving = false)
	{
		if (UseNewAnimationSystem)
		{
			return;
		}
		bool flag = Sandbox.Engine.Platform.Game.IsDedicated && MyPerGameSettings.DisableAnimationsOnDS;
		if ((!flag || sync) && m_animationCommandsEnabled && animationName != null)
		{
			string value = null;
			if (!m_characterDefinition.AnimationNameToSubtypeName.TryGetValue(animationName, out value))
			{
				value = animationName;
			}
			MyAnimationCommand command = new MyAnimationCommand
			{
				AnimationSubtypeName = value,
				PlaybackCommand = MyPlaybackCommand.Play,
				BlendOption = blendOption,
				FrameOption = frameOption,
				BlendTime = blendTime,
				TimeScale = timeScale,
				Area = influenceArea,
				ExcludeLegsWhenMoving = excludeLegsWhenMoving
			};
			if (sync)
			{
				SendAnimationCommand(ref command);
			}
			else if (!flag)
			{
				AddCommand(command, sync);
			}
		}
	}

	public void StopUpperCharacterAnimation(float blendTime)
	{
		if (!UseNewAnimationSystem)
		{
			AddCommand(new MyAnimationCommand
			{
				AnimationSubtypeName = null,
				PlaybackCommand = MyPlaybackCommand.Stop,
				Area = TopBody,
				BlendTime = blendTime,
				TimeScale = 1f
			});
		}
	}

	public void StopLowerCharacterAnimation(float blendTime)
	{
		if (!UseNewAnimationSystem)
		{
			AddCommand(new MyAnimationCommand
			{
				AnimationSubtypeName = null,
				PlaybackCommand = MyPlaybackCommand.Stop,
				Area = "LowerBody",
				BlendTime = blendTime,
				TimeScale = 1f
			});
		}
	}

	[Event(null, 754)]
	[Reliable]
	[Broadcast]
	public void CreateBurrowingParticleFX_Client(Vector3D position)
	{
		MatrixD effectMatrix = MatrixD.CreateTranslation(position);
		if (MyParticlesManager.TryCreateParticleEffect("Burrowing", ref effectMatrix, ref position, uint.MaxValue, out var effect))
		{
			effect.UserScale = 2f;
			m_burrowEffectTable[position] = effect;
		}
	}

	[Event(null, 767)]
	[Reliable]
	[Broadcast]
	public void DeleteBurrowingParticleFX_Client(Vector3D position)
	{
		if (m_burrowEffectTable.TryGetValue(position, out var value))
		{
			value.StopEmitting();
			m_burrowEffectTable.Remove(position);
		}
	}

	[Event(null, 778)]
	[Broadcast]
	[Reliable]
	public void TriggerAnimationEvent(string eventName)
	{
		AnimationController.TriggerAction(MyStringId.GetOrCompute(eventName));
	}

	void VRage.Game.ModAPI.Interfaces.IMyControllableEntity.DrawHud(IMyCameraController camera, long playerId)
	{
		if (camera != null)
		{
			DrawHud(camera, playerId);
		}
	}

	VRage.Game.ModAPI.Ingame.IMyInventory IMyInventoryOwner.GetInventory(int index)
	{
		return this.GetInventory(index);
	}
}
