using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using VRage;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.Library.Threading;
using VRage.ModAPI;
using VRageMath;

namespace Sandbox.Game.GameSystems;

[MySessionComponentDescriptor(MyUpdateOrder.NoUpdate, 666)]
public class MyGravityProviderSystem : MySessionComponentBase, IMyGravityProviderSystem
{
	private class MyGravityProviderCollection<T> : IDisposable
	{
		public struct ManualEnumerator(ISharedCriticalSection spinLock, List<T> list) : IDisposable
		{
			private SharedCriticalSection_SharedLock m_lock = spinLock.EnterShared();

			private List<T> m_list = list;

			public int Count => m_list.Count;

			public T this[int index] => m_list[index];

			public void Dispose()
			{
				m_lock.Dispose();
				m_lock = default;
				m_list = null;
			}
		}

		private ISharedCriticalSection m_section;

		private List<T> m_list;

		public int Count => m_list.Count;

		public ManualEnumerator GetManualEnumerator()
		{
			return new ManualEnumerator(m_section, m_list);
		}

		public MyGravityProviderCollection()
		{
			m_section = MyVRage.Platform.System.CreateSharedCriticalSection(spinLock: true);
			m_list = new List<T>();
		}

		public void Add(T gravityGenerator)
		{
			using (m_section.EnterUnique())
			{
				m_list.Add(gravityGenerator);
			}
		}

		public void Remove(T gravityGenerator)
		{
			using (m_section.EnterUnique())
			{
				m_list.Remove(gravityGenerator);
			}
		}

		public void Clear()
		{
			using (m_section.EnterUnique())
			{
				m_list.Clear();
			}
		}

		public void Dispose()
		{
			m_section = null;
			m_list = null;
		}
	}

	private class GravityCollector
	{
		public Vector3 Gravity;

		private readonly Func<int, bool> CollectAction;

		private Vector3D WorldPoint;

		private MyDynamicAABBTreeD Tree;

		public GravityCollector()
		{
			CollectAction = CollectCallback;
		}

		public void Collect(MyDynamicAABBTreeD tree, ref Vector3D worldPoint)
		{
			Tree = tree;
			WorldPoint = worldPoint;
			tree.QueryPoint(CollectAction, ref worldPoint);
		}

		private bool CollectCallback(int proxyId)
		{
			IMyGravityProvider userData = Tree.GetUserData<IMyGravityProvider>(proxyId);
			if (userData.IsWorking && userData.IsPositionInRange(WorldPoint))
			{
				Gravity += userData.GetWorldGravity(WorldPoint);
			}
			return true;
		}
	}

	public const float G = 9.81f;

	private const int MAX_GRAVITY_ESCAPE_ITERATIONS = 8;

	private static Dictionary<IMyGravityProvider, int> m_proxyIdMap = new Dictionary<IMyGravityProvider, int>();

	private static MyDynamicAABBTreeD m_artificialGravityGenerators = new MyDynamicAABBTreeD(Vector3D.One * 10.0, 10.0);

	private static MyGravityProviderCollection<IMyGravityProvider> m_naturalGravityGenerators = new MyGravityProviderCollection<IMyGravityProvider>();

	[ThreadStatic]
	private static GravityCollector m_gravityCollector;

	protected override void UnloadData()
	{
		base.UnloadData();
		if (m_proxyIdMap.Count <= 0)
		{
			_ = m_naturalGravityGenerators.Count;
			_ = 0;
		}
		m_proxyIdMap.Clear();
		m_artificialGravityGenerators.Clear();
		m_naturalGravityGenerators.Clear();
	}

	public static bool IsGravityReady()
	{
		return !m_artificialGravityGenerators.IsRootNull();
	}

	public static Vector3 CalculateTotalGravityInPoint(Vector3D worldPoint)
	{
		Vector3 vector = CalculateNaturalGravityInPoint(worldPoint, out var naturalGravityMultiplier);
		Vector3 vector2 = CalculateArtificialGravityInPoint(worldPoint, CalculateArtificialGravityStrengthMultiplier(naturalGravityMultiplier));
		return vector + vector2;
	}

