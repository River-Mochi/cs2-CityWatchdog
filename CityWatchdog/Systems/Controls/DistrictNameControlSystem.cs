// <copyright file="DistrictNameControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Owns both district visibility controls. Vanilla owns the three native modes;
// CWD only suppresses markers when both names and markers are hidden.
namespace CityWatchdog.Systems
{
    using Colossal.Serialization.Entities;
    using Game;
    using Game.Areas;
    using Game.City;
    using Game.Common;
    using Game.Simulation;
    using Game.UI.InGame;
    using Game.Tools;
    using Unity.Entities;

    public partial class DistrictNameControlSystem : UISystemBaseExtension
    {
        private const uint kCityMask = 1u;
        private const uint kParkMask = 2u;
        private CitySystem m_CitySystem = null!;
        private DistrictMarkerControlSystem m_Markers = null!;
        private DistrictVisibilityCityState m_CityState = null!;
        private EntityQuery m_ParkQuery;
        private BoolBinding m_HideNames = null!;
        private BoolBinding m_HideMarkers = null!;
        private BoolBinding m_MixedNames = null!;
        private BoolBinding m_MixedMarkers = null!;
        private bool m_CityReady;

        public override GameMode gameMode => GameMode.Game;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
            m_Markers = World.GetOrCreateSystemManaged<DistrictMarkerControlSystem>();
            m_CityState = World.GetOrCreateSystemManaged<DistrictVisibilityCityState>();
            m_ParkQuery = GetEntityQuery(ComponentType.ReadOnly<LeisureDistrict>(), ComponentType.ReadOnly<Area>(),
                ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
            m_HideNames = AddBoolBindingAndTriggerBinding(nameof(CwdSettings.HideDistrictNames), false,
                hide => SetVisibility(true, hide));
            m_HideMarkers = AddBoolBindingAndTriggerBinding(nameof(CwdSettings.HideDistrictMarkers), false,
                hide => SetVisibility(false, hide));
            m_MixedNames = AddBoolBinding("DistrictNamesMixed", false);
            m_MixedMarkers = AddBoolBinding("DistrictMarkersMixed", false);
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            if (mode != GameMode.Game || purpose == Purpose.NewGame || purpose == Purpose.LoadGame)
            {
                m_CityReady = false;
            }
            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode == GameMode.Game && (purpose == Purpose.NewGame || purpose == Purpose.LoadGame))
            {
                m_CityReady = true;
                if (TryGetBuffer(true, out DynamicBuffer<DistrictVisibilitySetting> buffer))
                {
                    SyncFromNative(buffer);
                }
            }
        }

        protected override void OnUpdate()
        {
            if (TryGetBuffer(true, out DynamicBuffer<DistrictVisibilitySetting> buffer))
            {
                SyncFromNative(buffer);
            }
        }

        private bool TryGetBuffer(bool readOnly, out DynamicBuffer<DistrictVisibilitySetting> buffer)
        {
            buffer = default;
            Entity city = m_CitySystem.City;
            if (!m_CityReady || city == Entity.Null || !EntityManager.Exists(city) ||
                !EntityManager.HasBuffer<DistrictVisibilitySetting>(city))
            {
                return false;
            }

            buffer = EntityManager.GetBuffer<DistrictVisibilitySetting>(city, readOnly);
            return true;
        }

        // The compatibility settings setter calls this synchronously. Even a same-value
        // setter call is an explicit global action, not a preference to replay each frame.
        internal bool SetVisibility(bool names, bool hide)
        {
            if (!TryGetBuffer(false, out DynamicBuffer<DistrictVisibilitySetting> buffer))
            {
                return false;
            }

            SyncFromNative(buffer);
            bool changed = SetType(buffer, DistrictVisibilityType.CityDistrict, names, hide);
            changed |= SetType(buffer, DistrictVisibilityType.LeisureDistrict, names, hide);
            SyncFromNative(buffer);
            if (changed)
            {
                World.GetExistingSystemManaged<SelectedInfoUISystem>()?.RequestUpdate();
            }

            return true;
        }

