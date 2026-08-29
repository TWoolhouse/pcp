using PCP.Layout;
using Wacton.Unicolour;

namespace PCP.Rainbow
{
	public interface IRegion : ILayout
	{
		public IRegion this[Range range] { get; }
		public IRegion this[Index idx] { get { return this[new Range(idx, new Index(idx.Value + (idx.IsFromEnd ? -1 : 1), idx.IsFromEnd))]; } }
	}

	namespace Region
	{
		class Device : IRegion
		{
			protected readonly OpenRGB.NET.Device device;

			public Device(OpenRGB.NET.Device device)
			{
				this.device = device;
			}

			public int Count => device.Leds.Length;
			public ICommand[] Command(IEnumerable<Unicolour> colors) => [new Cmd.Device(device.Index, [.. colors])];
			public IRegion this[Range range] => throw new NotImplementedException();

			internal static Range CombineRange(Range parent, Range child, int totalLength)
			{
				var (p_o, p_l) = parent.GetOffsetAndLength(totalLength);
				var (c_o, c_l) = child.GetOffsetAndLength(p_l);
				return (p_o + c_o)..(p_o + c_o + c_l);
			}
		}


		class Zone : IRegion
		{
			protected readonly OpenRGB.NET.Zone zone;
			protected readonly Range offset;

			public Zone(OpenRGB.NET.Zone zone, Range? Offset = null)
			{
				this.zone = zone;
				this.offset = Offset ?? Range.All;
			}

			public int Count => offset.GetOffsetAndLength((int)zone.LedCount).Length;
			public ICommand[] Command(IEnumerable<Unicolour> colors) => [new Cmd.Zone(zone.DeviceIndex, zone.Index, [.. colors], offset.GetOffsetAndLength((int)zone.LedCount).Offset)];
			public IRegion this[Range range] => new Zone(zone, Device.CombineRange(offset, range, (int)zone.LedCount));
		}

		class Segment : IRegion
		{
			protected readonly OpenRGB.NET.Segment segment;
			protected readonly OpenRGB.NET.Zone zone;
			protected readonly Range offset;

			public Segment(OpenRGB.NET.Zone zone, OpenRGB.NET.Segment segment, Range? Offset = null)
			{
				this.zone = zone;
				this.segment = segment;
				this.offset = Offset ?? Range.All;
			}

			public int Count => offset.GetOffsetAndLength((int)segment.LedCount).Length;
			public ICommand[] Command(IEnumerable<Unicolour> colors) => [new Cmd.Segment(zone.DeviceIndex, zone.Index, segment.Index, [.. colors], offset.GetOffsetAndLength((int)segment.LedCount).Offset)];
			public IRegion this[Range range] => new Segment(zone, segment, Device.CombineRange(offset, range, (int)segment.LedCount));
		}

		class Composite(IList<IRegion> regions) : IRegion
		{
			protected readonly IList<IRegion> regions = regions;

			public int Count => regions.Sum(r => r.Count);
			public ICommand[] Command(IEnumerable<Unicolour> colors)
			{
				List<ICommand> commands = [];

				int offset = 0;
				var colours = colors.ToArray();
				foreach (var region in regions)
				{
					var range = offset..Math.Min(offset + region.Count, colours.Length);
					if (range.Start.Value >= range.End.Value)
						break;
					commands.AddRange(region.Command(colours[range]));
					offset += region.Count;
				}

				return [.. commands];
			}
			public IRegion this[Range range]
			{
				get
				{
					var (o, l) = range.GetOffsetAndLength(Count);
					List<IRegion> selected = [];
					int offset = 0;
					foreach (var region in regions)
					{
						if (offset + region.Count <= o)
						{
							offset += region.Count;
							continue;
						}
						if (offset >= o + l)
						{
							break;
						}

						var start = Math.Max(0, o - offset);
						var end = Math.Min(region.Count, o + l - offset);
						selected.Add(region[start..end]);
						offset += region.Count;
					}
					return new Composite(selected);
				}
			}
		}

	}
}
