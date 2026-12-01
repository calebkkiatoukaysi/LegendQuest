// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace LegendQuest.StateManagement;

/// <summary>
/// Keyboard, mouse and gamepads, this frame and last, so a screen can tell a press from a hold.
/// </summary>
/// <remarks>
/// Mostly the advanced input tutorial's InputState, like The Black Box's. Differences: the
/// ScreenManager updates it instead of it being a component, and it handles the mouse too.
/// The Black Box's buttons read Mouse.GetState themselves, so the proof run couldn't stop the real
/// mouse from highlighting them. Now only this class reads devices.
/// </remarks>
public class InputState : IInputState
{
    /// <summary>Max gamepads MonoGame reports.</summary>
    private const int MaxInputs = 4;

    /// <summary>A mouse off the window with nothing held, used while devices are ignored.</summary>
    private static readonly MouseState NoMouse = new(-1, -1, 0,
        ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

    /// <summary>Every gamepad this frame.</summary>
    public readonly GamePadState[] CurrentGamePadStates = new GamePadState[MaxInputs];

    /// <summary>The keyboard this frame.</summary>
    public KeyboardState CurrentKeyboardState;

    /// <summary>The mouse this frame.</summary>
    public MouseState CurrentMouseState;

    private readonly GamePadState[] _priorGamePadStates = new GamePadState[MaxInputs];
    private KeyboardState _priorKeyboardState;
    private MouseState _priorMouseState;

    /// <summary>Whether the first frame has been read yet.</summary>
    private bool _sampled;

    /// <summary>When true, every device reads as untouched and the mouse is off the window unless the proof run placed it.</summary>
    /// <remarks>The proof run sets this so my real mouse and keyboard can't change its pictures.</remarks>
    public bool IgnoreDevices { get; set; }

    /// <summary>Maps the mouse's window position to the canvas the screens draw on. Null leaves it as is.</summary>
    public System.Func<Point, Point> MouseMap { get; set; }

    /// <summary>The fake mouse the proof run uses while real devices are ignored.</summary>
    private MouseState _proofMouse = NoMouse;

    /// <summary>Reads every device and keeps last frame for comparison.</summary>
    public void Update()
    {
        for (int i = 0; i < MaxInputs; i++)
        {
            _priorGamePadStates[i] = CurrentGamePadStates[i];
            CurrentGamePadStates[i] = IgnoreDevices ? default : GamePad.GetState((PlayerIndex)i);
        }

        _priorKeyboardState = CurrentKeyboardState;
        CurrentKeyboardState = IgnoreDevices ? default : Keyboard.GetState();

        _priorMouseState = CurrentMouseState;
        CurrentMouseState = IgnoreDevices ? _proofMouse : OnCanvas(Mouse.GetState());

        // A key already held when the game starts shouldn't count as a new press.
        if (!_sampled)
        {
            _sampled = true;
            _priorKeyboardState = CurrentKeyboardState;
            _priorMouseState = CurrentMouseState;
            for (int i = 0; i < MaxInputs; i++) _priorGamePadStates[i] = CurrentGamePadStates[i];
        }
    }

    /// <summary>The mouse with its position mapped from the window to the canvas.</summary>
    private MouseState OnCanvas(MouseState mouse)
    {
        if (MouseMap is null) return mouse;

        Point at = MouseMap(mouse.Position);
        return new MouseState(at.X, at.Y, mouse.ScrollWheelValue, mouse.LeftButton, mouse.MiddleButton, mouse.RightButton,
            mouse.XButton1, mouse.XButton2, mouse.HorizontalScrollWheelValue);
    }

    /// <summary>Sets the fake mouse for the proof run, since it can't move the real one.</summary>
    /// <remarks>It goes through the same press and release checks as the real mouse, so hover and click get tested properly.</remarks>
    /// <param name="position">Position in screen pixels.</param>
    /// <param name="leftDown">Whether the left button is held.</param>
    internal void ProofMouse(Point position, bool leftDown) =>
        _proofMouse = new MouseState(position.X, position.Y, 0, leftDown ? ButtonState.Pressed : ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

    /// <inheritdoc/>
    public bool IsKeyPressed(Keys key) => CurrentKeyboardState.IsKeyDown(key);

    /// <inheritdoc/>
    public bool IsNewKeyPress(Keys key) =>
        CurrentKeyboardState.IsKeyDown(key) && _priorKeyboardState.IsKeyUp(key);

    /// <inheritdoc/>
    public bool IsButtonPressed(Buttons button, PlayerIndex? controllingPlayer, out PlayerIndex playerIndex)
    {
        if (controllingPlayer.HasValue)
        {
            playerIndex = controllingPlayer.Value;
            return CurrentGamePadStates[(int)playerIndex].IsButtonDown(button);
        }

        return IsButtonPressed(button, PlayerIndex.One, out playerIndex) ||
               IsButtonPressed(button, PlayerIndex.Two, out playerIndex) ||
               IsButtonPressed(button, PlayerIndex.Three, out playerIndex) ||
               IsButtonPressed(button, PlayerIndex.Four, out playerIndex);
    }

    /// <inheritdoc/>
    public bool IsNewButtonPress(Buttons button, PlayerIndex? controllingPlayer, out PlayerIndex playerIndex)
    {
        if (controllingPlayer.HasValue)
        {
            playerIndex = controllingPlayer.Value;
            int i = (int)playerIndex;
            return CurrentGamePadStates[i].IsButtonDown(button) && _priorGamePadStates[i].IsButtonUp(button);
        }

        return IsNewButtonPress(button, PlayerIndex.One, out playerIndex) ||
               IsNewButtonPress(button, PlayerIndex.Two, out playerIndex) ||
               IsNewButtonPress(button, PlayerIndex.Three, out playerIndex) ||
               IsNewButtonPress(button, PlayerIndex.Four, out playerIndex);
    }

    /// <summary>Whether the mouse moved since last frame. Menus only follow the mouse when it moves.</summary>
    public bool MouseMoved =>
        CurrentMouseState.X != _priorMouseState.X || CurrentMouseState.Y != _priorMouseState.Y;

    /// <summary>Mouse position in screen pixels.</summary>
    public Point MousePosition => CurrentMouseState.Position;

    /// <summary>Whether the left button was pressed this frame.</summary>
    public bool IsNewLeftClick =>
        CurrentMouseState.LeftButton == ButtonState.Pressed && _priorMouseState.LeftButton == ButtonState.Released;

    /// <summary>Whether the left button was released this frame.</summary>
    public bool IsLeftReleased =>
        CurrentMouseState.LeftButton == ButtonState.Released && _priorMouseState.LeftButton == ButtonState.Pressed;

    /// <summary>Wheel direction this frame: 1 away from you, -1 toward you, 0 for none.</summary>
    /// <remarks>Only the sign. A touchpad sends small amounts that would never add up to a full notch in one frame.</remarks>
    public int WheelTurn => System.Math.Sign(CurrentMouseState.ScrollWheelValue - _priorMouseState.ScrollWheelValue);
}
