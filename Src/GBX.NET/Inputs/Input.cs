using GBX.NET.Serialization;
using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace GBX.NET.Inputs;

internal static class Input
{
    /// <summary>
    /// Most inputs to allocate before reading them (512 KB of references). Usual counts fit without growing, and higher counts have to be backed by data.
    /// </summary>
    internal const int MaxInitialCapacity = 65536;

    /// <summary>
    /// Reads inputs in blocks, so that a count higher than the available data cannot allocate much memory.
    /// </summary>
    internal static ImmutableArray<IInput> ReadArray(GbxReader r, string[] names, int count)
    {
        const int EntrySize = 9; // 4 for time, 1 for name index, 4 for data
        const int BlockCount = 512;

        r.EnsureValidLength(count, EntrySize);

        var inputs = new IInput[Math.Min(count, MaxInitialCapacity)];

#if NET5_0_OR_GREATER
        Span<byte> buffer = stackalloc byte[Math.Min(count, BlockCount) * EntrySize];
#endif

        for (var start = 0; start < count; start += BlockCount)
        {
            var blockCount = Math.Min(count - start, BlockCount);

#if NET5_0_OR_GREATER
            var data = buffer.Slice(0, blockCount * EntrySize);
            r.BaseStream.ReadExactly(data);
#else
            Span<byte> data = r.ReadBytes(blockCount * EntrySize);
#endif

            if (start + blockCount > inputs.Length)
            {
                // Never larger than the count, so the array is always full at the end
                Array.Resize(ref inputs, Math.Min(count, inputs.Length * 2));
            }

            var block = inputs.AsSpan(start, blockCount);

            for (var i = 0; i < block.Length; i++)
            {
                var entry = data.Slice(i * EntrySize, EntrySize);
                var time = TimeInt32.FromMilliseconds(BinaryPrimitives.ReadInt32LittleEndian(entry) - 100000);

                block[i] = Parse(time, names[entry[4]], BinaryPrimitives.ReadUInt32LittleEndian(entry.Slice(5)));
            }
        }

        return ImmutableCollectionsMarshal.AsImmutableArray(inputs);
    }

    public static IInput Parse(TimeInt32 time, string name, uint data) => name switch
    {
        "_FakeDontInverseAxis" => new FakeDontInverseAxis(time, data != 0),
        "_FakeFinishLine" => new FakeFinishLine(time, data),
        "_FakeIsRaceRunning" => new FakeIsRaceRunning(time, data),
        "Accelerate" => new Accelerate(time, data != 0),
        "AccelerateReal" => new AccelerateReal(time, data.ToGasValue()),
        "Brake" => new Brake(time, data != 0),
        "BrakeReal" => new BrakeReal(time, data.ToGasValue()),
        "Gas" => new Gas(time, data.ToGasValue()),
        "Horn" => new Horn(time, data != 0),
        "Respawn" => new Respawn(time, data != 0),
        "Steer" => new Steer(time, data.ToSteerValue()),
        "SteerLeft" => new SteerLeft(time, data != 0),
        "SteerRight" => new SteerRight(time, data != 0),
        _ => new UnknownInput(time, name, data)
    };

    public static string GetName(IInput input) => input switch
    {
        FakeDontInverseAxis => "_FakeDontInverseAxis",
        FakeFinishLine => "_FakeFinishLine",
        FakeIsRaceRunning => "_FakeIsRaceRunning",
        Accelerate => nameof(Accelerate),
        AccelerateReal => nameof(AccelerateReal),
        Brake => nameof(Brake),
        BrakeReal => nameof(BrakeReal),
        Gas => nameof(Gas),
        Horn => nameof(Horn),
        Respawn => nameof(Respawn),
        Steer => nameof(Steer),
        SteerLeft => nameof(SteerLeft),
        SteerRight => nameof(SteerRight),
        _ => throw new ArgumentException($"Unknown input type: {input.GetType()}.", nameof(input))
    };

    public static uint GetData(IInput input) => input switch
    {
        FakeIsRaceRunning fakeIsRaceRunning => fakeIsRaceRunning.Data,
        FakeFinishLine fakeFinishLine => fakeFinishLine.Data,
        IInputState state => (uint)(state.Pressed ? 128 : 0),
        AccelerateReal accelerateReal => accelerateReal.Value.FromGasValue(),
        BrakeReal brakeReal => brakeReal.Value.FromGasValue(),
        Steer steer => steer.Value.FromSteerValue(),
        _ => 0
    };

    // using knowledge from https://github.com/stefan-baumann/ManiaPlanetSharp/issues/15#issuecomment-761836833

    private static int ToSteerValue(this uint data)
    {
        var dir = (data >> 16) & 0xFF;
        var val = (int)(data & 0xFFFF);

        return dir switch
        {
            0xFF => ushort.MaxValue + 1 - val,
            1 => -ushort.MaxValue - 1, // the steer is full left (steer is 0 in this case)
            _ => -val * (int)(dir + 1)
        };
    }

    private static uint FromSteerValue(this int steerValue)
    {
        if (steerValue > 0)
        {
            return (uint)(0xFF0000 | (ushort.MaxValue + 1 - steerValue));
        }

        return (uint)Math.Abs(steerValue);
    }

    private static uint FromGasValue(this int value)
    {
        return FromSteerValue(-value);
    }

    private static int ToGasValue(this uint data)
    {
        return -ToSteerValue(data);
    }
}
