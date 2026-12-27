using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace FingerprintApproval;

/// <summary>Shows the full command while Windows Hello asks for a fingerprint, face or PIN.</summary>
internal sealed class ApprovalWindow : Form
{
    private readonly string _command;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly CancellationTokenSource _cancel = new();
    private bool _finished;
    private bool _promptClosed;

    public bool Approved { get; private set; }
    public string Reason { get; private set; } = "";

    public ApprovalWindow(string command, string folder, int seconds)
    {
        _command = command;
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
            Text = "The agent wants to run a risky command", Dock = DockStyle.Top, Height = 40,
            Font = new Font("Segoe UI Semibold", 14)
        };
        var where = new Label { Text = "Folder: " + folder, Dock = DockStyle.Top, Height = 30, AutoEllipsis = true };
        var box = new TextBox
        {
            Text = command.Replace("\r\n", "\n").Replace("\n", "\r\n"),
            Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill, Font = new Font("Consolas", 11), TabStop = false
        };
        var block = new Button { Text = "Block", Dock = DockStyle.Bottom, Height = 40 };
        block.Click += (_, _) => Finish(false, "The user blocked this command.");

        Controls.Add(box);
        Controls.Add(where);
        Controls.Add(title);
        Controls.Add(block);

        _timer = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
        _timer.Tick += (_, _) => Finish(false, "Nobody approved this command in time.");
        Shown += OnShown;
    }

    private async void OnShown(object? sender, EventArgs e)
    {
        _timer.Start();
        Activate();
        try
        {
            string? problem = await WindowsHello.VerifyAsync(Handle, "Allow the agent to run: " + Shorten(_command), _cancel.Token);
            Finish(problem == null, problem ?? "");
        }
        catch (Exception ex)
        {
            Finish(false, "Windows Hello failed: " + ex.Message);
        }
        finally
        {
            _promptClosed = true;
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
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing the window blocks. Wait for the Windows Hello prompt to go before leaving.
        Finish(false, "The user closed the approval window.");
        if (!_promptClosed)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    private static string Shorten(string command)
    {
        string line = string.Join(" ", command.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= 120 ? line : line.Substring(0, 120) + "... (see the full command in the window)";
    }
}
