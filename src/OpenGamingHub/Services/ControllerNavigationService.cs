
using System;
using System.Diagnostics;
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

    private bool _upHeld;
    private bool _downHeld;
    private bool _leftHeld;
    private bool _rightHeld;

    private long _upNextRepeat;
    private long _downNextRepeat;
    private long _leftNextRepeat;
    private long _rightNextRepeat;

    private const short StickThreshold = 16000;
    private const short ScrollDeadzone = 6000;

    private const int InitialRepeatDelayMs = 350;
    private const int RepeatIntervalMs = 120;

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

            ResetNavigation();

            RightStickScroll = 0;
            return;
        }

        var buttons = state.Buttons;

        // D-Pad und linker Stick gemeinsam auswerten
        // Dadurch wird bei gleichzeitigem Drücken nur einmal navigiert.

        bool upPressed =
            (buttons & GamepadButtons.DPadUp) != 0 ||
            state.LeftThumbY > StickThreshold;

        bool downPressed =
            (buttons & GamepadButtons.DPadDown) != 0 ||
            state.LeftThumbY < -StickThreshold;

        bool leftPressed =
            (buttons & GamepadButtons.DPadLeft) != 0 ||
            state.LeftThumbX < -StickThreshold;

        bool rightPressed =
            (buttons & GamepadButtons.DPadRight) != 0 ||
            state.LeftThumbX > StickThreshold;

        // Navigation mit Wiederholung
        ProcessDirection(
            upPressed,
            ref _upHeld,
            ref _upNextRepeat,
            ControllerCommand.Up);

        ProcessDirection(
            downPressed,
            ref _downHeld,
            ref _downNextRepeat,
            ControllerCommand.Down);

        ProcessDirection(
            leftPressed,
            ref _leftHeld,
            ref _leftNextRepeat,
            ControllerCommand.Left);

        ProcessDirection(
            rightPressed,
            ref _rightHeld,
            ref _rightNextRepeat,
            ControllerCommand.Right);

        // A und B
        CheckButton(buttons, GamepadButtons.A, ControllerCommand.Confirm);
        CheckButton(buttons, GamepadButtons.B, ControllerCommand.Back);

        // LB und RB: Tabnavigation
        CheckButton(
            buttons,
            GamepadButtons.LeftShoulder,
            ControllerCommand.PreviousSection);

        CheckButton(
            buttons,
            GamepadButtons.RightShoulder,
            ControllerCommand.NextSection);

        // Rechter Stick: kontinuierliche Scrollsteuerung
        RightStickScroll = NormalizeScroll(state.RightThumbY);

        _previousButtons = buttons;
    }

    private void ProcessDirection(
        bool pressed,
        ref bool wasPressed,
        ref long nextRepeat,
        ControllerCommand command)
    {
        long now = Stopwatch.GetTimestamp();

        if (!pressed)
        {
            wasPressed = false;
            nextRepeat = 0;
            return;
        }

        // Erste Betätigung: sofort navigieren
        if (!wasPressed)
        {
            wasPressed = true;

            CommandReceived?.Invoke(command);

            nextRepeat = now +
                (long)(InitialRepeatDelayMs *
                Stopwatch.Frequency / 1000.0);

            return;
        }

        // Taste wird gehalten: automatisch wiederholen
        if (now >= nextRepeat)
        {
            CommandReceived?.Invoke(command);

            nextRepeat = now +
                (long)(RepeatIntervalMs *
                Stopwatch.Frequency / 1000.0);
        }
    }

    private void ResetNavigation()
    {
        _upHeld = false;
        _downHeld = false;
        _leftHeld = false;
        _rightHeld = false;

        _upNextRepeat = 0;
        _downNextRepeat = 0;
        _leftNextRepeat = 0;
        _rightNextRepeat = 0;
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
}
