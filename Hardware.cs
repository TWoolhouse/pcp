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
		public double? CurrentPercent => CurrentRPM.HasValue ? manifest.RPM.Percent(CurrentRPM.Value) : null;

		public static Fan[] FromManifestsAndSensors(FanManifest[] manifests, ISensor[] sensors)
		{
			return [.. manifests.Select(m => (m, s: sensors.FirstOrDefault(s => s.Identifier == m.Id))).Where(t => t.s != null).Select(t => new Fan(t.m, t.s!))];
		}
	}

	public interface IFanRPMCurve
	{
		/// <summary>
		/// The percentage of the fans RPM with respect to the maximum RPM.
		/// Between 0.0 and 1.0.
		/// </summary>
		public double Percent(uint rpm);
	}

	public class RPMCalibration : IFanRPMCurve
	{
		protected readonly LinearInterpolator<double> interpolator;

		public RPMCalibration(params (double percentage, uint rpm)[] points)
		{
			interpolator = new LinearInterpolator<double>(
				lerp: Curve.Linear,
				points: [.. points.Select(p => ((double)p.rpm, p.percentage))]
			);
		}
		public double Percent(uint rpm) => interpolator.Interpolate(rpm);
	}
}
