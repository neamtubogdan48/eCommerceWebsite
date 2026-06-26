using System.Xml.Linq;
using ECommerceWebsite.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class DiagnosticsController : ControllerBase
{
    // Read unit test results and return them as DTOs for the dashboard.
    [HttpGet("tests")]
    public ActionResult<IReadOnlyList<TestResultDto>> GetUnitTestReports()
    {
        var reports = LoadLatestTrxResults();
        return Ok(reports);
    }

    // Loads the latest TRX file from the TestResults folder and converts it to DTOs
    private static IReadOnlyList<TestResultDto> LoadLatestTrxResults()
    {
        var baseDir = AppContext.BaseDirectory;
        var repoRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", ".."));
        var currentDir = Directory.GetCurrentDirectory();

        var candidateDirs = new List<string>
        {
            Path.Combine(repoRoot, "Tests", "TestResults"),
            Path.Combine(repoRoot, "Tests", "TestResults", "TestResults"),
            Path.Combine(repoRoot, "TestResults"),
            Path.Combine(currentDir, "Tests", "TestResults"),
            Path.Combine(currentDir, "Tests", "TestResults", "TestResults"),
            Path.Combine(currentDir, "TestResults")
        };

        var latestTrx = candidateDirs
            .Where(Directory.Exists)
            .SelectMany(dir => Directory.EnumerateFiles(dir, "*.trx", SearchOption.AllDirectories))
            .Select(path => new FileInfo(path))
            .OrderByDescending(info => info.LastWriteTimeUtc)
            .FirstOrDefault();

        if (latestTrx is null)
        {
            return Array.Empty<TestResultDto>();
        }

        var document = XDocument.Load(latestTrx.FullName);
        var ns = document.Root?.Name.Namespace ?? XNamespace.None;

        var testIdToSuite = document
            .Descendants(ns + "UnitTest")
            .Select(test => new
            {
                Id = (string?)test.Attribute("id"),
                Suite = (string?)test.Element(ns + "TestMethod")?.Attribute("className")
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Id))
            .ToDictionary(x => x.Id!, x => x.Suite ?? string.Empty);

        var results = new List<TestResultDto>();
        foreach (var result in document.Descendants(ns + "UnitTestResult"))
        {
            // Extract test details
            var testName = (string?)result.Attribute("testName") ?? string.Empty;
            var outcome = (string?)result.Attribute("outcome") ?? string.Empty;
            var testId = (string?)result.Attribute("testId") ?? string.Empty;
            var durationText = (string?)result.Attribute("duration") ?? "0:00:00";

            var durationMs = 0;
            if (TimeSpan.TryParse(durationText, out var duration))
            {
                durationMs = (int)duration.TotalMilliseconds;
            }

            testIdToSuite.TryGetValue(testId, out var suite);

            results.Add(new TestResultDto
            {
                Suite = SimplifySuiteName(suite ?? string.Empty),
                TestName = SimplifyTestName(testName),
                Status = NormalizeOutcome(outcome),
                Duration = durationMs
            });
        }

        return results;
    }

    // Normalizes TRX outcomes to the UI badge values
    private static string NormalizeOutcome(string outcome)
    {
        if (string.Equals(outcome, "Passed", StringComparison.OrdinalIgnoreCase))
        {
            return "Pass";
        }

        if (string.Equals(outcome, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            return "Fail";
        }

        return outcome;
    }

    // Strips namespace prefixes from suite names
    private static string SimplifySuiteName(string suite)
    {
        if (string.IsNullOrWhiteSpace(suite))
        {
            return string.Empty;
        }

        var lastDot = suite.LastIndexOf('.');
        return lastDot >= 0 ? suite[(lastDot + 1)..] : suite;
    }

    // Strips namespace and suite prefixes from test names
    private static string SimplifyTestName(string testName)
    {
        if (string.IsNullOrWhiteSpace(testName))
        {
            return string.Empty;
        }

        var lastDot = testName.LastIndexOf('.');
        return lastDot >= 0 ? testName[(lastDot + 1)..] : testName;
    }
}
