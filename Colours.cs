using Wacton.Unicolour;

namespace PCP
{
	public class ColorGradient : LinearInterpolator<Unicolour>
	{
		public ColorGradient(Func<double, double>? curve = null, params (double percentage, Unicolour color)[] points)
			: base((a, b, t) => a.Mix(b, ColourSpace.Hsl, curve?.Invoke((double)t) ?? (double)t), points)
		{
		}
	}
}
