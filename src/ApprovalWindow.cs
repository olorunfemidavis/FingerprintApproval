using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FingerprintApproval;

/// <summary>
/// Asks for approval with Windows Hello. This window stays invisible when the Windows Hello prompt
/// can show the whole command. Otherwise it shows the command first, with Continue and Block buttons.
/// </summary>
internal sealed class ApprovalWindow : Form
{
    private const int LongestPromptCommand = 120;

    private readonly string _message;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly CancellationTokenSource _cancel = new();
    private bool _finished;
    private bool _asking;

    public bool Approved { get; private set; }
    public string Reason { get; private set; } = "";

    public ApprovalWindow(string command, string folder, int seconds)
    {
        bool fits = FitsInPrompt(command);
        _message = fits
            ? "Allow the agent to run: " + command.Trim()
            : "Allow the agent to run the command you just read?";
        Text = "Fingerprint Approval";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 460);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        TopMost = true;
        BackColor = Color.White;
        Padding = new Padding(20);

        var title = new Label
        {
            Text = "The agent wants to run this risky command", Dock = DockStyle.Top, Height = 40,
            Font = new Font("Segoe UI Semibold", 14)
        };
        var where = new Label { Text = "Folder: " + folder, Dock = DockStyle.Top, Height = 30, AutoEllipsis = true };
        var box = new TextBox
        {
            Text = command.Replace("\r\n", "\n").Replace("\n", "\r\n"),
            Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill, Font = new Font("Consolas", 11), TabStop = false
        };
        var buttons = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 56, ColumnCount = 2, Padding = new Padding(0, 10, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var block = new Button { Text = "Block", Dock = DockStyle.Fill };
        var proceed = new Button { Text = "Continue", Dock = DockStyle.Fill };
        block.Click += (_, _) => Finish(false, "The user blocked this command.");

        Controls.Add(box);
        Controls.Add(where);
        Controls.Add(title);
        buttons.Controls.Add(block, 0, 0);
        buttons.Controls.Add(proceed, 1, 0);
        Controls.Add(buttons);
        ActiveControl = block;

        _timer = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
        _timer.Tick += (_, _) => Finish(false, "Nobody approved this command in time.");
        // Windows Hello needs a window to belong to, so this one is made invisible instead of being hidden.
        if (fits)
        {
            Opacity = 0;
            ShowInTaskbar = false;
        }

        Shown += (_, _) =>
        {
            _timer.Start();
            Activate();
            if (fits) AskWindowsHello();
        };
        proceed.Click += (_, _) =>
        {
            buttons.Enabled = false;
            Opacity = 0;
            AskWindowsHello();
        };
    }

    private async void AskWindowsHello()
    {
        if (_finished) return;
        _asking = true;
        try
        {
            string? problem = await WindowsHello.VerifyAsync(Handle, _message, _cancel.Token);
            Finish(problem == null, problem ?? "");
        }
        catch (Exception ex)
        {
            Finish(false, "Windows Hello failed: " + ex.Message);
        }
        finally
        {
            _asking = false;
            Close();
        }
    }

    private void Finish(bool approved, string reason)
    {
        if (_finished) return;
        _finished = true;
        _timer.Stop();
        Approved = approved;
        Reason = reason;
        _cancel.Cancel();
        if (!_asking) Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing the window blocks. Wait for the Windows Hello prompt to go before leaving.
        Finish(false, "The user closed the approval window.");
        if (_asking)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    // Line breaks and hidden characters could disguise a command, so those are shown in the window too.
    private static bool FitsInPrompt(string command) =>
        command.Trim().Length <= LongestPromptCommand && command.Trim().All(c => c >= ' ' && c <= '~');
}
