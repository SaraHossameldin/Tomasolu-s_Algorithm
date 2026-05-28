using System;
using TomasuloSimulator2;

namespace TomasuloSimulator2
{
    public class CommonDataBus
    {
        public bool busy;
        public int? value;
        public string source;
        public string destination_tag;

        public CommonDataBus()
        {
            busy = false;
            value = null;
            source = null;
            destination_tag = null;
        }

        public bool Broadcast(int value, string source, string destinationTag)
        {
            if (!busy)
            {
                Logger.Log(
                    $"CDB Broadcasting: value={value} from {source} to {destinationTag}"
                );

                busy = true;
                this.value = value;
                this.source = source;
                this.destination_tag = destinationTag;
                return true;
            }

            Logger.Log("CDB busy, broadcast failed");
            return false;
        }

        public (int? value, string source, string destinationTag) Read()
        {
            if (busy)
            {
                Logger.Log(
                    $"CDB Read: value={value} from {source} to {destination_tag}"
                );
            }

            return (value, source, destination_tag);
        }

        public bool IsAvailable()
        {
            return !busy;
        }

        public void Clear()
        {
            if (busy)
                Logger.Log("Clearing CDB");

            busy = false;
            value = null;
            source = null;
            destination_tag = null;
        }
    }
}
