using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Beimingyu;

internal interface IControlLink : IDisposable
{
    void Send(byte[] message);
    byte[] Read(int length, long deadline);
}

internal sealed class Bluetooth : IControlLink
{
    [StructLayout(LayoutKind.Sequential)]
    struct Search
    {
        public int Size, Authenticated, Remembered, Unknown, Connected, Inquiry;
        public byte Timeout;
        public IntPtr Radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Device
    {
        public int Size;
        public ulong Address;
        public uint Class;
        public int Connected, Remembered, Authenticated;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public ushort[] Times;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }

    [DllImport("bthprops.cpl")] static extern IntPtr BluetoothFindFirstDevice(ref Search search, ref Device info);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindNextDevice(IntPtr search, ref Device info);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindDeviceClose(IntPtr search);
    [DllImport("ws2_32.dll", SetLastError = true)] static extern int connect(SafeSocketHandle socket, byte[] endpoint, int size);
    [DllImport("ws2_32.dll", SetLastError = true)] static extern int recv(SafeSocketHandle socket, byte[] data, int size, int flags);
    [DllImport("ws2_32.dll", SetLastError = true)] static extern int send(SafeSocketHandle socket, byte[] data, int size, int flags);

    public static ulong? Find()
    {
        var search = new Search { Size = Marshal.SizeOf<Search>(), Authenticated = 1, Remembered = 1, Connected = 1 };
        var info = new Device { Size = Marshal.SizeOf<Device>() };
        var handle = BluetoothFindFirstDevice(ref search, ref info);
        if (handle == IntPtr.Zero) return null;
        try
        {
            do
            {
                var name = info.Name.Replace(" ", "").ToUpperInvariant();
                if (info.Connected != 0 && name == "MOONDROPEDGE2") return info.Address;
            } while (BluetoothFindNextDevice(handle, ref info));
            return null;
        }
        finally { BluetoothFindDeviceClose(handle); }
    }

    private readonly Socket socket = new((AddressFamily)32, SocketType.Stream, (ProtocolType)3);

    public Bluetooth(ulong address)
    {
        // SOCKADDR_BTH is packed: family, address, service UUID, RFCOMM channel.
        var endpoint = new byte[30];
        endpoint[0] = 32;
        BitConverter.GetBytes(address).CopyTo(endpoint, 2);
        endpoint[26] = 1;
        try
        {
            if (connect(socket.SafeHandle, endpoint, endpoint.Length) != 0)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            socket.SendTimeout = 1600;
        }
        catch { Dispose(); throw; }
    }

    public void Send(byte[] message)
    {
        int sent = 0;
        while (sent < message.Length)
        {
            int n = send(socket.SafeHandle, message[sent..], message.Length - sent, 0);
            if (n <= 0) throw new IOException(Localization.T("耳机连接已中断"));
            sent += n;
        }
    }

    public byte[] Read(int length, long deadline)
    {
        var result = new byte[length];
        int offset = 0;
        while (offset < length)
        {
            int remaining = (int)(deadline - Environment.TickCount64);
            if (remaining <= 0) throw new TimeoutException();
            socket.ReceiveTimeout = remaining;
            var buffer = new byte[length - offset];
            int n = recv(socket.SafeHandle, buffer, buffer.Length, 0);
            if (n < 0 && Marshal.GetLastWin32Error() == 10060) throw new TimeoutException();
            if (n <= 0) throw new IOException(Localization.T("耳机连接已中断"));
            Array.Copy(buffer, 0, result, offset, n);
            offset += n;
        }
        return result;
    }

    public void Dispose() => socket.Dispose();
}
