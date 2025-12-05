
using Wacton.Unicolour;

namespace PCP.Module
{
	public class OrbitalBarrage(Layout.Circle layout) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(250);
		protected DateTime LastFire = DateTime.Now;

		public Packet Update(Frame frame)
		{
			IModule[]? create = null;
			if ((frame.Now - LastFire).TotalSeconds >= 2.0)
			{
				decimal angle = new Random().Next(0, 360);
				create = [new OrbitalBarrageExplosionSmall(layout, angle, frame.Now)];
				LastFire = frame.Now;
				Console.WriteLine($"Orbital Barrage fired at angle {angle}");
			}

			return new Packet(layout.Command(Effect.Solid(new Unicolour(ColourSpace.Rgb255, 255, 255, 0), layout.Count)), Create: create);
		}
	}

	public class OrbitalBarrageExplosionSmall(Layout.Circle layout, decimal angle, DateTime created) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(1000 / 30);
		protected readonly TimeSpan Lifetime = TimeSpan.FromMilliseconds(5000);

		public Packet Update(Frame frame)
		{
			var lifespan = frame.Now - created;
			if (lifespan >= Lifetime)
			{
				Console.WriteLine("Orbital Barrage explosion ended");
				return new Packet([], Destroy: true);
			}

			var colors = Effect.Solid(new(ColourSpace.Rgb255, 0, 0, 0, 0), layout.Count);
			var idx = layout.Nearest(angle);
			colors[idx] = new Unicolour(ColourSpace.Rgb255, 255, 0, 0).Mix(new(ColourSpace.Rgb255, 0, 0, 255), ColourSpace.Hsl, lifespan.TotalMilliseconds / Lifetime.TotalMilliseconds);

			return new Packet(layout.Command(colors));
		}
	}
}
