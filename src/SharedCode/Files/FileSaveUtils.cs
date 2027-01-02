#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SharedCode.Files;

/// <summary>
/// Saves a file through a temporary file in the same folder and a rename, so a failed or cancelled write leaves the old file as it was.
/// </summary>
// No method creates the folder of the file: only the caller knows whether a missing one is to be made or is a fault.
internal static class FileSaveUtils
{
    /// <summary>
    /// Saves a file, through <paramref name="temporaryFile"/> where one is given. The calling thread waits between two attempts of the rename.
    /// </summary>
    // A temporary file that the caller names must be in the folder of the file.
    [SuppressMessage("Design", "MA0045:Do not use blocking calls in a sync method", Justification = "This form is for callers that cannot wait asynchronously (2027-01-02).")]
    public static void Save(string path, ReadOnlySpan<byte> content, string? temporaryFile = null, int maxAttempts = FileRetryUtils.DefaultAttempts)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        string writtenFile = temporaryFile ?? CreateTemporaryPath(path);
        try
        {
            using (FileStream stream = new(writtenFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            FileRetryUtils.MoveFile(writtenFile, path, maxAttempts);
        }
        catch
        {
            DeleteTemporaryFile(writtenFile);
            throw;
        }
    }

    /// <summary>
    /// Saves a file.
    /// </summary>
    public static Task SaveAsync(string path, in ReadOnlyMemory<byte> content, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        return SaveCoreAsync(path, content, token);
    }

    private static async Task SaveCoreAsync(string path, ReadOnlyMemory<byte> content, CancellationToken token)
    {
        string temporaryFile = CreateTemporaryPath(path);
        FileStreamOptions fileOptions = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous
        };

        try
        {
            await using (FileStream stream = new(temporaryFile, fileOptions))
            {
                await stream.WriteAsync(content, token);

#pragma warning disable CA1849 // FlushAsync does not write through to the disk, which only this call does (2026-12-27).
                stream.Flush(flushToDisk: true);
#pragma warning restore CA1849
            }

            await FileRetryUtils.MoveFileAsync(temporaryFile, path, token);
        }
        catch
        {
            // A folder of that name is not ours. The token is not passed on, because a cancelled save cleans up too.
            if (File.Exists(temporaryFile))
                await FileRetryUtils.TryDeleteFileAsync(temporaryFile, CancellationToken.None);

            throw;
        }
    }

    /// <summary>
    /// The extension keeps a leftover of a killed process out of every search for the type of the file.
    /// </summary>
    private static string CreateTemporaryPath(string path)
        => $"{path}.{Guid.NewGuid():N}.tmp";

    private static void DeleteTemporaryFile(string temporaryFile)
    {
        try
        {
            // A folder of that name is not ours.
            if (File.Exists(temporaryFile))
                FileRetryUtils.DeleteFile(temporaryFile);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The caller has to see why the save failed, not why the clean-up did.
        }
    }
}
