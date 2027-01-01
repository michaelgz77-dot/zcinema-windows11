using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace ZCinema
{
    // WASAPI, shared mode. No fallback to another endpoint, no volume writes.
    internal static class Audio
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class Enumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEnum
        {
            void EnumAudioEndpoints(int flow, uint state, out ICollection list);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICollection
        {
            void GetCount(out uint count);
            void Item(uint index, out IDevice device);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice
        {
            void Activate(ref Guid iid, uint context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
            void OpenPropertyStore(uint mode, out IntPtr store);
            void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IClient
        {
            void Initialize(int mode, uint flags, long duration, long period, IntPtr format, IntPtr session);
            void GetBufferSize(out uint frames);
            void GetStreamLatency(out long latency);
            void GetCurrentPadding(out uint padding);
            void IsFormatSupported(int mode, IntPtr format, out IntPtr closest);
            void GetMixFormat(out IntPtr format);
            void GetDevicePeriod(out long normal, out long min);
            void Start();
            void Stop();
            void Reset();
            void SetEventHandle(IntPtr handle);
            void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
        }
        [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IRender
        {
            void GetBuffer(uint frames, out IntPtr data);
            void ReleaseBuffer(uint frames, uint flags);
        }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume
        {
            void Register(IntPtr cb);
            void Unregister(IntPtr cb);
            void GetChannelCount(out uint count);
            void SetMasterVolumeLevel(float db, IntPtr context);
            void SetMasterVolumeLevelScalar(float level, IntPtr context);
            void GetMasterVolumeLevel(out float db);
            void GetMasterVolumeLevelScalar(out float level);
            void SetChannelVolumeLevel(uint channel, float db, IntPtr context);
            void SetChannelVolumeLevelScalar(uint channel, float level, IntPtr context);
            void GetChannelVolumeLevel(uint channel, out float db);
            void GetChannelVolumeLevelScalar(uint channel, out float level);
            void SetMute(bool mute, IntPtr context);
            void GetMute(out bool mute);
        }

        static void Release(object o) { if (o != null) Marshal.ReleaseComObject(o); }
        static T Activate<T>(IDevice device) where T : class
        {
            object obj;
            Guid guid = typeof(T).GUID;
            device.Activate(ref guid, 23, IntPtr.Zero, out obj);
            return (T)obj;
        }

        internal static string Check(string deviceId, bool audible)
        {
            var en = (IEnum)new Enumerator();
            ICollection list = null;
            IDevice normal = null;
            try
            {
                string defaultId = "";
                if (en.GetDefaultAudioEndpoint(0, 1, out normal) >= 0) normal.GetId(out defaultId);
                en.EnumAudioEndpoints(0, 1, out list);
                uint count;
                list.GetCount(out count);
                for (uint i = 0; i < count; i++)
                {
                    IDevice device;
                    list.Item(i, out device);
                    try
                    {
                        string id;
                        device.GetId(out id);
                        Guid endpoint;
                        if (!Guid.TryParse(id.Substring(id.LastIndexOf('.') + 1), out endpoint)) continue;
                        string path = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\"
                            + endpoint.ToString("B") + @"\Properties";
                        string parent = Registry.GetValue(path, "{b3f8fa53-0004-438e-9003-51a46e139bfc},2", "") as string;
                        if (!Setup.Eq(parent, "{1}." + deviceId)) continue;
                        string name = Registry.GetValue(path, "{b3f8fa53-0004-438e-9003-51a46e139bfc},6", "USB-Audio") as string;
                        var volume = Activate<IVolume>(device);
                        float level;
                        bool mute;
                        try
                        {
                            volume.GetMasterVolumeLevelScalar(out level);
                            volume.GetMute(out mute);
                        }
                        finally { Release(volume); }
                        string state = String.Format("{0}   ·   {1} %   ·   {2}   ·   {3}", name, Math.Round(level * 100),
                            mute ? "stumm" : "Ton ein", Setup.Eq(id, defaultId) ? "Standardausgabe" : "andere Standardausgabe");
                        if (audible && (mute || level == 0))
                            throw new InvalidOperationException("Die Z-Cinéma ist stumm oder auf 0 % eingestellt.");
                        return state + Environment.NewLine + Play(device, audible);
                    }
                    finally { Release(device); }
                }
                throw new InvalidOperationException("Kein aktiver Audioausgang für genau diese Z-Cinéma gefunden.");
            }
            finally { Release(normal); Release(list); Release(en); }
        }

        static string Play(IDevice device, bool audible)
        {
            IClient client = Activate<IClient>(device);
            IRender render = null;
            IntPtr fmt = IntPtr.Zero;
            try
            {
                client.GetMixFormat(out fmt);
                int channels = Marshal.ReadInt16(fmt, 2), rate = Marshal.ReadInt32(fmt, 4);
                int bits = Marshal.ReadInt16(fmt, 14), tag = (ushort)Marshal.ReadInt16(fmt);
                bool ieee = tag == 3 || (tag == 65534 && Marshal.ReadInt16(fmt, 16) >= 22 &&
                    (Guid)Marshal.PtrToStructure(IntPtr.Add(fmt, 24), typeof(Guid)) == new Guid("00000003-0000-0010-8000-00AA00389B71"));
                if (channels != 2 || rate < 8000 || rate > 384000)
                    throw new InvalidOperationException("Der Ausgang meldet kein unterstütztes Stereoformat.");
                if (audible && (!ieee || bits != 32 || Marshal.ReadInt16(fmt, 12) != 8))
                    throw new InvalidOperationException("Der Hörtest benötigt Stereo mit 32-Bit-Gleitkomma im Windows-Mixer.");
                client.Initialize(0, 0x80000, audible ? 12000000L : 1500000L, 0, fmt, IntPtr.Zero);
                uint frames;
                client.GetBufferSize(out frames);
                frames = Math.Min(frames, (uint)(audible ? rate : rate / 10));
                if (frames == 0 || (audible && frames < rate * 0.9)) throw new InvalidOperationException("Audiopuffer zu kurz.");
                object obj;
                Guid guid = typeof(IRender).GUID;
                client.GetService(ref guid, out obj);
                render = (IRender)obj;
                IntPtr data;
                render.GetBuffer(frames, out data);
                if (audible)
                {
                    // Quiet, smoothly gated test pulse per channel. No endpoint level changes.
                    var values = new float[frames * 2];
                    for (int i = 0; i < frames; ++i)
                    {
                        double time = (double)i / rate;
                        int ch = time < 0.5 ? 0 : 1;
                        double t = time - ch * 0.5 - 0.04;
                        if (t < 0 || t > 0.32) continue;
                        double gain = Math.Min(1, Math.Min(t, 0.32 - t) / 0.02);
                        values[i * 2 + ch] = (float)(0.025 * gain * Math.Sin(2 * Math.PI * 520 * t));
                    }
                    Marshal.Copy(values, 0, data, values.Length);
                }
                render.ReleaseBuffer(frames, audible ? 0u : 2u);
                client.Start();
                try
                {
                    uint pending = frames;
                    for (int i = 0; i < 100 && pending != 0; ++i)
                    {
                        Thread.Sleep(20);
                        client.GetCurrentPadding(out pending);
                    }
                    if (pending != 0) throw new InvalidOperationException("Der Audiopuffer wurde nicht vollständig abgespielt.");
                }
                finally { client.Stop(); }
                return String.Format("Stereo   ·   {0} Hz   ·   {1} Frames verarbeitet   ·   {2}", rate, frames, audible ? "links, dann rechts" : "stummer Test");
            }
            finally
            {
                if (fmt != IntPtr.Zero) Marshal.FreeCoTaskMem(fmt);
                Release(render);
                Release(client);
            }
        }
    }
}
