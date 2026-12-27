# beat-datamosh

Datamosh any video in time with your song. Drag a video onto the icon, type the BPM, get a new moshed file.

![Datamoshed frame](example.jpg)

**Made by [middeko](https://open.spotify.com/artist/6eRXVe0pLepek07oUikflN), melodic rage from Baltimore. If this saves you time, [stream SAMEWAY on Spotify](https://open.spotify.com/track/5wqYh09OdgJXqqejeXaqPo).**

## What it does

- Finds every cut and removes its keyframe, so each shot smears into the next one
- Melts the last bar of every 4 bars, locked to your BPM
- Resets to a clean picture after each melt, so it hits again on the next phrase
- Keeps the audio and never touches your original file

## Get it (Windows)

**[Download beat-datamosh](https://github.com/middeko/beat-datamosh/archive/refs/heads/main.zip)**

1. Unzip it
2. Drag a video onto `DATAMOSH.cmd` and type the BPM

That's it. The first run downloads what it needs by itself, about 200 MB, so give it a minute. After that it works offline.

If Windows says it protected your PC, click **More info**, then **Run anyway**. It shows that for any small free tool that isn't signed. The code is all here if you want to read it first.

Works with any video editor. It takes a normal video file and gives you back a normal mp4.

## Other ways to use it

**Inside VEGAS Pro:** see [the add-on](#vegas-pro-add-on) below.

**Mac, Linux or terminal:** install [Node.js](https://nodejs.org) 22 or newer and [FFmpeg](https://ffmpeg.org/download.html), then run

```
node datamosh.mjs "my video.mp4" --bpm 148
```

The new file saves next to the original as `my video datamosh 148bpm.mp4`.

| Option | What it does | Default |
|---|---|---|
| `--bpm` | Tempo of the song, 40 to 300 | required |
| `--every` | Phrase length in bars | 4 |
| `--melt` | Bars that melt at the end of each phrase | 1 |
| `--offset` | Time of the first downbeat in seconds | 0 |
| `--blocks` | `fine` or `big` glitch blocks | fine |
| `--start` | Where to start in the video, in seconds | 0 |
| `--length` | How many seconds to use | the whole video |
| `--output` | Where to save the file | next to the original |

For a heavier look, try `--every 2 --melt 1`.

## VEGAS Pro add-on

Datamosh a clip without leaving the timeline. Works with VEGAS Pro 14 and up in theory. It was built against VEGAS Pro 23.

1. Download and unzip it, same as above
2. Double-click `INSTALL FOR VEGAS.cmd`. It gets what it needs by itself.
3. In VEGAS, select one or more video clips
4. Go to **Tools > Scripting > Datamosh to BPM** and type the BPM

- Only the part of the video you used gets moshed, not the whole source file
- The melt lines up with your song on the timeline. If the song doesn't start at 0:00, type when it does.
- The result goes in as a second take, so you can switch back to the original any time

It's new. If something breaks, open an issue.

## Good to know

- Output is capped at 1080p
- It assumes 4/4
- The first run puts Node.js and FFmpeg in `%LOCALAPPDATA%\beat-datamosh`. Nothing is installed system-wide. Delete that folder to remove them.
- Footage with lots of cuts and movement moshes hardest.
- You need rights to any footage you publish.

## More

Listen to **middeko** on [Spotify](https://open.spotify.com/artist/6eRXVe0pLepek07oUikflN). If you make something with this, use one of my songs under it and tag me on X at [@middeko](https://x.com/middeko).

Example frame: from *Dysphoria* (2026), a short film by [@viszol.00](https://www.instagram.com/viszol.00/), moshed and edited in VEGAS Pro.

MIT license.
