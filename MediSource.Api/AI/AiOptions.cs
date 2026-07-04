namespace MediSource.Api.AI;

/// <summary>
/// Configuration for the Gemini AI gateway. Bound to the "Ai" section in appsettings.json.
/// </summary>
public class AiOptions
{
    public const string Section = "Ai";

    /// <summary>Groq API base URL (https://api.groq.com/openai/v1).</summary>
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";

    /// <summary>Groq API key — stays server-side only, never sent to the browser.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Model name (e.g. llama-3.3-70b-versatile).</summary>
    public string Model { get; set; } = "llama-3.3-70b-versatile";

    /// <summary>Maximum output tokens per response.</summary>
    public int MaxTokens { get; set; } = 800;
}
