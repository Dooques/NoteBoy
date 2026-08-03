using NAudio.CoreAudioApi;
using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace NoteBoy;

public sealed class AudioRecorder
{
    public event EventHandler<string>? ErrorOccurred;
    public event EventHandler? RecordingStopped;

    public bool IsRecording { get; private set; }

    private const int PumpChunkMs = 100;
    private const float MicGainFactor = 3.0f; // WASAPI mic capture is typically much quieter than system loopback

    private WasapiLoopbackCapture? _systemCapture;
    private WasapiCapture? _micCapture;
    private BufferedWaveProvider? _systemBuffer;
    private BufferedWaveProvider? _micBuffer;
    private IWaveProvider? _finalOutput;
    private WaveFileWriter? _writer;
    private Thread? _pumpThread;
    private volatile bool _stopRequested;

    public void Start(string outputWavPath, MMDevice? micDevice = null, MMDevice? speakerDevice = null)
    {
        if (IsRecording) return;

        using var enumerator = new MMDeviceEnumerator();

        if (speakerDevice == null && !enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
        {
            ErrorOccurred?.Invoke(this, "No speaker/output device detected. Please connect an audio output device and try again.");
            return;
        }

        if (micDevice == null && !enumerator.HasDefaultAudioEndpoint(DataFlow.Capture, Role.Communications))
        {
            ErrorOccurred?.Invoke(this, "No microphone detected. Please connect a microphone and try again.");
            return;
        }

        try
        {
            _systemCapture = speakerDevice != null ? new WasapiLoopbackCapture(speakerDevice) : new WasapiLoopbackCapture();
            _micCapture = micDevice != null ? new WasapiCapture(micDevice) : new WasapiCapture();

            var mixFormat = _systemCapture.WaveFormat;

            _systemBuffer = new BufferedWaveProvider(_systemCapture.WaveFormat)
            {
                BufferDuration = TimeSpan.FromSeconds(5),
                DiscardOnBufferOverflow = true
            };
            _micBuffer = new BufferedWaveProvider(_micCapture.WaveFormat)
            {
                BufferDuration = TimeSpan.FromSeconds(5),
                DiscardOnBufferOverflow = true
            };

            _systemCapture.DataAvailable += (s, e) => _systemBuffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
            _micCapture.DataAvailable += (s, e) => _micBuffer.AddSamples(e.Buffer, 0, e.BytesRecorded);

            ISampleProvider systemSampleProvider = _systemBuffer.ToSampleProvider();

            IWaveProvider micConformed = _micCapture.WaveFormat.SampleRate != mixFormat.SampleRate
                ? new MediaFoundationResampler(_micBuffer, mixFormat.SampleRate) { ResamplerQuality = 60 }
                : _micBuffer;
            ISampleProvider micSampleProvider = micConformed.ToSampleProvider();
            if (micSampleProvider.WaveFormat.Channels == 1 && mixFormat.Channels == 2)
            {
                micSampleProvider = new MonoToStereoSampleProvider(micSampleProvider);
            }
            micSampleProvider = new VolumeSampleProvider(micSampleProvider) { Volume = MicGainFactor };

            var mixer = new MixingSampleProvider(mixFormat) { ReadFully = true };
            mixer.AddMixerInput(systemSampleProvider);
            mixer.AddMixerInput(micSampleProvider);

            _finalOutput = mixer.ToWaveProvider16();
            _writer = new WaveFileWriter(outputWavPath, _finalOutput.WaveFormat);

            _systemCapture.StartRecording();
            _micCapture.StartRecording();

            _stopRequested = false;
            _pumpThread = new Thread(PumpLoop) { IsBackground = true };
            _pumpThread.Start();

            IsRecording = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            CleanupAfterFailure();
            ErrorOccurred?.Invoke(this, $"Could not start recording: {ex.Message}");
        }
    }

    public void Stop()
    {
        if (!IsRecording) return;
        StopInternal(joinPumpThread: true, errorMessage: null);
    }

    private void StopInternal(bool joinPumpThread, string? errorMessage)
    {
        _stopRequested = true;
        if (joinPumpThread)
        {
            _pumpThread?.Join(TimeSpan.FromSeconds(2));
        }

        _systemCapture?.StopRecording();
        _micCapture?.StopRecording();

        try
        {
            if (_finalOutput != null && _writer != null && errorMessage == null)
            {
                // One bounded final read to flush whatever the pump thread hadn't
                // picked up yet. NOT a loop: both BufferedWaveProvider and
                // MixingSampleProvider have ReadFully=true, so Read() always
                // returns a full buffer padded with silence and never reaches 0 -
                // looping here would spin forever and hang the UI thread.
                var buffer = new byte[_finalOutput.WaveFormat.AverageBytesPerSecond * PumpChunkMs / 1000];
                int bytesRead = _finalOutput.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0)
                {
                    _writer.Write(buffer, 0, bytesRead);
                }
            }
            _writer?.Flush();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errorMessage ??= $"Error saving recording: {ex.Message}";
        }
        finally
        {
            // Dispose patches the WAV header with the final chunk sizes, so whatever
            // was captured up to this point remains a valid, playable file even on
            // an error path (e.g. disk full, or the ~4GB WAV size ceiling).
            _writer?.Dispose();
            _systemCapture?.Dispose();
            _micCapture?.Dispose();
            _writer = null;
            _systemCapture = null;
            _micCapture = null;
            _finalOutput = null;
            IsRecording = false;
        }

        if (errorMessage != null)
        {
            ErrorOccurred?.Invoke(this, errorMessage);
        }
        RecordingStopped?.Invoke(this, EventArgs.Empty);
    }

    private void PumpLoop()
    {
        // Chunk size must match the sleep interval: BufferedWaveProvider/MixingSampleProvider
        // always return a FULL buffer (ReadFully=true), padding with silence if not enough
        // real audio has arrived since the last read. Requesting more per read than accumulates
        // per sleep interval means most of each read is silence padding, not real audio.
        var buffer = new byte[_finalOutput!.WaveFormat.AverageBytesPerSecond * PumpChunkMs / 1000];
        while (!_stopRequested)
        {
            try
            {
                int bytesRead = _finalOutput.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0)
                {
                    _writer!.Write(buffer, 0, bytesRead);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A write failure here (disk full, or the ~4GB WAV size ceiling) must not
                // propagate: an unhandled exception on this background thread would crash
                // the whole process. Stop gracefully instead, keeping whatever was captured.
                StopInternal(joinPumpThread: false, errorMessage: $"Recording stopped: {ex.Message}");
                return;
            }
            Thread.Sleep(PumpChunkMs);
        }
    }

    private void CleanupAfterFailure()
    {
        _systemCapture?.Dispose();
        _micCapture?.Dispose();
        _writer?.Dispose();
        _systemCapture = null;
        _micCapture = null;
        _writer = null;
        _finalOutput = null;
        IsRecording = false;
    }
}
