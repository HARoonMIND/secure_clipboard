using Windows.Security.Credentials.UI;

namespace SecureClipboard.Services;

/// <summary>
/// Asks Windows Hello to verify the user's identity — face/fingerprint
/// if configured, otherwise the Windows PIN. When Hello isn't set up
/// on the machine there is nothing to verify against, so we allow.
/// </summary>
public static class WindowsHello
{
    public static async Task<bool> VerifyAsync(string reason)
    {
        try
        {
            var availability = await UserConsentVerifier.CheckAvailabilityAsync();
            if (availability != UserConsentVerifierAvailability.Available)
                return true;

            var result = await UserConsentVerifier.RequestVerificationAsync(reason);
            return result == UserConsentVerificationResult.Verified;
        }
        catch
        {
            return true;
        }
    }
}
