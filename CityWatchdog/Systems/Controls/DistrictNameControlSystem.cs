// <copyright file="DistrictNameControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Owns both district visibility controls. Vanilla owns the three native modes;
// CWD keeps hidden markers suppressed across native name visibility transitions.
namespace CityWatchdog.Systems
{
    using System;
    using Colossal.Serialization.Entities;
    using Colossal.UI.Binding;
    using CS2Shared.RiverMochi;
    using Game;
    using Game.Areas;
    using Game.City;
    using Game.Common;
    using Game.SceneFlow;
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
        private SelectedInfoUISystem m_SelectedInfo = null!;
        private TriggerBinding<int>? m_NativeModeBinding;
        private uint m_BothHiddenMask;
        private bool m_RestorePending;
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
            m_SelectedInfo = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();
            m_ParkQuery = GetEntityQuery(ComponentType.ReadOnly<LeisureDistrict>(), ComponentType.ReadOnly<Area>(),
                ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Temp>());
            m_HideNames = AddBoolBindingAndTriggerBinding(nameof(CwdSettings.HideDistrictNames), false,
                hide => SetVisibility(true, hide));
            m_HideMarkers = AddBoolBindingAndTriggerBinding(nameof(CwdSettings.HideDistrictMarkers), false,
                hide => SetVisibility(false, hide));
            m_MixedNames = AddBoolBinding("DistrictNamesMixed", false);
            m_MixedMarkers = AddBoolBinding("DistrictMarkersMixed", false);

