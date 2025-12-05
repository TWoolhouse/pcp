namespace PCP
{
	public static class Source
	{
		public static decimal? Heat(params IEnumerable<Fan> fans) => (decimal?)fans.Average(f => f.CurrentPercent);
	}
}
