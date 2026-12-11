namespace DevBetterWeb.Web.Models;

public class ApiSettings
{
  /// <summary>
  /// Placeholder value committed to appsettings files. Never accepted as a real key.
  /// </summary>
  public const string PlaceholderApiKey = "[api key string goes here]";

  public string ApiKey { get; set; } = "";

  /// <summary>
  /// True when <paramref name="apiKey"/> is a usable key: not null, empty, whitespace, or the repo placeholder.
  /// </summary>
  public static bool IsConfigured(string? apiKey) =>
    !string.IsNullOrWhiteSpace(apiKey) && apiKey != PlaceholderApiKey;
}
