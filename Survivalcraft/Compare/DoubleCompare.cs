using System.Collections.Generic;

namespace Game
{
    public class DoubleCompare : IComparer<double>
    {
        public int Compare(double x, double y)
        {
            double t = y - x;
            return t > 0 ? 1 : (t == 0 ? 0 : -1);
        }
    }
}
