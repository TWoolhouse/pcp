
using PCP.Layout;
using Wacton.Unicolour;

namespace PCP.Module
{
	public class RainBarrage(ILayout layout) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(250);
		protected DateTime LastFire = DateTime.Now;

		public Packet Update(Frame frame)
		{
			IModule[]? create = null;
			if ((frame.Now - LastFire).TotalSeconds >= (Random.Shared.NextDouble() * 10 + 4))
			{
				double angle = new Random().Next(0, 360);
				create = [new RainDrops(layout, frame.Now)];
				LastFire = frame.Now;
				Console.WriteLine($"Rain Barrage fired");
			}

			var colors = Effect.Solid(new(ColourSpace.Rgb255, 0, 0, 0), layout.Count);
			return new Packet(layout.Command(colors), Create: create);
		}
	}

	public class RainDrops(ILayout layout, DateTime created) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(1000 / 60);
		protected readonly TimeSpan Lifetime = TimeSpan.FromMilliseconds(1000);

		public Packet Update(Frame frame)
		{
			var lifespan = frame.Now - created;
			if (lifespan >= Lifetime)
			{
				Console.WriteLine("Rain drop ended");
				return new Packet([], Create: [new RainBlast(layout, frame.Now)], Destroy: true);
			}

			var colors = Effect.Solid(new(ColourSpace.Rgb255, 0, 0, 0, 0), layout.Count);
			var t = lifespan.TotalMilliseconds / Lifetime.TotalMilliseconds;

			var start = (layout.Count * t);
			var window = 2;
			for (var idx = (int)start; idx > 0 && idx > ((int)start - window); idx--)
			{
				var dist = start - idx;
				var brightness = Curve.LinearInverse(window, 0, dist);
				colors[idx] = new Unicolour(ColourSpace.Rgb255, 255, 0, 0, 255 * brightness);
			}

			return new Packet(layout.Command(colors));
		}

		// public class RainExplosion(ILayout layout, DateTime created) : IModule
		// {

		// }
	}

	public class RainBlast(ILayout layout, DateTime created) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(1000 / 60);
		protected readonly TimeSpan Lifetime = TimeSpan.FromMilliseconds(600);

		public Packet Update(Frame frame)
		{
			var lifespan = frame.Now - created;
			if (lifespan >= Lifetime)
			{
				Console.WriteLine("Rain blast ended");
				return new Packet([], Destroy: true);
			}

			var colors = Effect.Solid(new(ColourSpace.Rgb255, 0, 0, 0, 0), layout.Count);
			var t = lifespan.TotalMilliseconds / Lifetime.TotalMilliseconds;

			var height_max = layout.Count / 3;
			var height_curve = (double t) => t < 0.25 ? Curve.LinearInverse(0, 0.25, t) : Curve.LinearInverse(1, 0.25, t);
			var height = height_max * height_curve(t);

			for (var idx = layout.Count - 1; idx > (layout.Count - 1 - height); idx--)
			{
				colors[idx] = new Unicolour(ColourSpace.Rgb255, 255, 0, 0);
			}

			return new Packet(layout.Command(colors));
		}
	}
}
