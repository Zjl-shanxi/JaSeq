using System;
using System.Diagnostics;

namespace JaSeq.DataHelper
{
    public partial class DataClient
    {

        public string GetDevID()
        {
            if (OperatingSystem.IsBrowser())
            {
                return DataJsInterop.Get_DevID();
            }
            else
            {
                return "Sensor-DevID";
            }
        }

        public string GetProcessName()
        {
            if (OperatingSystem.IsBrowser())
            {
                return DataJsInterop.Get_DevID();
            }
            return Process.GetCurrentProcess().MainModule?.ModuleName ?? "Sensor";
        }
        public string GetProjectCode()
        {
            return "RD-Test";
        }
    }
}
