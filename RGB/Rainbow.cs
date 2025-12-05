using System.Diagnostics;
using PCP.Rainbow.Query;
using OpenRGB.NET;
using Wacton.Unicolour;
namespace PCP.Rainbow
{
	public class Controller
	{
		protected readonly IOpenRgbClient Client;
		protected OpenRGB.NET.Device[] Devices;
		protected HashSet<(int DeviceId, string DeviceName)> ActiveDevices = new();

		public Controller()
		{
			Client = new OpenRgbClient(name: "pcp.OpenRGB.NET", autoConnect: true);
			Console.WriteLine($"Connected to OpenRGB server v{Client.CommonProtocolVersion.Number}");

			Devices = Client.GetAllControllerData();
			Console.WriteLine($"Found {Devices.Length} device(s).");

			// Temp logging
			foreach (var device in Devices)
			{
				Console.WriteLine($"- {device.Index} {device.Name} ({device.Type} {device.ActiveMode.Name}) with {device.Leds.Length} LED(s) and {device.Zones.Length} zone(s).");
				foreach (var zone in device.Zones)
				{
					Console.WriteLine($"  - Zone {zone.Index} {zone.Name} ({zone.Type}) with {zone.LedCount} LED(s) and {zone.Segments.Length} segment(s).");
					foreach (var segment in zone.Segments)
					{
						Console.WriteLine($"    - Segment {segment.Index} {segment.Name} ({segment.Type}) with {segment.LedCount} LED(s).");
					}
				}
			}
		}

		public void Commit(IEnumerable<ICommand> commands)
		{
			var colors = ProcessCommands(commands);

			foreach (var ((DeviceId, ZoneId), colorList) in colors)
			{
				if (ActiveDevices.Add((DeviceId, Devices[DeviceId].Name)))
				{
					Client.UpdateMode(DeviceId, 0);
					Client.SetCustomMode(DeviceId);
				}
				else if (ZoneColors(DeviceId, ZoneId).SequenceEqual(colorList))
					continue;

				Client.UpdateZoneLeds(DeviceId, ZoneId, colorList.Select(c =>
				{
					var rgb = c.Rgb.Byte255;
					return new Color((byte)rgb.R, (byte)rgb.G, (byte)rgb.B);
				}).ToArray());
			}
			Devices = Client.GetAllControllerData();
		}

		public IRegion[] QueryRegions(IEnumerable<IQuery> queries, RegionType type = RegionType.Any)
		{
			return [.. QueryIntersect(queries).Select(r =>
			{
				IRegion region = r switch
				{
					(int DeviceId, null, null) => new Region.Device(Devices[DeviceId]),
					(int DeviceId, int ZoneId, null) => new Region.Zone(Devices[DeviceId].Zones[ZoneId]),
					(int DeviceId, int ZoneId, int SegmentId) => new Region.Segment(Devices[DeviceId].Zones[ZoneId], Devices[DeviceId].Zones[ZoneId].Segments[SegmentId]),
					(_, _, _) => throw new NotImplementedException(),
				};

				return region;
		}).Where(r => r switch {
			Region.Device _ => type.HasFlag(RegionType.Device),
			Region.Zone _ => type.HasFlag(RegionType.Zone),
			Region.Segment _ => type.HasFlag(RegionType.Segment),
			_ => false,
		})];
		}

		protected IEnumerable<Result> QueryIntersect(IEnumerable<IQuery> queries)
		{
			var devices = Client.GetAllControllerData();

			HashSet<Result> result = [.. queries.First().QueryWithPromotion(devices)];
			foreach (var query in queries.Skip(1))
			{
				result.IntersectWith(query.QueryWithPromotion(devices));
			}
			return result;
		}

		protected int ZoneDeviceOffset(int DeviceId, int ZoneId)
		{
			var device = Devices[DeviceId];
			Debug.Assert(device.Index == DeviceId);
			Debug.Assert(device.Zones[ZoneId].Index == ZoneId);

			uint offset = 0;
			foreach (var z in device.Zones)
			{
				if (z.Index == ZoneId)
					break;
				offset += z.LedCount;
			}

			return (int)offset;
		}

		protected int SegmentDeviceOffset(int DeviceId, int ZoneId, int SegmentId)
		{
			return ZoneDeviceOffset(DeviceId, ZoneId) + SegmentZoneOffset(DeviceId, ZoneId, SegmentId);
		}

		protected int SegmentZoneOffset(int DeviceId, int ZoneId, int SegmentId)
		{
			var device = Devices[DeviceId];
			Debug.Assert(device.Index == DeviceId);
			var zone = device.Zones[ZoneId];
			Debug.Assert(zone.Index == ZoneId);
			var segment = zone.Segments[SegmentId];
			Debug.Assert(segment.Index == SegmentId);

			return (int)segment.Start;
		}

		protected Unicolour[] ZoneColors(int DeviceId, int ZoneId)
		{
			var device = Devices[DeviceId];
			Debug.Assert(device.Index == DeviceId);

			int offset = ZoneDeviceOffset(DeviceId, ZoneId);
			Debug.Assert(device.Zones[ZoneId].Index == ZoneId);
			return [.. device.Colors[offset..(int)(offset + device.Zones[ZoneId].LedCount)].Select(c => new Unicolour(ColourSpace.Rgb255, c.R, c.G, c.B))];
		}

		protected Unicolour[] ZoneBuffer(Dictionary<(int DeviceId, int ZoneId), Unicolour[]> zoneColors, int DeviceId, int ZoneId)
		{
			if (zoneColors.TryGetValue((DeviceId, ZoneId), out var buffer))
			{
				return buffer;
			}
			buffer = ZoneColors(DeviceId, ZoneId);
			zoneColors[(DeviceId, ZoneId)] = buffer;

			return buffer;
		}

		protected Cmd.Zone[] CommandDegrade(ICommand command)
		{
			return command switch
			{
				Cmd.Device d => [.. Devices[d.DeviceId].Zones.Select(z => new Cmd.Zone(d.DeviceId, z.Index, [.. d.Colors.Skip(ZoneDeviceOffset(d.DeviceId, z.Index))], 0))],
				Cmd.Zone z => [z],
				Cmd.Segment s => [new Cmd.Zone(s.DeviceId, s.ZoneId, s.Colors, SegmentZoneOffset(s.DeviceId, s.ZoneId, s.SegmentId) + s.Offset)],
				_ => throw new NotImplementedException(),
			};
		}

		protected Dictionary<(int DeviceId, int ZoneId), Unicolour[]> ProcessCommands(IEnumerable<ICommand> commands)
		{
			Dictionary<(int DeviceId, int ZoneId), Unicolour[]> zoneColors = [];

			foreach (var command in commands)
			{
				Cmd.Zone[] zones = CommandDegrade(command);

				// Apply the Command
				foreach (var zone in zones)
				{
					var buffer = ZoneBuffer(zoneColors, zone.DeviceId, zone.ZoneId);
					var offset = zone.Offset;

					var end = Math.Min(buffer.Length - offset, zone.Colors.Count);
					for (int i = 0; i < end; i++)
					{
						buffer[offset + i] = zone.Colors[i].Blend(buffer[offset + i], BlendMode.Normal);
						// buffer[offset + i] = zone.Colors[i];
					}
				}
			}

			return zoneColors;
		}
	}

}
