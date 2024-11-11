using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public static class GetMachineID
    {

        public static string AndroidID;

        public static string GetAndroidID()
        {
            return AndroidID;
        }

        public static string GetMachineGuid()
        {
            try
            {
                string location = @"SOFTWARE\Microsoft\Cryptography";
                string name = "MachineGuid";

                using (RegistryKey localMachineX64View = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    using (RegistryKey rk = localMachineX64View.OpenSubKey(location))
                    {
                        object machineGuid = rk.GetValue(name);
                        return machineGuid.ToString();
                    }
                }
            }
            catch
            {
                return Guid.NewGuid().ToString();
            }
        }
    }
}
