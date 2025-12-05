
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
			var colors = Effect.Solid(new(ColourSpace.Rgb255, 255, 255, 0), layout.Count);


			return new Packet(layout.Command(colors));
		}
	}

	public class RainDrops(ILayout layout, DateTime created) : IModule
	{
		public TimeSpan PollRate => TimeSpan.FromMilliseconds(1000 / 30);
		protected readonly TimeSpan Lifetime = TimeSpan.FromMilliseconds(2000);

		public Packet Update(Frame frame)
		{
			var lifespan = frame.Now - created;
			if (lifespan >= Lifetime)
			{
				Console.WriteLine("Rain drop ended");
				return new Packet([], Create: [], Destroy: true);
			}

			var colors = Effect.Solid(new(ColourSpace.Rgb255, 0, 0, 0, 0), layout.Count);
		}

		// public class RainExplosion(ILayout layout, DateTime created) : IModule
		// {

		// }
	}
