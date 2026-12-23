using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>
    /// The scene before the last fight, "BRING ME THE MECH": about a minute, played by the same machinery as the opening (Intro.cs) after
    /// the third boss is wrecked. Link has beaten all three bosses; Magnus Vance loses his temper on live television and comes for him in a mech.
    /// Edit it the same way: lines, people, cars, shots and sounds are all here, times are seconds from the start of this scene.
    /// The voice lines are listed at the end of Docs/IntroRecordingSheet.md. Preview: Crash Crew → Preview Final Boss Cutscene.
    /// </summary>
    public partial class Intro
    {
        /// <summary>The mech hits the ground, starts walking, and Link floors it.</summary>
        const float MechLand = 37.4f, MechWalk = 41.2f, Launch = 57.2f;

        static readonly Line[] FinaleLines =
        {
            L(.8f, "CHIP", "CHIP_005", "The Foreman... WRECKED! The Harbormaster... WRECKED! The Landlord... EVICTED! Link Derby has beaten ALL THREE!"),
            L(8.8f, "LINK", "LINK_013", "Well, Loretta. That's that. Let's get you home."),
            L(12.7f, "LORETTA", "SFX_CREAK_SOFT", "*relieved creak*"),
            L(14.9f, "MAGNUS", "MAGNUS_007", "No. No, no, NO! Three bosses! I paid for three bosses... and he PARKED on them!"),
            L(21.3f, "DWAYNE", "DWAYNE_004", "Technically, boss, we still owe the Landlord for—"),
            L(24.4f, "MAGNUS", "MAGNUS_008", "DWAYNE!"),
            L(25.9f, "MAGNUS", "MAGNUS_009", "Derby thinks he's won. Fine. No more cars. No more bosses. Bring me... THE MECH."),
            L(32.3f, "DWAYNE", "DWAYNE_005", "The mech?! Boss, we're still making payments on the mech!"),
            L(38.8f, "ROSA", "ROSA_004", "...Big."),
            L(40.9f, "MAGNUS", "MAGNUS_010", "I'll melt you down, Derby! You, that rust bucket... and every last gram of your precious LADY!"),
            L(48.3f, "LINK", "LINK_014", "Close your eyes, Loretta. This won't be pretty."),
            L(52.2f, "LORETTA", "SFX_CREAK_OFFENDED", "*furious creak*"),
            L(54, "LINK", "LINK_015", "...Or watch. Watching's fine."),
        };

        static Actor[] FinalePeople()
        {
            return new[]
            {
                new Actor { id = "link", model = "male-b", hair = new Color(.78f, .78f, .76f), aviators = true, robe = true, beats = new[] { B(0, Bowl, 0, 0, 0, 0, "drive", 0, "sb26") } },
                new Actor { id = "chip", model = "male-a", headset = true, shown = R(0, 14), beats = new[] { B(0, Bowl, 0, 8.4f, -52.6f, 0, "emote-yes") } },
                new Actor { id = "magnus", model = "male-d", fur = true, aviators = true, shown = R(0, 40.4f), beats = new[] {
                    B(0, Bowl, -1, 0, 8, 180, "emote-no"), B(24.2f, Bowl, -1, 0, 8, 130, "idle"), B(25.8f, Bowl, -1, 0, 8, 180, "idle"), B(29.6f, Bowl, -1, 0, 8, 180, "interact-right"), B(35.8f, Bowl, -1, 0, 8, 0, "idle"), B(38.4f, Bowl, -1, 0, 8, 0, "emote-yes") } },
                new Actor { id = "dwayne", model = "male-e", loupe = true, shown = R(0, 40.4f), beats = new[] {
                    B(0, Bowl, 1.1f, 0, 8.4f, 200, "holding-left"), B(24.4f, Bowl, 1.7f, 0, 8.9f, 230, "emote-no", .4f), B(32.2f, Bowl, 1.1f, 0, 8.4f, 200, "emote-no"), B(35.8f, Bowl, 1.1f, 0, 8.4f, 0, "idle") } },
                new Actor { id = "rosa", model = "worker", scale = 2.9f, cutter = true, shown = R(0, 40.4f), beats = new[] { B(0, Bowl, -3.6f, 0, 9.2f, 180, "holding-right"), B(36, Bowl, -3.6f, 0, 9.2f, 0, "holding-right") } },
            };
        }

        static Car[] FinaleCars()
        {
            return new[]
            {
                new Car { id = "sb26", def = 2, paint = new Color(.42f, .27f, .15f), set = Bowl, spikesAt = 0, nameAt = -1, yaw = 0, path = new[] { K(0, 0, -18), K(Launch, 0, -18), K(Launch + 2.2f, 0, -8) } },
                new Car { id = "hearse", def = 5, paint = new Color(1f, .78f, .22f), set = Bowl, yaw = 180, path = new[] { K(0, -11, 20) }, speaker = true },
                /* what is left of the three bosses' cars */
                new Car { id = "foreman", def = 3, wreck = true, set = Bowl, yaw = 40, path = new[] { K(0, -16, -6) }, smoke = true },
                new Car { id = "harbor", def = 2, wreck = true, set = Bowl, yaw = -70, path = new[] { K(0, 14, -9) }, smoke = true },
                new Car { id = "landlord", def = 5, wreck = true, set = Bowl, yaw = 160, path = new[] { K(0, 12, 12) }, smoke = true },
            };
        }

        Shot[] FinaleShots()
        {
            Vector3 A(float x, float y, float z) => SetAt[Bowl] + new Vector3(x, y, z); Vector3 Lerp(Vector3 a, Vector3 b, float u, float len) => Vector3.Lerp(a, b, Ease(u / len));
            return new[]
            {
                new Shot { length = 4, set = Bowl, mood = BowlNight, fov = 36, cam = u => A(0, 11, -48.8f), look = u => Head("chip") },
                new Shot { length = 4.4f, set = Bowl, mood = BowlNight, fov = 50, cam = u => Lerp(A(-13, 5, -31), A(-8, 3.2f, -28), u, 4.4f), look = u => A(1, 1, -12) },
                new Shot { length = 6.2f, set = Bowl, mood = BowlNight, fov = 36, cam = u => Front("link", 2.4f, -1.4f, -.05f), look = u => Head("link") + new Vector3(.4f, -.2f, 0) },
                new Shot { length = 6.6f, set = Bowl, mood = BowlNight, fov = 42, cam = u => Lerp(A(-1, 1.7f, 1.6f), A(-1, 1.7f, 3.2f), u, 6.6f), look = u => A(-1, 1.5f, 8.4f) },
                new Shot { length = 3.2f, set = Bowl, mood = BowlNight, fov = 34, cam = u => Front("dwayne", 2.4f, -.5f), look = u => Head("dwayne") - Vector3.up * .2f },
                new Shot { length = 7.7f, set = Bowl, mood = BowlNight, fov = 34, cam = u => A(-1, 1.6f, 5.4f + u * .09f), look = u => Head("magnus") },
                new Shot { length = 4, set = Bowl, mood = BowlNight, fov = 34, cam = u => Front("dwayne", 2.2f, .4f), look = u => Head("dwayne") - Vector3.up * .15f },
                new Shot { length = 4.3f, set = Bowl, mood = MechNight, fov = 56, cam = u => A(5, .7f, 2.4f), look = u => A(2.4f, 3.4f, 14) },
                new Shot { length = 7.6f, set = Bowl, mood = MechNight, fov = 48, cam = u => Lerp(A(-4.5f, 1.1f, 1), A(-3.5f, .9f, -8), u, 7.6f), look = u => MechAt(40.4f + u) + Vector3.up * 4.2f },
                new Shot { length = 8.6f, set = Bowl, mood = BowlNight, fov = 28, cam = u => Front("link", 3 - u * .05f, -1.5f, .02f), look = u => Head("link") + new Vector3(.25f, -.1f, 0) },
                new Shot { length = 2.6f, set = Bowl, mood = MechNight, fov = 52, cam = u => A(8.4f, 4.6f, 7), look = u => A(1.2f, 2, -9) },
            };
        }

        static Cue[] FinaleCues()
        {
            return new[]
            {
                M(0, "music_menu"), S(0, "win", .7f, 1), S(1, "explosion_big", .35f, 1.4f), S(2.8f, "explosion_big", .3f, 1.6f), S(6, "horn", .5f, 1.1f), M(14.6f, "none"), S(14.6f, "clang", .6f, .7f),
                S(31, "rumble", .5f, .7f), S(34.6f, "rumble", .9f, .6f), S(36.1f, "whoosh", 1, .5f), S(MechLand, "explosion", 1, .7f), S(MechLand, "smash", 1, .6f), S(MechLand + .15f, "crash", .8f, .6f), M(MechLand + .8f, "music_battle"),
                S(39.6f, "crane", .7f, .7f), S(MechWalk + .4f, "clang", .8f, .5f), S(MechWalk + 2, "clang", .8f, .45f), S(MechWalk + 3.6f, "clang", .9f, .5f), S(MechWalk + 5.2f, "clang", 1, .45f),
                S(48.1f, "engine", .7f, .7f), S(55.8f, "engine", 1, .9f), S(Launch, "turbo", 1, .9f), S(Launch + .1f, "skid", .8f, 1), S(Launch + 1.4f, "horn", .7f, .7f),
            };
        }
        static readonly Mood MechNight = Mo(0x7A5468, 0x74505A, 0x3A2428, 0xFFDCC8, 1.9f, 38, 12, 0x24101A, .005f);

        Transform mech, mechModel; readonly Dictionary<string, AnimationClip> mechClips = new Dictionary<string, AnimationClip>();
        Light lampBooth, lampCrew, lampMech, lampLink;
        void BuildFinale(Transform s)
        {
            mech = new GameObject("Mech").transform; mech.SetParent(s, false); MechBoss.Build(MechBoss.Def, mech, null);
            var anim = mech.GetComponentInChildren<Animation>(); if (anim) { mechModel = anim.transform; foreach (AnimationState st in anim) mechClips[st.name] = st.clip; anim.Stop(); anim.enabled = false; }
            lampLink = Lamp(s, new Vector3(-3.4f, 2.2f, -13.6f), new Color(1, .86f, .7f), 7, 7); lampBooth = Lamp(s, new Vector3(1.2f, 11.2f, -50), new Color(1, .88f, .7f), 14, 7); lampCrew = Lamp(s, new Vector3(-1, 3.4f, 4.6f), new Color(1, .85f, .7f), 5, 9); lampMech = Lamp(s, new Vector3(3, 2.4f, 14), new Color(1, .5f, .3f), 9, 18);
        }
        /// <summary>Where the mech stands at a time, in the shots' space.</summary>
        Vector3 MechAt(float time)
        {
            float e = Mathf.Clamp01((time - (MechLand - 1.1f)) / 1.1f); return SetAt[Bowl] + new Vector3(6 - 4.4f * Walked(time) / Stroll, 60 * (1 - e * e), 17 - Walked(time));
        }
        static float Walked(float time) { return Mathf.Clamp((time - MechWalk) * 2.5f, 0, Stroll); }
        const float Stroll = 18;

        void FinaleMoments(float time)
        {
            // Loretta rides along the whole time, helmet on; a creak is a little shiver
            var k = FindCar("sb26"); if (lorettaRoot.parent != sets[Bowl]) lorettaRoot.SetParent(sets[Bowl], false); if (wig.parent != lorettaWigSocket) { wig.SetParent(lorettaWigSocket, false); wig.localPosition = Vector3.zero; wig.localRotation = Quaternion.identity; }
            var q = k.root.localRotation; if (time > 12.7f && time < 13.3f || time > 52.2f && time < 53.6f) q *= Quaternion.Euler(Mathf.Sin(time * 40) * 4, 0, Mathf.Sin(time * 33) * 4);
            lorettaRoot.localPosition = k.root.localPosition + k.root.localRotation * k.Seat(false, 1.25f); lorettaRoot.localRotation = q; helmet.gameObject.SetActive(true);
            foreach (var s in signs98) s.gameObject.SetActive(false); foreach (var s in signs26) s.gameObject.SetActive(true);
            /* only the lamps the shot needs, so the few lights a phone or browser allows go to the right faces */
            lampBooth.enabled = time < 4; lampCrew.enabled = time > 4 && time < 40.4f; lampMech.enabled = time > 36 && time < 48; lampLink.enabled = time > 8 && time < 14.6f || time > 48;
            // the mech drops in, then walks at Link
            mech.gameObject.SetActive(time > MechLand - 1.2f); mech.localPosition = MechAt(time) - SetAt[Bowl]; mech.localRotation = Quaternion.Euler(0, 191, 0);
            float walked = Walked(time); bool walking = walked > 0 && walked < Stroll;
            if (mechModel && mechClips.TryGetValue(walking ? MechWalker.Fwd : MechWalker.Stand, out var clip) && clip) clip.SampleAnimation(mechModel.gameObject, walking ? Mathf.Repeat(walked / MechWalker.ClipStride, 1) * clip.length : 0);
            float hit = time - MechLand; if (hit >= 0 && hit < .5f) shake = 1.6f; else if (walking && Mathf.Repeat(walked / MechWalker.ClipStride * 2, 1) < .1f) shake = Mathf.Max(shake, .35f);
            // smoke over the wrecks, then the same puffs are the dust ring where the mech lands
            for (int i = 0; i < smokes.Length; i++)
            {
                if (hit >= 0 && hit < 2.6f)
                {
                    float a = i * Mathf.PI * 2 / smokes.Length, w = hit / 2.6f, r = 2 + 9 * Mathf.Sqrt(w); smokes[i].gameObject.SetActive(true);
                    smokes[i].localPosition = new Vector3(6 + Mathf.Cos(a) * r, .6f + w * 1.6f, 17 + Mathf.Sin(a) * r); smokes[i].localScale = Vector3.one * (2 + w * 3) * (1 - w * w * w); continue;
                }
                var src = FindCar(i % 3 == 0 ? "foreman" : i % 3 == 1 ? "harbor" : "landlord"); float ph = Mathf.Repeat(time * .3f + i * .27f, 1); smokes[i].gameObject.SetActive(true);
                smokes[i].localPosition = src.root.localPosition + new Vector3(Mathf.Sin(i * 2.1f) * .6f + ph * 1.5f, 1.2f + ph * 6, Mathf.Cos(i * 1.7f) * .6f); smokes[i].localScale = Vector3.one * (.6f + ph * 2.4f) * (1 - ph * ph * ph);
            }
        }
    }
}
