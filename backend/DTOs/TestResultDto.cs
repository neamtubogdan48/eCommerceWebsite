using System.Text.Json.Serialization;

namespace ECommerceWebsite.DTOs;

// Unit test result details
public sealed class TestResultDto
{
    [JsonPropertyName("testName")]
    public string TestName { get; set; } = string.Empty;

    [JsonPropertyName("suite")]
    public string Suite { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("duration")]
    public int Duration { get; set; }
}
