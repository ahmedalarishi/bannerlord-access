using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The log's line about the runtime the game runs the mod on, with the kind of garbage
    /// collector (round 124). <see cref="RuntimeLine"/> says what the collector's mode is for.
    /// </summary>
    public class RuntimeLineTests
    {
        [Fact]
        public void The_line_names_the_runtime_its_width_and_the_collector()
        {
            Assert.Equal(
                "Runtime: .NET Framework 4.8.10009.0, 64-bit process, workstation garbage collector, latency mode Interactive.",
                RuntimeLine.Describe(".NET Framework 4.8.10009.0", is64Bit: true, serverCollector: false, latencyMode: "Interactive"));
        }

        [Fact]
        public void A_narrow_process_and_the_servers_collector_are_named_as_such()
        {
            Assert.Equal(
                "Runtime: Mono 6.12, 32-bit process, server garbage collector, latency mode Batch.",
                RuntimeLine.Describe("Mono 6.12", is64Bit: false, serverCollector: true, latencyMode: "Batch"));
        }
    }
}
