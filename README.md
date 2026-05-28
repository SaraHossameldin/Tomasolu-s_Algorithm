# Tomasulo Algorithm Simulator

A C# WinForms desktop application that simulates the **Tomasulo Algorithm** with a **Reorder Buffer (ROB)** for out-of-order instruction execution with in-order commit. Built to visualize instruction-level parallelism in a custom ISA.

---

## Features

- **Cycle-by-cycle stepping** or **run all at once** (up to 300 cycles)
- **Out-of-order execution** with in-order commit via ROB
- **Speculative branch execution** with predict-not-taken and pipeline flush on misprediction
- **Live UI tables** showing:
  - Reservation Station status (busy, op, Vj, Vk, Qj, Qk, cycles remaining, ROB tag)
  - Register File status (value or waiting ROB tag)
  - Instruction timing table (Issue → Execute → Writeback → Commit cycle numbers)
  - Memory viewer (decimal, binary, hex, ASCII) for a configurable address range
- **Performance metrics:** Total Cycles, Instructions Completed, IPC, Branch Prediction Accuracy

---

## Supported Instructions

| Instruction | Format | Latency |
|-------------|--------|---------|
| `LOAD` | `LOAD rd, offset(rs)` | 6 cycles |
| `STORE` | `STORE rd, offset(rs)` | 6 cycles |
| `ADD` | `ADD rd, rs1, rs2` or `ADD rd, rs1, #imm` | 2 cycles |
| `SUB` | `SUB rd, rs1, rs2` or `SUB rd, rs1, #imm` | 2 cycles |
| `MUL` | `MUL rd, rs1, rs2` | 12 cycles |
| `NAND` | `NAND rd, rs1, rs2` | 1 cycle |
| `BEQ` | `BEQ rs1, rs2, offset` | 1 cycle |
| `CALL` | `CALL label` | 1 cycle |
| `RET` | `RET` | 1 cycle |

> `r0` is hardwired to 0 and is read-only.

---

## Reservation Stations

| Unit | Stations | Latency |
|------|----------|---------|
| Load | Load1, Load2 | 6 |
| Store | Store1 | 6 |
| ADD/SUB | ADD_SUB1–4 | 2 |
| NAND | NAND1, NAND2 | 1 |
| MUL | MUL1 | 12 |
| BEQ | BEQ1, BEQ2 | 1 |
| CALL/RET | CALL_RET1 | 1 |

---

## Project Structure
TomasuloSimulator2/
├── Form1.cs / .Designer.cs   # Main WinForms UI — buttons, tables, metrics display
├── Simulator.cs              # Core simulation loop: Issue → Execute → Writeback → Commit
├── Instruction.cs            # Instruction model (opcode, dest, src1, src2, offset, label)
├── Parser.cs                 # Text instruction parser
├── ReservationStation.cs     # RS logic: issue, execute, CDB monitoring, writeback
├── ReorderBuffer.cs          # ROB: in-order commit queue (size 64)
├── RegisterFile.cs           # Register file with busy bits and ROB tags (r0–r7)
├── CommonDataBus.cs          # CDB: broadcasts results to waiting reservation stations
├── Memory.cs                 # 65536-entry integer memory
├── Logger.cs                 # Thread-safe log output to UI TextBox
└── TomasuloSimulator2.sln    # Visual Studio solution file

---

## How to Run

1. Open `TomasuloSimulator2.sln` in **Visual Studio**
2. Build the solution (`.NET Framework 4.7.2`)
3. Run the project

### Using the Simulator

1. Click **Load Program** to open an assembly `.txt` file
2. Click **Initialize** to set up the simulator
3. Click **Step** to advance one cycle at a time, or **Run All** to complete the simulation
4. Use **View Memory** to inspect a memory address range
5. Click **Reset** to clear and start over

### Input File Format
Comments start with
ADD r1, r2, r3
LOAD r4, 8(r1)
BEQ r1, r2, 2
STORE r4, 0(r5)
CALL 10
RET

---

## Requirements

- Visual Studio 2019 or later
- .NET Framework 4.7.2
- Windows (WinForms)
