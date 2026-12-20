using System.Collections.Generic;

namespace CrashCrew
{
	public class MapNode
	{
		public int row;

		public int col;

		public NodeType type;

		public List<int> next = new List<int>();
	}
}
