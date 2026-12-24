// <copyright file="DistrictVisibilityCityState.cs" company="River-Mochi">
// Copyright (c) 2026 River-Mochi. All rights reserved.
// Licensed under the GNU General Public License v3.0 or later,
// with the Cities: Skylines II Linking Exception.
// See LICENSE and LICENSE-EXCEPTION in the project root.
// This notice MUST be kept with copies or substantial portions of this code.
// ================= </copyright> ======================

// Save only the extra both-hidden state. The native city buffer saves all other settings.
// Permanent save layout: one byte, bits 0 and 1 for City and Leisure District.
// Do not rename this type or change its serialized length after publication.
namespace CityWatchdog.Systems
{
    using Colossal.Serialization.Entities;
    using Game;

    public partial class DistrictVisibilityCityState : GameSystemBase, IDefaultSerializable
    {
        internal uint BothHiddenMask { get; set; }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write((byte)(BothHiddenMask & 3u));
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out byte mask);
            BothHiddenMask = reader.context.purpose == Purpose.LoadGame ? (uint)mask & 3u : 0u;
        }

        public void SetDefaults(Context context)
        {
            BothHiddenMask = 0;
        }

        protected override void OnUpdate()
        {
            // Save data only; not scheduled for updates.
        }
    }
}
