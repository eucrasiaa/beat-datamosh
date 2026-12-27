-- Datamosh to BPM, for DaVinci Resolve. Opens from Workspace > Scripts.
-- The moshing happens in the Datamosh app, in the background.
local STYLES = { "Linger", "Drown", "Stammer", "Relapse", "Undertow", "Haunt", "Omen", "Hurry", "Scatter", "Pulse", "Tide", "Crowd" }
local BARS, SHARE, SIZES, SIZE_NAMES = { 1, 2, 4, 8, 16 }, { 0, .125, .25, .375, .5, .75, 1 }, { 2, 1.5, 1, .66, .5 }, { "fine", "small", "medium", "big", "huge" }
local windows = package.config:sub(1, 1) == "\\"
local slash = windows and "\\" or "/"
local home = windows and (os.getenv("LOCALAPPDATA") .. "\\beat-datamosh") or (os.getenv("HOME") .. "/Library/Application Support/beat-datamosh")

resolve = resolve or (Resolve and Resolve()) or (bmd and bmd.scriptapp and bmd.scriptapp("Resolve"))
if not resolve then print("Datamosh to BPM: Resolve won't let this script in. The free version limits scripts, so this needs DaVinci Resolve Studio. The Datamosh app works with any version.") return end
fu = fu or fusion or resolve:Fusion()
local ui = fu and fu.UIManager
if not ui then print("Datamosh to BPM: this needs a window, and the free version of Resolve doesn't allow them. It works in DaVinci Resolve Studio. The Datamosh app works with any version.") return end

local function exists(f) local h = io.open(f, "rb") if h then h:close() return true end return false end
local function fail(t) error({ words = t }, 0) end
local function say(items, t) items.Say.Text = t end

