using Wacton.Unicolour;

namespace PCP
{


	public class ColorGradient : LinearInterpolator<Unicolour>
	{
		public ColorGradient(params (decimal percentage, Unicolour color)[] points)
			: base((a, b, t) => a.Mix(b, ColourSpace.Hsl, (double)t), points)
		{
		}
	}
}
