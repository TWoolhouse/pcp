using OpenRGB.NET.Utils;
using Wacton.Unicolour;

namespace PCP
{
	public class Effect
	{
		public static Unicolour[] HighlightPoint(Unicolour[] colors, Unicolour highlight, decimal t)
		{
			var i = (int)(colors.Length * t);
			colors[i] = highlight;
			return colors;
		}

		public static Unicolour[] Solid(Unicolour color, int count)
		{
			return [.. Enumerable.Repeat(color, count)];
		}

		public static Unicolour[] GradientHue(int count)
		{
			return [.. new Unicolour(ColourSpace.Hsb, 0.0, 1.0, 1.0).Palette(new(ColourSpace.Hsb, 359.9, 1.0, 1.0), ColourSpace.Hsl, count, HueSpan.Longer)];
		}
	}
}
