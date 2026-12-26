// <copyright file="TooltipControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/TooltipControlSystem.cs
// Purpose: Controls visibility of City Watchdog's own panel tooltips.

namespace CityWatchdog.Systems
{
    using System;

    using CS2Shared.RiverMochi;

    public partial class TooltipControlSystem : UISystemBaseExtension
    {
        private BoolBinding m_DisableCwdTooltipsBinding = null!;

        protected override void OnCreate()
        {
            base.OnCreate();

            // Legacy CWD tooltip binding; loaded settings restore tooltips.
            m_DisableCwdTooltipsBinding = AddBoolBindingAndTriggerBinding(
                nameof(CwdSettings.DisableCwdTooltips),
                CwdSettings.Instance?.DisableCwdTooltips ?? false,
                OnDisableCwdTooltipsToggle);
        }

        private void OnDisableCwdTooltipsToggle(bool value)
        {
            m_DisableCwdTooltipsBinding.Update(value);

            // Keep the legacy restore action compatible with the UI.
            CwdSettings? setting = CwdSettings.Instance;
            if (setting == null || setting.DisableCwdTooltips == value)
            {
                return;
            }

            setting.DisableCwdTooltips = value;

            try
            {
                setting.ApplyAndSave();
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce(
                    "save-cwd-tooltips",
                    () => $"Could not save CWD tooltip setting: {ex.GetType().Name}: {ex.Message}",
                    ex);
            }
        }
    }
}
