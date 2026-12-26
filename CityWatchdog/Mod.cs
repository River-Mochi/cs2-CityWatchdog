// <copyright file="Mod.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Mod.cs
// Purpose: Mod entrypoint; registers settings, localization, systems, keybindings, and the dedicated mod log.

namespace CityWatchdog
{
    using System;
    using System.Reflection;

    using CityWatchdog.Systems;

    using Colossal.IO.AssetDatabase;
    using Colossal.Localization;
    using Colossal.Logging;

    using CS2Shared.RiverMochi;

    using Game;
    using Game.Modding;
    using Game.SceneFlow;
    using Unity.Entities;

    public sealed class Mod : IMod
    {
        public const string ModName = "City Watchdog";
        public const string ModId = "CityWatchdog";
        public const string ModTag = "[CWD]";

        public static readonly string ModVersion =
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.1.0";

        public static readonly ILog s_Log =
            LogManager.GetLogger(ModId).SetShowsErrorsInUI(false);

        internal static CwdSettings? Settings { get; private set; }

        private static bool s_BannerLogged;

        public void OnLoad(UpdateSystem updateSystem)
        {
            LogUtils.Configure(ModId, s_Log);
            ShellOpen.Configure(s_Log, ModId, ModTag);

            if (!s_BannerLogged)
            {
                s_BannerLogged = true;

#if DEBUG
                LogUtils.Info($"{ModName} v{ModVersion} DEBUG loaded");
#else
                LogUtils.Info($"{ModName} v{ModVersion} loaded");
#endif
            }

            if (GameManager.instance == null)
            {
                LogUtils.Warn($"{ModTag} GameManager.instance is null; {ModName} cannot initialize.");
                return;
            }

            CwdSettings setting = new(this);
            Settings = CwdSettings.Instance = setting;

            try
            {
                LocalizationManager? localizationManager =
                    GameManager.instance.localizationManager;

                if (localizationManager == null)
                {
                    LogUtils.Warn(
                        $"{ModTag} LocalizationManager is null; locale sources were not registered.");
                }
                else
                {
                    // Options UI strings.
                    localizationManager.AddSource("en-US", new LocaleEN(setting));
                    localizationManager.AddSource("fr-FR", new LocaleFR(setting));
                    localizationManager.AddSource("es-ES", new LocaleES(setting));
                    localizationManager.AddSource("de-DE", new LocaleDE(setting));
                    localizationManager.AddSource("it-IT", new LocaleIT(setting));
                    localizationManager.AddSource("ja-JP", new LocaleJA(setting));
                    localizationManager.AddSource("ko-KR", new LocaleKO(setting));
                    localizationManager.AddSource("pl-PL", new LocalePL(setting));
                    localizationManager.AddSource("pt-BR", new LocalePT_BR(setting));
                    localizationManager.AddSource("pt-PT", new LocalePT_PT(setting));
                    localizationManager.AddSource("zh-HANS", new LocaleZH_HANS(setting));
                    localizationManager.AddSource("zh-HANT", new LocaleZH_HANT(setting));
                    localizationManager.AddSource("th-TH", new LocaleTH(setting));
                    localizationManager.AddSource("vi-VN", new LocaleVI(setting));
                    localizationManager.AddSource("tr-TR", new LocaleTR(setting));
                }
            }
            catch (Exception ex)
            {
                LogUtils.Error(
                    $"{ModTag} Options localization registration failed: " +
                    $"{ex.GetType().Name}: {ex.Message}",
                    ex);
            }

            // Custom in-city React UI strings from embedded lang/*.json.
            InCityLocalization.LoadEmbeddedJsonTranslations(ModId, ModTag);

            try
            {
                AssetDatabase.global.LoadSettings(
                    ModId,
                    setting,
                    new CwdSettings(this));
            }
            catch (Exception ex)
            {
                LogUtils.Error(
                    $"{ModTag} Settings load failed: {ex.GetType().Name}: {ex.Message}",
                    ex);
            }

            setting.NormalizeLoadedSettings();

            try
            {
                setting.RegisterInOptionsUI();
            }
            catch (Exception ex)
            {
                LogUtils.Error(
                    $"{ModTag} Options UI registration failed: " +
                    $"{ex.GetType().Name}: {ex.Message}",
                    ex);
            }

            try
            {
                setting.RegisterKeyBindings();
            }
            catch (Exception ex)
            {
                LogUtils.Error(
                    $"{ModTag} Keybinding registration failed: " +
                    $"{ex.GetType().Name}: {ex.Message}",
                    ex);
            }

            // One failing system must not stop the others, above all the notification systems.
            Schedule<CityWatchdogUISystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<EditorQuickControlsUISystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<TooltipControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<RoadNameControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<DistrictNameControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<DistrictMarkerControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<RoadArrowControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<InterfaceScaleControlSystem>(updateSystem, SystemUpdatePhase.UIUpdate);
            Schedule<AlertIconSystem>(updateSystem, SystemUpdatePhase.ModificationEnd);
        }

        // UpdateAt creates the system, so this also catches an exception thrown by its OnCreate.
        private static void Schedule<T>(UpdateSystem updateSystem, SystemUpdatePhase phase)
            where T : ComponentSystemBase
        {
            try
            {
                updateSystem.UpdateAt<T>(phase);
            }
            catch (Exception ex)
            {
                LogUtils.Error(
                    $"{ModTag} {typeof(T).Name} failed to start: " +
                    $"{ex.GetType().Name}: {ex.Message}",
                    ex);
            }
        }

        public void OnDispose()
        {
            try
            {
                TooltipControlSystem? tooltips = World.DefaultGameObjectInjectionWorld?
                    .GetExistingSystemManaged<TooltipControlSystem>();
                if (tooltips != null)
                {
                    tooltips.Enabled = false;
                    tooltips.RestoreTooltips();
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("tooltip-dispose", () => $"Tooltip cleanup failed: {ex.Message}", ex);
            }

            try
            {
                DistrictNameControlSystem? visibility = World.DefaultGameObjectInjectionWorld?
                    .GetExistingSystemManaged<DistrictNameControlSystem>();
                if (visibility != null)
                {
                    visibility.StopVisibility();
                }

                DistrictMarkerControlSystem? markers = World.DefaultGameObjectInjectionWorld?
                    .GetExistingSystemManaged<DistrictMarkerControlSystem>();
                if (markers != null)
                {
                    markers.Enabled = false;
                    markers.RestoreMarkers();
                }
            }
            catch (Exception ex)
            {
                LogUtils.WarnOnce("district-marker-dispose", () => $"District marker cleanup failed: {ex.Message}", ex);
            }
            Settings?.UnregisterInOptionsUI();
            Settings = null;
        }
    }
}
