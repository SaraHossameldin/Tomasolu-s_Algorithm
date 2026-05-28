using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TomasuloSimulator2
{
    public static class Logger
    {
        private static TextBox _logBox;

        public static void Initialize(TextBox textBox)
        {
            _logBox = textBox;
        }

        public static void Log(string message)
        {
            if (_logBox == null) return;

            // Ensure UI-thread safe update
            if (_logBox.InvokeRequired)
            {
                _logBox.Invoke(new Action(() => Write(message)));
            }
            else
            {
                Write(message);
            }
        }

        private static void Write(string message)
        {
            _logBox.AppendText($"{DateTime.Now:HH:mm:ss} - {message}\r\n");
        }
    }

}
