using System.Collections.Generic;
using System.Windows.Forms;

namespace GoatHunting.Core
{
    /// <summary>
    /// Holds the current keyboard state. The form simply forwards KeyDown/KeyUp here, and
    /// the game logic polls it during the update loop. This decouples input from rendering
    /// (Single Responsibility) and fixes the original behaviour where movement was tied to a
    /// tangle of bool fields (goLeft, goRight, ...) living on the form.
    /// </summary>
    public sealed class InputState
    {
        private readonly HashSet<Keys> _down = new HashSet<Keys>();

        public void Press(Keys key) => _down.Add(key);
        public void Release(Keys key) => _down.Remove(key);
        public void Clear() => _down.Clear();

        public bool IsDown(Keys key) => _down.Contains(key);

        public bool Left => _down.Contains(Keys.Left) || _down.Contains(Keys.A);
        public bool Right => _down.Contains(Keys.Right) || _down.Contains(Keys.D);
        public bool Up => _down.Contains(Keys.Up) || _down.Contains(Keys.W);
        public bool Down => _down.Contains(Keys.Down) || _down.Contains(Keys.S);

        public bool AnyMovement => Left || Right || Up || Down;
    }
}
