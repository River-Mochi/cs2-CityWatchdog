// <copyright file="DistrictMarkerControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Display-only marker suppression, including the native both-hidden gap and name-only transitions.
namespace CityWatchdog.Systems
{
    using System;
    using System.Collections.Generic;
    using Colossal.Serialization.Entities;
    using CS2Shared.RiverMochi;
    using Game;
    using Game.Areas;
    using Game.Notifications;
    using Game.Prefabs;
    using Unity.Collections;
    using Unity.Entities;

    public partial class DistrictMarkerControlSystem : GameSystemBase
    {
        private readonly List<Entity> m_MarkerPrefabs = new();
        private readonly HashSet<Entity> m_DisabledByCwd = new();
        private EntityQuery m_MarkerQuery;
        private IconClusterSystem m_IconClusterSystem = null!;
        private bool m_CityReady;
        private bool m_DiscoveryPending;
        private uint m_RequestedMask;
        private uint m_AppliedMask;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_IconClusterSystem = World.GetOrCreateSystemManaged<IconClusterSystem>();
            m_MarkerQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<PrefabData>(),
                    ComponentType.ReadOnly<AreaMarkerData>(),
                    ComponentType.ReadOnly<NotificationIconDisplayData>(),
                },
                Options = EntityQueryOptions.IgnoreComponentEnabledState,
            });
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            if (mode != GameMode.Game || purpose == Purpose.NewGame || purpose == Purpose.LoadGame)
            {
                RestoreMarkers();
                m_MarkerPrefabs.Clear();
                m_CityReady = false;
                m_DiscoveryPending = false;
                m_RequestedMask = 0;
                m_AppliedMask = 0;
            }
            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode == GameMode.Game && (purpose == Purpose.NewGame || purpose == Purpose.LoadGame))
            {
                m_CityReady = true;
                m_DiscoveryPending = true;
            }
        }

        internal void SetSuppressedMask(uint mask)
        {
            m_RequestedMask = mask;
        }

        protected override void OnUpdate()
        {
            if (!m_CityReady || m_RequestedMask == m_AppliedMask)
            {
                return;
            }

            if (m_DiscoveryPending || (m_RequestedMask != 0 && m_MarkerPrefabs.Count == 0))
            {
                DiscoverMarkers();
            }

            ApplyVisibility(m_RequestedMask);
        }

        private void DiscoverMarkers()
        {
            m_DiscoveryPending = false;
            m_MarkerPrefabs.Clear();
            try
            {
                using NativeArray<Entity> entities = m_MarkerQuery.ToEntityArray(Allocator.Temp);
                foreach (Entity entity in entities)
                {
                    AreaType type = EntityManager.GetComponentData<AreaMarkerData>(entity).m_AreaType;
                    if (type == AreaType.District || type == AreaType.OverlayDistrict)
                    {
                        m_MarkerPrefabs.Add(entity);
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-discovery", () => $"District marker discovery failed: {ex.Message}", ex);
            }
        }

        private void ApplyVisibility(uint mask)
        {
            bool changed = false;
            foreach (Entity entity in m_MarkerPrefabs)
            {
                try
                {
                    if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<NotificationIconDisplayData>(entity))
                    {
                        m_DisabledByCwd.Remove(entity);
                        continue;
                    }

                    AreaType type = EntityManager.GetComponentData<AreaMarkerData>(entity).m_AreaType;
                    uint bit = type == AreaType.OverlayDistrict ? 2u : 1u;
                    if ((mask & bit) != 0)
                    {
                        if (EntityManager.IsComponentEnabled<NotificationIconDisplayData>(entity))
                        {
                            EntityManager.SetComponentEnabled<NotificationIconDisplayData>(entity, false);
                            m_DisabledByCwd.Add(entity);
                            changed = true;
                        }
                    }
                    else if (m_DisabledByCwd.Contains(entity))
                    {
                        EntityManager.SetComponentEnabled<NotificationIconDisplayData>(entity, true);
                        m_DisabledByCwd.Remove(entity);
                        changed = true;
                    }
                }
                catch (Exception ex)
                {
                    LogUtils.WarnOnce("district-marker-visibility", () => $"District marker visibility failed: {ex.Message}", ex);
                }
            }

            m_AppliedMask = mask;
            if (changed)
            {
                RefreshClusters();
            }
        }

        internal void RestoreMarkers()
        {
            bool changed = false;
            foreach (Entity entity in m_DisabledByCwd)
            {
                try
                {
                    if (EntityManager.Exists(entity) && EntityManager.HasComponent<NotificationIconDisplayData>(entity))
                    {
                        EntityManager.SetComponentEnabled<NotificationIconDisplayData>(entity, true);
                        changed = true;
                    }
                }
                catch (Exception ex)
                {
                    LogUtils.WarnOnce("district-marker-restore", () => $"District marker restore failed: {ex.Message}", ex);
                }
            }

            m_DisabledByCwd.Clear();
            if (changed)
            {
                RefreshClusters();
            }
        }

        private void RefreshClusters()
        {
            try
            {
                m_IconClusterSystem.RecalculateClusters();
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-refresh", () => $"District marker refresh failed: {ex.Message}", ex);
            }
        }

        protected override void OnDestroy()
        {
            RestoreMarkers();
            base.OnDestroy();
        }
    }
}
