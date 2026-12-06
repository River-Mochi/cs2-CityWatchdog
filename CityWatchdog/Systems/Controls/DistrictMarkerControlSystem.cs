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
    using Game.UI;
    using Unity.Collections;
    using Unity.Entities;

    public partial class DistrictMarkerControlSystem : UISystemBaseExtension
    {
        // Temporary feature-branch diagnostic; remove before publishing.
        private const bool kAuditMarkerPrefabs = true;

        private readonly List<Entity> m_MarkerPrefabs = new();
        private readonly HashSet<Entity> m_DisabledByCwd = new();
        private EntityQuery m_MarkerQuery;
        private PrefabSystem m_PrefabSystem = null!;
        private IconClusterSystem m_IconClusterSystem = null!;
        private BoolBinding m_HideMarkersBinding = null!;
        private ValueBinding<string> m_DistrictMarkerImageBinding = null!;
        private bool m_CityReady;
        private bool m_HideApplied;
        private bool m_AuditPending;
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
                m_AuditPending = false;
                m_DistrictMarkerImageBinding.Update(string.Empty);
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
            m_AuditPending = kAuditMarkerPrefabs;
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
                    if (m_AuditPending || type == AreaType.District)
                    {
                        InspectMarkerArtwork(entity, type);
                    }
                }

                if (m_AuditPending)
                {
                    LogUtils.Info($"[CWD] District marker audit: matched {m_MarkerPrefabs.Count} prefab(s).");
                    m_AuditPending = false;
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

        // Artwork lookup and diagnostics must never interrupt the actual display toggle.
        private void InspectMarkerArtwork(Entity entity, AreaType type)
        {
            try
            {
                if (!m_PrefabSystem.TryGetPrefab(entity, out NotificationIconPrefab prefab))
                {
                    if (m_AuditPending)
                    {
                        LogUtils.Info($"[CWD] District marker audit: AreaType={type} | Entity={entity} | Prefab unavailable.");
                    }
                    return;
                }

                // Use the game's URL generator, including any prefab asset hash.
                string thumbnail = ImageSystem.GetThumbnail(prefab) ?? string.Empty;
                if (type == AreaType.District)
                {
                    m_DistrictMarkerImageBinding.Update(thumbnail == "Media/Placeholder.svg" ? string.Empty : thumbnail);
                }

                if (m_AuditPending)
                {
                    string texture = prefab.m_Icon != null
                        ? $"{prefab.m_Icon.name} ({prefab.m_Icon.width}x{prefab.m_Icon.height})"
                        : "(none)";
                    LogUtils.Info($"[CWD] District marker audit: AreaType={type} | Prefab={prefab.name} | Texture={texture} | Enabled={EntityManager.IsComponentEnabled<NotificationIconDisplayData>(entity)} | Thumbnail={thumbnail}");
                    LogUtils.Info($"[CWD] District marker audit: Prefab URL={prefab.thumbnailUrl} | ImageSystem icon={ImageSystem.GetIcon(prefab)}");
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-audit", () => $"District marker audit failed: {ex.Message}", ex);
            }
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
            base.OnDestroy();
        }
    }
}
