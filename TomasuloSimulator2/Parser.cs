using System;
using TomasuloSimulator2;

public static class Parser
{
    public static Instruction ParseInstruction(string line)
    {
        try
        {
            string[] parts = line.Replace(",", "").Split(new char[] {' '}, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return null;

            string opcode = parts[0].ToUpper();

            // LOAD / STORE
            if (opcode == "LOAD" || opcode == "STORE")
            {
                string dest = parts[1];
                string offsetPart = parts[2];

                string offset, src1;

                if (offsetPart.Contains("(") && offsetPart.Contains(")"))
                {
                    string[] pieces = offsetPart.Split('(');
                    offset = pieces[0];
                    src1 = pieces[1].Replace(")", "");
                }
                else
                {
                    offset = "0";
                    src1 = offsetPart;
                }

                return new Instruction(opcode, dest: dest, src1: src1, offset: offset);
            }

            // BEQ
            if (opcode == "BEQ")
            {
                return new Instruction(
                    opcode,
                    src1: parts[1],
                    src2: parts[2],
                    offset: parts[3]
                );
            }

            // CALL
            if (opcode == "CALL")
            {
                return new Instruction(opcode, label: parts[1]);
            }

            // RET
            if (opcode == "RET")
            {
                return new Instruction(opcode);
            }

            // ADD / SUB / MUL / NAND
            if (opcode == "ADD" || opcode == "SUB" || opcode == "MUL" || opcode == "NAND")
            {
                string dest = parts[1];
                string src1 = parts[2];

                // Check if immediate
                if (parts.Length > 3)
                {
                    if (int.TryParse(parts[3], out int imm))
                    {
                        Instruction instr = new Instruction(opcode, dest: dest, src1: src1);
                        instr.immediate = imm;
                        return instr;
                    }
                    else
                    {
                        string src2 = parts[3];
                        return new Instruction(opcode, dest: dest, src1: src1, src2: src2);
                    }
                }
            }

            Logger.Log($"Unknown instruction: {line}");
            return null;
        }
        catch (Exception e)
        {
            Logger.Log($"Error parsing instruction: {line}");
            Logger.Log($"Error: {e.Message}");
            return null;
        }
    }
}
