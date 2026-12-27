using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed class ByteQueue
{
    private readonly Lock _gate = new();
    private readonly Queue<byte> _buffer = new();
    private TaskCompletionSource? _waiter;
    private bool _closed;

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _buffer.Count;
            }
        }
    }

    public void Write(ReadOnlySpan<byte> data)
    {
        TaskCompletionSource? waiter;

        lock (_gate)
        {
            if (_closed)
                throw new IOException("The pipe is closed.");

            foreach (byte value in data)
            {
                _buffer.Enqueue(value);
            }

            waiter = _waiter;
            _waiter = null;
        }

        waiter?.TrySetResult();
    }

    public void Close()
    {
        TaskCompletionSource? waiter;

        lock (_gate)
        {
            _closed = true;
            waiter = _waiter;
            _waiter = null;
        }

        waiter?.TrySetResult();
    }

    public async ValueTask<int> ReadAsync(Memory<byte> destination, CancellationToken cancellationToken)
    {
        while (true)
        {
            Task wait;

            lock (_gate)
            {
                if (_buffer.Count is > 0)
                {
                    int count = Math.Min(destination.Length, _buffer.Count);

                    for (int i = 0; i < count; i++)
                    {
                        destination.Span[i] = _buffer.Dequeue();
                    }

                    return count;
                }

                if (_closed)
                    return 0;

                _waiter ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                wait = _waiter.Task;
            }

            await wait.WaitAsync(cancellationToken);
        }
    }
}
