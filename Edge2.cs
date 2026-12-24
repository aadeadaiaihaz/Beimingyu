using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace Beimingyu;

internal record Band(int Hz, ushort QRaw, short GainRaw)
{
    public double Q => QRaw / 4096d;
    public double Gain => GainRaw / 60d;
    public static Band Create(int hz, double q, double gain) =>
        new(hz, checked((ushort)Math.Round(q * 4096)), checked((short)Math.Round(gain * 60)));
}

internal record Equalizer(short Preamp, Band[] Bands)
{
    public static Equalizer Flat() => new(0, new[] { 80, 300, 1000, 3500, 10000 }
        .Select(hz => Band.Create(hz, 1, 0)).ToArray());

    public static Equalizer Parse(byte[] data)
    {
        if (data.Length != 39 || data[0] != 0 || data[1] != 4)
            throw new InvalidDataException(Localization.T("耳机返回的均衡器格式不匹配"));
        var bands = new Band[5];
        for (int i = 0; i < bands.Length; i++)
        {
            var bytes = data.AsSpan(4 + 7 * i, 7);
            bands[i] = new(BinaryPrimitives.ReadUInt16BigEndian(bytes),
                BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]),
                BinaryPrimitives.ReadInt16BigEndian(bytes[5..]));
            if (bytes[4] != 0 || bands[i].Hz is < 20 or > 20000 || bands[i].QRaw == 0)
                throw new InvalidDataException(Localization.T("暂不支持这条曲线的滤波器参数"));
        }
        return new(BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(2)), bands);
    }

    public byte[] Encode()
    {
        var data = new byte[39];
        data[1] = 4;
        BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(2), Preamp);
        for (int i = 0; i < 5; i++)
        {
            var band = Bands[i];
            var bytes = data.AsSpan(4 + 7 * i);
            BinaryPrimitives.WriteUInt16BigEndian(bytes, checked((ushort)band.Hz));
            BinaryPrimitives.WriteUInt16BigEndian(bytes[2..], band.QRaw);
            BinaryPrimitives.WriteInt16BigEndian(bytes[5..], band.GainRaw);
        }
        return data;
    }
}

internal sealed class Edge2(IControlLink link) : IDisposable
{
    public string Firmware { get; private set; } = "";
    public int Battery { get; private set; } = -1;
    public int Mode { get; private set; } = -1;
    public byte[] Presets { get; private set; } = [];
    public int Active { get; private set; } = -1;
    public Equalizer? Curve { get; private set; }

    public static byte[] Frame(int feature, int command, params byte[] body)
    {
        var message = new byte[8 + body.Length];
        message[0] = 255;
        message[1] = 4;
        message[3] = checked((byte)body.Length);
        message[5] = 29;
        message[6] = (byte)(feature << 1);
        message[7] = (byte)command;
        body.CopyTo(message, 8);
        return message;
    }

    private byte[] Query(int feature, int command, params byte[] body)
    {
        link.Send(Frame(feature, command, body));
        long deadline = Environment.TickCount64 + 1500;
        while (true)
        {
            byte[] header;
            try { header = link.Read(8, deadline); }
            catch (TimeoutException) when (feature is 5 or 13 || (feature == 0 && command == 5))
            {
                // Some firmware omits optional replies while ANC remains available.
                return [];
            }
            if (header[0] != 255 || header[1] != 4 || header[2] != 0)
                throw new InvalidDataException(Localization.T("耳机返回的数据帧不完整"));
            var payload = link.Read(header[3], deadline);
            if (header[4] != 0 || header[5] != 29 || header[6] != (feature << 1 | 1)) continue;
            if (header[7] == command) return payload;
            if (header[7] == (command | 128)) return [];
        }
    }

    public void Load()
    {
        var name = Encoding.ASCII.GetString(Query(0, 4)).TrimEnd('\0').Replace(" ", "");
        if (!name.Equals("MOONDROPEDGE2", StringComparison.OrdinalIgnoreCase))
            throw new IOException(Localization.T("未能确认 Edge 2 型号"));
        Firmware = Encoding.ASCII.GetString(Query(0, 5)).TrimEnd('\0');
        Refresh();
        var list = Query(5, 1);
        if (list.Length > 1 && list[0] == list.Length - 1)
            Presets = list.Skip(1).Where(id => id <= 4 || id == 63).Distinct().ToArray();
        if (Presets.Length > 0) ReadPreset();
        if (Presets.Contains((byte)63)) ReadCurve();
    }

    public void Refresh()
    {
        var battery = Query(13, 1, 0);
        Battery = battery is [0, <= 100] ? battery[1] : -1;
        ReadMode();
    }

    void ReadMode()
    {
        var reply = Query(32, 3);
        Mode = reply is [<= 4] ? reply[0] : -1;
    }

    void ReadPreset()
    {
        var reply = Query(5, 2);
        Active = reply.Length == 1 ? reply[0] : -1;
    }

    void ReadCurve()
    {
        var payload = Query(5, 5, 0, 4);
        try { Curve = Equalizer.Parse(payload); }
        catch (InvalidDataException) { Curve = null; }
    }

    public void ChangeMode(int mode)
    {
        if (Mode < 0 || mode is < 0 or > 4) throw new InvalidOperationException();
        link.Send(Frame(32, 4, (byte)mode));
        Thread.Sleep(220);
        ReadMode();
        if (Mode != mode) throw new InvalidOperationException(Localization.T("耳机未确认降噪模式，请重试"));
    }

    public void Select(byte id)
    {
        if (!Presets.Contains(id)) throw new InvalidOperationException();
        link.Send(Frame(5, 3, id));
        Thread.Sleep(220);
        ReadPreset();
        if (Active != id) throw new InvalidOperationException(Localization.T("耳机未确认预设，请重新同步"));
    }

    public void Apply(Equalizer draft)
    {
        if (Curve == null || !Presets.Contains((byte)63) || draft.Bands.Any(b =>
            b.Hz is < 20 or > 20000 || b.Gain is < -12 or > 3 || b.Q is < 0.19 or > 10))
            throw new InvalidOperationException(Localization.T("请检查各频段参数"));
        var original = Curve.Encode();
        ReadCurve();
        if (Curve == null || !original.SequenceEqual(Curve.Encode()))
            throw new InvalidOperationException(Localization.T("耳机曲线已变化，请先重新读取"));
        var encoded = draft.Encode();
        link.Send(Frame(5, 6, encoded));
        Thread.Sleep(260);
        ReadCurve();
        if (Curve == null || !Curve.Encode().SequenceEqual(encoded))
            throw new InvalidOperationException(Localization.T("曲线回读不一致，请重新读取后核对"));
        Select(63);
    }

    public void Dispose() => link.Dispose();
}
