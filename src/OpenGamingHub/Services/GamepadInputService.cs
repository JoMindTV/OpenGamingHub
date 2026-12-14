using System.Runtime.InteropServices;
using System.Windows.Threading;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services;

public sealed class GamepadInputService : IDisposable
{
	private readonly DispatcherTimer _timer;
	public event Action<GamepadState?>? StateChanged;
	public GamepadState? CurrentState { get; private set;}
	public GamepadInputService()
	{
		_timer = new DispatcherTimer { 
			Interval = TimeSpan.FromMilliseconds(50)
		};
		_timer.Tick += (_, _) => PollController();
	}
	public void Start()
	{
		_timer.Start();
		PollController();
	}
	public void Stop() {
		_timer.Stop();
		CurrentState = null;
		StateChanged?.Invoke(null);
	}
	private void PollController() {
		uint result = XInputGetState(0, out XInputState nativeState);
		if (result != 0) {
			if(CurrentState is not null) {
				CurrentState = null;
				StateChanged?.Invoke(null);
			}
			return;
		}
		var gamepad = nativeState.Gamepad;
		var newState = new GamepadState(
			(GamepadButtons)gamepad.Buttons,
			gamepad.LeftThumbX,
			gamepad.LeftThumbY,
			gamepad.RightThumbX,
			gamepad.RightThumbY,
			gamepad.LeftTrigger,
			gamepad.RightTrigger
		);
		CurrentState = newState;
		StateChanged?.Invoke(newState);
	}
	public void Dispose() {
		Stop();
	}
	[DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
	private static extern uint XInputGetState(
		uint userIndex, out XInputState state);
	[StructLayout(LayoutKind.Sequential)]
	private struct XInputState
	{
		public uint PacketNumber;
		public XInputGamepad Gamepad;
	}
	[StructLayout(LayoutKind.Sequential)]
	private struct XInputGamepad
	{
		public ushort Buttons;
		public byte LeftTrigger;
		public byte RightTrigger;
		public short LeftThumbX;
		public short LeftThumbY;
		public short RightThumbX;
		public short RightThumbY;
	}
}