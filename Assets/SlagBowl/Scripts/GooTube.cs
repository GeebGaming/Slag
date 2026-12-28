using UnityEngine;
using UnityEngine.UI;

namespace SlagBowl
{
    /// <summary>The trail tank on the fight display: a glass tube of green liquid that bubbles, sloshes as the car swerves, and drains while the trail pours.</summary>
    public class GooTube
    {
        const float W = 92, H = 184; readonly RawImage img; readonly Material mat; float clock, tilt, swing, stir, fill = 1, ready = 1; Vector3 was; Slick last;
        public GooTube(Transform parent)
        {
            var r = Kit.Rect(parent, "Trail tank", Kit.BR, Vector2.zero, new Vector2(W, H)); img = r.gameObject.AddComponent<RawImage>(); img.raycastTarget = false; mat = new Material(Resources.Load<Shader>("Shaders/Tube")) { name = "Trail tank" }; mat.SetVector("_Size", new Vector4(W, H)); img.material = mat; r.pivot = Kit.CC; img.gameObject.SetActive(false);
        }
        public void Show(Vehicle p, Vector2 at, float dt)
        {
            var s = p.slick; bool on = s; if (img.gameObject.activeSelf != on) img.gameObject.SetActive(on); if (!on) { last = null; return; }
            img.rectTransform.anchoredPosition = at; var T = GameTuning.I; var now = p.car.Body.linearVelocity; if (last != s) { last = s; was = now; fill = s.Tank; }
            if (dt > 1e-5f) { float push = Mathf.Clamp(Vector3.Dot(now - was, p.transform.right) / dt, -45, 45); was = now; swing += ((push * .011f - tilt) * 110 - swing * 5.5f) * Mathf.Min(dt, .033f); tilt = Mathf.Clamp(tilt + swing * Mathf.Min(dt, .033f), -.5f, .5f); }
            float want = s.Pouring ? 1 : s.Tank < 1 ? .5f : .2f; want = Mathf.Clamp01(want + Mathf.Abs(swing) * .12f); stir = Mathf.Lerp(stir, want, 1 - Mathf.Exp(-dt * 5)); clock += dt * (.55f + 1.5f * stir); if (clock > 900) clock = 0; fill = Mathf.Lerp(fill, s.Tank, 1 - Mathf.Exp(-dt * 14)); ready = Mathf.MoveTowards(ready, s.Pouring || s.Tank >= T.trailStart ? 1 : .15f, dt * 3);
            mat.SetFloat("_Fill", fill); mat.SetFloat("_Mark", T.trailStart); mat.SetFloat("_Tilt", tilt); mat.SetFloat("_Stir", stir); mat.SetFloat("_Clock", clock); mat.SetFloat("_Ready", ready);
        }
    }
}
