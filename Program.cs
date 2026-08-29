using PCP;
using PCP.Rainbow.Query;
using LibreHardwareMonitor.Hardware;
using PCP.Rainbow;
using PCP.Rainbow.Region;

internal class Program
{
	protected static Controller Rainbow = new();
	protected static PCP.Monitor Monitor = new();
	protected static HashSet<IHardware> Hardware = [];

	private static void Main(string[] args)
	{
		Console.WriteLine("Hello, World!");

		var hw_gpu = HardwareGPU();
		var hw_cpu = HardwareCPU();

		ColorGradient gradient = new(
			null,
			(0.0, new(0, 0, 255)),
			(1.0, new(255, 0, 0))
		);
		// DelegateEffect gpu_grad = new(count => new StaticSolid(gradient.Interpolate01(Source.Heat(hw_gpu).Value)).Colors(count));

		var region_ram_sticks = Rainbow.QueryRegions([new Name("Corsair Vengeance", RegionType.Device, Promotion.Children)], RegionType.Zone);
		var region_motherboard = Rainbow.QueryRegions([new Name("TOMAHAWK", RegionType.Device, Promotion.All), new Name("JRAINBOW", RegionType.Zone, Promotion.All)], RegionType.Zone);
		var region_case_fans = Rainbow.QueryRegions([new Name("TOMAHAWK", RegionType.Device, Promotion.All), new Name("JRAINBOW1", RegionType.Zone, Promotion.All)], RegionType.Segment);
		var region_gpu = Rainbow.QueryRegions([new Name("5070", RegionType.Device)]);

		foreach (var region in region_motherboard)
		{
			Console.WriteLine($"Motherboard Region: {region} ({region.Count} LEDs)");
		}
		Rainbow.Commit(region_motherboard.SelectMany(region => region.Command(Effect.GradientHue(region.Count))));

		PCP.Module.Thermometer thermoCPU = new(new PCP.Layout.Linear(region_ram_sticks[0][..^2], reverse: true), () => Source.Heat(hw_cpu));
		PCP.Module.Thermometer thermoGPU = new(new PCP.Layout.Linear(region_ram_sticks[1][..^2], reverse: true), () => Source.Heat(hw_gpu));

		var circles = region_case_fans.Select(r => new PCP.Layout.Circle(r[..8])).ToArray();
		var strips = region_case_fans.Select(r => r[8..]).ToArray();
		var strip = new Composite(strips);

		ModuleManager manager = new();
		manager.Modules.AddRange([
			thermoCPU,
			thermoGPU,
			// new PCP.Module.Test(new PCP.Rainbow.Region.Composite(region_case_fans.Select(r => r[..8]).ToArray())),
		]);
		PCP.Module.Bundle.Helldivers helldivers = new(strip, circles);
		manager.Modules.Add(helldivers);

		{
			Ticker timer = new();
			uint count = 0;
			while (true)
			{
				timer.Wait(manager.PollRate);
				HardwareUpdate();
				// Console.WriteLine($"Tick {count}");
				count++;

				var commands = manager.Tick();
				Rainbow.Commit(commands);
			}
		}
	}


	private static DateTime lastHWUpdate = DateTime.MinValue;
	private static void HardwareUpdate()
	{
		if ((DateTime.Now - lastHWUpdate).TotalSeconds < 1)
		{
			return;
		}

		foreach (var hw in Hardware)
		{
			hw.Update();
		}
		lastHWUpdate = DateTime.Now;
	}

	private static Fan[] HardwareGPU()
	{
		RPMCalibration Calibration = new(
			(0.0, 0),
			(0.3, 1090),
			(0.4, 1505),
			(0.5, 1928),
			(0.6, 2356),
			(0.7, 2778),
			(0.8, 3195),
			(0.9, 3601),
			(1.0, 3750)
		);

		FanManifest[] Manifest = [
			new("GPU Fan 1", new("gpu-nvidia","0","fan","1"), Calibration),
			new("GPU Fan 2", new("gpu-nvidia","0","fan","2"), Calibration),
			new("GPU Fan 3", new("gpu-nvidia","0","fan","3"), Calibration),
		];

		var (sensors, hw) = Monitor.SensorsByIdentifier([.. Manifest.Select(f => f.Id)]);
		Hardware.UnionWith(hw);
		return Fan.FromManifestsAndSensors(Manifest, sensors);
	}

	private static Fan[] HardwareCPU()
	{
		RPMCalibration Calibration = new(
			(0.0, 0),
			(0.1, 0),
			(0.2, 518),
			(0.3, 736),
			(0.4, 945),
			(0.5, 1133),
			(0.6, 1311),
			(0.7, 1462),
			(0.8, 1618),
			(0.9, 1753),
			(1.0, 1892)
		);

		FanManifest[] Manifest = [
			new("CPU Fan", new("lpc","nct6687d","0","fan","0"), Calibration),
			// new("CPU Pump", new("lpc","nct6687d","0","fan","1"), Calibration),
			// new("VRM Fan", new("lpc","nct6687d","0","fan","2"), Calibration),
			// new("Case Fans", new("lpc","nct6687d","0","fan","4"), Calibration),
		];

		var (sensors, hw) = Monitor.SensorsByIdentifier([.. Manifest.Select(f => f.Id)]);
		Hardware.UnionWith(hw);
		return Fan.FromManifestsAndSensors(Manifest, sensors);
	}
}
