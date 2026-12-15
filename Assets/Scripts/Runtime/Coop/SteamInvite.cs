using System;
using System.Globalization;

namespace DestroyTheMountain.Coop
{
    // Shared by overlay callbacks and cold starts from the Steam client.
    internal static class SteamInvite
    {
        internal static string Format(ulong host,int code) =>
            FormattableString.Invariant($"+dtm_join {host} {code}");

        internal static bool TryRead(string command,out ulong host,out int code)
        {
            host=0;
            code=0;
            if (string.IsNullOrWhiteSpace(command)) return false;
            var parts=command.Split(new[]{' ','\t','"','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            int i=Array.IndexOf(parts,"+dtm_join");
            return i>=0 && i+2<parts.Length && Array.LastIndexOf(parts,"+dtm_join")==i &&
                ulong.TryParse(parts[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out host) && host!=0 &&
                parts[i+2].Length==6 && int.TryParse(parts[i+2],NumberStyles.None,CultureInfo.InvariantCulture,out code)
                && code>=100000 && code<=999999;
        }
    }
}
