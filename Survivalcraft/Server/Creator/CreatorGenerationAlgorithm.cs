#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Creator
{
    // 这是创世神里面的算法
    public static class CreatorGenerationAlgorithm
    {
        public static void StartEnd(ref Point3 Start, ref Point3 End)
        {
            if (Start.X < End.X)
            {
                int num = Start.X;
                Start.X = End.X;
                End.X = num;
            }
            if (Start.Y < End.Y)
            {
                int num = Start.Y;
                Start.Y = End.Y;
                End.Y = num;
            }
            if (Start.Z < End.Z)
            {
                int num = Start.Z;
                Start.Z = End.Z;
                End.Z = num;
            }
        }

        /// <summary>
        /// 矩形
        /// </summary>
        /// <param name="Start"></param>
        /// <param name="End"></param>
        /// <param name="type">null为实心，true空心，false框架</param>
        /// <returns></returns>
        public static IEnumerable<Point3> Rectangular(Point3 Start, Point3 End, bool? type = null)
        {
            StartEnd(ref Start, ref End);

            for (int x = 0; x <= Start.X - End.X; x++)
            {
                for (int y = 0; y <= Start.Y - End.Y; y++)
                {
                    for (int z = 0; z <= Start.Z - End.Z; z++)
                    {
                        if (!(type == true && x > 0 && x < Start.X - End.X && y > 0 && y < Start.Y - End.Y && z > 0 && z < Start.Z - End.Z))
                        {
                            if (!(type == false && ((x >= 0 && x <= Start.X - End.X && y > 0 && y < Start.Y - End.Y && z > 0 && z < Start.Z - End.Z) || (y >= 0 && y <= Start.Y - End.Y && x > 0 && x < Start.X - End.X && z > 0 && z < Start.Z - End.Z) || (z >= 0 && z <= Start.Z - End.Z && y > 0 && y < Start.Y - End.Y && x > 0 && x < Start.X - End.X))))
                            {
                                yield return new Point3(End.X + x, End.Y + y, End.Z + z);
                            }
                        }
                    }
                }
            }
        }
    }
}


#endif