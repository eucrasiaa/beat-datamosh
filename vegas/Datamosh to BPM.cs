// Datamosh to BPM, a VEGAS Pro script. Part of https://github.com/middeko/beat-datamosh (MIT)
// Select one or more video events, run it from Tools > Scripting, type the BPM.
// The moshed clip is added as a new take, so the original is still there.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public void FromVegas(Vegas vegas)
    {
        try { Run(vegas); }
        catch (Exception error) { MessageBox.Show(error.Message, "Datamosh to BPM", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    void Run(Vegas vegas)
    {
        List<VideoEvent> events = new List<VideoEvent>();
        foreach (Track track in vegas.Project.Tracks)
            foreach (TrackEvent item in track.Events)
            {
                VideoEvent video = item as VideoEvent;
                if (video != null && video.Selected && video.ActiveTake != null && File.Exists(video.ActiveTake.MediaPath)) events.Add(video);
            }
        if (events.Count == 0) throw new Exception("Select a video clip on the timeline first.");

        string tool = Path.Combine(Path.Combine(Path.GetDirectoryName(Script.File), "beat-datamosh"), "datamosh.mjs");
        if (!File.Exists(tool)) throw new Exception("datamosh.mjs is missing. Run INSTALL FOR VEGAS.cmd again.\n\nExpected at:\n" + tool);

        Options options = Options.Ask(events.Count);
        if (options == null) return;

        for (int i = 0; i < events.Count; i++)
        {
            VideoEvent ev = events[i];
            Take old = ev.ActiveTake;
            double rate = ev.PlaybackRate;
            double start = old.Offset.ToMilliseconds() / 1000.0;
            double length = ev.Length.ToMilliseconds() / 1000.0 * rate;
            double bpm = options.Bpm / rate;                                  // a sped up clip needs a slower grid in its own time
            if (bpm < 40 || bpm > 300) throw new Exception("This clip's playback rate is too extreme for that BPM.");

            // Line the phrases up with the song on the timeline, wherever this clip sits.
            double phrase = options.Every * 240.0 / options.Bpm;
            double first = (options.SongStart - ev.Start.ToMilliseconds() / 1000.0) % phrase;
            if (first < 0) first += phrase;

            string output = FreeName(old.MediaPath, options.Bpm);
            string args = Quote(tool) + " " + Quote(old.MediaPath) +
                " --bpm " + N(bpm) + " --every " + N(options.Every) + " --melt " + N(options.Melt) +
                " --offset " + N(first * rate) + " --start " + N(start) + " --length " + N(length) +
                " --blocks " + (options.Fine ? "fine" : "big") + " --output " + Quote(output);
            string title = events.Count > 1 ? "Clip " + (i + 1) + " of " + events.Count : "Datamoshing";
            string problem = Work.Do(title, args);
            if (problem != null)
            {
                if (problem.Length > 0) throw new Exception(problem);
                return;                                                       // cancelled
            }
            if (!File.Exists(output)) throw new Exception("No video came out. Try the script on its own to see why.");

            Media media = Media.CreateInstance(vegas.Project, output);
            VideoStream stream = media.GetVideoStreamByIndex(0);
            Take take = ev.AddTake(stream, true, "Datamosh " + N(options.Bpm) + " BPM");
            take.Offset = Timecode.FromMilliseconds(0);
        }
    }

    static string N(double value) { return Math.Round(value, 6).ToString(Inv); }
    static string Quote(string text) { return "\"" + text + "\""; }

    static string FreeName(string source, double bpm)
    {
        string folder = Path.GetDirectoryName(source), name = Path.GetFileNameWithoutExtension(source);
        for (int n = 1; ; n++)
        {
            string file = Path.Combine(folder, name + " datamosh " + N(bpm) + "bpm" + (n > 1 ? " " + n : "") + ".mp4");
            if (!File.Exists(file)) return file;
        }
    }

    class Options
    {
        public double Bpm, Every, Melt, SongStart;
        public bool Fine;

        static string Memory { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "beat-datamosh.txt"); } }

        static NumericUpDown Row(Form form, int y, string label, decimal min, decimal max, decimal value, int decimals)
        {
            form.Controls.Add(new Label { Text = label, Left = 16, Top = y + 3, Width = 210 });
            NumericUpDown box = new NumericUpDown { Left = 232, Top = y, Width = 90, Minimum = min, Maximum = max, DecimalPlaces = decimals };
            box.Value = Math.Max(min, Math.Min(max, value));
            form.Controls.Add(box);
            return box;
        }

        public static Options Ask(int count)
        {
            decimal[] last = { 140, 4, 1, 0, 1 };
            try
            {
                string[] parts = File.ReadAllText(Memory).Split(' ');
                for (int i = 0; i < last.Length && i < parts.Length; i++) last[i] = Decimal.Parse(parts[i], Inv);
            }
            catch { }
            using (Form form = new Form())
            {
                form.Text = "Datamosh to BPM";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.MaximizeBox = form.MinimizeBox = false;
                form.ClientSize = new Size(340, 222);
                NumericUpDown bpm = Row(form, 16, "BPM of the song", 40, 300, last[0], 2);
                NumericUpDown every = Row(form, 48, "Phrase length in bars", 1, 64, last[1], 0);
                NumericUpDown melt = Row(form, 80, "Bars that melt at the end", 0, 64, last[2], 0);
                NumericUpDown song = Row(form, 112, "Song starts at (seconds)", 0, 86400, last[3], 3);
                CheckBox fine = new CheckBox { Text = "Fine blocks (slower)", Left = 16, Top = 146, Width = 300, Checked = last[4] != 0 };
                Button ok = new Button { Text = count > 1 ? "Mosh " + count + " clips" : "Mosh", Left = 146, Top = 182, Width = 85, DialogResult = DialogResult.OK };
                Button no = new Button { Text = "Cancel", Left = 237, Top = 182, Width = 85, DialogResult = DialogResult.Cancel };
                form.Controls.AddRange(new Control[] { fine, ok, no });
                form.AcceptButton = ok;
                form.CancelButton = no;
                if (form.ShowDialog() != DialogResult.OK) return null;
                if (melt.Value > every.Value) throw new Exception("The melt can't be longer than the phrase.");
                try { File.WriteAllText(Memory, String.Join(" ", new string[] { bpm.Value.ToString(Inv), every.Value.ToString(Inv), melt.Value.ToString(Inv), song.Value.ToString(Inv), fine.Checked ? "1" : "0" })); }
                catch { }
                return new Options { Bpm = (double)bpm.Value, Every = (double)every.Value, Melt = (double)melt.Value, SongStart = (double)song.Value, Fine = fine.Checked };
            }
        }
    }

    // Runs the script with a small progress window. Returns null when done, "" when cancelled, or the error.
    static class Work
    {
        public static string Do(string title, string args)
        {
            string error = null;
            bool cancelled = false;
            using (Form form = new Form())
            using (Process process = new Process())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.ControlBox = false;
                form.ClientSize = new Size(340, 110);
                Label step = new Label { Text = "Starting", Left = 16, Top = 14, Width = 306 };
                ProgressBar bar = new ProgressBar { Left = 16, Top = 38, Width = 306, Height = 16, Style = ProgressBarStyle.Marquee };
                Button stop = new Button { Text = "Cancel", Left = 237, Top = 70, Width = 85 };
                form.Controls.AddRange(new Control[] { step, bar, stop });

                string own = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "beat-datamosh", "node.exe");
                process.StartInfo = new ProcessStartInfo(System.IO.File.Exists(own) ? own : "node.exe", args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                StringBuilder problems = new StringBuilder();
                string latest = "Starting";
                process.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) latest = e.Data; };
                process.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) lock (problems) problems.AppendLine(e.Data); };
                try { process.Start(); }
                catch (System.ComponentModel.Win32Exception) { return "Setup isn't finished. Run INSTALL FOR VEGAS.cmd again."; }
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                stop.Click += delegate { cancelled = true; stop.Enabled = false; KillTree(process); };
                System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 200 };
                timer.Tick += delegate { step.Text = latest; if (process.HasExited) { timer.Stop(); form.Close(); } };
                form.Shown += delegate { timer.Start(); };
                form.ShowDialog();
                timer.Dispose();
                process.WaitForExit();
                if (cancelled) return "";
                if (process.ExitCode != 0) lock (problems) error = problems.Length > 0 ? problems.ToString().Trim() : "The datamosh failed.";
            }
            return error;
        }

        static void KillTree(Process process)
        {
            try
            {
                using (Process kill = Process.Start(new ProcessStartInfo("taskkill.exe", "/PID " + process.Id + " /T /F") { UseShellExecute = false, CreateNoWindow = true }))
                    kill.WaitForExit(5000);
            }
            catch { }
        }
    }
}
