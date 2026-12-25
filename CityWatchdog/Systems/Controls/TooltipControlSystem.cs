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

        // Flag value found before CWD took it; null while CWD is not hiding.
        private bool? m_HideTooltipsBeforeCwd;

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

            // Re-assert only while hiding, so CWD does not override other writers when off.
            if (m_DisableAllTooltipsBinding.Value)
            {
                HideTooltips();
            }
        }

        // Put back what was there before CWD, which may already have been hidden.
        internal void RestoreTooltips()
        {
            if (m_HideTooltipsBeforeCwd is bool before && m_CachedTooltipUISystem != null)
            {
                m_CachedTooltipUISystem.hideTooltips = before;
                m_HideTooltipsBeforeCwd = null;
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

            if (value)
            {
                HideTooltips();
            }
            else
            {
                RestoreTooltips();
            }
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

        private void HideTooltips()
        {
            m_CachedTooltipUISystem ??= World.GetExistingSystemManaged<TooltipUISystem>();
            if (m_CachedTooltipUISystem == null)
            {
                return;
            }

            // Public game API; no patching needed.
            m_HideTooltipsBeforeCwd ??= m_CachedTooltipUISystem.hideTooltips;
            if (!m_CachedTooltipUISystem.hideTooltips)
            {
                m_CachedTooltipUISystem.hideTooltips = true;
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
