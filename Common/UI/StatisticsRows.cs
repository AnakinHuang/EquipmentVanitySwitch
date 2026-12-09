using System;
using System.Collections.Generic;
using System.Linq;

namespace AnakinsQoL.Internal;

internal enum StatisticsValueState { Normal, Observed, Disabled, Unavailable, ExternalOwner, Partial, Suppressed, Error }

// Data-only V2 wire contract. Never infer a state from translated display text.
internal static class StatisticsRows
{
    internal static string[] Row(string id, string section, string label, string value, string tooltip,
        StatisticsValueState state = StatisticsValueState.Normal) =>
        new[] { id, section, label, value, tooltip, state.ToString() };

    internal static string[][] V1(string[][] rows) => rows.Select(r => r.Take(5).ToArray()).ToArray();
    internal static string[][] Copy(string[][] rows) => rows.Select(r => (string[])r.Clone()).ToArray();
    internal static bool TryState(string token, out StatisticsValueState state)
    {
        state = token switch
        {
            "Normal" => StatisticsValueState.Normal, "Observed" => StatisticsValueState.Observed,
            "Disabled" => StatisticsValueState.Disabled, "Unavailable" => StatisticsValueState.Unavailable,
            "ExternalOwner" => StatisticsValueState.ExternalOwner, "Partial" => StatisticsValueState.Partial,
            "Suppressed" => StatisticsValueState.Suppressed, "Error" => StatisticsValueState.Error,
            _ => (StatisticsValueState)(-1)
        };
        return (int)state >= 0;
    }
    internal static string Hex(StatisticsValueState state, string ordinary) => state switch
    {
        StatisticsValueState.Observed => "7DDC9B",
        StatisticsValueState.Disabled or StatisticsValueState.Unavailable or StatisticsValueState.ExternalOwner => "AAAAAA",
        StatisticsValueState.Partial or StatisticsValueState.Suppressed => "F0A66E",
        StatisticsValueState.Error => "FF6E6E",
        _ => ordinary
    };
    internal static string Hex(string[] row, string ordinary) =>
        row.Length == 6 && TryState(row[5], out var state) ? Hex(state, ordinary) : ordinary;
    internal static StatisticsValueState Available(bool valid) => valid ? StatisticsValueState.Normal : StatisticsValueState.Unavailable;
    internal static StatisticsValueState Enabled(bool enabled) => enabled ? StatisticsValueState.Normal : StatisticsValueState.Disabled;
    internal static StatisticsValueState Hud(string state) => state switch
    {
        "Unavailable" => StatisticsValueState.Unavailable,
        "Disabled" => StatisticsValueState.Disabled,
        "Suspended" => StatisticsValueState.Suppressed,
        _ => StatisticsValueState.Normal
    };
    private static bool Text(string value, int max, bool required = false, bool multiline = false) =>
        value != null && value.Length <= max && (!required || !string.IsNullOrWhiteSpace(value)) &&
        value.All(c => !char.IsControl(c) || (multiline && (c is '\r' or '\n' or '\t')));
    internal static bool TryCopy(object payload, int maxRows, out string[][] copy)
    {
        copy = Array.Empty<string[]>();
        if (payload is not string[][] rows || rows.Length > maxRows) return false;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
            if (row == null || row.Length != 6 || !Text(row[0],128,true) ||
                !row[0].All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-') || !ids.Add(row[0]) ||
                !Text(row[1],128) || !Text(row[2],256,true) || !Text(row[3],256) ||
                !Text(row[4],1024,multiline:true) || !TryState(row[5],out _)) return false;
        copy = Copy(rows);
        return true;
    }
}
