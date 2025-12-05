using Wacton.Unicolour;

namespace PCP.Rainbow
{
	public interface ICommand;
}

namespace PCP.Rainbow.Cmd
{
	public record Device(int DeviceId, IList<Unicolour> Colors) : ICommand; // TODO: Device with Offset
	public record Zone(int DeviceId, int ZoneId, IList<Unicolour> Colors, int Offset = 0) : ICommand;
	public record Segment(int DeviceId, int ZoneId, int SegmentId, IList<Unicolour> Colors, int Offset = 0) : ICommand;
}
