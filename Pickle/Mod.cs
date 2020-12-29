using System;
using System.Xml.Linq;
using System.Collections.Generic;

namespace Pickle
{
    public interface Mod
    {
        void Initialize();

        void PostInitialize();
    }
}
