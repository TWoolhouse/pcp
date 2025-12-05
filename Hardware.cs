using LibreHardwareMonitor.Hardware;

namespace PCP
{
	public record FanManifest(string Name, Identifier Id, IFanRPMCurve RPM);

	public class Fan
	{
		public Fan(FanManifest manifest, ISensor sensor)
		{
			this.manifest = manifest;
			this.sensor = sensor;
		}

		internal readonly FanManifest manifest;
		internal readonly ISensor sensor;

		public string Name => manifest.Name;
		public Identifier Id => manifest.Id;

		public uint? CurrentRPM => (uint?)sensor.Value;
		public decimal? CurrentPercent => CurrentRPM.HasValue ? manifest.RPM.Percent(CurrentRPM.Value) : null;

		public static Fan[] FromManifestsAndSensors(FanManifest[] manifests, ISensor[] sensors)
		{
			return [.. manifests.Select(m => (m: m, s: sensors.FirstOrDefault(s => s.Identifier == m.Id))).Where(t => t.s != null).Select(t => new Fan(t.m, t.s!))];
		}
	}

	public interface IFanRPMCurve
	{
		/// <summary>
		/// The percentage of the fans RPM with respect to the maximum RPM.
		/// Between 0.0 and 1.0.
		/// </summary>
		public decimal Percent(uint rpm);
	}

	public class RPMCalibration : IFanRPMCurve
	{
		protected readonly LinearInterpolator<decimal> interpolator;

		public RPMCalibration(params (decimal percentage, uint rpm)[] points)
		{
			interpolator = new LinearInterpolator<decimal>(
				lerp: (a, b, t) => a + t * (b - a),
				points: [.. points.Select(p => ((decimal)p.rpm, p.percentage))]
			);
		}
		public decimal Percent(uint rpm) => interpolator.Interpolate(rpm);
	}

	// public struct RPMCalibration : IFanRPMCurve
	// {

	// 	public RPMCalibration(params (float percentage, uint rpm)[] points)
	// 	{
	// 		if (points.Length < 2) throw new ArgumentException("At least two points are required.", nameof(points));
	// 		for (int i = 1; i < points.Length; i++)
	// 		{
	// 			if (points[i].rpm < points[i - 1].rpm && points[i].percentage <= points[i - 1].percentage)
	// 				throw new ArgumentException("Points must be sorted in ascending order.", nameof(points));
	// 		}
	// 		this.points = points;
	// 	}

	// 	internal readonly (float percentage, uint rpm)[] points;
	// 	public float Percent(uint rpm)
	// 	{
	// 		if (rpm <= points[0].rpm) return points[0].percentage;
	// 		if (rpm >= points[^1].rpm) return points[^1].percentage;

	// 		for (int i = 1; i < points.Length; i++)
	// 		{
	// 			if (rpm < points[i].rpm)
	// 			{
	// 				var (p0, r0) = points[i - 1];
	// 				var (p1, r1) = points[i];
	// 				float t = (float)(rpm - r0) / (r1 - r0);
	// 				return p0 + t * (p1 - p0);
	// 			}
	// 		}

	// 		throw new InvalidOperationException("Unreachable code.");
	// 	}
	// }
}
