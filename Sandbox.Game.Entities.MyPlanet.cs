using System;
using System.Collections.Generic;
using System.Linq;
using ParallelTasks;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Utils;
using Sandbox.Engine.Voxels;
using Sandbox.Engine.Voxels.Planet;
using Sandbox.Game.Components;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.EntityComponents.Renders;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.Game.World.Generator;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.Voxels;
using VRage.Library.Memory;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRage.Voxels;
using VRageMath;
using VRageRender;
using VRageRender.Messages;

namespace Sandbox.Game.Entities;

[MyEntityType(typeof(MyObjectBuilder_Planet), true)]
public class MyPlanet : MyVoxelBase, IMyOxygenProvider
{
	protected sealed class RevertBoulderBroadcast<>System_Int64#System_Int64#System_Int32 : ICallSite<IMyEventOwner, long, long, int, DBNull, DBNull, DBNull>
	{
		public sealed void Invoke(in IMyEventOwner <static>, in long planetId, in long sectorId, in int itemId, in DBNull arg4, in DBNull arg5, in DBNull arg6)
		{
			RevertBoulderBroadcast(planetId, sectorId, itemId);
		}
	}

	private class Sandbox_Game_Entities_MyPlanet<>Actor : IActivator, IActivator<MyPlanet>
	{
		protected virtual sealed object CreateInstance()
		{
			return new MyPlanet();
		}

		object IActivator.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}

		protected virtual sealed MyPlanet CreateInstance()
		{
			return new MyPlanet();
		}

