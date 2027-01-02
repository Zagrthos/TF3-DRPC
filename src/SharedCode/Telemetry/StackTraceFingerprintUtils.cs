#nullable enable

using System;
using System.Collections.Generic;
using System.Text;

namespace SharedCode.Telemetry;

/// <summary>
/// Builds the grouping key of an error report from the stack trace text of an exception.
/// </summary>
// The key is the exception types and their frames without parameters, file and line. The MoveNext of a compiler state
// machine counts as its method, and the numbers in compiler names of lambdas, closures and local functions are dropped, so
// an exception keeps its key across builds with and without Runtime Async and across unrelated changes to its class.
// A change of what a method here returns opens every known crash as a new issue.
internal static class StackTraceFingerprintUtils
{
    private const string FramePrefix = "at ";
    private const string MoveNext = ".MoveNext";
    private const string StateMachineMarker = ">d";
    private const int MaximumDepth = 16;

    /// <summary>
    /// Returns the types of the exception and of every inner exception with their normalised frames, or <see langword="null"/> when none of them has a frame.
    /// </summary>
    /// <param name="exception">The exception of the report.</param>
    /// <param name="appNamespace">The namespace prefix of the product's own code, which ends with a dot.</param>
    // The inner exceptions count, so that one wrapper thrown for different causes still gives one issue for each cause.
    // Only the frames of the product's own code count, so that an update of .NET or a package does not open a known crash as
    // a new issue. An exception without a single frame of its own falls back to all frames.
    public static IReadOnlyList<string>? CreateFingerprint(Exception exception, string appNamespace)
    {
        ArgumentNullException.ThrowIfNull(exception);

        List<string> own = [];
        if (AddException(own, exception, appNamespace, depth: 0))
            return own;

        List<string> all = [];

        return (AddException(all, exception, appNamespace: null, depth: 0)) ? all : null;
    }

    /// <summary>
    /// Returns the exception type followed by the normalised frames, or <see langword="null"/> when the trace has no frame.
    /// </summary>
    /// <param name="exceptionType">The full name of the exception type.</param>
    /// <param name="stackTrace">The stack trace text.</param>
    /// <param name="appNamespace">The namespace prefix of the product's own code. All frames count when it is <see langword="null"/> or no frame has it.</param>
    public static IReadOnlyList<string>? CreateFingerprint(string exceptionType, string? stackTrace, string? appNamespace = null)
    {
        List<string> own = [exceptionType];
        if (AddFrames(own, stackTrace, appNamespace))
            return own;

        List<string> all = [exceptionType];

        return (AddFrames(all, stackTrace, appNamespace: null)) ? all : null;
    }

    /// <summary>
    /// Returns the method of one stack trace line, or <see langword="null"/> for a line that is no frame, such as a separator.
    /// </summary>
    public static string? NormaliseFrame(string line)
    {
        ReadOnlySpan<char> frame = line.AsSpan().Trim();
        if (!frame.StartsWith(FramePrefix, StringComparison.Ordinal))
            return null;

        frame = frame[FramePrefix.Length..];

        // The parameters, and everything after them: " in <file>:line <n>" or an offset.
        int end = frame.IndexOf('(');
        if (end is < 0)
            end = frame.IndexOf(" +", StringComparison.Ordinal);

        if (end is >= 0)
            frame = frame[..end];

        frame = frame.TrimEnd();
        // A compiler state machine, <Name>d__3 for a method and <<Name>b__0>d for a lambda, counts as its method.
        if (frame.EndsWith(MoveNext, StringComparison.Ordinal))
        {
            ReadOnlySpan<char> stateMachine = frame[..^MoveNext.Length];
            int close = stateMachine.LastIndexOf(StateMachineMarker, StringComparison.Ordinal);
            int open = ((close is > 0) && IsStateMachineSuffix(stateMachine[(close + StateMachineMarker.Length)..]))
                ? FindOpeningBracket(stateMachine, close)
                : -1;

            if (open is >= 0)
                return DropCompilerNumbers(string.Concat(stateMachine[..open], stateMachine.Slice(open + 1, close - open - 1)));
        }

        return (frame.Length is > 0) ? DropCompilerNumbers(frame) : null;
    }

