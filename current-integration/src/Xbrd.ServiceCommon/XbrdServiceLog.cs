using System.Text;

namespace Xbrd.ServiceCommon;

internal static class XbrdServiceLog
{
    internal static async Task<int> RunUntilShutdownAsync(Func<CancellationToken, Task<int>> run)
    {
        using var stop = new CancellationTokenSource();
        void Cancel()
        {
            try { stop.Cancel(); }
            catch (ObjectDisposedException) { } // An exit callback raced unsubscription.
        }
        void OnInterrupt(object? sender, ConsoleCancelEventArgs args) { args.Cancel = true; Cancel(); }
        void OnExit(object? sender, EventArgs args) => Cancel();
        Console.CancelKeyPress += OnInterrupt;
        AppDomain.CurrentDomain.ProcessExit += OnExit;
        try { return await run(stop.Token).ConfigureAwait(false); }
        finally
        {
            Console.CancelKeyPress -= OnInterrupt;
            AppDomain.CurrentDomain.ProcessExit -= OnExit;
        }
    }

    /// <summary>Keeps stdout ASCII-only so redirected capture never suffers an encoding mismatch.</summary>
    internal static string AsciiSafe(string text)
    {
        if (text.All(static ch => ch is >= ' ' and <= '~'))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            builder.Append(ch is >= ' ' and <= '~' ? ch : '?');
        }

        return builder.ToString();
    }
}
