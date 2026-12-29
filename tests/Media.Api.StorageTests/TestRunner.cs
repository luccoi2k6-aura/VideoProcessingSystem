
using System.Diagnostics;

namespace Media.Api.StorageTests;

internal sealed class TestSkippedException : Exception
{
    public TestSkippedException(string message)
        : base(message)
    {
    }
}

internal sealed class TestRunner
{
    private int _passed;
    private int _failed;
    private int _skipped;

    public void BeginGroup(string name)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 65));
        Console.WriteLine(name);
        Console.WriteLine(new string('=', 65));
    }

    public Task RunAsync(
        string name,
        Action test)
    {
        return RunAsync(name, () =>
        {
            test();
            return Task.CompletedTask;
        });
    }

    public async Task RunAsync(
        string name,
        Func<Task> test)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await test();

            _passed++;

            WriteResult(
                ConsoleColor.Green,
                "PASS",
                name,
                stopwatch.ElapsedMilliseconds);
        }
        catch (TestSkippedException exception)
        {
            _skipped++;

            WriteResult(
                ConsoleColor.Yellow,
                "SKIP",
                name,
                stopwatch.ElapsedMilliseconds);

            Console.WriteLine(
                $"       Reason: {exception.Message}");
        }
        catch (Exception exception)
        {
            _failed++;

            WriteResult(
                ConsoleColor.Red,
                "FAIL",
                name,
                stopwatch.ElapsedMilliseconds);

            Console.WriteLine(exception);
        }
    }

    public int Complete(int expectedTotal)
    {
        var total = _passed + _failed + _skipped;

        Console.WriteLine();
        Console.WriteLine(new string('=', 65));
        Console.WriteLine("FILE STORAGE TEST SUMMARY");
        Console.WriteLine(new string('=', 65));

        Console.WriteLine($"Total   : {total}");
        Console.WriteLine($"Passed  : {_passed}");
        Console.WriteLine($"Failed  : {_failed}");
        Console.WriteLine($"Skipped : {_skipped}");

        if (total != expectedTotal)
        {
            Console.WriteLine(
                $"ERROR: Expected {expectedTotal} tests.");

            return 1;
        }

        if (_failed > 0)
        {
            Console.WriteLine("TESTS FAILED.");
            return 1;
        }

        if (_skipped > 0)
        {
            Console.WriteLine(
                "ALL EXECUTED TESTS PASSED. " +
                "SOME TESTS WERE SKIPPED.");

            return 0;
        }

        Console.WriteLine("ALL TESTS PASSED.");

        return 0;
    }

    private static void WriteResult(
        ConsoleColor color,
        string status,
        string name,
        long elapsedMilliseconds)
    {
        var originalColor = Console.ForegroundColor;

        try
        {
            Console.ForegroundColor = color;

            Console.Write($"[{status}] ");
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }

        Console.WriteLine(
            $"{name} ({elapsedMilliseconds} ms)");
    }
}
