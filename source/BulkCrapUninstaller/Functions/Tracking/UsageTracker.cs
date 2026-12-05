/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;

namespace BulkCrapUninstaller.Functions.Tracking
{
    public sealed class UsageTracker : IDisposable
    {
        private readonly List<EventHook> _hooks = new();
        internal IEnumerable<EventHook> Hooks => _hooks;

        public UsageTracker()
        {
            UsageManager.Trackers.Add(this);
        }

        public static void AddBlacklistType(Type typeToBlacklist)
        {
        }

        public void Dispose()
        {
            UsageManager.UsageTrackerDestructionCallback(this);
        }
    }
}
