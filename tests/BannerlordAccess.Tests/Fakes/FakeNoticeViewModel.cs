namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Mirrors the shape of FullScreenNoticeVM: text properties + a parameterless close method, no list.</summary>
    public sealed class FakeNoticeViewModel
    {
        public string NoticeContentText { get; set; } = "We have released the War Sails Expansion Pack.";

        public int CloseCalls { get; private set; }

        public void ExecuteCloseNotice()
        {
            CloseCalls++;
        }
    }
}
