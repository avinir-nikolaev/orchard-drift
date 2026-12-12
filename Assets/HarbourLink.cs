using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using Drift;

// The host accepts only one-byte player intents. A guest receives length-prefixed
// snapshots and never writes scores, inventories or positions to the host.
public sealed class HarbourLink : IDisposable
{
    const int Port = 42861;
    const int MaxPayload = 4096;
    readonly byte[] buffer = new byte[MaxPayload + 2];
    readonly TcpListener listener;
    TcpClient peer;
    int used;
    public bool Guest => listener == null;
    public bool Connected => peer != null && peer.Connected;
    public bool Fresh { get; private set; }

    public HarbourLink(bool host, string address)
    {
        var ip = IPAddress.Parse(address);
        if (ip.AddressFamily != AddressFamily.InterNetwork || ip.Equals(IPAddress.Any))
            throw new ArgumentException("Use a specific IPv4 address");
        var bytes = ip.GetAddressBytes();
        if (!IPAddress.IsLoopback(ip) && bytes[0] != 10 && !(bytes[0]==192 && bytes[1]==168) &&
            !(bytes[0]==172 && bytes[1]>=16 && bytes[1]<=31))
            throw new ArgumentException("Only private LAN and loopback addresses are supported");
        if (host)
        {
            listener = new TcpListener(ip, Port);
            listener.Start(1);
        }
        else
        {
            peer = new TcpClient();
            try
            {
                var request = peer.ConnectAsync(ip, Port);
                if (!request.Wait(1500)) throw new TimeoutException();
                Configure();
            }
            catch { peer.Close(); throw; }
        }
    }

    void Configure()
    {
        peer.NoDelay = true;
        peer.SendTimeout = 150;
        peer.ReceiveTimeout = 150;
        used = 0;
    }

    public Move PollHost()
    {
        Fresh = false;
        if (peer != null && peer.Client.Poll(0, SelectMode.SelectRead) && peer.Available == 0)
        {
            peer.Close();
            peer = null;
        }
        if (peer == null && listener.Pending())
        {
            peer = listener.AcceptTcpClient();
            Configure();
            Fresh = true;
        }
        if (peer == null || peer.Available == 0) return Move.None;
        int command = peer.GetStream().ReadByte();
        return command >= 1 && command <= 3 ? (Move)command : Move.None;
    }

    public void Publish(Voyage state)
    {
        if (!Connected) return;
        string json = JsonUtility.ToJson(state);
        int length = Encoding.UTF8.GetBytes(json, 0, json.Length, buffer, 2);
        buffer[0] = (byte)(length >> 8);
        buffer[1] = (byte)length;
        peer.GetStream().Write(buffer, 0, length + 2);
    }

    public void Send(Move action)
    {
        if (action != Move.None) peer.GetStream().WriteByte((byte)action);
    }

    public Voyage Receive(Voyage current)
    {
        if (peer.Client.Poll(0, SelectMode.SelectRead) && peer.Available == 0)
            throw new InvalidOperationException("Host disconnected");
        for (int i=0; i<16 && peer.Available>0; i++)
        {
            int goal = used < 2 ? 2 : 2 + (buffer[0] << 8) + buffer[1];
            if (goal > buffer.Length || (goal == 2 && used == 2)) throw new FormatException();
            int read = peer.GetStream().Read(buffer, used, Math.Min(goal-used, peer.Available));
            if (read == 0) throw new InvalidOperationException("Connection closed");
            used += read;
            if (used < goal || used == 2) continue;
            var next = JsonUtility.FromJson<Voyage>(Encoding.UTF8.GetString(buffer,2,used-2));
            if (next == null || next.position?.Length != 2 || next.cargo?.Length != 2 ||
                next.ripeAt?.Length != 8 || next.bank?.Length != 4 || next.actions?.Length != 2 ||
                next.target < 1 || next.target > 3 || next.season < 1 || next.season > 2 ||
                Array.Exists(next.position, n => n<0 || n>7) || Array.Exists(next.cargo,n=>n<0 || n>3))
                throw new FormatException();
            current = next;
            used = 0;
        }
        return current;
    }

    public void Dispose()
    {
        peer?.Close();
        listener?.Stop();
    }
}


