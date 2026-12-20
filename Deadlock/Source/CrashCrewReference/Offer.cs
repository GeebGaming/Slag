namespace CrashCrew
{
	public class Offer
	{
		public Upgrade up;

		public int weapon = -1;

		public int price;

		public Rarity Rarity
		{
			get
			{
				if (up == null)
				{
					return Rarity.Rare;
				}
				return up.rarity;
			}
		}

		public string Name
		{
			get
			{
				if (up == null)
				{
					return GameTuning.I.weapons[weapon].name;
				}
				return up.name;
			}
		}

		public string Text(RunState r)
		{
			if (up != null)
			{
				return up.text;
			}
			int num = r.weapons[weapon];
			if (num != 0)
			{
				return "Level " + num + " to " + (num + 1) + ": +35% damage" + ((num == 1) ? ", +1 charge" : "") + ".";
			}
			return "New weapon. " + GameTuning.I.weapons[weapon].blurb + ".";
		}

		public string Tag(RunState r)
		{
			if (up == null)
			{
				if (r.weapons[weapon] != 0)
				{
					return "WEAPON UPGRADE";
				}
				return "WEAPON";
			}
			int num = r.Count(up.id);
			return up.rarity.ToString().ToUpper() + ((num > 0) ? ("   ·   OWNED x" + num) : "");
		}
	}
}