    private static bool AddException(List<string> fingerprint, Exception exception, string? appNamespace, int depth)
    {
        Type type = exception.GetType();
        fingerprint.Add(type.FullName ?? type.Name);
        bool hasFrames = AddFrames(fingerprint, exception.StackTrace, appNamespace);
        if (depth is >= MaximumDepth)
            return hasFrames;

        if (exception is AggregateException aggregate)
        {
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                hasFrames |= AddException(fingerprint, inner, appNamespace, depth + 1);
            }
        }
        else if (exception.InnerException is not null)
        {
            hasFrames |= AddException(fingerprint, exception.InnerException, appNamespace, depth + 1);
        }

        return hasFrames;
    }

    private static bool AddFrames(List<string> fingerprint, string? stackTrace, string? appNamespace)
    {
        if (string.IsNullOrEmpty(stackTrace))
            return false;

        bool added = false;
        foreach (string line in stackTrace.Split('\n'))
        {
            string? frame = NormaliseFrame(line);
            if ((frame is null) || ((appNamespace is not null) && !frame.StartsWith(appNamespace, StringComparison.Ordinal)))
                continue;

            fingerprint.Add(frame);
            added = true;
        }

        return added;
    }

    /// <summary>
    /// Whether the text after the closing angle bracket and d of a state machine name ends it: nothing, or two underscores and a number.
    /// </summary>
    private static bool IsStateMachineSuffix(ReadOnlySpan<char> suffix)
    {
        if (suffix.IsEmpty)
            return true;

        if ((suffix.Length is < 3) || !suffix.StartsWith("__", StringComparison.Ordinal))
            return false;

        foreach (char character in suffix[2..])
        {
            if (!char.IsAsciiDigit(character))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Returns the position of the angle bracket that the one at <paramref name="close"/> closes, or -1.
    /// </summary>
    private static int FindOpeningBracket(ReadOnlySpan<char> text, int close)
    {
        int depth = 0;
        for (int i = close; i is >= 0; i--)
        {
            if (text[i] is '>')
            {
                depth++;
            }
            else if ((text[i] is '<') && (--depth is 0))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Drops the numbers of compiler names, such as those of a lambda, a closure class or a local function.
    /// </summary>
    // A compiler name has a kind letter between the closing angle bracket and two underscores. A local function keeps its
    // whole name up to the bar, digits and underscores included. Any other kind keeps the letters of its name.
    private static string DropCompilerNumbers(ReadOnlySpan<char> frame)
    {
        StringBuilder result = new(frame.Length);
        int i = 0;
        while (i < frame.Length)
        {
            bool isCompilerName = (i is >= 2)
                && (frame[i - 2] is '>')
                && char.IsAsciiLetter(frame[i - 1])
                && (frame[i] is '_')
                && (i + 1 < frame.Length)
                && (frame[i + 1] is '_');

            if (!isCompilerName)
            {
                result.Append(frame[i]);
                i++;
                continue;
            }

            result.Append("__");
            i += 2;
            int bar = IndexOfLocalFunctionBar(frame[i..]);
            if (bar is >= 0)
            {
                result.Append(frame.Slice(i, bar + 1));
                i += bar + 1;
            }
            else
            {
                while ((i < frame.Length) && char.IsAsciiLetter(frame[i]))
                {
                    result.Append(frame[i]);
                    i++;
                }
            }

            while ((i < frame.Length) && (char.IsAsciiDigit(frame[i]) || (frame[i] is '_')))
            {
                i++;
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Returns the position of the bar that ends the name of a local function, or -1 when the name has none.
    /// </summary>
    private static int IndexOfLocalFunctionBar(ReadOnlySpan<char> name)
    {
        for (int i = 0; i < name.Length; i++)
        {
            char character = name[i];
            if (character is '|')
                return i;

            if (!char.IsAsciiLetterOrDigit(character) && (character is not '_'))
                return -1;
        }

        return -1;
    }
}
