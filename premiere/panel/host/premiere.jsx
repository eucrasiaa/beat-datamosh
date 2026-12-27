// The part that talks to Premiere. Every function answers with "ok" or "no" on the first line, then tab-separated rows.
var beatDatamosh = (function () {
    var TICKS = 254016000000, picked = [];
    function answer(f) { return function () { try { var rows = f.apply(null, arguments); return "ok" + (rows === undefined ? "" : "\n" + rows); } catch (e) { return "no\n" + (e.message || e); } }; }
    function sequence() { var s = app.project.activeSequence; if (!s) throw new Error("Open a sequence first."); return s; }
    function clean(t) { return String(t).replace(/[\t\r\n]/g, " "); }
    function selection() { var s = sequence().getSelection(), out = [], i; if (s) for (i = 0; i < s.length; i++) if (s[i] && s[i].projectItem) out.push(s[i]); return out; }
    function row(c) { var from = 0; try { from = c.projectItem.startTime().seconds; } catch (e) { } return [clean(c.name), c.projectItem.getMediaPath(), c.start.seconds, c.end.seconds, c.inPoint.seconds, from].join("\t"); }
    function steady(c) { if (c.getSpeed && (Math.abs(c.getSpeed() - 1) > 0.0001 || c.isSpeedReversed())) throw new Error(c.name + " has its speed changed. Use Datamosh the In to Out range for that."); }
    function bring(path) {
        app.project.importFiles([path], true, app.project.rootItem, false); var found = app.project.rootItem.findItemsMatchingMediaPath(path, 1);
        if (!found || !found.length) throw new Error("The video is saved, but Premiere didn't import it."); return found[0];
    }
    // An empty track on top, so nothing on the timeline gets overwritten.
    function top() { app.enableQE(); var s = sequence(), n = s.videoTracks.numTracks; qe.project.getActiveSequence().addTracks(1, n, 0); s = sequence(); if (s.videoTracks.numTracks <= n) throw new Error("The video is in your project, but Premiere didn't add a track for it."); return s.videoTracks[s.videoTracks.numTracks - 1]; }
    function put(item, seconds) { var t = top(); t.overwriteClip(item, seconds); if (!t.clips.numItems) throw new Error("The video is in your project, but it couldn't be placed on the timeline."); return t.clips[t.clips.numItems - 1]; }
    function property(c, part, i) { for (var k = 0; k < c.components.numItems; k++) if (c.components[k].matchName === part) return c.components[k].properties[i]; return null; }
    function same(from, to, part, i, times) { var a = property(from, part, i), b = property(to, part, i); if (a && b && !a.isTimeVarying()) { var v = a.getValue(); b.setValue(times ? v * times : v, true); } }
    return {
        playhead: answer(function () { return sequence().getPlayerPosition().seconds; }),
        folder: answer(function () { return app.project.path ? app.project.path.replace(/[\\\/][^\\\/]*$/, "") : ""; }),
        clips: answer(function () {
            var s = selection(), rows = [], i; picked = [];
            for (i = 0; i < s.length; i++) if (s[i].mediaType === "Video") { if (!s[i].projectItem.getMediaPath()) throw new Error(s[i].name + " isn't a video file. Use Datamosh the In to Out range for that."); steady(s[i]); picked.push(s[i]); rows.push(row(s[i])); }
            if (!rows.length) throw new Error("Select a video clip first."); return rows.join("\n");
        }),
        song: answer(function () { var s = selection(), i; if (!s.length) throw new Error("Select the song first."); for (i = 0; i < s.length; i++) if (s[i].mediaType === "Audio") { steady(s[i]); return row(s[i]); } steady(s[0]); return row(s[0]); }),
        place: answer(function (i, path, bigger) {
            var old = picked[i], start = old.start.seconds, n = put(bring(path), start);
            if (n.end.seconds > old.end.seconds) n.end = old.end;
            same(old, n, "AE.ADBE Motion", 0); same(old, n, "AE.ADBE Motion", 1, bigger); same(old, n, "AE.ADBE Motion", 4); same(old, n, "AE.ADBE Opacity", 0);
        }),
        range: answer(function () {
            var s = sequence(), a = Number(s.getInPoint()), b = Number(s.getOutPoint()), end = Number(s.end) / TICKS; if (isNaN(a) || a < 0) a = 0; if (isNaN(b) || b <= 0 || b > end) b = end;
            return [clean(s.name), "", a, b, 0, 0].join("\t");
        }),
        render: answer(function (path) {
            var base = app.path.replace(/[\\\/]$/, ""), looks = [base + "/MediaIO/systempresets", base + "/Contents/MediaIO/systempresets", base + "/../MediaIO/systempresets", base + "/Settings/IngestPresets/Transcode"], found = null, i, j, k;
            for (i = 0; i < looks.length && !found; i++) { var root = new Folder(looks[i]); if (!root.exists) continue; var kinds = root.getFiles(); for (j = 0; j < kinds.length && !found; j++) { if (!(kinds[j] instanceof Folder) || !/48323634$/.test(kinds[j].name)) continue; var f = kinds[j].getFiles("*.epr"); for (k = 0; k < f.length; k++) if (/match/i.test(decodeURI(f[k].name)) && /high/i.test(decodeURI(f[k].name))) { found = f[k]; break; } } }
            if (!found) throw new Error("Premiere's Match Source export preset wasn't found. Export the range yourself and drop it on Datamosh.");
            var r = sequence().exportAsMediaDirect(path, found.fsName, 1); if (!new File(path).exists) throw new Error("Premiere didn't export the range. " + r);
        }),
        placeRange: answer(function (seconds, end, path, bigger) { var n = put(bring(path), seconds), p = property(n, "AE.ADBE Motion", 1), t; if (n.end.seconds > end) { t = new Time(); t.seconds = end; n.end = t; } if (p && bigger !== 1) p.setValue(100 * bigger, true); })
    };
})();
