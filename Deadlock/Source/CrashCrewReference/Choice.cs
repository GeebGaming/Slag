using System;

namespace CrashCrew
{
	public class Choice
	{
		public string label;

		public Func<RunState, bool> can;

		public Func<RunState, Random, string> act;
	}
}
