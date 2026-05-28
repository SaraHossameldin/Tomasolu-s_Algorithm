using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TomasuloSimulator2
{
    public partial class Form1 : Form
    {
        private Simulator _simulator = null;
        
        public Form1()
        {
            InitializeComponent();
            Logger.Initialize(txtLog);
        }

        private void btnLoadProgram_Click(object sender, EventArgs e)
        {
            openFileDialog1.InitialDirectory = @"C:\Users\mahmoud.fayez\Downloads\testcases\testcases";
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string text = File.ReadAllText(openFileDialog1.FileName);
                text = text.Replace("\n", "\r\n");   // convert Unix newlines
                txtProgram.Text = text;

                Logger.Log("Program loaded from " + openFileDialog1.FileName);
            }
        }

        private void btnInitialize_Click(object sender, EventArgs e)
        {
            _simulator = new Simulator();

            _simulator.LoadProgram(txtProgram.Text);

            this.UpdateUI();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            this._simulator = null;


        }

        private void btnStep_Click(object sender, EventArgs e)
        {
            if (this._simulator == null)
            {
                Logger.Log("Error: Simulator not initialized");
                return;
            }
            try
            {
                this._simulator.totalCycle += 1;
                Logger.Log($"\nCurrent Cycle {this._simulator.totalCycle}");

                this._simulator.HandleCommit();
                this._simulator.HandleWriteback();
                this._simulator.HandleExecution();
                this._simulator.IssueInstruction();

                this.UpdateUI();

                if (this._simulator.SimulationComplete())
                    Logger.Log("Simulation complete!");
            }
            catch(Exception ex)
            {
                Logger.Log("Simulator Error: " + ex.Message);
            }
        }

        private void btnRunAll_Click(object sender, EventArgs e)
        {
            if (this._simulator == null)
            {
                Logger.Log("Error: Simulator not initialized");
                return;
            }
            int iMaxCycles = 300; // default max cycles
            while (!_simulator.SimulationComplete() && iMaxCycles>0)
            {
                try
                {
                    this._simulator.totalCycle += 1;
                    Logger.Log($"\nCurrent Cycle {this._simulator.totalCycle}");

                    this._simulator.HandleCommit();
                    this._simulator.HandleWriteback();
                    this._simulator.HandleExecution();
                    this._simulator.IssueInstruction();

                    if (this._simulator.SimulationComplete())
                        Logger.Log("Simulation complete!");
                }
                catch (Exception ex)
                {
                    Logger.Log("Simulator Error: " + ex.Message);
                }
                iMaxCycles--;
            }
            this.UpdateUI();

        }

        private void UpdateUI()
        {
            //clear first
            dgvRegisterFile.Rows.Clear();
            dgvReservationStations.Rows.Clear();
            dgvTime.Rows.Clear();
            

            //no simulator yet skip populating data
            if (this._simulator == null)   
                return;
            
            foreach (var row in this._simulator.registerFile.getData(dgvRegisterFile))
                dgvRegisterFile.Rows.Add(row);


            foreach (var rs in this._simulator.GetAllReservationStations())
            {
                dgvReservationStations.Rows.Add(
                    rs.name,
                    rs.op_type,
                    rs.busy? "Yes" : "No",                       // Busy
                    rs.busy ? rs.opcode: "",                     // Op
                    rs.vj != null ? rs.vj.ToString() : "",        // Vj
                    rs.vk != null ? rs.vk.ToString() : "",        // Vk
                    rs.qj != null ? rs.qj.ToString() : "",        // Qj
                    rs.qk != null ? rs.qk.ToString() : "",        // Qk
                    rs.busy? rs.remaining_cycles.ToString() : "",  // Cycles
                    rs.robId != -1 ? "ROB"+rs.robId.ToString() : ""
                );
            }

            
            foreach (var entry in this._simulator.instructionTiming)
            {
                var instruction = entry.Key;          // The instruction object
                var timing = entry.Value;             // Dictionary or class with timing info

                string issue = timing.Issue?.ToString() ?? "";
                string execute = (timing.ExecStart != null && timing.ExecComplete != null)
                                    ? $"{timing.ExecStart} → {timing.ExecComplete}"
                                    : "";
                string write = timing.Writeback?.ToString() ?? "";
                string commit = timing.Commit?.ToString() ?? ""; // if available //TODO MFAYEZ

                dgvTime.Rows.Add(
                    instruction.ToString(),
                    issue,
                    execute,
                    write,
                    commit
                );
            }

            // Total Cycles
            lbTotalCycles.Text = _simulator.totalCycle.ToString();

            // Instructions Completed
            lbInstructionsCompleted.Text = _simulator.instructionsCompleted.ToString();

            // IPC = Instructions Per Cycle
            if (_simulator.totalCycle > 0)
            {
                double ipc = (double)_simulator.instructionsCompleted/ _simulator.totalCycle;
                lbIPC.Text = ipc.ToString("0.00");
            }
            else
            {
                lbIPC.Text = "0.00";
            }

            // Branch Prediction Accuracy
            if (_simulator.branchesEncountered> 0)
            {
                double accuracy =
                    ((double)(_simulator.branchesEncountered - _simulator.branchMispredictions)
                     / _simulator.branchesEncountered) * 100.0;

                lbBranchPredictionAccuracy.Text = accuracy.ToString("0.00") + "%";
            }
            else
            {
                lbBranchPredictionAccuracy.Text = "N/A";
            }


        }

        private void btnViewMemory_Click(object sender, EventArgs e)
        {
            int iStart = -1;
            int iEnd = -1;
            
            if (!int.TryParse(txtMemStartAdd.Text, out iStart) ||
                !int.TryParse(txtMemEndAdd.Text, out iEnd) ||
                iStart < 0 ||
                iEnd < 0 ||
                iStart >= iEnd)
            {
                MessageBox.Show("Pleas enter valid memory addresses!");
                return;
            }

            // Clear existing rows
            dgvMemory.Rows.Clear();

            // Add memory rows
            for (int addr = iStart; addr <= iEnd; addr++)
            {
                if (addr < this._simulator.memory.mem.Length)
                {
                    int value = this._simulator.memory.mem[addr];

                    string binary = Convert.ToString(value, 2).PadLeft(2, '0');
                    string hex = Convert.ToString(value, 2).PadLeft(16, '0');
                    string ascii = (value >= 32 && value <= 126) ? ((char)value).ToString() : ".";

                    dgvMemory.Rows.Add(
                        addr,      // Address
                        value,     // Value (decimal)
                        binary,    // Binary 16-bit
                        ascii,      // ASCII printable
                        hex
                    );
                }
            }

            Logger.Log($"Displayed memory range: {iStart}-{iEnd}");

        }
    }
}
