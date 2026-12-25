// <copyright file="TooltipControlSystem.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/TooltipControlSystem.cs
// Purpose: Hides the game's cursor/tool tooltips and CWD panel tooltips, including the hotkey.

namespace CityWatchdog.Systems
{
    using System;

    using CS2Shared.RiverMochi;

    using Game.Input;
    using Game.UI.Tooltip;

    public partial class TooltipControlSystem : UISystemBaseExtension
    {
        private const string kDisableAllTooltipsBindingName = "DisableAllTooltips";

        private BoolBinding m_DisableAllTooltipsBinding = null!;
        private BoolBinding m_DisableCwdTooltipsBinding = null!;
        private TooltipUISystem? m_CachedTooltipUISystem;
        private ProxyAction? m_ToggleAllTooltipsAction;

        protected override void OnCreate()
        {
            base.OnCreate();

            // Cursor/tool tooltip toggle stays session-only.
            m_DisableAllTooltipsBinding = AddBoolBindingAndTriggerBinding(
                kDisableAllTooltipsBindingName,
                false,
                OnDisableAllTooltipsToggle);

            // Legacy CWD tooltip binding; loaded settings restore tooltips.
            m_DisableCwdTooltipsBinding = AddBoolBindingAndTriggerBinding(
                nameof(CwdSettings.DisableCwdTooltips),
                CwdSettings.Instance?.DisableCwdTooltips ?? false,
                OnDisableCwdTooltipsToggle);

            m_ToggleAllTooltipsAction = EnableHotkey(CwdSettings.ToggleAllTooltipsAction);
        }

        protected override void OnUpdate()
        {
            m_ToggleAllTooltipsAction ??= EnableHotkey(CwdSettings.ToggleAllTooltipsAction);

            if (m_ToggleAllTooltipsAction?.WasReleasedThisFrame() == true)
            {
                OnDisableAllTooltipsToggle(!m_DisableAllTooltipsBinding.Value);
            }

            m_CachedTooltipUISystem ??= World.GetExistingSystemManaged<TooltipUISystem>();
            if (m_CachedTooltipUISystem == null)
            {
                return;
            }

            // Re-assert only while hiding, so CWD does not override other writers when off.
            if (m_DisableAllTooltipsBinding.Value && !m_CachedTooltipUISystem.hideTooltips)
            {
                m_CachedTooltipUISystem.hideTooltips = true;
            }
        }

        // Give the flag back if CWD set it.
        internal void RestoreTooltips()
        {
            if (m_DisableAllTooltipsBinding?.Value == true && m_CachedTooltipUISystem != null)
            {
                m_CachedTooltipUISystem.hideTooltips = false;
            }
        }

        protected override void OnDestroy()
        {
            RestoreTooltips();
            base.OnDestroy();
        }

        private void OnDisableAllTooltipsToggle(bool value)
        {
            m_DisableAllTooltipsBinding.Update(value);
            ApplyToGame(value);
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

        private void ApplyToGame(bool value)
        {
            m_CachedTooltipUISystem ??= World.GetExistingSystemManaged<TooltipUISystem>();

            if (m_CachedTooltipUISystem != null)
            {
                // Public game API; no patching needed.
                m_CachedTooltipUISystem.hideTooltips = value;
            }
        }

        private static ProxyAction? EnableHotkey(string actionName)
        {
            try
            {
                ProxyAction? action = CwdSettings.Instance?.GetAction(actionName);
                if (action != null)
                {
                    action.shouldBeEnabled = true;
                }

                return action;
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce(
                    "tooltip-hotkey-" + actionName,
                    () => $"Keybinding '{actionName}' unavailable: {ex.GetType().Name}: {ex.Message}",
                    ex);

                return null;
            }
        }
    }
}
