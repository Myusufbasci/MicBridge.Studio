namespace MicBridge.UI;

/// <summary>
/// Yapay zeka çağrıları için ortak arayüz yardımcıları. Gemini servisi iptal belirteci almadığı için
/// iptal, çağrıyı beklemeyi bırakarak yapılır; geç gelen sonuç yok sayılır.
/// </summary>
internal static class AiUi
{
    public const string MissingKeyHint =
        "Gemini API anahtarı tanımlı değil. appsettings.json içindeki Gemini:ApiKey alanına veya GEMINI_API_KEY ortam değişkenine yazın.";

    /// <summary>Görev bitene ya da belirteç iptal edilene kadar bekler; iptalde <see cref="OperationCanceledException"/> fırlatır.</summary>
    public static async Task<T> WithCancellation<T>(this Task<T> task, CancellationToken token)
    {
        var cancelled = new TaskCompletionSource();
        using (token.Register(() => cancelled.TrySetResult()))
        {
            if (await Task.WhenAny(task, cancelled.Task) != task)
            {
                // The abandoned call may still fail later; observing it keeps the failure from surfacing as an unobserved exception.
                _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                throw new OperationCanceledException(token);
            }
        }

        return await task;
    }
}
