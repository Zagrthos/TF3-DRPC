using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed class FakeStallableStream(Stream inner) : Stream
{
    private readonly Stream _inner = inner;

    public bool StallWrites { get; set; }

    public override bool CanRead
        => _inner.CanRead;

    public override bool CanSeek
        => false;

    public override bool CanWrite
        => _inner.CanWrite;

    public override long Length
        => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush()
        => _inner.Flush();

    public override async Task FlushAsync(CancellationToken cancellationToken)
    {
        if (StallWrites)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);

            return;
        }

        await _inner.FlushAsync(cancellationToken);
    }

    public override int Read(byte[] buffer, int offset, int count)
        => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin)
        => throw new NotSupportedException();

    public override void SetLength(long value)
        => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count)
        => throw new NotSupportedException();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => await _inner.ReadAsync(buffer, cancellationToken);

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (StallWrites)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);

            return;
        }

        await _inner.WriteAsync(buffer, cancellationToken);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _inner.Dispose();

        base.Dispose(disposing);
    }
}
