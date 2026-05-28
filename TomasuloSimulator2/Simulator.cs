using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace TomasuloSimulator2
{
    public class Simulator
    {
        public Memory memory;
        public RegisterFile registerFile;
        public List<Instruction> instructionQueue;
        public int instructionsCompleted;
        public int branchesEncountered;
        public int branchMispredictions;
        public int totalCycle;
        public int pc;
        public Dictionary<Instruction, TimingInfo> instructionTiming;
        public CommonDataBus commonDataBus;
        public ReorderBuffer ROB;

        // Reservation Stations
        public List<ReservationStation> LRS;
        public List<ReservationStation> SRS;
        public List<ReservationStation> BEQ_RS;
        public List<ReservationStation> CALL_RET_RS;
        public List<ReservationStation> ADD_SUB_RS;
        public List<ReservationStation> NAND_RS;
        public List<ReservationStation> MUL_RS;

        public Simulator()
        {
            memory = new Memory();
            registerFile = new RegisterFile();
            instructionQueue = new List<Instruction>();
            instructionTiming = new Dictionary<Instruction, TimingInfo>();
            commonDataBus = new CommonDataBus();
            ROB = new ReorderBuffer();

            instructionsCompleted = 0;
            branchesEncountered = 0;
            branchMispredictions = 0;
            totalCycle = 0;
            pc = 0;

            LRS = new List<ReservationStation>
        {
            new ReservationStation("Load1", "Load", 6),
            new ReservationStation("Load2", "Load", 6),
        };

            SRS = new List<ReservationStation>
        {
            new ReservationStation("Store1", "Store", 6)
        };

            BEQ_RS = new List<ReservationStation>
        {
            new ReservationStation("BEQ1", "Branch", 1),
            new ReservationStation("BEQ2", "Branch", 1),
        };

            CALL_RET_RS = new List<ReservationStation>
        {
            new ReservationStation("CALL_RET1", "Call/Return", 1),
        };

            ADD_SUB_RS = new List<ReservationStation>
        {
            new ReservationStation("ADD_SUB1", "ALU", 2),
            new ReservationStation("ADD_SUB2", "ALU", 2),
            new ReservationStation("ADD_SUB3", "ALU", 2),
            new ReservationStation("ADD_SUB4", "ALU", 2)
        };

            NAND_RS = new List<ReservationStation>
        {
            new ReservationStation("NAND1", "ALU", 1),
            new ReservationStation("NAND2", "ALU", 1)
        };

            MUL_RS = new List<ReservationStation>
        {
            new ReservationStation("MUL1", "ALU", 12),
        };
        }

        public List<ReservationStation> GetAllReservationStations()
        {
            var all = new List<ReservationStation>();
            all.AddRange(LRS);
            all.AddRange(SRS);
            all.AddRange(BEQ_RS);
            all.AddRange(CALL_RET_RS);
            all.AddRange(ADD_SUB_RS);
            all.AddRange(NAND_RS);
            all.AddRange(MUL_RS);
            return all;
        }

        public void LoadProgram(string program)
        {
            // Split the input program into lines
            foreach (var line in program.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                var trimmed = line.Trim();

                // Skip empty lines or comments
                if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                    continue;

                // Parse instruction
                var instr = Parser.ParseInstruction(trimmed);
                if (instr != null)
                {
                    instructionQueue.Add(instr);
                    Logger.Log($"Loaded instruction: {instr}");
                }
            }
        }

        public bool LoadMemoryData(string path)
        {
            try
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                        continue;

                    var parts = trimmed.Split();
                    if (parts.Length >= 2)
                    {
                        int addr = int.Parse(parts[0]);
                        int value = int.Parse(parts[1]);
                        memory.Store(addr, value);
                        Logger.Log($"Loaded memory[{addr}] = {value}");
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error loading memory data: {ex.Message}");
                return false;
            }
        }

        public bool IssueInstruction()
        {
            if (instructionQueue.Count == 0)
                return false;

            Instruction instr = instructionQueue[0];
            Logger.Log($"\nTrying to issue: {instr}");

            List<ReservationStation> rsList;

            switch (instr.opcode)
            {
                case "LOAD":
                    rsList = LRS;
                    break;
                case "STORE":
                    rsList = SRS;
                    break;
                case "BEQ":
                    rsList = BEQ_RS;
                    break;
                case "CALL":
                case "RET":
                    rsList = CALL_RET_RS;
                    break;
                case "ADD":
                case "SUB":
                    rsList = ADD_SUB_RS;
                    break;
                case "NAND":
                    rsList = NAND_RS;
                    break;
                case "MUL":
                    rsList = MUL_RS;
                    break;
                default:
                    rsList = null;
                    break;
            }

            if (rsList == null)
            {
                Logger.Log($"Unknown opcode: {instr.opcode}");
                return false;
            }

            if (ROB.IsFull())
            {
                Logger.Log("ROB full, stalling issue");
                return false;
            }

            foreach (var rs in rsList)
            {
                if (rs.IsAvailable())
                {
                    // Allocate ROB entry
                    var robEntry = ROB.Add(instr.opcode, instr.dest, instr);

                    // Simple branch prediction: predict-not-taken (predictedPC = pc+1)
                    if (instr.opcode == "BEQ")
                    {
                        robEntry.PredictedPC = pc + 1;
                    }
                    else if (instr.opcode == "CALL")
                    {
                        robEntry.PredictedPC = int.Parse(instr.label); // optimistic: jump?
                    }
                    else
                        robEntry.PredictedPC = pc + 1;

                    instructionQueue.RemoveAt(0);
                    rs.Issue(instr, registerFile, memory, robEntry.Id);

                    instructionTiming[instr] = new TimingInfo
                    {
                        Issue = totalCycle
                    };

                    Logger.Log($"Cycle {totalCycle}: Issued {instr} into {rs.name} (ROB{robEntry.Id})");
                    // For control-flow: if branch predicted taken we'd change pc here. We're using predict-not-taken so pc stays same.
                    return true;
                }
            }

            Logger.Log($"No RS available for {instr.opcode}");
            return false;
        }

        public void HandleExecution()
        {
            foreach (var rs in GetAllReservationStations())
            {
                if (rs.busy && rs.IsReadyToExecute())
                {
                    if (!rs.executing)
                    {
                        instructionTiming[rs.instruction].ExecStart = totalCycle;
                        Logger.Log($"Cycle {totalCycle}: Starting execution of {rs.instruction} in {rs.name}");
                    }

                    int newPc = rs.Execute(registerFile, memory, pc, commonDataBus, ROB);

                    if (rs.remaining_cycles == 0)
                    {
                        instructionTiming[rs.instruction].ExecComplete = totalCycle;
                    }

                    // Note: control flow resolution happens at commit
                    // We still advance PC only when instruction fetch/issue logic should do so.
                    // To keep existing behavior, we do not modify pc here for branches.
                }
            }
        }

        public void HandleWriteback()
        {
            Logger.Log("\nWriteback Stage:");

            // Let all RS monitor the CDB
            foreach (var rs in GetAllReservationStations())
                rs.MonitorCDB(commonDataBus);

            // Clear CDB after one-cycle visibility
            commonDataBus.Clear();

            // For any RS that finished execution (remaining_cycles == 0 and busy),
            // free the RS (its result is already in ROB and broadcasted if needed).
            foreach (var rs in GetAllReservationStations())
            {
                if (rs.busy && rs.remaining_cycles == 0)
                {
                    if (instructionTiming.ContainsKey(rs.instruction) &&
                        instructionTiming[rs.instruction].ExecComplete != null)
                    {
                        instructionTiming[rs.instruction].Writeback = totalCycle;
                        rs.WriteBack(registerFile);
                        instructionsCompleted++; // count as completed at writeback of RS (rough)
                        break; // allow one writeback per cycle as before
                    }
                }
            }
        }

        // Commit performs in-order commit of ROB head (one per cycle)
        public void HandleCommit()
        {
            var head = ROB.Peek();
            if (head == null) return;

            if (!head.Ready)
            {
                // Can't commit yet
                return;
            }

            Logger.Log($"Committing ROB{head.Id}: {head}");
            if (instructionTiming.ContainsKey(head.Instr))
                instructionTiming[head.Instr].Commit = totalCycle;

            // Handle based on type
            if (head.Type == "STORE")
            {
                // STORE already performed its memory write during execute.
                // Nothing to do on commit in this simplified model.
            }
            else if (head.Type == "BEQ")
            {
                branchesEncountered++;
                int predicted = head.PredictedPC;
                int actual = head.ActualPC;
                if (predicted != actual)
                {
                    branchMispredictions++;
                    Logger.Log($"Branch misprediction: predicted {predicted}, actual {actual}. Flushing pipeline.");
                    // Flush pipeline and set PC to actual
                    FlushPipeline();
                    pc = actual;
                    ROB.Pop(); // remove head after flush
                    return;
                }
                else
                {
                    // correct prediction: just pop and continue
                }
            }
            else if (head.Type == "CALL")
            {
                // CALL may have produced return address value in Value and set ActualPC
                if (head.Value != null)
                {
                    // commit return address into r1
                    registerFile.WriteAtCommit("r1", head.Value.Value, head.Id);
                }
                // commit the control transfer
                pc = head.ActualPC >= 0 ? head.ActualPC : pc;
            }
            else if (head.Type == "RET")
            {
                // RET produced ActualPC (target)
                pc = head.ActualPC >= 0 ? head.ActualPC : pc;
            }
            else
            {
                // Regular register-producing instruction
                if (!string.IsNullOrEmpty(head.DestReg) && head.DestReg != "r0" && head.Value != null)
                {
                    registerFile.WriteAtCommit(head.DestReg, head.Value.Value, head.Id);
                }
            }

            // Remove from ROB
            ROB.Pop();
        }

        private void FlushPipeline()
        {
            Logger.Log("Flushing ROB, reservation stations and instruction queue...");
            ROB.Flush();
            instructionQueue.Clear();

            foreach (var rs in GetAllReservationStations())
                rs.Reset();

            // Clear register speculative tags
            registerFile.ClearRobTags();

            // Clear CDB
            commonDataBus.Clear();
        }

        public bool SimulationComplete()
        {
            if (instructionQueue.Count > 0)
                return false;

            if (ROB.Count > 0)
                return false;

            foreach (var rs in GetAllReservationStations())
                if (rs.busy) return false;

            return true;
        }

        public void DisplayRegisterStatus()
        {
            Logger.Log("\nRegister File Status:");
            Logger.Log(registerFile.GetStatus());
        }
    }

    public class TimingInfo
    {
        public int? Issue;
        public int? ExecStart;
        public int? ExecComplete;
        public int? Writeback;
        public int? Commit;
    }
}
