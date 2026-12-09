using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MachineSerialPort.Databases.Tables
{
    public class PackingRunningNumber
    {
        public string PrefixNo { get; set; } = string.Empty;
        public int LatestNo { get; set; }
    }
}
