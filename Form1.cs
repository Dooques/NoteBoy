using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace NoteBoy;

public partial class Form1 : Form
{
    private readonly AudioRecorder _recorder = new();
    private readonly Stopwatch _stopwatch = new();
    private readonly MMDeviceEnumerator _deviceEnumerator = new();
    private static readonly string SaveFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ZoomRecordings");
    private string _currentFilePath = string.Empty;

    public Form1()
    {
        InitializeComponent();
        _recorder.ErrorOccurred += OnErrorOccurred;
        _recorder.RecordingStopped += OnRecordingStopped;
        PopulateDeviceLists();
        FormClosed += (s, e) => _deviceEnumerator.Dispose();
    }

    private void PopulateDeviceLists()
    {
        var micDevices = _deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active).ToList();
        var speakerDevices = _deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();

        cmbMicrophone.DisplayMember = "FriendlyName";
        cmbMicrophone.DataSource = micDevices;

        cmbSpeaker.DisplayMember = "FriendlyName";
        cmbSpeaker.DataSource = speakerDevices;

        if (micDevices.Count == 0)
        {
            cmbMicrophone.Enabled = false;
        }
        if (speakerDevices.Count == 0)
        {
            cmbSpeaker.Enabled = false;
        }

        SelectDefaultDevice(cmbMicrophone, micDevices, DataFlow.Capture);
        SelectDefaultDevice(cmbSpeaker, speakerDevices, DataFlow.Render);
    }

    private void SelectDefaultDevice(ComboBox comboBox, List<MMDevice> devices, DataFlow flow)
    {
        try
        {
            var defaultDevice = _deviceEnumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            int index = devices.FindIndex(d => d.ID == defaultDevice.ID);
            if (index >= 0)
            {
                comboBox.SelectedIndex = index;
            }
        }
        catch (COMException)
        {
            // no default device available; leave selection unset
        }
    }

    private void btnStartStop_Click(object? sender, EventArgs e)
    {
        if (!_recorder.IsRecording)
        {
            Directory.CreateDirectory(SaveFolder);
            string fileName = $"Recording_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.wav";
            string fullPath = Path.Combine(SaveFolder, fileName);
            _currentFilePath = fullPath;

            var micDevice = cmbMicrophone.SelectedItem as MMDevice;
            var speakerDevice = cmbSpeaker.SelectedItem as MMDevice;

            _recorder.Start(fullPath, micDevice, speakerDevice);

            if (_recorder.IsRecording)
            {
                _stopwatch.Restart();
                timerElapsed.Start();
                btnStartStop.Text = "■ STOP RECORDING";
                lblStatus.Text = "> RECORDING...";
                cmbMicrophone.Enabled = false;
                cmbSpeaker.Enabled = false;
            }
        }
        else
        {
            _recorder.Stop();
            timerElapsed.Stop();
            btnStartStop.Text = "► START RECORDING";
            cmbMicrophone.Enabled = true;
            cmbSpeaker.Enabled = true;
        }
    }

    private void timerElapsed_Tick(object? sender, EventArgs e)
    {
        lblElapsedTime.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");
    }

    private void OnErrorOccurred(object? sender, string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnErrorOccurred(sender, message));
            return;
        }

        timerElapsed.Stop();
        btnStartStop.Text = "► START RECORDING";
        lblStatus.Text = "READY";
        cmbMicrophone.Enabled = true;
        cmbSpeaker.Enabled = true;
        MessageBox.Show(message, "Recording Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void OnRecordingStopped(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnRecordingStopped(sender, e));
            return;
        }

        lblStatus.Text = $"> SAVED: {Path.GetFileName(_currentFilePath)}";
        btnTranscribe.Enabled = File.Exists(_currentFilePath);
    }

    private void btnTranscribe_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_currentFilePath) || !File.Exists(_currentFilePath)) return;
        _ = TranscribeFileAsync(_currentFilePath);
    }

    private void btnTranscribeFile_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose a recording to transcribe",
            Filter = "WAV audio (*.wav)|*.wav|All files (*.*)|*.*",
            InitialDirectory = Directory.Exists(SaveFolder) ? SaveFolder : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _ = TranscribeFileAsync(dialog.FileName);
        }
    }

    private async Task TranscribeFileAsync(string wavPath)
    {
        if (!Transcriber.IsAvailable)
        {
            MessageBox.Show(
                "No speech recognizer is installed on this Windows install, so on-device transcription isn't available here.",
                "Transcription Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnTranscribe.Enabled = false;
        btnTranscribeFile.Enabled = false;
        btnStartStop.Enabled = false;
        string previousStatus = lblStatus.Text;
        lblStatus.Text = $"> TRANSCRIBING {Path.GetFileName(wavPath)}...";

        TimeSpan totalDuration = TimeSpan.Zero;
        try
        {
            using var reader = new WaveFileReader(wavPath);
            totalDuration = reader.TotalTime;
        }
        catch (Exception)
        {
            // Duration unknown (unreadable header) - progress bar just stays at 0 until it jumps to 100.
        }

        // Progress<T> captures this (UI-thread) SynchronizationContext, so Report() from the
        // background recognition thread below marshals back automatically - no manual Invoke needed.
        var progress = new Progress<TimeSpan>(position =>
        {
            if (totalDuration <= TimeSpan.Zero) return;
            double fraction = position.TotalMilliseconds / totalDuration.TotalMilliseconds;
            pbTranscribe.Value = Math.Clamp((int)(fraction * 100), 0, 100);
        });

        try
        {
            string transcript = await Task.Run(() => Transcriber.TranscribeWavFile(wavPath, progress));
            string txtPath = Path.ChangeExtension(wavPath, ".txt");

            if (string.IsNullOrWhiteSpace(transcript))
            {
                lblStatus.Text = previousStatus;
                MessageBox.Show(
                    "The Windows speech recognizer didn't return any text for this recording. It may be too quiet, in an unsupported language, or the on-device engine may need a language pack.",
                    "Transcription Empty", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await File.WriteAllTextAsync(txtPath, transcript);
            lblStatus.Text = $"> TRANSCRIPT SAVED: {Path.GetFileName(txtPath)}";
            Process.Start(new ProcessStartInfo(txtPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            lblStatus.Text = previousStatus;
            MessageBox.Show($"Could not transcribe recording: {ex.Message}", "Transcription Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            pbTranscribe.Value = 0;
            btnTranscribe.Enabled = File.Exists(_currentFilePath);
            btnTranscribeFile.Enabled = true;
            btnStartStop.Enabled = true;
        }
    }
}
