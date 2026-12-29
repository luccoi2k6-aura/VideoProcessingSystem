
namespace Media.Api.StorageTests;

internal static class TestAssert
{
    public static void True(
        bool condition,
        string message = "Expected true.")
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void False(
        bool condition,
        string message = "Expected false.")
    {
        True(!condition, message);
    }

    public static void Equal<T>(
        T expected,
        T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(
            expected,
            actual))
        {
            throw new InvalidOperationException(
                $"Expected: {expected}; Actual: {actual}");
        }
    }

    public static void SequenceEqual<T>(
        IEnumerable<T> expected,
        IEnumerable<T> actual)
    {
        if (!expected.SequenceEqual(actual))
        {
            throw new InvalidOperationException(
                "The sequences are not equal.");
        }
    }

    public static void Throws<TException>(
        Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Expected {typeof(TException).Name}, " +
                $"but received {exception.GetType().Name}.",
                exception);
        }

        throw new InvalidOperationException(
            $"Expected {typeof(TException).Name}, " +
            "but no exception was thrown.");
    }

    public static async Task ThrowsAsync<TException>(
        Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Expected {typeof(TException).Name}, " +
                $"but received {exception.GetType().Name}.",
                exception);
        }

        throw new InvalidOperationException(
            $"Expected {typeof(TException).Name}, " +
            "but no exception was thrown.");
    }
}
