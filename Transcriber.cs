using System.Speech.Recognition;
using System.Text;
using NAudio.Wave;
using NAudio.MediaFoundation;
using NAudio.Wave.SampleProviders;

namespace NoteBoy;

public static class Transcriber
{
    private const int RecognizerSampleRate = 16000;

    /// <summary>Whether Windows has a speech recognizer installed at all (rare on a completely fresh machine).</summary>
    public static bool IsAvailable => SpeechRecognitionEngine.InstalledRecognizers().Count > 0;

    /// <summary>
    /// Transcribes a WAV file using the Windows desktop speech engine (offline, on-device).
    /// SpeechRecognitionEngine.Recognize() consumes one phrase per call and advances the file
    /// position; repeated calls walk the whole file, returning null once it hits EOF - unlike
    /// the live-mic RecognizeAsync API, there is no separate "end of stream" event to await.
    /// </summary>
    /// <param name="progress">
    /// Reported after every phrase with how far into the audio the recognizer has reached
    /// (<see cref="SpeechRecognitionEngine.RecognizerAudioPosition"/>) — the only progress signal
    /// this synchronous, one-phrase-at-a-time API exposes.
    /// </param>
    public static string TranscribeWavFile(string wavPath, IProgress<TimeSpan>? progress = null, CancellationToken cancellationToken = default)
    {
        string recognizerInputPath = ConvertForRecognizer(wavPath);
        try
        {
            using var recognizer = new SpeechRecognitionEngine();
            recognizer.LoadGrammar(new DictationGrammar());
            recognizer.SetInputToWaveFile(recognizerInputPath);

            var text = new StringBuilder();
            while (!cancellationToken.IsCancellationRequested)
            {
                RecognitionResult? result = recognizer.Recognize();
                progress?.Report(recognizer.RecognizerAudioPosition);
                if (result == null) break; // end of file
                if (!string.IsNullOrWhiteSpace(result.Text))
                {
                    text.AppendLine(result.Text);
                }
            }
            return text.ToString();
        }
        finally
        {
            if (recognizerInputPath != wavPath)
            {
                File.Delete(recognizerInputPath);
            }
        }
    }

    /// <summary>
    /// SpeechRecognitionEngine's built-in dictation grammar only accepts mono PCM at a handful of
    /// sample rates (8/11/16/22 kHz). Recordings come out of <see cref="AudioRecorder"/> at the
    /// WASAPI mix format (typically 48 kHz stereo) for full-quality playback, which the recognizer
    /// silently fails to attach as input - SetInputToWaveFile "succeeds" but the next Recognize()
    /// call throws "No audio input is supplied to this recognizer". Downmix/resample to a
    /// compatible temp copy here rather than degrading the saved recording itself.
    /// </summary>
    private static string ConvertForRecognizer(string sourcePath)
    {
        using var reader = new WaveFileReader(sourcePath);
        if (reader.WaveFormat.Channels == 1 && reader.WaveFormat.SampleRate == RecognizerSampleRate
            && reader.WaveFormat.BitsPerSample == 16 && reader.WaveFormat.Encoding == WaveFormatEncoding.Pcm)
        {
            return sourcePath; // already compatible, no conversion needed
        }

        ISampleProvider sampleProvider = reader.ToSampleProvider();
        if (sampleProvider.WaveFormat.Channels > 1)
        {
            sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
            {
                LeftVolume = 0.5f,
                RightVolume = 0.5f,
            };
        }

        IWaveProvider waveProvider = sampleProvider.ToWaveProvider16();
        if (waveProvider.WaveFormat.SampleRate != RecognizerSampleRate)
        {
            waveProvider = new MediaFoundationResampler(waveProvider, RecognizerSampleRate) { ResamplerQuality = 60 };
        }

        string tempPath = Path.Combine(Path.GetTempPath(), $"NoteBoy_{Guid.NewGuid():N}.wav");
        WaveFileWriter.CreateWaveFile(tempPath, waveProvider);
        return tempPath;
    }
}
