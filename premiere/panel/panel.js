/* The moshing happens in the Datamosh app, in the background, so Premiere stays usable. */
(function () {
  var fs = require("fs"), path = require("path"), os = require("os"), child = require("child_process"), host = new CSInterface(), $ = function (id) { return document.getElementById(id); };
  var STYLES = ["Linger", "Drown", "Stammer", "Relapse", "Undertow", "Haunt", "Omen", "Hurry", "Scatter", "Pulse", "Tide", "Crowd"], BARS = [1, 2, 4, 8, 16], SHARE = [0, .125, .25, .375, .5, .75, 1], SIZES = [2, 1.5, 1, .66, .5];
  var windows = process.platform === "win32", home = windows ? path.join(process.env.LOCALAPPDATA, "beat-datamosh") : path.join(os.homedir(), "Library", "Application Support", "beat-datamosh"), stopping = false, running = null;

  STYLES.forEach(function (n) { $("style").add(new Option(n)); });
  function beats(b) { return b === 0 ? "never" : b === .5 ? "half a beat" : b === 1 ? "1 beat" : b === 4 ? "1 bar" : b > 4 ? Math.round(b / 4 * 100) / 100 + " bars" : b + " beats"; }
  var S = {};
  [["every", "Melts every", 4, 2, function (i) { return BARS[i] === 1 ? "1 bar" : BARS[i] + " bars"; }], ["melt", "Melt lasts", 6, 2, function (i) { return beats(SHARE[i] * BARS[+S.every.value] * 4); }], ["loop", "Melt movement", 22, 6, function (i) { return i + 2 + " frames"; }], ["smear", "Cuts that smear", 10, 10, function (i) { return i * 10 + "%"; }], ["size", "Block size", 4, 0, function (i) { return ["fine", "small", "medium", "big", "huge"][i]; }], ["damage", "Damage", 10, 0, function (i) { return i * 10 + "%"; }]].forEach(function (d) {
    var l = document.createElement("label"), t = document.createElement("span"), r = document.createElement("input"), o = document.createElement("output"); t.textContent = d[1]; r.type = "range"; r.min = 0; r.max = d[2]; r.step = 1; r.value = d[3];
    l.append(t, r, o); $("sliders").append(l); S[d[0]] = r; r.show = function () { o.textContent = d[4](+r.value); }; r.oninput = function () { r.show(); if (d[0] === "every") S.melt.show(); }; r.show();
  });

  function say(t, x) { $("say").textContent = t; $("bar").firstChild.style.width = 100 * (x || 0) + "%"; }
  function wait(ms) { return new Promise(function (r) { setTimeout(r, ms); }); }
  function ask(name) {
    var args = [].slice.call(arguments, 1).map(function (a) { return JSON.stringify(a); }).join(",");
    return new Promise(function (yes, no) { host.evalScript("beatDatamosh." + name + "(" + args + ")", function (t) { t = String(t); if (t.slice(0, 2) === "ok") yes(t.slice(3)); else no(new Error(t.slice(0, 2) === "no" ? t.slice(3) : "Premiere didn't answer. Close the panel and open it again.")); }); });
  }
  function clip(t) { var a = t.split("\t"); return { name: a[0], file: a[1], start: +a[2], end: +a[3], from: +a[4], media: +a[5] }; }
  function number(id, name, low, high) { var t = $(id).value.trim().replace(",", "."), v = Number(t); if (t === "" || isNaN(v) || v < low || v > high) throw new Error(name + " has to be a number between " + low + " and " + high + "."); return v; }
  function mod(a, b) { var m = ((a % b) + b) % b; return m < .02 || b - m < .02 ? 0 : m; }
  function choices(start, length) {
    var bpm = number("bpm", "BPM", 40, 300), every = BARS[+S.every.value], first = number("first", "First beat", -36000, 36000), drop = $("drop").value.trim() === "" ? null : number("drop", "Drop", -36000, 36000);
    return { do: "mosh", sound: 0, bpm: bpm, every: every, melt: SHARE[+S.melt.value] * every, loop: +S.loop.value + 2, smear: S.smear.value / 10, scale: SIZES[+S.size.value], damage: 3 + Math.round(S.damage.value * 2.8), style: $("style").selectedIndex,
      offset: mod((drop === null ? first : drop) - start, every * 240 / bpm).toFixed(6), drop: drop !== null && drop > start && drop < start + length ? (drop - start).toFixed(6) : -1 };
  }
  async function folder() { var f = await ask("folder"); if (!f) throw new Error("Save your project first, so the video has somewhere to go."); f = path.join(f, "Datamosh"); fs.mkdirSync(f, { recursive: true }); return f; }
  function freeName(dir, name, bpm) { name = name.replace(/\.[^.]{2,4}$/, "").replace(/[\\\/:*?"<>|]/g, " ").slice(0, 80); for (var n = 1; ; n++) { var f = path.join(dir, name + " datamosh " + bpm + "bpm" + (n > 1 ? " " + n : "") + ".mp4"); if (!fs.existsSync(f)) return f; } }

  function open() {
    if (windows) { var exe = path.join(home, "Datamosh.exe"); if (!fs.existsSync(exe)) throw new Error("Datamosh.exe isn't set up yet. Run INSTALL FOR PREMIERE from the download."); return child.spawn(exe, [], { detached: true, stdio: "ignore" }); }
    var app = ["/Applications/Datamosh.app", path.join(os.homedir(), "Applications", "Datamosh.app")].filter(function (a) { return fs.existsSync(a); })[0]; if (!app) throw new Error("Put Datamosh in your Applications folder and open it once, then try again.");
    return child.spawn("/usr/bin/open", ["-n", app], { detached: true, stdio: "ignore" });
  }
  async function send(label, job) {
    var jobs = path.join(home, "jobs"), id = path.join(jobs, Date.now() + "-" + Math.floor(Math.random() * 1e6)), sent = Date.now(), answered = false, stopped = 0, broke = null; fs.mkdirSync(jobs, { recursive: true });
    fs.writeFileSync(id + ".part", Object.keys(job).map(function (k) { return k + "=" + job[k]; }).join("\n")); fs.renameSync(id + ".part", id + ".job"); var p = open(); p.on("error", function (e) { broke = e; }); p.unref(); running = id;
    try {
      for (; ;) {
        await wait(400); var a = []; try { a = fs.readFileSync(id + ".status", "utf8").split("\n"); } catch (e) { }
        if (broke) throw new Error("The Datamosh app didn't open. Open it once by hand, then try again.");
        if (stopping && !stopped) { stopped = Date.now(); fs.writeFileSync(id + ".stop", ""); say("Stopping"); } if (stopped && Date.now() - stopped > 15000) throw new Error("Stopped.");
        if (a[a.length - 1] !== "end") { if (!answered && Date.now() - sent > 30000) throw new Error("The Datamosh app didn't answer. Open it once by hand, then try again."); continue; }
        answered = true; if (a[0] === "failed") throw new Error(a[1]); if (a[0] === "done") return a; if (!stopped) say(label + ". " + a[1] + " " + Math.round(a[2] * 100) + "%", +a[2]);
      }
    } finally { running = null; [".status", ".job"].forEach(function (x) { try { fs.unlinkSync(id + x); } catch (e) { } }); }
  }
  function busy(b) { ["a", "b", "listen"].forEach(function (i) { $(i).disabled = b; }); $("stop").disabled = !b; }
  function press(id, work) { $(id).onclick = async function () { stopping = false; busy(true); try { await work(); } catch (e) { say(e.message); } busy(false); }; }

  press("listen", async function () {
    var c = clip(await ask("song")); say(c.name + ". Listening"); var a = await send(c.name, { do: "listen", input: c.file }), at = c.start - c.from, drop = +a[3], r = function (x) { return Math.round(x * 1000) / 1000; };
    $("bpm").value = a[1]; $("first").value = r(+a[2] + at); $("drop").value = drop > 0 ? r(drop + at) : ""; say("Heard " + a[1] + " bpm" + (drop > 0 ? ". The drop hits at " + $("drop").value + " seconds." : ". No clear drop."), 1);
  });
  press("a", async function () {
    var list = (await ask("clips")).split("\n").map(clip), dir = await folder();
    list.forEach(function (c) { if (c.end - c.start < .5) throw new Error(c.name + " is too short. It needs at least half a second."); });
    for (var i = 0; i < list.length; i++) { var c = list[i], job = choices(c.start, c.end - c.start); job.input = c.file; job.output = freeName(dir, c.name, job.bpm); job.start = c.from; job.mediastart = c.media; job.length = (c.end - c.start).toFixed(6); var a = await send(c.name, job); await ask("place", i, a[1], +a[2]); }
    say("Done. It's on a new track above. Turn that track off to see the original.", 1);
  });
  press("b", async function () {
    var c = clip(await ask("range")), length = c.end - c.start; if (length < .5) throw new Error("That range is too short. It needs at least half a second.");
    var job = choices(c.start, length), dir = await folder(), temp = path.join(dir, "datamosh source " + Date.now() + ".mp4"); say("Exporting the range. Premiere will be busy until it's done."); await wait(80);
    try { await ask("render", temp); job.input = temp; job.output = freeName(dir, c.name, job.bpm); var a = await send(c.name, job); await ask("placeRange", c.start, c.end, a[1], +a[2]); } finally { try { fs.unlinkSync(temp); } catch (e) { } }
    say("Done. It's on a new track on top. Turn that track off to see the original.", 1);
  });
  $("stop").onclick = function () { stopping = true; $("stop").disabled = true; };
  document.querySelectorAll("[data-now]").forEach(function (b) { b.onclick = async function () { try { $(b.dataset.now).value = Math.round(await ask("playhead") * 1000) / 1000; } catch (e) { say(e.message); } }; });
})();
