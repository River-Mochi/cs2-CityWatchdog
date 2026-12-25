// <copyright file="CwdSettings.Presets.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: src/Settings/CwdSettings.Presets.cs
// Purpose: Saved notification-checkbox layouts and Mini HUD favorites for the in-city "1 | 2" preset buttons.

namespace CityWatchdog
{
    using Game.Settings;

    public partial class CwdSettings
    {
        // Click loads a slot; hold saves the current checkbox layout and Blue Star favorites.
        // Full NotificationSetting copies avoid a separate index map to maintain.
        [SettingsUIHidden]
        public NotificationSetting Preset1 { get; set; } = new NotificationSetting();

        [SettingsUIHidden]
        public NotificationSetting Preset2 { get; set; } = new NotificationSetting();

        // Unsaved slots stay dim and ignore clicks until the player saves a layout.
        [SettingsUIHidden]
        public bool Preset1Saved { get; set; }

        [SettingsUIHidden]
        public bool Preset2Saved { get; set; }

        // A separate flag distinguishes legacy checkbox-only slots from saved empty favorites.
        [SettingsUIHidden]
        public bool Preset1FavoritesSaved { get; set; }

        [SettingsUIHidden]
        public bool Preset2FavoritesSaved { get; set; }

        [SettingsUIHidden]
        public int Preset1FavoriteMaskLow { get; set; }

        [SettingsUIHidden]
        public int Preset1FavoriteMaskHigh { get; set; }

        [SettingsUIHidden]
        public int Preset1FavoriteMaskExtra { get; set; }

        [SettingsUIHidden]
        public int Preset2FavoriteMaskLow { get; set; }

        [SettingsUIHidden]
        public int Preset2FavoriteMaskHigh { get; set; }

        [SettingsUIHidden]
        public int Preset2FavoriteMaskExtra { get; set; }

        // Selected slot in the panel: 0 = none, 1 or 2.
        // Cleared when the live checkbox layout or saved favorites change.
        [SettingsUIHidden]
        public int ActivePreset { get; set; }

        // Legacy slots do not track favorites, so changing stars does not deselect them.
        internal bool ClearActivePresetIfFavoritesChanged()
        {
            bool changed = (ActivePreset == 1 && Preset1FavoritesSaved &&
                            (MiniHudFavoriteMaskLow != Preset1FavoriteMaskLow ||
                             MiniHudFavoriteMaskHigh != Preset1FavoriteMaskHigh ||
                             MiniHudFavoriteMaskExtra != Preset1FavoriteMaskExtra)) ||
                           (ActivePreset == 2 && Preset2FavoritesSaved &&
                            (MiniHudFavoriteMaskLow != Preset2FavoriteMaskLow ||
                             MiniHudFavoriteMaskHigh != Preset2FavoriteMaskHigh ||
                             MiniHudFavoriteMaskExtra != Preset2FavoriteMaskExtra));

            if (changed)
            {
                ActivePreset = 0;
            }

            return changed;
        }

        // A full settings reset also clears both preset slots.
        private void ResetPresets()
        {
            Preset1 = new NotificationSetting();
            Preset2 = new NotificationSetting();
            Preset1Saved = false;
            Preset2Saved = false;
            Preset1FavoritesSaved = false;
            Preset2FavoritesSaved = false;
            Preset1FavoriteMaskLow = 0;
            Preset1FavoriteMaskHigh = 0;
            Preset1FavoriteMaskExtra = 0;
            Preset2FavoriteMaskLow = 0;
            Preset2FavoriteMaskHigh = 0;
            Preset2FavoriteMaskExtra = 0;
            ActivePreset = 0;
        }
    }
}
