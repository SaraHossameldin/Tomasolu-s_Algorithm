using System;
using System.Collections.Generic;
using TomasuloSimulator2;

namespace TomasuloSimulator2
{
    public class ReservationStation
    {
        public string name;
        public string op_type;
        public bool busy;
        public string opcode;
        public string dest;           // architected destination (register name) - for human/readability
        public int? vj;
        public int? vk;
        public string qj;             // waiting tag string (e.g. "ROB3" or RS name)
        public string qk;
        public int remaining_cycles;
        public int? result;
        public int latency;
        public Instruction instruction;
        public bool executing;
        public int offset;
        public int label;
        public int robId;             // new: ROB entry id associated with this issued instruction

        public ReservationStation(string name, string op_type, int latency)
        {
            this.name = name;
            this.op_type = op_type;
            this.busy = false;
            this.opcode = null;
            this.dest = null;
            this.vj = null;
            this.vk = null;
            this.qj = null;
            this.qk = null;
            this.remaining_cycles = 0;
            this.result = null;
            this.latency = latency;
            this.instruction = null;
            this.executing = false;
            this.robId = -1;
        }

        public bool IsReadyToExecute()
        {
            if (!busy)
                return false;

            if (qj != null)
            {
                Logger.Log($"{name} waiting for value from {qj}");
                return false;
            }

            if (qk != null)
            {
                Logger.Log($"{name} waiting for value from {qk}");
                return false;
            }

            return true;
        }

        public void MonitorCDB(CommonDataBus cdb)
        {
            if (!busy) return;

            (int? value, string source, string destReg) = cdb.Read();

            if (value != null && source != null)
            {
                if (qj == source)
                {
                    Logger.Log($"RS {name} received value {value} for qj from {source}");
                    vj = value;
                    qj = null;
                }
                if (qk == source)
                {
                    Logger.Log($"RS {name} received value {value} for qk from {source}");
                    vk = value;
                    qk = null;
                }
            }
        }

        // Issue now receives the ROB id assigned for this instruction
        public void Issue(Instruction instruction, RegisterFile registers, Memory memory, int robId)
        {
            busy = true;
            opcode = instruction.opcode;
            this.instruction = instruction;
            executing = false;
            remaining_cycles = latency;
            this.robId = robId;

            int? GetRegValue(string regName, out string waitTag)
            {
                waitTag = null;
                if (regName == "r0")
                {
                    return 0;
                }
                if (registers.busy[regName])
                {
                    if (registers.robTag[regName] != null)
                    {
                        waitTag = $"ROB{registers.robTag[regName]}";
                    }
                    else
                    {
                        waitTag = null;
                    }
                    return null;
                }
                return registers.Read(regName);
            }

            if (opcode == "LOAD")
            {
                dest = instruction.dest;
                vj = GetRegValue(instruction.src1, out qj);
                if (qj != null)
                    Logger.Log($"{name} waiting for {instruction.src1} from {qj}");

                offset = int.Parse(instruction.offset);

                if (instruction.dest != "r0")
                {
                    registers.MarkDestination(instruction.dest, robId);
                }
            }
            else if (opcode == "STORE")
            {
                dest = instruction.dest; // memory value source
                vj = GetRegValue(instruction.dest, out qj);
                if (qj != null)
                    Logger.Log($"{name} waiting for {instruction.dest} from {qj}");

                vk = GetRegValue(instruction.src1, out qk);
                if (qk != null)
                    Logger.Log($"{name} waiting for {instruction.src1} from {qk}");

                offset = int.Parse(instruction.offset);
            }
            else if (opcode == "ADD" || opcode == "SUB" || opcode == "MUL" || opcode == "NAND")
            {
                dest = instruction.dest;
                vj = GetRegValue(instruction.src1, out qj);
                if (qj != null)
                    Logger.Log($"{name} waiting for {instruction.src1} from {qj}");

                if (instruction.immediate != null && instruction.immediate != 0)
                {
                    vk = instruction.immediate.Value;
                    qk = null;
                    Logger.Log($"Using immediate value: {vk}");
                }
                else
                {
                    vk = GetRegValue(instruction.src2, out qk);
                    if (qk != null)
                        Logger.Log($"{name} waiting for {instruction.src2} from {qk}");
                }

                if (instruction.dest != "r0")
                {
                    registers.MarkDestination(instruction.dest, robId);
                }
            }
            else if (opcode == "BEQ")
            {
                vj = GetRegValue(instruction.src1, out qj);
                if (qj != null)
                    Logger.Log($"{name} waiting for {instruction.src1} from {qj}");

                vk = GetRegValue(instruction.src2, out qk);
                if (qk != null)
                    Logger.Log($"{name} waiting for {instruction.src2} from {qk}");

                offset = int.Parse(instruction.offset);
            }
            else if (opcode == "CALL")
            {
                label = int.Parse(instruction.label);
                // CALL writes return address to r1
                registers.MarkDestination("r1", robId);
            }
            else if (opcode == "RET")
            {
                vj = GetRegValue("r1", out qj);
                if (qj != null)
                    Logger.Log($"{name} waiting for r1 from {qj}");
            }

            Logger.Log($"Issued {instruction.opcode} to {name} (ROB{robId})");
            Logger.Log($"Status: vj={vj}, vk={vk}, qj={qj}, qk={qk}");
        }