	public static Vector3 CalculateArtificialGravityInPoint(Vector3D worldPoint, float gravityMultiplier = 1f)
	{
		if (gravityMultiplier == 0f)
		{
			return Vector3.Zero;
		}
		if (m_gravityCollector == null)
		{
			m_gravityCollector = new GravityCollector();
		}
		m_gravityCollector.Gravity = Vector3.Zero;
		m_gravityCollector.Collect(m_artificialGravityGenerators, ref worldPoint);
		return m_gravityCollector.Gravity * gravityMultiplier;
	}

	public static Vector3 CalculateNaturalGravityInPoint(Vector3D worldPoint)
	{
		float naturalGravityMultiplier;
		return CalculateNaturalGravityInPoint(worldPoint, out naturalGravityMultiplier);
	}

	public static Vector3 CalculateNaturalGravityInPoint(Vector3D worldPoint, out float naturalGravityMultiplier)
	{
		naturalGravityMultiplier = 0f;
		Vector3 zero = Vector3.Zero;
		using MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator();
		for (int i = 0; i < manualEnumerator.Count; i++)
		{
			IMyGravityProvider myGravityProvider = manualEnumerator[i];
			if (myGravityProvider.IsPositionInRange(worldPoint))
			{
				Vector3 worldGravity = myGravityProvider.GetWorldGravity(worldPoint);
				float gravityMultiplier = myGravityProvider.GetGravityMultiplier(worldPoint);
				if (gravityMultiplier > naturalGravityMultiplier)
				{
					naturalGravityMultiplier = gravityMultiplier;
				}
				zero += worldGravity;
			}
		}
		return zero;
	}

	public static Vector3 CalculateNaturalGravityInPoint(Vector3D worldPoint, List<IMyGravityProvider> cache)
	{
		Vector3 zero = Vector3.Zero;
		foreach (IMyGravityProvider item in cache)
		{
			if (item.IsWorking && item.IsPositionInRange(worldPoint))
			{
				zero += item.GetWorldGravity(worldPoint);
			}
		}
		return zero;
	}

	public static List<IMyGravityProvider> GetOverlappingGravityProviders(BoundingBoxD with, List<IMyGravityProvider> cache)
	{
		using MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator();
		for (int i = 0; i < manualEnumerator.Count; i++)
		{
			IMyGravityProvider myGravityProvider = manualEnumerator[i];
			myGravityProvider.GetProxyAABB(out var aabb);
			if (with.Intersects(aabb))
			{
				cache.Add(myGravityProvider);
			}
		}
		return cache;
	}

	public static float CalculateHighestNaturalGravityMultiplierInPoint(Vector3D worldPoint)
	{
		float num = 0f;
		using MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator();
		for (int i = 0; i < manualEnumerator.Count; i++)
		{
			IMyGravityProvider myGravityProvider = manualEnumerator[i];
			if (myGravityProvider.IsPositionInRange(worldPoint))
			{
				float gravityMultiplier = myGravityProvider.GetGravityMultiplier(worldPoint);
				if (gravityMultiplier > num)
				{
					num = gravityMultiplier;
				}
			}
		}
		return num;
	}

	public static float CalculateArtificialGravityStrengthMultiplier(float naturalGravityMultiplier)
	{
		return MathHelper.Clamp(1f - naturalGravityMultiplier * 2f, 0f, 1f);
	}

	public static double GetStrongestNaturalGravityWell(Vector3D worldPosition, out IMyGravityProvider nearestProvider)
	{
		double num = double.MinValue;
		nearestProvider = null;
		using MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator();
		for (int i = 0; i < manualEnumerator.Count; i++)
		{
			IMyGravityProvider myGravityProvider = manualEnumerator[i];
			float num2 = myGravityProvider.GetWorldGravity(worldPosition).Length();
			if ((double)num2 > num)
			{
				num = num2;
				nearestProvider = myGravityProvider;
			}
		}
		return num;
	}

	public static Vector3D FindPositionOutsideNaturalGravity(Vector3D position, double margin = 500.0)
	{
		Vector3D vector3D = position;
		for (int i = 0; i < 8; i++)
		{
			if (!IsPositionInNaturalGravity(vector3D))
			{
				return vector3D;
			}
			GetStrongestNaturalGravityWell(vector3D, out var nearestProvider);
			if (nearestProvider == null)
			{
				return vector3D;
			}
			nearestProvider.GetProxyAABB(out var aabb);
			Vector3D center = aabb.Center;
			double x = aabb.HalfExtents.X;
			Vector3D vector3D2 = vector3D - center;
			double num = vector3D2.Length();
			Vector3D vector3D3 = ((num > 1.0) ? (vector3D2 / num) : Vector3D.Up);
			vector3D = center + vector3D3 * (x + margin);
			margin += x;
		}
		return vector3D;
	}

