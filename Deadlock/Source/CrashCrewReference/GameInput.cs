using UnityEngine;
using UnityEngine.InputSystem;

namespace CrashCrew
{
	public static class GameInput
	{
		public static bool GamepadActive;

		private static Gamepad Pad => Gamepad.current;

		public static float Throttle
		{
			get
			{
				float num = ((K(Key.W) || K(Key.UpArrow)) ? 1 : 0) - ((K(Key.S) || K(Key.DownArrow)) ? 1 : 0);
				if (Pad != null)
				{
					num += Pad.rightTrigger.ReadValue() - Pad.leftTrigger.ReadValue();
				}
				return Mathf.Clamp(num, -1f, 1f);
			}
		}

		public static float Steer
		{
			get
			{
				float num = ((K(Key.D) || K(Key.RightArrow)) ? 1 : 0) - ((K(Key.A) || K(Key.LeftArrow)) ? 1 : 0);
				if (Pad != null)
				{
					float num2 = Pad.leftStick.x.ReadValue();
					num += Mathf.Sign(num2) * num2 * num2 * 0.4f + num2 * 0.6f;
				}
				return Mathf.Clamp(num, -1f, 1f);
			}
		}

		public static bool Drift
		{
			get
			{
				if (!K(Key.Space))
				{
					if (Pad != null)
					{
						return Pad.buttonWest.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool Turbo
		{
			get
			{
				if (!K(Key.LeftShift))
				{
					if (Pad != null)
					{
						return Pad.buttonSouth.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool Jump
		{
			get
			{
				if (!K(Key.C))
				{
					if (Pad != null)
					{
						return Pad.buttonEast.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool Gun
		{
			get
			{
				if ((Mouse.current == null || !Mouse.current.leftButton.isPressed) && !K(Key.J))
				{
					if (Pad != null)
					{
						return Pad.rightShoulder.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool Turret
		{
			get
			{
				if ((Mouse.current == null || !Mouse.current.rightButton.isPressed) && !K(Key.K))
				{
					if (Pad != null)
					{
						return Pad.leftShoulder.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool TurretDown
		{
			get
			{
				if (!KD(Key.K) && (Mouse.current == null || !Mouse.current.rightButton.wasPressedThisFrame))
				{
					if (Pad != null)
					{
						return Pad.leftShoulder.wasPressedThisFrame;
					}
					return false;
				}
				return true;
			}
		}

		public static float AimSpeed
		{
			get
			{
				return PlayerPrefs.GetFloat("aim", 1f);
			}
			set
			{
				PlayerPrefs.SetFloat("aim", value);
			}
		}

		public static bool InvertY
		{
			get
			{
				return PlayerPrefs.GetInt("inverty", 0) == 1;
			}
			set
			{
				PlayerPrefs.SetInt("inverty", value ? 1 : 0);
			}
		}

		public static bool ToggleTurret
		{
			get
			{
				return PlayerPrefs.GetInt("toggleturret", 0) == 1;
			}
			set
			{
				PlayerPrefs.SetInt("toggleturret", value ? 1 : 0);
			}
		}

		public static Vector2 Aim
		{
			get
			{
				Vector2 result = ((Mouse.current != null) ? (Mouse.current.delta.ReadValue() * GameTuning.I.mouseAim) : Vector2.zero);
				if (Pad != null)
				{
					Vector2 vector = Pad.rightStick.ReadValue();
					float magnitude = vector.magnitude;
					if (magnitude > 0.12f)
					{
						result += vector * Mathf.Pow(magnitude, 0.8f) * GameTuning.I.stickAim * new Vector2(1f, 0.7f) * Time.deltaTime;
					}
				}
				result *= AimSpeed;
				if (InvertY)
				{
					result.y = 0f - result.y;
				}
				return result;
			}
		}

		public static bool MineDown
		{
			get
			{
				if (!KD(Key.F) && !KD(Key.L))
				{
					if (Pad != null)
					{
						return Pad.buttonNorth.wasPressedThisFrame;
					}
					return false;
				}
				return true;
			}
		}

		public static bool LookBack
		{
			get
			{
				if (!K(Key.R) && (Mouse.current == null || !Mouse.current.middleButton.isPressed))
				{
					if (Pad != null)
					{
						return Pad.rightStickButton.isPressed;
					}
					return false;
				}
				return true;
			}
		}

		public static bool PauseDown
		{
			get
			{
				if (!KD(Key.Escape))
				{
					if (Pad != null)
					{
						return Pad.startButton.wasPressedThisFrame;
					}
					return false;
				}
				return true;
			}
		}

		public static bool BackDown
		{
			get
			{
				if (!KD(Key.Escape))
				{
					if (Pad != null)
					{
						return Pad.buttonEast.wasPressedThisFrame;
					}
					return false;
				}
				return true;
			}
		}

		public static int Cycle
		{
			get
			{
				int num = 0;
				if (KD(Key.E))
				{
					num++;
				}
				if (KD(Key.Q))
				{
					num--;
				}
				if (Mouse.current != null)
				{
					float num2 = Mouse.current.scroll.y.ReadValue();
					if (num2 > 0.1f)
					{
						num--;
					}
					else if (num2 < -0.1f)
					{
						num++;
					}
				}
				if (Pad != null)
				{
					if (Pad.dpad.right.wasPressedThisFrame)
					{
						num++;
					}
					if (Pad.dpad.left.wasPressedThisFrame)
					{
						num--;
					}
				}
				return num;
			}
		}

		public static int Slot
		{
			get
			{
				for (int i = 0; i < 3; i++)
				{
					if (KD((Key)(41 + i)))
					{
						return i;
					}
				}
				return -1;
			}
		}

		private static bool K(Key k)
		{
			return Keyboard.current?[k].isPressed ?? false;
		}

		private static bool KD(Key k)
		{
			return Keyboard.current?[k].wasPressedThisFrame ?? false;
		}

		public static void Poll()
		{
			if (Pad != null && (Pad.leftStick.ReadValue().sqrMagnitude > 0.1f || Pad.buttonSouth.isPressed || Pad.rightTrigger.ReadValue() > 0.2f || Pad.dpad.ReadValue().sqrMagnitude > 0.1f))
			{
				GamepadActive = true;
			}
			else if ((Keyboard.current != null && Keyboard.current.anyKey.isPressed) || (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f))
			{
				GamepadActive = false;
			}
		}
	}
}