        // Execute needs access to memory, pc and the ROB to deposit result
        public int Execute(RegisterFile registers, Memory memory, int pc, CommonDataBus cdb, ReorderBuffer rob)
        {
            if (!IsReadyToExecute())
                return pc;

            if (!executing)
            {
                executing = true;
                Logger.Log($"Starting execution of {instruction} in {name}");
                return pc;
            }

            if (remaining_cycles > 1)
            {
                remaining_cycles--;
                Logger.Log($"{name} executing: {remaining_cycles} cycles left");
                return pc;
            }

            Logger.Log($"Completing execution of {instruction} in {name}");

            try
            {
                switch (opcode)
                {
                    case "LOAD":
                        int addrLoad = vj.Value + offset;
                        result = memory.Load(addrLoad);
                        break;

                    case "STORE":
                        int addrStore = vk.Value + offset;
                        memory.Store(addrStore, vj.Value);
                        // STORE doesn't produce a register result; we still mark ROB entry ready
                        break;

                    case "ADD":
                        result = vj + vk;
                        break;

                    case "SUB":
                        result = vj - vk;
                        break;

                    case "MUL":
                        result = (vj * vk) & 0xFFFF;
                        break;

                    case "NAND":
                        result = ~(vj & vk);
                        break;

                    case "BEQ":
                        // For speculation: do NOT change PC here. Record actual target in ROB.
                        // Actual target:
                        int targetPc;
                        if (vj == vk)
                            targetPc = pc + 1 + offset;
                        else
                            targetPc = pc + 1;
                        // store target in local result via rob entry in caller
                        remaining_cycles = 0;
                        // We'll write the actualPC into the ROB from here below
                        // Also no direct CDB broadcast for BEQ: commit will resolve control flow
                        break;

                    case "CALL":
                        // CALL writes return address (pc+1) to r1 and changes control flow
                        // We'll record the return address in ROB and set actualPC=label
                        remaining_cycles = 0;
                        break;

                    case "RET":
                        // RET reads r1 and jumps to that address
                        remaining_cycles = 0;
                        break;
                }
            }
            catch (Exception e)
            {
                Logger.Log($"ERROR in {name} executing {instruction}: {e.Message}");
                Logger.Log($"Values: vj={vj}, vk={vk}, qj={qj}, qk={qk}");
                return pc;
            }

            // At this point, mark ROB entry value & ready (if applicable) and broadcast on CDB
            var myRobEntry = rob.FindById(robId);
            if (myRobEntry != null)
            {
                switch (opcode)
                {
                    case "LOAD":
                    case "ADD":
                    case "SUB":
                    case "MUL":
                    case "NAND":
                        myRobEntry.Value = result.Value;
                        myRobEntry.Ready = true;
                        // Broadcast on CDB so dependent RS get values (tagged by ROB id)
                        cdb.Broadcast(result.Value, $"ROB{robId}", myRobEntry.DestReg);
                        Logger.Log($"{name} placed result {result.Value} into ROB{robId} and broadcast on CDB");
                        break;

                    case "STORE":
                        // For store we can treat the store as "completed" (value already written to memory)
                        myRobEntry.Value = null;
                        myRobEntry.Ready = true;
                        // STORE doesn't broadcast result
                        Logger.Log($"{name} completed STORE and marked ROB{robId} ready");
                        break;

                    case "BEQ":
                        // record actualPC and mark ready
                        int actualTarget = (vj == vk) ? (pc + 1 + offset) : (pc + 1);
                        myRobEntry.ActualPC = actualTarget;
                        myRobEntry.Ready = true;
                        Logger.Log($"{name} evaluated BEQ; ROB{robId}.ActualPC={actualTarget}");
                        break;

                    case "CALL":
                        // write return address to ROB value, and mark actualPC = label
                        myRobEntry.Value = pc + 1;
                        myRobEntry.ActualPC = label;
                        myRobEntry.Ready = true;
                        cdb.Broadcast(myRobEntry.Value.Value, $"ROB{robId}", myRobEntry.DestReg);
                        Logger.Log($"{name} completed CALL; ROB{robId}.Value={myRobEntry.Value} ActualPC={label}");
                        break;

                    case "RET":
                        // RET reads vj (r1) -> this should be available in vj
                        myRobEntry.Value = vj;
                        myRobEntry.Ready = true;
                        myRobEntry.ActualPC = vj ?? pc + 1;
                        cdb.Broadcast(myRobEntry.Value.Value, $"ROB{robId}", myRobEntry.DestReg);
                        Logger.Log($"{name} completed RET; ROB{robId}.ActualPC={myRobEntry.ActualPC}");
                        break;
                }
            }

            remaining_cycles = 0;
            return pc;
        }

        // After broadcasting to CDB and putting value into ROB we simply free the RS
        public void WriteBack(RegisterFile registers)
        {
            // No direct architectural write here: commit stage writes to register file.
            Logger.Log($"{name} releasing reservation station (ROB{robId})");
            busy = false;
            opcode = null;
            dest = null;
            vj = null;
            vk = null;
            qj = null;
            qk = null;
            remaining_cycles = 0;
            result = null;
            instruction = null;
            executing = false;
            offset = 0;
            label = 0;
            robId = -1;
        }

        public bool IsAvailable()
        {
            return !busy;
        }

        public void Reset()
        {
            busy = false;
            opcode = null;
            dest = null;
            vj = null;
            vk = null;
            qj = null;
            qk = null;
            remaining_cycles = 0;
            result = null;
            instruction = null;
            executing = false;
            offset = 0;
            label = 0;
            robId = -1;
        }
    }
}
