using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: TestCollectionOrderer("BannerlordAccess.Tests.Repository.ToolsFirst", "BannerlordAccess.Tests")]

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The order in which the classes of a run begin (round 171). By itself xUnit draws it by lot,
    /// and a long class that is drawn late runs on alone at the end, when all the others are done.
    /// The long ones start programs or read the whole repository, and they lie in two folders of
    /// the tests: Repository and PrivacyScan. These go first, and the many short ones fill the
    /// places behind them. Within the two folders, and after them, the lot stays.
    ///
    /// Behind all others come the classes that look at what the run has done. One of them counts
    /// its programs, and what a class that runs after it starts would not be counted.
    /// </summary>
    public sealed class ToolsFirst : ITestCollectionOrderer
    {
        private static readonly string[] Folders = { "BannerlordAccess.Tests.Repository.", "BannerlordAccess.Tests.PrivacyScan." };

        public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> testCollections) =>
            new DefaultTestCollectionOrderer().OrderTestCollections(testCollections).OrderBy(Place);

        /// <summary>A class that names no collection has one of its own, which is called after it. A shared one has a class that defines it.</summary>
        private static int Place(ITestCollection collection)
        {
            string name = collection.CollectionDefinition?.Name ?? collection.DisplayName;
            return name == typeof(CountedLastCollection).FullName ? 2 : Folders.Any(name.Contains) ? 0 : 1;
        }
    }
}
