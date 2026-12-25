using System;
using System.Collections.Generic;

namespace LocalAccountLab
{
    internal sealed class CreateRequest
    {
        public string Prefix { get; set; }
        public int StartIndex { get; set; }
        public int Count { get; set; }
        public int IndexWidth { get; set; }
        public string Password { get; set; }
        public int ThreadCount { get; set; }
        public bool PasswordNeverExpires { get; set; }
        public bool DryRun { get; set; }
    }

    internal sealed class AccountPlanItem
    {
        public string UserName { get; set; }
        public string Status { get; set; }
        public string Detail { get; set; }
    }

    internal sealed class OperationResult
    {
        public string UserName { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    internal sealed class LocalAccountInfo
    {
        public string UserName { get; set; }
        public bool Enabled { get; set; }
        public string Comment { get; set; }
    }

    internal static class BuiltInAccounts
    {
        public static readonly HashSet<string> Names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Administrator",
            "Guest",
            "DefaultAccount",
            "WDAGUtilityAccount",
            "HomeGroupUser$"
        };
    }
}
