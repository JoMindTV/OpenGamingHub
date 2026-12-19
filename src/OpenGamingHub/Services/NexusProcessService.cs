
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace OpenGamingHub.Services;

public sealed class NexusProcessService
{
    private const int SW_MINIMIZE = 6;
    private const int MaxRestartAttempts = 2;

    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(
        IntPtr hWnd,
        int nCmdShow);

    private Process? _process;
    private readonly SemaphoreSlim _restartLock = new(1, 1);

    private bool _stopping;
    private int _restartAttempts;

    private string ExecutablePath => Path.GetFullPath(
        Path.Combine(
            Environment.CurrentDirectory,
            "..",
            "..",
            "External",
            "DS4Windows Nexus",
            "DS4Windows.exe"));

    public async Task StartAsync()
    {
        if (_stopping)
            return;

        if (!File.Exists(ExecutablePath))
        {
            Debug.WriteLine($"Nexus nicht gefunden: {ExecutablePath}");
            return;
        }

        await StartOrAttachAsync();
    }

    private async Task StartOrAttachAsync()
    {
        if (_stopping)
            return;

        Process[] existingProcesses =
            Process.GetProcessesByName("DS4Windows");

        if (existingProcesses.Length > 0)
        {
            _process = existingProcesses[0];
            Debug.WriteLine("Vorhandene Nexus-Instanz übernommen.");
        }
        else
        {
            _process = Process.Start(new ProcessStartInfo
            {
                FileName = ExecutablePath,
                WorkingDirectory = Path.GetDirectoryName(ExecutablePath)!,
                UseShellExecute = true
            });
        }

        if (_process == null)
        {
            Debug.WriteLine("Nexus konnte nicht gestartet werden.");
            return;
        }

        _process.EnableRaisingEvents = true;
        _process.Exited += Process_Exited;

        await MinimizeWindowAsync(_process);
    }

    private async Task MinimizeWindowAsync(Process process)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(20);

        while (DateTime.UtcNow < deadline && !_stopping)
        {
            try
            {
                if (process.HasExited)
                    return;

                process.Refresh();

                IntPtr handle = process.MainWindowHandle;

                if (handle != IntPtr.Zero)
                {
                    ShowWindowAsync(handle, SW_MINIMIZE);
                    Debug.WriteLine("Nexus wurde minimiert.");
                    return;
                }
            }
            catch (InvalidOperationException)
            {
                return;
            }

            await Task.Delay(250);
        }

        Debug.WriteLine("Nexus-Fenster wurde nicht gefunden.");
    }

    private async void Process_Exited(object? sender, EventArgs e)
    {
        if (_stopping || sender is not Process exitedProcess)
            return;

        int exitCode;

        try
        {
            exitCode = exitedProcess.ExitCode;
        }
        catch (InvalidOperationException)
        {
            return;
        }

        Debug.WriteLine($"Nexus wurde beendet. Exit-Code: {exitCode}");

        if (exitCode == 0)
        {
            Debug.WriteLine("Nexus wurde regulär beendet. Kein Neustart.");
            return;
        }

        await RestartAfterCrashAsync();
    }

    private async Task RestartAfterCrashAsync()
    {
        await _restartLock.WaitAsync();

        try
        {
            if (_stopping)
                return;

            if (_restartAttempts >= MaxRestartAttempts)
            {
                Debug.WriteLine("Maximale Nexus-Neustartversuche erreicht.");
                return;
            }

            _restartAttempts++;

            Debug.WriteLine(
                $"Nexus-Neustartversuch {_restartAttempts}/{MaxRestartAttempts}.");

            await Task.Delay(3000);

            if (_stopping)
                return;

            await StartOrAttachAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Fehler beim Nexus-Neustart: {ex.Message}");
        }
        finally
        {
            _restartLock.Release();
        }
    }

    public void StopMonitoring()
    {
        _stopping = true;

        if (_process != null)
            _process.Exited -= Process_Exited;

        Debug.WriteLine("Nexus-Überwachung beendet.");
    }
}
