using Microsoft.Extensions.Options;

namespace MES.ReportingClient.Services;

/// <summary>
/// Per-browser-tab unlock of the report page. With no key configured the whole application is already limited to
/// this computer (see AccessKeyMiddleware), so the page is open; otherwise the visitor types the key once.
/// </summary>
public sealed class ReportingSession(IOptions<ReportingClientOptions> options)
{
    private bool typedKeyWasCorrect;

    public bool IsUnlocked => string.IsNullOrEmpty(options.Value.AccessKey) || typedKeyWasCorrect;

    public bool TryUnlock(string typedKey)
    {
        typedKeyWasCorrect = AccessKeyMiddleware.KeysMatch(typedKey, options.Value.AccessKey);
        return IsUnlocked;
    }
}