	public static bool IsPositionInNaturalGravity(Vector3D position, double sphereSize = 0.0)
	{
		sphereSize = MathHelper.Max(sphereSize, 0.0);
		using (MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator())
		{
			for (int i = 0; i < manualEnumerator.Count; i++)
			{
				IMyGravityProvider myGravityProvider = manualEnumerator[i];
				if (myGravityProvider != null && myGravityProvider.IsPositionInRange(position))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool DoesTrajectoryIntersectNaturalGravity(Vector3D start, Vector3D end, double raySize = 0.0)
	{
		Vector3D value = start - end;
		if (Vector3D.IsZero(value))
		{
			return IsPositionInNaturalGravity(start, raySize);
		}
		RayD trajectory = new RayD(start, Vector3.Normalize(value));
		raySize = MathHelper.Max(raySize, 0.0);
		using (MyGravityProviderCollection<IMyGravityProvider>.ManualEnumerator manualEnumerator = m_naturalGravityGenerators.GetManualEnumerator())
		{
			for (int i = 0; i < manualEnumerator.Count; i++)
			{
				IMyGravityProvider myGravityProvider = manualEnumerator[i];
				if (myGravityProvider != null && myGravityProvider is MyGravityProviderComponent myGravityProviderComponent && myGravityProviderComponent.DoesTrajectoryIntersectNaturalGravity(trajectory, raySize).HasValue)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static void AddGravityGenerator(IMyGravityProvider gravityGenerator)
	{
		if (!m_proxyIdMap.ContainsKey(gravityGenerator))
		{
			gravityGenerator.GetProxyAABB(out var aabb);
			int value = m_artificialGravityGenerators.AddProxy(ref aabb, gravityGenerator, 0u);
			m_proxyIdMap.Add(gravityGenerator, value);
		}
	}

	public static void RemoveGravityGenerator(IMyGravityProvider gravityGenerator)
	{
		if (m_proxyIdMap.TryGetValue(gravityGenerator, out var value))
		{
			m_artificialGravityGenerators.RemoveProxy(value);
			m_proxyIdMap.Remove(gravityGenerator);
		}
	}

	public static void OnGravityGeneratorMoved(IMyGravityProvider gravityGenerator, ref Vector3 velocity)
	{
		if (m_proxyIdMap.TryGetValue(gravityGenerator, out var value))
		{
			gravityGenerator.GetProxyAABB(out var aabb);
			m_artificialGravityGenerators.MoveProxy(value, ref aabb, velocity);
		}
	}

	public static void AddNaturalGravityProvider(IMyGravityProvider gravityGenerator)
	{
		m_naturalGravityGenerators.Add(gravityGenerator);
	}

	public static void RemoveNaturalGravityProvider(IMyGravityProvider gravityGenerator)
	{
		m_naturalGravityGenerators.Remove(gravityGenerator);
	}

	IMySphericalNaturalGravityComponent IMyGravityProviderSystem.AddNaturalGravity(Vector3D position, double minRadius, double maxRadius, double falloff, double intensity)
	{
		MySphericalNaturalGravityComponent mySphericalNaturalGravityComponent = new MySphericalNaturalGravityComponent(minRadius, maxRadius, falloff, intensity)
		{
			Position = position
		};
		AddNaturalGravityProvider(mySphericalNaturalGravityComponent);
		return mySphericalNaturalGravityComponent;
	}

	IMySphericalNaturalGravityComponent IMyGravityProviderSystem.AddNaturalGravityToEntity(IMyEntity entity, double minRadius, double maxRadius, double falloff, double intensity)
	{
		if (entity == null)
		{
			return null;
		}
		if (entity.Components.Get<MyGravityProviderComponent>() != null)
		{
			return null;
		}
		MySphericalNaturalGravityComponent mySphericalNaturalGravityComponent = new MySphericalNaturalGravityComponent(minRadius, maxRadius, falloff, intensity);
		AddNaturalGravityProvider(mySphericalNaturalGravityComponent);
		entity.Components.Add((MyGravityProviderComponent)mySphericalNaturalGravityComponent);
		return mySphericalNaturalGravityComponent;
	}

	IMyModAPINaturalGravityComponent IMyGravityProviderSystem.AddNaturalModAPI(Vector3D position, IMyModAPINaturalGravityImplementation implementation)
	{
		MyModAPINaturalGravityComponent myModAPINaturalGravityComponent = new MyModAPINaturalGravityComponent(implementation)
		{
			Position = position
		};
		AddNaturalGravityProvider(myModAPINaturalGravityComponent);
		return myModAPINaturalGravityComponent;
	}

	IMyModAPINaturalGravityComponent IMyGravityProviderSystem.AddNaturalModAPIGravityToEntity(IMyEntity entity, IMyModAPINaturalGravityImplementation implementation)
	{
		if (entity == null)
		{
			return null;
		}
		if (entity.Components.Get<MyGravityProviderComponent>() != null)
		{
			return null;
		}
		MyModAPINaturalGravityComponent myModAPINaturalGravityComponent = new MyModAPINaturalGravityComponent(implementation);
		AddNaturalGravityProvider(myModAPINaturalGravityComponent);
		entity.Components.Add((MyGravityProviderComponent)myModAPINaturalGravityComponent);
		return myModAPINaturalGravityComponent;
	}

	Vector3 IMyGravityProviderSystem.CalculateArtificialGravityInPoint(Vector3D worldPoint)
	{
		return CalculateArtificialGravityInPoint(worldPoint);
	}

	float IMyGravityProviderSystem.CalculateHighestNaturalGravityMultiplierInPoint(Vector3D worldPoint)
	{
		return CalculateHighestNaturalGravityMultiplierInPoint(worldPoint);
	}

	Vector3 IMyGravityProviderSystem.CalculateNaturalGravityInPoint(Vector3D worldPoint, out float naturalGravityMultiplier)
	{
		return CalculateNaturalGravityInPoint(worldPoint, out naturalGravityMultiplier);
	}

	Vector3 IMyGravityProviderSystem.CalculateNaturalGravityInPoint(Vector3D worldPoint)
	{
		return CalculateNaturalGravityInPoint(worldPoint);
	}

	Vector3 IMyGravityProviderSystem.CalculateTotalGravityInPoint(Vector3D worldPoint)
	{
		return CalculateTotalGravityInPoint(worldPoint);
	}

	bool IMyGravityProviderSystem.DoesEntityHaveGravityProvider(IMyEntity entity)
	{
		return entity?.Components?.Get<MyGravityProviderComponent>() != null;
	}

	bool IMyGravityProviderSystem.DoesTrajectoryIntersectNaturalGravity(Vector3D start, Vector3D end, double raySize)
	{
		return DoesTrajectoryIntersectNaturalGravity(start, end, raySize);
	}

	bool IMyGravityProviderSystem.IsPositionInNaturalGravity(Vector3D position, double sphereSize)
	{
		return IsPositionInNaturalGravity(position, sphereSize);
	}

	double IMyGravityProviderSystem.GetStrongestNaturalGravityWell(Vector3D worldPosition, out IMyNaturalGravityComponent nearestProvider)
	{
		double strongestNaturalGravityWell = GetStrongestNaturalGravityWell(worldPosition, out var nearestProvider2);
		nearestProvider = nearestProvider2 as IMyNaturalGravityComponent;
		return strongestNaturalGravityWell;
	}

	void IMyGravityProviderSystem.RemoveNaturalGravity(IMyNaturalGravityComponent gravity)
	{
		RemoveNaturalGravityProvider(gravity as IMyGravityProvider);
	}

	void IMyGravityProviderSystem.RemoveNaturalGravityFromEntity(IMyEntity entity)
	{
		MyGravityProviderComponent myGravityProviderComponent = entity.Components.Get<MyGravityProviderComponent>();
		if (myGravityProviderComponent != null)
		{
			RemoveNaturalGravityProvider(myGravityProviderComponent);
			entity.Components.Remove<MyGravityProviderComponent>();
		}
	}
}
