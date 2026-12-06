using System.Drawing;
using System.Windows.Forms;
using OpenCvSharp;
using Timer = System.Windows.Forms.Timer;
using Rectangle = System.Drawing.Rectangle;

// Main program: scan the screen, update the state, draw the overlay.
sealed class FlowReset : Overlay
{
    private const int ScanIntervalMs = 500;
    private const int DisplayIntervalMs = 100;
    private const double SearchLeft = 0.40;
    private const double SearchHeight = 0.4025;
    private readonly Recognition recognition = new Recognition();
    private readonly Countdown countdown = new Countdown();
    private readonly Bitmap icon;
    private readonly Timer scan = new Timer();
    private readonly Timer display = new Timer();
    private int buildStage;
    private int missingScans;
    private int pendingStage = -1;
    private int stageScans;
    private bool resetReady;
    private Mat? debug;
    private Hit? hit;

    public FlowReset() : base("FlowReset", 2)
    {
        ShowIcon = true;
        Icon = new System.Drawing.Icon(Asset("Assets/Flow.ico"));
        using Bitmap original = new Bitmap(Asset("Assets/crystal.png"));
        icon = new Bitmap(original);
        using (Graphics graphics = Graphics.FromImage(icon))
        {
            graphics.FillRectangle(Brushes.Black, 22, 24, 15, 13);
        }
        CreateMenu();
        scan.Interval = ScanIntervalMs;
        scan.Tick += ScanTick;
        display.Interval = DisplayIntervalMs;
        display.Tick += DisplayTick;
        scan.Start();
        display.Start();
        FormClosed += Cleanup;
    }

    private void ScanTick(object? sender, EventArgs e)
    {
        Scan();
    }

    private void DisplayTick(object? sender, EventArgs e)
    {
        Invalidate();
    }

    private void Cleanup(object? sender, FormClosedEventArgs e)
    {
        scan.Dispose();
        display.Dispose();
        if (debug != null)
        {
            debug.Dispose();
        }
        icon.Dispose();
    }

    private void Scan()
    {
        Rectangle screen = Screen.AllScreens[MonitorIndex].Bounds;
        FindBuff(screen);
        FindResetMessage(screen);
        KeepOverlayOnTop();
        Invalidate();
    }

    private void FindBuff(Rectangle screen)
    {
        int left = (int)(screen.Width * SearchLeft);
        Rectangle area = new Rectangle(screen.X + left, screen.Y, screen.Width - left,
            (int)(screen.Height * SearchHeight));
        try
        {
            using Mat frame = Capture(area);
            Hit match = recognition.Find(frame, Now);
            hit = match;
            bool buffFound = match.Score > 0.78;
            if (debug != null)
            {
                debug.Dispose();
            }
            debug = frame.Clone();
            if (!buffFound || match.X + match.Size > frame.Width || match.Y + match.Size > frame.Height)
            {
                MissingBuff();
                return;
            }
            using Mat buff = new Mat(frame, new Rect(match.X, match.Y, match.Size, match.Size));
            missingScans = 0;
            int detectedStage = BuffStage.Read(buff);
            // Confirm changes twice to avoid flicker from one imperfect scan.
            if (detectedStage != pendingStage)
            {
                pendingStage = detectedStage;
                stageScans = 1;
            }
            else
            {
                stageScans++;
            }
            if (stageScans >= 2 && buildStage != detectedStage)
            {
                buildStage = detectedStage;
                countdown.Clear();
            }
            // Never interpret the stack marker or an unnumbered icon as time.
            if (detectedStage == 3 && buildStage == 3)
            {
                (int? normal, int? high) = recognition.Digits(buff);
                countdown.Observe(normal, high, Now);
            }
        }
        catch
        {
            MissingBuff();
        }
    }

    private void MissingBuff()
    {
        missingScans++;
        pendingStage = -1;
        stageScans = 0;
        countdown.MissingIcon();
        if (missingScans >= 2)
        {
            buildStage = 0;
            countdown.Clear();
        }
    }

    private void FindResetMessage(Rectangle screen)
    {
        // The text is searched independently of the buff icon.
        Rectangle center = new Rectangle(screen.X + (int)(screen.Width * .22),
            screen.Y + (int)(screen.Height * .20),
            (int)(screen.Width * .56), (int)(screen.Height * .42));
        try
        {
            using Mat frame = Capture(center);
            if (recognition.Message(frame, Now))
            {
                resetReady = true;
            }
        }
        catch { }
    }

