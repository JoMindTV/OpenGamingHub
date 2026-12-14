// Only the UI logging endpoint is substituted. Persistence/serialization code
// and the tests are linked unchanged from the application and Windows suite.
namespace DS4Windows;
internal static class AppLogger
{
    internal static void LogToGui(string message, bool warning) =>
        System.Diagnostics.Trace.WriteLine(message);
}
