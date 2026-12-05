using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Sms.MonoGame;

internal sealed class ControllerInput(int? joystick1, int? joystick2)
{
    private bool _pauseDown;

    public void Apply(MasterSystem machine, KeyboardState keys)
    {
        var first = ReadController(PlayerIndex.One, joystick1);
        var second = ReadController(PlayerIndex.Two, joystick2);
        first = first with
        {
            Up = first.Up || keys.IsKeyDown(Keys.W),
            Down = first.Down || keys.IsKeyDown(Keys.S),
            Left = first.Left || keys.IsKeyDown(Keys.A),
            Right = first.Right || keys.IsKeyDown(Keys.D),
            Button1 = first.Button1 || keys.IsKeyDown(Keys.J),
            Button2 = first.Button2 || keys.IsKeyDown(Keys.K),
            Pause = first.Pause || keys.IsKeyDown(Keys.Enter)
        };
        second = second with
        {
            Up = second.Up || keys.IsKeyDown(Keys.Up),
            Down = second.Down || keys.IsKeyDown(Keys.Down),
            Left = second.Left || keys.IsKeyDown(Keys.Left),
            Right = second.Right || keys.IsKeyDown(Keys.Right),
            Button1 = second.Button1 || keys.IsKeyDown(Keys.NumPad1),
            Button2 = second.Button2 || keys.IsKeyDown(Keys.NumPad2)
        };
        var ports = Encode(first, second, keys.IsKeyDown(Keys.R));
        machine.Joypads.PortA = ports.A;
        machine.Joypads.PortB = ports.B;
        var pause = first.Pause || second.Pause;
        if (pause && !_pauseDown)
        {
            machine.PressPause();
        }

        _pauseDown = pause;
    }

    public void Release(MasterSystem? machine)
    {
        if (machine is not null)
        {
            machine.Joypads.PortA = machine.Joypads.PortB = 0xFF;
        }

        _pauseDown = false;
    }

    public void SynchronizePause(KeyboardState keys) => _pauseDown = keys.IsKeyDown(Keys.Enter) ||
        ReadController(PlayerIndex.One, joystick1).Pause || ReadController(PlayerIndex.Two, joystick2).Pause;

    internal static (byte A, byte B) Encode(ButtonsState first, ButtonsState second, bool reset)
    {
        var a = 0xFF;
        var b = 0xFF;
        if (first.Up)
        {
            a &= ~1;
        }

        if (first.Down)
        {
            a &= ~2;
        }

        if (first.Left)
        {
            a &= ~4;
        }

        if (first.Right)
        {
            a &= ~8;
        }

        if (first.Button1)
        {
            a &= ~16;
        }

        if (first.Button2)
        {
            a &= ~32;
        }

        if (second.Up)
        {
            a &= ~64;
        }

        if (second.Down)
        {
            a &= ~128;
        }

        if (second.Left)
        {
            b &= ~1;
        }

        if (second.Right)
        {
            b &= ~2;
        }

        if (second.Button1)
        {
            b &= ~4;
        }

        if (second.Button2)
        {
            b &= ~8;
        }

        if (reset)
        {
            b &= ~16;
        }

        return ((byte)a, (byte)b);
    }

    private static ButtonsState ReadController(PlayerIndex player, int? rawIndex)
    {
        if (rawIndex is { } index)
        {
            if (!Joystick.IsSupported || index > Joystick.LastConnectedIndex)
            {
                return default;
            }

            var joystick = Joystick.GetState(index);
            if (!joystick.IsConnected)
            {
                return default;
            }

            var hat = joystick.Hats.Length > 0 ? joystick.Hats[0] : default;
            var x = joystick.Axes.Length > 0 ? joystick.Axes[0] : 0;
            var y = joystick.Axes.Length > 1 ? joystick.Axes[1] : 0;
            return new ButtonsState(
                hat.Up == ButtonState.Pressed || y < -12000,
                hat.Down == ButtonState.Pressed || y > 12000,
                hat.Left == ButtonState.Pressed || x < -12000,
                hat.Right == ButtonState.Pressed || x > 12000,
                joystick.Buttons.Length > 0 && joystick.Buttons[0] == ButtonState.Pressed,
                joystick.Buttons.Length > 1 && joystick.Buttons[1] == ButtonState.Pressed,
                joystick.Buttons.Length > 7 && joystick.Buttons[7] == ButtonState.Pressed);
        }

        var state = GamePad.GetState(player, GamePadDeadZone.IndependentAxes);
        return !state.IsConnected ? default : new ButtonsState(
            state.DPad.Up == ButtonState.Pressed || state.ThumbSticks.Left.Y > 0.4f,
            state.DPad.Down == ButtonState.Pressed || state.ThumbSticks.Left.Y < -0.4f,
            state.DPad.Left == ButtonState.Pressed || state.ThumbSticks.Left.X < -0.4f,
            state.DPad.Right == ButtonState.Pressed || state.ThumbSticks.Left.X > 0.4f,
            state.Buttons.A == ButtonState.Pressed,
            state.Buttons.B == ButtonState.Pressed,
            state.Buttons.Start == ButtonState.Pressed);
    }

    internal readonly record struct ButtonsState(bool Up, bool Down, bool Left, bool Right,
        bool Button1, bool Button2, bool Pause);
}
