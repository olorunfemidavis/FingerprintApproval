using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Security.Credentials.UI;

namespace FingerprintApproval;

internal static class WindowsHello
{
    /// <summary>Returns null when the user is verified, or the reason they were not.</summary>
    public static async Task<string?> VerifyAsync(IntPtr window, string message, CancellationToken cancel)
    {
        var available = await UserConsentVerifier.CheckAvailabilityAsync();
        if (available != UserConsentVerifierAvailability.Available)
            return $"Windows Hello is not ready ({available}). Set it up in Settings > Accounts > Sign-in options.";

        // Desktop programs must say which window the prompt belongs to.
        var interop = (IUserConsentVerifierInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(UserConsentVerifier));
        var iid = typeof(IAsyncOperation<UserConsentVerificationResult>).GUID;
        // Cancelling also closes the Windows Hello prompt.
        var result = await interop.RequestVerificationForWindowAsync(window, message, ref iid).AsTask(cancel);

        return result switch
        {
            UserConsentVerificationResult.Verified => null,
            UserConsentVerificationResult.Canceled => "The user cancelled Windows Hello.",
            _ => $"Windows Hello did not verify the user ({result})."
        };
    }

    [ComImport, Guid("39E050C3-4E74-441A-8DC0-B81104DF949C"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
    private interface IUserConsentVerifierInterop
    {
        IAsyncOperation<UserConsentVerificationResult> RequestVerificationForWindowAsync(
            IntPtr appWindow, [MarshalAs(UnmanagedType.HString)] string message, [In] ref Guid riid);
    }
}
