using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class MaterialSlotHistoryTests
    {
        [Fact]
        public void PreviousOwner_MatchesRendererAndSlotAndRequiresBackup()
        {
            var history = new MaterialSlotHistory();
            history.Record(10, 0, 100);
            history.CompleteScan();
            Assert.True(history.TryGetPredecessor(10, 0, 200, id => id == 100, out var previous));
            Assert.Equal(100, previous);
            Assert.False(history.TryGetPredecessor(11, 0, 200, id => true, out _));
            Assert.False(history.TryGetPredecessor(10, 1, 200, id => true, out _));
            Assert.False(history.TryGetPredecessor(10, 0, 100, id => true, out _));
            Assert.False(history.TryGetPredecessor(10, 0, 200, id => false, out _));
        }

        [Fact]
        public void CurrentScan_DoesNotOverwritePreviousAndDropsAbsentSlots()
        {
            var history = new MaterialSlotHistory();
            history.Record(10, 0, 100);
            history.Record(10, 1, 100);
            history.CompleteScan();
            history.Record(10, 0, 200);
            Assert.True(history.TryGetPredecessor(10, 0, 200, id => id == 100, out _));
            history.CompleteScan();
            Assert.True(history.TryGetPredecessor(10, 0, 300, id => id == 200, out _));
            Assert.False(history.TryGetPredecessor(10, 1, 300, id => true, out _));
            history.Clear();
            Assert.False(history.TryGetPredecessor(10, 0, 300, id => true, out _));
        }
    }
}
