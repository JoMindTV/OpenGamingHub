using System;
using System.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusHelpCatalogTests
{
    [DataTestMethod][DataRow("first run runtime")][DataRow("double input")][DataRow("FakerInput")][DataRow("Edge resistance")][DataRow("backup reset")]
    public void CriticalTasksCanBeFoundUsingUserTerms(string query)=>Assert.IsTrue(NexusHelpCatalog.All.Any(t=>NexusSettingsSearch.Score(t.Title,"Help",t.Detail,query)>0));
    [TestMethod] public void GuidesHaveUniqueTitlesAndEveryDestinationHasGuidance()
    {
        Assert.AreEqual(NexusHelpCatalog.All.Length,NexusHelpCatalog.All.Select(t=>t.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach(var route in Enum.GetValues<NexusHelpRoute>())Assert.IsTrue(NexusHelpCatalog.All.Any(t=>t.Route==route),route.ToString());
    }
}