-- ---- talking to the app ----
local count = 0
local function send(items, label, job)
  local jobs = home .. slash .. "jobs"
  bmd.createdir(jobs)
  count = count + 1
  local id = jobs .. slash .. os.time() .. "-" .. math.random(1, 999999) .. count
  local h = io.open(id .. ".part", "wb") if not h then fail("Couldn't write to " .. jobs) end
  for k, v in pairs(job) do h:write(k, "=", tostring(v), "\n") end h:close()
  os.rename(id .. ".part", id .. ".job")
  if windows then
    local exe = home .. "\\Datamosh.exe" if not exists(exe) then fail("Datamosh.exe isn't set up yet. Run INSTALL FOR RESOLVE from the download.") end
    bmd.openfileexternal("Open", exe)
  else
    local app for _, a in ipairs({ "/Applications/Datamosh.app", os.getenv("HOME") .. "/Applications/Datamosh.app" }) do if not app and exists(a .. "/Contents/Info.plist") then app = a end end
    if not app then fail("Put Datamosh in your Applications folder and open it once, then try again.") end
    os.execute('open -n "' .. app .. '"')
  end
  local sent, answered = os.time(), false
  while true do
    bmd.wait(.4)
    local a, f = {}, io.open(id .. ".status", "rb")
    if f then for line in (f:read("*a") .. "\n"):gmatch("(.-)\r?\n") do a[#a + 1] = line end f:close() end
    if a[#a] == "end" then
      answered = true
      if a[1] == "working" then say(items, label .. ". " .. a[2] .. " " .. math.floor(tonumber(a[3]) * 100 + .5) .. "%")
      else os.remove(id .. ".status") if a[1] == "failed" then fail(a[2]) end return a end
    elseif not answered and os.time() - sent > 30 then os.remove(id .. ".job") fail("The Datamosh app didn't answer. Open it once by hand, then try again.") end
  end
end

-- ---- reading the timeline ----
local function here()
  local project = resolve:GetProjectManager():GetCurrentProject()
  local line = project and project:GetCurrentTimeline() if not line then fail("Open a timeline first.") end
  local rate = tonumber((tostring(line:GetSetting("timelineFrameRate")):match("[%d%.]+"))) or 24
  local whole = math.floor(rate + .5) if math.abs(rate - whole) > .001 then rate = whole * 1000 / 1001 end
  return project, line, rate
end
local function playhead(line, rate)
  local h, m, s, sep, f = line:GetCurrentTimecode():match("(%d+):(%d+):(%d+)([:;])(%d+)") if not h then fail("Couldn't read the playhead.") end
  h, m, s, f = tonumber(h), tonumber(m), tonumber(s), tonumber(f)
  local whole = math.floor(rate + .5) local n = (h * 3600 + m * 60 + s) * whole + f
  if sep == ";" then local minutes, drop = h * 60 + m, math.floor(whole / 15 + .5) n = n - drop * (minutes - math.floor(minutes / 10)) end
  return n
end
local function under(line, kind, frame)
  for t = line:GetTrackCount(kind), 1, -1 do for _, item in ipairs(line:GetItemListInTrack(kind, t) or {}) do if item:GetStart() <= frame and item:GetEnd() > frame and item:GetMediaPoolItem() then return item end end end
end
local function source(item, rate)
  local media = item:GetMediaPoolItem() local file = media and media:GetClipProperty("File Path")
  if not file or file == "" then fail(item:GetName() .. " isn't a video or sound file. Use Datamosh the In to Out range for that.") end
  local length, from, to = item:GetDuration() / rate, nil, nil
  pcall(function() from, to = item:GetSourceStartTime(), item:GetSourceEndTime() end)
  if from and to and math.abs((to - from) - length) > 3 / rate then fail(item:GetName() .. " has its speed changed. Use Datamosh the In to Out range for that.") end
  return file, from or item:GetLeftOffset() / rate, length
end
local function number(box, name, low, high) local v = tonumber((box.Text:gsub(",", "."))) if not v or v < low or v > high then fail(name .. " has to be a number between " .. low .. " and " .. high .. ".") end return v end
local function mod(a, b) local m = a % b if m < .02 or b - m < .02 then return 0 end return m end
local function choices(items, start, length)
  local bpm, every = number(items.Bpm, "BPM", 40, 300), BARS[items.Every.Value + 1]
  local first, drop = number(items.First, "First beat", -36000, 36000), nil if items.Drop.Text:match("%S") then drop = number(items.Drop, "Drop", -36000, 36000) end
  return { ["do"] = "mosh", sound = 0, bpm = bpm, every = every, melt = SHARE[items.Melt.Value + 1] * every, loop = items.Loop.Value + 2, smear = items.Smear.Value / 10, scale = SIZES[items.Size.Value + 1], damage = 3 + math.floor(items.Damage.Value * 2.8 + .5), style = items.Style.CurrentIndex,
    offset = ("%.6f"):format(mod((drop or first) - start, every * 240 / bpm)), drop = drop and drop > start and drop < start + length and ("%.6f"):format(drop - start) or -1 }
end
local function freeName(items, name, bpm)
  local dir = items.Folder.Text:gsub("[\\/]+$", "") bmd.createdir(dir)
  name = name:gsub("%.%w%w%w?%w?$", ""):gsub('[\\/:*?"<>|]', " "):sub(1, 80)
  local n = 1 while true do local f = dir .. slash .. name .. " datamosh " .. bpm .. "bpm" .. (n > 1 and " " .. n or "") .. ".mp4" if not exists(f) then return f end n = n + 1 end
end
-- The result goes on a new video track on top, so nothing gets overwritten.
local function place(project, line, file, frame)
  local pool = project:GetMediaPool() local media = pool:ImportMedia({ file }) if not media or not media[1] then fail("The video is saved, but Resolve didn't import it. It's at " .. file) end
  if not line:AddTrack("video") then fail("The video is in your media pool, but Resolve didn't add a track for it.") end
  local made = pool:AppendToTimeline({ { mediaPoolItem = media[1], mediaType = 1, trackIndex = line:GetTrackCount("video"), recordFrame = frame } })
  if not made or not made[1] or made[1] == true then fail("The video is in your media pool. Resolve didn't place it, so drag it onto the timeline.") end
  return made[1]
end

local work = {}
function work.Listen(items)
  local _, line, rate = here() local frame = playhead(line, rate) local item = under(line, "audio", frame) or under(line, "video", frame) if not item then fail("Put the playhead over your song first.") end
  local file, from = source(item, rate) local at = (item:GetStart() - line:GetStartFrame()) / rate - from
  local a = send(items, item:GetName(), { ["do"] = "listen", input = file }) local drop = tonumber(a[4])
  local function r(x) return tostring(math.floor(x * 1000 + .5) / 1000) end
  items.Bpm.Text, items.First.Text, items.Drop.Text = a[2], r(tonumber(a[3]) + at), drop > 0 and r(drop + at) or ""
  say(items, "Heard " .. a[2] .. " bpm" .. (drop > 0 and ". The drop hits at " .. items.Drop.Text .. " seconds." or ". No clear drop."))
end
function work.Clip(items)
  local project, line, rate = here() local item = under(line, "video", playhead(line, rate)) if not item then fail("Put the playhead over a video clip first.") end
  local file, from, length = source(item, rate) if length < .5 then fail("That clip is too short. It needs at least half a second.") end
  local start = (item:GetStart() - line:GetStartFrame()) / rate local job = choices(items, start, length)
  job.input, job.output, job.start, job.length = file, freeName(items, item:GetName(), job.bpm), ("%.6f"):format(from), ("%.6f"):format(length)
  local a = send(items, item:GetName(), job) local made = place(project, line, a[2], item:GetStart())
  for _, k in ipairs({ "Pan", "Tilt", "ZoomX", "ZoomY", "RotationAngle", "AnchorPointX", "AnchorPointY", "FlipX", "FlipY", "Opacity", "Scaling" }) do local v = item:GetProperty(k) if v ~= nil then made:SetProperty(k, v) end end
  say(items, "Done. It's on a new track above. Turn that track off to see the original.")
end
function work.Range(items)
  local project, line, rate = here() local zero, a, b = line:GetStartFrame(), nil, nil
  pcall(function() local m = line:GetMarkInOut() m = m and (m.video or m.audio) if m then a, b = m["in"], m["out"] end end)
  if a and a < zero then a = a + zero end if b and b < zero then b = b + zero end a = a or zero b = b or line:GetEndFrame() - 1
  local length = (b - a + 1) / rate if length < .5 then fail("That range is too short. It needs at least half a second.") end
  local start = (a - zero) / rate local job = choices(items, start, length) job.output = freeName(items, line:GetName(), job.bpm)
  local dir, name, before = items.Folder.Text:gsub("[\\/]+$", ""), "datamosh source " .. os.time(), project:GetCurrentRenderFormatAndCodec()
  say(items, "Rendering the range first.")
  if not project:SetCurrentRenderFormatAndCodec("mp4", "H264") then fail("Resolve couldn't switch to H.264 to render the range.") end
  project:SetRenderSettings({ SelectAllFrames = false, MarkIn = a, MarkOut = b, TargetDir = dir, CustomName = name, ExportVideo = true, ExportAudio = false })
  local id = project:AddRenderJob() if not id or id == "" then fail("Resolve didn't take the render. Check that you can write to " .. dir) end
  project:StartRendering({ id }) bmd.wait(1) while project:IsRenderingInProgress() do bmd.wait(.5) end
  project:DeleteRenderJob(id) if before and before.format then pcall(function() project:SetCurrentRenderFormatAndCodec(before.format, before.codec) end) end
  job.input = dir .. slash .. name .. ".mp4" if not exists(job.input) then fail("Resolve didn't finish rendering the range.") end
  local ok, answer = pcall(send, items, line:GetName(), job) os.remove(job.input) if not ok then error(answer, 0) end
  place(project, line, answer[2], a) say(items, "Done. It's on a new track on top. Turn that track off to see the original.")
end

-- ---- the window ----
local disp = bmd.UIDispatcher(ui)
local function beats(b) return b == 0 and "never" or b == .5 and "half a beat" or b == 1 and "1 beat" or b == 4 and "1 bar" or b > 4 and (("%g"):format(math.floor(b / 4 * 100 + .5) / 100)) .. " bars" or ("%g beats"):format(b) end
local rows = {
  { "Every", "Melts every", 4, 2, function(i) return BARS[i + 1] == 1 and "1 bar" or BARS[i + 1] .. " bars" end }, { "Melt", "Melt lasts", 6, 2, function(i, items) return beats(SHARE[i + 1] * BARS[items.Every.Value + 1] * 4) end },
  { "Loop", "Melt movement", 22, 6, function(i) return i + 2 .. " frames" end }, { "Smear", "Cuts that smear", 10, 10, function(i) return i * 10 .. "%" end }, { "Size", "Block size", 4, 0, function(i) return SIZE_NAMES[i + 1] end }, { "Damage", "Damage", 10, 0, function(i) return i * 10 .. "%" end } }
local function line_(...) return ui:HGroup({ Weight = 0, ... }) end
local function name(t) return ui:Label({ Text = t, Weight = 0, MinimumSize = { 110, 0 } }) end
local all = { Spacing = 6,
  line_(name("BPM"), ui:LineEdit({ ID = "Bpm", Text = "148" }), ui:Button({ ID = "Listen", Text = "Listen", Weight = 0, ToolTip = "Put the playhead over your song first" })),
  line_(name("First beat"), ui:LineEdit({ ID = "First", Text = "0" }), ui:Button({ ID = "FirstNow", Text = "Playhead", Weight = 0 })),
  line_(name("Drop"), ui:LineEdit({ ID = "Drop", Text = "" }), ui:Button({ ID = "DropNow", Text = "Playhead", Weight = 0 })),
  line_(name("Style"), ui:ComboBox({ ID = "Style" })) }
for _, r in ipairs(rows) do all[#all + 1] = line_(name(r[2]), ui:Slider({ ID = r[1], Minimum = 0, Maximum = r[3], Value = r[4], Orientation = "Horizontal" }), ui:Label({ ID = r[1] .. "Text", Weight = 0, MinimumSize = { 80, 0 } })) end
all[#all + 1] = line_(name("Saves to"), ui:LineEdit({ ID = "Folder", Text = windows and os.getenv("USERPROFILE") .. "\\Videos\\Datamosh" or os.getenv("HOME") .. "/Movies/Datamosh" }))
all[#all + 1] = ui:Button({ ID = "Clip", Text = "Datamosh the clip at the playhead", Weight = 0 })
all[#all + 1] = ui:Button({ ID = "Range", Text = "Datamosh the In to Out range", Weight = 0 })
all[#all + 1] = ui:Label({ ID = "Say", Text = "Put the playhead on a clip, or set In and Out around your cuts.", WordWrap = true, MinimumSize = { 0, 48 } })
local win = disp:AddWindow({ ID = "Datamosh", WindowTitle = "Datamosh to BPM", Geometry = { 200, 200, 400, 520 } }, ui:VGroup(all))
local items = win:GetItems()
for _, s in ipairs(STYLES) do items.Style:AddItem(s) end
local function show() for _, r in ipairs(rows) do items[r[1] .. "Text"].Text = r[5](items[r[1]].Value, items) end end
for _, r in ipairs(rows) do win.On[r[1]].ValueChanged = show end
local busy = false
local function try(f)
  if busy then return end busy = true
  local ok, e = pcall(f, items) busy = false
  if not ok then say(items, type(e) == "table" and e.words or "Something went wrong. " .. tostring(e)) end
end
for id, f in pairs(work) do win.On[id].Clicked = function() try(f) end end
for _, k in ipairs({ "First", "Drop" }) do win.On[k .. "Now"].Clicked = function() try(function() local _, line, rate = here() items[k].Text = tostring(math.floor((playhead(line, rate) - line:GetStartFrame()) / rate * 1000 + .5) / 1000) end) end end
win.On.Datamosh.Close = function() disp:ExitLoop() end
show() win:Show() disp:RunLoop() win:Hide()
