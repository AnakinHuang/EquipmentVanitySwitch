using System;
using System.Linq;

namespace EquipmentVanitySwitch.Common.Diagnostics;

internal enum EquipmentEvidence { Disabled, Invalid, Suspended, ExternalOwner, Unavailable, NotObserved, Partial, Observed }

internal static class EquipmentObservationPolicy
{
    internal static EquipmentEvidence Resolve(bool requested, bool valid, bool ready, bool failed, bool observed, bool external = false) =>
        !requested ? EquipmentEvidence.Disabled : !valid ? EquipmentEvidence.Invalid :
        failed ? EquipmentEvidence.Suspended : external ? EquipmentEvidence.ExternalOwner :
        !ready ? (observed ? EquipmentEvidence.Partial : EquipmentEvidence.Unavailable) :
        observed ? EquipmentEvidence.Observed : EquipmentEvidence.NotObserved;

    internal static string CountKey(EquipmentEvidence evidence, bool hasValue) =>
        evidence == EquipmentEvidence.Observed ? (hasValue ? null : "Unavailable") :
        evidence == EquipmentEvidence.NotObserved ? "Unavailable" : evidence.ToString();

    internal static string Color(string key, string ordinary = "F29AAE") => key switch
    {
        "Disabled" or "Unavailable" or "NotObserved" or "ExternalOwner" => "AAAAAA",
        "Partial" => "F0A66E",
        "Invalid" or "Suspended" => "FF6E6E",
        "Observed" => "7DDC9B",
        _ => ordinary
    };

    internal static bool Fresh(bool observed,ulong tick,ulong now,int loadout,int current) =>
        observed && loadout==current && now>=tick && now-tick<=2;
    internal static string[][] Copy(string[][] rows) => rows.Select(row=>(string[])row.Clone()).ToArray();
    internal static string Literal(string value,int max)
    {
        if(string.IsNullOrEmpty(value) || max<=0) return "";
        string text=new(value.Select(c=>char.IsControl(c)?' ':c=='['?'［':c==']'?'］':c).ToArray());
        if(text.Length<=max) return text;
        int end=max;
        if(end>0 && char.IsHighSurrogate(text[end-1])) end--;
        return text[..end];
    }
    internal static bool ValidRows(string[][] rows)
    {
        if(rows==null || rows.Length>128) return false;
        return rows.All(r=>r!=null && r.Length==5 && r.All(x=>x!=null) &&
            r[0].Length is >0 and <=80 && r[0].All(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '_' or '-') &&
            r[1].Length is >0 and <=80 && r[2].Length is >0 and <=96 &&
            r[3].Length<=128 && r[4].Length<=384 &&
            // Preserve the stricter EVS V1 bounds. Tooltip alone may carry
            // native multiline localization, exactly as the shared V2 schema.
            r.Take(4).All(x=>x.All(c=>!char.IsControl(c))) &&
            r[4].All(c=>!char.IsControl(c) || c is '\r' or '\n' or '\t')) &&
            rows.Select(r=>r[0]).Distinct(StringComparer.Ordinal).Count()==rows.Length;
    }
}
