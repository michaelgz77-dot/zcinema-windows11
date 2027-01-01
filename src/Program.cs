using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Z-Cinéma für Windows 11")]
[assembly: System.Reflection.AssemblyProduct("ZCinema-Win11")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2027 michaelgz77-dot")]
[assembly: System.Reflection.AssemblyDescription("Gerätebezogener Wechsel zwischen Microsoft USB-Audio und dem vorhandenen SRS-Paket")]
[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]

namespace ZCinema
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainWindow());
                return 0;
            }
            try
            {
                var encoding = new System.Text.UTF8Encoding(false);
                Console.SetOut(new System.IO.StreamWriter(Console.OpenStandardOutput(), encoding) { AutoFlush = true });
                Console.SetError(new System.IO.StreamWriter(Console.OpenStandardError(), encoding) { AutoFlush = true });
                if (args.Length != 1) return 87;
                using (var setup = new Setup())
                {
                    switch (args[0])
                    {
                        case "--status":
                        case "--test":
                            Console.WriteLine(Describe(setup));
                            if (args[0] == "--test") Console.WriteLine(Audio.Check(setup.Id, false));
                            return setup.Pending ? 3010 : setup.Confirmed ? 0 : 10;
                        case "--microsoft":
                        case "--srs":
                            if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) return 5;
                            return setup.Install(args[0] == "--microsoft") ? 3010 : 0;
                        default: return 87;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                Win32Exception win = ex as Win32Exception;
                return win != null && win.NativeErrorCode != 0 ? win.NativeErrorCode : 1;
            }
        }

        internal static string Describe(Setup setup)
        {
            return String.Join(Environment.NewLine, new string[] {
                "Gewählt   " + setup.Provider + "   ·   " + setup.Version + "   ·   " + setup.Inf,
                "USB-Audio   " + (setup.Started && setup.AudioLoaded ? "gestartet" : "nicht bestätigt, Code " + setup.Problem)
                    + "      |      SRS-Filter   " + (setup.SrsLoaded ? "geladen" : setup.AudioLoaded ? "nicht geladen" : "unbekannt")
                    + (setup.Pending ? "   ·   Neustart ausstehend" : ""),
                "Microsoft USB-Audio   " + (setup.WindowsDriver != null ? "verfügbar" : "fehlt")
                    + "      |      SRS-Paket   " + (setup.OriginalDriver == null ? "nicht erkannt" : setup.OriginalDriver.Inf),
                "Speicherintegrität   " + Integrity.Show(Integrity.Running)
                    + "      |      Sicherung   " + (Backup.Verified() ? "8/8 geprüft" : "nicht bestätigt")
            });
        }
    }

    internal sealed class MainWindow : Form
    {
        readonly Label title = new Label(), status = new Label(), note = new Label(), result = new Label();
        readonly Button change = new Button(), check = new Button(), tone = new Button();
        bool toMicrosoft;

        internal MainWindow()
        {
            Text = "Z-Cinéma  ·  Windows 11";
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(704, 486);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(246, 248, 250);
            ForeColor = Color.FromArgb(24, 42, 58);
            AddText(new Label(), "LOGITECH    /    Z-CINÉMA                                      USB   046D  ·  0A0F", 24, 30, 10, true);
            AddText(title, "", 53, 46, 19, true);
            AddText(status, "", 113, 100, 10, false);
            AddText(note, "", 219, 73, 10, false);
            AddText(result, "", 303, 75, 10, false);
            result.BackColor = Color.White;
            result.Padding = new Padding(10, 6, 10, 4);
            result.AccessibleName = "Prüfergebnis";
            AddButton(change, "Treiber wechseln", 28, 258, true);
            AddButton(check, "Still prüfen", 300, 166, false);
            AddButton(tone, "Links / rechts hören", 480, 196, false);
            change.Click += delegate { Switch(); };
            check.Click += delegate { Test(false); };
            tone.Click += delegate { Test(true); };
            Shown += delegate { Inspect(); };
        }

        void AddText(Label label, string text, int y, int height, float size, bool bold)
        {
            label.SetBounds(28, y, 648, height);
            label.Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular);
            label.Text = text;
            label.UseMnemonic = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(label);
        }

        void AddButton(Button b, string text, int x, int width, bool primary)
        {
            b.SetBounds(x, 403, width, 48);
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = primary ? Color.FromArgb(8, 90, 98) : Color.FromArgb(176, 194, 202);
            b.BackColor = primary ? Color.FromArgb(8, 90, 98) : Color.White;
            b.ForeColor = primary ? Color.White : ForeColor;
            Controls.Add(b);
        }

        internal void Inspect()
        {
            change.Enabled = tone.Enabled = false;
            change.Text = "Treiber wechseln";
            try
            {
                using (var d = new Setup())
                {
                    toMicrosoft = d.IsSrs;
                    title.Text = d.Pending ? "Wechsel noch nicht abgeschlossen" :
                        d.IsMicrosoft ? "Microsoft USB-Audio" : d.IsSrs ? "SRS-Filter von 2007" : "Treiberzuordnung prüfen";
                    status.Text = Program.Describe(d);
                    tone.Enabled = d.Started;
                    change.Enabled = !d.Pending && (!d.Started || d.AudioLoaded) && Backup.Verified() && d.OriginalDriver != null && d.WindowsDriver != null
                        && (d.IsSrs || (d.IsMicrosoft && Integrity.CanRestore));
                    if (!d.Pending && (d.IsMicrosoft || d.IsSrs))
                        change.Text = toMicrosoft ? "Auf Microsoft wechseln" : "Zurück zum SRS-Treiber";
                    note.Text = d.Pending
                        ? "Windows hat die neue Zuordnung gespeichert. Starte den PC nach dem Speichern deiner Arbeit neu. „Still prüfen“ testet bis dahin nur den aktuell geladenen Treiber."
                        : d.IsMicrosoft
                        ? "Teste Ton und Fernbedienung. Das alte Paket bleibt gespeichert und kann die Speicherintegrität weiterhin blockieren. Die Rückkehr zu SRS erfordert bereits ausgeschaltete Speicherintegrität."
                        : d.IsSrs
                        ? "Microsoft USB-Audio ersetzt die alte Treiberzuordnung nur an dieser Anlage. Die Logitech-App bleibt installiert. SRS-Surround und Sondertasten können entfallen."
                        : "Die Zuordnung ist nicht eindeutig. Es wird kein Treiber gewechselt.";
                    result.Text = "„Still prüfen“ testet die Wiedergabe ohne hörbares Signal.\r\n„Links / rechts hören“ spielt zwei leise Testtöne direkt an der Anlage.";
                }
            }
            catch (Exception ex)
            {
                title.Text = "Gerät nicht bereit";
                status.Text = ex.Message;
                note.Text = "USB-Anschluss prüfen und „Still prüfen“ wählen.";
                result.Text = "";
            }
        }

        void Test(bool audible)
        {
            UseWaitCursor = true;
            try
            {
                Inspect();
                using (var d = new Setup()) result.Text = Audio.Check(d.Id, audible);
            }
            catch (Exception ex) { result.Text = "Kein erfolgreicher Audiotest. " + ex.Message; }
            finally { UseWaitCursor = false; }
        }

        void Switch()
        {
            bool target = toMicrosoft;
            string question = target
                ? "Nur diese Z-Cinéma auf Microsoft USB-Audio umstellen? SRS-Surround und einzelne Fernbedienungsfunktionen können entfallen."
                : "Den alten SRS-Filter von 2007 für diese Z-Cinéma wieder einbinden? Er ist mit Speicherintegrität inkompatibel. Windows kann das Laden ablehnen.";
            if (MessageBox.Show(this, question + "\r\n\r\nVorher die Wiedergabe pausieren. Die Tonausgabe kann kurz ausfallen und Windows kann den Pegel oder die Standardausgabe ändern. Beide Treiberpakete bleiben erhalten.",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            UseWaitCursor = true;
            try
            {
                int exitCode;
                using (var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, target ? "--microsoft" : "--srs")
                    { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden }))
                {
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                }
                Inspect();
                if (exitCode == 3010)
                {
                    result.Text = "Windows meldet einen ausstehenden Neustart. Speichere deine Arbeit und starte den PC anschließend selbst neu. Danach erneut prüfen.";
                    return;
                }
                if (exitCode != 0)
                    throw new InvalidOperationException("Windows meldet 0x" + exitCode.ToString("X8") + ". " +
                        (exitCode == 1 ? "Sicherung, Treiber und Speicherintegrität erneut prüfen." : new Win32Exception(exitCode).Message));
                for (int attempt = 0; attempt < 10; ++attempt)
                {
                    Thread.Sleep(500);
                    try
                    {
                        using (var d = new Setup())
                        {
                            if (!d.Confirmed || !(target ? d.IsMicrosoft : d.IsSrs)) continue;
                            string playback = Audio.Check(d.Id, false);
                            Inspect();
                            result.Text = playback;
                            return;
                        }
                    }
                    catch (Exception) { if (attempt == 9) throw; }
                }
                Inspect();
                result.Text = "Treiberwechsel noch nicht bestätigt. Bitte Gerätestatus und Filter nach dem nächsten Neustart erneut prüfen.";
            }
            catch (Exception ex)
            {
                Inspect();
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally { UseWaitCursor = false; }
        }
    }
}
