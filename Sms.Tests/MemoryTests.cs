using Sms.Memory;
using Xunit;

namespace Sms.Tests;

public class MemoryTests
{
    private static Cartridge BankedCartridge(bool codemasters = false)
    {
        var rom = new byte[0x20000];
        for (var bank = 0; bank < 8; bank++)
        {
            Array.Fill(rom, (byte)bank, bank * 0x4000, 0x4000);
        }

        return new Cartridge(rom, codemasters);
    }

    [Fact]
    public void RomAndRamEnumerationAndShortCartridgesWork()
    {
        Assert.Equal([1, 2], new Rom([1, 2]).ToArray());
        Assert.Equal(new byte[3], new Ram(3).ToArray());
        var cartridge = new Cartridge([0x76]);
        Assert.Equal([0x76], cartridge.ToArray());
        Assert.Equal(0x76, cartridge.Mapper[0x8000]);
        Assert.Throws<ArgumentException>(() => new Cartridge([]));
    }

    [Fact]
    public void MapperEnumerationTerminatesAfter64K()
    {
        var memory = new TestMemory(0x11);
        Assert.Equal(65536, memory.Take(65537).Count());
        Assert.Equal(0x11, memory.First());
    }

    [Fact]
    public void WorkRamIsMirroredAndDoesNotChangeMapperThroughItsMirror()
    {
        var memory = BankedCartridge().Mapper;
        memory[0xC123] = 0x42;
        Assert.Equal(0x42, memory[0xE123]);
        memory[0xE123] = 0x99;
        Assert.Equal(0x99, memory[0xC123]);
        memory[0xDFFF] = 7;
        Assert.Equal(7, memory[0xFFFF]);
        Assert.Equal(2, memory[0x8000]);
    }

    [Fact]
    public void AllBanksUseFullRomAddressesAndKeepFirstKilobyteFixed()
    {
        var memory = BankedCartridge().Mapper;
        Assert.Equal(0, memory[0]);
        Assert.Equal(1, memory[0x4000]);
        Assert.Equal(2, memory[0x8000]);
        memory[0xFFFD] = 5;
        memory[0xFFFE] = 6;
        memory[0xFFFF] = 7;
        Assert.Equal(0, memory[0x3FF]);
        Assert.Equal(5, memory[0x400]);
        Assert.Equal(6, memory[0x4000]);
        Assert.Equal(7, memory[0xBFFF]);
        memory[0xFFFF] = 0x83;
        Assert.Equal(3, memory[0x8000]);
    }

    [Fact]
    public void CartridgeRamBanksAreIndependentAndBankWritesSurviveRamMapping()
    {
        var memory = BankedCartridge().Mapper;
        memory[0xFFFC] = 8;
        memory[0x8000] = 0x12;
        memory[0xFFFC] = 12;
        Assert.Equal(0, memory[0x8000]);
        memory[0x8000] = 0x34;
        memory[0xFFFF] = 5;
        memory[0xFFFC] = 8;
        Assert.Equal(0x12, memory[0x8000]);
        memory[0xFFFC] = 0;
        Assert.Equal(5, memory[0x8000]);
        memory[0xFFFC] = 12;
        Assert.Equal(0x34, memory[0x8000]);
    }

    [Fact]
    public void CodemastersMapsFirstKilobyteAndSupportsEightKilobyteRam()
    {
        var memory = BankedCartridge(true).Mapper;
        Assert.Equal(0, memory[0x8000]);
        memory[0] = 4;
        Assert.Equal(4, memory[0]);
        memory[0x4000] = 0x81;
        memory[0x8000] = 5;
        memory[0xA000] = 0x42;
        Assert.Equal(5, memory[0x8000]);
        Assert.Equal(0x42, memory[0xA000]);
        memory[0x4000] = 1;
        Assert.Equal(5, memory[0xA000]);
    }

    [Fact]
    public void CodemastersHeaderReadsBothBytes()
    {
        var rom = new byte[0x8000];
        rom[0x7FE6] = 0x34;
        rom[0x7FE7] = 0x12;
        rom[0x7FE8] = 0xCC;
        rom[0x7FE9] = 0xED;
        Assert.True(new Cartridge(rom).IsCodeMasters);
    }

