using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sms.Cpu;

namespace Sms.Debugger.ViewModels;

public partial class DebugViewModel : ObservableObject
{
    [ObservableProperty] private TraceData[] _trace = [];
    [ObservableProperty] private int _instructions = 1;
    [ObservableProperty] private int _programCounter;
    [ObservableProperty] private int _opCode;
    [ObservableProperty] private Registers _registers = new();
    [ObservableProperty] private string[] _stack = [];
    [ObservableProperty] private string[] _memory = [];
    private readonly TraceBuffer _traceBuffer = new();
    private MasterSystem _machine;
    private Z80 _tracedCpu;

    public Z80 Z80 => _machine.Z80;

    public DebugViewModel()
    {
        _machine = new MasterSystem { GenerateAudio = false };
        _tracedCpu = _machine.Z80;
        AttachMachine(_machine);
    }

    public void AttachMachine(MasterSystem value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (ReferenceEquals(_tracedCpu.Trace, _traceBuffer))
        {
            _tracedCpu.Trace = null;
        }
        _machine = value;
        _tracedCpu = value.Z80;
        _tracedCpu.Trace = _traceBuffer;
        _traceBuffer.Clear();
        OnPropertyChanged(nameof(Z80));
        Refresh();
    }

    [RelayCommand]
    public void Step() => ExecuteBounded(Math.Clamp(Instructions, 1, 100000), null);

    [RelayCommand]
    public void RunUntilPc()
    {
        if (ProgramCounter is < 0 or > ushort.MaxValue)
        {
            MessageBox.Show("PC must be between 0000 and FFFF.", "Debugger");
            return;
        }
        ExecuteBounded(1000000, () => Z80.Registers.PC == (ushort)ProgramCounter);
    }

    [RelayCommand]
    public void RunUntilOpCode()
    {
        if (OpCode is < 0 or > byte.MaxValue)
        {
            MessageBox.Show("Opcode must be between 00 and FF.", "Debugger");
            return;
        }
        ExecuteBounded(1000000, () => Z80.Memory[Z80.Registers.PC] == (byte)OpCode);
    }

    [RelayCommand]
    public void RunTest() => ExecuteBounded(1000000, () => Z80.State.Halted);

    private void ExecuteBounded(int limit, Func<bool>? stop)
    {
        try
        {
            var count = 0;
            while (count < limit && !(stop?.Invoke() ?? false))
            {
                _machine.Step();
                count++;
            }
            if (stop is not null && !stop())
            {
                MessageBox.Show("The step limit was reached before the condition was met. You can continue running.", "Debugger");
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.ToString(), "Emulation error");
        }
        _machine.Sound.DrainSamples();
        Refresh();
    }

    public void Refresh()
    {
        // A new snapshot refreshes nested WPF bindings without observable core registers.
        var source = Z80.Registers;
        Registers = new Registers
        {
            AF = source.AF,
            BC = source.BC,
            DE = source.DE,
            HL = source.HL,
            AFShadow = source.AFShadow,
            BCShadow = source.BCShadow,
            DEShadow = source.DEShadow,
            HLShadow = source.HLShadow,
            IX = source.IX,
            IY = source.IY,
            PC = source.PC,
            SP = source.SP,
            I = source.I,
            R = source.R,
            IFF1 = source.IFF1,
            IFF2 = source.IFF2,
            NMI = source.NMI
        };
        Stack = ReadMemory(Math.Max(source.SP - 2, 0));
        Memory = ReadMemory(Math.Max(source.PC - 2, 0));
        Trace = _traceBuffer.Snapshot();
    }

    private string[] ReadMemory(int start) => [.. Enumerable.Range(0, Math.Min(16, 0x10000 - start)).Select(i => $"0x{start + i:x4}: 0x{Z80.Memory[(ushort)(start + i)]:x2}")];
}
