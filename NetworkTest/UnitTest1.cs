using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

using Engine;
using Game.NetWork;

namespace NetworkTest
{
    [TestClass]
    public class UnitTest1
    {
        [TestMethod]
        public void GenerationListTest()
        {
            Assert.IsTrue(GenerationList<Vector3>.IsGreaterThan(15, 13));
        }
    }
}