		MyPlanet IActivator<MyPlanet>.CreateInstance()
		{
			//ILSpy generated this explicit interface implementation from .override directive in CreateInstance
			return this.CreateInstance();
		}
	}

	public static MyMemorySystem MemoryTracker = Singleton<MyMemoryTracker>.Instance.ProcessMemorySystem.RegisterSubsystem("Planets");

	public const int PHYSICS_SECTOR_SIZE_METERS = 1024;

	private const double INTRASECTOR_OBJECT_CLUSTER_SIZE = 512.0;

	public static bool RUN_SECTORS = false;

	private List<BoundingBoxD> m_clustersIntersection = new List<BoundingBoxD>();

	private long m_prefetchShapeRayLengthLimitSq;

	private MyConcurrentDictionary<Vector3I, MyVoxelPhysics> m_physicsShapes;

	private HashSet<Vector3I> m_sectorsPhysicsToRemove = new HashSet<Vector3I>();

	private Vector3I m_numCells;

	private MyPlanetInitArguments m_planetInitValues;

	private List<MyEntity> m_entities = new List<MyEntity>();

	private MyDynamicAABBTreeD m_children;

	public float AtmosphereAltitude { get; private set; }

	public MyPlanetStorageProvider Provider { get; private set; }

	public override MyVoxelBase RootVoxel => this;

	public MyPlanetGeneratorDefinition Generator { get; private set; }

	public new VRage.Game.Voxels.IMyStorage Storage
	{
		get
		{
			return m_storage;
		}
		set
		{
			bool flag = false;
			if (m_storage != null)
			{
				m_storage.RangeChanged -= storage_RangeChangedPlanet;
				m_storage.Close();
				flag = true;
			}
			m_storage = value;
			m_storage.RangeChanged += storage_RangeChangedPlanet;
			m_storageMax = m_storage.Size;
			Provider = (MyPlanetStorageProvider)Storage.DataProvider;
			if (flag)
			{
				ClearPhysicsShapes();
				(Render as MyRenderComponentVoxelMap).Clipmap.InvalidateAll();
			}
		}
	}

	public override Vector3D PositionLeftBottomCorner
	{
		get
		{
			return base.PositionLeftBottomCorner;
		}
		set
		{
			if (!(value != base.PositionLeftBottomCorner))
			{
				return;
			}
			base.PositionLeftBottomCorner = value;
			if (m_physicsShapes == null)
			{
				return;
			}
			foreach (KeyValuePair<Vector3I, MyVoxelPhysics> physicsShape in m_physicsShapes)
			{
				if (physicsShape.Value != null)
				{
					Vector3D vector3D = PositionLeftBottomCorner + physicsShape.Key * 1024 * 1f;
					physicsShape.Value.PositionLeftBottomCorner = vector3D;
					physicsShape.Value.PositionComp.SetPosition(vector3D + physicsShape.Value.Size * 0.5f);
				}
			}
		}
	}

	public MyPlanetInitArguments GetInitArguments => m_planetInitValues;

	public Vector3 AtmosphereWavelengths => m_planetInitValues.AtmosphereWavelengths;

	public MyAtmosphereSettings AtmosphereSettings
	{
		get
		{
			return m_planetInitValues.AtmosphereSettings;
		}
		set
		{
			m_planetInitValues.AtmosphereSettings = value;
			(Render as MyRenderComponentPlanet).UpdateAtmosphereSettings(value);
		}
	}

	public float MinimumRadius
	{
		get
		{
			if (Provider == null)
			{
				return 0f;
			}
			return Provider.Shape.InnerRadius;
		}
	}

	public float AverageRadius
	{
		get
		{
			if (Provider == null)
			{
				return 0f;
			}
			return Provider.Shape.Radius;
		}
	}

	public float MaximumRadius
	{
		get
		{
			if (Provider == null)
			{
				return 0f;
			}
			return Provider.Shape.OuterRadius;
		}
	}

	public float AtmosphereRadius => m_planetInitValues.AtmosphereRadius;

	public bool HasAtmosphere => m_planetInitValues.HasAtmosphere;

	public bool SpherizeWithDistance => m_planetInitValues.SpherizeWithDistance;

	public override MyClipmapScaleEnum ScaleGroup => MyClipmapScaleEnum.Massive;

	public bool IsUnderGround(Vector3D position)
	{
		double num = (position - WorldMatrix.Translation).Length();
		if (num < (double)MinimumRadius)
		{
			return true;
		}
		if (num > (double)MaximumRadius)
		{
			return false;
		}
		if (num - (GetClosestSurfacePointGlobal(position) - WorldMatrix.Translation).Length() < 0.0)
		{
			return true;
		}
		return false;
	}

	bool IMyOxygenProvider.IsPositionInRange(Vector3D worldPoint)
	{
		if (Generator == null || !Generator.HasAtmosphere || !Generator.Atmosphere.Breathable)
		{
			return false;
		}
		return (WorldMatrix.Translation - worldPoint).Length() < (double)(AtmosphereAltitude + AverageRadius);
	}

	public float GetOxygenForPosition(Vector3D worldPoint)
	{
		if (Generator == null)
		{
			return 0f;
		}
		if (Generator.Atmosphere.Breathable)
		{
			if (MySession.Static.GetComponent<MySectorWeatherComponent>() != null && MySession.Static.GetComponent<MySectorWeatherComponent>().Initialized)
			{
				return GetAirDensity(worldPoint) * Generator.Atmosphere.OxygenDensity * MySession.Static.GetComponent<MySectorWeatherComponent>().GetOxygenMultiplier(worldPoint);
			}
			return GetAirDensity(worldPoint) * Generator.Atmosphere.OxygenDensity;
		}
		return 0f;
	}

	public float GetAirDensity(Vector3D worldPosition)
	{
		if (Generator == null)
		{
			return 0f;
		}
		if (Generator.HasAtmosphere)
		{
			double num = (worldPosition - WorldMatrix.Translation).Length();
			return (float)MathHelper.Clamp(1.0 - (num - (double)AverageRadius) / (double)AtmosphereAltitude, 0.0, 1.0) * Generator.Atmosphere.Density;
		}
		return 0f;
	}

	public float GetWindSpeed(Vector3D worldPosition)
	{
		if (Generator == null)
		{
			return 0f;
		}
		float airDensity = GetAirDensity(worldPosition);
		return Generator.Atmosphere.MaxWindSpeed * airDensity;
	}

	public void AddToStationOreBlockTree(ref MyDynamicAABBTree stationOreBlockTree, Vector3D position, float radius)
	{
		MyVoxelBase rootVoxel = RootVoxel;
		Vector3 vector = new Vector3(radius);
		Vector3D worldPosition = position - vector;
		Vector3D worldPosition2 = position + vector;
		MyVoxelCoordSystems.WorldPositionToLocalPosition(rootVoxel.PositionLeftBottomCorner, ref worldPosition, out var localPosition);
		MyVoxelCoordSystems.WorldPositionToLocalPosition(rootVoxel.PositionLeftBottomCorner, ref worldPosition2, out var localPosition2);
		BoundingBox aabb = new BoundingBox(localPosition, localPosition2);
		stationOreBlockTree.AddProxy(ref aabb, null, 0u);
	}

	public void SetStationOreBlockTree(MyDynamicAABBTree tree)
	{
		Provider.Material.SetStationOreBlockTree(tree);
		if (Storage.DataProvider is MyPlanetStorageProvider myPlanetStorageProvider)
		{
			myPlanetStorageProvider.Material.SetStationOreBlockTree(tree);
		}
	}

	internal void VoxelStorageUpdated()
	{
		MySessionComponentEconomy component = MySession.Static.GetComponent<MySessionComponentEconomy>();
		SetStationOreBlockTree(component.GetStationBlockTree(EntityId));
	}

	public MyPlanet()
	{
		(PositionComp as MyPositionComponent).WorldPositionChanged = WorldPositionChanged;
		Render = new MyRenderComponentPlanet();
		AddDebugRenderComponent(new MyDebugRenderComponentPlanet(this));
		Render.DrawOutsideViewDistance = true;
		m_prefetchShapeRayLengthLimitSq = MySession.Static.Settings.PrefetchShapeRayLengthLimit * MySession.Static.Settings.PrefetchShapeRayLengthLimit;
	}

	public override void Init(MyObjectBuilder_EntityBase builder)
	{
		Init(builder, null);
	}

	public override void Init(MyObjectBuilder_EntityBase builder, VRage.Game.Voxels.IMyStorage storage)
	{
		SyncFlag = true;
		base.Init(builder);
		MyObjectBuilder_Planet myObjectBuilder_Planet = (MyObjectBuilder_Planet)builder;
		if (myObjectBuilder_Planet == null)
		{
			return;
		}
		MyLog.Default.WriteLine("Planet init info - MutableStorage:" + myObjectBuilder_Planet.MutableStorage + " StorageName:" + myObjectBuilder_Planet.StorageName + " storage?:" + (storage != null));
		if (myObjectBuilder_Planet.MutableStorage)
		{
			StorageName = myObjectBuilder_Planet.StorageName;
		}
		else
		{
			StorageName = $"{myObjectBuilder_Planet.StorageName}";
		}
		m_planetInitValues.Seed = myObjectBuilder_Planet.Seed;
		m_planetInitValues.StorageName = StorageName;
		m_planetInitValues.PositionMinCorner = myObjectBuilder_Planet.PositionAndOrientation.Value.Position;
		m_planetInitValues.HasAtmosphere = myObjectBuilder_Planet.HasAtmosphere;
		m_planetInitValues.AtmosphereRadius = myObjectBuilder_Planet.AtmosphereRadius;
		m_planetInitValues.AtmosphereWavelengths = myObjectBuilder_Planet.AtmosphereWavelengths;
		m_planetInitValues.GravityFalloff = myObjectBuilder_Planet.GravityFalloff;
		m_planetInitValues.MarkAreaEmpty = myObjectBuilder_Planet.MarkAreaEmpty;
		m_planetInitValues.SurfaceGravity = myObjectBuilder_Planet.SurfaceGravity;
		m_planetInitValues.AddGps = myObjectBuilder_Planet.ShowGPS;
		m_planetInitValues.SpherizeWithDistance = myObjectBuilder_Planet.SpherizeWithDistance;
		m_planetInitValues.Generator = ((myObjectBuilder_Planet.PlanetGenerator == "") ? null : MyDefinitionManager.Static.GetDefinition<MyPlanetGeneratorDefinition>(MyStringHash.GetOrCompute(myObjectBuilder_Planet.PlanetGenerator)));
		if (m_planetInitValues.Generator == null)
		{
			string text = "No definition found for planet generator " + myObjectBuilder_Planet.PlanetGenerator + ".";
			MyLog.Default.WriteLine(text);
			throw new MyIncompatibleDataException(text);
		}
		m_planetInitValues.AtmosphereSettings = m_planetInitValues.Generator.AtmosphereSettings ?? MyAtmosphereSettings.Defaults();
		m_planetInitValues.UserCreated = false;
		if (storage != null)
		{
			m_planetInitValues.Storage = storage;
		}
		else
		{
			m_planetInitValues.Storage = MyStorageBase.Load(myObjectBuilder_Planet.StorageName, cache: false);
			if (m_planetInitValues.Storage == null)
			{
				string text2 = "No storage loaded for planet " + myObjectBuilder_Planet.StorageName + ".";
				MyLog.Default.WriteLine(text2);
				throw new MyIncompatibleDataException(text2);
			}
		}
		m_planetInitValues.InitializeComponents = false;
		MyLog.Default.Log(MyLogSeverity.Info, "Planet generator name: {0}", myObjectBuilder_Planet.PlanetGenerator ?? "<null>");
		Init(m_planetInitValues);
	}

	public void Init(MyPlanetInitArguments arguments)
	{
		SyncFlag = true;
		m_planetInitValues = arguments;
		MyLog.Default.Log(MyLogSeverity.Info, "Planet storage name: {0}", StorageName);
		if (m_planetInitValues.Storage == null)
		{
			MyLog.Default.Log(MyLogSeverity.Error, "MyPlanet.Init: Planet storage is null! Init of the planet was cancelled.");
			return;
		}
		Provider = m_planetInitValues.Storage.DataProvider as MyPlanetStorageProvider;
		if (Provider == null)
		{
			MyLog.Default.Error("MyPlanet.Init: Planet storage provider is null! Init of the planet was cancelled.");
			return;
		}
		if (arguments.Generator == null)
		{
			MyLog.Default.Error("MyPlanet.Init: Planet generator is null! Init of the planet was cancelled.");
			return;
		}
		m_planetInitValues.Radius = Provider.Radius;
		m_planetInitValues.MaxRadius = Provider.Shape.OuterRadius;
		m_planetInitValues.MinRadius = Provider.Shape.InnerRadius;
		Generator = arguments.Generator;
		AtmosphereAltitude = Provider.Shape.MaxHillHeight * ((Generator != null) ? Generator.Atmosphere.LimitAltitude : 1f);
		Init(m_planetInitValues.StorageName, m_planetInitValues.Storage, m_planetInitValues.PositionMinCorner);
		((MyStorageBase)Storage).InitWriteCache();
		NeedsUpdate |= MyEntityUpdateEnum.EACH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME | MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
		m_storage.RangeChanged += storage_RangeChangedPlanet;
		if (m_planetInitValues.MarkAreaEmpty && MyProceduralWorldGenerator.Static != null)
		{
			MyProceduralWorldGenerator.Static.MarkEmptyArea(PositionComp.GetPosition(), m_planetInitValues.MaxRadius);
		}
		if (Physics != null)
		{
			Physics.Enabled = false;
			Physics.Close();
			Physics = null;
		}
		if (Name == null)
		{
			Name = StorageName + "-" + EntityId;
		}
		Vector3I size = m_planetInitValues.Storage.Size;
		m_numCells = new Vector3I(size.X / 1024, size.Y / 1024, size.Z / 1024);
		m_numCells -= 1;
		m_numCells = Vector3I.Max(Vector3I.Zero, m_numCells);
		StorageName = m_planetInitValues.StorageName;
		AsteroidName = m_planetInitValues.StorageName;
		m_storageMax = m_planetInitValues.Storage.Size;
		PrepareSectors();
		if (Generator != null && Generator.EnvironmentDefinition != null)
		{
			if (!Components.Contains(typeof(MyPlanetEnvironmentComponent)))
			{
				Components.Add(new MyPlanetEnvironmentComponent());
			}
			Components.Get<MyPlanetEnvironmentComponent>().InitEnvironment();
		}
		Components.Add((MyGravityProviderComponent)new MySphericalNaturalGravityComponent(m_planetInitValues.MinRadius, m_planetInitValues.MaxRadius, m_planetInitValues.GravityFalloff, m_planetInitValues.SurfaceGravity));
		CreatedByUser = m_planetInitValues.UserCreated;
		Render.FadeIn = m_planetInitValues.FadeIn;
	}

	public override MyObjectBuilder_EntityBase GetObjectBuilder(bool copy = false)
	{
		MyObjectBuilder_Planet myObjectBuilder_Planet = (MyObjectBuilder_Planet)base.GetObjectBuilder(copy);
		myObjectBuilder_Planet.Radius = m_planetInitValues.Radius;
		myObjectBuilder_Planet.Seed = m_planetInitValues.Seed;
		myObjectBuilder_Planet.HasAtmosphere = m_planetInitValues.HasAtmosphere;
		myObjectBuilder_Planet.AtmosphereRadius = m_planetInitValues.AtmosphereRadius;
		myObjectBuilder_Planet.MinimumSurfaceRadius = m_planetInitValues.MinRadius;
		myObjectBuilder_Planet.MaximumHillRadius = m_planetInitValues.MaxRadius;
		myObjectBuilder_Planet.AtmosphereWavelengths = m_planetInitValues.AtmosphereWavelengths;
		myObjectBuilder_Planet.GravityFalloff = m_planetInitValues.GravityFalloff;
		myObjectBuilder_Planet.MarkAreaEmpty = m_planetInitValues.MarkAreaEmpty;
		myObjectBuilder_Planet.AtmosphereSettings = m_planetInitValues.AtmosphereSettings;
		myObjectBuilder_Planet.SurfaceGravity = m_planetInitValues.SurfaceGravity;
		myObjectBuilder_Planet.ShowGPS = m_planetInitValues.AddGps;
		myObjectBuilder_Planet.SpherizeWithDistance = m_planetInitValues.SpherizeWithDistance;
		myObjectBuilder_Planet.PlanetGenerator = Generator?.Id.SubtypeId.ToString();
		return myObjectBuilder_Planet;
	}

	public static void RevertBoulderServer(MyVoxelBase voxels)
	{
		if (Sync.IsServer && voxels.BoulderInfo.HasValue)
		{
			MyMultiplayer.RaiseStaticEvent((IMyEventOwner x) => RevertBoulderBroadcast, voxels.BoulderInfo.Value.PlanetId, voxels.BoulderInfo.Value.SectorId, voxels.BoulderInfo.Value.ItemId);
			RevertBoulder(voxels.BoulderInfo.Value);
		}
	}

	[Event(null, 605)]
	[Reliable]
	[Broadcast]
	public static void RevertBoulderBroadcast(long planetId, long sectorId, int itemId)
	{
		RevertBoulder(new MyBoulderInformation
		{
			PlanetId = planetId,
			SectorId = sectorId,
			ItemId = itemId
		});
	}

	public static void RevertBoulder(MyBoulderInformation boulder)
	{
		if (MyEntities.EntityExists(boulder.PlanetId) && MyEntities.GetEntityById(boulder.PlanetId) is MyPlanet { Closed: false } myPlanet)
		{
			myPlanet.Components.Get<MyPlanetEnvironmentComponent>()?.RevertBoulder(boulder);
		}
	}

	protected override void Closing()
	{
		base.Closing();
		if (m_physicsShapes == null)
		{
			return;
		}
		foreach (KeyValuePair<Vector3I, MyVoxelPhysics> physicsShape in m_physicsShapes)
		{
			if (physicsShape.Value != null)
			{
				physicsShape.Value.Close();
				physicsShape.Value.Physics.Close();
			}
		}
		m_physicsShapes.Clear();
		m_physicsShapes = null;
	}

	protected override void BeforeDelete()
	{
		base.BeforeDelete();
		if (m_physicsShapes != null)
		{
			foreach (KeyValuePair<Vector3I, MyVoxelPhysics> physicsShape in m_physicsShapes)
			{
				if (physicsShape.Value != null)
				{
					MySession.Static.VoxelMaps.RemoveVoxelMap(physicsShape.Value);
					physicsShape.Value.RemoveFromGamePruningStructure();
				}
			}
		}
		MySession.Static.VoxelMaps.RemoveVoxelMap(this);
		if (m_storage != null)
		{
			m_storage.RangeChanged -= storage_RangeChangedPlanet;
			m_storage.Close();
			m_storage = null;
		}
		Provider = null;
		m_planetInitValues = default;
	}

	public override void OnAddedToScene(object source)
	{
		base.OnAddedToScene(source);
		MyPlanets.Register(this);
		MyGravityProviderSystem.AddNaturalGravityProvider(Components.Get<MyGravityProviderComponent>());
		MyOxygenProviderSystem.AddOxygenGenerator(this);
	}

	public override void OnRemovedFromScene(object source)
	{
		base.OnRemovedFromScene(source);
		MyPlanets.UnRegister(this);
		MyGravityProviderSystem.RemoveNaturalGravityProvider(Components.Get<MyGravityProviderComponent>());
		MyOxygenProviderSystem.RemoveOxygenGenerator(this);
	}

	private void storage_RangeChangedPlanet(Vector3I minChanged, Vector3I maxChanged, MyStorageDataTypeFlags dataChanged)
	{
		Vector3I start = minChanged / 1024;
		Vector3I end = maxChanged / 1024;
		if (m_physicsShapes != null)
		{
			Vector3I_RangeIterator vector3I_RangeIterator = new Vector3I_RangeIterator(ref start, ref end);
			while (vector3I_RangeIterator.IsValid())
			{
				if (m_physicsShapes.TryGetValue(vector3I_RangeIterator.Current, out var value))
				{
					value?.OnStorageChanged(minChanged, maxChanged, dataChanged);
				}
				vector3I_RangeIterator.MoveNext();
			}
		}
		if (Render is MyRenderComponentVoxelMap)
		{
			(Render as MyRenderComponentVoxelMap).InvalidateRange(minChanged, maxChanged);
		}
		OnRangeChanged(minChanged, maxChanged, dataChanged);
		ContentChanged = true;
	}

	private MyVoxelPhysics CreateVoxelPhysics(ref Vector3I increment, ref Vector3I_RangeIterator it)
	{
		if (m_physicsShapes == null)
		{
			m_physicsShapes = new MyConcurrentDictionary<Vector3I, MyVoxelPhysics>();
		}
		MyVoxelPhysics value = null;
		if (!m_physicsShapes.TryGetValue(it.Current, out value) || value == null)
		{
			Vector3I vector3I = it.Current * increment;
			Vector3I storageMax = vector3I + increment;
			try
			{
				value = CreateVoxelMap(it, value, vector3I, storageMax);
			}
			catch (MyPlanetVoxelException)
			{
				MyLog.Default.WriteLine($"CreateVoxelMap-OOM3-${increment}");
				throw;
			}
		}
		else if (value != null && !value.Valid)
		{
			value.RefreshPhysics(m_storage);
		}
		return value;
	}

	private MyVoxelPhysics CreateVoxelMap(Vector3I_RangeIterator it, MyVoxelPhysics voxelMap, Vector3I storageMin, Vector3I storageMax)
	{
		BoundingBox box = new BoundingBox(storageMin, storageMax);
		if (Storage.Intersect(ref box, lazy: false) == ContainmentType.Intersects)
		{
			voxelMap = new MyVoxelPhysics();
			voxelMap.Init(m_storage, PositionLeftBottomCorner + storageMin * 1f, storageMin, storageMax, this);
			voxelMap.Save = false;
			voxelMap.Physics.IsStaticForCluster = false;
			MyEntities.Add(voxelMap);
		}
		int count = m_physicsShapes.Count;
		if (m_physicsShapes.Count > 47000000)
		{
			MyLog.Default.WriteLine($"CreateVoxelMap-OOM2-${count}-${box}-${it.Current}");
			throw new MyPlanetVoxelException();
		}
		try
		{
			m_physicsShapes[it.Current] = voxelMap;
			return voxelMap;
		}
		catch (OutOfMemoryException)
		{
			MyLog.Default.WriteLine($"CreateVoxelMap-OOM1-${count}-${box}-${it.Current}");
			throw;
		}
	}

	public override void UpdateOnceBeforeFrame()
	{
		base.UpdateOnceBeforeFrame();
		UpdateFloraAndPhysics(serial: true);
		if (m_planetInitValues.AddGps)
		{
			MyGps gps = new MyGps
			{
				Name = StorageName,
				Coords = PositionComp.GetPosition(),
				ShowOnHud = true
			};
			gps.UpdateHash();
			MySession.Static.Gpss.SendAddGpsRequest(MySession.Static.LocalPlayerId, ref gps, 0L);
		}
	}

	public override void UpdateAfterSimulation10()
	{
		base.UpdateAfterSimulation10();
		UpdateFloraAndPhysics();
	}

	public override void BeforePaste()
	{
	}

	public override void AfterPaste()
	{
	}

	private void UpdateFloraAndPhysics(bool serial = false)
	{
		BoundingBoxD box = PositionComp.WorldAABB;
		box.Min -= 1024.0;
		box.Max += 1024f;
		UpdatePlanetPhysics(ref box);
	}

	private void UpdatePlanetPhysics(ref BoundingBoxD box)
	{
		int num = m_physicsShapes?.Count ?? 0;
		Vector3I increment = m_storage.Size / (m_numCells + 1);
		MyGamePruningStructure.GetAproximateDynamicClustersForSize(ref box, 512.0, m_clustersIntersection);
		foreach (BoundingBoxD item in m_clustersIntersection)
		{
			if (item.Size.Max() > 1000000.0 || !item.Size.IsValid())
			{
				MyLog.Default.WriteLine($"Too large cluster {item.Size.Length()} for dynamic entity query by planet BB {box.Size.Length()}");
				List<MyEntity> list = new List<MyEntity>();
				MyGamePruningStructure.GetAllEntitiesInBox(ref box, list, MyEntityQueryType.Dynamic);
				MyEntity myEntity = list.OrderByDescending((MyEntity x) => MyGamePruningStructure.GetEntityAABB(x).Size.LengthSquared()).FirstOrDefault();
				if (myEntity != null)
				{
					MyLog.Default.WriteLine("Largest entity by MyGamePruningStructure here: " + myEntity.DebugName + " (" + myEntity.Name + ")");
					MyLog.Default.WriteLine("Model asset name: " + myEntity.Model?.AssetName);
					MyCubeGrid myCubeGrid = myEntity as MyCubeGrid;
					if (myEntity.Parent != null)
					{
						MyLog.Default.WriteLine("It is part of Hierarchy, lets expand it");
						MyEntity myEntity2 = myEntity;
						while (myEntity2.Parent != null)
						{
							myEntity2 = myEntity2.Parent;
							MyLog.Default.WriteLine("Parent: " + myEntity2.DebugName + " (" + myEntity2.Name + ")");
						}
						myCubeGrid = myEntity2 as MyCubeGrid;
					}
					if (myCubeGrid != null)
					{
						MyLog.Default.WriteLine($"CubeGrid blocks count: {myCubeGrid.BlocksCount}");
						MyLog.Default.WriteLine($"CubeGrid min: {myCubeGrid.Min}");
						MyLog.Default.WriteLine($"CubeGrid max: {myCubeGrid.Max}");
					}
					MyLog.Default.WriteLine($"AABB by MyGamePruningStructure: {MyGamePruningStructure.GetEntityAABB(myEntity)}");
					MyLog.Default.WriteLine($"AABB raw ({myEntity.PositionComp.GetType().Name}.WorldAABB): {myEntity.PositionComp.WorldAABB}");
					MyLog.Default.WriteLine($"Velocity: {myEntity.Physics?.LinearVelocity}");
				}
				else
				{
					MyLog.Default.WriteLine("No entities found for debug query");
				}
			}
			BoundingBoxD shapeBox = item;
			shapeBox.Inflate(32.0);
			try
			{
				GeneratePhysicalShapeForBox(ref increment, ref shapeBox);
			}
			catch (MyPlanetVoxelException)
			{
				MyLog.Default.WriteLine($"UpdatePlanetPhysics failure. Shape count before: {num}, current: {m_physicsShapes?.Count}");
				MyGamePruningStructure.GetAproximateDynamicClustersForSizeDebug(ref box, 512.0, new List<BoundingBoxD>());
				MyLog.Default.WriteLine($"CreateVoxelMap-OOM5-${box}-${item}");
				throw;
			}
		}
		if (MySession.Static.ControlledEntity != null)
		{
			BoundingBoxD shapeBox2 = MySession.Static.ControlledEntity.Entity.PositionComp.WorldAABB;
			shapeBox2.Inflate(32.0);
			GeneratePhysicalShapeForBox(ref increment, ref shapeBox2);
		}
		m_clustersIntersection.Clear();
	}

	private void GeneratePhysicalShapeForBox(ref Vector3I increment, ref BoundingBoxD shapeBox)
	{
		if (!shapeBox.Intersects(PositionComp.WorldAABB))
		{
			return;
		}
		if (!shapeBox.Valid || !shapeBox.Min.IsValid() || !shapeBox.Max.IsValid())
		{
			string message = "Invalid shapeBox: " + shapeBox;
			throw new ArgumentOutOfRangeException("shapeBox", message);
		}
		MyVoxelCoordSystems.WorldPositionToVoxelCoord(PositionLeftBottomCorner, ref shapeBox.Min, out var voxelCoord);
		MyVoxelCoordSystems.WorldPositionToVoxelCoord(PositionLeftBottomCorner, ref shapeBox.Max, out var voxelCoord2);
		voxelCoord /= 1024;
		voxelCoord2 /= 1024;
		Vector3I_RangeIterator it = new Vector3I_RangeIterator(ref voxelCoord, ref voxelCoord2);
		while (it.IsValid())
		{
			try
			{
				CreateVoxelPhysics(ref increment, ref it);
			}
			catch (MyPlanetVoxelException)
			{
				MyLog.Default.WriteLine($"CreateVoxelMap-OOM4-${shapeBox}");
				throw;
			}
			it.MoveNext();
		}
	}

	public override void UpdateAfterSimulation100()
	{
		base.UpdateAfterSimulation100();
		if (m_physicsShapes == null)
		{
			return;
		}
		foreach (KeyValuePair<Vector3I, MyVoxelPhysics> physicsShape in m_physicsShapes)
		{
			BoundingBoxD box;
			if (physicsShape.Value != null)
			{
				box = physicsShape.Value.PositionComp.WorldAABB;
				box.Min -= box.HalfExtents;
				box.Max += box.HalfExtents;
			}
			else
			{
				Vector3 vector = (Vector3)(physicsShape.Key * 1024) + (Vector3)PositionLeftBottomCorner;
				box = new BoundingBoxD(vector, vector + 1024f);
			}
			bool flag = false;
			using (MyUtils.ReuseCollection(ref m_entities))
			{
				MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, m_entities);
				foreach (MyEntity entity in m_entities)
				{
					if (entity.Physics == null)
					{
						continue;
					}
					if (entity.Physics.IsStatic)
					{
						if (entity is MyCubeGrid myCubeGrid && myCubeGrid.GridSystems.ResourceDistributor.ResourceStateByType(MyResourceDistributorComponent.ElectricityId) != MyResourceStateEnum.NoPower)
						{
							flag = true;
						}
					}
					else
					{
						flag = true;
					}
				}
			}
			if (!flag)
			{
				m_sectorsPhysicsToRemove.Add(physicsShape.Key);
			}
		}
		foreach (Vector3I item in m_sectorsPhysicsToRemove)
		{
			if (m_physicsShapes.TryGetValue(item, out var value))
			{
				value?.Close();
			}
			m_physicsShapes.Remove(item);
		}
		m_sectorsPhysicsToRemove.Clear();
	}

	private void ClearPhysicsShapes()
	{
		if (m_physicsShapes == null)
		{
			return;
		}
		foreach (MyVoxelPhysics value in m_physicsShapes.Values)
		{
			if (value != null)
			{
				value.Valid = false;
				value.Storage = Storage;
			}
		}
	}

	public bool CorrectSpawnLocation2(ref Vector3D position, double radius, bool resumeSearch = false)
	{
		Vector3D vector3D = position - WorldMatrix.Translation;
		vector3D.Normalize();
		Vector3D vector3D2 = new Vector3D(radius, radius, radius);
		Vector3D worldPosition;
		Vector3 localPosition;
		if (resumeSearch)
		{
			worldPosition = position;
		}
		else
		{
			MyVoxelCoordSystems.WorldPositionToLocalPosition(PositionLeftBottomCorner, ref position, out localPosition);
			BoundingBox box = new BoundingBox(localPosition - vector3D2, localPosition + vector3D2);
			if (Storage.Intersect(ref box) == ContainmentType.Disjoint)
			{
				return true;
			}
			worldPosition = GetClosestSurfacePointGlobal(ref position);
		}
		for (int i = 0; i < 10; i++)
		{
			worldPosition += vector3D * radius;
			MyVoxelCoordSystems.WorldPositionToLocalPosition(PositionLeftBottomCorner, ref worldPosition, out localPosition);
			BoundingBox box = new BoundingBox(localPosition - vector3D2, localPosition + vector3D2);
			if (Storage.Intersect(ref box) == ContainmentType.Disjoint)
			{
				position = worldPosition;
				return true;
			}
		}
		return false;
	}

	public void CorrectSpawnLocation(ref Vector3D position, double radius)
	{
		Vector3D vector3D = position - WorldMatrix.Translation;
		vector3D.Normalize();
		MyVoxelCoordSystems.WorldPositionToLocalPosition(PositionLeftBottomCorner, ref position, out var localPosition);
		Vector3D vector3D2 = new Vector3D(radius, radius, radius);
		BoundingBox box = new BoundingBox(localPosition - vector3D2, localPosition + vector3D2);
		ContainmentType containmentType = Storage.Intersect(ref box);
		for (int i = 0; i < 10; i++)
		{
			if (containmentType != ContainmentType.Intersects && containmentType != ContainmentType.Contains)
			{
				break;
			}
			Vector3D closestSurfacePointGlobal = GetClosestSurfacePointGlobal(ref position);
			position = closestSurfacePointGlobal + vector3D * radius;
			MyVoxelCoordSystems.WorldPositionToLocalPosition(PositionLeftBottomCorner, ref position, out localPosition);
			box = new BoundingBox(localPosition - vector3D2, localPosition + vector3D2);
			containmentType = Storage.Intersect(ref box);
		}
	}

	public MatrixD GetSurfacePlacementMatrix(Vector3D surfacePoint)
	{
		Vector3D vector3D = Vector3D.Normalize(surfacePoint - PositionComp.GetPosition());
		MatrixD result = MatrixD.CreateFromDir(Vector3D.CalculatePerpendicularVector(vector3D), vector3D);
		result.Translation = surfacePoint;
		return result;
	}

	public Vector3D GetClosestSurfacePointGlobal(Vector3D globalPos)
	{
		return GetClosestSurfacePointGlobal(ref globalPos);
	}

	public Vector3D GetClosestSurfacePointGlobal(ref Vector3D globalPos)
	{
		Vector3D translation = WorldMatrix.Translation;
		Vector3 localPos = globalPos - translation;
		return GetClosestSurfacePointLocal(ref localPos) + translation;
	}

	public Vector3D GetClosestSurfacePointLocal(ref Vector3 localPos)
	{
		if (!localPos.IsValid())
		{
			return Vector3D.Zero;
		}
		Vector3 surface = Vector3.Zero;
		Provider?.Shape.ProjectToSurface(localPos, out surface);
		return surface;
	}

	public override void DebugDrawPhysics()
	{
		if (m_physicsShapes == null)
		{
			return;
		}
		foreach (KeyValuePair<Vector3I, MyVoxelPhysics> physicsShape in m_physicsShapes)
		{
			Vector3 vector = (Vector3)(physicsShape.Key * 1024) + (Vector3)PositionLeftBottomCorner;
			BoundingBoxD aabb = new BoundingBoxD(vector, vector + 1024f);
			if (physicsShape.Value != null && !physicsShape.Value.Closed)
			{
				physicsShape.Value.Physics.DebugDraw();
				MyRenderProxy.DebugDrawAABB(aabb, Color.Cyan);
			}
			else
			{
				MyRenderProxy.DebugDrawAABB(aabb, Color.DarkGreen);
			}
		}
	}

	public override int GetOrePriority()
	{
		return -1;
	}

	public int GetInstanceHash()
	{
		return Name.GetUniversalHashCode();
	}

	public bool PrefetchShapeOnRay(ref LineD ray, bool prefetchOnlyNew = false)
	{
		if (m_physicsShapes == null)
		{
			return false;
		}
		if ((ray.To - ray.From).LengthSquared() > (double)m_prefetchShapeRayLengthLimitSq)
		{
			return false;
		}
		MyVoxelCoordSystems.WorldPositionToVoxelCoord(PositionLeftBottomCorner, ref ray.From, out var voxelCoord);
		MyVoxelCoordSystems.WorldPositionToVoxelCoord(PositionLeftBottomCorner, ref ray.To, out var voxelCoord2);
		voxelCoord /= 1024;
		voxelCoord2 /= 1024;
		Vector3I start = Vector3I.Min(voxelCoord, voxelCoord2);
		Vector3I end = Vector3I.Max(voxelCoord, voxelCoord2);
		bool flag = false;
		Vector3I vector3I = m_storage.Size / (m_numCells + 1);
		try
		{
			Vector3I_RangeIterator it = new Vector3I_RangeIterator(ref start, ref end);
			while (it.IsValid())
			{
				MyVoxelPhysics value = null;
				bool flag2 = false;
				if (!m_physicsShapes.TryGetValue(it.Current, out value) || value == null)
				{
					Vector3I vector3I2 = it.Current * vector3I;
					Vector3I storageMax = vector3I2 + vector3I;
					value = CreateVoxelMap(it, value, vector3I2, storageMax);
					flag2 = true;
				}
				if (value != null && (!prefetchOnlyNew || (prefetchOnlyNew & flag2)))
				{
					flag |= value.PrefetchShapeOnRay(ref ray);
				}
				it.MoveNext();
			}
			return flag;
		}
		catch (MyPlanetVoxelException)
		{
			MyLog.Default.WriteLine($"PrefetchShapeOnRay: iterator ({(end - start).Volume()}) => {end - start}");
			MyLog.Default.WriteLine($"PrefetchShapeOnRay: ray from ({ray.From}) to ({ray.To})");
			MyLog.Default.WriteLine($"PositionLeftBottomCorner: {PositionLeftBottomCorner}");
			throw;
		}
	}

	public bool IntersectsWithGravityFast(ref BoundingBoxD boundingBox)
	{
		Vector3D position = PositionComp.GetPosition();
		float gravityLimit = Components.Get<MyGravityProviderComponent>().GravityLimit;
		new BoundingSphereD(position, gravityLimit).Contains(ref boundingBox, out var result);
		return result != ContainmentType.Disjoint;
	}

	public double GetHeightFromSurface(Vector3D position)
	{
		return Provider.Shape.GetDistanceToSurfaceCacheless(position - WorldMatrix.Translation);
	}

	private void PrepareSectors()
	{
		m_children = new MyDynamicAABBTreeD(Vector3D.Zero);
		Hierarchy.QueryAABBImpl = Hierarchy_QueryAABB;
		Hierarchy.QueryLineImpl = Hierarchy_QueryLine;
		Hierarchy.QuerySphereImpl = Hierarchy_QuerySphere;
	}

	private void Hierarchy_QueryAABB(BoundingBoxD query, List<MyEntity> results)
	{
		m_children.OverlapAllBoundingBox(ref query, results, 0u, clear: false);
	}

	private void Hierarchy_QuerySphere(BoundingSphereD query, List<MyEntity> results)
	{
		m_children.OverlapAllBoundingSphere(ref query, results, clear: false);
	}

	private void Hierarchy_QueryLine(LineD query, List<MyLineSegmentOverlapResult<MyEntity>> results)
	{
		m_children.OverlapAllLineSegment(ref query, results, clear: false);
	}

	public void AddChildEntity(MyEntity child)
	{
		if (MyFakes.ENABLE_PLANET_HIERARCHY)
		{
			BoundingBoxD aabb = child.PositionComp.WorldAABB;
			int num = m_children.AddProxy(ref aabb, child, 0u);
			Hierarchy.AddChild(child, preserveWorldPos: true);
			child.Components.Get<MyHierarchyComponentBase>().ChildId = num;
		}
		else
		{
			MyEntities.Add(child);
		}
	}

	public void RemoveChildEntity(MyEntity child)
	{
		if (MyFakes.ENABLE_PLANET_HIERARCHY && child.Parent == this)
		{
			MyHierarchyComponentBase myHierarchyComponentBase = child.Components.Get<MyHierarchyComponentBase>();
			m_children.RemoveProxy((int)myHierarchyComponentBase.ChildId);
			Hierarchy.RemoveChild(child, preserveWorldPos: true);
		}
	}

	internal void CloseChildEntity(MyEntity child)
	{
		RemoveChildEntity(child);
		child.Close();
	}
}
