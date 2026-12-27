using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FingerprintApproval;

/// <summary>
/// Antigravity runs this before each terminal command. It reads the command as JSON
/// from standard input and writes its decision as JSON to standard output.
/// </summary>
internal static class Program
{
    // Must stay below the timeout in hooks.json: Antigravity lets the command run if a hook times out.
    private const int DefaultSeconds = 90;
    private const int HardStopSeconds = 10;
    private static int _answered;

    [STAThread]
    private static int Main(string[] args)
    {
        string decision, reason;
        try
        {
            (decision, reason) = Decide(args);
        }
        catch (Exception ex)
        {
            // Any problem blocks the command.
            (decision, reason) = ("deny", "Fingerprint Approval could not check this command: " + ex.Message);
        }

        Answer(decision, reason);
        return 0;
    }

    /// <summary>Writes the decision. Only the first answer counts.</summary>
    private static void Answer(string decision, string reason)
    {
        if (Interlocked.Exchange(ref _answered, 1) != 0)
            Thread.Sleep(Timeout.Infinite); // The hard stop has answered and is closing the program.
        Console.Out.Write(new JavaScriptSerializer().Serialize(
            new Dictionary<string, string> { ["decision"] = decision, ["reason"] = reason }));
        Console.Out.Flush();
    }

    private static (string, string) Decide(string[] args)
    {
        string json;
        using (var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)))
            json = reader.ReadToEnd();

        var input = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<HookInput>(json);
        string? command = input?.toolCall?.args?.CommandLine;
        if (string.IsNullOrWhiteSpace(command))
            return ("deny", "Fingerprint Approval found no command to check.");

        string patterns = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "risky-commands.txt");
        if (!RiskyCommands.Load(patterns).Match(command!))
            return ("allow", "Not on the risky list.");

        // Used by the tests. It never approves anything.
        if (args.Length > 0 && args[0] == "--check")
            return ("deny", "Risky (check only).");

        int seconds = args.Length > 0 && int.TryParse(args[0], out int s) && s > 0 ? Math.Min(s, DefaultSeconds) : DefaultSeconds;

        // If Windows Hello gets stuck, block the command before Antigravity's own time limit lets it run.
        using var hardStop = new System.Threading.Timer(_ =>
        {
            Answer("deny", "Windows Hello did not close in time.");
            Environment.Exit(0);
        }, null, TimeSpan.FromSeconds(seconds + HardStopSeconds), Timeout.InfiniteTimeSpan);

        Application.EnableVisualStyles();
        using var window = new ApprovalWindow(command!, input!.cwd ?? "", seconds);
        Application.Run(window);
        return window.Approved
            ? ("auto_approve", "Approved with Windows Hello.")
            : ("deny", window.Reason + " Do not retry this command or look for another way to do it unless the user asks.");
    }

    // Names match Antigravity's JSON.
    private sealed class HookInput { public ToolCall? toolCall { get; set; } public string? cwd { get; set; } }
    private sealed class ToolCall { public ToolArgs? args { get; set; } }
    private sealed class ToolArgs { public string? CommandLine { get; set; } }
}
