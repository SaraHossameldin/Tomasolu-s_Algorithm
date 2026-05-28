using System;

public class Instruction
{
    public string opcode;
    public string dest;
    public string src1;
    public string src2;
    public string offset;
    public string label;
    public int? immediate;

    public Instruction(string opcode, string dest = "", string src1 = "", string src2 = "", string offset = "", string label = "")
    {
        this.opcode = opcode;
        this.dest = dest;
        this.src1 = src1;
        this.src2 = src2;
        this.offset = offset;
        this.label = label;
        this.immediate = 0;
    }

    public override string ToString()
    {
        if (opcode == "LOAD" || opcode == "STORE")
        {
            return $"{opcode} {dest}, {offset}({src1})";
        }
        else if (opcode == "BEQ")
        {
            return $"{opcode} {src1}, {src2}, {offset}";
        }
        else if (opcode == "CALL")
        {
            return $"{opcode} {label}";
        }
        else if (opcode == "RET")
        {
            return $"{opcode}";
        }
        else if (immediate != 0)
        {
            return $"{opcode} {dest}, {src1}, #{immediate}";
        }
        else
        {
            return $"{opcode} {dest}, {src1}, {src2}";
        }
    }
}