    [Fact]
    public void WordOperationsWrapAtEndOfAddressSpace()
    {
        var memory = new TestMemory();
        memory.WriteWord(0xFFFF, 0x1234);
        Assert.Equal(0x34, memory[0xFFFF]);
        Assert.Equal(0x12, memory[0]);
        Assert.Equal(0x1234, memory.ReadWord(0xFFFF));
    }

    [Theory]
    [InlineData(false, 0x08, 0x8000)]
    [InlineData(false, 0x10, 0xC000)]
    [InlineData(true, 0x81, 0xA000)]
    public void SaveRamIsDirtyOnlyWhenItsContentsChange(bool codemasters, int control, int address)
    {
        var memory = Assert.IsType<SmsMapper>(BankedCartridge(codemasters).Mapper);
        Assert.False(memory.SaveRamDirty);
        memory[0xC123] = 0x42; // Ordinary work RAM is not persistent cartridge RAM.
        Assert.False(memory.SaveRamDirty);
        memory[(ushort)(codemasters ? 0x4000 : 0xFFFC)] = (byte)control;
        Assert.False(memory.SaveRamDirty);
        memory[(ushort)address] = 0;
        Assert.False(memory.SaveRamDirty);
        memory[(ushort)address] = 0x5A;
        Assert.True(memory.SaveRamDirty);

        var exported = memory.ExportSaveRam();
        Assert.True(memory.SaveRamDirty); // Export is not a successful file write.
        Assert.Equal(0x5A, exported[0]);
        exported[0] = 0x11;
        Assert.Equal(0x5A, memory[(ushort)address]); // Export is an independent snapshot.

        memory.MarkSaveRamSaved();
        Assert.False(memory.SaveRamDirty);
        memory[(ushort)address] = 0x5A;
        Assert.False(memory.SaveRamDirty);
        memory[(ushort)address] = 0xA5;
        Assert.True(memory.SaveRamDirty);
    }

    [Fact]
    public void ResetPreservesSaveRamAndItsDirtyState()
    {
        var memory = Assert.IsType<SmsMapper>(BankedCartridge().Mapper);
        memory[0xFFFC] = 8;
        memory[0x8123] = 0x42;
        memory.Reset();
        Assert.True(memory.SaveRamDirty);
        memory[0xFFFC] = 8;
        Assert.Equal(0x42, memory[0x8123]);
        memory.MarkSaveRamSaved();
        memory.Reset();
        Assert.False(memory.SaveRamDirty);
        memory[0xFFFC] = 8;
        Assert.Equal(0x42, memory[0x8123]);
    }

    [Fact]
    public void SaveRamRoundTripRestoresBothBanksAndAcknowledgesImportedState()
    {
        var original = Assert.IsType<SmsMapper>(BankedCartridge().Mapper);
        original[0xFFFC] = 8;
        original[0x8005] = 0x12;
        original[0xFFFC] = 12;
        original[0x8005] = 0x34;
        var saved = original.ExportSaveRam();
        Assert.True(original.SaveRamDirty);

        var restored = Assert.IsType<SmsMapper>(BankedCartridge().Mapper);
        restored[0xFFFC] = 8;
        restored[0x8005] = 0xFF;
        Assert.True(restored.SaveRamDirty);
        restored.ImportSaveRam(saved);
        Assert.False(restored.SaveRamDirty);
        Assert.Equal(0x12, restored[0x8005]);
        restored[0xFFFC] = 12;
        Assert.Equal(0x34, restored[0x8005]);
        Assert.Equal(saved, restored.ExportSaveRam());

        restored.ImportSaveRam([1, 2]);
        Assert.False(restored.SaveRamDirty);
        Assert.Equal(0, restored[0x8005]); // A short save clears the unused remainder.
        restored[0xFFFC] = 8;
        Assert.Equal(1, restored[0x8000]);
        Assert.Equal(2, restored[0x8001]);
    }

    [Fact]
    public void OversizedSaveDataDoesNotChangeRamOrAcknowledgeUnsavedChanges()
    {
        var memory = Assert.IsType<SmsMapper>(BankedCartridge().Mapper);
        memory[0xFFFC] = 8;
        memory[0x8000] = 0x42;
        Assert.Throws<ArgumentException>(() => memory.ImportSaveRam(new byte[0x8001]));
        Assert.True(memory.SaveRamDirty);
        Assert.Equal(0x42, memory[0x8000]);
    }
}
