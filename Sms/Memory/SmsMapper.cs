namespace Sms.Memory;

/// <summary>Sega/Codemasters cartridge mapping and the console's mirrored 8 KiB RAM.</summary>
public sealed class SmsMapper : Mapper
{
    private readonly Cartridge _cartridge;
    private readonly byte[] _workRam = new byte[0x2000];
    private readonly byte[] _cartridgeRam = new byte[0x8000];
    private readonly byte[] _pages = [0, 1, 2];
    private byte _control;
    private int _bankShift;
    private bool _codemastersRamEnabled;

    public override int Length => 0x10000;
    public bool WorkRamEnabled { get; set; } = true;
    public bool CartridgeEnabled { get; set; } = true;

    /// <summary>True after an SRAM byte changes; reading/exporting SRAM does not acknowledge a save.</summary>
    public bool SaveRamDirty { get; private set; }

    public SmsMapper(Cartridge cartridge)
    {
        this._cartridge = cartridge ?? throw new ArgumentNullException(nameof(cartridge));
        Reset();
    }

    public void Reset()
    {
        Array.Clear(_workRam);
        _control = 0;
        _bankShift = 0;
        _codemastersRamEnabled = false;
        WorkRamEnabled = CartridgeEnabled = true;
        _pages[0] = 0;
        _pages[1] = 1;
        _pages[2] = _cartridge.IsCodeMasters ? (byte)0 : (byte)2;
        // The RAM copy is readable; mapper registers themselves are write-only.
        for (var i = 0; i < 3; i++)
        {
            _workRam[0x1FFD + i] = _pages[i];
        }
    }

    public byte[] ExportSaveRam() => [.. _cartridgeRam];

    /// <summary>Call only after the exported SRAM has been successfully persisted.</summary>
    public void MarkSaveRamSaved() => SaveRamDirty = false;

    public void ImportSaveRam(ReadOnlySpan<byte> data)
    {
        if (data.Length > _cartridgeRam.Length)
        {
            throw new ArgumentException("Save data exceeds the cartridge RAM size.", nameof(data));
        }

        Array.Clear(_cartridgeRam);
        data.CopyTo(_cartridgeRam);
        SaveRamDirty = false;
    }

    public override byte this[ushort address]
    {
        get
        {
            if (address >= 0xC000)
            {
                if (CartridgeEnabled && !_cartridge.IsCodeMasters && (_control & 0x10) != 0)
                {
                    return _cartridgeRam[address - 0xC000];
                }

                return WorkRamEnabled ? _workRam[address & 0x1FFF] : (byte)0xFF;
            }
            if (!CartridgeEnabled)
            {
                return 0xFF;
            }

            if (_cartridge.IsCodeMasters)
            {
                if (_codemastersRamEnabled && address >= 0xA000)
                {
                    return _cartridgeRam[address - 0xA000];
                }
            }
            else
            {
                if (address < 0x400)
                {
                    return ReadRom(address);
                }

                if (address >= 0x8000 && (_control & 8) != 0)
                {
                    return _cartridgeRam[((_control & 4) != 0 ? 0x4000 : 0) + address - 0x8000];
                }
            }
            var slot = address / MasterSystem.PageLength;
            var page = _pages[slot] + _bankShift;
            return ReadRom(page * MasterSystem.PageLength + (address & 0x3FFF));
        }
        set
        {
            if (address >= 0xC000)
            {
                if (WorkRamEnabled)
                {
                    _workRam[address & 0x1FFF] = value;
                }

                if (!CartridgeEnabled || _cartridge.IsCodeMasters)
                {
                    return;
                }

                if ((_control & 0x10) != 0)
                {
                    WriteCartridgeRam(address - 0xC000, value);
                }

                if (address == 0xFFFC)
                {
                    _control = value;
                }
                else if (address >= 0xFFFD)
                {
                    _pages[address - 0xFFFD] = value;
                    // This feature is latched on a bank write on the 512 KiB Sega mapper.
                    _bankShift = _cartridge.Length == 0x80000 ? ((-(_control & 3) * 8) & 31) : 0;
                }
                return;
            }
            if (!CartridgeEnabled)
            {
                return;
            }

            if (_cartridge.IsCodeMasters)
            {
                if (_codemastersRamEnabled && address >= 0xA000)
                {
                    WriteCartridgeRam(address - 0xA000, value);
                }
                else
                {
                    var slot = address / MasterSystem.PageLength;
                    if (slot == 1)
                    {
                        _codemastersRamEnabled = (value & 0x80) != 0;
                    }

                    _pages[slot] = slot == 1 ? (byte)(value & 0x7F) : value;
                }
            }
            else if (address >= 0x8000 && (_control & 8) != 0)
            {
                WriteCartridgeRam(((_control & 4) != 0 ? 0x4000 : 0) + address - 0x8000, value);
            }
        }
    }

    private void WriteCartridgeRam(int address, byte value)
    {
        if (_cartridgeRam[address] == value)
        {
            return;
        }

        _cartridgeRam[address] = value;
        SaveRamDirty = true;
    }

    private byte ReadRom(int address) => _cartridge[(uint)(address % _cartridge.Length)];
}
