using System;
using Avalonia;
using Avalonia.Controls;

namespace Toolkit
{
    /// <summary>Two columns of the same width. The two items of a row have the same height.</summary>
    public class TwoColumns : Panel
    {
        protected override Size MeasureOverride(Size s)
        {
            var width = double.IsInfinity(s.Width) ? 800 : s.Width; double height = 0;
            for (var i = 0; i < Children.Count; i += 2) height += Row(i, width, true);
            return new Size(width, height);
        }
        double Row(int i, double width, bool measure)
        {
            var h = 0.0;
            for (var k = i; k < Math.Min(i + 2, Children.Count); k++) { if (measure) Children[k].Measure(new Size(width / 2, double.PositiveInfinity)); h = Math.Max(h, Children[k].DesiredSize.Height); }
            return h;
        }
        protected override Size ArrangeOverride(Size s)
        {
            var y = 0.0;
            for (var i = 0; i < Children.Count; i += 2)
            {
                var h = Row(i, s.Width, false);
                for (var k = i; k < Math.Min(i + 2, Children.Count); k++) Children[k].Arrange(new Rect((k - i) * s.Width / 2, y, s.Width / 2, h));
                y += h;
            }
            return s;
        }
    }
}
