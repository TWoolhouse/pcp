namespace PCP
{
	public class LinearInterpolator<T>
	{
		internal readonly (double percentage, T obj)[] points;
		internal readonly Func<T, T, double, T> lerp;

		public LinearInterpolator(Func<T, T, double, T> lerp, params (double percentage, T obj)[] points)
		{
			this.lerp = lerp;

			if (points.Length < 2) throw new ArgumentException("At least two points are required.", nameof(points));
			for (int i = 1; i < points.Length; i++)
			{
				if (points[i].percentage < points[i - 1].percentage)
					throw new ArgumentException($"Points must be sorted in ascending order. Point {i}={points[i]} is not greater than point {i - 1}={points[i - 1]}.", nameof(points));
			}
			this.points = points;
		}

		public T Interpolate(double t)
		{
			if (t <= points[0].percentage) return points[0].obj;
			if (t >= points[^1].percentage) return points[^1].obj;

			for (int i = 1; i < points.Length; i++)
			{
				if (t < points[i].percentage)
				{
					var span = points[i].percentage - points[i - 1].percentage;
					var local_t = (t - points[i - 1].percentage) / span;
					return lerp(points[i - 1].obj, points[i].obj, local_t);
				}
			}

			throw new InvalidOperationException("Unreachable code.");
		}

		public T Interpolate01(double t)
		{
			return Interpolate(t * (points[^1].percentage - points[0].percentage) + points[0].percentage);
		}

		public List<T> InterpolateMany(int count)
		{
			if (count <= 0) return [];
			if (count == 1) return [Interpolate01(0.5)];

			var list = new List<T>(count);
			for (int i = 0; i < count; i++)
			{
				var t = (double)i / (count - 1);
				list.Add(Interpolate01(t));
			}
			return list;
		}
	}
}
