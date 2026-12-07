// <copyright file="WaterPipeNotificationIcon.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Alerts/WaterPipeNotificationIcon.cs
// Purpose: Defines water and sewage notification icon identifiers used by City Watchdog.

namespace CityWatchdog.Alerts
{
    public enum WaterPipeNotificationIcon
    {
        WaterNotification,
        DirtyWaterNotification,
        SewageNotification,
        WaterPipeNotConnectedNotification,
        SewagePipeNotConnectedNotification,
        NotEnoughWaterCapacityNotification,
        NotEnoughSewageCapacityNotification,
        NotEnoughGroundwaterNotification,
        NotEnoughSurfaceWaterNotification,
        DirtyWaterPumpNotification,
    }
}
