using System;

namespace Incision.Enums
{
    [Flags]
    public enum StatusFlags
    {
        None = 0,
        Stunned = 1 << 0,
        Barrier = 1 << 1
    }
}
