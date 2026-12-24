using System.Net;
using System.Net.Sockets;

// A loopback UDP hop below LiteNetLib, so dropped datagrams exercise real retries.
sealed class NetworkSimulator : IDisposable
{
    readonly UdpClient socket = new(new IPEndPoint(IPAddress.Loopback, 0));
    readonly PriorityQueue<(byte[] Bytes, IPEndPoint Target), long> pending = new();
    readonly Random random = new(23);
    public int Port => ((IPEndPoint)socket.Client.LocalEndPoint).Port;
    public int LatencyMs { get; set; }
    public int JitterMs { get; set; }
    public int DropNextOutbound { get; set; }
    public int Dropped { get; private set; }

    public void Poll(int serverPort, int clientPort)
    {
        while (socket.Available > 0)
        {
            var sender = new IPEndPoint(IPAddress.Any, 0);
            byte[] bytes = socket.Receive(ref sender);
            if (sender.Port != serverPort && sender.Port != clientPort) continue;
            bool outbound = sender.Port == clientPort;
            if (outbound && DropNextOutbound > 0)
            {
                DropNextOutbound--;
                Dropped++;
                continue;
            }
            int delay = Math.Max(0, LatencyMs + random.Next(-JitterMs, JitterMs + 1));
            var target = new IPEndPoint(IPAddress.Loopback, outbound ? serverPort : clientPort);
            pending.Enqueue((bytes, target), Environment.TickCount64 + delay);
        }
        while (pending.TryPeek(out _, out long due) && due <= Environment.TickCount64)
        {
            var (bytes, target) = pending.Dequeue();
            socket.Send(bytes, bytes.Length, target);
        }
    }

    public void Dispose() => socket.Dispose();
}
