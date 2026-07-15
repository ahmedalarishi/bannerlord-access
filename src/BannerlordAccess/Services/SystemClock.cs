using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
