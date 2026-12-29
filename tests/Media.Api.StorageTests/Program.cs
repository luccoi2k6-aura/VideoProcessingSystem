
using Media.Api.StorageTests;

Console.WriteLine(new string('=', 65));
Console.WriteLine("VIDEO PROCESSING SYSTEM");
Console.WriteLine("MEDIA API - FILE STORAGE TESTS");
Console.WriteLine(new string('=', 65));

Console.WriteLine(
    $"Runtime: {Environment.Version}");

Console.WriteLine(
    $"OS: {Environment.OSVersion}");

Console.WriteLine(
    $"Started at: {DateTime.UtcNow:O}");

var runner = new TestRunner();

await StorageTests.RunAllAsync(runner);

return runner.Complete(expectedTotal: 50);
