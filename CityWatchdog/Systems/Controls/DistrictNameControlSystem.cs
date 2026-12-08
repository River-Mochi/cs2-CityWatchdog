// <copyright file="DistrictNameControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/DistrictNameControlSystem.cs
// Purpose: Suppresses ordinary and leisure district label meshes without changing vanilla settings.

namespace CityWatchdog.Systems
{
    using System;
    using System.Reflection;
    using CS2Shared.RiverMochi;
    using Game.Areas;
    using Game.Rendering;

    public partial class DistrictNameControlSystem : UISystemBaseExtension
    {
        private AreaBufferSystem? m_CachedAreaBufferSystem;
        private FieldInfo? m_HasNameMeshField;
        private readonly AreaType[] m_NameTypes = { AreaType.District, AreaType.OverlayDistrict };
        private readonly object?[] m_NameAreaData = new object?[2];
        private bool m_NamesSuppressed;
        private bool m_ReflectionReady;
        private bool m_ReflectionFailed;
        private BoolBinding m_HideDistrictNamesBinding = null!;
        private bool m_CurrentlyHiding;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_CurrentlyHiding = CwdSettings.Instance?.HideDistrictNames ?? false;
            m_HideDistrictNamesBinding = AddBoolBindingAndTriggerBinding(
                nameof(CwdSettings.HideDistrictNames),
                m_CurrentlyHiding,
                OnHideDistrictNamesToggle);
        }

        // Restore vanilla's ready flag on unload so disabling CWD cannot leave names hidden.
        protected override void OnDestroy()
        {
            RestoreNameMeshes();

            base.OnDestroy();
        }

        public void SyncFromSettings()
        {
            bool value = CwdSettings.Instance?.HideDistrictNames ?? false;
            if (m_HideDistrictNamesBinding.Value != value)
            {
                m_HideDistrictNamesBinding.Update(value);
            }

            ApplySetting(value);
        }

        protected override void OnUpdate()
        {
            if (!m_ReflectionReady && !m_ReflectionFailed)
            {
                InitializeReflection();
            }

            bool settingValue = CwdSettings.Instance?.HideDistrictNames ?? false;
            if (settingValue != m_CurrentlyHiding)
            {
                if (m_HideDistrictNamesBinding.Value != settingValue)
                {
                    m_HideDistrictNamesBinding.Update(settingValue);
                }

                ApplySetting(settingValue);
            }

            if (m_CurrentlyHiding && m_ReflectionReady)
            {
                SuppressDistrictNameMesh();
            }
        }

        private void OnHideDistrictNamesToggle(bool value)
        {
            m_HideDistrictNamesBinding.Update(value);

            CwdSettings? setting = CwdSettings.Instance;
            if (setting != null)
            {
                setting.HideDistrictNames = value;
                TryPersist(setting);
            }

            ApplySetting(value);
        }

        private void ApplySetting(bool hide)
        {
            m_CurrentlyHiding = hide;
            if (!m_CurrentlyHiding)
            {
                RestoreNameMeshes();
            }
        }

        private void SuppressDistrictNameMesh()
        {
            // Finish vanilla's pending label mesh updates before suppressing each draw.
            // AreaType.OverlayDistrict is LeisureDistrict in game 1.7.0.
            m_NamesSuppressed = true;
            for (int i = 0; i < m_NameTypes.Length; i++)
            {
                if (m_NameAreaData[i] == null)
                {
                    continue;
                }

                AreaType type = m_NameTypes[i];
                try
                {
                    m_CachedAreaBufferSystem?.GetNameMesh(type, out _, out _);
                    SetHasNameMesh(i, false);
                }
                catch (Exception ex)
                {
                    LogUtils.WarnOnce(
                        $"district-name-render-filter-{type}",
                        () => $"District-name rendering filter failed for {type}: {ex.GetType().Name}: {ex.Message}",
                        ex);
                }
            }
        }