        private bool SetType(DynamicBuffer<DistrictVisibilitySetting> buffer, DistrictVisibilityType type, bool names, bool hide)
        {
            DistrictVisibilitySetting setting = DistrictVisibilityUtils.GetSetting(buffer, type);
            uint bit = DistrictVisibilityUtils.GetTypeMask(type);
            bool nameVisible = DistrictVisibilityUtils.IsNameVisible(setting.m_Mode);
            bool markerVisible = DistrictVisibilityUtils.IsMarkerVisible(setting.m_Mode) &&
                (m_CityState.BothHiddenMask & bit) == 0;
            if (names)
            {
                nameVisible = !hide;
            }
            else
            {
                markerVisible = !hide;
            }

            uint oldMask = m_CityState.BothHiddenMask;
            // MarkerOnly keeps names hidden natively and lets HC read per-type name visibility.
            m_CityState.BothHiddenMask = !nameVisible && !markerVisible ? oldMask | bit : oldMask & ~bit;
            DistrictVisibilityMode mode = nameVisible
                ? (markerVisible ? DistrictVisibilityMode.NameAndMarker : DistrictVisibilityMode.NameOnly)
                : DistrictVisibilityMode.MarkerOnly;
            if (setting.m_Mode == mode)
            {
                return oldMask != m_CityState.BothHiddenMask;
            }

            // Keep area visibility and both native scales exactly as they were.
            setting.m_Mode = mode;
            DistrictVisibilityUtils.SetSetting(buffer, setting);
            return true;
        }

        private void SyncFromNative(DynamicBuffer<DistrictVisibilitySetting> buffer)
        {
            DistrictVisibilityMode city = DistrictVisibilityUtils.GetSetting(buffer, DistrictVisibilityType.CityDistrict).m_Mode;
            DistrictVisibilityMode park = DistrictVisibilityUtils.GetSetting(buffer, DistrictVisibilityType.LeisureDistrict).m_Mode;

            // A different native mode supersedes supplemental suppression for that type.
            // Area and scale changes do not affect the extra mask.
            uint mask = m_CityState.BothHiddenMask;
            if (city != DistrictVisibilityMode.MarkerOnly)
            {
                mask &= ~kCityMask;
            }
            if (park != DistrictVisibilityMode.MarkerOnly)
            {
                mask &= ~kParkMask;
            }
            m_CityState.BothHiddenMask = mask;
            m_Markers.SetSuppressedMask(mask);

            bool cityNames = DistrictVisibilityUtils.IsNameVisible(city);
            bool parkNames = DistrictVisibilityUtils.IsNameVisible(park);
            bool cityMarkers = DistrictVisibilityUtils.IsMarkerVisible(city) && (mask & kCityMask) == 0;
            bool parkMarkers = DistrictVisibilityUtils.IsMarkerVisible(park) && (mask & kParkMask) == 0;

            // No park districts on the map: their unused setting cannot make the global
            // buttons look mixed. The global buttons still set both types for future parks.
            bool hasParks = (cityNames != parkNames || cityMarkers != parkMarkers) && !m_ParkQuery.IsEmptyIgnoreFilter;
            bool namesHidden = !cityNames && (!hasParks || !parkNames);
            bool markersHidden = !cityMarkers && (!hasParks || !parkMarkers);
            m_HideNames.Value = namesHidden;
            m_HideMarkers.Value = markersHidden;
            m_MixedNames.Value = hasParks && cityNames != parkNames;
            m_MixedMarkers.Value = hasParks && cityMarkers != parkMarkers;

            // Compatibility getters reflect the current city, without invoking the
            // explicit-action setters or saving global preferences on native changes.
            CwdSettings.Instance?.SetDistrictVisibilityState(namesHidden, markersHidden);
        }
    }
}
