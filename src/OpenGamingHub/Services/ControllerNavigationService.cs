using OpenGamingHub.Models;

namespace OpenGamingHub.Services;

public enum ControllerCommand
{
    Up,
    Down,
    Left,
    Right,
    Confirm,
    Back,
    PreviousSection,
    NextSection
}

public sealed class ControllerNavigationService
{
    private readonly GamepadInputService _input;

    private GamepadButtons _previousButtons;

private bool _leftStickUp;
    private bool _leftStickDown;
    private bool _leftStickLeft;
    private bool _leftStickRight;

private const short StickThreshold = 16000;
    private const short ScrollDeadzone = 6000;

// -1 = nach unten scrollen, +1 = nach oben scrollen
    public double RightStickScroll { get; private set; }

    public event Action<ControllerCommand>? CommandReceived;

public ControllerNavigationService(GamepadInputService input)
    {
        _input = input;
        _input.StateChanged += OnStateChanged;
    }

private void OnStateChanged(GamepadState? state)
    {
        if (state is null)
        {
            _previousButtons = 0;

_leftStickUp = false;
            _leftStickDown = false;
            _leftStickLeft = false;
            _leftStickRight = false;

RightStickScroll = 0;
            return;
        }

        var buttons = state.Buttons;

// Steuerkreuz: Elementnavigation
        CheckButton(buttons, GamepadButtons.DPadUp, ControllerCommand.Up);
        CheckButton(buttons, GamepadButtons.DPadDown, ControllerCommand.Down);
        CheckButton(buttons, GamepadButtons.DPadLeft, ControllerCommand.Left);
        CheckButton(buttons, GamepadButtons.DPadRight, ControllerCommand.Right);

// A und B
        CheckButton(buttons, GamepadButtons.A, ControllerCommand.Confirm);
        CheckButton(buttons, GamepadButtons.B, ControllerCommand.Back);

// LB und RB: Tabnavigation
        CheckButton(buttons, GamepadButtons.LeftShoulder,
            ControllerCommand.PreviousSection);

CheckButton(buttons, GamepadButtons.RightShoulder,
            ControllerCommand.NextSection);

// Linker Stick: Elementnavigation
        CheckStick(state.LeftThumbY > StickThreshold,
            ref _leftStickUp, ControllerCommand.Up);

CheckStick(state.LeftThumbY < -StickThreshold,
            ref _leftStickDown, ControllerCommand.Down);

CheckStick(state.LeftThumbX < -StickThreshold,
            ref _leftStickLeft, ControllerCommand.Left);

CheckStick(state.LeftThumbX > StickThreshold,
            ref _leftStickRight, ControllerCommand.Right);

// Rechter Stick: kontinuierliche Scrollsteuerung
        RightStickScroll = NormalizeScroll(state.RightThumbY);

_previousButtons = buttons;
    }

private static double NormalizeScroll(short value)
    {
        int absoluteValue = Math.Abs((int)value);

if (absoluteValue <= ScrollDeadzone)
            return 0;

double normalized =
            (absoluteValue - ScrollDeadzone) /
            (double)(short.MaxValue - ScrollDeadzone);

        normalized = Math.Clamp(normalized, 0, 1);

return Math.Sign(value) * normalized;
    }

private void CheckButton(
        GamepadButtons current,
        GamepadButtons button,
        ControllerCommand command)
    {
        bool pressed = (current & button) != 0;
        bool previouslyPressed = (_previousButtons & button) != 0;

if (pressed && !previouslyPressed)
            CommandReceived?.Invoke(command);
    }

private void CheckStick(
        bool pressed,
        ref bool previousState,
        ControllerCommand command)
    {
        if (pressed && !previousState)
            CommandReceived?.Invoke(command);

        previousState = pressed;
    }
}