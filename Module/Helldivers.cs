using PCP.Layout;
using Wacton.Unicolour;


namespace PCP.Module.Bundle
{
	public class Helldivers : ModuleManager
	{
		public Helldivers(ILayout rain_strips, IEnumerable<Layout.Circle> orbitals) : base([
			..orbitals.Select(o => new Background(o)),

			new RainBarrage(rain_strips),
			..orbitals.Select(o => new OrbitalBarrage(
				o,
				() => TimeSpan.FromSeconds(Random.Shared.NextDouble() * 1.3 + 0.4), // 0.4s to 1.7s
				() => new OrbitalBarrage.ExpolosionLifetime(
					TimeSpan.FromMilliseconds(Random.Shared.NextDouble() * 100 + 250), // 0.25s to 0.35s
					TimeSpan.FromMilliseconds(Random.Shared.NextDouble() * 400 + 600), // 0.6s to 1.0s
					TimeSpan.FromMilliseconds(Random.Shared.NextDouble() * 300 + 500)  // 0.5s to 0.8s
				),
				COLOUR_EXPLOSION,
				COLOUR_FLAME
			)),
		])
		{ }

		public static readonly Unicolour COLOUR_BACKGROUND = new(ColourSpace.Rgb255, 255, 220, 0);
		public static readonly Unicolour COLOUR_EXPLOSION = new(ColourSpace.Rgb255, 255, 0, 0);
		public static readonly Unicolour COLOUR_FLAME = new(ColourSpace.Rgb255, 255, 83, 0);
	}

	class Background(ILayout layout) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(10_000);

		public Packet Update(Frame frame)
		{
			return new Packet(layout.Command(Effect.Solid(Helldivers.COLOUR_BACKGROUND, layout.Count)));
		}
	}
}
