using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CrashCrew
{
	public class Menu : MonoBehaviour
	{
		public static Menu I;

		public Canvas canvas;

		private RectTransform page;

		private Button first;

		private Action back;

		private GameObject lastSel;

		private static readonly string[] Icon = new string[7] { "fight", "elite", "event", "shop", "repair", "crate", "boss" };

		private static readonly string[] TypeName = new string[7] { "Fight", "Elite fight", "Unknown", "Scrapyard shop", "Repair bay", "Supply crate", "BOSS" };

		private List<Offer> stock;

		private bool patched;

		private GameManager G => GameManager.I;

		public static void Create()
		{
			if (!(I != null))
			{
				I = new GameObject("Menu").AddComponent<Menu>();
				I.canvas = Kit.MakeCanvas("MenuCanvas", 10, I.transform);
				if (EventSystem.current == null)
				{
					GameObject obj = new GameObject("EventSystem");
					obj.AddComponent<EventSystem>();
					obj.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
				}
			}
		}

		private RectTransform New(Action onBack, float dim = 0f)
		{
			if ((bool)page)
			{
				UnityEngine.Object.Destroy(page.gameObject);
			}
			canvas.gameObject.SetActive(value: true);
			page = Kit.Fill(canvas.transform, "Page");
			first = null;
			back = onBack;
			lastSel = null;
			if (dim > 0f)
			{
				Kit.Fill(page, "Dim").gameObject.AddComponent<Image>().color = new Color(0.04f, 0.045f, 0.055f, dim);
			}
			return page;
		}

		private void Focus(Button b)
		{
			first = b;
			if ((bool)EventSystem.current)
			{
				EventSystem.current.SetSelectedGameObject(null);
				EventSystem.current.SetSelectedGameObject(b.gameObject);
			}
		}

		public void Hide()
		{
			if ((bool)page)
			{
				UnityEngine.Object.Destroy(page.gameObject);
			}
			page = null;
			canvas.gameObject.SetActive(value: false);
			back = null;
			if ((bool)EventSystem.current)
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
		}

		private void Update()
		{
			if (!(page == null))
			{
				EventSystem current = EventSystem.current;
				if (current.currentSelectedGameObject != null)
				{
					lastSel = current.currentSelectedGameObject;
				}
				else if (GameInput.GamepadActive || lastSel == null)
				{
					current.SetSelectedGameObject((lastSel != null) ? lastSel : (first ? first.gameObject : null));
				}
				if (back != null && GameInput.BackDown && !G.paused)
				{
					Action action = back;
					AudioMan.UI("ui_move");
					action();
				}
			}
		}

		private void Header(string s, string sub = null)
		{
			Kit.Txt(page, s, 92, Kit.Paper, Kit.TL, new Vector2(110f, -70f), new Vector2(1300f, 110f), TextAnchor.MiddleLeft, display: true, shadow: true);
			if (sub != null)
			{
				Kit.Txt(page, sub, 32, Kit.Paper, Kit.TL, new Vector2(114f, -178f), new Vector2(1200f, 40f), TextAnchor.MiddleLeft, display: false, shadow: true);
			}
		}

		private void ChromeBadge()
		{
			Kit.Txt(Kit.Img(page, "Tex/ui_panel", Kit.Ink, Kit.TR, new Vector2(-60f, -50f), new Vector2(290f, 64f)).transform, "CHROME  <color=#F9AC13>" + GameManager.Chrome + "</color>", 32, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(230f, 50f), TextAnchor.MiddleCenter, display: true);
		}

		public void Main()
		{
			New(null);
			ChromeBadge();
			for (int i = 0; i < 2; i++)
			{
				Kit.Txt(page, (i == 0) ? "CRASH" : "CREW", 190, Kit.Paper, Kit.TL, new Vector2(104f, -40 - i * 200), new Vector2(900f, 230f), TextAnchor.MiddleLeft, display: true, shadow: true);
			}
			Kit.Img(page, null, Kit.Amber, Kit.TL, new Vector2(112f, -470f), new Vector2(430f, 10f));
			RunState runState = RunState.Load();
			float y = -510f;
			Button button = null;
			if (runState != null)
			{
				button = B("CONTINUE   Act " + (runState.act + 1) + ", stop " + (runState.row + 2), G.Continue, p: true);
			}
			Button button2 = B("NEW RUN", CarSelect, runState == null);
			B("DAILY RUN", delegate
			{
				G.heat = 0;
				G.NewRun(int.Parse(DateTime.UtcNow.ToString("yyyyMMdd")), daily: true);
			});
			B("CONTROLS", delegate
			{
				Controls(Main);
			});
			B("SETTINGS", delegate
			{
				Settings(Main);
			});
			B("QUIT", Application.Quit);
			Focus(button ? button : button2);
			int num = PlayerPrefs.GetInt("best", 0);
			if (num > 0)
			{
				Kit.Txt(page, "Best run: act " + (num / 7 + 1) + ", stop " + (num % 7 + 1), 28, Kit.Paper, Kit.TL, new Vector2(114f, y - 2f), new Vector2(600f, 40f), TextAnchor.MiddleLeft, display: false, shadow: true);
			}
			Button B(string s, Action a, bool p = false)
			{
				Button result = Kit.Btn(page, s, Kit.TL, new Vector2(110f, y), new Vector2(430f, 70f), a, p, 34, TextAnchor.MiddleLeft);
				y -= 80f;
				return result;
			}
		}

		private void CarSelect()
		{
			New(Main);
			ChromeBadge();
			int c = G.car;
			VehicleDef vehicleDef = GameTuning.I.vehicles[c];
			bool flag = GameManager.Unlocked(c);
			Kit.Img(page, "Tex/ui_panel", new Color(0.07f, 0.075f, 0.09f, 0.8f), Kit.TL, new Vector2(70f, -50f), new Vector2(760f, 982f));
			Header(vehicleDef.name, vehicleDef.role + "   ·   Starts with: " + GameTuning.I.weapons[(int)vehicleDef.weapon].name);
			Kit.Txt(page, vehicleDef.blurb, 32, Kit.Paper, Kit.TL, new Vector2(114f, -232f), new Vector2(620f, 90f), TextAnchor.UpperLeft, display: false, shadow: true);
			float y = -345f;
			Stat("Armor", vehicleDef.armor / 330f);
			Stat("Speed", (vehicleDef.topSpeed - 20f) / 24f);
			Stat("Handling", (vehicleDef.turn - 1.2f) / 1.9f);
			Stat("Ramming", vehicleDef.ram * Mathf.Sqrt(vehicleDef.mass / 1500f) / 2.5f);
			y -= 20f;
			Kit.Txt(page, "Paint", 28, Kit.Paper, Kit.TL, new Vector2(114f, y), new Vector2(170f, 44f), TextAnchor.MiddleLeft, display: false, shadow: true);
			Button button = null;
			for (int i = 0; i < GameTuning.Paints.Length; i++)
			{
				int k = i;
				Image im = Kit.Img(page, "Tex/ui_panel", Color.white, Kit.TL, new Vector2(290 + i % 10 * 50, y), new Vector2(44f, 44f));
				im.raycastTarget = true;
				Button button2 = im.gameObject.AddComponent<Button>();
				ColorBlock colors = button2.colors;
				colors.normalColor = GameTuning.Paints[i];
				Color selectedColor = (colors.highlightedColor = Color.Lerp(GameTuning.Paints[i], Color.white, 0.55f));
				colors.selectedColor = selectedColor;
				button2.colors = colors;
				button2.onClick.AddListener(delegate
				{
					G.paint = k;
					PlayerPrefs.SetInt("paint" + G.car, k);
					G.ShowCar();
					AudioMan.UI("ui_ok", 0.4f);
					foreach (Transform item in page)
					{
						if (item.name == "PaintMark")
						{
							((RectTransform)item).anchoredPosition = new Vector2(290 + k * 50 + 10, im.rectTransform.anchoredPosition.y - 50f);
						}
					}
				});
			}
			Kit.Img(page, null, Kit.Paper, Kit.TL, new Vector2(290 + G.paint * 50 + 10, y - 50f), new Vector2(24f, 5f)).name = "PaintMark";
			y -= 96f;
			for (int num = 0; num < 6; num++)
			{
				int k2 = num;
				bool flag2 = GameManager.Unlocked(num);
				Button button3 = Kit.Btn(page, "", Kit.TL, new Vector2(110 + num % 3 * 206, y - (float)(num / 3 * 112)), new Vector2(196f, 104f), delegate
				{
					G.car = k2;
					G.paint = PlayerPrefs.GetInt("paint" + k2, k2);
					G.ShowCar();
					CarSelect();
				});
				Kit.Img(button3.transform, "Icons/car_" + num, flag2 ? Color.white : new Color(0.1f, 0.1f, 0.12f, 0.9f), Kit.CC, Vector2.zero, new Vector2(150f, 94f));
				if (!flag2)
				{
					Kit.Txt(button3.transform, GameTuning.I.vehicles[num].unlockCost + " CHROME", 24, Kit.Amber, Kit.BC, new Vector2(0f, 4f), new Vector2(180f, 28f), TextAnchor.MiddleCenter, display: true, shadow: true);
				}
				if (num == c)
				{
					Kit.Img(button3.transform, null, Kit.Amber, Kit.BC, new Vector2(0f, -2f), new Vector2(150f, 6f));
					button = button3;
				}
			}
			y -= 250f;
			Button button4 = null;
			int mh = GameManager.MaxHeat;
			G.heat = Mathf.Min(G.heat, mh);
			Text ht;
			if (mh > 0)
			{
				ht = null;
				ht = Kit.Txt(page, "", 26, Kit.Paper, Kit.TL, new Vector2(114f, y), new Vector2(330f, 40f), TextAnchor.MiddleLeft, display: false, shadow: true);
				Show();
				Kit.Btn(page, "<", Kit.TL, new Vector2(560f, y), new Vector2(60f, 40f), delegate
				{
					G.heat = Mathf.Max(0, G.heat - 1);
					Show();
				}, primary: false, 26);
				Kit.Btn(page, ">", Kit.TL, new Vector2(630f, y), new Vector2(60f, 40f), delegate
				{
					G.heat = Mathf.Min(mh, G.heat + 1);
					Show();
				}, primary: false, 26);
			}
			y -= 50f;
			if (flag)
			{
				button4 = Kit.Btn(page, "START RUN", Kit.TL, new Vector2(110f, y), new Vector2(402f, 74f), delegate
				{
					G.NewRun(UnityEngine.Random.Range(1, 99999999), daily: false);
				}, primary: true, 36);
			}
			else
			{
				button4 = Kit.Btn(page, ((GameManager.Chrome >= vehicleDef.unlockCost) ? "UNLOCK: " : "NEEDS CHROME: ") + vehicleDef.unlockCost, Kit.TL, new Vector2(110f, y), new Vector2(402f, 74f), delegate
				{
					if (GameManager.Buy(c))
					{
						AudioMan.UI("win", 0.6f);
						CarSelect();
					}
				}, primary: true, 36);
				button4.interactable = GameManager.Chrome >= vehicleDef.unlockCost;
			}
			Kit.Btn(page, "BACK", Kit.TL, new Vector2(524f, y), new Vector2(200f, 74f), Main);
			Focus(button4.interactable ? button4 : button);
			void Show()
			{
				ht.text = "Heat " + G.heat + ((G.heat > 0) ? (": tougher gang, +" + G.heat * 20 + "% chrome") : ": normal");
			}
			void Stat(string n, float v)
			{
				Kit.Txt(page, n, 28, Kit.Paper, Kit.TL, new Vector2(114f, y), new Vector2(170f, 34f), TextAnchor.MiddleLeft, display: false, shadow: true);
				Kit.Img(page, null, new Color(0f, 0f, 0f, 0.55f), Kit.TL, new Vector2(290f, y - 8f), new Vector2(400f, 18f));
				Kit.Img(page, null, Kit.Amber, Kit.TL, new Vector2(290f, y - 8f), new Vector2(400f * Mathf.Clamp01(v), 18f));
				y -= 46f;
			}
		}

		private Button Option(float y, string label, Func<string> val, Action<int> step)
		{
			Kit.Txt(page, label, 34, Kit.Paper, Kit.TL, new Vector2(114f, y), new Vector2(260f, 70f), TextAnchor.MiddleLeft, display: false, shadow: true);
			Text t = null;
			Button button = Kit.Btn(page, val(), Kit.TL, new Vector2(470f, y), new Vector2(400f, 70f), delegate
			{
				step(1);
				t.text = val();
			});
			t = button.transform.Find("Label").GetComponent<Text>();
			Kit.Btn(page, "<", Kit.TL, new Vector2(390f, y), new Vector2(70f, 70f), delegate
			{
				step(-1);
				t.text = val();
			});
			Kit.Btn(page, ">", Kit.TL, new Vector2(880f, y), new Vector2(70f, 70f), delegate
			{
				step(1);
				t.text = val();
			});
			return button;
		}

		private static Color NodeTint(NodeType t)
		{
			return t switch
			{
				NodeType.Repair => Kit.Green, 
				NodeType.Shop => Kit.Amber, 
				NodeType.Event => Kit.Blue, 
				NodeType.Boss => Kit.Red, 
				NodeType.Elite => new Color(1f, 0.35f, 0.85f), 
				NodeType.Fight => Kit.Paper, 
				_ => new Color(1f, 0.6f, 0.25f), 
			};
		}

		private void RunStrip()
		{
			RunState run = G.run;
			Transform p = Kit.Img(page, null, new Color(0.07f, 0.075f, 0.09f, 0.95f), Kit.BC, Vector2.zero, new Vector2(2600f, 150f)).transform;
			float maxHealth = run.MaxHealth;
			float num = 400f;
			Vector2 bL = Kit.BL;
			Kit.Txt(p, GameTuning.I.vehicles[run.car].name + "   " + Mathf.CeilToInt(maxHealth * run.hp) + " / " + Mathf.CeilToInt(maxHealth), 32, Kit.Paper, bL, new Vector2(num, 88f), new Vector2(420f, 44f), TextAnchor.MiddleLeft, display: true);
			Kit.Img(p, null, new Color(1f, 1f, 1f, 0.12f), bL, new Vector2(num, 64f), new Vector2(340f, 18f));
			Kit.Img(p, null, (run.hp > 0.5f) ? Kit.Green : ((run.hp > 0.25f) ? Kit.Amber : Kit.Red), bL, new Vector2(num, 64f), new Vector2(340f * run.hp, 18f));
			Kit.Txt(p, "SCRAP  " + run.scrap, 32, Kit.Amber, bL, new Vector2(num, 14f), new Vector2(340f, 44f), TextAnchor.MiddleLeft, display: true);
			float num2 = num + 390f;
			for (int i = 0; i < 6; i++)
			{
				if (run.weapons[i] != 0)
				{
					Kit.Img(p, "Icons/weapon_" + i, Color.white, bL, new Vector2(num2, 34f), new Vector2(104f, 78f));
					Kit.Txt(p, "LEVEL " + run.weapons[i], 22, Kit.Dim, bL, new Vector2(num2, 8f), new Vector2(104f, 28f), TextAnchor.MiddleCenter);
					num2 += 116f;
				}
			}
			num2 = num + 770f;
			List<string> list = new List<string>();
			foreach (string up in run.ups)
			{
				if (!list.Contains(up))
				{
					list.Add(up);
				}
			}
			StringBuilder stringBuilder = new StringBuilder();
			foreach (string item in list)
			{
				Upgrade upgrade = Upgrade.Get(item);
				int num3 = run.Count(item);
				stringBuilder.Append("<color=#" + ColorUtility.ToHtmlStringRGB(Upgrade.Tint(upgrade.rarity)) + ">" + upgrade.name + ((num3 > 1) ? (" x" + num3) : "") + "</color>    ");
			}
			Kit.Txt(p, (list.Count == 0) ? "No upgrades yet" : stringBuilder.ToString(), (list.Count > 14) ? 20 : 24, Kit.Dim, bL, new Vector2(num2, 6f), new Vector2(1010f, 138f));
		}

		public void Map()
		{
			New(null, 0.8f);
			RunState run = G.run;
			Header("ACT " + (run.act + 1) + "   " + Arena.Names[run.act], (run.daily ? "Daily run   ·   " : "") + "Seed " + run.seed + ((run.heat > 0) ? ("   ·   Heat " + run.heat) : "") + (run.bet ? "   ·   <color=#F9AC13>Bet placed: next fight pays double</color>" : ""));
			RunStrip();
			MapNode[,] map = G.map;
			Button button = null;
			for (int i = 0; i < 7; i++)
			{
				for (int j = 0; j < 5; j++)
				{
					MapNode mapNode = map[i, j];
					if (mapNode == null)
					{
						continue;
					}
					foreach (int item in mapNode.next)
					{
						Vector2 vector = At(i, j);
						Vector2 vector2 = At(i + 1, item);
						Vector2 vector3 = vector2 - vector;
						bool flag = i < run.path.Count - 1 && run.path[i] == j && run.path[i + 1] == item;
						bool flag2 = i == run.row && j == run.col;
						Kit.Img(page, null, flag ? Kit.Amber : (flag2 ? Kit.Paper : new Color(1f, 1f, 1f, 0.16f)), Kit.CC, (vector + vector2) / 2f, new Vector2(vector3.magnitude - 96f, (flag || flag2) ? 7 : 4)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector3.y, vector3.x) * 57.29578f);
					}
				}
			}
			Text tip = Kit.Txt(page, "", 32, Kit.Paper, Kit.BC, new Vector2(0f, 166f), new Vector2(1500f, 44f), TextAnchor.MiddleCenter);
			for (int k = 0; k < 7; k++)
			{
				for (int l = 0; l < 5; l++)
				{
					MapNode n = map[k, l];
					if (n == null)
					{
						continue;
					}
					bool num = G.CanEnter(n);
					bool flag3 = k < run.path.Count && run.path[k] == l;
					float num2 = ((n.type == NodeType.Boss) ? 132 : 88);
					Color color = NodeTint(n.type);
					if (num)
					{
						Button button2 = Kit.Btn(page, "", Kit.CC, At(k, l), new Vector2(num2, num2), delegate
						{
							G.Enter(n);
						});
						Image icon = Kit.Img(button2.transform, "Tex/ui_node_" + Icon[(int)n.type], color, Kit.CC, Vector2.zero, Vector2.one * num2 * 0.66f);
						button2.name = "Node" + l;
						HoverSelect component = button2.GetComponent<HoverSelect>();
						component.icon = icon;
						component.iconTint = color;
						component.tip = tip;
						component.tipText = TypeName[(int)n.type];
						button2.gameObject.AddComponent<Pulse>();
						if (button == null)
						{
							button = button2;
						}
					}
					else
					{
						if (flag3)
						{
							Kit.Img(page, "Tex/ui_disc", new Color(0.976f, 0.675f, 0.075f, 0.25f), Kit.CC, At(k, l), Vector2.one * num2 * 1.1f);
						}
						color.a = (flag3 ? 1f : ((k <= run.row) ? 0.13f : 0.42f));
						Kit.Img(page, "Tex/ui_node_" + Icon[(int)n.type], color, Kit.CC, At(k, l), Vector2.one * num2 * 0.66f);
					}
				}
			}
			Kit.Btn(page, "SAVE AND QUIT", Kit.TR, new Vector2(-60f, -60f), new Vector2(300f, 64f), G.ShowMenu, primary: false, 28);
			if ((bool)button)
			{
				Focus(button);
			}
			static Vector2 At(int row, int col)
			{
				return new Vector2(-690 + row * 225, (2 - col) * 118 - 8);
			}
		}

		private Button Card(Offer o, Vector2 pos, Action a, int price = 0)
		{
			Button button = Kit.Btn(page, "", Kit.CC, pos, new Vector2(390f, 440f), a);
			Transform p = button.transform;
			Color c = ((o.up != null) ? Upgrade.Tint(o.up.rarity) : new Color(0.95f, 0.35f, 0.25f));
			Kit.Img(p, null, c, Kit.TC, new Vector2(0f, -26f), new Vector2(342f, 128f));
			if (o.up == null)
			{
				Kit.Img(p, "Icons/weapon_" + o.weapon, Color.white, Kit.TC, new Vector2(-100f, -42f), new Vector2(124f, 93f));
				Kit.Txt(p, o.Name, 34, new Color(0.07f, 0.075f, 0.09f), Kit.TC, new Vector2(62f, -26f), new Vector2(200f, 128f), TextAnchor.MiddleCenter, display: true);
			}
			else
			{
				Kit.Txt(p, o.Name, 42, new Color(0.07f, 0.075f, 0.09f), Kit.TC, new Vector2(0f, -26f), new Vector2(326f, 128f), TextAnchor.MiddleCenter, display: true);
			}
			Text label = Kit.Txt(p, o.Text(G.run), 33, Kit.Paper, Kit.CC, new Vector2(0f, -44f), new Vector2(330f, 200f), TextAnchor.MiddleCenter);
			Kit.Txt(p, (price > 0) ? (price + " SCRAP") : o.Tag(G.run), (price > 0) ? 34 : 24, (price > 0) ? Kit.Amber : Kit.Dim, Kit.BC, new Vector2(0f, 20f), new Vector2(340f, 44f), TextAnchor.MiddleCenter, price > 0);
			button.GetComponent<HoverSelect>().label = label;
			return button;
		}

		public void Reward(string title, string sub, float luck)
		{
			New(null, 0.78f);
			Header(title, sub);
			RunStrip();
			RunState r = G.run;
			List<Offer> list = r.Offers(3, 100 + r.rerolls * 13, luck, r.Depth < 3 && r.WeaponCount < 2);
			for (int i = 0; i < list.Count; i++)
			{
				Offer o = list[i];
				Button b = Card(o, new Vector2((i - 1) * 430, 10f), delegate
				{
					r.Take(o);
					AudioMan.UI("pickup");
					G.Leave();
				});
				if (i == list.Count / 2)
				{
					Focus(b);
				}
			}
			int cost = 15 + r.rerolls * 15;
			Kit.Btn(page, "REROLL: " + cost + " SCRAP", Kit.BC, new Vector2(-180f, 170f), new Vector2(340f, 60f), delegate
			{
				r.scrap -= cost;
				r.rerolls++;
				Reward(title, sub, luck);
			}, primary: false, 28).interactable = r.scrap >= cost;
			Kit.Btn(page, "SKIP: +20 SCRAP", Kit.BC, new Vector2(180f, 170f), new Vector2(340f, 60f), delegate
			{
				r.scrap += 20;
				G.Leave();
			}, primary: false, 28);
		}

		public void Shop()
		{
			stock = G.run.Offers(4, 500, 0.12f, weaponFirst: true);
			patched = false;
			ShopPage();
		}

		private void ShopPage()
		{
			New(null, 0.8f);
			RunState r = G.run;
			Header("SCRAPYARD SHOP", "Everything is for sale. Nothing is refundable.");
			RunStrip();
			Button button = null;
			for (int i = 0; i < 4; i++)
			{
				Offer o = stock[i];
				if (o == null)
				{
					Kit.Txt(page, "SOLD", 60, Kit.Dim, Kit.CC, new Vector2(((float)i - 1.5f) * 415f, 10f), new Vector2(380f, 440f), TextAnchor.MiddleCenter, display: true);
					continue;
				}
				int k = i;
				Button button2 = Card(o, new Vector2(((float)i - 1.5f) * 415f, 10f), delegate
				{
					r.scrap -= o.price;
					r.Take(o);
					stock[k] = null;
					AudioMan.UI("pickup");
					ShopPage();
				}, o.price);
				button2.interactable = r.scrap >= o.price && (o.up != null || r.weapons[o.weapon] > 0 || r.WeaponCount < 3);
				if (button2.interactable && button == null)
				{
					button = button2;
				}
			}
			int pc = 30 + r.act * 10;
			Kit.Btn(page, patched ? "REPAIRED" : ("REPAIR 35%: " + pc + " SCRAP"), Kit.BC, new Vector2(-200f, 170f), new Vector2(380f, 60f), delegate
			{
				r.scrap -= pc;
				r.Heal(0.35f);
				patched = true;
				AudioMan.UI("health");
				ShopPage();
			}, primary: false, 28).interactable = !patched && r.scrap >= pc && r.hp < 0.99f;
			Button button3 = Kit.Btn(page, "DRIVE ON", Kit.BC, new Vector2(200f, 170f), new Vector2(380f, 60f), G.Leave, primary: true, 30);
			Focus(button ? button : button3);
		}

		public void Repair()
		{
			New(null, 0.8f);
			RunState r = G.run;
			Header("REPAIR BAY", "The boss is next. You have time for one job.");
			RunStrip();
			Focus(Kit.Btn(page, "REPAIR 45% ARMOR", Kit.TL, new Vector2(110f, -270f), new Vector2(760f, 78f), delegate
			{
				r.Heal(0.45f);
				AudioMan.UI("health");
				G.Leave();
			}, primary: true, 34, TextAnchor.MiddleLeft));
			float num = -366f;
			for (int num2 = 0; num2 < 6; num2++)
			{
				if (r.weapons[num2] != 0 && r.weapons[num2] < 4)
				{
					int k = num2;
					Kit.Btn(page, "TUNE " + GameTuning.I.weapons[num2].name + ": LEVEL " + r.weapons[num2] + " TO " + (r.weapons[num2] + 1), Kit.TL, new Vector2(110f, num), new Vector2(760f, 78f), delegate
					{
						r.weapons[k]++;
						AudioMan.UI("pickup");
						G.Leave();
					}, primary: false, 34, TextAnchor.MiddleLeft);
					num -= 96f;
				}
			}
		}

		public void Event(RoadEvent e)
		{
			New(null, 0.8f);
			RunState r = G.run;
			Header(e.title);
			RunStrip();
			Kit.Txt(page, e.text, 38, Kit.Paper, Kit.TL, new Vector2(114f, -210f), new Vector2(1150f, 170f), TextAnchor.UpperLeft);
			float num = -410f;
			Button button = null;
			Choice[] choices = e.choices;
			foreach (Choice choice in choices)
			{
				Choice k = choice;
				Button button2 = Kit.Btn(page, choice.label, Kit.TL, new Vector2(110f, num), new Vector2(1000f, 78f), delegate
				{
					Outcome(e.title, k.act(r, r.Rng(700)));
				}, primary: false, 32, TextAnchor.MiddleLeft);
				button2.interactable = choice.can == null || choice.can(r);
				if (button2.interactable && button == null)
				{
					button = button2;
				}
				num -= 92f;
			}
			Focus(button);
		}

		private void Outcome(string title, string text)
		{
			New(null, 0.8f);
			Header(title);
			RunStrip();
			Kit.Txt(page, text, 40, Kit.Paper, Kit.TL, new Vector2(114f, -210f), new Vector2(1150f, 220f), TextAnchor.UpperLeft);
			Focus(Kit.Btn(page, "DRIVE ON", Kit.TL, new Vector2(110f, -450f), new Vector2(400f, 78f), G.Leave, primary: true));
		}

		private void Controls(Action b)
		{
			New(b, 0.72f);
			Header("CONTROLS");
			string[,] array = new string[11, 3]
			{
				{ "Drive / steer", "WASD or arrows", "RT, LT / left stick" },
				{ "Machine gun", "Left click or J", "RB" },
				{ "Man the roof gun", "Hold right click or K", "Hold LB" },
				{ "Aim and fire roof gun", "Mouse, left click", "Right stick, RB" },
				{ "Change weapon", "Q, E, wheel or 1-3", "D-pad left / right" },
				{ "Drop mine", "F", "Y" },
				{ "Turbo", "Left shift", "A" },
				{ "Drift", "Space", "X" },
				{ "Jump", "C", "B" },
				{ "Look back", "R or middle click", "Right stick click" },
				{ "Pause", "Esc", "Start" }
			};
			Kit.Txt(page, "Keyboard and mouse", 28, Kit.Amber, Kit.TL, new Vector2(520f, -200f), new Vector2(480f, 40f));
			Kit.Txt(page, "Gamepad", 28, Kit.Amber, Kit.TL, new Vector2(1000f, -200f), new Vector2(480f, 40f));
			for (int i = 0; i < 11; i++)
			{
				float y = -240 - i * 51;
				Kit.Img(page, null, new Color(1f, 1f, 1f, (i % 2 == 0) ? 0.05f : 0f), Kit.TL, new Vector2(100f, y), new Vector2(1320f, 51f));
				Kit.Txt(page, array[i, 0], 32, Kit.Paper, Kit.TL, new Vector2(120f, y), new Vector2(380f, 54f));
				Kit.Txt(page, array[i, 1], 32, Kit.Paper, Kit.TL, new Vector2(520f, y), new Vector2(460f, 54f));
				Kit.Txt(page, array[i, 2], 32, Kit.Paper, Kit.TL, new Vector2(1000f, y), new Vector2(460f, 54f));
			}
			Kit.Txt(page, "Ram with your nose: the plow or spikes hurt most at full speed. You can keep driving while you aim the roof gun.", 28, Kit.Dim, Kit.TL, new Vector2(114f, -808f), new Vector2(1400f, 40f));
			Focus(Kit.Btn(page, "BACK", Kit.TL, new Vector2(110f, -880f), new Vector2(300f, 78f), b));
		}

		private void Settings(Action b)
		{
			New(b, 0.72f);
			Header("SETTINGS");
			Focus(Option(-240f, "Master volume", () => P(AudioMan.MasterVol), delegate(int s)
			{
				AudioMan.MasterVol = S(AudioMan.MasterVol, s);
			}));
			Option(-326f, "Music", () => P(AudioMan.MusicVol), delegate(int s)
			{
				AudioMan.MusicVol = S(AudioMan.MusicVol, s);
			});
			Option(-412f, "Screen shake", () => P(ChaseCamera.ShakeScale), delegate(int s)
			{
				ChaseCamera.ShakeScale = S(ChaseCamera.ShakeScale, s);
			});
			Option(-498f, "Display", () => (!Screen.fullScreen) ? "WINDOWED" : "FULLSCREEN", delegate
			{
				Screen.fullScreen = !Screen.fullScreen;
			});
			Option(-584f, "V-sync", () => (QualitySettings.vSyncCount <= 0) ? "OFF" : "ON", delegate
			{
				QualitySettings.vSyncCount = ((QualitySettings.vSyncCount <= 0) ? 1 : 0);
			});
			Option(-670f, "Aim speed", () => P(GameInput.AimSpeed), delegate(int s)
			{
				GameInput.AimSpeed = Mathf.Clamp(Mathf.Round(GameInput.AimSpeed * 10f + (float)s) / 10f, 0.2f, 3f);
			});
			Option(-756f, "Aim up and down", () => (!GameInput.InvertY) ? "NORMAL" : "INVERTED", delegate
			{
				GameInput.InvertY = !GameInput.InvertY;
			});
			Option(-842f, "Roof gun view", () => (!GameInput.ToggleTurret) ? "HOLD" : "TOGGLE", delegate
			{
				GameInput.ToggleTurret = !GameInput.ToggleTurret;
			});
			Kit.Btn(page, "BACK", Kit.TL, new Vector2(110f, -950f), new Vector2(300f, 78f), b);
			static string P(float v)
			{
				return Mathf.RoundToInt(v * 100f) + "%";
			}
			static float S(float v, int s)
			{
				v = Mathf.Round(v * 10f + (float)s) / 10f;
				if (!(v > 1.01f))
				{
					if (!(v < -0.01f))
					{
						return v;
					}
					return 1f;
				}
				return 0f;
			}
		}

		public void PauseScreen()
		{
			New(null, 0.72f);
			Header("PAUSED", G.enc ? (G.enc.Title + "   ·   " + G.enc.Brief) : "");
			RunStrip();
			float y = -270f;
			Button b = B("RESUME", Resume, p: true);
			B("CONTROLS", delegate
			{
				Controls(PauseScreen);
			});
			B("SETTINGS", delegate
			{
				Settings(PauseScreen);
			});
			B("QUIT TO MENU", G.ShowMenu);
			B("ABANDON RUN", delegate
			{
				Hide();
				G.Abandon();
			});
			Focus(b);
			Kit.Txt(page, "Quitting to the menu keeps your run. You restart this fight when you continue.", 28, Kit.Dim, Kit.TL, new Vector2(570f, -528f), new Vector2(900f, 74f));
			Button B(string s, Action a, bool p = false)
			{
				Button result = Kit.Btn(page, s, Kit.TL, new Vector2(110f, y), new Vector2(430f, 74f), a, p, 36, TextAnchor.MiddleLeft);
				y -= 86f;
				return result;
			}
		}

		public void Resume()
		{
			Hide();
			G.Pause(on: false);
		}

		public void Results(bool win, string by)
		{
			New(G.ShowMenu, 0.78f);
			RunState run = G.run;
			Header(win ? "THE ROAD IS YOURS" : "RUN OVER", win ? ("All three bosses wrecked." + ((run.heat < 5) ? (" Heat " + (run.heat + 1) + " unlocked.") : "")) : ("Act " + (run.act + 1) + ", stop " + (Mathf.Max(0, run.row) + 1) + ". Taken out by " + by + "."));
			ChromeBadge();
			RunStrip();
			string[] array = new string[8]
			{
				"Rivals wrecked",
				run.kills.ToString(),
				"Fights won",
				run.fights.ToString(),
				"Time driving",
				Mathf.FloorToInt(run.time / 60f) + ":" + Mathf.FloorToInt(run.time % 60f).ToString("00"),
				"Chrome earned",
				"+" + G.chromeEarned
			};
			for (int i = 0; i < 4; i++)
			{
				Kit.Txt(page, array[i * 2], 36, Kit.Dim, Kit.TL, new Vector2(114f, -260 - i * 60), new Vector2(340f, 56f));
				Kit.Txt(page, array[i * 2 + 1], 48, (i == 3) ? Kit.Amber : Kit.Paper, Kit.TL, new Vector2(460f, -260 - i * 60), new Vector2(340f, 56f), TextAnchor.MiddleLeft, display: true);
			}
			Focus(Kit.Btn(page, "NEW RUN", Kit.TL, new Vector2(110f, -540f), new Vector2(430f, 78f), delegate
			{
				G.ShowMenu();
				CarSelect();
			}, primary: true));
			Kit.Btn(page, "MAIN MENU", Kit.TL, new Vector2(110f, -632f), new Vector2(430f, 78f), G.ShowMenu);
		}
	}
}
