using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ZCinema
{
    internal static class Backup
    {
        // Files from this machine's original signed Logitech 1.4.2.0 distribution.
        static readonly Dictionary<string, string> Hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"ZCinema_Vista.inf", "9C05FC023BB9B98DC2178049A42688608F00F196B64E54F8746CE13F18A61E18"},
            {"zcinema_vista.cat", "A41A007B486507E4303F00FCF7DB4F3A429F7C3295C2EC9A28EA9D28BAF6FE0D"},
            {"ZCinema_SRS_amd64.sys", "567924DA9EDB271808556262DD885DA5156B4DA18ACDE6E08FB2C890588063F2"},
            {"ZCinema_SRS_APO_amd64.dll", "837E243A633D555A0A01C00B2E7CAA0549B3B29242B4569BE12A264F451F7591"},
            {"ZCinema_SRS_PropPage_amd64.dll", "CB15BD311FB9B1D80B7D571666033B2698366E343A358C56B3CC034A5A785BC7"},
            {"ZCinema_SRS_i386.sys", "39C2C2F4CD22BBD9EE449B8D56D532DB6DE8BD456609306F064AF5A0FB555949"},
            {"ZCinema_SRS_APO_i386.dll", "347B40A4ADABD68D6CBD7DB4D7FC640B0A35C9600E81A2C4E1C6536DB18ADCB3"},
            {"ZCinema_SRS_PropPage_i386.dll", "BBE6CDA53AF275D01AFD4C15FCD7ACDBC980D34F202698151BDDD27EC136B0C4"}
        };
        internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ZCinema-Win11", "Sicherung-1.4.2.0");
        static bool Matches(string path, string name)
        {
            if (!File.Exists(path)) return false;
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "") == Hashes[name];
        }
        internal static bool IsOriginalInf(string path) { return Matches(path, "ZCinema_Vista.inf"); }
        internal static bool Verified() { return Hashes.Keys.All(n => Matches(Path.Combine(Folder, n), n)); }
    }

    internal static class Integrity
    {
        [DllImport("ntdll.dll")]
        static extern int NtQuerySystemInformation(int infoClass, ref Info data, int size, IntPtr result);
        [StructLayout(LayoutKind.Sequential)]
        struct Info { internal uint Size, Options; }

        internal static bool? Running
        {
            get
            {
                var info = new Info { Size = 8 };
                if (NtQuerySystemInformation(103, ref info, 8, IntPtr.Zero) != 0) return null;
                return (info.Options & 0x400) != 0;
            }
        }
        internal static bool? Configured
        {
            get
            {
                object enabled = Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
                    "Enabled", null);
                if (!(enabled is int)) return null;
                return (int)enabled != 0;
            }
        }
        internal static bool CanRestore { get { return Running == false && Configured == false; } }
        internal static string Show(bool? b) { return b == null ? "unbekannt" : b.Value ? "ein" : "aus"; }
    }
}
