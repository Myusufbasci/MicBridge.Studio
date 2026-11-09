using System.Net;
using System.Text;
using System.Text.Json;
using MicBridge.Business.Ai;
using MicBridge.Core.Dtos;
using MicBridge.Core.Exceptions;
using Xunit;

namespace MicBridge.Tests;

public class GeminiAiServiceTests
{
    private const string FakeKey = "fake-test-key-123";

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }

        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return _respond(request);
        }
    }

    // Wraps the model's JSON text into the Gemini generateContent envelope.
    private static HttpResponseMessage Envelope(string modelJson)
    {
        var body = JsonSerializer.Serialize(new
        {
            candidates = new[] { new { content = new { parts = new[] { new { text = modelJson } } } } }
        });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private static (GeminiAiService Service, FakeHandler Handler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond, string apiKey = FakeKey)
    {
        var handler = new FakeHandler(respond);
        var service = new GeminiAiService(new HttpClient(handler), new GeminiOptions { ApiKey = apiKey });
        return (service, handler);
    }

    [Fact]
    public async Task GenerateVoicePreset_ParsesCannedResponse()
    {
        var (service, handler) = Create(_ => Envelope(
            "{\"presetName\":\"Askeri Telsiz\",\"pitchShiftSemitones\":2.5,\"gateThresholdDb\":-35,\"eqLowGainDb\":-12,\"eqMidGainDb\":8,\"eqHighGainDb\":-8,\"limiterThresholdDb\":-1,\"description\":\"Telsiz sesi\"}"));

        var result = await service.GenerateVoicePresetAsync("Eski bir telsizden konuşan pilot gibi");

        Assert.Equal("Askeri Telsiz", result.PresetName);
        Assert.Equal(2.5, result.PitchShiftSemitones);
        Assert.Equal(-12, result.EqLowGainDb);
        Assert.Equal(-1, result.LimiterThresholdDb);
        Assert.Equal("Telsiz sesi", result.Description);
        Assert.Contains("application/json", handler.LastBody);
        Assert.Contains("responseSchema", handler.LastBody);
    }

    [Fact]
    public async Task Request_CarriesKeyInHeaderAndNotInUrlOrBody()
    {
        var (service, handler) = Create(_ => Envelope("{\"audioTrackId\":null,\"reason\":\"yok\"}"));

        await service.SearchSoundSemanticAsync("coşkulu", new[] { new AudioTrackSearchItem(1, "Fanfar", null, new[] { "zafer" }) });

        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal(FakeKey, handler.LastRequest.Headers.GetValues("x-goog-api-key").Single());
        Assert.DoesNotContain(FakeKey, handler.LastRequest.RequestUri!.ToString());
        Assert.DoesNotContain(FakeKey, handler.LastBody);
        Assert.EndsWith(":generateContent", handler.LastRequest.RequestUri.AbsolutePath);
    }

    [Fact]
    public async Task SearchSoundSemantic_ReturnsKnownTrackId()
    {
        var (service, _) = Create(_ => Envelope("{\"audioTrackId\":2,\"reason\":\"Coşkulu bir fanfar.\"}"));
        var library = new[]
        {
            new AudioTrackSearchItem(1, "Yağmur", "Ortam", new[] { "sakin" }),
            new AudioTrackSearchItem(2, "Fanfar", "Komik", new[] { "zafer", "coşku" })
        };

        var result = await service.SearchSoundSemanticAsync("yarış kazandım", library);

        Assert.Equal(2, result.AudioTrackId);
        Assert.Equal("Coşkulu bir fanfar.", result.Reason);
    }

    [Fact]
    public async Task SearchSoundSemantic_RejectsUnknownTrackId()
    {
        var (service, _) = Create(_ => Envelope("{\"audioTrackId\":999,\"reason\":\"uydurma\"}"));

        var result = await service.SearchSoundSemanticAsync("x", new[] { new AudioTrackSearchItem(1, "Yağmur", null, Array.Empty<string>()) });

        Assert.Null(result.AudioTrackId);
    }

    [Fact]
    public async Task SearchSoundSemantic_CapsLibraryAt300Items()
    {
        var (service, handler) = Create(_ => Envelope("{\"audioTrackId\":null,\"reason\":\"\"}"));
        var library = Enumerable.Range(1, 350).Select(i => new AudioTrackSearchItem(i, $"Ses{i}", null, Array.Empty<string>())).ToList();

        await service.SearchSoundSemanticAsync("x", library);

        Assert.Contains("Ses300", handler.LastBody);
        Assert.DoesNotContain("Ses301", handler.LastBody);
    }

    [Fact]
    public async Task SuggestTags_NormalizesTagsAndRestrictsCategory()
    {
        var (service, _) = Create(_ => Envelope("{\"categoryName\":\"oyun efektleri\",\"tags\":[\"#Laser\",\"retro\",\"retro\",\"SciFi\",\"\"]}"));

        var result = await service.SuggestTagsAsync("retro_laser_blast_01.wav", new[] { "Reaksiyonlar", "Oyun Efektleri" });

        Assert.Equal("Oyun Efektleri", result.CategoryName);
        Assert.Equal(new[] { "laser", "retro", "scifi" }, result.Tags);
    }

    [Fact]
    public async Task SuggestTags_UnknownCategoryBecomesNull()
    {
        var (service, _) = Create(_ => Envelope("{\"categoryName\":\"Uydurma\",\"tags\":[\"a\",\"b\",\"c\"]}"));

        var result = await service.SuggestTagsAsync("x.wav", new[] { "Komik" });

        Assert.Null(result.CategoryName);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "kota")]
    [InlineData(HttpStatusCode.NotFound, "modeli bulunamadı")]
    [InlineData(HttpStatusCode.Unauthorized, "geçersiz")]
    [InlineData(HttpStatusCode.Forbidden, "geçersiz")]
    [InlineData(HttpStatusCode.InternalServerError, "yanıt veremiyor")]
    public async Task HttpErrors_MapToTurkishMessages(HttpStatusCode status, string expectedFragment)
    {
        var (service, _) = Create(_ => new HttpResponseMessage(status));

        var ex = await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));

        Assert.Contains(expectedFragment, ex.UserMessage);
    }

    [Fact]
    public async Task MalformedJson_ThrowsAiServiceUnavailable()
    {
        var (service, _) = Create(_ => Envelope("bu json değil {"));

        var ex = await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));

        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task MissingRequiredField_ThrowsAiServiceUnavailable()
    {
        var (service, _) = Create(_ => Envelope("{\"presetName\":\"Robot\"}"));

        await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));
    }

    [Fact]
    public async Task NetworkFailure_IsWrappedWithInnerException()
    {
        var (service, _) = Create(_ => throw new HttpRequestException("bağlantı yok"));

        var ex = await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Timeout_IsWrapped()
    {
        var (service, _) = Create(_ => throw new TaskCanceledException());

        var ex = await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));

        Assert.Contains("zamanında", ex.UserMessage);
    }

    private sealed class HangingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    [Fact]
    public async Task CallerCancellation_AbortsRequest_AndIsNotReportedAsServiceError()
    {
        var service = new GeminiAiService(new HttpClient(new HangingHandler()), new GeminiOptions { ApiKey = FakeKey });
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        var call = service.SearchSoundSemanticAsync("coşkulu", new[] { new AudioTrackSearchItem(1, "Fanfar", null, Array.Empty<string>()) }, cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
    }

    [Theory]
    [InlineData("")]
    [InlineData("YOUR_GEMINI_API_KEY")]
    public async Task MissingOrPlaceholderKey_ThrowsAtCallTime(string key)
    {
        var (service, handler) = Create(_ => Envelope("{}"), key);

        var ex = await Assert.ThrowsAsync<AiServiceUnavailableException>(() => service.GenerateVoicePresetAsync("robot"));

        Assert.Contains("anahtarı tanımlı değil", ex.UserMessage);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task EmptyPrompt_ThrowsValidationException()
    {
        var (service, _) = Create(_ => Envelope("{}"));

        await Assert.ThrowsAsync<EntityValidationException>(() => service.GenerateVoicePresetAsync("   "));
    }

    [Fact]
    public void Load_EnvironmentVariableOverridesFile_AndMissingFileUsesDefaults()
    {
        var original = Environment.GetEnvironmentVariable(GeminiOptions.ApiKeyEnvironmentVariable);
        var path = Path.Combine(Path.GetTempPath(), $"appsettings-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{\"Gemini\":{\"ApiKey\":\"file-key\",\"Model\":\"test-model\",\"TimeoutSeconds\":5}}");
        try
        {
            Environment.SetEnvironmentVariable(GeminiOptions.ApiKeyEnvironmentVariable, null);
            var fromFile = GeminiOptions.Load(path);
            Assert.Equal("file-key", fromFile.ApiKey);
            Assert.Equal("test-model", fromFile.Model);
            Assert.Equal(5, fromFile.TimeoutSeconds);

            Environment.SetEnvironmentVariable(GeminiOptions.ApiKeyEnvironmentVariable, "env-key");
            Assert.Equal("env-key", GeminiOptions.Load(path).ApiKey);

            var missing = GeminiOptions.Load(Path.Combine(Path.GetTempPath(), "yok-" + Guid.NewGuid().ToString("N") + ".json"));
            Assert.Equal("gemini-2.5-flash", missing.Model);
            Assert.Equal(30, missing.TimeoutSeconds);
        }
        finally
        {
            Environment.SetEnvironmentVariable(GeminiOptions.ApiKeyEnvironmentVariable, original);
            File.Delete(path);
        }
    }
}