        // GetNameMesh is public, but the per-area ready flag is not. Reflection is limited
        // to this one flag so boundaries and other area labels remain untouched.
        private void InitializeReflection()
        {
            try
            {
                m_CachedAreaBufferSystem = World.GetExistingSystemManaged<AreaBufferSystem>();
                // Rendering system may not exist yet during startup, so retry next update.
                if (m_CachedAreaBufferSystem == null)
                {
                    return;
                }

                Type bufferType = typeof(AreaBufferSystem);
                Type? areaTypeDataType = bufferType.GetNestedType("AreaTypeData", BindingFlags.NonPublic);
                if (areaTypeDataType == null)
                {
                    LogUtils.WarnOnce(
                        "district-name-reflect",
                        () => "Cannot find AreaBufferSystem.AreaTypeData; district-name toggle disabled.");
                    m_ReflectionFailed = true;
                    return;
                }

                FieldInfo? arrayField = bufferType.GetField(
                    "m_AreaTypeData",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                m_HasNameMeshField = areaTypeDataType.GetField(
                    "m_HasNameMesh",
                    BindingFlags.Instance | BindingFlags.Public);

                if (arrayField == null ||
                    m_HasNameMeshField == null ||
                    m_HasNameMeshField.FieldType != typeof(bool))
                {
                    LogUtils.WarnOnce(
                        "district-name-reflect",
                        () => "District-name toggle disabled because CS2 area rendering internals changed.");
                    m_ReflectionFailed = true;
                    return;
                }

                if (arrayField.GetValue(m_CachedAreaBufferSystem) is not Array array)
                {
                    m_ReflectionFailed = true;
                    LogUtils.WarnOnce("district-name-reflect", () => "AreaTypeData array unavailable.");
                    return;
                }

                // A missing area type must not disable the other district type.
                int availableCount = 0;
                for (int i = 0; i < m_NameTypes.Length; i++)
                {
                    AreaType type = m_NameTypes[i];
                    int index = (int)type;
                    object? areaData = index >= 0 && index < array.Length ? array.GetValue(index) : null;
                    if (areaData == null || !areaTypeDataType.IsInstanceOfType(areaData))
                    {
                        LogUtils.WarnOnce(
                            $"district-name-reflect-{type}",
                            () => $"District label mesh entry unavailable for {type}; skipping this area type.");
                        continue;
                    }

                    m_NameAreaData[i] = areaData;
                    availableCount++;
                }

                m_ReflectionReady = availableCount > 0;
                m_ReflectionFailed = !m_ReflectionReady;
#if DEBUG
                if (m_ReflectionReady)
                {
                    LogUtils.Debug($"District reflection OK: {availableCount}/{m_NameTypes.Length} district label mesh entries found.");
                }
#endif
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce(
                    "district-name-init",
                    () => $"District-name reflection initialization failed: {ex.GetType().Name}: {ex.Message}",
                    ex);
                m_ReflectionFailed = true;
            }
        }

        // Restore the ready flag from the actual vanilla mesh, not an unconditional true.
        // Vanilla already baked its per-type name visibility and scale into that mesh.
        private void RestoreNameMeshes()
        {
            if (!m_NamesSuppressed || m_CachedAreaBufferSystem == null)
            {
                return;
            }

            for (int i = 0; i < m_NameTypes.Length; i++)
            {
                if (m_NameAreaData[i] == null)
                {
                    continue;
                }

                AreaType type = m_NameTypes[i];
                try
                {
                    m_CachedAreaBufferSystem.GetNameMesh(type, out var mesh, out int subMeshCount);
                    bool hasNames = false;
                    if (mesh != null)
                    {
                        int count = Math.Min(subMeshCount, mesh.subMeshCount);
                        for (int j = 0; j < count; j++)
                        {
                            hasNames |= mesh.GetSubMesh(j).vertexCount > 0;
                        }
                    }

                    SetHasNameMesh(i, hasNames);
                }
                catch (Exception ex)
                {
                    LogUtils.WarnOnce($"district-name-restore-{type}", () => $"District label restore failed for {type}: {ex.Message}", ex);
                }
            }

            m_NamesSuppressed = false;
        }

        private void SetHasNameMesh(int index, bool value)
        {
            if (m_NameAreaData[index] == null || m_HasNameMeshField == null)
            {
                return;
            }

            try
            {
                m_HasNameMeshField.SetValue(m_NameAreaData[index], value);
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce(
                    "district-name-set-mesh",
                    () => $"Setting district m_HasNameMesh failed: {ex.GetType().Name}: {ex.Message}",
                    ex);
            }
        }

        private static void TryPersist(CwdSettings setting)
        {
            try
            {
                setting.ApplyAndSave();
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce(
                    "district-name-save",
                    () => $"Failed to persist HideDistrictNames: {ex.GetType().Name}: {ex.Message}",
                    ex);
            }
        }
    }
}
