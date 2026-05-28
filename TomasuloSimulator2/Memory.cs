using System;
using TomasuloSimulator2;

public class Memory
{
    public int[] mem;

    public Memory(int size = 65536)
    {
        mem = new int[size];
    }

    public int Load(int addr)
    {
        Logger.Log($"Loading from memory address {addr}: {mem[addr]}");
        return mem[addr];
    }

    public void Store(int addr, int value)
    {
        Logger.Log($"Storing to memory address {addr}: {value}");
        mem[addr] = value;
    }
}
