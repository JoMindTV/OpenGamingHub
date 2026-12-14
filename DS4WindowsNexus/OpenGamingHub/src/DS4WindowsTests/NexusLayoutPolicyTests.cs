using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusLayoutPolicyTests
{
    [DataTestMethod]
    [DataRow(600,true)]
    [DataRow(879,true)]
    [DataRow(880,false)]
    [DataRow(1200,false)]
    public void CardsStackAtAvailableContentWidth(double width,bool expected)=>Assert.AreEqual(expected,NexusLayoutPolicy.StackFeedbackCards(width));
    [TestMethod]
    public void HighDpiWorkAreaLimitsOversizedDialog()
    {
        // A 1080px work area at 200% offers only 540 WPF units.
        Assert.AreEqual(540d,NexusLayoutPolicy.FitDimension(850,1080d/2));
        Assert.AreEqual(430d,NexusLayoutPolicy.FitDimension(430,1080d/2));
        Assert.AreEqual(540d,NexusLayoutPolicy.FitDimension(double.NaN,540));
    }
}
