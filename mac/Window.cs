// The Mac window. It looks and works like the Windows one.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using Melts = BeatDatamosh.Styles;

namespace BeatDatamosh
{
    static class Look
    {
        static IBrush B(string c) { return new SolidColorBrush(Color.Parse(c)).ToImmutable(); }
        public static readonly IBrush Plastic = B("#cbc9d6"), Bruise = B("#2d1a3f"), Lip = B("#c1081a"), Deep = B("#98000f"), Bone = B("#f3f1f6"), Vein = B("#5f4b74"), Line = B("#a39fb3"), Dusk = B("#8f8c9b");
        public static readonly FontFamily Body = new FontFamily("avares://Datamosh/redaction-10.ttf#Redaction 10"), Torn = new FontFamily("avares://Datamosh/redaction-50.ttf#Redaction 50");
        public static FormattedText Text(string t, double px, IBrush c, FontFamily f = null) { return new FormattedText(t ?? "", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(f ?? Body), px, c); }
        public static TextBlock Note(string t, double px, IBrush c, FontFamily f = null) { return new TextBlock { Text = t, FontSize = px, Foreground = c, FontFamily = f ?? Body, TextWrapping = TextWrapping.Wrap }; }
    }

    class Track : Control
    {
        readonly string name; readonly string[] steps; int at; readonly int first; public Func<int, string> Words; public event Action Moved;
        public Track(string name, string[] steps, int start) { this.name = name; this.steps = steps; at = first = start; Height = 47; Focusable = true; Cursor = new Cursor(StandardCursorType.Hand); }
        public int At { get { return at; } set { int v = Math.Max(0, Math.Min(steps.Length - 1, value)); if (v == at) return; at = v; InvalidateVisual(); if (Moved != null) Moved(); } }
        public void Reset() { At = first; }
        public override void Render(DrawingContext g)
        {
            double w = Bounds.Width, y = 35, n = Math.Max(1, steps.Length - 1), x = (w - 14) * at / n; IBrush ink = IsEffectivelyEnabled ? Look.Bruise : Look.Line; g.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            g.DrawText(Look.Text(name, 17, ink), new Point(0, 2)); var v = Look.Text(Words != null ? Words(at) : steps[at], 17, IsEffectivelyEnabled ? Look.Vein : Look.Line); g.DrawText(v, new Point(w - v.Width, 2));
            g.FillRectangle(Look.Line, new Rect(0, y, w, 1)); g.FillRectangle(ink, new Rect(0, y - 1, x, 3)); g.FillRectangle(IsEffectivelyEnabled ? Look.Lip : Look.Line, new Rect(x, y - 7, 14, 15)); if (IsFocused) g.DrawRectangle(new Pen(Look.Vein, 1), new Rect(x - 3.5, y - 10.5, 21, 22));
        }
        void Drag(PointerEventArgs e) { At = (int)Math.Round((e.GetPosition(this).X - 7) / Math.Max(1, Bounds.Width - 14) * (steps.Length - 1)); }
        protected override void OnPointerPressed(PointerPressedEventArgs e) { Focus(); e.Pointer.Capture(this); Drag(e); }
        protected override void OnPointerMoved(PointerEventArgs e) { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) Drag(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Left) At--; else if (e.Key == Key.Right) At++; else if (e.Key == Key.Home) At = 0; else if (e.Key == Key.End) At = steps.Length - 1; else { base.OnKeyDown(e); return; } e.Handled = true; }
        protected override void OnGotFocus(GotFocusEventArgs e) { InvalidateVisual(); base.OnGotFocus(e); } protected override void OnLostFocus(Avalonia.Interactivity.RoutedEventArgs e) { InvalidateVisual(); base.OnLostFocus(e); }
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e) { if (e.Property == IsEffectivelyEnabledProperty) InvalidateVisual(); base.OnPropertyChanged(e); }
    }

    class Press : Control
    {
        string text; readonly bool loud; readonly double px; bool over; double fill = -1; public event Action Click;
        public Press(string text, bool loud, double px) { this.text = text; this.loud = loud; this.px = px; Focusable = true; Height = loud ? 54 : 28; Cursor = new Cursor(StandardCursorType.Hand); if (!loud) HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Center; }
        public void Say(string t) { text = t; InvalidateMeasure(); InvalidateVisual(); } public double Fill { set { fill = value; InvalidateVisual(); } }
        protected override Size MeasureOverride(Size s) { return new Size(loud ? 0 : Look.Text(text, px, Look.Bruise).Width + 4, Height); }
        public override void Render(DrawingContext g)
        {
            double w = Bounds.Width, h = Bounds.Height; bool on = IsEffectivelyEnabled; var t = Look.Text(text, px, loud ? Brushes.White : on ? Look.Bruise : Look.Line); double x = (w - t.Width) / 2, y = (h - t.Height) / 2;
            g.FillRectangle(!loud ? Brushes.Transparent : fill >= 0 ? Look.Vein : !on ? Look.Line : over ? Look.Deep : Look.Lip, new Rect(Bounds.Size)); if (loud && fill >= 0) { double n = Math.Max(1, Math.Floor(w / 13)); g.FillRectangle(Look.Lip, new Rect(0, 0, Math.Round(fill * n) * w / n, h)); }
            g.DrawText(t, new Point(x, y)); if (!loud) g.FillRectangle(on ? Look.Bruise : Look.Line, new Rect(x, y + t.Height - 1, t.Width, 1)); if (IsFocused) g.DrawRectangle(new Pen(Look.Bruise, 1), new Rect(.5, .5, w - 1, h - 1));
        }
        protected override void OnPointerEntered(PointerEventArgs e) { over = true; InvalidateVisual(); } protected override void OnPointerExited(PointerEventArgs e) { over = false; InvalidateVisual(); }
        protected override void OnPointerPressed(PointerPressedEventArgs e) { if (Click != null) Click(); e.Handled = true; }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Space || e.Key == Key.Enter) { if (Click != null) Click(); e.Handled = true; } else base.OnKeyDown(e); }
        protected override void OnGotFocus(GotFocusEventArgs e) { InvalidateVisual(); base.OnGotFocus(e); } protected override void OnLostFocus(Avalonia.Interactivity.RoutedEventArgs e) { InvalidateVisual(); base.OnLostFocus(e); }
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e) { if (e.Property == IsEffectivelyEnabledProperty) InvalidateVisual(); base.OnPropertyChanged(e); }
    }

    class NumberBox : TextBox
    {
        protected override Type StyleKeyOverride { get { return typeof(TextBox); } }
        readonly double min, max; double value; public event Action Moved;
        public NumberBox(double v, double min, double max, double px) { value = v; this.min = min; this.max = max; Text = Show(v); FontFamily = Look.Body; FontSize = px; Background = Look.Bone; Foreground = Look.Bruise; BorderThickness = new Thickness(0); Padding = new Thickness(10, 4); VerticalContentAlignment = VerticalAlignment.Center; }
        static string Show(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
        public double Value { get { return value; } set { double v = Math.Max(min, Math.Min(max, Math.Round(value, 3))); Text = Show(v); if (v == this.value) return; this.value = v; if (Moved != null) Moved(); } }
        void Take() { double v; if (double.TryParse((Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) Value = v; else Text = Show(value); }
        protected override void OnLostFocus(Avalonia.Interactivity.RoutedEventArgs e) { Take(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Enter) { Take(); SelectAll(); e.Handled = true; } else if (e.Key == Key.Up) { Value = value + 1; e.Handled = true; } else if (e.Key == Key.Down) { Value = value - 1; e.Handled = true; } else base.OnKeyDown(e); }
    }

    // Plays the moshed frames. While it's held, it plays the footage as it was.
    class Picture : Control
    {
        List<byte[]> after, before; int w, h, shown = -1; double fps; WriteableBitmap bmp; readonly Stopwatch clock = new Stopwatch(); bool held, was, loud = true; string busy, wav; Process sound; public event Action Ask;
        public Picture() { Focusable = true; ClipToBounds = true; new DispatcherTimer(TimeSpan.FromMilliseconds(15), DispatcherPriority.Render, delegate { Step(); }).Start(); }
        public bool Has { get { return after != null; } } public string Busy { get { return busy; } } public bool Loud { get { return loud; } set { loud = value; Restart(); } }
        public void Say(string s) { busy = s; InvalidateVisual(); }
        public void Show(List<byte[]> a, List<byte[]> b, int w, int h, double fps, string wav) { Hush(); after = a; before = b; this.fps = fps; this.wav = wav; shown = -1; if (bmp == null || this.w != w || this.h != h) { bmp = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque); this.w = w; this.h = h; } Restart(); }
        public void Clear() { Hush(); after = before = null; InvalidateVisual(); }
        public void Hush() { if (sound != null) { try { sound.Kill(); } catch { } sound.Dispose(); sound = null; } clock.Stop(); }
        void Play() { if (!loud || wav == null || !OperatingSystem.IsMacOS()) return; try { var p = new ProcessStartInfo("/usr/bin/afplay") { UseShellExecute = false }; p.ArgumentList.Add(wav); sound = Process.Start(p); } catch { sound = null; } }
        public void Restart() { Hush(); if (after == null) return; Play(); clock.Restart(); }
        void Step()
        {
            if (after == null || after.Count == 0 || !clock.IsRunning) return; if (clock.Elapsed.TotalSeconds * fps >= after.Count) Restart();
            var set = held && before != null && before.Count > 0 ? before : after; int i = Math.Min((int)(clock.Elapsed.TotalSeconds * fps), after.Count - 1); if (i == shown && was == held) return; shown = i; was = held; var f = set[Math.Min(i, set.Count - 1)];
            using (var d = bmp.Lock()) { var row = new byte[w * 4]; for (int y = 0; y < h; y++) { int s = y * w * 3; for (int x = 0, t = 0; x < w; x++, t += 4) { row[t] = f[s++]; row[t + 1] = f[s++]; row[t + 2] = f[s++]; row[t + 3] = 255; } Marshal.Copy(row, 0, d.Address + y * d.RowBytes, row.Length); } }
            InvalidateVisual();
        }
        public override void Render(DrawingContext g)
        {
            double W = Bounds.Width, H = Bounds.Height; g.FillRectangle(Look.Dusk, new Rect(Bounds.Size));
            if (after != null) { double k = Math.Min(W / w, H / h); g.DrawImage(bmp, new Rect(0, 0, w, h), new Rect((W - w * k) / 2, (H - h * k) / 2, w * k, h * k)); }
            else if (busy == null) { var a = Look.Text("Drop a video here", 34, Look.Bone, Look.Torn); var b = Look.Text("or click to choose one", 17, Look.Bone); g.DrawText(a, new Point((W - a.Width) / 2, H / 2 - a.Height)); g.DrawText(b, new Point((W - b.Width) / 2, H / 2 + 10)); }
            if (busy != null) { var t = Look.Text(busy, 17, Look.Bone); t.MaxTextWidth = Math.Max(50, W - 40); var r = new Rect(0, H - t.Height - 20, t.Width + 28, t.Height + 20); if (after == null) r = new Rect((W - r.Width) / 2, (H - r.Height) / 2, r.Width, r.Height); g.FillRectangle(Look.Bruise, r); g.DrawText(t, new Point(r.X + 14, r.Y + 10)); }
        }
        protected override void OnPointerPressed(PointerPressedEventArgs e) { Focus(); if (after == null) { if (Ask != null) Ask(); } else { held = true; e.Pointer.Capture(this); } }
        protected override void OnPointerReleased(PointerReleasedEventArgs e) { held = false; } protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { held = false; }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.Key != Key.Space) { base.OnKeyDown(e); return; } if (after == null) { if (Ask != null) Ask(); } else held = true; e.Handled = true; }
        protected override void OnKeyUp(KeyEventArgs e) { held = false; base.OnKeyUp(e); }
    }

    // Opens with the app: middeko and the newest song, playing. One click turns it off for good.
    class Song : Window
    {
        Process sound; bool quiet, gone; readonly Press play = new Press("Pause", false, 16);
        public Song()
        {
            Title = "middeko"; Width = 440; Height = 338; CanResize = false; ShowInTaskbar = false; Background = Look.Bone; WindowStartupLocation = WindowStartupLocation.CenterOwner; var all = new Canvas(); Content = all;
            Action<Control, double, double, double, double> put = (c, x, y, w, h) => { c.Width = w; c.Height = h; Canvas.SetLeft(c, x); Canvas.SetTop(c, y); all.Children.Add(c); };
            put(new Image { Source = new Bitmap(Latest.Cover), Stretch = Stretch.Fill }, 24, 24, 188, 188); using (var s = AssetLoader.Open(new Uri("avares://Datamosh/middeko.png"))) put(new Image { Source = new Bitmap(s) }, 248, 14, 150, 128);
            put(Look.Note("middeko", 46, Look.Bruise, Look.Torn), 230, 134, 206, 56); var name = Look.Note(Latest.Name, 27, Look.Lip, Look.Torn); name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; put(name, 230, 182, 198, 36);
            var page = new Press("Open my artist page", true, 19); put(page, 24, 232, 392, 50); page.Click += delegate { try { var p = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false }; p.ArgumentList.Add(Latest.Artist); Process.Start(p); } catch { } };
            Press never = new Press("Don't open this again", false, 16), close = new Press("Close", false, 16); var foot = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") }; never.HorizontalAlignment = HorizontalAlignment.Center; Grid.SetColumn(never, 1); Grid.SetColumn(close, 2); foot.Children.Add(play); foot.Children.Add(never); foot.Children.Add(close); put(foot, 22, 294, 396, 28);
            play.Click += delegate { quiet = !quiet; Sound(); }; never.Click += delegate { Latest.Never(true); Close(); }; close.Click += delegate { Close(); }; KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); }; Opened += delegate { Sound(); }; Closed += delegate { gone = true; Sound(); };
            new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, delegate { if (!quiet && !gone && sound != null && sound.HasExited) Sound(); }).Start();
        }
        void Sound()
        {
            if (sound != null) { try { sound.Kill(); } catch { } sound.Dispose(); sound = null; } play.Say(quiet ? "Play" : "Pause"); if (quiet || gone || !OperatingSystem.IsMacOS()) return;
            try { var p = new ProcessStartInfo("/usr/bin/afplay") { UseShellExecute = false }; p.ArgumentList.Add("-v"); p.ArgumentList.Add("0.6"); p.ArgumentList.Add(Latest.Clip); sound = Process.Start(p); } catch { sound = null; }
        }
    }

    class Main : Window
    {
        static readonly double[] Bars = { 1, 2, 4, 8, 16 }, Share = { 0, .125, .25, .375, .5, .75, 1 }, Sizes = { 2, 1.5, 1, .66, .5 };
        readonly Picture picture = new Picture(); readonly StackPanel side = new StackPanel { Margin = new Thickness(24, 16) }; readonly Grid foot = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto"), Margin = new Thickness(20, 6), IsVisible = false }; readonly ContentControl spotHome = new ContentControl();
        readonly NumberBox bpm = new NumberBox(148, 40, 300, 30), first = new NumberBox(0, 0, 3600, 20);
        readonly Press tap = new Press("Tap it", false, 17), ear = new Press("Listen", false, 17), other = new Press("Choose another video", false, 16), song = new Press("Add a song", false, 16), mute = new Press("Sound off", false, 16), reset = new Press("Reset sliders", false, 16), folder = new Press("Change folder", false, 16), go = new Press("Export", true, 23), open = new Press("Show the file", false, 16), cut = new Press("Send to Final Cut", false, 16);
        readonly Track style, every, melt, loop, smear, size, damage; Track spot; readonly TextBlock why = Look.Note(Melts.Why[0], 15, Look.Vein), where = Look.Note("", 16, Look.Vein), status = Look.Note("", 16, Look.Bruise); readonly DispatcherTimer wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        Engine engine; VideoInfo video; string saveTo, saved, clipKey, wav; CancellationTokenSource previewStop = new CancellationTokenSource(), exportStop; readonly CancellationTokenSource closing = new CancellationTokenSource(); Moshed cache; List<byte[]> before; readonly object gate = new object(); readonly List<double> taps = new List<double>(); readonly Stopwatch tapClock = Stopwatch.StartNew(); int spotAt; bool exporting; double drop = -1;

        public Main(string file)
        {
            Title = "beat-datamosh"; Width = 1080; Height = 740; MinWidth = 880; MinHeight = 740; Background = Look.Plastic; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            style = new Track("Style", Melts.Names, 0); every = new Track("Melts every", Bars.Select(b => b == 1 ? "1 bar" : b + " bars").ToArray(), 2); melt = new Track("Melt lasts", Share.Select(x => "").ToArray(), 2) { Words = i => Beats(Share[i] * Bars[every.At] * 4) }; loop = new Track("Melt movement", Enumerable.Range(2, 23).Select(i => i + " frames").ToArray(), 6);
            smear = new Track("Cuts that smear", Enumerable.Range(0, 11).Select(i => i * 10 + "%").ToArray(), 10); size = new Track("Block size", new[] { "fine", "small", "medium", "big", "huge" }, 0); damage = new Track("Damage", Enumerable.Range(0, 11).Select(i => i * 10 + "%").ToArray(), 0); var tracks = new[] { style, every, melt, loop, smear, size, damage };
            where.TextTrimming = TextTrimming.CharacterEllipsis; where.TextWrapping = TextWrapping.NoWrap;
            side.Children.Add(Look.Note("beat-datamosh", 27, Look.Bruise, Look.Torn)); bpm.Height = 50; first.Width = 104; first.Height = 36; side.Children.Add(Row(8, new Thickness(0, 8, 0, 8), bpm, ear, tap)); side.Children.Add(Row(8, new Thickness(0, 0, 0, 8), Look.Note("First beat, in seconds", 17, Look.Bruise), first));
            foreach (var s in tracks) { side.Children.Add(s); if (s == style) { why.Margin = new Thickness(0, 0, 0, 5); side.Children.Add(why); } } side.Children.Add(reset); side.Children.Add(Row(8, new Thickness(0, 4), where, folder)); side.Children.Add(go); status.Margin = new Thickness(0, 8, 0, 0); side.Children.Add(status); var after = Row(16, new Thickness(0), new Control(), open, cut); side.Children.Add(after); open.IsVisible = cut.IsVisible = false;
            foot.Children.Add(spotHome); var links = Row(14, new Thickness(0, 4), Look.Note("Hold the picture to see it before", 16, Look.Vein), other, song, mute); Grid.SetRow(links, 1); foot.Children.Add(links);
            var left = new Grid { RowDefinitions = new RowDefinitions("*,Auto") }; left.Children.Add(picture); Grid.SetRow(foot, 1); left.Children.Add(foot); var all = new Grid { ColumnDefinitions = new ColumnDefinitions("*,356") }; all.Children.Add(left); Grid.SetColumn(side, 1); all.Children.Add(side); Content = all;
            foreach (var s in tracks) s.Moved += Changed; style.Moved += delegate { why.Text = Melts.Why[style.At]; }; every.Moved += delegate { melt.InvalidateVisual(); Spots(); }; bpm.Moved += delegate { drop = -1; Spots(); Changed(); }; first.Moved += delegate { drop = -1; Spots(); Changed(); };
            picture.Ask += Choose; other.Click += Choose; ear.Click += Hear; tap.Click += Tap; mute.Click += delegate { picture.Loud = !picture.Loud; mute.Say(picture.Loud ? "Sound off" : "Sound on"); }; reset.Click += delegate { foreach (var s in tracks) s.Reset(); };
            song.Click += async delegate { string f = await Pick("Choose a song", new[] { "*.wav", "*.mp3", "*.flac", "*.m4a", "*.aac", "*.ogg", "*.aif", "*.aiff" }); if (f != null) Song(f); };
            folder.Click += async delegate { var f = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose where to save" }); if (f.Count > 0) { saveTo = f[0].TryGetLocalPath() ?? saveTo; where.Text = "Saves to " + saveTo; Say(null); } };
            go.Click += delegate { if (exporting) exportStop.Cancel(); else Export(); }; open.Click += delegate { try { var p = new ProcessStartInfo("/usr/bin/open") { UseShellExecute = false }; p.ArgumentList.Add("-R"); p.ArgumentList.Add(saved); Process.Start(p); } catch { } };
            cut.Click += delegate { string f = saved; var e = engine; Say("Opening Final Cut. It lands in an event called Datamosh."); Work(delegate { try { FinalCut.Send(e, f); } catch (Exception x) { UI(() => Say("Final Cut didn't take it. Drag the file in instead. " + x.Message)); } }); };
            DragDrop.SetAllowDrop(this, true); AddHandler(DragDrop.DragOverEvent, (s, e) => { e.DragEffects = e.Data.Contains(DataFormats.Files) && !exporting ? DragDropEffects.Copy : DragDropEffects.None; }); AddHandler(DragDrop.DropEvent, (s, e) => { var f = e.Data.GetFiles(); var x = f == null ? null : f.FirstOrDefault(); if (x != null && !exporting) Open(x.TryGetLocalPath()); });
            wait.Tick += delegate { wait.Stop(); Preview(); }; Ready(); Opened += delegate { Start(file); if (file == null && !Latest.Off) Greet(); };
            Closing += delegate { if (hello != null) hello.Close(); closing.Cancel(); previewStop.Cancel(); if (exportStop != null) exportStop.Cancel(); picture.Hush(); Monitor.TryEnter(gate, 3000); if (cache != null) cache.Dispose(); try { if (wav != null) File.Delete(wav); } catch { } };
        }
        // The first thing fills the row, the rest keep their size.
        static Grid Row(double gap, Thickness margin, params Control[] c) { var g = new Grid { Margin = margin, ColumnDefinitions = new ColumnDefinitions("*" + string.Concat(Enumerable.Repeat(",Auto", c.Length - 1))) }; for (int i = 0; i < c.Length; i++) { if (i > 0) c[i].Margin = new Thickness(gap, 0, 0, 0); c[i].VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(c[i], i); g.Children.Add(c[i]); } return g; }
        static string Beats(double b) { if (b == 0) return "never"; if (b % 4 == 0) return b == 4 ? "1 bar" : b / 4 + " bars"; if (b == .5) return "half a beat"; if (b > 4) return (b / 4).ToString("0.##", CultureInfo.InvariantCulture) + " bars"; return b == 1 ? "1 beat" : b.ToString("0.##", CultureInfo.InvariantCulture) + " beats"; }
        // Once the drop is known, phrases are counted from it, so the picture always comes back clean as it hits.
        double Begin { get { double p = Bars[every.At] * 240 / bpm.Value; if (drop < 0) return first.Value; double o = drop % p; return o < .06 || p - o < .06 ? 0 : o; } }
        Settings Read() { return new Settings { Style = style.At, Drop = drop, Bpm = bpm.Value, Offset = Begin, Every = Bars[every.At], Melt = Share[melt.At] * Bars[every.At], Loop = loop.At + 2, Smear = smear.At / 10.0, Scale = Sizes[size.At], Damage = 3 + (int)Math.Round(damage.At * 2.8) }; }
        void Say(string t) { status.Text = t ?? ""; }
        void Ready() { bool v = video != null && !exporting; foreach (Control c in new Control[] { bpm, ear, tap, first, style, every, melt, loop, smear, size, damage, reset, folder }) c.IsEnabled = v; other.IsEnabled = song.IsEnabled = !exporting; go.IsEnabled = video != null; go.Say(exporting ? "Stop" : "Export"); go.Fill = exporting ? 0 : -1; foot.IsVisible = video != null; folder.IsVisible = video != null; where.Text = saveTo == null ? "" : "Saves to " + saveTo; open.IsVisible = saved != null; cut.IsVisible = saved != null && FinalCut.Here; }
        void UI(Action a) { Dispatcher.UIThread.Post(a); }
        void Work(Action a) { new Thread(() => a()) { IsBackground = true }.Start(); }

        // The newest song is looked up in the background, so the app never waits for it.
        Song hello;
        void Greet() { Work(delegate { Latest.Load(); if (Latest.Name != null) UI(() => { if (closing.IsCancellationRequested || video != null) return; hello = new Song(); hello.Closed += delegate { hello = null; }; hello.Show(this); }); }); }
        void Start(string file)
        {
            picture.Say("Starting"); Work(delegate
            {
                try { foreach (string d in Directory.GetDirectories(Path.GetTempPath(), "datamosh-*")) if (Directory.GetLastWriteTime(d) < DateTime.Now.AddDays(-1)) Directory.Delete(d, true); } catch { }
                try { string f = Tools.Find() ?? Tools.Get(closing.Token, x => UI(() => picture.Say("First time only. Downloading FFmpeg. " + (int)(x * 100) + "%"))); UI(() => { engine = new Engine(f); picture.Say(null); if (file != null) Open(file); }); }
                catch (OperationCanceledException) { } catch (Exception e) { UI(() => picture.Say(e.Message)); }
            });
        }
        async System.Threading.Tasks.Task<string> Pick(string title, string[] kinds) { var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, FileTypeFilter = new[] { new FilePickerFileType(title) { Patterns = kinds, AppleUniformTypeIdentifiers = new[] { title.EndsWith("song") ? "public.audio" : "public.movie" } }, FilePickerFileTypes.All } }); return f.Count > 0 ? f[0].TryGetLocalPath() : null; }
        async void Choose() { if (engine == null || exporting) return; string f = await Pick("Choose a video", new[] { "*.mp4", "*.mov", "*.mkv", "*.avi", "*.webm", "*.m4v", "*.mpg", "*.mts", "*.m2ts", "*.gif" }); if (f != null) Open(f); }
        void Open(string file)
        {
            if (file == null || engine == null || exporting) return; if (IsSong(file)) { if (video != null) Song(file); else picture.Say("Drop a video in first, then the song."); return; } previewStop.Cancel(); if (hello != null) hello.Close(); picture.Clear(); picture.Say("Opening " + Path.GetFileName(file)); Say(null); saved = null; var e = engine;
            Work(delegate
            {
                try { var v = e.Probe(file, closing.Token); if (v.Seconds < .5) throw new Exception("That video is too short. It needs at least half a second."); UI(() => { video = v; saveTo = Path.GetDirectoryName(file); Title = Path.GetFileName(file) + " - beat-datamosh"; spotAt = 0; drop = -1; song.Say("Add a song"); Spots(); Ready(); if (v.Audio) Hear(); else { Say("No sound in this one. Add a song and it finds the beat."); Preview(); } }); }
                catch (OperationCanceledException) { } catch (Exception x) { UI(() => { picture.Say(x.Message + (x.Message.StartsWith("FFmpeg") ? " Try a different file, or export it as an mp4 first." : "")); video = null; Ready(); DispatcherTimer.RunOnce(() => { if (video == null && picture.Busy != null && !picture.Busy.StartsWith("Opening")) picture.Say(null); }, TimeSpan.FromSeconds(6)); }); }
            });
        }
        // One stop on the preview slider per phrase of the song.
        void Spots()
        {
            if (video == null) return; double phrase = Bars[every.At] * 240 / bpm.Value; int n = Math.Max(1, Math.Min(2000, (int)Math.Ceiling((video.Seconds - Math.Min(Begin, video.Seconds - .5)) / phrase - .05)));
            var s = new Track("Preview from", Enumerable.Range(0, n).Select(i => { double q = Begin + i * phrase; return (int)q / 60 + ":" + ((int)q % 60).ToString("00"); }).ToArray(), Math.Min(spotAt, n - 1)); s.Moved += delegate { spotAt = s.At; Changed(); }; spot = s; spotAt = s.At; spotHome.Content = s;
        }
        static bool IsSong(string f) { return new[] { ".wav", ".mp3", ".flac", ".m4a", ".aac", ".ogg", ".aif", ".aiff" }.Contains(Path.GetExtension(f).ToLowerInvariant()); }
        void Song(string file) { if (video == null || exporting) return; video.Song = file; video.Audio = true; clipKey = null; song.Say("Change the song"); Hear(); }
        void Hear()
        {
            if (video == null || exporting) return; if (!video.Audio) { Say("There's no sound to listen to. Add a song first."); return; } var v = video; var e = engine; Say("Listening for the beat"); picture.Say("Listening for the beat");
            Work(delegate
            {
                Heard h = null; try { h = Listen.To(e.Hear(v, closing.Token)); } catch (OperationCanceledException) { return; } catch { }
                UI(() =>
                {
                    if (v != video || exporting) return; if (h == null) { Say("Couldn't find a steady beat. Type the BPM or tap it."); Preview(); return; }
                    double p = Bars[every.At] * 240 / h.Bpm; bpm.Value = h.Bpm; first.Value = h.First; drop = h.Drop > 0 && h.Drop < v.Seconds - 1 ? h.Drop : -1; Spots(); if (drop > 0) { spotAt = Math.Max(0, (int)Math.Round((drop - Begin) / p) - 1); Spots(); }
                    wait.Stop(); Say("Heard " + h.Bpm.ToString("0.##", CultureInfo.InvariantCulture) + " bpm" + (drop > 0 ? ". The drop hits at " + (int)drop / 60 + ":" + ((int)drop % 60).ToString("00") + "." : ". No clear drop.")); Preview();
                });
            });
        }
        void Tap() { double t = tapClock.Elapsed.TotalSeconds; if (taps.Count > 0 && t - taps[taps.Count - 1] > 2) taps.Clear(); taps.Add(t); if (taps.Count > 16) taps.RemoveAt(0); if (taps.Count >= 4) bpm.Value = Math.Round(60 * (taps.Count - 1) / (t - taps[0])); else Say("Keep tapping on the beat"); if (taps.Count == 4) Say(null); }
        void Changed() { if (video == null || exporting) return; if (saved != null) { saved = null; Say(null); Ready(); } wait.Stop(); wait.Start(); }

        void Preview()
        {
            if (video == null || exporting) return; previewStop.Cancel(); var stop = previewStop = CancellationTokenSource.CreateLinkedTokenSource(closing.Token); var s = Read(); var v = video; var e = engine;
            // Show the end of the phrase, where the melt is, and the first moment after it lets go.
            double bar = 240 / s.Bpm, phrase = s.Every * bar, from = Math.Min(s.Offset, Math.Max(0, v.Seconds - .5)) + spotAt * phrase, end = from + phrase, start = from, length;
            if (end < v.Seconds - .1) { double pre = Math.Min(phrase, 6.5); start = end - pre; length = pre + Math.Min(Math.Max(1.2, bar / 2 + .2), v.Seconds - end); s.Every = pre / bar; s.Melt = Math.Min(s.Melt, s.Every); } else length = Math.Min(8, v.Seconds - from);
            if (s.Drop >= 0) s.Drop = Math.Abs(end - s.Drop) < .1 ? end - start : -1; s.Offset = 0; length = Math.Max(.5, length); int w, h; Engine.OutputSize(v, out w, out h); double k = Math.Min(1, 560.0 / Math.Max(w, h)); w = Math.Max(16, (int)(w * k / 2) * 2); h = Math.Max(16, (int)(h * k / 2) * 2); double fps = Math.Min(30, v.Fps); string clip = v.Path + "|" + start.ToString("0.000", CultureInfo.InvariantCulture) + "|" + length.ToString("0.000", CultureInfo.InvariantCulture), key = s.EncodeKey(clip);
            picture.Say("Moshing the preview");
            Work(delegate
            {
                lock (gate) try
                    {
                        stop.Token.ThrowIfCancellationRequested(); if (cache == null || cache.Key != key) { if (cache != null) cache.Dispose(); cache = null; cache = e.Encode(v, start, length, s, stop.Token, x => { }); cache.Key = key; }
                        string mosh = e.Mosh(cache, s, v.Fps, stop.Token); List<byte[]> after; try { after = e.Frames(mosh, true, v, 0, 0, w, h, fps, stop.Token); } finally { try { File.Delete(mosh); } catch { } }
                        if (clipKey != clip)
                        {
                            clipKey = null; before = e.Frames(null, false, v, start, length, w, h, fps, stop.Token); string old = wav; wav = null;
                            if (v.Audio) { string f = Path.Combine(Path.GetTempPath(), "datamosh-" + Guid.NewGuid().ToString("N") + ".wav"); try { e.Sound(v, start, after.Count / fps, f, stop.Token); wav = f; } catch (OperationCanceledException) { throw; } catch { } }
                            clipKey = clip; if (old != null) UI(() => { try { File.Delete(old); } catch { } });
                        }
                        stop.Token.ThrowIfCancellationRequested(); var b = before; string sound = wav; if (after.Count == 0) throw new Exception("No frames came out of that part of the video.");
                        UI(() => { if (stop.IsCancellationRequested) return; picture.Say(null); picture.Show(after, b, w, h, fps, sound); });
                    }
                    catch (OperationCanceledException) { } catch (Exception x) { UI(() => { if (!stop.IsCancellationRequested) picture.Say(x.Message); }); }
            });
        }

        void Export()
        {
            if (video == null || exporting) return; wait.Stop(); previewStop.Cancel(); picture.Say(null); picture.Hush(); var s = Read(); var v = video; string file = Engine.FreeName(saveTo, v.Path, s.Bpm); exporting = true; exportStop = CancellationTokenSource.CreateLinkedTokenSource(closing.Token); var stop = exportStop.Token; saved = null; Say("Reading the video"); Ready(); var e = engine;
            Work(delegate
            {
                string text; bool ok = false;
                try { e.Export(v, s, file, stop, (t, x) => UI(() => { if (!exporting) return; status.Text = t + " " + (int)(x * 100) + "%"; go.Fill = x; })); text = "Saved " + Path.GetFileName(file); ok = true; }
                catch (OperationCanceledException) { text = "Stopped. Nothing was saved."; }
                catch (UnauthorizedAccessException) { text = "Your Mac won't let the app save in that folder. Pick another one."; }
                catch (Exception x) { text = x.Message; }
                UI(() => { exporting = false; if (ok) saved = file; Ready(); Say(text); if (picture.Has) picture.Restart(); else Preview(); });
            });
        }
    }

    class Datamosh : Application
    {
        public override void Initialize() { Name = "Datamosh"; RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light; Styles.Add(new SimpleTheme()); }
        public override void OnFrameworkInitializationCompleted() { var d = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime; if (d != null) d.MainWindow = new Main((d.Args ?? new string[0]).FirstOrDefault(File.Exists)); base.OnFrameworkInitializationCompleted(); }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            string job = args.Any(File.Exists) ? null : Jobs.Take(); if (job != null) { Jobs.Run(job); return; }
            AppBuilder.Configure<Datamosh>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        }
    }
}