            // Own only this additional registration; leave the vanilla handler untouched.
            // Optional: a failure here must not stop the rest of CWD from loading.
            try
            {
                TriggerBinding<int> listener = new TriggerBinding<int>("DistrictVisibilitySection", "setVisibilityMode", OnNativeModeSelected);
                GameManager.instance.userInterface.bindings.AddBinding(listener);
                m_NativeModeBinding = listener;
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-native-listener", () => $"District panel listener unavailable: {ex.Message}", ex);
            }
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            if (mode != GameMode.Game || purpose == Purpose.NewGame || purpose == Purpose.LoadGame)
            {
                m_CityReady = false;
                m_RestorePending = false;
                m_BothHiddenMask = 0;
            }
            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            if (mode == GameMode.Game && (purpose == Purpose.NewGame || purpose == Purpose.LoadGame))
            {
                m_CityReady = true;
                m_RestorePending = true;
                RestoreAndSync();
            }
        }

        protected override void OnUpdate()
        {
            RestoreAndSync();
        }

        private void RestoreAndSync()
        {
            if (TryGetBuffer(!m_RestorePending, out DynamicBuffer<DistrictVisibilitySetting> buffer))
            {
                RestorePreferences(buffer);
                SyncFromNative(buffer);
            }
        }

        private void RestorePreferences(DynamicBuffer<DistrictVisibilitySetting> buffer)
        {
            if (!m_RestorePending)
            {
                return;
            }

            m_RestorePending = false;
            CwdSettings settings = CwdSettings.Instance;
            if (settings == null)
            {
                return;
            }

            // Migrate the old global booleans if either was hidden. For a fresh install
            // with no saved choice, keep the native visibility of the first loaded city.
            int legacy = GetPreference(!settings.HideDistrictNames, !settings.HideDistrictMarkers);
            int city = settings.CityDistrictVisibilityPreference;
            int park = settings.ParkDistrictVisibilityPreference;
            bool changed = RestoreType(buffer, DistrictVisibilityType.CityDistrict, city, legacy);
            changed |= RestoreType(buffer, DistrictVisibilityType.LeisureDistrict, park, legacy);
            if (changed)
            {
                m_SelectedInfo.RequestUpdate();
            }
        }

        private bool RestoreType(DynamicBuffer<DistrictVisibilitySetting> buffer, DistrictVisibilityType type, int preference, int legacy)
        {
            if (preference < 0 || preference > 3)
            {
                if (legacy == 0)
                {
                    return false;
                }
                preference = legacy;
            }

            return WriteType(buffer, type, (preference & 1) == 0, (preference & 2) == 0);
        }

        private static int GetPreference(bool nameVisible, bool markerVisible)
        {
            return (nameVisible ? 0 : 1) | (markerVisible ? 0 : 2);
        }

        private void OnNativeModeSelected(int mode)
        {
            // Shared vanilla trigger: nothing from CWD may escape into the game's UI action.
            try
            {
                if (!Enabled || !m_CityReady || m_RestorePending || mode < 0 || mode > 2 ||
                    !TryGetBuffer(true, out _))
                {
                    return;
                }

                Entity selected = m_SelectedInfo.selectedEntity;
                if (selected == Entity.Null || !EntityManager.Exists(selected) ||
                    !EntityManager.HasComponent<Area>(selected) ||
                    (!EntityManager.HasComponent<District>(selected) && !EntityManager.HasComponent<OverlayDistrict>(selected)))
                {
                    return;
                }

                DistrictVisibilityType type = DistrictVisibilityUtils.GetVisibilityType(
                    EntityManager.HasComponent<LeisureDistrict>(selected));
                // A repeated Marker Only click is still explicit intent to show markers.
                // Clear the intent flag, but let SyncFromNative decide marker suppression
                // after the vanilla callback has applied the selected mode.
                m_BothHiddenMask &= ~DistrictVisibilityUtils.GetTypeMask(type);
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-native-mode", () => $"District panel click handling failed: {ex.Message}", ex);
            }
        }

        internal void StopVisibility()
        {
            m_CityReady = false;
            m_RestorePending = false;
            Enabled = false;
            if (m_NativeModeBinding != null)
            {
                GameManager.instance?.userInterface?.bindings.RemoveBinding(m_NativeModeBinding);
                m_NativeModeBinding = null;
            }
        }

        protected override void OnDestroy()
        {
            StopVisibility();
            base.OnDestroy();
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

            RestorePreferences(buffer);
            SyncFromNative(buffer, false);
            bool changed = SetType(buffer, DistrictVisibilityType.CityDistrict, names, hide);
            changed |= SetType(buffer, DistrictVisibilityType.LeisureDistrict, names, hide);
            SyncFromNative(buffer);
            if (changed)
            {
                m_SelectedInfo.RequestUpdate();
            }

            return true;
        }

        private bool SetType(DynamicBuffer<DistrictVisibilitySetting> buffer, DistrictVisibilityType type, bool names, bool hide)
        {
            DistrictVisibilitySetting setting = DistrictVisibilityUtils.GetSetting(buffer, type);
            uint bit = DistrictVisibilityUtils.GetTypeMask(type);
            bool nameVisible = DistrictVisibilityUtils.IsNameVisible(setting.m_Mode);
            bool markerVisible = DistrictVisibilityUtils.IsMarkerVisible(setting.m_Mode) &&
                (m_BothHiddenMask & bit) == 0;
            if (names)
            {
                nameVisible = !hide;
            }
            else
            {
                markerVisible = !hide;
            }

            return WriteType(buffer, type, nameVisible, markerVisible);
        }

        private bool WriteType(DynamicBuffer<DistrictVisibilitySetting> buffer, DistrictVisibilityType type, bool nameVisible, bool markerVisible)
        {
            DistrictVisibilitySetting setting = DistrictVisibilityUtils.GetSetting(buffer, type);
            uint bit = DistrictVisibilityUtils.GetTypeMask(type);
            uint oldMask = m_BothHiddenMask;
            // MarkerOnly keeps names hidden natively and lets HC read per-type name visibility.
            m_BothHiddenMask = !nameVisible && !markerVisible ? oldMask | bit : oldMask & ~bit;
            DistrictVisibilityMode mode = nameVisible
                ? (markerVisible ? DistrictVisibilityMode.NameAndMarker : DistrictVisibilityMode.NameOnly)
                : DistrictVisibilityMode.MarkerOnly;
            if (setting.m_Mode == mode)
            {
                return oldMask != m_BothHiddenMask;
            }

            // Keep area visibility and both native scales exactly as they were.
            setting.m_Mode = mode;
            DistrictVisibilityUtils.SetSetting(buffer, setting);
            return true;
        }

        private void SyncFromNative(DynamicBuffer<DistrictVisibilitySetting> buffer, bool savePreferences = true)
        {
            DistrictVisibilityMode city = DistrictVisibilityUtils.GetSetting(buffer, DistrictVisibilityType.CityDistrict).m_Mode;
            DistrictVisibilityMode park = DistrictVisibilityUtils.GetSetting(buffer, DistrictVisibilityType.LeisureDistrict).m_Mode;

            // A different native mode supersedes supplemental suppression for that type.
            // Area and scale changes do not affect the extra mask.
            uint mask = m_BothHiddenMask;
            if (city != DistrictVisibilityMode.MarkerOnly)
            {
                mask &= ~kCityMask;
            }
            if (park != DistrictVisibilityMode.MarkerOnly)
            {
                mask &= ~kParkMask;
            }
            m_BothHiddenMask = mask;
            bool cityNames = DistrictVisibilityUtils.IsNameVisible(city);
            bool parkNames = DistrictVisibilityUtils.IsNameVisible(park);
            bool cityMarkers = DistrictVisibilityUtils.IsMarkerVisible(city) && (mask & kCityMask) == 0;
            bool parkMarkers = DistrictVisibilityUtils.IsMarkerVisible(park) && (mask & kParkMask) == 0;

            // Native mode changes can reach the marker renderer after the UI update.
            // Keep suppression unchanged between NameOnly and CWD's both-hidden state
            // so the old marker cannot flash while names are being shown or hidden.
            uint suppressed = (cityMarkers ? 0u : kCityMask) | (parkMarkers ? 0u : kParkMask);
            m_Markers.SetSuppressedMask(suppressed);

            // No park districts on the map: their unused setting cannot make the global
            // buttons look mixed. The global buttons still set both types for future parks.
            bool hasParks = (cityNames != parkNames || cityMarkers != parkMarkers) && !m_ParkQuery.IsEmptyIgnoreFilter;
            bool namesHidden = !cityNames && (!hasParks || !parkNames);
            bool markersHidden = !cityMarkers && (!hasParks || !parkMarkers);
            m_HideNames.Value = namesHidden;
            m_HideMarkers.Value = markersHidden;
            m_MixedNames.Value = hasParks && cityNames != parkNames;
            m_MixedMarkers.Value = hasParks && cityMarkers != parkMarkers;

            // Keep HC's compatibility booleans as aggregate live mirrors.
            CwdSettings settings = CwdSettings.Instance;
            if (settings == null)
            {
                return;
            }

            settings.SetDistrictVisibilityState(namesHidden, markersHidden);
            if (savePreferences)
            {
                SavePreferences(settings, GetPreference(cityNames, cityMarkers), GetPreference(parkNames, parkMarkers));
            }
        }

        private static void SavePreferences(CwdSettings settings, int city, int park)
        {
            if (settings.CityDistrictVisibilityPreference == city &&
                settings.ParkDistrictVisibilityPreference == park)
            {
                return;
            }

            settings.CityDistrictVisibilityPreference = city;
            settings.ParkDistrictVisibilityPreference = park;
            try
            {
                settings.ApplyAndSave();
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-visibility-save", () => $"District visibility settings save failed: {ex.Message}", ex);
            }
        }
    }
}
