using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace ZCinema
{
    internal static class Probe
    {
        static void Assert(bool test, string name)
        {
            if (!test) throw new Exception("Prüfung fehlgeschlagen: " + name);
        }
        static void Selection()
        {
            Assert(Setup.IsTarget(Setup.Hardware + @"\6&ABC&0&0000"), "Z-Cinéma");
            Assert(Setup.IsTarget(Setup.Hardware.ToLowerInvariant() + @"\foo"), "Kleinschreibung");
            foreach (string id in new string[] {
                null, "", Setup.Hardware, Setup.Hardware + @"\", Setup.Hardware + @"0\1",
                @"USB\VID_046D&PID_0ABA&MI_00\1", @"USB\VID_046D&PID_0A0F&MI_02\1",
                @"USB\VID_046D&PID_0A0F\1", @"HID\VID_046D&PID_0A0F&MI_00\1",
                @"USB\VID_046D&PID_0A0F&MI_00\1\2" })
                Assert(!Setup.IsTarget(id), "Fremdgerät " + id);
            var candidate = new Setup.Choice {
                Driver = new Setup.DriverInfo { Provider = "Microsoft" },
                FullPath = Setup.InfPath("wdma_usb.inf"), Match = @"usb\class_01", Section = "USBAudio"
            };
            Assert(candidate.Microsoft, "Standardtreiber");
            candidate.FullPath = @"D:\Downloads\wdma_usb.inf";
            Assert(!candidate.Microsoft, "falscher Pfad");
            candidate.FullPath = Setup.InfPath("usbmidi2.inf");
            Assert(!candidate.Microsoft, "MIDI");
            candidate.FullPath = Setup.InfPath("wdma_usb.inf");
            candidate.Driver.Provider = "Anderer";
            Assert(!candidate.Microsoft, "falscher Anbieter");
            candidate.Driver.Provider = "Microsoft";
            candidate.Section = "USBAudio.SysFx";
            Assert(!candidate.Microsoft, "falscher Abschnitt");
            Console.WriteLine("Auswahltests bestanden");
        }

        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                Selection();
                if (args.Contains("--offline")) return;
                Console.WriteLine("Sicherung " + Backup.Verified());
                Console.WriteLine("HVCI aktiv " + Integrity.Show(Integrity.Running) + ", eingestellt " + Integrity.Show(Integrity.Configured));
                using (var d = new Setup())
                {
                    Console.WriteLine("{0}   {1}   {2}   {3}   {4}", d.Id, d.Inf, d.Service, d.Started, d.Problem);
                    foreach (var c in d.Choices)
                        Console.WriteLine("{0} | {1} | {2} | {3} | MS={4} | SRS={5}", c.FullPath, c.Driver.Provider, c.Section, c.Match, c.Microsoft, c.Legacy);
                    Console.WriteLine(Program.Describe(d));
                    Console.WriteLine(String.Join(", ", d.Stack));
                    Assert(d.WindowsDriver != null && d.OriginalDriver != null, "Beide Treiberpakete");
                    Assert(!d.Confirmed || d.SrsLoaded == d.IsSrs, "Laufender Filter");
                    Console.WriteLine(Audio.Check(d.Id, false));
                }
                if (args.Contains("--layout"))
                {
                    Application.EnableVisualStyles();
                    using (var view = new MainWindow())
                    {
                        view.Inspect();
                        using (var bitmap = new Bitmap(view.ClientSize.Width, view.ClientSize.Height))
                        {
                            using (var g = Graphics.FromImage(bitmap)) g.Clear(view.BackColor);
                            foreach (Control c in view.Controls) c.DrawToBitmap(bitmap, c.Bounds);
                            bitmap.Save("layout-test.png");
                        }
                    }
                }
            }
            catch(Exception ex) {Console.WriteLine(ex); Environment.ExitCode = 1;}
        }
    }
}
