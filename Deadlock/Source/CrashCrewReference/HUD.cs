using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CrashCrew
{
	public class HUD : MonoBehaviour
	{
		private class Mark
		{
			public Image bg;

			public Image fill;

			public Destructible d;
		}

		private class Bar
		{
			public RectTransform r;

			public Image fill;

			public Text name;
		}

		private class Num
		{
			public Text t;

			public float life;

			public float val;

			public bool crit;

			public Vehicle v;

			public Vector3 w;
		}

		private class Dir
		{
			public Image i;

			public float a;

			public Vector3 from;
		}

		private class Line
		{
			public RectTransform r;

			public Text t;

			public CanvasGroup g;

			public float life;
		}

		public static HUD I;

		public Canvas canvas;

		private RectTransform root;

		private RectTransform full;

		private Vehicle p;

		private Image armor;

		private Image armorGhost;

		private Image turbo;

		private Image heat;

		private Image hurt;

		private Image reticle;

		private Image lockBox;

		private Image lockHp;

		private Image radar;

		private Image sweep;

		private Text armorT;

		private Text carT;

		private Text left;

		private Text sub;

		private Text lockT;

		private Text weapT;

		private Text weapB;

		private Text mineT;

		private Text scrapT;

		private Text bossT;

		private Text big;

		private Text title;

		private Text subtitle;

		private Text toast;

		private float bigT;

		private float titleT;

		private float toastT;

		private float hurtA;

		private float scrapP;

		private Image bossBar;

		private Image bossFill;

		private Image shield;

		private readonly List<Mark> marks = new List<Mark>();

		private Destructible hotDepot;

		private float hotT;

		private readonly Image[] slot = new Image[6];

		private readonly Image[] slotIcon = new Image[6];

		private readonly Image[] slotFill = new Image[6];

		private readonly Text[] slotN = new Text[6];

		private readonly Text[] slotKey = new Text[6];

		private readonly List<Image> blips = new List<Image>();

		private readonly List<Image> picks = new List<Image>();

		private readonly List<Bar> bars = new List<Bar>();

		private readonly List<Num> nums = new List<Num>();

		private readonly List<Dir> dirs = new List<Dir>();

		private readonly List<Line> feed = new List<Line>();

		public static void Create()
		{
			if (!(I != null))
			{
				I = new GameObject("HUD").AddComponent<HUD>();
				I.Build();
			}
		}

		public static void Show(bool on)
		{
			if ((bool)I)
			{
				I.canvas.gameObject.SetActive(on);
			}
		}

		private void Build()
		{
			canvas = Kit.MakeCanvas("HudCanvas", 5, base.transform);
			full = (RectTransform)canvas.transform;
			root = Kit.Fill(full, "Root");
			hurt = Kit.Img(root, "Tex/ui_vignette", new Color(0.8f, 0.05f, 0.03f, 0f), Kit.CC, Vector2.zero, Vector2.zero);
			hurt.rectTransform.anchorMin = Vector2.zero;
			hurt.rectTransform.anchorMax = Vector2.one;
			Transform t = Kit.Img(root, "Tex/ui_panel", Kit.Ink, Kit.BL, new Vector2(40f, 40f), new Vector2(500f, 138f)).transform;
			carT = Kit.Txt(t, "", 34, Kit.Paper, Kit.TL, new Vector2(24f, -10f), new Vector2(260f, 46f), TextAnchor.MiddleLeft, display: true);
			armorT = Kit.Txt(t, "", 34, Kit.Paper, Kit.TR, new Vector2(-24f, -10f), new Vector2(190f, 46f), TextAnchor.MiddleRight, display: true);
			armor = Bar(t, -58f, 26f, Kit.Green, out armorGhost);
			for (int i = 1; i < 10; i++)
			{
				Kit.Img(armor.transform.parent, null, new Color(0f, 0f, 0f, 0.45f), Kit.LC, new Vector2((float)i * 45.2f, 0f), new Vector2(3f, 26f));
			}
			turbo = Bar(t, -92f, 12f, Kit.Blue, out var ghost);
			ghost.enabled = false;
			heat = Bar(t, -110f, 8f, Kit.Amber, out var ghost2);
			ghost2.enabled = false;
			RectTransform rectTransform = Kit.Rect(root, "Weapons", Kit.BR, new Vector2(-40f, 40f), new Vector2(760f, 170f));
			for (int j = 0; j < 6; j++)
			{
				slot[j] = Kit.Img(rectTransform, "Tex/ui_panel", Kit.Ink, Kit.BR, new Vector2(-(5 - j) * 112, 0f), new Vector2(104f, 96f));
				slotFill[j] = Kit.Img(slot[j].transform, null, new Color(1f, 1f, 1f, 0.16f), Kit.BL, Vector2.zero, new Vector2(104f, 0f));
				slotIcon[j] = Kit.Img(slot[j].transform, "Icons/weapon_" + j, Color.white, Kit.CC, new Vector2(0f, 6f), new Vector2(84f, 63f));
				slotN[j] = Kit.Txt(slot[j].transform, "", 28, Kit.Paper, Kit.BR, new Vector2(-9f, 2f), new Vector2(60f, 34f), TextAnchor.MiddleRight, display: true, shadow: true);
				slotKey[j] = Kit.Txt(slot[j].transform, "", 20, Kit.Dim, Kit.TL, new Vector2(10f, -4f), new Vector2(60f, 24f));
			}
			weapT = Kit.Txt(rectTransform, "", 36, Kit.Paper, Kit.BR, new Vector2(0f, 128f), new Vector2(600f, 44f), TextAnchor.MiddleRight, display: true, shadow: true);
			weapB = Kit.Txt(rectTransform, "", 24, Kit.Paper, Kit.BR, new Vector2(0f, 102f), new Vector2(600f, 28f), TextAnchor.MiddleRight, display: false, shadow: true);
			mineT = Kit.Txt(rectTransform, "", 28, Kit.Paper, Kit.BR, new Vector2(0f, 4f), new Vector2(150f, 34f), TextAnchor.MiddleRight, display: true, shadow: true);
			left = Kit.Txt(root, "", 54, Kit.Paper, Kit.TL, new Vector2(40f, -30f), new Vector2(700f, 64f), TextAnchor.MiddleLeft, display: true, shadow: true);
			sub = Kit.Txt(root, "", 28, Kit.Paper, Kit.TL, new Vector2(42f, -92f), new Vector2(700f, 34f), TextAnchor.MiddleLeft, display: false, shadow: true);
			radar = Kit.Img(root, "Tex/ui_disc", new Color(0.07f, 0.075f, 0.09f, 0.72f), Kit.TR, new Vector2(-40f, -36f), new Vector2(230f, 230f));
			Kit.Img(radar.transform, "Tex/ui_disc", new Color(1f, 1f, 1f, 0.05f), Kit.CC, Vector2.zero, new Vector2(120f, 120f));
			Kit.Img(radar.transform, "Tex/ui_arrow", Kit.Paper, Kit.CC, Vector2.zero, new Vector2(22f, 22f));
			scrapT = Kit.Txt(root, "", 40, Kit.Amber, Kit.TL, new Vector2(42f, -132f), new Vector2(500f, 50f), TextAnchor.MiddleLeft, display: true, shadow: true);
			bossBar = Kit.Img(root, "Tex/ui_panel", Kit.Ink, Kit.TC, new Vector2(0f, -34f), new Vector2(760f, 74f));
			bossT = Kit.Txt(bossBar.transform, "", 30, Kit.Paper, Kit.TC, new Vector2(0f, -4f), new Vector2(720f, 38f), TextAnchor.MiddleCenter, display: true);
			Image image = Kit.Img(bossBar.transform, null, new Color(1f, 1f, 1f, 0.1f), Kit.BC, new Vector2(0f, 12f), new Vector2(716f, 16f));
			bossFill = Kit.Img(image.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(716f, 16f));
			shield = Kit.Img(armor.transform.parent, null, new Color(0.35f, 0.7f, 1f, 0.9f), Kit.LC, new Vector2(0f, 16f), new Vector2(0f, 6f));
			reticle = Kit.Img(root, "Tex/ui_reticle", new Color(1f, 1f, 1f, 0.8f), Kit.CC, Vector2.zero, new Vector2(54f, 54f));
			lockBox = Kit.Img(root, "Tex/ui_lock", Kit.Red, Kit.CC, Vector2.zero, new Vector2(110f, 110f));
			Image image2 = Kit.Img(lockBox.transform, null, new Color(0f, 0f, 0f, 0.6f), Kit.TC, new Vector2(0f, 22f), new Vector2(150f, 10f));
			lockHp = Kit.Img(image2.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(150f, 10f));
			lockT = Kit.Txt(lockBox.transform, "", 25, Kit.Paper, Kit.TC, new Vector2(0f, 54f), new Vector2(340f, 30f), TextAnchor.MiddleCenter, display: false, shadow: true);
			big = Kit.Txt(root, "", 170, Kit.Paper, Kit.CC, new Vector2(0f, 150f), new Vector2(1700f, 220f), TextAnchor.MiddleCenter, display: true, shadow: true);
			title = Kit.Txt(root, "", 100, Kit.Amber, Kit.CC, new Vector2(0f, 300f), new Vector2(1700f, 130f), TextAnchor.MiddleCenter, display: true, shadow: true);
			subtitle = Kit.Txt(root, "", 42, Kit.Paper, Kit.CC, new Vector2(0f, 222f), new Vector2(1700f, 60f), TextAnchor.MiddleCenter, display: false, shadow: true);
			toast = Kit.Txt(root, "", 44, Kit.Paper, Kit.BC, new Vector2(0f, 220f), new Vector2(1200f, 56f), TextAnchor.MiddleCenter, display: true, shadow: true);
			canvas.gameObject.SetActive(value: false);
			static Image Bar(Transform transform, float y, float h, Color c, out Image reference)
			{
				Image image3 = Kit.Img(transform, null, new Color(1f, 1f, 1f, 0.1f), Kit.TL, new Vector2(24f, y), new Vector2(452f, h));
				reference = Kit.Img(image3.transform, null, new Color(1f, 1f, 1f, 0.5f), Kit.LC, Vector2.zero, new Vector2(452f, h));
				return Kit.Img(image3.transform, null, c, Kit.LC, Vector2.zero, new Vector2(452f, h));
			}
		}

		public void Bind(Vehicle v)
		{
			p = v;
			carT.text = v.def.name;
			Text text = big;
			Text text2 = title;
			Text text3 = subtitle;
			string text4 = (toast.text = "");
			string text6 = (text3.text = text4);
			string text8 = (text2.text = text6);
			text.text = text8;
			hurtA = 0f;
			foreach (Num num in nums)
			{
				num.t.gameObject.SetActive(value: false);
			}
			foreach (Line item in feed)
			{
				item.life = 0f;
				item.r.gameObject.SetActive(value: false);
			}
			foreach (Dir dir in dirs)
			{
				dir.a = 0f;
			}
		}

		public static void Big(string s, float t)
		{
			if ((bool)I)
			{
				I.big.text = s;
				I.bigT = t;
			}
		}

		public static void Title(string s, string b)
		{
			if ((bool)I)
			{
				I.title.text = s;
				I.subtitle.text = b;
				I.titleT = 3.4f;
			}
		}

		public static void Toast(string s, Color c)
		{
			if ((bool)I)
			{
				I.toast.text = s;
				I.toast.color = c;
				I.toastT = 1.8f;
			}
		}

		public static void Hurt(float d, Vector3 from)
		{
			if (!I || !I.canvas.isActiveAndEnabled)
			{
				return;
			}
			I.hurtA = Mathf.Min(0.85f, I.hurtA + d * 0.02f);
			Dir dir = null;
			foreach (Dir dir2 in I.dirs)
			{
				if (dir2.a <= 0f)
				{
					dir = dir2;
				}
			}
			if (dir == null)
			{
				if (I.dirs.Count > 5)
				{
					return;
				}
				dir = new Dir
				{
					i = Kit.Img(I.root, "Tex/ui_arrow", Kit.Red, Kit.CC, Vector2.zero, new Vector2(46f, 46f))
				};
				I.dirs.Add(dir);
			}
			dir.from = from;
			dir.a = 1f;
		}

		public static void ScrapTick()
		{
			if ((bool)I)
			{
				I.scrapP = 1f;
			}
			AudioMan.UI("ui_move", 0.25f);
		}

		public static void Depot(Destructible d)
		{
			if ((bool)I)
			{
				I.hotDepot = d;
				I.hotT = 2f;
			}
		}

		public static void DamageDealt(Vehicle v, float d, Vector3 at, bool crit = false)
		{
			if (!I || d <= 0f)
			{
				return;
			}
			Num num = null;
			foreach (Num num2 in I.nums)
			{
				if (num2.life > 0.35f && num2.v == v)
				{
					num = num2;
					break;
				}
			}
			if (num == null)
			{
				foreach (Num num3 in I.nums)
				{
					if (num3.life <= 0f)
					{
						num = num3;
						break;
					}
				}
				if (num == null)
				{
					if (I.nums.Count > 12)
					{
						return;
					}
					num = new Num
					{
						t = Kit.Txt(I.root, "", 40, Kit.Amber, Kit.CC, Vector2.zero, new Vector2(200f, 50f), TextAnchor.MiddleCenter, display: true, shadow: true)
					};
					I.nums.Add(num);
				}
				num.val = 0f;
				num.v = v;
			}
			num.val += d;
			num.life = 0.9f;
			if (num.life > 0f)
			{
				num.crit = crit || (num.crit && num.val > d);
			}
			num.w = v.Center + Vector3.up * 2.4f;
			num.t.text = Mathf.Max(1, Mathf.RoundToInt(num.val)).ToString();
			num.t.fontSize = (int)Mathf.Lerp(34f, 64f, num.val / 60f);
			num.t.gameObject.SetActive(value: true);
		}

		public static void Feed(string a, string how, string b, bool mine, bool me)
		{
			if (!I)
			{
				return;
			}
			Line line = null;
			foreach (Line item in I.feed)
			{
				if (item.life <= 0f)
				{
					line = item;
					break;
				}
			}
			if (line == null)
			{
				if (I.feed.Count > 5)
				{
					line = I.feed[0];
				}
				else
				{
					Image image = Kit.Img(I.root, "Tex/ui_panel", Kit.Ink, Kit.TR, Vector2.zero, new Vector2(560f, 42f));
					line = new Line
					{
						r = image.rectTransform,
						g = image.gameObject.AddComponent<CanvasGroup>(),
						t = Kit.Txt(image.transform, "", 26, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(530f, 40f), TextAnchor.MiddleRight)
					};
					I.feed.Add(line);
				}
			}
			I.feed.Remove(line);
			I.feed.Add(line);
			line.life = 5f;
			line.r.gameObject.SetActive(value: true);
			string text = (mine ? "F9AC13" : "F2EFE6");
			string text2 = (me ? "E73329" : "F2EFE6");
			line.t.text = "<color=#" + text + ">" + a + "</color>  <color=#8F8C85>" + how + "</color>  <color=#" + text2 + ">" + b + "</color>";
		}

		private bool ToUI(Vector3 world, out Vector2 ui)
		{
			Vector3 vector = ChaseCamera.I.cam.WorldToViewportPoint(world);
			ui = new Vector2((vector.x - 0.5f) * full.rect.width, (vector.y - 0.5f) * full.rect.height);
			if (vector.z > 0.5f && vector.x > -0.05f && vector.x < 1.05f && vector.y > -0.05f)
			{
				return vector.y < 1.05f;
			}
			return false;
		}

		private static void W(Image i, float w)
		{
			Vector2 sizeDelta = i.rectTransform.sizeDelta;
			sizeDelta.x = w;
			i.rectTransform.sizeDelta = sizeDelta;
		}

		private void LateUpdate()
		{
			if (!canvas.gameObject.activeSelf || p == null)
			{
				return;
			}
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			GameManager i = GameManager.I;
			GameTuning i2 = GameTuning.I;
			float num = p.health / p.maxHealth;
			W(armor, 452f * num);
			armor.color = ((num > 0.5f) ? Color.Lerp(Kit.Amber, Kit.Green, num * 2f - 1f) : Color.Lerp(Kit.Red, Kit.Amber, num * 2f));
			W(armorGhost, Mathf.Max(452f * num, Mathf.MoveTowards(armorGhost.rectTransform.sizeDelta.x, 452f * num, unscaledDeltaTime * 130f)));
			armorT.text = Mathf.CeilToInt(p.health).ToString();
			armorT.color = ((num < 0.25f && Mathf.Repeat(Time.time, 0.5f) < 0.25f) ? Kit.Red : Kit.Paper);
			W(turbo, 4.52f * p.car.turbo);
			W(heat, 452f * p.heat);
			heat.color = (p.overheated ? Kit.Red : Kit.Amber);
			int num2 = 0;
			int num3 = 0;
			for (int j = 0; j < 6; j++)
			{
				if (p.level[j] > 0)
				{
					num2++;
				}
			}
			for (int k = 0; k < 6; k++)
			{
				bool flag = p.level[k] > 0;
				slot[k].gameObject.SetActive(flag);
				if (flag)
				{
					int num4 = p.Charges(k);
					bool flag2 = k == p.current;
					slot[k].rectTransform.anchoredPosition = new Vector2(-(num2 - 1 - num3) * 112, 0f);
					slotKey[k].text = num3 + 1 + ((p.level[k] > 1) ? ("  L" + p.level[k]) : "");
					num3++;
					slot[k].color = (flag2 ? new Color(0.976f, 0.675f, 0.075f, 0.95f) : Kit.Ink);
					slotIcon[k].color = new Color(1f, 1f, 1f, (num4 > 0) ? 1f : 0.3f);
					slotN[k].text = num4.ToString();
					float num5 = ((p.charge[k] >= (float)p.MaxCharge(k)) ? 0f : (p.charge[k] % 1f));
					slotFill[k].rectTransform.sizeDelta = new Vector2(104f, 96f * num5);
					slotFill[k].color = (flag2 ? new Color(0f, 0f, 0f, 0.22f) : new Color(1f, 1f, 1f, 0.16f));
				}
			}
			if (p.current >= 0)
			{
				WeaponDef weaponDef = i2.weapons[p.current];
				weapT.text = weaponDef.name;
				string text = ((!GameInput.GamepadActive) ? (GameInput.ToggleTurret ? "Right click" : "Hold right click") : (GameInput.ToggleTurret ? "Press LB" : "Hold LB"));
				weapB.text = ((p.Charges(p.current) <= 0) ? "Recharging" : ((!p.manned) ? (text + " to man the gun") : (GameInput.GamepadActive ? "RB to fire" : "Left click to fire")));
			}
			mineT.text = "MINES  " + p.mines;
			mineT.rectTransform.anchoredPosition = new Vector2(-num2 * 112 - 12, 4f);
			RunState run = i.run;
			Encounter enc = i.enc;
			if (run == null || enc == null)
			{
				return;
			}
			left.text = enc.Status;
			sub.text = Arena.Names[run.act] + "   ·   Act " + (run.act + 1) + " of " + 3 + "   ·   Stop " + (run.row + 1) + " of " + 7;
			scrapP = Mathf.MoveTowards(scrapP, 0f, unscaledDeltaTime * 5f);
			scrapT.text = "SCRAP  " + run.scrap;
			scrapT.transform.localScale = Vector3.one * (1f + scrapP * 0.12f);
			W(shield, (p.mods.barrier > 0f) ? (452f * p.barrier / p.mods.barrier) : 0f);
			Vehicle boss = enc.boss;
			bool flag3 = boss != null && boss.Alive;
			bossBar.gameObject.SetActive(flag3);
			if (flag3)
			{
				bossT.text = boss.driver;
				W(bossFill, 716f * boss.health / boss.maxHealth);
			}
			for (int l = 0; l < Mathf.Max(marks.Count, enc.depots.Count); l++)
			{
				if (l >= marks.Count)
				{
					Image image = Kit.Img(root, null, new Color(0f, 0f, 0f, 0.6f), Kit.CC, Vector2.zero, new Vector2(120f, 12f));
					marks.Add(new Mark
					{
						bg = image,
						fill = Kit.Img(image.transform, null, new Color(1f, 0.55f, 0.15f), Kit.LC, Vector2.zero, new Vector2(120f, 12f))
					});
					Kit.Txt(image.transform, "DEPOT", 24, Kit.Paper, Kit.CC, new Vector2(0f, 22f), new Vector2(200f, 28f), TextAnchor.MiddleCenter, display: true, shadow: true);
				}
				bool flag4 = l < enc.depots.Count && (bool)enc.depots[l];
				Vector2 ui = Vector2.zero;
				flag4 = flag4 && ToUI(enc.depots[l].transform.position + Vector3.up * 6.4f, out ui);
				marks[l].bg.gameObject.SetActive(flag4);
				if (flag4)
				{
					marks[l].bg.rectTransform.anchoredPosition = ui;
					W(marks[l].fill, 120f * Mathf.Clamp01(enc.depots[l].hp / enc.depots[l].maxHp));
				}
			}
			Vehicle vehicle = p.target;
			bool alive = p.Alive;
			reticle.enabled = alive && !ChaseCamera.I.lookBack;
			bool manned = p.manned;
			if (manned)
			{
				vehicle = p.lockOn;
				reticle.rectTransform.anchoredPosition = Vector2.zero;
				reticle.rectTransform.sizeDelta = Vector2.one * (74f + p.kick * 9f);
				reticle.color = ((p.Charges(p.current) > 0) ? Kit.Amber : new Color(1f, 1f, 1f, 0.35f));
			}
			else
			{
				reticle.rectTransform.sizeDelta = Vector2.one * 54f;
				reticle.color = new Color(1f, 1f, 1f, 0.8f);
			}
			if (!manned && ToUI(p.Center + p.transform.forward * 42f, out var ui2))
			{
				reticle.rectTransform.anchoredPosition = Vector2.Lerp(reticle.rectTransform.anchoredPosition, ui2, unscaledDeltaTime * 18f);
			}
			Vector2 ui3;
			bool flag5 = alive && vehicle != null && vehicle.Alive && ToUI(vehicle.Center, out ui3);
			lockBox.gameObject.SetActive(flag5);
			if (flag5)
			{
				ToUI(vehicle.Center, out ui3);
				float num6 = Vector3.Distance(vehicle.Center, p.Center);
				float b = Mathf.Clamp(2600f / Mathf.Max(num6, 6f), 64f, 230f);
				lockBox.rectTransform.anchoredPosition = ui3;
				lockBox.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(lockBox.rectTransform.sizeDelta.x, b, unscaledDeltaTime * 14f);
				W(lockHp, 150f * vehicle.health / vehicle.maxHealth);
				lockT.text = vehicle.driver + "   " + Mathf.RoundToInt(num6) + " m";
			}
			int num7 = 0;
			int num8 = 0;
			Vector3 vector = Vector3.ProjectOnPlane(ChaseCamera.I.transform.forward, Vector3.up).normalized;
			if (ChaseCamera.I.lookBack)
			{
				vector = -vector;
			}
			Quaternion quaternion = Quaternion.Inverse(Quaternion.LookRotation((vector == Vector3.zero) ? Vector3.forward : vector));
			foreach (Vehicle vehicle2 in i.vehicles)
			{
				if (!vehicle2 || vehicle2 == p || !vehicle2.Alive)
				{
					continue;
				}
				float num9 = Vector3.Distance(vehicle2.Center, p.Center);
				if (vehicle2 != vehicle && num9 < 70f && ToUI(vehicle2.Center + Vector3.up * 2.1f, out var ui4))
				{
					if (num7 >= bars.Count)
					{
						Image image2 = Kit.Img(root, null, new Color(0f, 0f, 0f, 0.55f), Kit.CC, Vector2.zero, new Vector2(94f, 8f));
						bars.Add(new Bar
						{
							r = image2.rectTransform,
							fill = Kit.Img(image2.transform, null, Kit.Red, Kit.LC, Vector2.zero, new Vector2(94f, 8f))
						});
					}
					Bar bar = bars[num7++];
					bar.r.gameObject.SetActive(value: true);
					bar.r.anchoredPosition = ui4;
					W(bar.fill, 94f * vehicle2.health / vehicle2.maxHealth);
				}
				Blip(blips, num8++, quaternion * (vehicle2.transform.position - p.transform.position), (vehicle2.boss || vehicle2.elite) ? new Color(1f, 0.3f, 0.9f) : Kit.Red, vehicle2.boss ? 22 : 15, clamp: true);
			}
			for (int m = num7; m < bars.Count; m++)
			{
				bars[m].r.gameObject.SetActive(value: false);
			}
			for (int n = num8; n < blips.Count; n++)
			{
				blips[n].enabled = false;
			}
			foreach (Destructible depot in enc.depots)
			{
				if ((bool)depot)
				{
					Blip(blips, num8++, quaternion * (depot.transform.position - p.transform.position), new Color(1f, 0.55f, 0.15f), 18f, clamp: true);
				}
			}
			for (int num10 = num8; num10 < blips.Count; num10++)
			{
				blips[num10].enabled = false;
			}
			int num11 = 0;
			foreach (Pickup item in Pickup.All)
			{
				if (item.Ready)
				{
					Blip(picks, num11++, quaternion * (item.transform.position - p.transform.position), (item.kind == PickupKind.Health) ? Kit.Green : ((item.kind == PickupKind.Weapon) ? Kit.Amber : Kit.Blue), (item.kind == PickupKind.Health) ? 10 : 7, clamp: false);
				}
			}
			for (int num12 = num11; num12 < picks.Count; num12++)
			{
				picks[num12].enabled = false;
			}
			foreach (Num num16 in nums)
			{
				if (num16.life <= 0f)
				{
					continue;
				}
				num16.life -= unscaledDeltaTime;
				if (num16.life <= 0f || !ToUI(num16.w + Vector3.up * (1f - num16.life) * 1.5f, out var ui5))
				{
					if (num16.life <= 0f)
					{
						num16.t.gameObject.SetActive(value: false);
					}
					else
					{
						num16.t.color = Color.clear;
					}
				}
				else
				{
					num16.t.rectTransform.anchoredPosition = ui5;
					Color color = (num16.crit ? Kit.Red : Kit.Amber);
					color.a = Mathf.Clamp01(num16.life * 3f);
					num16.t.color = color;
				}
			}
			foreach (Dir dir in dirs)
			{
				dir.a -= unscaledDeltaTime * 1.1f;
				dir.i.enabled = dir.a > 0f;
				if (!(dir.a <= 0f))
				{
					Vector3 vector2 = quaternion * (dir.from - p.transform.position);
					float num13 = Mathf.Atan2(vector2.x, vector2.z);
					dir.i.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(num13), Mathf.Cos(num13)) * 250f;
					dir.i.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (0f - num13) * 57.29578f);
					dir.i.color = new Color(0.905f, 0.2f, 0.16f, dir.a);
				}
			}
			float num14 = -290f;
			for (int num15 = feed.Count - 1; num15 >= 0; num15--)
			{
				Line line = feed[num15];
				if (!(line.life <= 0f))
				{
					line.life -= unscaledDeltaTime;
					line.g.alpha = Mathf.Clamp01(line.life * 2f);
					line.r.anchoredPosition = new Vector2(-40f, num14);
					num14 -= 48f;
					if (line.life <= 0f)
					{
						line.r.gameObject.SetActive(value: false);
					}
				}
			}
			hurtA = Mathf.MoveTowards(hurtA, (num < 0.25f && p.Alive) ? (0.28f + Mathf.Sin(Time.time * 6f) * 0.1f) : 0f, unscaledDeltaTime * 1.1f);
			hurt.color = new Color(0.8f, 0.05f, 0.03f, hurtA);
			bigT -= unscaledDeltaTime;
			big.color = new Color(Kit.Paper.r, Kit.Paper.g, Kit.Paper.b, Mathf.Clamp01(bigT * 5f));
			big.transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.12f - Mathf.Abs(bigT - 0.68f) * 0.1f));
			titleT -= unscaledDeltaTime;
			title.color = new Color(Kit.Amber.r, Kit.Amber.g, Kit.Amber.b, Mathf.Clamp01(titleT * 2f));
			subtitle.color = new Color(1f, 1f, 1f, Mathf.Clamp01(titleT * 2f));
			toastT -= unscaledDeltaTime;
			Color color2 = toast.color;
			color2.a = Mathf.Clamp01(toastT * 3f);
			toast.color = color2;
		}

		private void Blip(List<Image> l, int i, Vector3 d, Color c, float s, bool clamp)
		{
			if (i >= l.Count)
			{
				l.Add(Kit.Img(radar.transform, "Tex/ui_disc", c, Kit.CC, Vector2.zero, Vector2.one * s));
			}
			Image image = l[i];
			Vector2 anchoredPosition = new Vector2(d.x, d.z) * 1.3866667f;
			bool flag = anchoredPosition.magnitude > 104f;
			image.enabled = clamp || !flag;
			if (flag)
			{
				anchoredPosition = anchoredPosition.normalized * 104f;
			}
			image.rectTransform.anchoredPosition = anchoredPosition;
			image.rectTransform.sizeDelta = Vector2.one * s;
			image.color = c;
		}
	}
}
