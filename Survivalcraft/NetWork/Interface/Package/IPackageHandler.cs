using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public interface IPackageHandler
    {
        byte ID { get; }
        void Handle(IPackage package,Client From);
    }
}
