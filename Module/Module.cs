using System.ComponentModel.DataAnnotations;
using PCP.Rainbow;

namespace PCP
{
	public interface IModule
	{
		public TimeSpan PollRate { get; }
		public Packet Update(Frame frame);
	}

	public class Frame
	{
		public TimeSpan Delta = TimeSpan.Zero;
		public TimeSpan Lifetime => LastUpdate - StartTime;
		public DateTime Now = DateTime.Now;

		protected DateTime StartTime = DateTime.Now;
		protected DateTime LastUpdate = DateTime.Now;

		public void Update()
		{
			Now = DateTime.Now;
			Delta = Now - LastUpdate;
			LastUpdate = Now;
		}
	}

	public record Packet(ICommand[] Commands, IEnumerable<IModule>? Create = null, bool Destroy = false);

	public class ModuleManager(params IEnumerable<IModule> modules) : IModule
	{
		public List<IModule> Modules = [.. modules];
		public readonly Frame Frame = new();

		public TimeSpan PollRate => Modules.MinBy(m => m.PollRate.TotalMilliseconds)?.PollRate ?? TimeSpan.FromSeconds(1);

		public List<ICommand> Tick()
		{
			Frame.Update();
			return Commands(Frame);
		}

		public Packet Update(Frame Frame)
		{
			return new Packet([.. Commands(Frame)]);
		}

		protected List<ICommand> Commands(Frame Frame)
		{
			List<ICommand> commands = [];
			HashSet<IModule> PendingDestroy = [];

			for (int i = 0; i < Modules.Count; i++)
			{
				var module = Modules[i];
				var packet = module.Update(Frame);
				if (packet.Destroy)
				{
					PendingDestroy.Add(module);
				}
				if (packet.Create is IEnumerable<IModule> newModules)
				{
					Modules.AddRange(newModules);
				}
				commands.AddRange(packet.Commands);
			}

			Modules = [.. Modules.Except(PendingDestroy)];
			return commands;
		}

	}
}
