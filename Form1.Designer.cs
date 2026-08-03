namespace NoteBoy;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    private Button btnStartStop;
    private Label lblStatus;
    private Label lblElapsedTime;
    private System.Windows.Forms.Timer timerElapsed;
    private Label lblMicrophone;
    private ComboBox cmbMicrophone;
    private Label lblSpeaker;
    private ComboBox cmbSpeaker;
    private Button btnTranscribe;
    private Button btnTranscribeFile;
    private ProgressBar pbTranscribe;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        btnStartStop = new Button();
        lblStatus = new Label();
        lblElapsedTime = new Label();
        timerElapsed = new System.Windows.Forms.Timer(components);
        lblMicrophone = new Label();
        cmbMicrophone = new ComboBox();
        lblSpeaker = new Label();
        cmbSpeaker = new ComboBox();
        btnTranscribe = new Button();
        btnTranscribeFile = new Button();
        pbTranscribe = new ProgressBar();

        var pipFont = new Font("Consolas", 9F);

        // lblMicrophone
        lblMicrophone.AutoSize = false;
        lblMicrophone.Location = new Point(12, 15);
        lblMicrophone.Size = new Size(90, 20);
        lblMicrophone.Text = "MICROPHONE:";
        lblMicrophone.TextAlign = ContentAlignment.MiddleLeft;
        lblMicrophone.ForeColor = PipGreen;

        // cmbMicrophone
        cmbMicrophone.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbMicrophone.Location = new Point(108, 12);
        cmbMicrophone.Size = new Size(200, 24);
        StyleComboBox(cmbMicrophone);

        // lblSpeaker
        lblSpeaker.AutoSize = false;
        lblSpeaker.Location = new Point(12, 45);
        lblSpeaker.Size = new Size(90, 20);
        lblSpeaker.Text = "SYSTEM AUDIO:";
        lblSpeaker.TextAlign = ContentAlignment.MiddleLeft;
        lblSpeaker.ForeColor = PipGreen;

        // cmbSpeaker
        cmbSpeaker.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbSpeaker.Location = new Point(108, 42);
        cmbSpeaker.Size = new Size(200, 24);
        StyleComboBox(cmbSpeaker);

        // btnStartStop
        btnStartStop.Location = new Point(90, 80);
        btnStartStop.Size = new Size(140, 40);
        btnStartStop.Text = "► START RECORDING";
        btnStartStop.Click += btnStartStop_Click;
        StyleButton(btnStartStop);

        // lblElapsedTime
        lblElapsedTime.AutoSize = false;
        lblElapsedTime.Font = new Font("Consolas", 16F, FontStyle.Bold);
        lblElapsedTime.Location = new Point(90, 130);
        lblElapsedTime.Size = new Size(140, 30);
        lblElapsedTime.Text = "00:00:00";
        lblElapsedTime.TextAlign = ContentAlignment.MiddleCenter;
        lblElapsedTime.ForeColor = PipGreen;

        // lblStatus
        lblStatus.AutoSize = false;
        lblStatus.BorderStyle = BorderStyle.FixedSingle;
        lblStatus.Location = new Point(12, 170);
        lblStatus.Size = new Size(296, 40);
        lblStatus.Text = "READY";
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        lblStatus.ForeColor = PipGreen;
        lblStatus.BackColor = PipPanel;

        // pbTranscribe
        pbTranscribe.Location = new Point(12, 213);
        pbTranscribe.Size = new Size(296, 10);
        pbTranscribe.Minimum = 0;
        pbTranscribe.Maximum = 100;
        pbTranscribe.Style = ProgressBarStyle.Continuous;
        SetProgressBarColors(pbTranscribe, PipGreen, PipPanel);

        // btnTranscribe
        btnTranscribe.Enabled = false;
        btnTranscribe.Location = new Point(90, 230);
        btnTranscribe.Size = new Size(140, 32);
        btnTranscribe.Text = "TRANSCRIBE LAST";
        btnTranscribe.Click += btnTranscribe_Click;
        StyleButton(btnTranscribe);

        // btnTranscribeFile
        btnTranscribeFile.Location = new Point(90, 267);
        btnTranscribeFile.Size = new Size(140, 32);
        btnTranscribeFile.Text = "TRANSCRIBE FILE…";
        btnTranscribeFile.Click += btnTranscribeFile_Click;
        StyleButton(btnTranscribeFile);

        // timerElapsed
        timerElapsed.Interval = 500;
        timerElapsed.Tick += timerElapsed_Tick;

        // Form1
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(320, 313);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = PipBlack;
        ForeColor = PipGreen;
        Font = pipFont;
        Controls.Add(lblMicrophone);
        Controls.Add(cmbMicrophone);
        Controls.Add(lblSpeaker);
        Controls.Add(cmbSpeaker);
        Controls.Add(btnStartStop);
        Controls.Add(lblElapsedTime);
        Controls.Add(lblStatus);
        Controls.Add(pbTranscribe);
        Controls.Add(btnTranscribe);
        Controls.Add(btnTranscribeFile);
        Text = "NoteBoy";
    }

    // Windows draws ProgressBar with the OS theme color regardless of ForeColor/BackColor unless
    // told otherwise via these common-control messages - the standard WinForms workaround.
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    private const int PBM_SETBARCOLOR = 0x0409;
    private const int PBM_SETBKCOLOR = 0x2001;

    private static void SetProgressBarColors(ProgressBar bar, Color barColor, Color backColor)
    {
        bar.BackColor = backColor;
        bar.HandleCreated += (_, _) =>
        {
            SendMessage(bar.Handle, PBM_SETBARCOLOR, IntPtr.Zero, (IntPtr)ColorTranslator.ToWin32(barColor));
            SendMessage(bar.Handle, PBM_SETBKCOLOR, IntPtr.Zero, (IntPtr)ColorTranslator.ToWin32(backColor));
        };
    }

    // Classic Pip-Boy CRT palette: near-black chassis, phosphor green everything else.
    private static readonly Color PipBlack = Color.FromArgb(6, 12, 6);
    private static readonly Color PipPanel = Color.FromArgb(3, 8, 3);
    private static readonly Color PipGreen = Color.FromArgb(88, 255, 96);
    private static readonly Color PipGreenDim = Color.FromArgb(38, 120, 42);

    private static void StyleButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.FromArgb(3, 8, 3);
        b.ForeColor = PipGreen;
        b.Font = new Font("Consolas", 9F, FontStyle.Bold);
        b.FlatAppearance.BorderColor = PipGreen;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(10, 30, 10);
        b.FlatAppearance.MouseDownBackColor = PipGreenDim;
    }

    private static void StyleComboBox(ComboBox c)
    {
        c.FlatStyle = FlatStyle.Flat;
        c.BackColor = PipPanel;
        c.ForeColor = PipGreen;
        c.DrawMode = DrawMode.OwnerDrawFixed;
        c.ItemHeight = 16;
        c.DrawItem += ComboBox_DrawItem;
    }

    private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
    {
        var box = (ComboBox)sender;
        e.DrawBackground();
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var bg = new SolidBrush(selected ? PipGreenDim : PipPanel);
        e.Graphics.FillRectangle(bg, e.Bounds);
        if (e.Index >= 0)
        {
            using var fg = new SolidBrush(PipGreen);
            e.Graphics.DrawString(box.GetItemText(box.Items[e.Index]), e.Font ?? box.Font, fg, e.Bounds);
        }
        e.DrawFocusRectangle();
    }

    #endregion
}
