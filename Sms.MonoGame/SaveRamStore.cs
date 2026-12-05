using Sms.Memory;

namespace Sms.MonoGame;

internal static class SaveRamStore
{
    public static void Load(Cartridge cartridge, string romPath)
    {
        var path = Path.ChangeExtension(romPath, ".sav");
        if (File.Exists(path))
        {
            ((SmsMapper)cartridge.Mapper).ImportSaveRam(File.ReadAllBytes(path));
        }
    }

    public static void Save(Cartridge cartridge, string romPath)
    {
        var mapper = (SmsMapper)cartridge.Mapper;
        if (!mapper.SaveRamDirty)
        {
            return;
        }

        var path = Path.ChangeExtension(romPath, ".sav");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(mapper.ExportSaveRam());
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }

            mapper.MarkSaveRamSaved();
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
}
