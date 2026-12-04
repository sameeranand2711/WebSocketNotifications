using System.Text.Json;

namespace WebSocketNotifications.Connections;

/// <summary>Detects half-open clients with application-level ping/pong messages.</summary>
internal sealed class HeartbeatLoop(
    string connectionId,
    ConnectionRegistry registry,
    ConnectionBuffer outgoing,
    HeartbeatState state,
    TimeSpan interval,
    TimeSpan timeout,
    TimeProvider timeProvider)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private int started;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref started, 1) != 0)
        {
            throw new InvalidOperationException("The heartbeat loop has already started.");
        }

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var nonce = Guid.NewGuid().ToString("N");
                var ping = JsonSerializer.SerializeToUtf8Bytes(
                    new HeartbeatPing("ping", nonce),
                    SerializerOptions);
                // Register before publishing the ping: a fast sender/receiver can complete
                // the round trip before TryEnqueue returns. Never overwrite that pong.
                state.BeginProbe(nonce, timeProvider.GetUtcNow());
                var result = outgoing.TryEnqueue(ping);
                if (result == BufferWriteResult.Disconnect)
                {
                    state.Acknowledge(nonce);
                    registry.Disconnect(connectionId);
                    return;
                }

                if (result == BufferWriteResult.Dropped)
                {
                    // A ping that never entered the queue cannot establish peer health.
                    state.Acknowledge(nonce);
                    await Task.Delay(interval, timeProvider, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                await Task.Delay(timeout, timeProvider, cancellationToken).ConfigureAwait(false);

                if (state.HasTimedOut(timeProvider.GetUtcNow(), timeout))
                {
                    registry.Disconnect(connectionId);
                    return;
                }

                var remainingInterval = interval - timeout;
                if (remainingInterval > TimeSpan.Zero)
                {
                    await Task.Delay(remainingInterval, timeProvider, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private sealed record HeartbeatPing(string Type, string Nonce);
}
