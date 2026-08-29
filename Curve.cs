namespace PCP
{
	class Curve
	{
		public static double Linear(double start, double end, double t) => start + (end - start) * t;
		public static double LinearInverse(double start, double end, double t) => (t - start) / (end - start);
		public static double CubicBezier(double c1, double c2, double t)
		{
			// const double c0 = 0, c3 = 1;
			// return Math.Pow(1 - t, 3) * c0 + 3 * Math.Pow(1 - t, 2) * t * c1 + 3 * (1 - t) * Math.Pow(t, 2) * c2 + Math.Pow(t, 3) * c3;

			return 3 * Math.Pow(1 - t, 2) * t * c1 + 3 * (1 - t) * Math.Pow(t, 2) * c2 + Math.Pow(t, 3);
		}
	}
}
