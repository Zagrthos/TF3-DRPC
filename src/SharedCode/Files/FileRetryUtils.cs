#nullable enable

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SharedCode.Files;

/// <summary>
/// Moves and deletes files and folders, and tries again for a moment while another process, such as a virus scanner, holds one of them.
/// </summary>
// Not a retry package, so that a program can take this file without a further dependency.
internal static class FileRetryUtils
{
    /// <summary>
    /// How often an operation is tried while another process holds a file.
    /// </summary>
    public const int DefaultAttempts = 5;

    /// <summary>
    /// The wait before the second attempt in milliseconds. Each further wait doubles.
    /// </summary>
    private const int FirstDelayMilliseconds = 50;

    /// <summary>
    /// Runs a file operation. The calling thread waits between two attempts, and the last failure reaches the caller.
    /// </summary>
    public static void Run(Action action, int maxAttempts = DefaultAttempts)
    {
        ArgumentNullException.ThrowIfNull(action);

        int delay = FirstDelayMilliseconds;
        for (int attempt = 1; attempt < maxAttempts; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception exception) when (IsRetryable(exception))
            {
#pragma warning disable MA0045 // These forms are for callers that cannot wait asynchronously (2027-01-02).
                Thread.Sleep(delay);
#pragma warning restore MA0045
                delay *= 2;
            }
        }

        // The last attempt lets its exception reach the caller.
        action();
    }

    /// <summary>
    /// Runs a file operation and waits between two attempts without blocking. A cancelled call starts no further attempt.
    /// </summary>
    public static Task RunAsync(Action action, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        return RunCoreAsync(action, token);
    }

    /// <summary>
    /// Moves a file and replaces an existing file at the target. The calling thread waits between two attempts.
    /// </summary>
    public static void MoveFile(string source, string destination, int maxAttempts = DefaultAttempts)
        => Run(() => File.Move(source, destination, overwrite: true), maxAttempts);

    /// <summary>
    /// Deletes a file. The calling thread waits between two attempts.
    /// </summary>
    public static void DeleteFile(string path, int maxAttempts = DefaultAttempts)
        => Run(() => RemoveFile(path), maxAttempts);

    /// <summary>
    /// Deletes a folder with everything in it. The calling thread waits between two attempts.
    /// </summary>
    public static void DeleteDirectory(string path, int maxAttempts = DefaultAttempts)
        => Run(() => RemoveDirectory(path), maxAttempts);

    /// <summary>
    /// Moves a file and replaces an existing file at the target.
    /// </summary>
    public static async Task MoveFileAsync(string source, string destination, CancellationToken token = default)
        => await RunAsync(() => File.Move(source, destination, overwrite: true), token);

    /// <summary>
    /// Moves a folder to a path that does not exist yet.
    /// </summary>
    public static async Task MoveDirectoryAsync(string source, string destination, CancellationToken token = default)
        => await RunAsync(() => Directory.Move(source, destination), token);

    /// <summary>
    /// Deletes a file.
    /// </summary>
    public static async Task DeleteFileAsync(string path, CancellationToken token = default)
        => await RunAsync(() => RemoveFile(path), token);

    /// <summary>
    /// Deletes a folder with everything in it.
    /// </summary>
    public static async Task DeleteDirectoryAsync(string path, CancellationToken token = default)
        => await RunAsync(() => RemoveDirectory(path), token);

    /// <summary>
    /// Deletes a leftover file, and leaves it where the last attempt fails too.
    /// </summary>
    public static async Task TryDeleteFileAsync(string path, CancellationToken token = default)
    {
        try
        {
            await DeleteFileAsync(path, token);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The caller asked for no failure.
        }
    }

    /// <summary>
    /// Deletes a leftover folder, and leaves it where the last attempt fails too.
    /// </summary>
    public static async Task TryDeleteDirectoryAsync(string path, CancellationToken token = default)
    {
        try
        {
            await DeleteDirectoryAsync(path, token);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The caller asked for no failure.
        }
    }

    /// <summary>
    /// Whether waiting can help: a missing file or folder cannot appear by waiting, a file that another process holds can be released.
    /// </summary>
    private static bool IsRetryable(Exception exception)
        => exception is (IOException and not (FileNotFoundException or DirectoryNotFoundException)) or UnauthorizedAccessException;

    /// <summary>
    /// A file that is gone already is no failure, also when its folder is gone too.
    /// </summary>
    private static void RemoveFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (DirectoryNotFoundException) when (!File.Exists(path))
        {
            // There is nothing to delete.
        }
    }

    private static void RemoveDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (DirectoryNotFoundException) when (!Directory.Exists(path))
        {
            // There is nothing to delete.
        }
    }

    private static async Task RunCoreAsync(Action action, CancellationToken token)
    {
        TimeSpan delay = TimeSpan.FromMilliseconds(FirstDelayMilliseconds);
        for (int attempt = 1; attempt is < DefaultAttempts; attempt++)
        {
            token.ThrowIfCancellationRequested();

            try
            {
                action();
                return;
            }
            catch (Exception exception) when (IsRetryable(exception))
            {
                await Task.Delay(delay, TimeProvider.System, token);
                delay *= 2;
            }
        }

        // The last attempt lets its exception reach the caller.
        token.ThrowIfCancellationRequested();
        action();
    }
}