    protected override void KeyPressed(int key)
    {
        // The number keys 1 to 6 consume a reset. CTRL does not.
        bool skillKey = (key >= (int)Keys.D1 && key <= (int)Keys.D6) ||
                        (key >= (int)Keys.NumPad1 && key <= (int)Keys.NumPad6);
        if (skillKey)
        {
            resetReady = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Keep unused window space transparent.
        e.Graphics.Clear(BackColor);
        DrawReset(e.Graphics);
        DrawBuff(e.Graphics);
    }

    private void DrawReset(Graphics g)
    {
        Rectangle area = new Rectangle(0, 0, Side, Side);
        if (resetReady)
        {
            Tile(g, area, "#164e28", "#69ff79");
            Label(g, area, "Reset", "#a9ff83", .19f, true);
        }
        else
        {
            Tile(g, area, "#54202b", "#ff4545");
            Label(g, area, "No\nReset", "#ff6565", .19f, true);
        }
    }

    private void DrawBuff(Graphics g)
    {
        Rectangle area = new Rectangle(0, Side + 4, Side, Side);
        g.DrawImage(icon, area);
        if (buildStage != 3)
        {
            using SolidBrush shade = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
            g.FillRectangle(shade, area);
            if (buildStage == 0)
            {
                Label(g, area, "No Flow\nBuff found", "#dddddd", .17f);
            }
            else
            {
                Label(g, area, "Building\nFlow", "#ffdb75", .17f);
            }
            return;
        }
        int? seconds = countdown.Remaining(Now);
        string color = "#dddddd";
        if (seconds > 0)
        {
            color = "#a9ff83";
        }
        if (seconds < 10)
        {
            using SolidBrush shade = new SolidBrush(Color.FromArgb(100, 255, 0, 0));
            g.FillRectangle(shade, area);
            using Pen pen = new Pen(C("#ff4545"), 3);
            g.DrawRectangle(pen, area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
            color = "#ff6565";
        }
        string text = "?";
        if (seconds.HasValue)
        {
            text = seconds.Value.ToString();
        }
        Label(g, area, text, color, .36f, true);
    }

    private void CreateMenu()
    {
        ToolStripMenuItem monitors = new ToolStripMenuItem("Monitor");
        for (int i = 0; i < Screen.AllScreens.Length; i++)
        {
            Rectangle bounds = Screen.AllScreens[i].Bounds;
            ToolStripMenuItem item = new ToolStripMenuItem($"Monitor {i + 1} ({bounds.Width}x{bounds.Height})");
            item.Tag = i;
            item.Click += MonitorClicked;
            monitors.DropDownItems.Add(item);
        }
        Menu.Items.Add(monitors);
        Menu.Items.Add("Restore default overlay position", null, RestorePositionClicked);
        Menu.Items.Add("Start 60-second countdown manually", null, ManualStartClicked);
        Menu.Items.Add("Save debug image", null, DebugClicked);
        Menu.Items.Add("Exit", null, ExitClicked);
    }

    private void MonitorClicked(object? sender, EventArgs e)
    {
        ToolStripMenuItem? item = sender as ToolStripMenuItem;
        if (item != null && item.Tag is int index)
        {
            SelectMonitor(index);
        }
    }

    private void RestorePositionClicked(object? sender, EventArgs e)
    {
        DefaultPosition();
        Save();
    }

    private void ManualStartClicked(object? sender, EventArgs e)
    {
        buildStage = 3;
        pendingStage = 3;
        stageScans = 2;
        missingScans = 0;
        countdown.Start(Now);
        Invalidate();
    }

    private void DebugClicked(object? sender, EventArgs e)
    {
        SaveDebug();
    }

    private void ExitClicked(object? sender, EventArgs e)
    {
        Close();
    }

    private void SelectMonitor(int index)
    {
        MonitorIndex = index;
        DefaultPosition();
        recognition.Clear();
        countdown.Clear();
        buildStage = 0;
        pendingStage = -1;
        stageScans = 0;
        missingScans = 0;
        resetReady = false;
        Save();
        Invalidate();
    }

    private void DefaultPosition()
    {
        Rectangle screen = Screen.AllScreens[MonitorIndex].Bounds;
        Location = new System.Drawing.Point(screen.X + (int)(screen.Width * .615), screen.Y + (int)(screen.Height * .84));
        Clamp();
    }

    private void SaveDebug()
    {
        if (debug == null || hit == null || hit.Size <= 0)
        {
            return;
        }
        try
        {
            Cv2.ImWrite(Asset("debug_capture.png"), debug);
            using Mat roi = new Mat(debug, new Rect(hit.X, hit.Y,
                Math.Min(hit.Size, debug.Width - hit.X), Math.Min(hit.Size, debug.Height - hit.Y)));
            Cv2.ImWrite(Asset("debug_icon.png"), roi);
        }
        catch (Exception error) { MessageBox.Show(error.Message); }
    }
}
