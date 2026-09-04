using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>The installed version and id come from the module's own SubModule.xml.</summary>
    public class ModuleManifestTests
    {
        private const string Manifest =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Module>\n\t<Name value=\"Bannerlord Access\"/>\n\t<Id value=\"BannerlordAccess\"/>\n\t<Version value=\"v0.1.0\"/>\n</Module>";

        [Fact]
        public void ReadsVersionAndId()
        {
            Assert.Equal("v0.1.0", ModuleManifest.ReadVersion(Manifest));
            Assert.Equal("BannerlordAccess", ModuleManifest.ReadId(Manifest));
        }

        [Fact]
        public void MissingOrBrokenManifestsReadAsNothing()
        {
            Assert.Null(ModuleManifest.ReadVersion("<Module><Name value=\"x\"/></Module>"));
            Assert.Null(ModuleManifest.ReadVersion("not xml at all <"));
            Assert.Null(ModuleManifest.ReadId(string.Empty));
        }
    }
}
