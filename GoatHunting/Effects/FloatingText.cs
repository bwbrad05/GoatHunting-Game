using System;
using System.Collections.Generic;
using System.Drawing;
using GoatHunting.Core;

namespace GoatHunting.Effects
{
    /// <summary>
    /// Floating "+100", "HEADSHOT!", "COMBO x3" text that rises from a kill and fades out.
    /// Pure visual feedback that makes scoring feel rewarding (Phase 3 / Phase 5).
    /// </summary>
    public sealed class FloatingTextSystem
    {
        private sealed class Item
        {
            public Vec2 Position;
            public float Life;
            public float MaxLife;
            public string Text;
            public Color Color;
            public float Scale;
        }

        private readonly List<Item> _items = new List<Item>();
        private readonly Font _font = new Font("Segoe UI", 14f, FontStyle.Bold);
        private readonly Font _fontBig = new Font("Segoe UI", 18f, FontStyle.Bold);

        public void Add(Vec2 pos, string text, Color color, float scale = 1f, float life = 0.9f)
        {
            _items.Add(new Item
            {
                Position = pos,
                Text = text,
                Color = color,
                Scale = scale,
                Life = life,
                MaxLife = life
            });
        }

        public void Update(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i];
                it.Life -= dt;
                it.Position.Y -= 38f * dt;
                if (it.Life <= 0) _items.RemoveAt(i);
            }
        }

        public void Draw(Graphics g)
        {
            foreach (var it in _items)
            {
                float t = Math.Max(0f, it.Life / it.MaxLife);
                int alpha = (int)(255 * t);
                Font f = it.Scale >= 1.2f ? _fontBig : _font;

                var size = g.MeasureString(it.Text, f);
                float x = it.Position.X - size.Width / 2f;
                float y = it.Position.Y;

                using var shadow = new SolidBrush(Color.FromArgb(alpha / 2, 0, 0, 0));
                using var brush = new SolidBrush(Color.FromArgb(alpha, it.Color));
                g.DrawString(it.Text, f, shadow, x + 1, y + 1);
                g.DrawString(it.Text, f, brush, x, y);
            }
        }

        public void Clear() => _items.Clear();
    }
}
