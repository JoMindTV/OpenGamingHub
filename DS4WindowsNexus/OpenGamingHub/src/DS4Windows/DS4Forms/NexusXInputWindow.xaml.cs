using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
public partial class NexusXInputWindow : Window
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly Slot[] rows = { new(1), new(2), new(3), new(4) };
    public NexusXInputWindow()
    {
        InitializeComponent(); slots.ItemsSource = rows;
        timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => { timer.Start(); Refresh(); };
        Closed += (_, _) => timer.Stop();
    }
    private void Refresh()
    {
        try
        {
            int connected = 0, errors = 0;
            for (uint i = 0; i < rows.Length; i++)
            {
                uint result = NexusXInput.GetState(i, out var state);
                if (result == NexusXInput.Success) connected++;
                else if (result != NexusXInput.NotConnected) errors++;
                rows[i].Update(result, state.Gamepad);
            }
            statusText.Text = errors > 0 ? $"{connected} connected · {errors} slots could not be read. See the slot status below." :
                connected == 0 ? "No XInput devices detected. For Nexus, start the controller service and choose Xbox 360 output in your profile." :
                $"{connected} XInput device{(connected == 1 ? "" : "s")} connected · live read-only check";
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            timer.Stop(); statusText.Text = "Windows XInput could not be loaded: " + e.Message;
            foreach (var row in rows) row.Unavailable();
        }
    }
    public sealed class Slot : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public string Title { get; }
        public string Status { get; private set; } = "Checking";
        public string Buttons { get; private set; } = "";
        public string Axes { get; private set; } = "";
        internal Slot(int number) => Title = $"XInput slot {number}";
        internal void Unavailable() { Status = "Unavailable"; Buttons = ""; Axes = ""; PropertyChanged?.Invoke(this, new(null)); }
        internal void Update(uint result, NexusXInputGamepad pad)
        {
            string status = result == 0 ? "Connected" : result == NexusXInput.NotConnected ? "Not connected" : $"Read failed ({result})";
            string buttons = result == 0 ? "Buttons: " + NexusXInput.Buttons(pad.Buttons) : "";
            string axes = result == 0 ? $"Left stick  {pad.LeftX}, {pad.LeftY}     Right stick  {pad.RightX}, {pad.RightY}\nTriggers  L {pad.LeftTrigger}/255 · R {pad.RightTrigger}/255" : "";
            if (Status == status && Buttons == buttons && Axes == axes) return;
            Status = status; Buttons = buttons; Axes = axes; PropertyChanged?.Invoke(this, new(null));
        }
    }
}
