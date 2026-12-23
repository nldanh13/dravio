using System;
using System.Collections.Generic;
using System.Threading;
using Dravio.Core.Media;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class BackgroundWriterTests
    {
        [Test]
        public void Runs_in_order_off_the_caller_and_survives_failures()
        {
            var writer = new BackgroundWriter();
            var order = new List<int>();
            int caller = Thread.CurrentThread.ManagedThreadId, worker = caller;
            using var gate = new ManualResetEventSlim(false);
            writer.Enqueue(() => { gate.Wait(); worker = Thread.CurrentThread.ManagedThreadId; lock (order) order.Add(1); });
            writer.Enqueue(() => throw new System.IO.IOException("disk full"));
            writer.Enqueue(() => { lock (order) order.Add(2); });
            // Enqueue returns immediately even while the first write is blocked.
            Assert.IsFalse(writer.Flush(20));
            gate.Set();
            Assert.IsTrue(writer.Flush(5000));
            CollectionAssert.AreEqual(new[] { 1, 2 }, order);
            Assert.AreNotEqual(caller, worker);
            Assert.AreEqual(1, writer.Failures);
            StringAssert.Contains("disk full", writer.LastError);
        }
    }
}
