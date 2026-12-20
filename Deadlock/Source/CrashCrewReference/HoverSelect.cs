using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CrashCrew
{
	public class HoverSelect : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, ISelectHandler, IDeselectHandler
	{
		public Text label;

		public Text tip;

		public Image icon;

		public Color iconTint;

		public string tipText;

		public void OnPointerEnter(PointerEventData e)
		{
			if (GetComponent<Button>().interactable)
			{
				EventSystem.current.SetSelectedGameObject(base.gameObject);
			}
		}

		public void OnSelect(BaseEventData e)
		{
			if ((bool)label)
			{
				label.color = new Color(0.07f, 0.075f, 0.09f);
			}
			if ((bool)icon)
			{
				icon.color = new Color(0.07f, 0.075f, 0.09f);
			}
			if ((bool)tip)
			{
				tip.text = tipText;
			}
			AudioMan.UI("ui_move", 0.3f);
		}

		public void OnDeselect(BaseEventData e)
		{
			if ((bool)label)
			{
				label.color = Kit.Paper;
			}
			if ((bool)icon)
			{
				icon.color = iconTint;
			}
		}

		private void OnDisable()
		{
			if ((bool)label)
			{
				label.color = Kit.Paper;
			}
		}
	}
}
