using LibreHardwareMonitor.Hardware;

namespace PCP
{
	internal class Monitor
	{
		internal Computer Computer;

		public Monitor()
		{
			Computer = new Computer()
			{
				IsCpuEnabled = true,
				IsGpuEnabled = true,
				IsMotherboardEnabled = true,
			};

			Computer.Open();
			Computer.Accept(new UpdateVisitor());
		}

		~Monitor()
		{
			Computer.Close();
		}

		/// <summary>
		/// Get sensors by their identifiers, along with the set of hardware they belong to.
		/// The order is not guaranteed.
		/// </summary>
		/// <param name="ids"></param>
		/// <returns></returns>
		public (ISensor[], IHardware[]) SensorsByIdentifier(Identifier[] ids)
		{
			HashSet<IHardware> frontier = AllHardware();

			ISensor[] sensors = [.. frontier.SelectMany(hw => hw.Sensors).IntersectBy(ids, s => s.Identifier)];
			IHardware[] hardwares = [.. sensors.Select(s => s.Hardware).Distinct()];

			return (sensors, hardwares);
		}

		protected HashSet<IHardware> AllHardware()
		{
			HashSet<IHardware> frontier = Computer.Hardware.ToHashSet();
			uint len = 0;
			while (frontier.Count != len)
			{
				len = (uint)frontier.Count;
				foreach (IHardware hw in frontier.ToArray())
				{
					foreach (IHardware sub in hw.SubHardware)
					{
						frontier.Add(sub);
					}
				}
			}
			return frontier;
		}
	}

	public class UpdateVisitor : IVisitor
	{
		public void VisitComputer(IComputer computer)
		{
			computer.Traverse(this);
		}
		public void VisitHardware(IHardware hardware)
		{
			hardware.Update();
			foreach (IHardware subHardware in hardware.SubHardware) subHardware.Accept(this);
		}
		public void VisitSensor(ISensor sensor) { }
		public void VisitParameter(IParameter parameter) { }
	}

}
