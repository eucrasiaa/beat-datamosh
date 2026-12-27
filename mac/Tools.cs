// FFmpeg for Mac. It's fetched once, checked, and kept in ~/Library/Application Support/beat-datamosh.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;

namespace BeatDatamosh
{
    static class Tools
    {
        static readonly bool Arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        static string Url { get { return "https://ffmpeg.martin-riedl.de/download/macos/" + (Arm ? "arm64/1795207104_9.1" : "amd64/1795212433_9.1") + "/ffmpeg.zip"; } }
        static string Hash { get { return Arm ? "1f66e9a690a7f1c9e60b012379f8869c11818d1797f45b21dbb2f2564ba61ae1" : "35b3d82cccc2c1d644d49d15f5e57eb913a08ef68f798042c90eecec62c51f1e"; } }
        static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "beat-datamosh"); } }
        static bool Works(string f) { try { using (var p = Process.Start(new ProcessStartInfo(f, "-version") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })) { p.StandardOutput.ReadToEnd(); p.WaitForExit(); return p.ExitCode == 0; } } catch { return false; } }
        public static string Find()
        {
            // Yours first. Apps opened from Finder don't get the Terminal's PATH, so the usual folders are named too.
            string set = Environment.GetEnvironmentVariable("FFMPEG_PATH"), own = Path.Combine(Folder, "ffmpeg"); if (!string.IsNullOrEmpty(set) && File.Exists(set) && Works(set)) return set;
            return Installed.Find("ffmpeg", "/opt/homebrew/bin", "/usr/local/bin", "/opt/local/bin") ?? (File.Exists(own) && Works(own) ? own : null);
        }
        public static string Get(CancellationToken stop, Action<double> progress)
        {
            Directory.CreateDirectory(Folder); string zip = Path.Combine(Folder, "ffmpeg-" + Environment.ProcessId + ".zip"), part = zip + ".part", exe = Path.Combine(Folder, "ffmpeg");
            try
            {
                using (var c = new HttpClient()) using (var r = c.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, stop).GetAwaiter().GetResult())
                {
                    r.EnsureSuccessStatusCode(); long all = r.Content.Headers.ContentLength ?? 0, done = 0; int n; var b = new byte[1 << 17];
                    using (var i = r.Content.ReadAsStream(stop)) using (var o = File.Create(zip)) while ((n = i.Read(b, 0, b.Length)) > 0) { stop.ThrowIfCancellationRequested(); o.Write(b, 0, n); done += n; progress(all > 0 ? (double)done / all : 0); }
                }
                using (var f = File.OpenRead(zip)) if (Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant() != Hash) throw new Exception("the download didn't match its checksum");
                using (var a = ZipFile.OpenRead(zip)) a.Entries.First(x => x.Name == "ffmpeg").ExtractToFile(part, true);
                File.SetUnixFileMode(part, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute); File.Move(part, exe, true); return exe;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                foreach (string f in new[] { "/opt/homebrew/bin/ffmpeg", "/usr/local/bin/ffmpeg" }) if (File.Exists(f) && Works(f)) return f;
                throw new Exception("FFmpeg didn't download. Check your internet, then open the app again. (" + e.Message + ")");
            }
            finally { foreach (string f in new[] { zip, part }) try { File.Delete(f); } catch { } }
        }
    }

    // Final Cut has no scripts, but it opens this small project file, which puts the finished video in a Datamosh event.
    static class FinalCut
    {
        const string App = "/Applications/Final Cut Pro.app";
        public static bool Here { get { return Directory.Exists(App) || Environment.GetEnvironmentVariable("DATAMOSH_TEST") != null; } }
        public static string Describe(VideoInfo v, long frames)
        {
            string name = System.Security.SecurityElement.Escape(Path.GetFileNameWithoutExtension(v.Path)), long_ = frames * v.Den + "/" + v.Num + "s";
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE fcpxml>\n<fcpxml version=\"1.9\">\n  <resources>\n    <format id=\"r1\" frameDuration=\"" + v.Den + "/" + v.Num + "s\" width=\"" + v.Width + "\" height=\"" + v.Height + "\"/>\n    <asset id=\"r2\" name=\"" + name + "\" start=\"0s\" duration=\"" + long_ + "\" hasVideo=\"1\" format=\"r1\"" + (v.Audio ? " hasAudio=\"1\" audioSources=\"1\" audioChannels=\"2\" audioRate=\"48000\"" : "") + ">\n      <media-rep kind=\"original-media\" src=\"" + System.Security.SecurityElement.Escape(new Uri(v.Path).AbsoluteUri) + "\"/>\n    </asset>\n  </resources>\n  <event name=\"Datamosh\">\n    <asset-clip ref=\"r2\" name=\"" + name + "\" start=\"0s\" duration=\"" + long_ + "\" format=\"r1\"/>\n  </event>\n</fcpxml>\n";
        }
        public static void Send(Engine e, string video)
        {
            var v = e.Probe(video, CancellationToken.None); string file = Path.Combine(Path.GetTempPath(), "Datamosh " + DateTime.Now.Ticks + ".fcpxml"); File.WriteAllText(file, Describe(v, (long)Math.Floor(v.Seconds * v.Fps + .01)));
            var p = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false }; p.ArgumentList.Add("-a"); p.ArgumentList.Add(App); p.ArgumentList.Add(file); Process.Start(p);
        }
    }
}
