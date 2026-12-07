// <copyright file="ElectricityNotificationIcon.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// File: Alerts/ElectricityNotificationIcon.cs
// Purpose: Defines electricity notification icon identifiers used by City Watchdog.

namespace CityWatchdog.Alerts
{
    public enum ElectricityNotificationIcon
    {
        ElectricityNotification,
        BottleneckNotification,
        BuildingBottleneckNotification,
        NotEnoughProductionNotification,
        TransformerNotification,
        NotEnoughConnectedNotification,
        BatteryEmptyNotification,
        LowVoltageNotConnected,
        HighVoltageNotConnected,
    }
}
