using OpenRGB.NET;
using PCP.Rainbow;
using Wacton.Unicolour;

namespace PCP.Layout
{
	public interface ILayout
	{
		public int Count { get; }
		public ICommand[] Command(IEnumerable<Unicolour> colors);
	}

	public class Linear(IRegion region, bool reverse = false) : ILayout
	{
		public int Count => region.Count;
		public ICommand[] Command(IEnumerable<Unicolour> colors)
		{
			var colours = colors.ToArray();
			return reverse ? region[..^colours.Length].Command(colours.Reverse()) : region.Command(colours);
		}
	}

	public class Circle(IRegion region, decimal[] LedAngle) : ILayout
	{
		public readonly (int LedIndex, decimal Angle)[] LedAngle = [.. LedAngle.Index().OrderBy(i => i.Item)];

		public int Count => LedAngle.Length;

		public int[] Nearby(decimal Angle, decimal Width)
		{
			return [.. LedAngle.Select(la => (la.LedIndex, Diff: AngleBetween(Angle, la.Angle)))
				.Where(la => la.Diff <= Width / 2)
				.Select(la => la.LedIndex)];
		}

		public int Nearest(decimal Angle)
		{
			return LedAngle.MinBy(la => AngleBetween(Angle, la.Angle)).LedIndex;
		}

		protected decimal AngleBetween(decimal Angle1, decimal Angle2)
		{
			decimal diff = (Angle2 - Angle1) % 360;
			if (diff < 0) diff += 360;
			return diff;
		}

		public ICommand[] Command(IEnumerable<Unicolour> colors)
		{
			Unicolour[] arrangement = [.. Enumerable.Repeat(new Unicolour(ColourSpace.Rgb, 0, 0, 0, 0), Count)];
			for (int i = 0; i < Count; i++)
			{
				arrangement[LedAngle[i].LedIndex] = colors.ElementAt(i);
			}
			return region.Command(arrangement);
		}
	}
}
