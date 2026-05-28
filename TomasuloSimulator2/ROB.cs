using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TomasuloSimulator2
{
    public class ROBEntry
    {
        public int number;
        public int value;
        public bool ready;
        public bool finished;
        public ROBEntry(int number)
        {
            this.number = number;
            this.value = 0;
            this.ready = true;
            this.finished = false;  
        }
    }
    public class ROB
    {
        public List<ROBEntry> entries;

        public int tail;

        public ROB(int size = 8)
        {
            tail = 0;
            entries = new List<ROBEntry>();
            for (int i = 0; i < size; i++)
                entries.Add(new ROBEntry(i));
        }

        public void store(int i, int valuex) 
        {
            entries[i].value = valuex;
            entries[i].finished = true;
        }

        public void consume(int i)
        {
            if (i != tail)
                return;
            entries[i].ready = true;
            tail += 1;
            tail = tail % entries.Count;
        }

        public int reserve()
        {
            for (int i = tail; i < entries.Count; i++)
            {
                if (entries[i].ready)
                {
                    entries[i].ready = false;
                    entries[i].finished = false;
                    return i;
                }
            }
            return -1;
        }

        public bool isFull()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].ready)
                    return false;
            }
            return true;
        }
    }
}
