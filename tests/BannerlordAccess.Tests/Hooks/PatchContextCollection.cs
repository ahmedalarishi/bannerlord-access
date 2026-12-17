using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// The tests that open the patches' one way in to the mod, which is static, run one class
    /// after the other (round 149). Side by side, one closed it while another's patch was at work.
    /// </summary>
    [CollectionDefinition(Name)]
    public sealed class PatchContextCollection
    {
        public const string Name = "the patches' way in";
    }
}
