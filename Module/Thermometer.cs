
using Wacton.Unicolour;

namespace PCP.Module
{
	public class Thermometer(Layout.Linear layout, Func<decimal?> GetTemperature) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromSeconds(1);
		protected readonly Func<decimal?> GetTemperature = GetTemperature;

		public Packet Update(Frame frame)
		{
			var colors = Effect.Solid(new(ColourSpace.Rgb255, 255, 255, 0), layout.Count);
			decimal? temp = GetTemperature();
			if (temp is decimal t)
			{
				colors = Effect.HighlightPoint(
					colors,
					new(ColourSpace.Rgb255, 255, 0, 0),
					t
				);
			}

			return new Packet(layout.Command(colors));
		}
	}
}
