using System.Drawing;
using System.Windows.Forms;

namespace GoatHunting.UI
{
    /// <summary>
    /// A double-buffered control that the game and menus paint onto. Enabling
    /// <see cref="ControlStyles.OptimizedDoubleBuffer"/> + <see cref="ControlStyles.UserPaint"/>
    /// eliminates the flicker the original game suffered from (it added/removed dozens of
    /// PictureBox controls every frame). The host wires up the actual paint logic via the
    /// <see cref="Paint"/> event.
    /// </summary>
    public sealed class GameSurface : Control
    {
        public GameSurface()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            TabStop = false;
            BackColor = Color.Black;
        }
    }
}
