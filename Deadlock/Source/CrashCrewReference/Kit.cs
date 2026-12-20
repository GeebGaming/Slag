using System;
using UnityEngine;
using UnityEngine.UI;

namespace CrashCrew
{
	public static class Kit
	{
		public static readonly Color Ink = new Color(0.07f, 0.075f, 0.09f, 0.86f);

		public static readonly Color Paper = new Color(0.95f, 0.93f, 0.88f);

		public static readonly Color Dim = new Color(0.95f, 0.93f, 0.88f, 0.6f);

		public static readonly Color Amber = new Color(0.976f, 0.675f, 0.075f);

		public static readonly Color Red = new Color(0.905f, 0.2f, 0.16f);

		public static readonly Color Green = new Color(0.25f, 0.85f, 0.45f);

		public static readonly Color Blue = new Color(0.3f, 0.65f, 1f);

		public static readonly Vector2 BL = Vector2.zero;

		public static readonly Vector2 BR = new Vector2(1f, 0f);

		public static readonly Vector2 TL = new Vector2(0f, 1f);

		public static readonly Vector2 TR = Vector2.one;

		public static readonly Vector2 CC = new Vector2(0.5f, 0.5f);

		public static readonly Vector2 TC = new Vector2(0.5f, 1f);

		public static readonly Vector2 BC = new Vector2(0.5f, 0f);

		public static readonly Vector2 LC = new Vector2(0f, 0.5f);

		public static Canvas MakeCanvas(string n, int order, Transform parent)
		{
			GameObject gameObject = new GameObject(n);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			Canvas canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = order;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			canvasScaler.matchWidthOrHeight = 0.5f;
			gameObject.AddComponent<GraphicRaycaster>();
			return canvas;
		}

		public static RectTransform Rect(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size)
		{
			RectTransform obj = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
			obj.SetParent(p, worldPositionStays: false);
			Vector2 vector = (obj.pivot = a);
			Vector2 anchorMin = (obj.anchorMax = vector);
			obj.anchorMin = anchorMin;
			obj.anchoredPosition = pos;
			obj.sizeDelta = size;
			return obj;
		}

		public static RectTransform Fill(Transform p, string n)
		{
			RectTransform rectTransform = Rect(p, n, CC, Vector2.zero, Vector2.zero);
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.sizeDelta = Vector2.zero;
			return rectTransform;
		}

		public static Image Img(Transform p, string spr, Color c, Vector2 a, Vector2 pos, Vector2 size)
		{
			Image image = Rect(p, "Img", a, pos, size).gameObject.AddComponent<Image>();
			image.color = c;
			image.raycastTarget = false;
			if (spr != null)
			{
				bool flag = spr == "Tex/ui_panel";
				image.sprite = Assets.Spr(spr, flag ? 20 : 0);
				if (flag)
				{
					image.type = Image.Type.Sliced;
					image.pixelsPerUnitMultiplier = 1.4f;
				}
			}
			return image;
		}

		public static Text Txt(Transform p, string s, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, TextAnchor al = TextAnchor.MiddleLeft, bool display = false, bool shadow = false)
		{
			Text text = Rect(p, "Txt", a, pos, box).gameObject.AddComponent<Text>();
			text.text = s;
			text.font = (display ? Assets.Display : Assets.Body);
			text.fontSize = size;
			text.color = c;
			text.alignment = al;
			text.raycastTarget = false;
			text.horizontalOverflow = HorizontalWrapMode.Wrap;
			text.verticalOverflow = VerticalWrapMode.Overflow;
			if (shadow)
			{
				Shadow shadow2 = text.gameObject.AddComponent<Shadow>();
				shadow2.effectColor = new Color(0f, 0f, 0f, 0.75f);
				shadow2.effectDistance = new Vector2(2f, -2f);
			}
			return text;
		}

		public static Button Btn(Transform p, string label, Vector2 a, Vector2 pos, Vector2 size, Action act, bool primary = false, int font = 34, TextAnchor al = TextAnchor.MiddleCenter)
		{
			Image image = Img(p, "Tex/ui_panel", Color.white, a, pos, size);
			image.raycastTarget = true;
			image.name = label;
			Button button = image.gameObject.AddComponent<Button>();
			ColorBlock colors = button.colors;
			colors.normalColor = (primary ? new Color(0.78f, 0.16f, 0.12f) : new Color(0.13f, 0.14f, 0.165f, 0.94f));
			Color highlightedColor = (colors.selectedColor = Amber);
			colors.highlightedColor = highlightedColor;
			colors.pressedColor = Paper;
			colors.disabledColor = new Color(0.13f, 0.14f, 0.165f, 0.4f);
			colors.fadeDuration = 0.06f;
			button.colors = colors;
			Text text = Txt(image.transform, label, font, Paper, CC, Vector2.zero, size - new Vector2(44f, 0f), al, display: true);
			text.name = "Label";
			button.onClick.AddListener(delegate
			{
				AudioMan.UI("ui_ok", 0.5f);
				act();
			});
			image.gameObject.AddComponent<HoverSelect>().label = text;
			return button;
		}
	}
}
