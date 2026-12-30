using System;
using System.Diagnostics.CodeAnalysis;

namespace ark.net.util
{
    public static class ExtnUtil
    {
        public static bool AnyNull([NotNullWhen(false)] this string? val)
        {
            return val == null || string.IsNullOrEmpty(val) || string.IsNullOrWhiteSpace(val);
        }
    }
}
