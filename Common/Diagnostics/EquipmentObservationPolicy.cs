using System;
using System.Linq;

namespace EquipmentVanitySwitch.Common.Diagnostics;

internal static class EquipmentObservationPolicy
{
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
            r.All(x=>x.All(c=>!char.IsControl(c)))) &&
            rows.Select(r=>r[0]).Distinct(StringComparer.Ordinal).Count()==rows.Length;
    }
}
