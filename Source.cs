namespace PCP
{
	public static class Source
	{
		public static double? Heat(params IEnumerable<Fan> fans) => fans.Average(f => f.CurrentPercent);
	}
}
