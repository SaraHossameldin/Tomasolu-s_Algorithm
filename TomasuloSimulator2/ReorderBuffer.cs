using System;
using System.Collections.Generic;

namespace TomasuloSimulator2
{
    public class ROBEntry
    {
        public int Id;
        public string Type;        // opcode type e.g. "ADD","LOAD","BEQ",...
        public string DestReg;     // destination register name (may be "")
        public int? Value;         // result value (when ready)
        public bool Ready;         // true once value is produced
        public Instruction Instr;  // instruction
        public int PredictedPC;    // predicted pc for branches
        public int ActualPC;       // actual target pc (for branches)

        public ROBEntry(int id, string type, string destReg, Instruction instr)
        {
            Id = id;
            Type = type;
            DestReg = destReg;
            Instr = instr;
            Value = null;
            Ready = false;
            PredictedPC = -1;
            ActualPC = -1;
        }

        public override string ToString()
        {
            return $"ROB#{Id} {Type} dest={DestReg} ready={Ready} val={Value}";
        }
    }

    public class ReorderBuffer
    {
        private LinkedList<ROBEntry> queue = new LinkedList<ROBEntry>();
        private int nextId = 1;
        private int maxSize = 64;

        public int Count => queue.Count;

        public bool IsFull()
        {
            return queue.Count >= maxSize;
        }

        public ROBEntry Add(string type, string destReg, Instruction instr)
        {
            var e = new ROBEntry(nextId++, type, destReg, instr);
            queue.AddLast(e);
            return e;
        }

        public ROBEntry Peek()
        {
            return queue.Count > 0 ? queue.First.Value : null;
        }

        public ROBEntry Pop()
        {
            if (queue.Count == 0) return null;
            var first = queue.First.Value;
            queue.RemoveFirst();
            return first;
        }

        public void Flush()
        {
            queue.Clear();
        }

        public ROBEntry FindById(int id)
        {
            foreach (var e in queue)
                if (e.Id == id) return e;
            return null;
        }

        public IEnumerable<ROBEntry> AllEntries()
        {
            foreach (var e in queue) yield return e;
        }
    }
}
