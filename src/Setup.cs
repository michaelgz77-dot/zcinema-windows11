using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ZCinema
{
    // One present USB audio function, never the composite parent or the HID remote.
    internal sealed class Setup : IDisposable
    {
        internal const string Hardware = @"USB\VID_046D&PID_0A0F&MI_00";
        internal const string Filter = "ZCinema_TSHD_x64";
        internal const string InboxInf = "wdma_usb.inf";
        const uint CompatibleDrivers = 2, Present = 2;
        const int NoMoreItems = 259;
        static readonly Guid Media = new Guid("4d36e96c-e325-11ce-bfc1-08002be10318");
        IntPtr devices;
        DeviceInfo device;
        bool hasList;
        internal string Id, Inf, Provider, Version, Service;
        internal string[] Filters;
        internal bool Started, RebootFlag;
        internal string[] Stack;
        internal uint Problem;
        internal readonly List<Choice> Choices = new List<Choice>();

        [StructLayout(LayoutKind.Sequential)]
        struct DeviceInfo
        {
            internal uint Size;
            internal Guid Class;
            internal uint DevInst;
            internal UIntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PropertyKey
        {
            internal Guid Group;
            internal uint Pid;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct DriverInfo
        {
            internal uint Size, DriverType;
            internal UIntPtr Reserved;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Description;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Manufacturer;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Provider;
            internal System.Runtime.InteropServices.ComTypes.FILETIME Date;
            internal ulong Version;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DriverDetail
        {
            internal uint Size;
            internal System.Runtime.InteropServices.ComTypes.FILETIME InfDate;
            internal uint CompatIDsOffset, CompatIDsLength;
            internal UIntPtr Reserved;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Section;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] internal string Path;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Description;
            internal ushort HardwareId;
        }

        [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr SetupDiGetClassDevsW(ref Guid cls, string enumerator, IntPtr window, uint flags);
        [DllImport("setupapi.dll", SetLastError=true)]
        static extern bool SetupDiEnumDeviceInfo(IntPtr set, uint index, ref DeviceInfo info);
        [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool SetupDiGetDeviceInstanceIdW(IntPtr set, ref DeviceInfo info, StringBuilder id, uint chars, IntPtr required);
        [DllImport("setupapi.dll", SetLastError=true)]
        static extern bool SetupDiBuildDriverInfoList(IntPtr set, ref DeviceInfo info, uint type);
        [DllImport("setupapi.dll", SetLastError=true)]
        static extern bool SetupDiGetDevicePropertyW(IntPtr set, ref DeviceInfo info, ref PropertyKey key,
            out uint type, [Out] byte[] buffer, uint capacity, out uint used, uint flags);
        [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool SetupDiEnumDriverInfoW(IntPtr set, ref DeviceInfo info, uint type, uint index, ref DriverInfo drv);
        [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool SetupDiGetDriverInfoDetailW(IntPtr set, ref DeviceInfo info, ref DriverInfo drv, IntPtr detail, uint bytes, out uint required);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiDestroyDriverInfoList(IntPtr set, ref DeviceInfo info, uint type);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("cfgmgr32.dll")]
        static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);
        [DllImport("newdev.dll", SetLastError=true)]
        static extern bool DiInstallDevice(IntPtr parent, IntPtr set, ref DeviceInfo info, ref DriverInfo drv, uint flags, out bool reboot);

        static Exception Error(string action, int err)
        {
            return new Win32Exception(err, action + " (0x" + err.ToString("X8") + ")  " + new Win32Exception(err).Message);
        }

        internal static bool Eq(string a, string b) { return String.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        internal static bool IsTarget(string id)
        {
            return id != null && id.StartsWith(Hardware + "\\", StringComparison.OrdinalIgnoreCase)
                && id.Length > Hardware.Length + 1 && id.IndexOf('\\', Hardware.Length + 1) < 0;
        }

        internal static string InfPath(string file)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF", file);
        }

        internal sealed class Choice
        {
            internal DriverInfo Driver;
            internal string FullPath, Section, Match;
            internal string Inf { get { return Path.GetFileName(FullPath); } }
            internal bool Microsoft
            {
                get
                {
                    return Eq(FullPath, InfPath(InboxInf)) && Eq(Section, "USBAudio")
                        && Eq(Driver.Provider, "Microsoft") && Eq(Match, @"USB\Class_01");
                }
            }
            internal bool Legacy
            {
                get
                {
                    return Regex.IsMatch(Inf, @"^oem[0-9]+\.inf$", RegexOptions.IgnoreCase)
                        && Eq(FullPath, InfPath(Inf)) && Eq(Section, "USBAudio.SysFx")
                        && Eq(Driver.Provider, "SRS Labs, Inc.") && Eq(Match, Hardware)
                        && Backup.IsOriginalInf(FullPath);
                }
            }
        }

        internal Setup()
        {
            if (IntPtr.Size != 8 || Marshal.SizeOf(typeof(DriverInfo)) != 1568 || Marshal.SizeOf(typeof(DriverDetail)) != 1584)
                throw new PlatformNotSupportedException("Windows 11 x64 wird benötigt.");
            Guid media = Media;
            devices = SetupDiGetClassDevsW(ref media, "USB", IntPtr.Zero, Present);
            if (devices == new IntPtr(-1)) throw Error("USB-Geräte", Marshal.GetLastWin32Error());
            try
            {
                for (uint i = 0; ; ++i)
                {
                    var item = new DeviceInfo { Size = (uint)Marshal.SizeOf(typeof(DeviceInfo)) };
                    if (!SetupDiEnumDeviceInfo(devices, i, ref item))
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err == NoMoreItems) break;
                        throw Error("Audio-Gerät", err);
                    }
                    var id = new StringBuilder(512);
                    if (!SetupDiGetDeviceInstanceIdW(devices, ref item, id, 512, IntPtr.Zero))
                        throw Error("Gerätekennung", Marshal.GetLastWin32Error());
                    if (!IsTarget(id.ToString()) || item.Class != Media) continue;
                    if (Id != null) throw new InvalidOperationException("Mehr als eine Z-Cinéma angeschlossen. Bitte nur eine verbinden.");
                    Id = id.ToString();
                    device = item;
                }
                if (Id == null) throw new InvalidOperationException("Keine Z-Cinéma am USB-Anschluss erkannt.");
                ReadState();
                if (!SetupDiBuildDriverInfoList(devices, ref device, CompatibleDrivers))
                    throw Error("Kompatible Treiber", Marshal.GetLastWin32Error());
                hasList = true;
                ReadChoices();
            }
            catch { Dispose(); throw; }
        }

        void ReadState()
        {
            uint status;
            if (CM_Get_DevNode_Status(out status, out Problem, device.DevInst, 0) != 0)
                throw new InvalidOperationException("Gerätestatus nicht verfügbar.");
            Started = (status & 8) != 0 && (status & 0x400) == 0 && Problem == 0;
            // The registry already reflects the new INF when PnP still has the old stack open.
            var property = new PropertyKey { Group = new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), Pid = 14 };
            byte[] buffer = new byte[8192];
            uint type, used;
            Stack = new string[0];
            if (SetupDiGetDevicePropertyW(devices, ref device, ref property, out type, buffer, (uint)buffer.Length, out used, 0)
                && type == 0x2012 && used > 0)
                Stack = Encoding.Unicode.GetString(buffer, 0, (int)used).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            property.Pid = 16;
            RebootFlag = SetupDiGetDevicePropertyW(devices, ref device, ref property, out type, buffer, (uint)buffer.Length, out used, 0)
                && type == 0x11 && used == 1 && buffer[0] != 0;
            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + Id))
            {
                if (key == null || !((string[])key.GetValue("HardwareID", new string[0])).Any(x => Eq(x, Hardware)))
                    throw new InvalidOperationException("USB-Hardware-ID nicht bestätigt.");
                Service = (string)key.GetValue("Service", "");
                Filters = (string[])key.GetValue("UpperFilters", new string[0]);
                string sub = (string)key.GetValue("Driver", "");
                if (!sub.StartsWith(Media.ToString("B") + "\\", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Keine passende Treiberklasse.");
                using (var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + sub))
                {
                    if (cls == null) throw new InvalidOperationException("Treiberzuordnung fehlt.");
                    Inf = (string)cls.GetValue("InfPath", "");
                    Provider = (string)cls.GetValue("ProviderName", "");
                    Version = (string)cls.GetValue("DriverVersion", "");
                }
            }
        }

        void ReadChoices()
        {
            for (uint i = 0; ; ++i)
            {
                var drv = new DriverInfo { Size = (uint)Marshal.SizeOf(typeof(DriverInfo)) };
                if (!SetupDiEnumDriverInfoW(devices, ref device, CompatibleDrivers, i, ref drv))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == NoMoreItems) break;
                    throw Error("Treiberliste", err);
                }
                uint need;
                bool ok = SetupDiGetDriverInfoDetailW(devices, ref device, ref drv, IntPtr.Zero, 0, out need);
                int code = Marshal.GetLastWin32Error();
                if (!ok && code != 122) throw Error("Größe der Treiberdaten", code);
                int header = Marshal.SizeOf(typeof(DriverDetail));
                if (need < header || need > 1024 * 1024) throw new InvalidDataException("Unerwartete Treiberdaten.");
                IntPtr mem = Marshal.AllocHGlobal((int)need);
                try
                {
                    Marshal.WriteInt32(mem, header);
                    uint used;
                    if (!SetupDiGetDriverInfoDetailW(devices, ref device, ref drv, mem, need, out used))
                        throw Error("Treiberdetails", Marshal.GetLastWin32Error());
                    var detail = (DriverDetail)Marshal.PtrToStructure(mem, typeof(DriverDetail));
                    int offset = Marshal.OffsetOf(typeof(DriverDetail), "HardwareId").ToInt32();
                    string ids = Marshal.PtrToStringUni(IntPtr.Add(mem, offset), ((int)need - offset) / 2);
                    Choices.Add(new Choice { Driver=drv, FullPath=detail.Path, Section=detail.Section, Match=ids.Split('\0')[0] });
                }
                finally { Marshal.FreeHGlobal(mem); }
            }
        }

        internal Choice WindowsDriver { get { return Choices.SingleOrDefault(x => x.Microsoft); } }
        internal Choice OriginalDriver { get { return Choices.SingleOrDefault(x => x.Legacy); } }
        internal bool IsMicrosoft { get { return Eq(Inf, InboxInf) && Eq(Provider, "Microsoft") && Eq(Service, "usbaudio") && Filters.Length == 0; } }
        internal bool IsSrs { get { return OriginalDriver != null && Eq(Inf, OriginalDriver.Inf) && Eq(Service, "usbaudio") && Filters.Length == 1 && Eq(Filters[0], Filter); } }
        internal bool SrsLoaded { get { return Stack.Any(n => Eq(n, @"\Driver\" + Filter)); } }
        internal bool AudioLoaded { get { return Stack.Any(n => Eq(n, @"\Driver\usbaudio")); } }
        internal bool Pending { get { return RebootFlag || (IsMicrosoft && SrsLoaded) || (IsSrs && AudioLoaded && !SrsLoaded); } }
        internal bool Confirmed { get { return Started && AudioLoaded && !Pending && (IsMicrosoft || IsSrs); } }

        internal bool Install(bool microsoft)
        {
            ReadState();
            if (Pending || (Started && !AudioLoaded))
                throw new InvalidOperationException("Zuerst den ausstehenden Gerätewechsel abschließen und erneut prüfen.");
            if (microsoft ? !IsSrs : !IsMicrosoft)
                throw new InvalidOperationException("Unerwarteter Ausgangstreiber. Kein Wechsel.");
            Choice target = microsoft ? WindowsDriver : OriginalDriver;
            if (target == null) throw new InvalidOperationException("Der Zieltreiber ist nicht im Windows-Treiberspeicher.");
            if (!Backup.Verified() || OriginalDriver == null)
                throw new InvalidOperationException("Originalpaket oder verifizierte Sicherung fehlt.");
            if (!microsoft && !Integrity.CanRestore)
                throw new InvalidOperationException("Der SRS-Filter ist mit Speicherintegrität nicht kompatibel.");
            bool reboot;
            if (!DiInstallDevice(IntPtr.Zero, devices, ref device, ref target.Driver, 0, out reboot))
                throw Error("Windows-Treiberwechsel", Marshal.GetLastWin32Error());
            return reboot;
        }

        public void Dispose()
        {
            if (devices == IntPtr.Zero || devices == new IntPtr(-1)) return;
            if (hasList) SetupDiDestroyDriverInfoList(devices, ref device, CompatibleDrivers);
            SetupDiDestroyDeviceInfoList(devices);
            devices = IntPtr.Zero;
        }
    }
}
