using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TomasuloSimulator2
{
    public class RegisterFile
    {
        public Dictionary<string, int> regs;
        public Dictionary<string, bool> busy;
        // robTag stores the ROB entry id that will produce the value (if any)
        public Dictionary<string, int?> robTag;

        public RegisterFile()
        {
            regs = new Dictionary<string, int>();
            busy = new Dictionary<string, bool>();
            robTag = new Dictionary<string, int?>();

            for (int i = 0; i < 8; i++)
            {
                string r = $"r{i}";
                regs[r] = 0;
                busy[r] = false;
                robTag[r] = null;
            }

            // r0 read-only 0
            regs["r0"] = 0;
            busy["r0"] = false;
            robTag["r0"] = null;
        }

        // Read the current architected value (not speculative)
        public int Read(string reg)
        {
            if (reg == "r0")
            {
                Logger.Log($"Reading {reg}: value=0, busy=False, robTag=None");
                return 0;
            }

            Logger.Log(
                $"Reading {reg}: value={regs[reg]}, busy={busy[reg]}, robTag={(robTag[reg] != null ? "ROB" + robTag[reg] : "None")}"
            );

            return regs[reg];
        }

        // Called at commit time to update the architected register file
        public void WriteAtCommit(string reg, int value, int? producingRobId)
        {
            if (reg != "r0")
            {
                Logger.Log($"Committing {value} to {reg} (from ROB{producingRobId})");
                regs[reg] = value;
                // Only clear busy/robTag if robTag matches producingRobId
                if (robTag.ContainsKey(reg) && robTag[reg] == producingRobId)
                {
                    busy[reg] = false;
                    robTag[reg] = null;
                }
            }
            else
            {
                Logger.Log("Attempted to commit to r0 (ignored)");
            }
        }

        // Called when issuing an instruction that will write to reg: mark busy & record robTag
        public void MarkDestination(string reg, int robId)
        {
            if (reg != "r0")
            {
                busy[reg] = true;
                robTag[reg] = robId;
                Logger.Log($"Register {reg} now busy, waiting for ROB{robId}");
            }
        }

        // Utility to clear speculative tag (used on flush)
        public void ClearRobTags()
        {
            var keys = new List<string>(robTag.Keys);
            foreach (var r in keys)
            {
                robTag[r] = null;
                busy[r] = false;
            }
        }

        public string GetStatus()
        {
            List<string> status = new List<string>();

            for (int i = 0; i < 8; i++)
            {
                string reg = $"r{i}";

                if (busy[reg])
                    status.Add($"{reg}: busy, waiting for ROB{robTag[reg]}");
                else
                    status.Add($"{reg}: {regs[reg]}");
            }

            return string.Join("\n", status);
        }

        public List<DataGridViewRow> getData(DataGridView dgv)
        {
            var rows = new List<DataGridViewRow>();

            for (int i = 0; i < 8; i++)
            {
                string reg = $"r{i}";
                string value;

                if (busy[reg])
                    value = $"busy, waiting for ROB{robTag[reg]}";
                else
                    value = regs[reg].ToString();

                var row = new DataGridViewRow();
                row.CreateCells(dgv);
                row.Cells[0].Value = reg;
                row.Cells[1].Value = value;

                rows.Add(row);
            }

            return rows;
        }
    }
}
