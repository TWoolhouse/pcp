
using PCP.Rainbow.Query;

namespace PCP.Rainbow
{
	public interface IQuery
	{
		public IEnumerable<Result> Query(OpenRGB.NET.Device[] devices);
		public Promotion promotion { get; }

		public IEnumerable<Result> QueryWithPromotion(OpenRGB.NET.Device[] devices)
		{
			var initial = Query(devices).ToList();
			var results = initial.ToList();
			if (promotion.HasFlag(Promotion.Children))
			{
				var parents = initial;
				// Two levels: Device -> Zone -> Segment
				foreach (var _ in Enumerable.Repeat(0, 2))
				{
					var children = parents.SelectMany(r =>
					{
						if (r.ZoneId is null && r.SegmentId is null)
						{
							// Device -> Zones
							return devices[r.DeviceId].Zones.Select(z => new Result(r.DeviceId, z.Index, null));
						}
						else if (r.ZoneId is not null && r.SegmentId is null)
						{
							// Zone -> Segments
							return devices[r.DeviceId].Zones[r.ZoneId.Value].Segments.Select(s => new Result(r.DeviceId, r.ZoneId, s.Index));
						}
						else
						{
							return [];
						}
					});
					parents = children.ToList();
					results.AddRange(parents);
				}
			}
			if (promotion.HasFlag(Promotion.Parent))
			{
				var children = initial;
				foreach (var _ in Enumerable.Repeat(0, 2))
				{
					var parents = children.SelectMany(r =>
					{
						if (r.ZoneId is not null && r.SegmentId is null)
						{
							// Zone -> Device
							return new[] { new Result(r.DeviceId, null, null) };
						}
						else if (r.ZoneId is not null && r.SegmentId is not null)
						{
							// Segment -> Zone
							return [new Result(r.DeviceId, r.ZoneId, null)];
						}
						else
						{
							return [];
						}
					});
					children = parents.ToList();
					results.AddRange(children);
				}
			}
			return results.Distinct();
		}
	}

	namespace Query
	{
		public record Result(int DeviceId, int? ZoneId, int? SegmentId);

		public enum RegionType
		{
			Device = 1 << 1,
			Zone = 1 << 2,
			Segment = 1 << 3,
			Any = Device | Zone | Segment,
			Children = 1 << 4,
		}

		public enum Promotion
		{
			None = 0,
			Children = 1 << 1,
			Parent = 1 << 2,
			All = Children | Parent,
		}

		public record Generic<T>(Func<OpenRGB.NET.Device, T> mapDevice, Func<OpenRGB.NET.Zone, T> mapZone, Func<OpenRGB.NET.Segment, T> mapSegment, Func<T, bool> pred, RegionType type, Promotion promotion = Promotion.None) : IQuery
		{
			public IEnumerable<Result> Query(OpenRGB.NET.Device[] devices)
			{
				List<Result> res = new();
				foreach (var device in devices)
				{
					if (type.HasFlag(RegionType.Device) && pred(mapDevice(device)))
						res.Add(new(device.Index, null, null));
					if (type.HasFlag(RegionType.Zone) | type.HasFlag(RegionType.Segment))
						foreach (var zone in device.Zones)
						{
							if (type.HasFlag(RegionType.Zone) && pred(mapZone(zone)))
							{
								res.Add(new(device.Index, zone.Index, null));
							}
							if (type.HasFlag(RegionType.Segment))
							{
								foreach (var segment in zone.Segments)
								{
									if (pred(mapSegment(segment)))
									{
										res.Add(new(device.Index, zone.Index, segment.Index));
									}
								}
							}
						}
				}
				return res;
			}
		}

		public record Name(string name, RegionType type, Promotion promotion = Promotion.None, bool Insensitive = true) : IQuery
		{
			public IEnumerable<Result> Query(OpenRGB.NET.Device[] devices)
			{
				return new Generic<string>(
					mapDevice: d => d.Name,
					mapZone: z => z.Name,
					mapSegment: s => s.Name,
					pred: n => n.Contains(name, Insensitive ? StringComparison.InvariantCultureIgnoreCase : StringComparison.InvariantCulture),
					type: type,
					promotion: promotion
				).Query(devices);
			}
		}
	}
}
