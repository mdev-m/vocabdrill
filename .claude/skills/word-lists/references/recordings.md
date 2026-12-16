# Mode d: a list with recordings

Input: exercises from a source with recorded sound, usually one long recording per section of a book or course, or audio already cut into one file per word (often `.m4a`), plus the text of the exercises.

1. **Folder.** Each list with recordings gets a folder of its own inside a category: `content/<Category>/<list>/<list>.txt`, with its `.wav` files next to it. Never put the folder directly in `content/`: a first-level folder shows as a category of its own. Never edit existing files in `content/`.
2. **Cut**, when the source is one long recording: find the pauses between words with ffmpeg's `silencedetect` (`ffmpeg -i in.m4a -af silencedetect=noise=-35dB:d=0.4 -f null -`), cut each word with `ffmpeg -ss START -to END -i in.m4a`, keep about 0.1 s of silence on each side, and match the pieces to the exercises in source order. If the number of pieces differs from the number of exercises, stop and report the mismatch instead of guessing.
3. **Convert** every piece to WAV, 16-bit PCM, mono, 22,050 Hz. Other encodings may not play on Windows.

   ```bash
   afconvert -f WAVE -d LEI16@22050 -c 1 in.m4a out.wav
   ```

   Without macOS: `ffmpeg -i in.m4a -ac 1 -ar 22050 -c:a pcm_s16le out.wav`.
4. **Name** each file after its answer, in ASCII lower case with `-` between words and no accents (`vous gobez` → `vous-gobez.wav`, `j'aurai` → `j-aurai.wav`). Add `-2`, `-3` when two answers give the same name. The name must end in `.wav` and contain no `/` or `\`.
5. **Link**: write `# vocabdrill-audio: <name>.wav` on the line right above its pair. Pairs without a recording get no line; vocabdrill reads them with the voice.

   ```
   # vocabdrill-audio: vous-gobez.wav
   Vous gob[é] (you swallow)	vous gobez
   # vocabdrill-audio: un-boulanger.wav
   Un boulang[é] (a baker)	un boulanger
   ```

6. **Check**: `check-list.sh` reports audio lines with a bad name, files that are missing, and `.wav` files in the folder that no line uses. Listen to two or three pieces from the start, middle, and end (`afplay <file>`) to confirm that the cuts match their words, and say in the report which you checked.
