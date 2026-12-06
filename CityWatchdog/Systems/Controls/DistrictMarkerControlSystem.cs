// <copyright file="DistrictMarkerControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the MIT License. You may not use this file except in compliance with this License.
// See LICENSE file in the project root for full license information.
// This notice and the MIT License notice must be kept with
// all copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/Controls/DistrictMarkerControlSystem.cs
// Purpose: Global display-only suppression of City and Park district marker prefabs.

namespace CityWatchdog.Systems
{
    using System;
    using System.Collections.Generic;
    using Colossal.Serialization.Entities;
    using Colossal.UI.Binding;
    using CS2Shared.RiverMochi;
    using Game;
    using Game.Areas;
    using Game.Notifications;
    using Game.Prefabs;
    using UnityEngine;
    using Unity.Collections;
    using Unity.Entities;

    public partial class DistrictMarkerControlSystem : UISystemBaseExtension
    {
        private const string kMarkerImagePath = "/citywatchdog-district-marker";
        private const string kMarkerImageUrl = "live://citywatchdog/citywatchdog-district-marker";

        private readonly List<Entity> m_MarkerPrefabs = new();
        private readonly HashSet<Entity> m_DisabledByCwd = new();
        private EntityQuery m_MarkerQuery;
        private PrefabSystem m_PrefabSystem = null!;
        private IconClusterSystem m_IconClusterSystem = null!;
        private BoolBinding m_HideMarkersBinding = null!;
        private ValueBinding<string> m_DistrictMarkerImageBinding = null!;
        private bool m_CityReady;
        private bool m_HideApplied;
        private Colossal.UI.UserImagesManager? m_UserImagesManager;
        private Texture2D? m_MarkerTexture;
        private bool m_DiscoveryPending;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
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

            m_HideMarkersBinding = AddBoolBindingAndTriggerBinding(
                nameof(CwdSettings.HideDistrictMarkers),
                CwdSettings.Instance?.HideDistrictMarkers ?? false,
                OnHideMarkersToggle);
            m_DistrictMarkerImageBinding = AddValueBinding("DistrictMarkerImage", string.Empty);
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            if (mode != GameMode.Game || purpose == Purpose.NewGame || purpose == Purpose.LoadGame)
            {
                RestoreMarkers();
                m_MarkerPrefabs.Clear();
                m_CityReady = false;
                m_HideApplied = false;
                m_DiscoveryPending = false;
                ReleaseMarkerArtwork();
            }

            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode != GameMode.Game || (purpose != Purpose.NewGame && purpose != Purpose.LoadGame))
            {
                return;
            }

            // Entity IDs are local to the loaded world.
            m_MarkerPrefabs.Clear();
            m_DisabledByCwd.Clear();
            m_CityReady = true;
            m_HideApplied = false;
            m_DiscoveryPending = true;
        }

        protected override void OnUpdate()
        {
            if (!m_CityReady)
            {
                return;
            }

            bool hide = CwdSettings.Instance?.HideDistrictMarkers ?? false;
            if (m_HideMarkersBinding.Value != hide)
            {
                m_HideMarkersBinding.Update(hide);
            }

            // Discover once after load, and retry on a player toggle if discovery was incomplete.
            if (m_DiscoveryPending || hide != m_HideApplied)
            {
                if (m_DiscoveryPending || m_MarkerPrefabs.Count == 0)
                {
                    DiscoverMarkers();
                }

                ApplyVisibility(hide);
            }
        }

        private void OnHideMarkersToggle(bool hide)
        {
            m_HideMarkersBinding.Update(hide);
            CwdSettings? settings = CwdSettings.Instance;
            if (settings != null)
            {
                settings.HideDistrictMarkers = hide;
                try
                {
                    settings.ApplyAndSave();
                }
                catch (Exception ex)
                {
                    LogUtils.WarnOnce("district-marker-save", () => $"District marker setting save failed: {ex.Message}", ex);
                }
            }

            if (!m_CityReady)
            {
                return;
            }

            if (m_DiscoveryPending || m_MarkerPrefabs.Count == 0)
            {
                DiscoverMarkers();
            }

            ApplyVisibility(hide);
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
                    if (type != AreaType.District && type != AreaType.OverlayDistrict)
                    {
                        continue;
                    }

                    m_MarkerPrefabs.Add(entity);
                    if (type == AreaType.District)
                    {
                        RegisterMarkerArtwork(entity);
                    }
                }

                if (m_MarkerPrefabs.Count == 0)
                {
                    LogUtils.WarnOnce("district-marker-none", () => "No district marker prefabs found; marker toggle will retry on the next click.");
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-discovery", () => $"District marker discovery failed: {ex.Message}", ex);
            }
        }

        // Borrow the game texture; Cohtml owns only its image registration.
        private void RegisterMarkerArtwork(Entity entity)
        {
            try
            {
                if (!m_PrefabSystem.TryGetPrefab(entity, out NotificationIconPrefab prefab) ||
                    prefab.m_Icon == null || Colossal.UI.UIManager.instance == null)
                {
                    return;
                }

                Colossal.UI.UserImagesManager? manager = Colossal.UI.UIManager.defaultUISystem?.userImagesManager;
                if (manager == null)
                {
                    return;
                }

                if (m_UserImagesManager != manager)
                {
                    ReleaseMarkerArtwork();
                    m_UserImagesManager = manager;
                    manager.AllocateUserImageData += AllocateMarkerImage;
                }

                m_MarkerTexture = prefab.m_Icon;
                m_DistrictMarkerImageBinding.Update(kMarkerImageUrl);
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-artwork", () => $"District marker artwork unavailable: {ex.Message}", ex);
            }
        }

        private cohtml.Net.ResourceResponse.UserImageData? AllocateMarkerImage(string name, int width, int height)
        {
            if (!string.Equals(name, kMarkerImagePath, StringComparison.Ordinal) ||
                m_MarkerTexture == null || m_UserImagesManager == null)
            {
                return null;
            }

            return m_UserImagesManager.GetUserImageData(
                m_MarkerTexture,
                Colossal.UI.UserImagesManager.ResourceType.Unmanaged,
                isDynamic: false);
        }

        private void ReleaseMarkerArtwork()
        {
            m_DistrictMarkerImageBinding.Update(string.Empty);
            if (m_UserImagesManager != null)
            {
                m_UserImagesManager.AllocateUserImageData -= AllocateMarkerImage;
                m_UserImagesManager = null;
            }

            // Never destroy or forcibly unregister a game-owned texture.
            m_MarkerTexture = null;
        }

        private void ApplyVisibility(bool hide)
        {
            if (!hide)
            {
                RestoreMarkers();
                m_HideApplied = false;
                return;
            }

            bool changed = false;
            try
            {
                foreach (Entity entity in m_MarkerPrefabs)
                {
                    if (!EntityManager.Exists(entity) ||
                        !EntityManager.HasComponent<NotificationIconDisplayData>(entity) ||
                        !EntityManager.IsComponentEnabled<NotificationIconDisplayData>(entity))
                    {
                        continue;
                    }

                    EntityManager.SetComponentEnabled<NotificationIconDisplayData>(entity, false);
                    m_DisabledByCwd.Add(entity);
                    changed = true;
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-hide", () => $"District marker hiding failed: {ex.Message}", ex);
            }

            m_HideApplied = true;
            if (changed)
            {
                RefreshClusters();
            }
        }

        private void RestoreMarkers()
        {
            if (m_DisabledByCwd.Count == 0)
            {
                return;
            }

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
            ReleaseMarkerArtwork();
            base.OnDestroy();
        }
    }
}
