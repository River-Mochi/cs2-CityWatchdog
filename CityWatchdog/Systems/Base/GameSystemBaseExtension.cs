// <copyright file="GameSystemBaseExtension.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Systems/GameSystemBaseExtension.cs
// Purpose: Small local system base helper

namespace CityWatchdog.Systems
{
    using System;

    using Colossal.Serialization.Entities;

    using Game;

    public abstract partial class GameSystemBaseExtension : GameSystemBase
    {
        protected Type? SystemType { get; private set; }

        protected string SystemName => SystemType?.Name ?? string.Empty;

        protected GameMode Mode { get; private set; }

        protected bool InMainMenu => Mode == GameMode.MainMenu;

        protected bool InGame => Mode == GameMode.Game;

        protected bool NotInGame => !InGame;

        protected bool InEditor => Mode == GameMode.Editor;

        protected bool InGameOrEditor => Mode == GameMode.GameOrEditor;

        protected override void OnCreate()
        {
            base.OnCreate();
            SystemType = GetType();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
        }
        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            Mode = mode;
        }
    }
}
