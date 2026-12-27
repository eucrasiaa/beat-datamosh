// Datamosh to BPM, for After Effects. Opens from the Window menu.
// The moshing happens in Datamosh.exe, in the background, so After Effects stays usable.
(function (host) {
    var STYLES = ["Linger", "Drown", "Stammer", "Relapse", "Undertow", "Haunt", "Omen", "Hurry", "Scatter", "Pulse", "Tide", "Crowd"];
    var WHY = ["One moment repeats and can't let go", "Sinks one way, a new way each beat", "Gets stuck on every movement", "One beat repeats, twice as fast each time", "What just happened, pulled backwards", "Moved by how this part began", "Moved by what comes after the melt", "Rushes ahead of itself", "Remembers it all in the wrong order", "Slips on the beat, then recovers", "Two beats forward, two beats back", "Two memories fighting for one picture"];
    var BARS = [1, 2, 4, 8, 16], SHARE = [0, 0.125, 0.25, 0.375, 0.5, 0.75, 1], SIZES = [2, 1.5, 1, 0.66, 0.5], SIZE_NAMES = ["fine", "small", "medium", "big", "huge"];
    var windows = $.os.toLowerCase().indexOf("windows") >= 0;
    var home = windows ? new Folder($.getenv("LOCALAPPDATA").replace(/\\/g, "/") + "/beat-datamosh") : new Folder("~/Library/Application Support/beat-datamosh");
    function macApp() { var a = new Folder("/Applications/Datamosh.app"), b = new Folder("~/Applications/Datamosh.app"); return a.exists ? a : b.exists ? b : null; }
    var queue = [], now = null, ui = {};

    // ---- talking to the app ----
    function write(file, text) { file.encoding = "UTF-8"; file.lineFeed = "Unix"; if (!file.open("w")) throw new Error("Couldn't write to " + file.fsName); file.write(text); file.close(); }
    function read(file) { file.encoding = "UTF-8"; if (!file.exists || !file.open("r")) return null; var t = file.read(); file.close(); return t.replace(/\r/g, ""); }
    function send(job) {
        var exe = new File(home.fsName + "/Datamosh.exe"), jobs = new Folder(home.fsName + "/jobs"), text = "", k;
        if (windows ? !exe.exists : !macApp()) throw new Error(windows ? "Datamosh.exe isn't set up yet. Run INSTALL FOR AFTER EFFECTS from the download." : "Put Datamosh in your Applications folder and open it once, then try again.");
        if (!home.exists) home.create();
        if (!jobs.exists) jobs.create();
        job.id = jobs.fsName + "/" + new Date().getTime() + "-" + Math.floor(Math.random() * 1e6); job.sent = new Date().getTime();
        for (k in job.ask) if (job.ask.hasOwnProperty(k)) text += k + "=" + job.ask[k] + "\n";
        write(new File(job.id + ".part"), text); new File(job.id + ".part").rename(job.id.replace(/^.*[\\\/]/, "") + ".job"); // whole or not at all
        if (!windows) { system.callSystem("open -n \"" + macApp().fsName + "\""); return; }
        if (!exe.execute()) throw new Error("Datamosh.exe didn't open. Double-click it once by hand, then try again.");
    }
    function next() {
        if (now || !queue.length) { if (!now) busy(false); return; }
        now = queue.shift(); busy(true);
        try { if (now.before) now.before(); say(now.label + ". Starting", 0); send(now); now.task = app.scheduleTask("$.global.beatDatamosh.look()", 400, true); }
        catch (e) { var j = now; now = null; queue = []; clean(j); busy(false); say(e.message, 0); }
    }
    function look() {
        if (!now) return;
        var t = read(new File(now.id + ".status")), a = t ? t.split("\n") : [];
        if (now.stopping && new Date().getTime() - now.stopping > 15000) { finish(function () { throw new Error("Stopped. Datamosh.exe had already closed."); }); return; }
        if (a[a.length - 1] === "end") now.answered = true; // a half-written file just means look again
        if (a[a.length - 1] !== "end") { if (!now.answered && new Date().getTime() - now.sent > 30000) finish(function () { throw new Error("Datamosh.exe didn't answer. Double-click it once by hand, then try again."); }); return; }
        if (a[0] === "working") say(now.label + ". " + a[1] + " " + Math.round(Number(a[2]) * 100) + "%", Number(a[2]));
        else if (a[0] === "failed") finish(function () { throw new Error(a[1]); });
        else { var job = now; finish(function () { job.done(a); }); }
    }
    function finish(action) {
        var job = now; app.cancelTask(job.task); now = null; clean(job); new File(job.id + ".status").remove();
        try { action(); } catch (e) { queue = []; say(e.message, 0); }
        next();
    }
    function clean(job) { if (job.temp && job.temp.exists) job.temp.remove(); if (job.id) new File(job.id + ".job").remove(); }

    // ---- reading the comp ----
    function comp() { var c = app.project.activeItem; if (!(c instanceof CompItem)) throw new Error("Click a comp first."); return c; }
    function allowed() {
        if (app.preferences.getPrefAsLong("Main Pref Section", "Pref_SCRIPTING_FILE_NETWORK_SECURITY") !== 1) throw new Error("Turn on Allow Scripts to Write Files in " + (windows ? "Edit > Preferences" : "After Effects > Settings") + " > Scripting & Expressions, then try again.");
    }
    function number(box, name, low, high) { var v = Number(String(box.text).replace(",", ".")); if (box.text === "" || isNaN(v) || v < low || v > high) throw new Error(name + " has to be a number between " + low + " and " + high + "."); return v; }
    function mod(a, b) { var m = a % b; if (m < 0) m += b; return m < 0.02 || b - m < 0.02 ? 0 : m; }
    function choices(clipStart, clipLength) {
        var bpm = number(ui.bpm, "BPM", 40, 300), every = BARS[ui.every.at()], phrase = every * 240 / bpm, first = number(ui.first, "First beat", -36000, 36000), drop = ui.drop.text === "" ? null : number(ui.drop, "Drop", -36000, 36000);
        var inside = drop !== null && drop > clipStart && drop < clipStart + clipLength;
        return { "do": "mosh", bpm: bpm, every: every, melt: SHARE[ui.melt.at()] * every, loop: ui.loop.at() + 2, smear: ui.smear.at() / 10, scale: SIZES[ui.size.at()], damage: 3 + Math.round(ui.damage.at() * 2.8), style: ui.style.selection.index,
            offset: mod((drop !== null ? drop : first) - clipStart, phrase).toFixed(6), drop: inside ? (drop - clipStart).toFixed(6) : -1 };
    }
    function saveFolder() {
        var f; if (app.project.file) f = new Folder(app.project.file.parent.fsName + "/Datamosh");
        else { f = Folder.selectDialog("Your project isn't saved yet. Where should the datamoshed video go?"); if (!f) throw new Error("Pick a folder to save in."); }
        if (!f.exists && !f.create()) throw new Error("Couldn't make a folder at " + f.fsName); return f;
    }
    function freeName(folder, name, bpm) { name = name.replace(/\.[^.]{2,4}$/, "").replace(/[\\\/:*?"<>|%\r\n]/g, " ").substr(0, 80); for (var n = 1; ; n++) { var f = new File(folder.fsName + "/" + name + " datamosh " + bpm + "bpm" + (n > 1 ? " " + n : "") + ".mp4"); if (!f.exists && !waiting(f)) return f; } }
    function waiting(f) { for (var i = 0; i < queue.length; i++) if (queue[i].ask.output === f.fsName) return true; return now !== null && now.ask.output === f.fsName; }
    function bring(path) { var o = new ImportOptions(new File(path)); return app.project.importFile(o); }

    // The result is parented to the original, so its position, scale, rotation and keyframes carry over.
    function place(c, layer, path) {
        app.beginUndoGroup("Datamosh to BPM");
        try {
            var item = bring(path), old = layer.source, n;
            try {
                if (Math.abs(old.pixelAspect - 1) > 0.001) item.pixelAspect = old.pixelAspect;
                n = c.layers.add(item); n.moveBefore(layer); n.startTime = layer.inPoint; if (n.hasAudio) n.audioEnabled = false; if (layer.threeDLayer) n.threeDLayer = true;
                n.setParentWithJump(layer); var three = layer.threeDLayer;
                n.property("ADBE Transform Group").property("ADBE Position").setValue(three ? [old.width / 2, old.height / 2, 0] : [old.width / 2, old.height / 2]);
                n.property("ADBE Transform Group").property("ADBE Scale").setValue([100 * old.width / item.width, 100 * old.height / item.height, 100]);
                n.blendingMode = layer.blendingMode; if (n.outPoint > layer.outPoint) n.outPoint = layer.outPoint;
                layer.enabled = false; n.name = layer.name + " datamosh";
            } catch (e) { throw new Error("The video is in your project, but it couldn't be placed in the comp. " + e.message); }
        } finally { app.endUndoGroup(); }
    }
    function layers() {
        var c = comp(), pick = c.selectedLayers, i, jobs = [], folder;
        if (!pick.length) throw new Error("Select a video layer first.");
        for (i = 0; i < pick.length; i++) {
            var l = pick[i], s = l.source; if (!(l instanceof AVLayer) || !(s instanceof FootageItem) || !s.file || !s.hasVideo || s.mainSource.isStill) throw new Error(l.name + " isn't a video file. Use Datamosh the work area for that.");
            if (l.timeRemapEnabled || l.stretch !== 100) throw new Error(l.name + " has its speed changed. Use Datamosh the work area for that.");
            if (l.outPoint - l.inPoint < 0.5) throw new Error(l.name + " is too short. It needs at least half a second.");
        }
        folder = saveFolder();
        for (i = 0; i < pick.length; i++) (function (l) {
            var from = l.inPoint, long_ = l.outPoint - l.inPoint, ask = choices(from, long_); ask.input = l.source.file.fsName; ask.output = freeName(folder, l.name, ask.bpm).fsName; ask.start = (from - l.startTime).toFixed(6); ask.length = long_.toFixed(6);
            queue.push({ label: l.name, ask: ask, done: function (a) { place(c, l, a[1]); say("Done. " + l.name + " is hidden underneath, so you can switch back.", 1); } });
        })(pick[i]);
        next();
    }
    function render(c, folder) {
        var q = app.project.renderQueue, off = [], i, item, om, names, want = "Lossless", out;
        for (i = 1; i <= q.numItems; i++) if (q.item(i).status === RQItemStatus.QUEUED) { off.push(q.item(i)); q.item(i).render = false; }
        try {
            item = q.items.add(c); item.timeSpanStart = c.workAreaStart; item.timeSpanDuration = c.workAreaDuration; om = item.outputModule(1); names = om.templates;
            for (i = 0; i < names.length; i++) if (names[i] === want) { om.applyTemplate(want); break; }
            om.file = new File(folder.fsName + "/datamosh source " + new Date().getTime() + (String(om.file && om.file.name).match(/\.[a-z0-9]+$/i) || [".avi"])[0]);
            q.render(); out = om.file; if (item.status !== RQItemStatus.DONE || !out.exists) throw new Error("After Effects didn't finish rendering the work area.");
        } finally { if (item) item.remove(); for (i = 0; i < off.length; i++) off[i].render = true; }
        return out;
    }
    function area() {
        var c = comp(), from = c.workAreaStart, folder; if (c.workAreaDuration < 0.5) throw new Error("The work area is too short. It needs at least half a second.");
        var long_ = c.workAreaDuration, ask = choices(from, long_); folder = saveFolder(); ask.output = freeName(folder, c.name, ask.bpm).fsName;
        var job = { label: c.name, ask: ask };
        job.before = function () { say("Rendering the work area. After Effects will be busy until it's done.", 0); job.temp = render(c, folder); ask.input = job.temp.fsName; };
        job.done = function (a) {
            app.beginUndoGroup("Datamosh to BPM");
            try { var item = bring(a[1]), n = c.layers.add(item); n.moveToBeginning(); n.startTime = from; if (n.outPoint > from + long_) n.outPoint = from + long_; if (n.hasAudio) n.audioEnabled = false; if (Math.abs(c.pixelAspect - 1) > 0.001) item.pixelAspect = c.pixelAspect; n.property("ADBE Transform Group").property("ADBE Scale").setValue([100 * c.width / item.width, 100 * c.height / item.height]); }
            finally { app.endUndoGroup(); }
            say("Done. It's the top layer. Hide it to see the original.", 1);
        };
        queue.push(job); next();
    }
    function listen() {
        var c = comp(), l = c.selectedLayers[0]; if (!l) throw new Error("Select the layer with the song first.");
        if (!(l.source instanceof FootageItem) || !l.source.file || !l.source.hasAudio) throw new Error(l.name + " has no sound of its own. Select the song.");
        if (l.timeRemapEnabled || l.stretch !== 100) throw new Error(l.name + " has its speed changed. Type the BPM instead.");
        queue.push({ label: l.name, ask: { "do": "listen", input: l.source.file.fsName }, done: function (a) {
            var drop = Number(a[3]); ui.bpm.text = a[1]; ui.first.text = String(Math.round((Number(a[2]) + l.startTime) * 1000) / 1000); ui.drop.text = drop > 0 ? String(Math.round((drop + l.startTime) * 1000) / 1000) : "";
            say("Heard " + a[1] + " bpm" + (drop > 0 ? ". The drop hits at " + ui.drop.text + " seconds." : ". No clear drop."), 1);
        } }); next();
    }

    // ---- the panel ----
    function say(t, x) { ui.say.text = t; ui.bar.value = 100 * (x || 0); if (ui.win instanceof Window) ui.win.update(); }
    function busy(b) { ui.a.enabled = ui.b.enabled = ui.listen.enabled = !b; ui.stop.enabled = b; }
    function press(action) { return function () { try { allowed(); action(); } catch (e) { queue = []; say(e.message, 0); } }; }
    function beats(b) { return b === 0 ? "never" : b === 0.5 ? "half a beat" : b === 1 ? "1 beat" : b === 4 ? "1 bar" : b > 4 ? Math.round(b / 4 * 100) / 100 + " bars" : b + " beats"; }
    function slider(parent, name, count, start, words) {
        var g = parent.add("group"); g.alignment = ["fill", "top"]; g.spacing = 6; var t = g.add("statictext", undefined, name); t.preferredSize.width = 100;
        var s = g.add("slider", undefined, start, 0, count - 1); s.alignment = ["fill", "center"]; s.minimumSize.width = 60; var v = g.add("statictext", undefined, ""); v.preferredSize.width = 74;
        s.at = function () { return Math.round(s.value); }; s.show_ = function () { v.text = words(s.at()); }; s.onChanging = s.onChange = function () { s.show_(); if (s.also) s.also(); }; return s;
    }
    function build() {
        var w = host instanceof Panel ? host : new Window("palette", "Datamosh to BPM", undefined, { resizeable: true }); ui.win = w; w.orientation = "column"; w.alignChildren = ["fill", "top"]; w.spacing = 7; w.margins = 12;
        var g = w.add("group"); g.add("statictext", undefined, "BPM").preferredSize.width = 100; ui.bpm = g.add("edittext", undefined, "148"); ui.bpm.characters = 7; ui.listen = g.add("button", undefined, "Listen"); ui.listen.helpTip = "Finds the BPM, first beat and drop in the selected layer"; ui.listen.onClick = press(listen);
        function time(name, start, tip) { var r = w.add("group"); r.add("statictext", undefined, name).preferredSize.width = 100; var box = r.add("edittext", undefined, start), b = r.add("button", undefined, "Playhead"); box.characters = 7; box.helpTip = tip; b.helpTip = "Use where the playhead is now"; b.onClick = function () { try { box.text = String(Math.round(comp().time * 1000) / 1000); } catch (e) { say(e.message, 0); } }; return box; }
        ui.first = time("First beat", "0", "Seconds on the comp's timeline"); ui.drop = time("Drop", "", "Seconds on the comp's timeline. Leave it empty if there isn't one");
        g = w.add("group"); g.alignment = ["fill", "top"]; g.add("statictext", undefined, "Style").preferredSize.width = 100; ui.style = g.add("dropdownlist", undefined, STYLES); ui.style.selection = 0; var why = w.add("statictext", undefined, WHY[0]); why.alignment = ["fill", "top"]; ui.style.onChange = function () { why.text = WHY[ui.style.selection.index]; };
        ui.every = slider(w, "Melts every", 5, 2, function (i) { return BARS[i] === 1 ? "1 bar" : BARS[i] + " bars"; }); ui.melt = slider(w, "Melt lasts", 7, 2, function (i) { return beats(SHARE[i] * BARS[ui.every.at()] * 4); }); ui.every.also = function () { ui.melt.show_(); };
        ui.loop = slider(w, "Melt movement", 23, 6, function (i) { return i + 2 + " frames"; }); ui.smear = slider(w, "Cuts that smear", 11, 10, function (i) { return i * 10 + "%"; }); ui.size = slider(w, "Block size", 5, 0, function (i) { return SIZE_NAMES[i]; }); ui.damage = slider(w, "Damage", 11, 0, function (i) { return i * 10 + "%"; });
        var all = [ui.every, ui.melt, ui.loop, ui.smear, ui.size, ui.damage]; for (var i = 0; i < all.length; i++) all[i].show_();
        ui.a = w.add("button", undefined, "Datamosh the selected layers"); ui.a.helpTip = "Works from the video files. Effects on the layer aren't included"; ui.a.onClick = press(layers);
        ui.b = w.add("button", undefined, "Datamosh the work area"); ui.b.helpTip = "Renders the comp first, so shots smear into each other across cuts"; ui.b.onClick = press(area);
        ui.stop = w.add("button", undefined, "Stop"); ui.stop.enabled = false; ui.stop.onClick = function () { queue = []; if (now) { try { write(new File(now.id + ".stop"), "stop"); now.stopping = new Date().getTime(); say("Stopping", 0); } catch (e) { say(e.message, 0); } } };
        ui.bar = w.add("progressbar", undefined, 0, 100); ui.say = w.add("statictext", undefined, "Select a layer, or set the work area over your cuts.", { multiline: true }); ui.say.preferredSize = [260, 48]; ui.say.alignment = ["fill", "top"];
        w.onResizing = w.onResize = function () { this.layout.resize(); }; w.layout.layout(true); if (w instanceof Window) { w.center(); w.show(); }
    }
    $.global.beatDatamosh = { look: look, ui: ui };
    build();
})(this);
