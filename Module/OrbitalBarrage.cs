
using PCP.Rainbow;
using PCP.Rainbow.Region;
using Wacton.Unicolour;

namespace PCP.Module
{
	public class OrbitalBarrage(Layout.Circle layout, Func<TimeSpan> fire_rate, Func<OrbitalBarrage.ExpolosionLifetime> explosion_lifetime, Unicolour colour_explosion, Unicolour colour_flame) : IModule
	{
		public record ExpolosionLifetime(TimeSpan Attack, TimeSpan Hold, TimeSpan Decay)
		{
			public TimeSpan Total = Attack + Hold + Decay;
		}

		public TimeSpan PollRate => DateTime.Now - NextFire;
		protected DateTime NextFire = DateTime.Now;

		public Packet Update(Frame frame)
		{
			IModule[]? create = null;
			if (frame.Now >= NextFire)
			{
				NextFire += fire_rate();

				if (Random.Shared.NextDouble() < 0.1)
				{
					create = [new OBELarge(layout, frame.Now, explosion_lifetime(), colour_explosion, colour_flame)];
					Console.WriteLine($"Orbital Barrage fired at all angles");
				}
				else
				{
					double angle = Random.Shared.Next(0, 360);
					double angle_width = 120;
					create = [new OBESmall(layout, angle, angle_width, frame.Now, explosion_lifetime(), colour_explosion, colour_flame)];
					Console.WriteLine($"Orbital Barrage fired at angle {angle}");
				}


			}

			return new Packet(layout.Command(Effect.Solid(new Unicolour(ColourSpace.Rgb255, 0, 0, 0, 0), layout.Count)), Create: create);
		}
	}

	class OrbitalBarrageExplosion(IRegion region, DateTime created, OrbitalBarrage.ExpolosionLifetime lifetime, Unicolour colour_explosion, Unicolour colour_flame) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(1000 / 60);

		ColorGradient gradient = new(
			null,
			(0.0, new(ColourSpace.RgbLinear, colour_explosion.RgbLinear.Tuple, 0)),
			(lifetime.Attack.TotalMilliseconds, colour_explosion),
			((lifetime.Attack + lifetime.Hold).TotalMilliseconds, colour_flame),
			((double)lifetime.Total.TotalMilliseconds, new(ColourSpace.RgbLinear, colour_flame.RgbLinear.Tuple, 0))
		);

		public Packet Update(Frame frame)
		{
			var lifespan = frame.Now - created;
			if (lifespan >= lifetime.Total)
			{
				Console.WriteLine("Orbital Barrage explosion ended");
				return new Packet([], Destroy: true);
			}

			var colour = gradient.Interpolate((double)lifespan.TotalMilliseconds);
			var colours = Effect.Solid(colour, region.Count);

			return new Packet(region.Command(colours));
		}

	}

	class OBESmall(Layout.Circle layout, double angle, double angle_width, DateTime created, OrbitalBarrage.ExpolosionLifetime lifetime, Unicolour colour_explosion, Unicolour colour_flame)
		: OrbitalBarrageExplosion(new Composite([.. layout.Nearby(angle, angle_width).DefaultIfEmpty(layout.Nearest(angle)).Select(x => layout.region[x])]), created, lifetime, colour_explosion, colour_flame)
	{ }
	class OBELarge(Layout.Circle layout, DateTime created, OrbitalBarrage.ExpolosionLifetime lifetime, Unicolour colour_explosion, Unicolour colour_flame)
		: OrbitalBarrageExplosion(layout.region, created, lifetime, colour_explosion, colour_flame)
	{ }
}
