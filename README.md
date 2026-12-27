# beat-datamosh

Datamosh any video in time with your song. Drag a video onto the icon, type the BPM, get a new moshed file.

![Before and after datamosh](example.jpg)

**Made by [middeko](https://open.spotify.com/artist/6eRXVe0pLepek07oUikflN), melodic rage from Baltimore. If this saves you time, [stream SAMEWAY on Spotify](https://open.spotify.com/track/5wqYh09OdgJXqqejeXaqPo).**

## What it does

- Finds every cut and removes its keyframe, so each shot smears into the next one
- Melts the last bar of every 4 bars, locked to your BPM
- Resets to a clean picture after each melt, so it hits again on the next phrase
- Keeps the audio and never touches your original file

## Setup

1. Install [Node.js](https://nodejs.org) 22 or newer
2. Install [FFmpeg](https://ffmpeg.org/download.html) and add it to PATH. If you have Shutter Encoder in its default folder, the script also looks for the copy that comes with it.
3. Download this repo with **Code > Download ZIP** and unzip it

## Use it

**Windows:** drag a video onto `DATAMOSH.cmd` and type the BPM.

**Terminal:**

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
| `--output` | Where to save the file | next to the original |

For a heavier look, try `--every 2 --melt 1`.

## Good to know

- Output is capped at 1080p. The blocks look better that way.
- It assumes 4/4.
- Footage with lots of cuts and movement moshes hardest.
- You need rights to any footage you publish.

## More

Listen to **middeko** on [Spotify](https://open.spotify.com/artist/6eRXVe0pLepek07oUikflN). If you make something with this, use one of my songs under it and tag me on X at [@middeko](https://x.com/middeko).

Example image: before and after. Footage from *Dysphoria* (2026 short film), moshed with this script and edited in VEGAS Pro.

MIT license.
