using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Nexus.Viiper.Tests;

[TestClass]
public sealed class ServerLaunchTests
{
    [TestMethod]
    public async Task AppLaunchArgumentsBypassWindowsWizardAndStartRealUpstreamServer()
    {
        string? executable = Environment.GetEnvironmentVariable("NEXUS_VIIPER_TEST_BINARY");
        if (string.IsNullOrEmpty(executable)) Assert.Inconclusive("Set NEXUS_VIIPER_TEST_BINARY to the verified upstream test binary.");
        var api = new TcpListener(IPAddress.Loopback, 0); var usb = new TcpListener(IPAddress.Loopback, 0);
        api.Start(); usb.Start();
        int apiPort = ((IPEndPoint)api.LocalEndpoint).Port, usbPort = ((IPEndPoint)usb.LocalEndpoint).Port;
        api.Stop(); usb.Stop();
        string directory = Path.Combine(Path.GetTempPath(), "Nexus launch test " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string config = Path.Combine(directory, "server config.json"); File.WriteAllText(config, "{}");
        var arguments = ServerLaunch.Arguments(config, apiPort, usbPort, autoAttach: false);
        // Upstream cmd/viiper/startup_windows.go tests os.Args[1] before CLI parsing.
        Assert.AreEqual("server", arguments[0], "A leading flag invokes Alia5's GUI wizard on Windows.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
            var deadline = Stopwatch.StartNew(); Exception? last = null; bool ready = false;
            while (deadline.Elapsed < TimeSpan.FromSeconds(8) && !process.HasExited)
            {
                try { ready = Alia5Connection.Probe("nexus-test-key-not-a-user-secret", apiPort).Contains("0.9.0"); if (ready) break; }
                catch (Exception error) { last = error; }
                await Task.Delay(100);
            }
            Assert.IsTrue(ready, "The app's launch arguments did not produce an authenticated server: " + (process.HasExited ? await stderr : last?.ToString()));
            using var connection = new Alia5Connection("dualsense", "nexus-test-key-not-a-user-secret", _ => { }, _ => { }, apiPort);
            connection.Connect();
            Assert.IsTrue(connection.IsConnected);
            process.Kill(); await process.WaitForExitAsync();
            Assert.IsTrue(SpinWait.SpinUntil(() => connection.HasFaulted, TimeSpan.FromSeconds(3)), "Unexpected server exit must retire runtime readiness.");
            Assert.IsFalse(connection.IsConnected);
        }
        finally
        {
            if (process.Id != 0 && !process.HasExited) { process.Kill(); await process.WaitForExitAsync(); }
            Directory.Delete(directory, true);
        }
    }
}
