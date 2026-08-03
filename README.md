# NoteBoy

A Windows desktop app that records your system audio (whatever's playing through your speakers) mixed together with your microphone, and can transcribe the recording to text entirely offline.

Built for capturing calls, meetings, or videos along with your own commentary as a single WAV file, then turning that into a text transcript without sending any audio to the cloud.

## Features

- **Simultaneous system + mic recording** — captures speaker output via WASAPI loopback and microphone input at the same time, mixed into one WAV file.
- **Device selection** — pick which microphone and playback device to record from.
- **Offline transcription** — runs each recording through Windows' built-in `System.Speech` dictation engine, no internet connection or external API required.
- **Simple controls** — start/stop recording, live elapsed time, transcribe the current or any previously saved recording, with a progress bar during transcription.

## How it works

- `AudioRecorder.cs` — opens a `WasapiLoopbackCapture` (system audio) and `WasapiCapture` (microphone) side by side, buffers both, resamples/upmixes the mic feed to match the system format, boosts mic gain (mic capture is typically much quieter than loopback), and mixes both streams down to a single 16-bit WAV via NAudio.
- `Transcriber.cs` — converts the recorded WAV to the mono/16 kHz PCM format the Windows `SpeechRecognitionEngine` dictation grammar requires, then walks the file phrase-by-phrase to build a full transcript, reporting progress as it goes.
- `Form1.cs` — the WinForms UI: device pickers, start/stop button, elapsed timer, and buttons to transcribe the just-finished recording or browse for any past `.wav` file.

Recordings are saved to `Documents\ZoomRecordings\Recording_yyyy-MM-dd_HH-mm-ss.wav`. Transcribing a recording writes a `.txt` file alongside it with the same name and opens it automatically.

## Requirements

- Windows (uses WASAPI and the Windows Speech Recognition engine — Windows-only, will not run on macOS/Linux)
- .NET 10 SDK
- A working microphone and audio output device

## Running

```
dotnet run
```

or open `NoteBoy.csproj` in Visual Studio / Rider and run from there.

## Stack

- .NET 10, WinForms (`net10.0-windows`)
- [NAudio](https://github.com/naudio/NAudio) for audio capture, mixing, and resampling
- `System.Speech` for offline speech-to-text
