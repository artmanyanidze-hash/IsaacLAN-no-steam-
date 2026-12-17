using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal static partial class IsaacLanLauncher
{

    private static readonly uint[] Table = LoadTable();
    private static uint[] LoadTable()
    {
        using (var stream = typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("crc.json"))
        using (var reader = new StreamReader(stream))
        {
            string[] parts = reader.ReadToEnd().Trim().Trim('[', ']').Split(',');
            if (parts.Length != 256) throw new InvalidDataException("CRC table");
            return Array.ConvertAll(parts, delegate(string p) { return uint.Parse(p.Trim()); });
        }
    }
    private static uint Crc(byte[] data)
    {
        uint value = ~0xFEDCBA76u;
        for (int i = 16; i < data.Length - 4; i++) value = Table[(value & 255) ^ data[i]] ^ (value >> 8);
        return ~value;
    }
    private static void Put(byte[] data, int offset, int value)
    {
        Buffer.BlockCopy(BitConverter.GetBytes(value), 0, data, offset, 4);
    }
    internal static byte[] Combine(byte[] original, byte[] other)
    {
        if (original.Length < 64 || Encoding.ASCII.GetString(original, 0, 16) != "ISAACNGSAVE09R  ")
            throw new InvalidDataException("Нужен сейв Repentance+ J374. Файл не изменён.");
        if (Crc(original) != BitConverter.ToUInt32(original, original.Length - 4))
            throw new InvalidDataException("Контрольная сумма сейва неверна. Файл не изменён.");
        byte[] data = (byte[])original.Clone();
        int[] blocks=new int[12];
        int pos = 20, achievements = 0, counters = 0;
        int[] widths = { 1, 4, 4, 1, 1, 1, 1, 4, 4, 1 };
        for (int kind = 1; kind <= 10; kind++)
        {
            if (pos > data.Length - 16 || BitConverter.ToInt32(data, pos) != kind)
                throw new InvalidDataException("Неизвестная структура сейва. Файл не изменён.");
            int count = BitConverter.ToInt32(data, pos + 8);
            pos += 12;
            if (count < 0 || count > 10000 || (long)pos + (long)count * widths[kind - 1] > data.Length - 8)
                throw new InvalidDataException("Повреждён блок сейва. Файл не изменён.");
            if (kind == 1) { if (count != 642) throw new InvalidDataException("Неизвестная версия достижений."); achievements = pos; }
            if (kind == 2) { if (count != 523) throw new InvalidDataException("Неизвестная версия счётчиков."); counters = pos; }
            blocks[kind]=pos;
            if(count!=new int[]{0,642,523,14,733,7,104,46,27,2,80}[kind]) throw new InvalidDataException("Неверный формат коллекции.");
            pos += count * widths[kind - 1];
        }
        if (BitConverter.ToInt32(data, pos) != 11) throw new InvalidDataException("Нет блока бестиария.");
        var beasts=ReadBeasts(data,pos);
        if (other == null) return data;
        Combine(other,null);
        for(int i=1;i<642;i++) if(other[achievements+i]==1) data[achievements+i]=1;
        // J374: 34 cards x 12 marks. Bits 0-1 solo, 2-3 online.
        for(int id=27;id<=490;id++) {
            if(!((id<=110)||(id>=116&&id<=157)||(id>=173&&id<=186)
                ||(id>=203&&id<=211)||(id>=213&&id<=384)||id>=404)) continue;
            int at=counters+4*id;
            int a=BitConverter.ToInt32(data,at), b=BitConverter.ToInt32(other,at);
            int bestSolo=Math.Max(a&3,b&3);
            int bestOnline=Math.Max(a&12,b&12);
            Put(data,at,(a&~15)|bestSolo|bestOnline);
        }
        foreach(int id in new[]{1,11,13}) {
            int offset=counters+id*4;
            Put(data,offset,Math.Max(BitConverter.ToInt32(data,offset),BitConverter.ToInt32(other,offset)));
        }
        foreach(int k in new[]{4,7}){
            int n=k==4?733:46;
            for(int j=0;j<n;j++){
                int at=blocks[k]+j;
                data[at]=Math.Max(data[at],other[at]);
            }
        }
        data=MergeBeasts(data,pos,beasts,ReadBeasts(other,pos));
        Put(data, data.Length - 4, unchecked((int)Crc(data)));
        return data;
    }
    private static void EnsureClosed(string game)
    {
        foreach (Process process in Process.GetProcessesByName("isaac-ng"))
        using (process)
        {
            string exe;
            try { exe = process.MainModule.FileName; }
            catch { throw new IOException("Закрой все окна Isaac перед исправлением сейва."); }
            if (string.Equals(Path.GetDirectoryName(exe), game, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Сначала закрой игру выбранного игрока.");
        }
    }
    private static bool Equal(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    private static void Commit(string path, byte[] original, byte[] result)
    {

        if (Equal(original, result)) return;
        string temporary = path + ".routes-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { output.Write(result, 0, result.Length); output.Flush(true); }
            if (!Equal(original, File.ReadAllBytes(path))) throw new IOException("Сейв изменился во время проверки. Закрой игру и повтори.");
            File.Replace(temporary, path, null);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
