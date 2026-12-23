using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrashCrew
{
    /// <summary>
    /// The opening cinematic, "THE LADY IN RED (AND STAINLESS STEEL)": 2:30, played in-engine on first launch and from "WATCH INTRO".
    /// The full screenplay is Docs/IntroScript.md, and the voice lines to record are in Docs/IntroRecordingSheet.md.
    ///
    /// STORY: Link Derby, the greatest derby driver who ever lived, comes out of retirement to defend his name and his lady,
    /// Loretta. She is a catalytic converter in a sequin dress. The villains want the rhodium, platinum and palladium inside her.
    ///
    /// HOW TO EDIT: everything you would want to change is in the "SCRIPT" region: who talks (names and colors), the lines and
    /// when they start, the people (where they stand, which animation they play), the cars and their paths, and the shots.
    /// The five sets are built in the "SETS" region. Times are seconds from the start; positions are metres inside each set.
    ///
    /// VOICES: drop recorded lines in Assets/CrashCrew/Resources/VO/ named as in the recording sheet (LINK_001.wav, ...).
    /// A missing file just shows its caption with a soft blip, so the cutscene always runs.
    /// Preview without Play mode: Crash Crew → Preview Intro Cutscene (writes DevBridge/intro_sheet_raw.jpg).
    /// </summary>
    public partial class Intro : MonoBehaviour
    {
        #region SCRIPT ------------------------------------------------------------------------------------------------------

        /// <summary>Caption name tags and their colors.</summary>
        static readonly Dictionary<string, Color> Cast = new Dictionary<string, Color>
        {
            { "LINK", new Color(1f, .62f, .26f) }, { "YOUNG LINK", new Color(1f, .74f, .4f) }, { "LORETTA", new Color(1f, .38f, .48f) },
            { "MAGNUS", new Color(.8f, .58f, 1f) }, { "DWAYNE", new Color(.5f, .9f, 1f) }, { "ROSA", new Color(.62f, .95f, .45f) },
            { "CHIP", new Color(1f, .42f, .35f) }, { "BRENDA", new Color(.5f, .7f, 1f) }, { "DOROTHY", new Color(.96f, .76f, .92f) },
            { "MAGNUS & DWAYNE", new Color(.8f, .58f, 1f) },
        };
        /// <summary>Who moves their head when a speaker talks.</summary>
        static readonly Dictionary<string, string> Speaker = new Dictionary<string, string>
        { { "LINK", "link" }, { "YOUNG LINK", "younglink" }, { "MAGNUS", "magnus" }, { "DWAYNE", "dwayne" }, { "ROSA", "rosa" }, { "CHIP", "chip" }, { "BRENDA", "brenda" }, { "DOROTHY", "dorothy" } };

        /// <summary>The lines: start time, speaker, voice file (Resources/VO/, several joined with +), caption.</summary>
        static readonly Line[] OpeningLines =
        {
            L(1, "CHIP", "CHIP_001", "Ladies and gentlemen... the man, the myth, the moving violation... LINK! DERBY!"),
            L(7, "CHIP", "CHIP_002", "Four hundred and twelve derbies! Four hundred and twelve WINS! The man has never lost... and never once touched the brakes!"),
            L(14, "YOUNG LINK", "LINKYOUNG_001", "Brakes are for people with somewhere else to be."),
            L(17.4f, "CHIP", "CHIP_003", "...and then, at the very top... he just... walked away."),
            L(24, "LINK", "LINK_001", "Twenty years, Loretta. Twenty quiet years."),
            L(28, "LORETTA", "SFX_CREAK_SOFT", "*soft metal creak*"),
            L(29.2f, "LINK", "LINK_002", "I know. You never did like the noise."),
            L(33, "DOROTHY", "DOROTHY_001", "Link, honey. That's a muffler."),
            L(36, "LINK", "LINK_003", "She's a lady, Dorothy."),
            L(38.2f, "DOROTHY", "DOROTHY_002", "She's got a heat shield."),
            L(41, "LINK", "LINK_004", "...She runs warm."),
            L(46, "LINK", "LINK_005", "Nobody saw that."),
            L(48, "LORETTA", "SFX_CREAK_SHORT", "*short creak*"),
            L(50.3f, "BRENDA", "BRENDA_001", "Breaking news from the Slag Bowl, where a challenge has been issued to retired derby legend Link Derby."),
            L(56, "MAGNUS", "MAGNUS_001", "Link Derby. They say you never lost. I say you never met me. Saturday. The Slag Bowl. Winner takes the loser's... most precious possession."),
            L(65.2f, "DWAYNE", "DWAYNE_001", "Which, for the record, is the lady. Specifically the lady's interior. Approximately three grams of—"),
            L(69.2f, "MAGNUS", "MAGNUS_002", "Dwayne. We said not on camera."),
            L(72, "LINK", "LINK_006", "Talking about a lady's interior... on network television."),
            L(75, "LORETTA", "SFX_CREAK_OFFENDED", "*offended creak*"),
            L(76, "LINK", "LINK_007", "Over my dead chassis."),
            L(79, "MAGNUS", "MAGNUS_003", "Gentlemen. Inside that dress... is the most beautiful thing in the world."),
            L(83, "ROSA", "ROSA_001", "...Rhodium."),
            L(85, "MAGNUS", "MAGNUS_004", "Rhodium, Rosa! Platinum! Palladium! Three precious metals... in a honeycomb... in a ceramic... in sequins."),
            L(91.2f, "DWAYNE", "DWAYNE_002", "At today's prices she's worth more than this whole yard, boss! More than Rosa's truck! More than Rosa!"),
            L(98, "ROSA", "ROSA_002", "I'm priceless."),
            L(100.2f, "MAGNUS", "MAGNUS_005", "And the best part? He thinks she's a woman."),
            L(102.6f, "MAGNUS & DWAYNE", "MAGNUS_LAUGH+DWAYNE_LAUGH", "*villain laughter*  *asthmatic wheezing*"),
            L(104.2f, "ROSA", "ROSA_003", "Ha."),
            L(110, "DOROTHY", "DOROTHY_003", "You're gonna get yourself killed over a car part!"),
            L(113.2f, "LINK", "LINK_008", "Then I'll die a gentleman."),
            L(117, "LINK", "LINK_009", "Buckle up, darlin'. Daddy's going back to work."),
            L(120.2f, "LORETTA", "SFX_CREAK_EXCITED", "*excited creak*"),
            L(124.3f, "CHIP", "CHIP_004", "Twenty years later... and he is BACK! LINK DERBY! IN! THE! SLAG BOWL!"),
            L(129.2f, "MAGNUS", "MAGNUS_006", "You brought her, Derby! How... thoughtful."),
            L(132.2f, "LINK", "LINK_010", "She goes where I go."),
            L(135.2f, "DWAYNE", "DWAYNE_003", "Three grams. Three beautiful grams."),
            L(138.2f, "LINK", "LINK_011", "Gentlemen. I've been retired for twenty years. ...I've been crashing into things for forty."),
            L(147, "LORETTA", "SFX_CREAK_STINGER", "*tiny creak*"),
            L(148, "LINK", "LINK_012", "I know, baby. Me too."),
        };

        /// <summary>The five sets, far apart so only one is ever in view.</summary>
        const int Bowl = 0, Porch = 1, Room = 2, Lair = 3, News = 4;
        static readonly Vector3[] SetAt = { new Vector3(0, 0, 0), new Vector3(1500, 0, 0), new Vector3(3000, 0, 0), new Vector3(4500, 0, 0), new Vector3(6000, 0, 0) };

        /// <summary>The people. Each beat: from time t the person is in set s at x,y,z facing yaw (0 = +z) playing an animation.
        /// "move" seconds walks them there from the last beat. "ride" puts them in a car's seat (x,y,z then is ignored).</summary>
        static Actor[] People()
        {
            return new[]
            {
                new Actor { id = "younglink", model = "male-f", hair = new Color(.35f, .22f, .12f), shown = R(13, 22), beats = new[] {
                    B(13, Bowl, 40.4f, 0, 16.9f, 0, "walk"), B(13, Bowl, 40.4f, 0, 18.3f, 0, "interact-right", .8f), B(16.4f, Bowl, 40.4f, 0, 18.3f, 0, "holding-right") } },
                new Actor { id = "reporter", model = "female-c", shown = R(13, 22), beats = new[] { B(13, Bowl, 44.6f, 0, 19.4f, -90, "idle"), B(13.2f, Bowl, 41.7f, 0, 18.7f, -90, "holding-right", .7f) } },
                new Actor { id = "link", model = "male-b", hair = new Color(.78f, .78f, .76f), aviators = true, robe = true, shown = R(22, 144), beats = new[] {
                    B(22, Porch, -3, .6f, 4.3f, 180, "dance"), B(44.4f, Porch, -1.45f, .6f, 3.05f, 150, "pick-up", .5f), B(45.4f, Porch, -3, .6f, 4.3f, 180, "dance", .5f),
                    B(50, Room, -.62f, .36f, 2.1f, 180, "sit"),
                    B(105, Porch, -18.4f, 0, 6.4f, -90, "attack-melee-right"), B(107, Porch, -19.6f, 0, 4.2f, 0, "interact-right"), B(108.2f, Porch, -22.3f, 0, 8.1f, 90, "holding-right-shoot"),
                    B(109.5f, Porch, -22.3f, 0, 8.6f, 90, "interact-left"), B(113, Porch, -22.1f, 0, 6.0f, 180, "idle"), B(116, Porch, 0, 0, 0, 0, "drive", 0, "sb"), B(124, Bowl, 0, 0, 0, 0, "drive", 0, "sb26") } },
                new Actor { id = "dorothy", model = "female-f", rollers = true, shown = new[] { new Vector2(22, 50), new Vector2(105, 124) }, beats = new[] {
                    B(22, Porch, 15, .8f, 4.6f, -90, "holding-both"), B(32.8f, Porch, 15, .8f, 4.6f, -90, "sit"), B(105, Porch, 13.6f, .8f, 4.2f, -110, "attack-melee-left") } },
                new Actor { id = "brenda", model = "female-d", shown = R(50, 55), beats = new[] { B(50, News, 0, 0, .75f, 180, "idle") } },
                new Actor { id = "magnus", model = "male-d", fur = true, aviators = true, shown = new[] { new Vector2(55, 71), new Vector2(78, 105) }, beats = new[] {
                    B(55, Lair, -14, 0, 10.7f, 180, "idle"), B(69.2f, Lair, -14, 0, 10.7f, 160, "emote-no"),
                    B(78, Lair, -4.4f, 0, 2.4f, 90, "idle"), B(79.4f, Lair, -1.6f, 0, 2.4f, 90, "idle", 2.4f), B(82.2f, Lair, -4.2f, 0, 2.4f, 180, "idle", 2.4f), B(85, Lair, -4.2f, 0, 2.4f, 180, "emote-yes"),
                    B(90.5f, Lair, -4.2f, 0, 2.4f, 180, "idle"), B(98.6f, Lair, 3.6f, 0, 3.4f, 60, "holding-right", 1.6f), B(100.8f, Lair, 3.6f, 0, 3.4f, 215, "idle"), B(102.5f, Lair, 3.6f, 0, 3.4f, 215, "emote-yes") } },
                new Actor { id = "dwayne", model = "male-e", loupe = true, shown = new[] { new Vector2(55, 71), new Vector2(78, 105), new Vector2(129, 144) }, beats = new[] {
                    B(55, Lair, -12.9f, 0, 10.9f, 180, "holding-left"), B(65, Lair, -13.5f, 0, 10.2f, 180, "holding-left", .4f), B(69.4f, Lair, -12.9f, 0, 10.9f, 200, "emote-no", .4f),
                    B(78, Lair, 1.2f, 0, 1.4f, 200, "holding-both"), B(91, Lair, 1.2f, 0, 1.4f, 200, "holding-both-shoot"), B(102.5f, Lair, 1.2f, 0, 1.4f, 200, "emote-yes"),
                    B(129, Bowl, 0, 0, 0, 0, "drive", 0, "hatch") } },
                new Actor { id = "rosa", model = "worker", scale = 2.9f, cutter = true, shown = new[] { new Vector2(55, 71), new Vector2(78, 105) }, beats = new[] {
                    B(55, Lair, -15.5f, 0, 12, 180, "holding-right"), B(78, Lair, 2.1f, 0, 3.3f, 200, "holding-right"), B(97.3f, Lair, 2.1f, 0, 3.3f, 200, "holding-right-shoot"), B(100, Lair, 2.1f, 0, 3.3f, 200, "holding-right") } },
                new Actor { id = "chip", model = "male-a", headset = true, shown = R(124, 129), beats = new[] { B(124, Bowl, 0, 8.4f, -52.6f, 0, "emote-yes") } },
            };
        }
        /// <summary>The crowd's front rows in the Slag Bowl.</summary>
        static readonly string[] Fans = { "female-b", "male-a", "raider", "female-c", "soldier", "male-e", "female-d", "male-g", "female-b", "male-f", "raider", "female-c" };

        /// <summary>The cars. Paths are (seconds, x, z) inside their set; "yaw" pins the facing while parked (NaN follows the path).</summary>
        static Car[] Cars()
        {
            Color brown = new Color(.42f, .27f, .15f);
            return new[]
            {
                // 1998: the Sunday Best plows through the pit, T-bones two cars, rolls three times and lands on its wheels
                new Car { id = "sb98", def = 2, paint = brown, set = Bowl, shown = R(0, 22), path = new[] { K(0, -62, -28), K(3, -42, -20), K(6, -20, -8), K(8.5f, 9, 5), K(10.2f, 30, 12), K(12, 40, 15), K(30, 40, 15) },
                    hops = new[] { new Hop { start = 8.6f, end = 10.2f, height = 3.4f, rolls = 3 } }, fireAt = 10.3f },
                new Car { id = "w1", def = 0, wreck = true, set = Bowl, shown = R(0, 22), yaw = 0, spin = 140, spinAt = 8.5f, path = new[] { K(0, 14, 9.5f), K(8.5f, 14, 9.5f), K(9.8f, 24, 22), K(30, 24, 22) } },
                new Car { id = "w2", def = 3, wreck = true, set = Bowl, shown = R(0, 22), yaw = 180, spin = -120, spinAt = 8.5f, path = new[] { K(0, 13.5f, 1.2f), K(8.5f, 13.5f, 1.2f), K(9.8f, 25, -9), K(30, 25, -9) } },
                new Car { id = "w3", def = 4, paint = new Color(.2f, .4f, .7f), set = Bowl, shown = R(0, 22), path = new[] { K(0, -30, 24), K(6, -6, 30), K(12, 20, 31), K(22, 52, 26) } },
                new Car { id = "w4", def = 1, paint = new Color(.75f, .2f, .15f), set = Bowl, shown = R(0, 22), path = new[] { K(0, 52, -30), K(8, 22, -34), K(16, -18, -31), K(22, -44, -24) } },
                new Car { id = "w5", def = 5, wreck = true, set = Bowl, shown = R(0, 22), yaw = 45, path = new[] { K(0, -40, 14) }, smoke = true },
                new Car { id = "w6", def = 0, wreck = true, set = Bowl, shown = R(0, 22), yaw = -30, path = new[] { K(0, 54, -8) }, smoke = true },
                // today, in the garage: under a tarp, then out through the flamingo
                new Car { id = "sb", def = 2, paint = brown, set = Porch, shown = R(105, 124), yaw = 180, yawUntil = 120, spikesAt = 107.6f, nameAt = 108.4f, fireballAt = 116.5f,
                    path = new[] { K(0, -20, 8.6f), K(120, -20, 8.2f), K(120.8f, -20, 2.2f), K(121.6f, -12, 1.1f), K(122.3f, -1, 1.1f), K(124, 26, 1.1f) } },
                new Car { id = "junk1", def = 3, wreck = true, set = Porch, y = .45f, yaw = 30, path = new[] { K(0, -13, -3) } },
                new Car { id = "junk2", def = 4, wreck = true, set = Porch, y = .45f, yaw = -60, path = new[] { K(0, -6, -10) } },
                // the Slag Bowl, tonight
                new Car { id = "sb26", def = 2, paint = brown, set = Bowl, shown = R(124, 150), spikesAt = 0, nameAt = 0, yaw = 0, path = new[] { K(0, 0, -18), K(143, 0, -18), K(144, 0, -4) } },
                new Car { id = "hearse", def = 5, paint = new Color(1f, .78f, .22f), set = Bowl, shown = R(124, 150), yaw = 180, path = new[] { K(0, -8.5f, 20) }, speaker = true },
                new Car { id = "tow", def = 8, paint = new Color(1f, .55f, .1f), set = Bowl, shown = R(124, 150), yaw = 180, path = new[] { K(0, 0, 22) } },
                new Car { id = "hatch", def = 1, paint = new Color(.86f, .8f, .64f), set = Bowl, shown = R(124, 150), yaw = 180, path = new[] { K(0, 8, 20) } },
            };
        }

        /// <summary>The shots, in order. cam and look get the seconds since the shot began. Moods are the lighting presets below.</summary>
        Shot[] Shots()
        {
            Vector3 A(float x, float y, float z) => SetAt[Bowl] + new Vector3(x, y, z); Vector3 P(float x, float y, float z) => SetAt[Porch] + new Vector3(x, y, z);
            Vector3 Rm(float x, float y, float z) => SetAt[Room] + new Vector3(x, y, z); Vector3 Lr(float x, float y, float z) => SetAt[Lair] + new Vector3(x, y, z); Vector3 N(float x, float y, float z) => SetAt[News] + new Vector3(x, y, z);
            Vector3 Lerp(Vector3 a, Vector3 b, float u, float len) => Vector3.Lerp(a, b, Ease(u / len));
            return new[]
            {
                // SCENE 1: DERBY NIGHT '98, on tape
                new Shot { length = 6, set = Bowl, mood = Night98, vhs = true, fov = 46, cam = u => Lerp(A(-74, 24, -70), A(-60, 16, -58), u, 6), look = u => CarPos("sb98", u) + Vector3.up },
                new Shot { length = 7, set = Bowl, mood = Night98, vhs = true, fov = 44, cam = u => Lerp(A(4, 1.6f, -17), A(12, 2.2f, -15), u, 7), look = u => CarPos("sb98", 6 + u) + Vector3.up },
                new Shot { length = 4, set = Bowl, mood = Night98, vhs = true, fov = 40, cam = u => Lerp(A(40.8f, 2, 24.6f), A(40.6f, 1.9f, 23.6f), u, 4), look = u => Head("younglink") - Vector3.up * .35f },
                new Shot { length = 5, set = Bowl, mood = Night98, vhs = true, freeze = true, fov = 34, cam = u => Lerp(A(40.6f, 1.9f, 23), A(40.5f, 1.8f, 21.6f), u, 5), look = u => Head("younglink") },
                // SCENE 2: the porch at sunset
                new Shot { length = 10, set = Porch, mood = Sunset, fov = 38, cam = u => Lerp(P(-3.6f, 2.4f, -11), P(-3.2f, 1.9f, -4.4f), u, 10), look = u => P(-3, 1.4f, 4.3f) },
                new Shot { length = 3, set = Porch, mood = Sunset, fov = 30, cam = u => P(11.4f, 1.8f, 3.1f), look = u => Head("dorothy") },
                new Shot { length = 8, set = Porch, mood = Sunset, fov = 32, cam = u => Lerp(P(-1.6f, 2, 2.4f), P(-1.8f, 2, 2.7f), u, 8), look = u => Head("link") },
                new Shot { length = 7, set = Porch, mood = Sunset, fov = 46, cam = u => P(1.1f, 1.5f, .2f), look = u => P(-1.9f, 1.25f, 3.5f) },
                // SCENE 3: the living room, and the news on the TV
                new Shot { length = 5, set = News, mood = Studio, tv = 1, fov = 34, cam = u => N(0, 1.45f, -3.2f), look = u => N(0, 1.2f, .7f) },
                new Shot { length = 10, set = Lair, mood = Press, tv = 2, fov = 36, cam = u => Lerp(Lr(-14, 1.9f, 6.4f), Lr(-14, 1.85f, 7.2f), u, 10), look = u => Lr(-14, 1.35f, 10.9f) },
                new Shot { length = 6, set = Lair, mood = Press, tv = 2, fov = 32, cam = u => Lr(-13.3f, 1.65f, 7.7f), look = u => Head("dwayne") - Vector3.up * .1f },
                new Shot { length = 7, set = Room, mood = Den, fov = 34, cam = u => Lerp(Rm(.5f, 1.3f, .5f), Rm(.4f, 1.26f, .8f), u, 7), look = u => Head("link") },
                // SCENE 4: the smelter
                new Shot { length = 13, set = Lair, mood = Smelter, fov = 48, cam = u => Lerp(Lr(-1.2f, 1.9f, -5.6f), Lr(-1.5f, 1.75f, -3.8f), u, 13), look = u => Lr(-1.5f, 1.4f, 2.4f) },
                new Shot { length = 6, set = Lair, mood = Smelter, fov = 36, cam = u => Lr(.6f, 1.5f, -.9f), look = u => Head("dwayne") - Vector3.up * .35f },
                new Shot { length = 3, set = Lair, mood = Smelter, fov = 46, cam = u => Lr(2.9f, .6f, 1.5f), look = u => Head("rosa") },
                new Shot { length = 2.5f, set = Lair, mood = Smelter, fov = 34, cam = u => Lr(2.5f, 1.75f, 1.6f), look = u => Head("magnus") },
                new Shot { length = 2.5f, set = Lair, mood = Smelter, fov = 46, cam = u => Lr(-.8f, 2, -3.6f), look = u => Lr(1.8f, 1.4f, 3) },
                // SCENE 5: the garage, suiting up
                new Shot { length = 2, set = Porch, mood = Dusk, fov = 46, cam = u => P(-20.6f, 1.4f, 1.2f), look = u => P(-19.8f, 1, 7.6f) },
                new Shot { length = 1.2f, set = Porch, mood = Dusk, fov = 40, cam = u => P(-19.4f, .7f, 3.3f), look = u => P(-20, .55f, 6) },
                new Shot { length = 1.3f, set = Porch, mood = Dusk, fov = 40, cam = u => P(-23.5f, 1.1f, 5.2f), look = u => P(-21.3f, .85f, 8.2f) },
                new Shot { length = 3.5f, set = Porch, mood = Dusk, fov = 38, cam = u => P(-23.4f, 1.9f, 5.6f), look = u => LorettaPos() },
                new Shot { length = 3, set = Porch, mood = Dusk, fov = 30, cam = u => P(-22.2f, 1.75f, 3.8f), look = u => Head("link") },
                new Shot { length = 4, set = Porch, mood = Dusk, fov = 52, cam = u => P(-16.6f, 1.4f, 2.8f), look = u => P(-20, 1.1f, 9) },
                new Shot { length = 4, set = Porch, mood = Dusk, fov = 52, cam = u => P(2.8f, .6f, -2.8f), look = u => CarPos("sb", 120 + u) + Vector3.up * .6f },
                // SCENE 6: the Slag Bowl, tonight
                new Shot { length = 5, set = Bowl, mood = BowlNight, fov = 36, cam = u => A(0, 10.3f, -48.6f), look = u => Head("chip") },
                new Shot { length = 3, set = Bowl, mood = BowlNight, fov = 54, cam = u => Lerp(A(0, 1.6f, 8.6f), A(0, 1.7f, 9.4f), u, 3), look = u => A(0, 1.2f, 20.5f) },
                new Shot { length = 3, set = Bowl, mood = BowlNight, fov = 36, cam = u => Front("link", 2.4f, -1.4f, -.05f), look = u => Head("link") + new Vector3(.4f, -.2f, 0) },
                new Shot { length = 3, set = Bowl, mood = BowlNight, fov = 34, cam = u => Front("dwayne", 2, -1.2f), look = u => Head("dwayne") },
                new Shot { length = 5, set = Bowl, mood = BowlNight, fov = 18, cam = u => Front("link", 3.4f - u * .06f, -1.5f, .02f), look = u => Head("link") },
                new Shot { length = 1, set = Bowl, mood = BowlNight, fov = 58, cam = u => A(1.7f, .45f, -9.6f), look = u => CarPos("sb26", 143 + u) + Vector3.up * .6f },
                // TITLE, on black
                new Shot { length = 6, set = Bowl, mood = BowlNight, black = true, fov = 50, cam = u => A(0, 30, -80), look = u => A(0, 0, 0) },
            };
        }
        public const string Title = "CRASH CREW", Tagline = "SHE'S WORTH FIGHTING FOR.", Small = "(about three grams' worth)";
        public const float TitleAt = 144.4f, TaglineAt = 145.6f;
        /// <summary>Sounds and sparks that are not voices.</summary>
        static Cue[] Cues()
        {
            return new[]
            {
                S(0, "rumble", .9f, .8f), S(2.6f, "crash", .7f, .9f), S(5.2f, "smash", .6f, 1), S(8.5f, "crash", 1, .8f), S(8.55f, "smash", 1, .7f), S(9.3f, "bounce", .8f, .8f), S(10.2f, "crash", .9f, .9f), S(10.4f, "rumble", 1, .9f),
                S(10.3f, "flame", .6f, 1), S(17, "slow", .9f, .7f), S(20.6f, "vent", .5f, 2.2f),
                S(43.6f, "whoosh", .5f, 1.6f), S(44.3f, "bonk", .4f, 1.8f),
                S(78, "flame", .5f, .6f), S(84, "flame", .4f, .6f), S(91.3f, "panel", .4f, 1.4f), S(93.3f, "panel", .4f, 1.5f), S(97.4f, "saw", .8f, .55f), S(98.6f, "saw", .7f, .6f), S(101.2f, "flame", .9f, .9f),
                M(105, "music_battle"), S(105.3f, "whoosh", .9f, .7f), S(107.2f, "zap", .6f, .8f), S(107.6f, "zap", .6f, .9f), S(108.4f, "vent", .5f, 1.4f), S(110.6f, "lock", .7f, 1), S(116.2f, "engine", .9f, .9f), S(116.5f, "explosion", .7f, 1.3f),
                S(120.2f, "turbo", .9f, 1), S(120.5f, "skid", .7f, 1), S(122.3f, "bonk", .9f, 1.3f),
                S(124, "rumble", 1, 1), S(125, "explosion_big", .35f, 1.4f), S(126.6f, "explosion_big", .3f, 1.6f), S(128.8f, "horn", .6f, .7f), S(141.8f, "engine", 1, .8f), S(143, "turbo", 1, .9f), M(144, "none"), S(144, "smash", 1, .6f),
            };
        }

        // Lighting presets: ambient sky/horizon/ground, sun color, power, pitch, yaw, fog color and density.
        static readonly Mood Night98 = Mo(0x4A5A80, 0x3A4050, 0x221C18, 0xDCE6FF, 1.25f, 62, 25, 0x0B0F18, .006f),
            Sunset = Mo(0x8A7FA0, 0xC08060, 0x40301F, 0xFFA25A, 1.7f, 10, -70, 0xF0A070, .004f),
            Den = Mo(0x8A7A68, 0x7A6450, 0x3A2E24, 0, 0, 0, 0, 0x100C0A, 0),
            Studio = Mo(0x8FA2C8, 0x9098A8, 0x303848, 0xFFFFFF, 1.1f, 25, 0, 0x203050, 0),
            Press = Mo(0x9AA8B8, 0x8A8E90, 0x3A3530, 0xFFF3E0, 1.3f, 45, 160, 0xB0B8C0, .004f),
            Smelter = Mo(0x6A5060, 0xA06040, 0x3A2018, 0x8098D0, .7f, 50, 140, 0x281410, .02f),
            Dusk = Mo(0x9A8AB0, 0xC08A68, 0x4A3828, 0xFF8A4A, 1.1f, 6, -70, 0xB07050, .005f),
            BowlNight = Mo(0x50508A, 0x44445A, 0x221E26, 0xE0E8FF, 1.3f, 60, 25, 0x0E0E1E, .005f);

        #endregion ----------------------------------------------------------------------------------------------------------

        public class Line { public float at; public string who, vo, text; public AudioClip[] clips; public bool played; }
        public class Beat { public float t, move, yaw; public int set; public Vector3 p; public string clip, ride; }
        public class Actor
        {
            public string id, model; public float scale = 2.2f; public Beat[] beats; public Vector2[] shown; public Color hair = Color.clear; public bool aviators, robe, fur, loupe, cutter, rollers, headset;
            [NonSerialized] public Transform root, head, armL, armR, torso, glasses; [NonSerialized] public Quaternion headRest = Quaternion.identity; [NonSerialized] public Vector3 headCenter, headSize, handL, handR; [NonSerialized] public Dictionary<string, AnimationClip> clips; [NonSerialized] public int at = -1;
        }
        public class Car
        {
            public string id; public int def, set; public Color paint = new Color(.5f, .5f, .5f); public bool wreck, smoke, speaker; public float y, yaw = float.NaN, yawUntil = 1e9f, spin, spinAt, fireAt = -1, spikesAt = -1, nameAt = -1, fireballAt = -1; public Vector3[] path; public Hop[] hops = new Hop[0]; public Vector2[] shown;
            [NonSerialized] public Transform root, spikes, fire, fireball; [NonSerialized] public TextMesh name; [NonSerialized] public Bounds box; [NonSerialized] public List<(Transform w, Quaternion q, float r)> wheels = new List<(Transform, Quaternion, float)>();
            public Vector3 Seat(bool driver, float tall = 1.35f) { return new Vector3(driver ? box.min.x + .05f : box.max.x - .05f, box.max.y - .15f - tall, box.center.z - box.extents.z * .05f); }
        }
        public class Hop { public float start, end, height, rolls; }
        public class Shot { public float length, fov = 50; public int set, tv; public Mood mood; public bool vhs, freeze, black; public Func<float, Vector3> cam, look; }
        public class Mood { public Color sky, eq, gnd, sun, fog; public float power, pitch, yaw, density; }
        public class Cue { public float time, vol = 1, pitch = 1; public string sfx, music; }
        static Line L(float at, string who, string vo, string text) { return new Line { at = at, who = who, vo = vo, text = text }; }
        static Beat B(float t, int set, float x, float y, float z, float yaw, string clip, float move = 0, string ride = null) { return new Beat { t = t, set = set, p = new Vector3(x, y, z), yaw = yaw, clip = clip, move = move, ride = ride }; }
        static Vector2[] R(float a, float b) { return new[] { new Vector2(a, b) }; }
        static Vector3 K(float t, float x, float z) { return new Vector3(t, x, z); }
        static Cue S(float t, string s, float vol, float pitch) { return new Cue { time = t, sfx = s, vol = vol, pitch = pitch }; }
        static Cue M(float t, string track) { return new Cue { time = t, music = track }; }
        static Mood Mo(int sky, int eq, int gnd, int sun, float power, float pitch, float yaw, int fog, float density)
        { Color H(int c) => District.Rgb(c); return new Mood { sky = H(sky), eq = H(eq), gnd = H(gnd), sun = H(sun), power = power, pitch = pitch, yaw = yaw, fog = H(fog), density = density }; }
        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }

        // ---------------------------------------------------------------------------------------------------- runtime
        /// <summary>True when this is the scene before the last fight (IntroFinale.cs) and not the opening.</summary>
        bool finale; Line[] Lines = OpeningLines; float[] dips = { 50, 78, 105 };
        public static Intro Live; public static bool Seen { get { return PlayerPrefs.GetInt("intro_seen", 0) == 1; } set { PlayerPrefs.SetInt("intro_seen", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>The sets are built far from everything else, so they never meet the menu's arena.</summary>
        public static readonly Vector3 Origin = new Vector3(0, 0, 8000);
        public Camera cam; Actor[] people; Car[] cars; Cue[] cues; Shot[] shots; float t, shake; int nextCue; Action done; Font font; bool preview; Transform world; Transform[] sets;
        GameObject hidden; float keepShadow = -1; Color keepAmbSky, keepAmbEq, keepAmbGround; AmbientMode keepAmb; bool keepFog; Color keepFogColor; float keepFogDensity; FogMode keepFogMode; Light keepSun; Material keepSky;
        Material textMat; Light sun; Volume vhsVol, tvVol; AudioSource voice; Material humanMat;
        public float Length { get { float s = 0; foreach (var x in shots) s += x.length; return s; } }

        /// <summary>Plays the cutscene, then calls <paramref name="then"/> (the main menu).</summary>
        public static void Play(Action then) { Seen = true; Run(then, false); }
        /// <summary>The scene before the last fight, then <paramref name="then"/> (the fight).</summary>
        public static void PlayFinale(Action then) { Run(then, true); }
        static void Run(Action then, bool final)
        {
            var G = GameManager.I; if (Live) Destroy(Live.gameObject);
            var go = new GameObject("Intro cutscene"); var i = Live = go.AddComponent<Intro>(); i.done = then;
            if (G.arena) { i.hidden = G.arena.gameObject; i.hidden.SetActive(false); } // the menu's arena and its lights sit this out
            i.Setup(G.cam.cam, false, 0, final); G.cam.enabled = false; Menu.I.Hide(); HUD.Show(false); AudioMan.Music("none"); i.Evaluate(0);
        }
        public void Setup(Camera c, bool previewOnly, int playerCar = 0, bool final = false)
        {
            cam = c; preview = previewOnly; finale = final; if (final) { Lines = FinaleLines; dips = new float[0]; people = FinalePeople(); cars = FinaleCars(); cues = FinaleCues(); shots = FinaleShots(); } else { people = People(); cars = Cars(); cues = Cues(); shots = Shots(); } font = Resources.Load<Font>("Fonts/Anton");
            world = new GameObject("Link Derby sets").transform; world.SetParent(transform, false); world.position = Origin;
            sets = new Transform[SetAt.Length]; for (int i = 0; i < sets.Length; i++) { sets[i] = new GameObject("Set " + i).transform; sets[i].SetParent(world, false); sets[i].localPosition = SetAt[i]; }
            Lighting(); BuildBowl(sets[Bowl]); if (final) BuildFinale(sets[Bowl]); else { BuildPorch(sets[Porch]); BuildRoom(sets[Room]); BuildLair(sets[Lair]); BuildNews(sets[News]); }
            foreach (var k in cars) BuildCar(k);
            var tex = Resources.Load<Texture2D>("Humans/colormap"); humanMat = new Material(Assets.Lit) { name = "Human" }; humanMat.SetTexture("_BaseMap", tex); humanMat.SetColor("_BaseColor", Color.white); humanMat.SetFloat("_Grain", 0); humanMat.SetFloat("_Smoothness", .25f);
            foreach (var a in people) BuildPerson(a, sets[a.beats[0].set]);
            BuildFans(); BuildLoretta();
            foreach (var l in Lines) { var parts = l.vo.Split('+'); var list = new List<AudioClip>(); foreach (var p in parts) { var clip = Resources.Load<AudioClip>("VO/" + p); if (clip) list.Add(clip); } l.clips = list.ToArray(); l.played = false; }
            if (!preview) { voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 0; voice.ignoreListenerPause = true; }
        }

        void Lighting()
        {
            // everything changed here is put back when the cutscene ends
            keepAmb = RenderSettings.ambientMode; keepAmbSky = RenderSettings.ambientSkyColor; keepAmbEq = RenderSettings.ambientEquatorColor; keepAmbGround = RenderSettings.ambientGroundColor; keepFog = RenderSettings.fog; keepFogColor = RenderSettings.fogColor; keepFogDensity = RenderSettings.fogDensity; keepFogMode = RenderSettings.fogMode; keepSun = RenderSettings.sun; keepSky = RenderSettings.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.skybox = null;
            sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(world, false); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; RenderSettings.sun = sun;
            if (cam) cam.clearFlags = CameraClearFlags.SolidColor;
            if (UniversalRenderPipeline.asset) { keepShadow = UniversalRenderPipeline.asset.shadowDistance; UniversalRenderPipeline.asset.shadowDistance = 70; }
            var vol = new GameObject("Grade").AddComponent<Volume>(); vol.transform.SetParent(world, false); vol.isGlobal = true; vol.priority = 50; var p = vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            p.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES); var b = p.Add<Bloom>(true); b.intensity.Override(.45f); b.threshold.Override(1.05f); var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(.3f); ca.saturation.Override(12); ca.contrast.Override(10);
            p.Add<Vignette>(true).intensity.Override(.3f);
            // the 1998 tape: washed out, warm, soft, grainy, color fringes, a little barrel
            vhsVol = new GameObject("VHS").AddComponent<Volume>(); vhsVol.transform.SetParent(world, false); vhsVol.isGlobal = true; vhsVol.priority = 60; var v = vhsVol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var va = v.Add<ColorAdjustments>(true); va.saturation.Override(-38); va.contrast.Override(-6); va.colorFilter.Override(new Color(1, .92f, .8f)); va.postExposure.Override(.2f);
            var fg = v.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Medium4); fg.intensity.Override(.85f); v.Add<ChromaticAberration>(true).intensity.Override(1); v.Add<LensDistortion>(true).intensity.Override(-.22f); var vb = v.Add<Bloom>(true); vb.intensity.Override(1.2f); vb.threshold.Override(.8f);
            // the living-room TV: curved glass, fringes, dark corners
            tvVol = new GameObject("TV").AddComponent<Volume>(); tvVol.transform.SetParent(world, false); tvVol.isGlobal = true; tvVol.priority = 61; var tv = tvVol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            tv.Add<ChromaticAberration>(true).intensity.Override(.6f); tv.Add<LensDistortion>(true).intensity.Override(.3f); var tvv = tv.Add<Vignette>(true); tvv.intensity.Override(.5f); tvv.smoothness.Override(.6f); tv.Add<ColorAdjustments>(true).saturation.Override(-10);
        }
        void Apply(Mood m)
        {
            RenderSettings.ambientSkyColor = m.sky; RenderSettings.ambientEquatorColor = m.eq; RenderSettings.ambientGroundColor = m.gnd; RenderSettings.fog = m.density > 0; RenderSettings.fogColor = m.fog; RenderSettings.fogDensity = m.density;
            sun.enabled = m.power > 0; sun.color = m.sun; sun.intensity = m.power; sun.transform.rotation = Quaternion.Euler(m.pitch, m.yaw, 0); if (cam) cam.backgroundColor = m.fog;
        }
        void RestoreLighting()
        {
            RenderSettings.ambientMode = keepAmb; RenderSettings.ambientSkyColor = keepAmbSky; RenderSettings.ambientEquatorColor = keepAmbEq; RenderSettings.ambientGroundColor = keepAmbGround; RenderSettings.fog = keepFog; RenderSettings.fogColor = keepFogColor; RenderSettings.fogDensity = keepFogDensity; RenderSettings.fogMode = keepFogMode; RenderSettings.sun = keepSun; RenderSettings.skybox = keepSky;
            if (keepShadow >= 0 && UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance = keepShadow; if (cam) cam.clearFlags = CameraClearFlags.Skybox;
        }

        #region SETS ---------------------------------------------------------------------------------------------------------
        Transform Part(Transform set, string name, Mesh m, Material mat, Vector3 at, Quaternion q) { var go = Geo.Obj(name, m, mat, set, at, q); return go.transform; }
        Transform Block(Transform set, string name, Vector3 c, Vector3 size, Color col, float gloss = .12f, Quaternion? q = null) { return Part(set, name, Geo.Box(size), Assets.Surface("", col, gloss), c, q ?? Quaternion.identity); }
        Transform Glow(Transform set, string name, Vector3 c, Vector3 size, Color col, float power) { return Part(set, name, Geo.Box(size), Assets.Surface("", col, .2f, 0, power), c, Quaternion.identity); }
        Transform Pipe(Transform set, string name, Vector3 a, Vector3 b, float r, Color c, float gloss = .4f) { var d = b - a; return Part(set, name, Geo.Cylinder(r, d.magnitude, 12), Assets.Surface("", c, gloss), (a + b) / 2, Quaternion.FromToRotation(Vector3.up, d)); }
        Transform Ball(Transform set, string name, Vector3 c, Vector3 size, Color col, float gloss = .2f) { var t = Part(set, name, Geo.Puff(), Assets.Surface("", col, gloss), c, Quaternion.identity); t.localScale = size; return t; }
        TextMesh Words(Transform set, string text, Vector3 at, float yaw, float size, Color c, float tilt = 0)
        {
            var go = new GameObject("Words " + text); go.transform.SetParent(set, false); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, tilt);
            var tm = go.AddComponent<TextMesh>(); tm.text = text; tm.font = font; tm.fontSize = 96; tm.characterSize = size * .1f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            if (font) { if (!textMat) { textMat = new Material(Resources.Load<Shader>("Shaders/SignText")) { name = "Intro text" }; textMat.mainTexture = font.material.mainTexture; } go.GetComponent<MeshRenderer>().sharedMaterial = textMat; } return tm;
        }
        Light Lamp(Transform set, Vector3 at, Color c, float power, float range) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(set, false); l.transform.localPosition = at; l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range; l.shadows = LightShadows.None; return l; }

        Transform[] signs98, signs26; Transform[] smokes; Light porchLight; Transform porchBulb, tarp, wig, flamingo, photo, receipt, jawA, jawB, blanket, helmet, lorettaRoot, lorettaWigSocket, tvScreen;

        /// <summary>The Slag Bowl: a mud pit, concrete walls, tire stacks, grandstands of fans, floodlights, the announcer's booth.</summary>
        void BuildBowl(Transform s)
        {
            var rnd = new System.Random(7); Color mud = new Color(.3f, .22f, .15f), concrete = new Color(.55f, .55f, .52f), tire = new Color(.08f, .08f, .09f);
            Block(s, "Mud", new Vector3(0, -.5f, 0), new Vector3(150, 1, 100), mud, .25f);
            for (int i = 0; i < 40; i++) Block(s, "Rut", new Vector3((float)rnd.NextDouble() * 130 - 65, .02f, (float)rnd.NextDouble() * 80 - 40), new Vector3(.5f, .05f, 4 + (float)rnd.NextDouble() * 8), mud * .7f, .5f, Quaternion.Euler(0, (float)rnd.NextDouble() * 180, 0));
            for (int sd = -1; sd <= 1; sd += 2) { Block(s, "Wall", new Vector3(0, .75f, sd * 46), new Vector3(146, 1.5f, 1), concrete); Block(s, "Wall", new Vector3(sd * 73, .75f, 0), new Vector3(1, 1.5f, 92), concrete); }
            for (int i = 0; i < 26; i++) { float x = -70 + i * 5.6f; for (int sd = -1; sd <= 1; sd += 2) for (int h = 0; h < 2; h++) Part(s, "Tire", Geo.Cylinder(.55f, .38f, 10), Assets.Surface("", tire, .3f), new Vector3(x, .2f + h * .4f, sd * 44.9f), Quaternion.identity); }
            // grandstands on both long sides: concrete steps and rows of fans (one mesh per shirt color keeps it cheap)
            var fans = new Dictionary<int, List<CombineInstance>>(); var box = Geo.Box(Vector3.one); var shirts = new[] { 0xC43B3B, 0x3B6EC4, 0xE6C23A, 0x3AA45E, 0xE0E0DA, 0x7A4AB8, 0xE07A30 };
            for (int sd = -1; sd <= 1; sd += 2)
            {
                for (int r = 0; r < 12; r++) Block(s, "Step", new Vector3(0, 1.6f + r * .9f, sd * (48.5f + r * 1.4f)), new Vector3(150, .9f, 1.4f), concrete * .8f);
                for (int r = 1; r < 12; r++) for (int i = 0; i < 70; i++)
                    {
                        if (rnd.NextDouble() < .12) continue; int k = rnd.Next(shirts.Length); if (!fans.TryGetValue(k, out var list)) fans[k] = list = new List<CombineInstance>(); var at = new Vector3(-72 + i * 2.1f + (float)rnd.NextDouble() * .6f, 2.4f + r * .9f, sd * (48.5f + r * 1.4f));
                        list.Add(new CombineInstance { mesh = box, transform = Matrix4x4.TRS(at, Quaternion.identity, new Vector3(.8f, 1.1f, .6f)) }); list.Add(new CombineInstance { mesh = box, transform = Matrix4x4.TRS(at + Vector3.up * .85f, Quaternion.identity, new Vector3(.55f, .55f, .55f)) });
                    }
                Block(s, "Back wall", new Vector3(0, 7, sd * 66), new Vector3(150, 14, 1), concrete * .6f);
            }
            foreach (var kv in fans) { var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(kv.Value.ToArray(), true, true); Part(s, "Fans", m, Assets.Surface("", District.Rgb(shirts[kv.Key]), .1f), Vector3.zero, Quaternion.identity); }
            // floodlight towers
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                {
                    var b = new Vector3(sx * 80, 0, sz * 70); Pipe(s, "Tower", b, b + Vector3.up * 34, .7f, new Color(.4f, .42f, .45f)); var q = Quaternion.LookRotation(new Vector3(-sx, -.8f, -sz));
                    var head = Glow(s, "Floods", b + Vector3.up * 34, new Vector3(8, 4, .6f), new Color(1, .97f, .9f), 6); head.localRotation = q;
                }
            // the announcer's booth over the south wall
            Block(s, "Booth stand", new Vector3(0, 4, -55), new Vector3(10, 8, 6), concrete * .7f); Block(s, "Booth floor", new Vector3(0, 8.2f, -53.5f), new Vector3(9, .4f, 4), new Color(.25f, .2f, .18f));
            Block(s, "Booth back", new Vector3(0, 10, -55.4f), new Vector3(9, 4, .3f), new Color(.2f, .22f, .3f)); Block(s, "Booth roof", new Vector3(0, 12.2f, -53.5f), new Vector3(9.6f, .4f, 4.6f), new Color(.6f, .1f, .1f));
            Block(s, "Booth desk", new Vector3(0, 8.9f, -51.7f), new Vector3(8, 1, .6f), new Color(.35f, .25f, .18f)); for (int sd = -1; sd <= 1; sd += 2) Block(s, "Booth post", new Vector3(sd * 4.4f, 10.2f, -51.6f), new Vector3(.3f, 4, .3f), new Color(.6f, .1f, .1f));
            Lamp(s, new Vector3(0, 10.6f, -50.2f), new Color(1, .85f, .65f), 6, 7); Lamp(s, new Vector3(-3.2f, 2.6f, -15.2f), new Color(1, .8f, .6f), 3, 6); /* fill on Link at his window */ Glow(s, "Booth light", new Vector3(0, 11.9f, -53.5f), new Vector3(3, .1f, .6f), new Color(1, .9f, .75f), 3); Words(s, "SLAG BOWL", new Vector3(0, 11.5f, -51.3f), 180, 1.1f, new Color(1, .8f, .25f));
            Words(s, "SLAG BOWL", new Vector3(0, 18, 66.6f), 0, 9, new Color(1, .75f, .2f)); Words(s, "THE SLAG BOWL", new Vector3(0, 18, -66.6f), 180, 9, new Color(1, .75f, .2f));
            // fan signs: 1998 and tonight
            signs98 = new[] { Sign(s, "LINK #1", new Vector3(30, 4.4f, 50.3f), 180), Sign(s, "412-0", new Vector3(45, 4.4f, 50.3f), 180), Sign(s, "BRAKES R 4 COWARDS", new Vector3(36, 5.3f, 51.7f), 180) };
            signs26 = new[] { Sign(s, "LINK IS BACK", new Vector3(-5, 4.4f, 50.3f), 180), Sign(s, "MARRY ME LINK", new Vector3(5, 5.3f, 51.7f), 180), Sign(s, "MARRY ME LORETTA", new Vector3(13, 4.4f, 50.3f), 180), Sign(s, "LINK IS BACK", new Vector3(2, 4.4f, -50.3f), 0), Sign(s, "3 GRAMS?!", new Vector3(-12, 5.3f, 51.7f), 180) };
            smokes = new Transform[8]; for (int i = 0; i < smokes.Length; i++) { smokes[i] = Part(s, "Smoke", Geo.Puff(), Assets.Puff(0), Vector3.zero, Quaternion.identity); }
        }
        Transform Sign(Transform s, string text, Vector3 at, float yaw)
        {
            var root = new GameObject("Sign " + text).transform; root.SetParent(s, false); root.localPosition = at; root.localRotation = Quaternion.Euler(0, yaw, 0);
            float w = Mathf.Max(2.4f, text.Length * .34f); Block(root, "Board", new Vector3(0, 0, .03f), new Vector3(w, 1, .05f), new Color(.95f, .95f, .9f)); Pipe(root, "Stick", new Vector3(0, -1.3f, .06f), new Vector3(0, -.3f, .06f), .04f, new Color(.5f, .35f, .2f));
            Words(root, text, new Vector3(0, 0, -.01f), 0, .5f, new Color(.75f, .08f, .08f)); return root;
        }

        /// <summary>Link's trailer and porch at sunset, Dorothy's porch next door, the junk cars, the flamingo, and the garage.</summary>
        void BuildPorch(Transform s)
        {
            Color dirt = new Color(.5f, .42f, .3f), grass = new Color(.42f, .45f, .22f), wood = new Color(.52f, .37f, .22f), white = new Color(.86f, .86f, .82f);
            Block(s, "Ground", new Vector3(0, -.5f, 0), new Vector3(160, 1, 120), dirt, .1f); var rnd = new System.Random(3);
            for (int i = 0; i < 60; i++) Block(s, "Weeds", new Vector3((float)rnd.NextDouble() * 70 - 35, .02f, (float)rnd.NextDouble() * 40 - 25), new Vector3(1 + (float)rnd.NextDouble() * 3, .05f, 1 + (float)rnd.NextDouble() * 3), grass, .1f, Quaternion.Euler(0, (float)rnd.NextDouble() * 90, 0));
            // the trailer: a long aluminum box with a stripe, a door, windows, an awning over the porch
            Block(s, "Trailer", new Vector3(-3, 2.1f, 8), new Vector3(14, 3.2f, 3.4f), new Color(.82f, .84f, .86f), .5f); Block(s, "Stripe", new Vector3(-3, 2.6f, 6.28f), new Vector3(14, .4f, .05f), new Color(.15f, .5f, .55f));
            Block(s, "Skirt", new Vector3(-3, .25f, 8), new Vector3(13.6f, .5f, 3.2f), new Color(.3f, .3f, .32f)); Block(s, "Door", new Vector3(-1.3f, 1.75f, 6.27f), new Vector3(.9f, 2, .05f), new Color(.7f, .72f, .7f));
            for (int i = 0; i < 3; i++) Glow(s, "Window", new Vector3(-8.5f + i * 2.6f + (i == 2 ? 3.2f : 0), 2.3f, 6.27f), new Vector3(1.4f, .9f, .04f), new Color(1, .8f, .5f), .8f);
            Block(s, "Porch", new Vector3(-3, .3f, 4.3f), new Vector3(6, .6f, 3.8f), wood); Block(s, "Step", new Vector3(-3, .15f, 2.1f), new Vector3(1.6f, .3f, .6f), wood);
            Block(s, "Awning", new Vector3(-3, 3.65f, 4.4f), new Vector3(6.4f, .12f, 3.8f), new Color(.2f, .55f, .5f), .2f, Quaternion.Euler(-6, 0, 0)); for (int sd = -1; sd <= 1; sd += 2) Pipe(s, "Post", new Vector3(-3 + sd * 2.9f, .6f, 2.6f), new Vector3(-3 + sd * 2.9f, 3.5f, 2.6f), .06f, white);
            for (int i = 0; i < 9; i++) Pipe(s, "Rail", new Vector3(-5.9f, .6f, 2.6f + i * .42f), new Vector3(-5.9f, 1.4f, 2.6f + i * .42f), .03f, white); Pipe(s, "Rail top", new Vector3(-5.9f, 1.4f, 2.5f), new Vector3(-5.9f, 1.4f, 6), .05f, white);
            Block(s, "Table", new Vector3(-5.2f, .95f, 5.6f), new Vector3(.7f, .7f, .7f), new Color(.35f, .25f, .15f)); Block(s, "Record player", new Vector3(-5.2f, 1.37f, 5.6f), new Vector3(.55f, .14f, .45f), new Color(.5f, .3f, .2f));
            Part(s, "Record", Geo.Cylinder(.2f, .02f, 20), Assets.Surface("", new Color(.05f, .05f, .05f), .8f), new Vector3(-5.22f, 1.46f, 5.6f), Quaternion.identity);
            Block(s, "Lawn chair", new Vector3(-.9f, .95f, 5.6f), new Vector3(.7f, .1f, .7f), new Color(.2f, .6f, .4f));
            porchLight = Lamp(s, new Vector3(-.5f, 3.2f, 6.1f), new Color(1, .75f, .45f), 2.2f, 9); porchBulb = Glow(s, "Porch bulb", new Vector3(-.5f, 3.2f, 6.15f), new Vector3(.18f, .18f, .18f), new Color(1, .8f, .5f), 4);
            // the flamingo: dented, pink, and about to have a terrible day
            flamingo = new GameObject("Flamingo").transform; flamingo.SetParent(s, false); flamingo.localPosition = new Vector3(-1, 0, 1.6f); Color pink = new Color(1, .45f, .62f);
            Pipe(flamingo, "Leg", new Vector3(0, 0, 0), new Vector3(0, .55f, 0), .015f, new Color(.2f, .2f, .2f)); Ball(flamingo, "Body", new Vector3(0, .62f, 0), new Vector3(.22f, .16f, .36f), pink); Pipe(flamingo, "Neck", new Vector3(0, .66f, .12f), new Vector3(0, .95f, .18f), .03f, pink); Ball(flamingo, "Head", new Vector3(0, .98f, .2f), new Vector3(.09f, .08f, .12f), pink); Pipe(flamingo, "Beak", new Vector3(0, .97f, .25f), new Vector3(0, .93f, .31f), .015f, new Color(.1f, .1f, .1f));
            // Dorothy's place next door
            Block(s, "House", new Vector3(17, 2.2f, 9), new Vector3(10, 4.4f, 5), new Color(.75f, .7f, .55f)); Block(s, "Roof", new Vector3(17, 4.7f, 9), new Vector3(10.8f, .6f, 5.8f), new Color(.35f, .2f, .18f));
            Block(s, "Dorothy porch", new Vector3(16, .4f, 4.8f), new Vector3(6, .8f, 3.4f), new Color(.6f, .55f, .5f)); Block(s, "Chair", new Vector3(15.2f, 1.05f, 4.6f), new Vector3(.8f, .5f, .8f), new Color(.6f, .3f, .3f)); Block(s, "Chair back", new Vector3(15.6f, 1.6f, 4.6f), new Vector3(.12f, .9f, .8f), new Color(.6f, .3f, .3f));
            Block(s, "Side table", new Vector3(14.4f, 1.1f, 5.6f), new Vector3(.5f, .6f, .5f), white); Part(s, "Iced tea", Geo.Cylinder(.06f, .2f, 10), Assets.Surface("", new Color(.6f, .35f, .15f), .9f), new Vector3(14.4f, 1.5f, 5.6f), Quaternion.identity);
            Glow(s, "House window", new Vector3(19, 2.5f, 6.47f), new Vector3(1.6f, 1.1f, .04f), new Color(1, .85f, .55f), 1);
            // cinder blocks under the junk cars, a fence, a few tires
            for (int i = 0; i < 4; i++) { Block(s, "Cinder", new Vector3(-13 + (i % 2 == 0 ? -1 : 1), .2f, -3 + (i < 2 ? -1.5f : 1.5f)), new Vector3(.5f, .4f, .4f), new Color(.55f, .55f, .55f)); Block(s, "Cinder", new Vector3(-6 + (i % 2 == 0 ? -1 : 1), .2f, -10 + (i < 2 ? -1.5f : 1.5f)), new Vector3(.5f, .4f, .4f), new Color(.55f, .55f, .55f)); }
            for (int i = 0; i < 16; i++) Block(s, "Fence", new Vector3(-30 + i * 4, .8f, 14), new Vector3(3.9f, 1.6f, .1f), new Color(.45f, .38f, .3f));
            // the garage: a tin shed, open at the front, a workbench, a gas can, the tarp
            Color tin = new Color(.55f, .58f, .6f); Block(s, "Shed back", new Vector3(-20, 2, 12.4f), new Vector3(8, 4, .2f), tin, .4f); for (int sd = -1; sd <= 1; sd += 2) Block(s, "Shed side", new Vector3(-20 + sd * 4, 2, 8.6f), new Vector3(.2f, 4, 7.6f), tin, .4f);
            Block(s, "Shed roof", new Vector3(-20, 4.1f, 8.6f), new Vector3(8.6f, .2f, 8), tin * .8f, .4f); Block(s, "Bench", new Vector3(-23, .9f, 11.6f), new Vector3(1.6f, .1f, 1), wood); Block(s, "Bench legs", new Vector3(-23, .45f, 11.6f), new Vector3(1.5f, .9f, .9f), wood * .7f);
            Block(s, "Gas can", new Vector3(-17.2f, .3f, 11.5f), new Vector3(.35f, .5f, .2f), new Color(.8f, .12f, .1f)); Glow(s, "Shed bulb", new Vector3(-20, 3.85f, 9), new Vector3(.2f, .2f, .2f), new Color(1, .85f, .6f), 3);
            Lamp(s, new Vector3(-20, 3.6f, 8.6f), new Color(1, .8f, .55f), 2.5f, 10);
            tarp = Block(s, "Tarp", new Vector3(-20, 1.1f, 8.6f), new Vector3(2.6f, 1.8f, 5), new Color(.25f, .35f, .5f), .1f);
        }

        /// <summary>Link's living room: wood paneling, 412 trophies, a couch, a tiny CRT TV glowing blue.</summary>
        void BuildRoom(Transform s)
        {
            Color panel = new Color(.42f, .27f, .15f), carpet = new Color(.45f, .35f, .2f), gold = new Color(1, .78f, .3f);
            Block(s, "Floor", new Vector3(0, -.1f, 0), new Vector3(9, .2f, 7), carpet, .05f); Block(s, "Ceiling", new Vector3(0, 3.1f, 0), new Vector3(9, .2f, 7), new Color(.7f, .66f, .58f));
            Block(s, "Back wall", new Vector3(0, 1.5f, 3.5f), new Vector3(9, 3, .2f), panel); Block(s, "Front wall", new Vector3(0, 1.5f, -3.5f), new Vector3(9, 3, .2f), panel); for (int sd = -1; sd <= 1; sd += 2) Block(s, "Side wall", new Vector3(sd * 4.5f, 1.5f, 0), new Vector3(.2f, 3, 7), panel);
            for (int i = 0; i < 18; i++) Block(s, "Panel seam", new Vector3(-4.3f + i * .5f, 1.5f, 3.38f), new Vector3(.03f, 3, .03f), panel * .6f);
            // trophies on every shelf (one mesh: 412 of them would be a lot of draw calls)
            var cups = new List<CombineInstance>(); var cyl = Geo.Cylinder(.06f, .22f, 8, .1f); var bas = Geo.Box(new Vector3(.12f, .06f, .12f)); var rnd = new System.Random(9);
            void Shelf(Vector3 a, Vector3 dir, int n, float yaw) { Block(s, "Shelf", a + dir * (n * .14f) + new Vector3(0, -.05f, 0), new Vector3(Mathf.Abs(dir.x) * n * .3f + .3f, .05f, Mathf.Abs(dir.z) * n * .3f + .3f), panel * .8f); for (int i = 0; i < n; i++) { var p = a + dir * (i * .28f); float h = .8f + (float)rnd.NextDouble() * .9f; cups.Add(new CombineInstance { mesh = cyl, transform = Matrix4x4.TRS(p + Vector3.up * .14f * h, Quaternion.identity, new Vector3(1, h, 1)) }); cups.Add(new CombineInstance { mesh = bas, transform = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one) }); } }
            for (int r = 0; r < 4; r++) { Shelf(new Vector3(-4.1f, 1.1f + r * .5f, -2.6f), Vector3.forward, 19, 0); Shelf(new Vector3(4.1f, 1.1f + r * .5f, -2.6f), Vector3.forward, 19, 0); Shelf(new Vector3(-4.1f, 1.95f + r * .3f, 3.2f), Vector3.right, 29, 0); }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(cups.ToArray(), true, true); Part(s, "Trophies", m, Assets.Surface("", gold, .85f, .8f), Vector3.zero, Quaternion.identity);
            // couch, blanket, TV, lamp
            Color couch = new Color(.55f, .45f, .25f); Block(s, "Couch seat", new Vector3(0, .25f, 2.4f), new Vector3(2.6f, .5f, 1), couch); Block(s, "Couch back", new Vector3(0, .75f, 2.85f), new Vector3(2.6f, 1, .3f), couch); for (int sd = -1; sd <= 1; sd += 2) Block(s, "Couch arm", new Vector3(sd * 1.4f, .5f, 2.4f), new Vector3(.25f, .6f, 1), couch);
            blanket = Block(s, "Crocheted blanket", new Vector3(.62f, .62f, 2.15f), new Vector3(.62f, .1f, .5f), new Color(.85f, .35f, .55f), .05f);
            Block(s, "TV stand", new Vector3(0, .3f, -2.6f), new Vector3(1.1f, .6f, .6f), new Color(.3f, .2f, .12f)); Block(s, "TV", new Vector3(0, .85f, -2.6f), new Vector3(.7f, .55f, .55f), new Color(.15f, .14f, .13f));
            tvScreen = Glow(s, "TV screen", new Vector3(0, .87f, -2.32f), new Vector3(.54f, .4f, .02f), new Color(.55f, .75f, 1), 3); Pipe(s, "Antenna", new Vector3(0, 1.12f, -2.6f), new Vector3(-.3f, 1.5f, -2.6f), .01f, new Color(.7f, .7f, .7f)); Pipe(s, "Antenna", new Vector3(0, 1.12f, -2.6f), new Vector3(.3f, 1.5f, -2.6f), .01f, new Color(.7f, .7f, .7f));
            Lamp(s, new Vector3(0, 1, -2.1f), new Color(.5f, .7f, 1), 2.6f, 6); Lamp(s, new Vector3(-2.2f, 1.6f, 2.6f), new Color(1, .7f, .4f), .9f, 5);
            Block(s, "Lamp table", new Vector3(-2.2f, .3f, 2.6f), new Vector3(.5f, .6f, .5f), panel); Part(s, "Lamp shade", Geo.Cylinder(.25f, .35f, 12, .15f), Assets.Surface("", new Color(1, .85f, .6f), .2f, 0, 1.5f), new Vector3(-2.2f, 1.2f, 2.6f), Quaternion.identity);
            Block(s, "Framed photo", new Vector3(1.4f, 1.9f, 3.38f), new Vector3(.6f, .45f, .04f), gold, .8f); Block(s, "Photo", new Vector3(1.4f, 1.9f, 3.35f), new Vector3(.5f, .35f, .02f), new Color(.7f, .5f, .45f));
        }

        /// <summary>Vance Salvage and Smelting at night: a crucible of molten metal, a car crusher, scrap, the chalkboard, the press podium.</summary>
        void BuildLair(Transform s)
        {
            Color ground = new Color(.22f, .2f, .19f), steel = new Color(.3f, .3f, .32f), molten = new Color(1, .45f, .1f), yellow = new Color(.95f, .72f, .1f), chalk = new Color(.93f, .93f, .9f);
            Block(s, "Ground", new Vector3(0, -.5f, 0), new Vector3(120, 1, 120), ground, .2f);
            Part(s, "Crucible", Geo.Cylinder(1.6f, 1.2f, 20, 1.8f), Assets.Surface("", steel, .3f, .5f), new Vector3(5.2f, .6f, 4.6f), Quaternion.identity);
            Part(s, "Molten", Geo.Cylinder(1.6f, .05f, 20), Assets.Surface("", molten, .2f, 0, 5), new Vector3(5.2f, 1.18f, 4.6f), Quaternion.identity);
            Part(s, "Furnace", Geo.Cylinder(2.4f, 8, 16, 1.6f), Assets.Surface("", steel * .8f, .3f, .5f), new Vector3(8.5f, 4, 9), Quaternion.identity); Glow(s, "Furnace mouth", new Vector3(8.5f, 1.4f, 6.6f), new Vector3(1.6f, 1.2f, .1f), molten, 6);
            Pipe(s, "Chimney", new Vector3(8.5f, 8, 9), new Vector3(8.5f, 16, 9), .7f, steel * .6f);
            Lamp(s, new Vector3(5.2f, 2.4f, 4.4f), new Color(1, .5f, .2f), 6, 18);
            // the crusher and the scrap piles
            Block(s, "Crusher", new Vector3(-9, 1.5f, 9), new Vector3(5, 3, 3), yellow, .3f); Block(s, "Crusher top", new Vector3(-9, 3.6f, 9), new Vector3(5.2f, 1.2f, 3.2f), steel); Words(s, "VANCE", new Vector3(-9, 1.6f, 7.48f), 0, .8f, new Color(.1f, .1f, .1f));
            var rnd = new System.Random(5); for (int i = 0; i < 26; i++) { var c = Color.Lerp(new Color(.25f, .18f, .14f), new Color(.45f, .3f, .2f), (float)rnd.NextDouble()); Block(s, "Scrap", new Vector3(-14 + (float)rnd.NextDouble() * 30, .4f + (float)rnd.NextDouble() * 1.6f, 14 + (float)rnd.NextDouble() * 6), new Vector3(1.5f + (float)rnd.NextDouble() * 2.5f, .8f + (float)rnd.NextDouble(), 1 + (float)rnd.NextDouble() * 2), c, .2f, Quaternion.Euler((float)rnd.NextDouble() * 20, (float)rnd.NextDouble() * 180, (float)rnd.NextDouble() * 20)); }
            // the chalkboard: Loretta drawn in chalk, with arrows to what's inside her
            Block(s, "Chalkboard", new Vector3(-3, 1.75f, 4.05f), new Vector3(3.2f, 2, .08f), new Color(.12f, .2f, .15f), .1f); Block(s, "Frame", new Vector3(-3, 1.75f, 4.1f), new Vector3(3.35f, 2.15f, .05f), new Color(.45f, .3f, .18f));
            for (int sd = -1; sd <= 1; sd += 2) Pipe(s, "Easel leg", new Vector3(-3 + sd * 1.4f, 0, 4.3f), new Vector3(-3 + sd * 1.2f, 2.9f, 4.15f), .04f, new Color(.45f, .3f, .18f));
            void Chalk(Vector2 a, Vector2 b) { var d = b - a; Block(s, "Chalk", new Vector3(-3 + (a.x + b.x) / 2, 1.75f + (a.y + b.y) / 2, 3.99f), new Vector3(d.magnitude, .03f, .01f), chalk, .1f, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)); }
            Chalk(new Vector2(-.9f, -.75f), new Vector2(-.4f, .05f)); Chalk(new Vector2(-.4f, .05f), new Vector2(.1f, -.75f)); Chalk(new Vector2(-.9f, -.75f), new Vector2(.1f, -.75f)); Chalk(new Vector2(-.55f, .05f), new Vector2(-.55f, .45f)); Chalk(new Vector2(-.25f, .05f), new Vector2(-.25f, .45f)); Chalk(new Vector2(-.55f, .45f), new Vector2(-.25f, .45f));
            Chalk(new Vector2(-.55f, .45f), new Vector2(-.4f, .85f)); Chalk(new Vector2(-.25f, .45f), new Vector2(-.4f, .85f));
            Words(s, "LORETTA", new Vector3(-3.4f, 1.0f + .62f, 3.98f), 0, .16f, chalk); Words(s, "Pt", new Vector3(-2.35f, 2.15f, 3.98f), 0, .22f, chalk); Words(s, "Pd", new Vector3(-2.1f, 1.75f, 3.98f), 0, .22f, chalk); Words(s, "Rh", new Vector3(-2.35f, 1.35f, 3.98f), 0, .22f, chalk);
            Chalk(new Vector2(-.3f, .25f), new Vector2(.55f, .4f)); Chalk(new Vector2(-.3f, .2f), new Vector2(.8f, 0)); Chalk(new Vector2(-.3f, .15f), new Vector2(.55f, -.4f)); Words(s, "$$$$$", new Vector3(-1.95f, 2.55f, 3.98f), 0, .2f, new Color(.6f, 1, .6f), -6);
            // the press podium (the TV news shots), daylight side of the yard
            Block(s, "Podium", new Vector3(-14, .42f, 10.2f), new Vector3(.8f, .84f, .5f), new Color(.15f, .12f, .1f)); Block(s, "Podium gold", new Vector3(-14, .62f, 9.94f), new Vector3(.7f, .3f, .02f), new Color(1, .78f, .25f), .8f);
            Pipe(s, "Mic", new Vector3(-14, .84f, 10.1f), new Vector3(-14, 1.1f, 9.98f), .015f, new Color(.1f, .1f, .1f)); Ball(s, "Mic head", new Vector3(-14, 1.13f, 9.96f), new Vector3(.06f, .06f, .06f), new Color(.1f, .1f, .1f));
            Block(s, "Banner", new Vector3(-14, 2.6f, 13), new Vector3(7, 2.2f, .1f), new Color(.08f, .08f, .08f)); Words(s, "VANCE SALVAGE & SMELTING", new Vector3(-14, 2.9f, 12.93f), 0, .38f, new Color(1, .78f, .25f)); Words(s, "WE BUY ANYTHING METAL", new Vector3(-14, 2.25f, 12.93f), 0, .2f, Color.white);
            // the framed prom photo Magnus throws in, the calculator receipt, the cutter
            photo = Block(s, "Prom photo", Vector3.zero, new Vector3(.32f, .24f, .03f), new Color(1, .78f, .3f), .8f); Block(photo, "Picture", new Vector3(0, 0, -.02f), new Vector3(.26f, .18f, .01f), new Color(.8f, .45f, .5f));
        }

        /// <summary>The local news desk.</summary>
        void BuildNews(Transform s)
        {
            Block(s, "Floor", new Vector3(0, -.05f, 0), new Vector3(12, .1f, 10), new Color(.2f, .22f, .3f)); Block(s, "Backdrop", new Vector3(0, 2, 2.6f), new Vector3(9, 4, .1f), new Color(.12f, .25f, .55f));
            Glow(s, "Backdrop band", new Vector3(0, 2.9f, 2.53f), new Vector3(9, .25f, .02f), new Color(.5f, .8f, 1), 2); Words(s, "SLAG CITY 6 NEWS", new Vector3(1.6f, 2.35f, 2.52f), 0, .35f, Color.white);
            Block(s, "Desk", new Vector3(0, .35f, 0), new Vector3(3, .7f, .9f), new Color(.85f, .86f, .9f), .6f); Glow(s, "Desk stripe", new Vector3(0, .5f, -.46f), new Vector3(3, .12f, .02f), new Color(.3f, .6f, 1), 2);
            Block(s, "Papers", new Vector3(-.25f, .71f, .1f), new Vector3(.3f, .02f, .4f), Color.white);
        }

        void BuildCar(Car k)
        {
            var d = GameTuning.I.vehicles[k.def]; var root = new GameObject("Car " + k.id).transform; root.SetParent(sets[k.set], false); k.root = root;
            var m = PackModel.Mat(d.hullHex, k.paint, k.wreck); var rig = PackModel.BuildVehicle(d, root, m);
            for (int i = 0; i < rig.wheels.Count; i++) k.wheels.Add((rig.wheels[i], rig.wheels[i].localRotation, i < rig.radii.Count ? rig.radii[i] : .45f));
            bool first = true; foreach (var r in root.GetComponentsInChildren<Renderer>()) { var b = r.bounds; b.center -= root.position; if (first) { k.box = b; first = false; } else k.box.Encapsulate(b); }
            Color steel = new Color(.75f, .76f, .78f);
            if (k.spikesAt >= 0) { k.spikes = new GameObject("Spikes").transform; k.spikes.SetParent(root, false); for (int i = -2; i <= 2; i++) Part(k.spikes, "Spike", Geo.Cylinder(.09f, .45f, 8, 0), Assets.Surface("", steel, .7f, .8f), new Vector3(k.box.center.x + i * k.box.extents.x * .38f, k.box.min.y + .55f, k.box.max.z + .2f), Quaternion.Euler(90, 0, 0)); }
            if (k.nameAt >= 0) { k.name = Words(root, "", new Vector3(k.box.max.x + .03f, k.box.center.y - .05f, k.box.center.z), 90, .34f, new Color(1, .9f, .4f), -4); k.name.fontStyle = FontStyle.Italic; }
            if (k.fireAt >= 0 || k.fireballAt >= 0) { k.fire = Part(root, "Fire", Geo.Flames(false), Assets.Flame(4), new Vector3(k.box.center.x, k.box.max.y + .4f, k.box.max.z - .6f), Quaternion.identity); k.fire.gameObject.SetActive(false); }
            if (k.fireballAt >= 0) { k.fireball = Part(root, "Fireball", Geo.Flames(true), Assets.Blast(4.5f), new Vector3(k.box.center.x + .4f, k.box.min.y + .5f, k.box.min.z - .5f), Quaternion.identity); k.fireball.gameObject.SetActive(false); }
            if (k.speaker) { Part(root, "Loudspeaker", Geo.Cylinder(.15f, .6f, 12, .45f), Assets.Surface("", new Color(.85f, .85f, .82f), .5f), new Vector3(k.box.center.x, k.box.max.y + .4f, k.box.center.z + .5f), Quaternion.Euler(-90, 0, 0)); }
        }

        /// <summary>Loretta: a stainless catalytic converter, heat shield ribs and pipes, in a red sequin dress and a blonde beehive.</summary>
        void BuildLoretta()
        {
            lorettaRoot = new GameObject("Loretta").transform; lorettaRoot.SetParent(sets[Porch], false); var t = lorettaRoot; Color steel = new Color(.78f, .8f, .82f), red = new Color(.85f, .05f, .12f), blonde = new Color(1, .86f, .45f);
            Part(t, "Dress", Geo.Cylinder(.3f, .55f, 18, .14f), Assets.Surface("", red, .95f, .6f, .4f), new Vector3(0, .275f, 0), Quaternion.identity);
            Part(t, "Converter", Geo.Cylinder(.15f, .42f, 18), Assets.Surface("", steel, .9f, .9f), new Vector3(0, .72f, 0), Quaternion.identity);
            for (int i = 0; i < 4; i++) Part(t, "Heat shield rib", Geo.Cylinder(.158f, .025f, 18), Assets.Surface("", steel * .85f, .8f, .9f), new Vector3(0, .58f + i * .09f, 0), Quaternion.identity);
            Part(t, "Neck pipe", Geo.Cylinder(.05f, .14f, 12), Assets.Surface("", steel * .9f, .8f, .9f), new Vector3(0, 1, 0), Quaternion.identity);
            Part(t, "Sash", Geo.Box(new Vector3(.32f, .06f, .32f)), Assets.Surface("", red, .95f, .6f, .4f), new Vector3(0, .58f, 0), Quaternion.Euler(0, 0, 15));
            lorettaWigSocket = new GameObject("Wig socket").transform; lorettaWigSocket.SetParent(t, false); lorettaWigSocket.localPosition = new Vector3(0, 1.08f, 0);
            wig = new GameObject("Beehive").transform; wig.SetParent(t, false); Ball(wig, "Hive", new Vector3(0, .2f, 0), new Vector3(.3f, .44f, .3f), blonde, .3f); Ball(wig, "Bow", new Vector3(0, .32f, .14f), new Vector3(.12f, .06f, .05f), red, .6f);
            helmet = new GameObject("Helmet").transform; helmet.SetParent(wig, false); helmet.localPosition = new Vector3(0, .26f, 0); Ball(helmet, "Shell", Vector3.zero, new Vector3(.36f, .34f, .36f), Color.white, .8f); Ball(helmet, "Stripe", new Vector3(0, .02f, 0), new Vector3(.08f, .36f, .38f), red, .8f);
            helmet.gameObject.SetActive(false);
        }

        void BuildPerson(Actor a, Transform set)
        {
            var prefab = Resources.Load<GameObject>("Humans/character-" + a.model); if (!prefab) { Debug.LogWarning("Intro: missing human " + a.model); return; }
            var go = Instantiate(prefab, set); go.name = a.id; a.root = go.transform; a.root.localScale = Vector3.one * a.scale; a.clips = new Dictionary<string, AnimationClip>();
            var an = prefab.GetComponent<Animation>(); if (an) foreach (AnimationState st in an) a.clips[st.name] = st.clip; var mine = go.GetComponent<Animation>(); if (mine) mine.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = humanMat; if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true; }
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) { if (tr.name == "head") a.head = tr; else if (tr.name == "arm-left") a.armL = tr; else if (tr.name == "arm-right") a.armR = tr; else if (tr.name == "torso") a.torso = tr; }
            // the head and hands from the bind pose: props are placed relative to them
            Bounds hb = new Bounds(Vector3.up * .55f, Vector3.one * .4f), bb = new Bounds(Vector3.up * .25f, new Vector3(.9f, .5f, .3f));
            foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (r.name.Contains("head")) hb = r.sharedMesh.bounds; else if (r.name.Contains("body")) bb = r.sharedMesh.bounds; }
            var headBind = BindPos(prefab, "head"); a.headCenter = hb.center - headBind; a.headSize = hb.size;
            a.handL = new Vector3(bb.min.x, BindPos(prefab, "arm-left").y, 0) - BindPos(prefab, "arm-left"); a.handR = new Vector3(bb.max.x, BindPos(prefab, "arm-right").y, 0) - BindPos(prefab, "arm-right");
            if (a.head) { a.headRest = a.head.localRotation; Props(a); }
        }
        static Vector3 BindPos(GameObject prefab, string bone) { foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) if (t.name == bone) return prefab.transform.InverseTransformPoint(t.position); return Vector3.zero; }

        /// <summary>Hair, glasses, coats and tools on the bones (in the model's own units, before scaling).</summary>
        void Props(Actor a)
        {
            Vector3 c = a.headCenter, sz = a.headSize; var h = a.head;
            if (a.hair.a > 0) { Block(h, "Mullet", c + new Vector3(0, -sz.y * .28f, -sz.z * .46f), new Vector3(sz.x * .86f, sz.y * .5f, sz.z * .2f), a.hair, .1f); }
            if (a.aviators) { var g = Resources.Load<GameObject>("Humans/aid-sunglasses"); if (g) { var gl = Instantiate(g, h); gl.name = "Aviators"; foreach (var r in gl.GetComponentsInChildren<Renderer>()) r.sharedMaterial = humanMat; gl.transform.localPosition = c + new Vector3(0, sz.y * .1f, sz.z * .5f); gl.transform.localScale = Vector3.one; a.glasses = gl.transform; } }
            if (a.loupe) { Part(h, "Loupe", Geo.Cylinder(.03f, .05f, 10), Assets.Surface("", new Color(.1f, .1f, .1f), .6f), c + new Vector3(sz.x * .16f, sz.y * .04f, sz.z * .53f), Quaternion.Euler(90, 0, 0)); }
            if (a.rollers) for (int i = 0; i < 5; i++) Part(h, "Roller", Geo.Cylinder(.035f, .12f, 10), Assets.Surface("", new Color(1, .55f, .75f), .4f), c + new Vector3(-sz.x * .3f + i * sz.x * .15f, sz.y * .52f, -sz.z * .05f), Quaternion.Euler(90, 0, 0));
            if (a.headset) { Block(h, "Headset band", c + new Vector3(0, sz.y * .52f, 0), new Vector3(sz.x * 1.05f, .02f, .03f), new Color(.1f, .1f, .1f)); Block(h, "Mic boom", c + new Vector3(sz.x * .4f, -sz.y * .15f, sz.z * .4f), new Vector3(.02f, .02f, .16f), new Color(.1f, .1f, .1f)); Ball(h, "Mic", c + new Vector3(sz.x * .3f, -sz.y * .2f, sz.z * .5f), Vector3.one * .04f, new Color(.1f, .1f, .1f)); }
            if (a.torso)
            {
                if (a.robe) Block(a.torso, "Bathrobe", new Vector3(0, .06f, 0), new Vector3(.34f, .2f, .26f), new Color(.45f, .12f, .14f), .05f);
                if (a.fur) { Ball(a.torso, "Fur collar", new Vector3(0, .13f, 0), new Vector3(.36f, .12f, .3f), new Color(.45f, .3f, .2f), .05f); Block(a.torso, "Fur coat", new Vector3(0, .02f, -.01f), new Vector3(.34f, .22f, .28f), new Color(.5f, .34f, .22f), .05f); }
            }
            if (a.cutter && a.armR) { var hand = a.handR * .9f; Part(a.armR, "Cutter body", Geo.Cylinder(.05f, .28f, 10), Assets.Surface("", new Color(.95f, .7f, .1f), .4f), hand + new Vector3(0, 0, .12f), Quaternion.Euler(90, 0, 0)); jawA = Block(a.armR, "Jaw", hand + new Vector3(.02f, 0, .32f), new Vector3(.03f, .04f, .16f), new Color(.2f, .2f, .22f), .6f); jawB = Block(a.armR, "Jaw", hand + new Vector3(-.02f, 0, .32f), new Vector3(.03f, .04f, .16f), new Color(.2f, .2f, .22f), .6f); }
            if (a.id == "dwayne" && a.armL) { Block(a.armL, "Clipboard", a.handL * .9f + new Vector3(0, 0, .06f), new Vector3(.12f, .16f, .01f), new Color(.6f, .45f, .25f)); }
            if (a.id == "dwayne" && a.armR) { Block(a.armR, "Calculator", a.handR * .9f + new Vector3(0, 0, .05f), new Vector3(.08f, .02f, .11f), new Color(.2f, .22f, .25f)); receipt = Block(a.armR, "Receipt", a.handR * .9f + new Vector3(0, -.01f, .1f), new Vector3(.05f, .003f, .1f), Color.white); }
            if (a.id == "reporter" && a.armR) { Pipe(a.armR, "Mic stick", a.handR * .9f, a.handR * .9f + new Vector3(0, 0, .14f), .012f, new Color(.1f, .1f, .1f)); Ball(a.armR, "Foam", a.handR * .9f + new Vector3(0, 0, .17f), Vector3.one * .07f, new Color(.85f, .15f, .15f)); }
            if (a.id == "dorothy" && a.armR) { Block(a.armR, "Binoculars", a.handR * .9f + new Vector3(0, 0, .04f), new Vector3(.1f, .05f, .07f), new Color(.1f, .1f, .1f)); }
            if (a.id == "younglink" && a.armR) { Block(a.armR, "Comb", a.handR * .9f + new Vector3(0, .02f, .03f), new Vector3(.01f, .02f, .1f), new Color(.1f, .1f, .1f)); }
        }

        Actor[] fans; void BuildFans()
        {
            var list = new List<Actor>(); var rnd = new System.Random(11); for (int i = 0; i < Fans.Length; i++)
            {
                bool north = i % 2 == 0; float x = -18 + i * 3.2f + (float)rnd.NextDouble(); var a = new Actor { id = "fan" + i, model = Fans[i], beats = new[] { B(0, Bowl, x, 2.05f, north ? 49.1f : -49.1f, north ? 180 : 0, i % 3 == 0 ? "jump" : "emote-yes") } };
                BuildPerson(a, sets[Bowl]); if (a.root) list.Add(a);
            }
            fans = list.ToArray();
        }
        #endregion -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (preview) return; float dt = Time.unscaledDeltaTime; t += dt;
            if (t > (finale ? 1 : .25f) && SkipPressed()) { Finish(); return; }
            while (nextCue < cues.Length && cues[nextCue].time <= t) Fire(cues[nextCue++]);
            foreach (var l in Lines) if (!l.played && l.at <= t) { l.played = true; Speak(l); }
            Blips(); Evaluate(t); if (t >= Length) Finish();
        }
        void LateUpdate() { if (!preview) Cursor.visible = false; }
        static bool SkipPressed()
        {
            var kb = Keyboard.current; if (kb != null && kb.anyKey.wasPressedThisFrame) return true; var m = Mouse.current; if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) return true;
            var ts = Touchscreen.current; if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) return true;
            foreach (var p in Gamepad.all) if (p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame || p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame) return true;
            return false;
        }
        void Finish()
        {
            if (Live == this) Live = null; RestoreLighting(); if (hidden) hidden.SetActive(true); var G = GameManager.I; if (G) G.cam.enabled = true; var then = done; done = null; Destroy(gameObject); then?.Invoke();
        }
        void OnDestroy() { if (preview) RestoreLighting(); foreach (var mt in new[] { humanMat, textMat }) if (mt) { if (Application.isPlaying) Destroy(mt); else DestroyImmediate(mt); } }
        void Fire(Cue c)
        {
            if (c.music != null) { AudioMan.Music(c.music); return; }
            AudioMan.Play(c.sfx, cam.transform.position + cam.transform.forward * 3, c.vol, c.pitch, 400);
            if (c.sfx == "explosion_big" && cam) FX.Explosion(cam.transform.position + cam.transform.forward * 90 + Vector3.up * 40, 6, "none", 0);
        }
        /// <summary>Plays a line's recorded voice; with no recording, a creak or a soft blip stands in.</summary>
        void Speak(Line l)
        {
            if (voice != null && l.clips.Length > 0) { foreach (var c in l.clips) voice.PlayOneShot(c, 1); return; }
            if (l.who == "LORETTA") AudioMan.Play("clang", cam.transform.position + cam.transform.forward * 2, .35f, 1.9f, 50);
        }
        int blipLine = -1, blipCount;
        void Blips()
        {
            int i = LineIndex(t); if (i < 0) return; var l = Lines[i]; if (l.clips.Length > 0 || l.who == "LORETTA") return; if (i != blipLine) { blipLine = i; blipCount = 0; }
            float since = t - l.at; if (since < Duration(l) - .4f && since > blipCount * .16f) { blipCount++; AudioMan.UI("ui_move", .08f); }
        }

        float now; Shot shot; float shotStart;
        /// <summary>Poses everything and places the camera for time <paramref name="time"/>. Deterministic, so the editor can scrub it.</summary>
        public void Evaluate(float time)
        {
            now = time; shotStart = 0; shot = shots[shots.Length - 1]; foreach (var x in shots) { if (time < shotStart + x.length) { shot = x; break; } shotStart += x.length; }
            if (time >= Length) shotStart = Length - shot.length; float u = Mathf.Min(time - shotStart, shot.length); float act = shot.freeze ? shotStart : time;
            for (int i = 0; i < sets.Length; i++) sets[i].gameObject.SetActive(i == shot.set); Apply(shot.mood);
            if (vhsVol) vhsVol.weight = shot.vhs ? 1 : 0; if (tvVol) tvVol.weight = shot.tv > 0 ? 1 : 0;
            foreach (var k in cars) PoseCar(k, act);
            foreach (var a in people) PosePerson(a, act); foreach (var a in fans) PosePerson(a, act);
            if (finale) FinaleMoments(act); else { PoseLoretta(act); Moments(act); }
            var eye = shot.cam(u); var at = shot.look(u); shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.4f);
            if (shake > 0 && !preview) { float n = time * 31; eye += new Vector3(Mathf.PerlinNoise(n, 1) - .5f, Mathf.PerlinNoise(n, 7) - .5f, 0) * shake * .4f; }
            cam.transform.SetPositionAndRotation(Origin + eye, Quaternion.LookRotation(at - eye)); cam.fieldOfView = shot.fov; cam.farClipPlane = 600; cam.nearClipPlane = .05f;
        }

        // ---- cars
        Car FindCar(string id) { foreach (var k in cars) if (k.id == id) return k; return cars[0]; }
        static bool Shown(Vector2[] w, float time) { if (w == null) return true; foreach (var r in w) if (time >= r.x && time < r.y) return true; return false; }
        void PoseCar(Car k, float time)
        {
            bool on = Shown(k.shown, time); k.root.gameObject.SetActive(on); if (!on) return;
            var p = PathAt(k.path, time); var pos = new Vector3(p.x, k.y, p.y); var rot = Quaternion.LookRotation(Heading(k, time));
            if (!float.IsNaN(k.yaw) && time < k.yawUntil) rot = Quaternion.Euler(0, k.yaw + (time > k.spinAt && k.spin != 0 ? Mathf.Min(1.3f, time - k.spinAt) * k.spin * (1 - .35f * Mathf.Min(1.3f, time - k.spinAt)) : 0), 0);
            foreach (var j in k.hops) if (time > j.start && time < j.end) { float w = (time - j.start) / (j.end - j.start); pos.y += 4 * j.height * w * (1 - w); rot = rot * Quaternion.AngleAxis(360 * j.rolls * Ease(w), Vector3.forward); }
            k.root.localPosition = pos; k.root.localRotation = rot;
            float dist = Travelled(k, time); foreach (var (w, q, r) in k.wheels) if (w) w.localRotation = Quaternion.AngleAxis(dist / Mathf.Max(.2f, r) * Mathf.Rad2Deg, Vector3.right) * q;
            if (k.spikes) k.spikes.gameObject.SetActive(time >= k.spikesAt);
            if (k.name) { int n = Mathf.Clamp(Mathf.FloorToInt((time - k.nameAt) / 1f * 7), 0, 7); k.name.text = "Loretta".Substring(0, n); }
            if (k.fire) { bool burn = k.fireAt >= 0 && time >= k.fireAt; k.fire.gameObject.SetActive(burn); if (burn) { float f = 1 + Mathf.Sin(time * 23) * .15f + Mathf.Sin(time * 37) * .1f; k.fire.localScale = new Vector3(1.2f, 1.8f * f, 1.2f); } }
            if (k.fireball) { float e = time - k.fireballAt; bool on2 = e > 0 && e < .9f; k.fireball.gameObject.SetActive(on2); if (on2) k.fireball.localScale = Vector3.one * (.4f + e * 3.4f); }
        }
        public Vector3 CarPos(string id, float time) { var k = FindCar(id); var p = PathAt(k.path, time); return SetAt[k.set] + new Vector3(p.x, k.y, p.y); }
        Vector3 Heading(Car k, float time)
        {
            var a = PathAt(k.path, time - .15f); var b = PathAt(k.path, time + .15f); var d = new Vector3(b.x - a.x, 0, b.y - a.y);
            if (d.sqrMagnitude < 1e-4f) for (float back = .3f; back < 200; back += .3f) { a = PathAt(k.path, time - back); b = PathAt(k.path, time - back + .3f); d = new Vector3(b.x - a.x, 0, b.y - a.y); if (d.sqrMagnitude > 1e-4f) break; }
            if (d.sqrMagnitude < 1e-4f) { a = PathAt(k.path, k.path[0].x); b = PathAt(k.path, k.path[k.path.Length - 1].x); d = new Vector3(b.x - a.x, 0, b.y - a.y); }
            return d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized;
        }
        float Travelled(Car k, float time) { float s = 0; var a = PathAt(k.path, 0); for (float x = .1f; x <= time; x += .1f) { var b = PathAt(k.path, x); s += (b - a).magnitude; a = b; } return s; }
        /// <summary>Smooth (Catmull-Rom) position along keys of (time, x, z); holds still before the first and after the last.</summary>
        static Vector2 PathAt(Vector3[] keys, float time)
        {
            if (time <= keys[0].x || keys.Length == 1) return new Vector2(keys[0].y, keys[0].z); int n = keys.Length; if (time >= keys[n - 1].x) return new Vector2(keys[n - 1].y, keys[n - 1].z);
            int i = 0; while (i < n - 2 && time > keys[i + 1].x) i++;
            Vector2 P(int j) { j = Mathf.Clamp(j, 0, n - 1); return new Vector2(keys[j].y, keys[j].z); }
            float u = (time - keys[i].x) / Mathf.Max(1e-4f, keys[i + 1].x - keys[i].x); Vector2 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
            if (i == 0) p0 = p1 - (p2 - p1); if (i + 1 == n - 1) p3 = p2 + (p2 - p1);
            if (p1 == P(i - 1) || p1 == p2) p0 = p1; if (p2 == p3 || p1 == p2) p3 = p2; // parked: start and stop gently instead of overshooting
            float u2 = u * u, u3 = u2 * u; return .5f * (2 * p1 + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (-p0 + 3 * p1 - 3 * p2 + p3) * u3);
        }

        // ---- people
        Actor FindPerson(string id) { foreach (var a in people) if (a.id == id) return a; return people[0]; }
        /// <summary>A person's head, in set space plus the set's offset (the space the shots use).</summary>
        public Vector3 Head(string id) { var a = FindPerson(id); if (!a.head) return Vector3.zero; return a.head.TransformPoint(a.headCenter) - Origin; }
        /// <summary>A camera spot in front of someone's face: dist ahead, side to their right, up above eye level.</summary>
        public Vector3 Front(string id, float dist, float side, float up = 0) { var a = FindPerson(id); var f = Vector3.ProjectOnPlane(a.root.forward, Vector3.up).normalized; return Head(id) + f * dist + Vector3.Cross(Vector3.up, f) * side + Vector3.up * up; }
        void PosePerson(Actor a, float time)
        {
            if (!a.root) return; bool on = Shown(a.shown, time); int bi = 0; for (int i = 0; i < a.beats.Length; i++) if (a.beats[i].t <= time) bi = i; var b = a.beats[bi]; var prev = a.beats[Mathf.Max(0, bi - 1)];
            if (bi != a.at) { a.at = bi; a.root.SetParent(sets[b.set], false); }
            a.root.gameObject.SetActive(on); if (!on) return;
            Vector3 pos = b.p; float yaw = b.yaw; string clip = b.clip == "dance" ? "holding-both" : b.clip; float since = time - b.t; float pace = 1;
            if (b.move > 0 && since < b.move && prev.set == b.set && prev.ride == null) { float w = Ease(since / b.move); pos = Vector3.Lerp(prev.p, b.p, w); var d = b.p - prev.p; d.y = 0; if (d.sqrMagnitude > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; clip = d.magnitude / b.move > 2.5f ? "sprint" : "walk"; since = time - b.t; }
            else if (b.move > 0) since -= b.move;
            var rot = Quaternion.Euler(0, yaw, 0);
            if (b.clip == "dance") { rot = Quaternion.Euler(0, yaw + Mathf.Sin(time * .7f) * 22, 0); pos += new Vector3(Mathf.Sin(time * .7f) * .12f, 0, Mathf.Cos(time * .7f) * .06f); }
            if (b.ride != null) { var k = FindCar(b.ride); pos = k.root.localPosition + k.root.localRotation * k.Seat(a.id != "loretta"); rot = k.root.localRotation; }
            a.root.localPosition = pos; a.root.localRotation = rot;
            if (a.head) a.head.localRotation = a.headRest; // clips without head keys would otherwise keep the last turn or nod
            if (a.clips.TryGetValue(clip, out var ac) && ac)
            {
                bool loop = ac.wrapMode == WrapMode.Loop || clip == "idle" || clip == "walk" || clip == "sprint" || clip.StartsWith("emote") || clip == "jump" || clip.EndsWith("shoot");
                float ph = a.id.StartsWith("fan") ? a.id.GetHashCode() % 100 * .013f : 0; float ct = (since + ph) * pace; ct = loop ? Mathf.Repeat(ct, ac.length) : Mathf.Min(ct, ac.length - .001f); ac.SampleAnimation(a.root.gameObject, Mathf.Max(0, ct));
                a.root.localScale = Vector3.one * a.scale;
            }
            // talking: a nod and a tilt while their line plays
            if (a.head && Talking(a.id, time, out float amt)) a.head.localRotation *= Quaternion.Euler(Mathf.Sin(time * 9) * 7 * amt, Mathf.Sin(time * 5.3f) * 5 * amt, Mathf.Sin(time * 3.1f) * 3 * amt);
        }
        bool Talking(string id, float time, out float amt)
        {
            amt = 0; int i = LineIndex(time); if (i < 0) return false; var l = Lines[i];
            bool mine = Speaker.TryGetValue(l.who, out var who) && who == id || l.who == "MAGNUS & DWAYNE" && (id == "magnus" || id == "dwayne"); if (!mine) return false; amt = Mathf.Clamp01((time - l.at) * 4) * Mathf.Clamp01((l.at + Duration(l) - time) * 3); return amt > 0;
        }

        // ---- Loretta, the wig, the tarp, the photo, the flamingo and everything else that happens once
        public Vector3 LorettaPos() { return lorettaRoot.position - Origin + Vector3.up * .7f; }
        void PoseLoretta(float time)
        {
            var link = FindPerson("link"); int set = -1; Vector3 p = Vector3.zero; Quaternion q = Quaternion.identity; Car k;
            if (time >= 22 && time < 50) { set = Porch; var lr = link.root; q = lr.localRotation * Quaternion.Euler(0, 180, 0); p = lr.localPosition + lr.localRotation * new Vector3(0, .22f, .46f);
                float dip = time > 43 && time < 44.4f ? Ease((time - 43) / .5f) * (1 - Ease((time - 43.9f) / .5f)) : 0; q *= Quaternion.Euler(-60 * dip, 0, 0); p += lr.localRotation * new Vector3(0, -.25f * dip, .15f * dip); }
            else if (time >= 50 && time < 78) { set = Room; p = new Vector3(.62f, .5f, 2.2f); q = Quaternion.Euler(0, 180, 0); }
            else if (time >= 105 && time < 109.5f) { set = Porch; p = new Vector3(-23, .95f, 11.6f); q = Quaternion.Euler(0, 160, 0); }
            else if (time >= 109.5f && time < 124) { set = Porch; k = FindCar("sb"); p = k.root.localPosition + k.root.localRotation * k.Seat(false, 1.25f); q = k.root.localRotation; }
            else if (time >= 124 && time < 144) { set = Bowl; k = FindCar("sb26"); p = k.root.localPosition + k.root.localRotation * k.Seat(false, 1.25f); q = k.root.localRotation; }
            if (time >= 120.2f && time < 121 || time >= 75 && time < 75.6f) q *= Quaternion.Euler(Mathf.Sin(time * 40) * 4, 0, Mathf.Sin(time * 33) * 4); // a creak is a little shiver
            lorettaRoot.gameObject.SetActive(set >= 0); if (set < 0) return; if (lorettaRoot.parent != sets[set]) lorettaRoot.SetParent(sets[set], false);
            lorettaRoot.localPosition = p; lorettaRoot.localRotation = q; blanket.gameObject.SetActive(time >= 50 && time < 78); helmet.gameObject.SetActive(time >= 110.6f && time < 150);
            // the wig: falls off in the dip, lands on the flamingo, Link puts it back
            Vector3 home = lorettaWigSocket.position; Vector3 bird = flamingo.position + Vector3.up * .98f + flamingo.forward * .02f;
            if (time >= 43.7f && time < 45.6f)
            {
                wig.SetParent(sets[Porch], true); Vector3 w;
                if (time < 44.3f) { float e = (time - 43.7f) / .6f; w = Vector3.Lerp(home, bird, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .6f; }
                else if (time < 45.0f) w = bird; else { var hand = link.armR ? link.armR.TransformPoint(link.handR) : home; w = time < 45.25f ? Vector3.Lerp(bird, hand, (time - 45) / .25f) : Vector3.Lerp(hand, home, Ease((time - 45.25f) / .35f)); }
                wig.position = w; wig.rotation = Quaternion.Euler(0, 0, time < 44.3f ? (time - 43.7f) * 300 : 0);
            }
            else { if (wig.parent != lorettaWigSocket) wig.SetParent(lorettaWigSocket, false); wig.localPosition = Vector3.zero; wig.localRotation = Quaternion.identity; }
        }
        void Moments(float time)
        {
            var link = FindPerson("link");
            // Link turns his head to Loretta when the news says "interior"
            if (time > 71.3f && time < 78 && link.head) link.head.localRotation *= Quaternion.Euler(0, -55 * Ease((time - 71.3f) / 1.4f), 0);
            // the aviators: on the face, except when he slides them on in the garage and lowers them in the bowl
            if (link.glasses) { float off = time >= 105 && time < 113.3f ? 1 : time >= 113.3f && time < 113.9f ? 1 - Ease((time - 113.3f) / .6f) : time >= 138.5f && time < 144 ? Ease((time - 138.5f) / .8f) * .45f : 0; link.glasses.localPosition = link.headCenter + new Vector3(0, link.headSize.y * (.1f - off * .3f), link.headSize.z * (.5f + off * .2f)); link.glasses.gameObject.SetActive(!(time >= 105 && time < 113.3f)); }
            // the tarp comes off in one yank
            if (tarp) { float e = Mathf.Clamp01((time - 105.3f) / .8f); tarp.gameObject.SetActive(time < 106.1f); tarp.localPosition = new Vector3(-20 + e * 3.5f, 1.1f + Mathf.Sin(e * Mathf.PI) * 2.2f, 8.6f - e * 1.5f); tarp.localRotation = Quaternion.Euler(0, 0, -e * 70); }
            // the porch light blows when the exhaust fires
            bool lit = time < 116.7f; if (porchLight) porchLight.enabled = lit; if (porchBulb) porchBulb.gameObject.SetActive(lit);
            // the flamingo takes the hit
            if (flamingo) { float e = time - 122.3f; flamingo.localPosition = e > 0 ? new Vector3(-1 + e * 9, Mathf.Max(0, e * 7 - e * e * 9), 1.6f + e * 2) : new Vector3(-1, 0, 1.6f); flamingo.localRotation = e > 0 ? Quaternion.Euler(e * 400, e * 220, e * 160) : Quaternion.Euler(0, 160, 0); }
            // the prom photo: in Magnus's hand, then into the crucible
            if (photo) { var mg = FindPerson("magnus"); bool held = time >= 98.6f && time < 100.6f; bool falling = time >= 100.6f && time < 101.2f; photo.gameObject.SetActive(held || falling);
                var hand = mg.armR ? mg.armR.TransformPoint(mg.handR * .9f) : Vector3.zero; var pot = sets[Lair].TransformPoint(new Vector3(5.2f, 1.2f, 4.6f));
                if (held) { photo.position = hand; photo.rotation = mg.root.rotation; } else if (falling) { float e = (time - 100.6f) / .6f; photo.position = Vector3.Lerp(hand, pot, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .4f; photo.rotation = mg.root.rotation * Quaternion.Euler(e * 200, 0, e * 90); } }
            // Dwayne's receipt keeps printing
            if (receipt) { float len = time >= 91.2f && time < 105 ? Mathf.Min(1, (time - 91.2f) / 5) * 4 + .05f : .05f; receipt.localScale = new Vector3(1, 1, len / .1f * .1f / .1f); }
            // Rosa's cutter jaws snap
            if (jawA && jawB) { float o = time >= 97.3f && time < 100 ? Mathf.Abs(Mathf.Sin((time - 97.3f) * 9)) * 25 : 6; jawA.localRotation = Quaternion.Euler(0, o, 0); jawB.localRotation = Quaternion.Euler(0, -o, 0); }
            // fan signs: 1998, then tonight
            foreach (var s in signs98) s.gameObject.SetActive(time < 22); foreach (var s in signs26) s.gameObject.SetActive(time >= 124);
            // smoke over the 1998 wrecks
            for (int i = 0; i < smokes.Length; i++)
            {
                var src = FindCar(i % 2 == 0 ? "w5" : "w6"); float ph = Mathf.Repeat(time * .35f + i * .25f, 1); bool on = time < 22; smokes[i].gameObject.SetActive(on); if (!on) continue;
                smokes[i].localPosition = src.root.localPosition + new Vector3(Mathf.Sin(i * 2.1f) * .6f + ph * 1.5f, 1.2f + ph * 7, Mathf.Cos(i * 1.7f) * .6f); smokes[i].localScale = Vector3.one * (.8f + ph * 3.2f);
            }
            if (tvScreen) tvScreen.localScale = new Vector3(1, 1, 1) * (1 + Mathf.Sin(time * 17) * .01f);
        }

        // ---- captions, letterbox, the tape and the TV, the title
        int LineIndex(float time) { int k = -1; for (int i = 0; i < Lines.Length; i++) if (Lines[i].at <= time) k = i; if (k < 0) return -1; var l = Lines[k]; return time < l.at + Duration(l) ? k : -1; }
        float Duration(Line l) { float d = 0; foreach (var c in l.clips) d = Mathf.Max(d, c.length); return d > 0 ? d + .35f : Mathf.Clamp(l.text.Length * .062f + .9f, 1.1f, 9.5f); }
        static Texture2D lines, noise; static readonly System.Random hiss = new System.Random(1);
        void OnGUI()
        {
            if (preview) return; float W = Screen.width, H = Screen.height, k = H / 1080f; var old = GUI.color; var white = Texture2D.whiteTexture;
            if (!lines) { lines = new Texture2D(1, 4) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point }; lines.SetPixels(new[] { new Color(0, 0, 0, .35f), new Color(0, 0, 0, .1f), Color.clear, Color.clear }); lines.Apply(); }
            Rect frame = new Rect(0, 0, W, H);
            if (shot.vhs)
            {   // 4:3 tape: pillarbox, scanlines, a rolling tracking band, PLAY and the date
                float w = H * 4 / 3f; frame = new Rect((W - w) / 2, 0, w, H); GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, frame.x, H), white); GUI.DrawTexture(new Rect(frame.xMax, 0, W - frame.xMax, H), white);
                GUI.color = Color.white; GUI.DrawTextureWithTexCoords(frame, lines, new Rect(0, 0, 1, H / 4)); float band = Mathf.Repeat(now * .23f, 1.3f) * H - 60 * k; GUI.color = new Color(1, 1, 1, .08f); GUI.DrawTexture(new Rect(frame.x, band, w, 26 * k), white);
                GUI.color = Color.white; var vcr = Style(Mathf.RoundToInt(44 * k), TextAnchor.UpperLeft, Color.white); GUI.Label(new Rect(frame.x + 50 * k, 40 * k, 400 * k, 60 * k), now < 17 ? "PLAY ▶" : "PAUSE ‖", vcr);
                vcr.alignment = TextAnchor.LowerRight; GUI.Label(new Rect(frame.x, H - 110 * k, w - 50 * k, 60 * k), "OCT 17 1998   9:42 PM", vcr); vcr.alignment = TextAnchor.UpperRight; GUI.Label(new Rect(frame.x, 40 * k, w - 50 * k, 60 * k), "SP", vcr);
                if (now > 20.4f) Static(frame, Mathf.Clamp01((now - 20.4f) / 1.2f));
            }
            else if (shot.tv > 0)
            {   // the TV in Link's living room: a fat plastic bezel, scanlines, the station bug and a chyron
                float bz = 70 * k; GUI.color = new Color(.12f, .11f, .1f); GUI.DrawTexture(new Rect(0, 0, W, bz), white); GUI.DrawTexture(new Rect(0, H - bz, W, bz), white); GUI.DrawTexture(new Rect(0, 0, bz * 1.4f, H), white); GUI.DrawTexture(new Rect(W - bz * 1.4f, 0, bz * 1.4f, H), white);
                frame = new Rect(bz * 1.4f, bz, W - bz * 2.8f, H - bz * 2); GUI.color = Color.white; GUI.DrawTextureWithTexCoords(frame, lines, new Rect(0, 0, 1, H / 4));
                GUI.color = new Color(.85f, .1f, .1f); GUI.DrawTexture(new Rect(frame.x + 60 * k, frame.yMax - 190 * k, frame.width * .62f, 64 * k), white); GUI.color = new Color(.1f, .14f, .3f); GUI.DrawTexture(new Rect(frame.x + 60 * k, frame.yMax - 126 * k, frame.width * .62f, 44 * k), white);
                GUI.color = Color.white; GUI.Label(new Rect(frame.x + 80 * k, frame.yMax - 190 * k, frame.width, 64 * k), shot.tv == 1 ? "BREAKING: DERBY DRAMA" : "LIVE: VANCE SALVAGE & SMELTING", Style(Mathf.RoundToInt(44 * k), TextAnchor.MiddleLeft, Color.white));
                GUI.Label(new Rect(frame.x + 80 * k, frame.yMax - 126 * k, frame.width, 44 * k), shot.tv == 1 ? "BRENDA KASTLE  ·  SLAG CITY 6" : "MAGNUS \"THE MELTER\" VANCE CHALLENGES A LEGEND", Style(Mathf.RoundToInt(28 * k), TextAnchor.MiddleLeft, Kit.Dim));
                GUI.Label(new Rect(frame.xMax - 260 * k, frame.y + 30 * k, 220 * k, 50 * k), "6  LIVE", Style(Mathf.RoundToInt(36 * k), TextAnchor.MiddleRight, new Color(1, 1, 1, .8f)));
            }
            else if (!shot.black) { GUI.color = Color.black; float bar = 92 * k; GUI.DrawTexture(new Rect(0, 0, W, bar), white); GUI.DrawTexture(new Rect(0, H - bar, W, bar), white); frame = new Rect(0, bar, W, H - bar * 2); }
            if (shot.black) { GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, W, H), white); }
            // captions, always on
            int li = LineIndex(now); if (li >= 0) Caption(Lines[li], frame, k);
            if (now >= TitleAt && now < 147)
            {
                float a = Mathf.Clamp01((now - TitleAt) / .4f) * Mathf.Clamp01((146.8f - now) / .4f); GUI.color = new Color(1, 1, 1, a); GUI.Label(new Rect(0, H * .26f, W, H * .3f), Title, Style(Mathf.RoundToInt(230 * k), TextAnchor.MiddleCenter, Kit.Paper));
                GUI.color = new Color(1, 1, 1, a * Mathf.Clamp01((now - TaglineAt) / .6f)); GUI.Label(new Rect(0, H * .56f, W, 70 * k), Tagline, Style(Mathf.RoundToInt(54 * k), TextAnchor.MiddleCenter, Kit.Amber)); GUI.Label(new Rect(0, H * .63f, W, 40 * k), Small, Style(Mathf.RoundToInt(26 * k), TextAnchor.MiddleCenter, Kit.Dim));
            }
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(t - 1) * .6f); GUI.Label(new Rect(0, H - 80 * k, W - 40 * k, 70 * k), "Press any key to skip", Style(Mathf.RoundToInt(22 * k), TextAnchor.MiddleRight, Kit.Dim));
            // fades: in at the start, dips between scenes, out at the end
            float fade = Mathf.Clamp01(1 - now / .8f) + Mathf.Clamp01((now - (Length - .6f)) / .6f); foreach (float b in dips) fade = Mathf.Max(fade, 1 - Mathf.Abs(now - b) / .3f);
            if (fade > 0) { GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, W, H), white); }
            GUI.color = old;
        }
        void Static(Rect r, float amt)
        {
            if (!noise) noise = new Texture2D(160, 120) { filterMode = FilterMode.Point }; var px = noise.GetPixels32(); for (int i = 0; i < px.Length; i++) { byte v = (byte)hiss.Next(256); px[i] = new Color32(v, v, v, 255); } noise.SetPixels32(px); noise.Apply();
            GUI.color = new Color(1, 1, 1, amt); GUI.DrawTexture(r, noise); GUI.color = Color.white;
        }
        void Caption(Line l, Rect frame, float k)
        {
            Color tag = Cast.TryGetValue(l.who, out var c) ? c : Kit.Paper; float w = Mathf.Min(frame.width - 80 * k, 1500 * k), x = frame.x + (frame.width - w) / 2, y = frame.yMax - 150 * k;
            var body = Style(Mathf.RoundToInt(38 * k), TextAnchor.UpperCenter, Kit.Paper); body.wordWrap = true; float h = body.CalcHeight(new GUIContent(l.text), w); y = Mathf.Min(y, frame.yMax - h - 30 * k);
            GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(x - 20 * k, y - 44 * k, w + 40 * k, h + 56 * k), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(x, y - 42 * k, w, 38 * k), l.who, Style(Mathf.RoundToInt(28 * k), TextAnchor.MiddleCenter, tag)); GUI.Label(new Rect(x, y, w, h), l.text, body);
        }
        GUIStyle Style(int size, TextAnchor a, Color c) { var s = new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = a, wordWrap = false }; s.normal.textColor = c; return s; }

        // ---- editor preview helpers
        public string CaptionAt(float time) { if (time >= TitleAt && time < 147) return Title + "  /  " + Tagline; int i = LineIndex(time); return i < 0 ? "" : Lines[i].who + ": " + Lines[i].text; }
        public int ShotAt(float time) { float start = 0; for (int i = 0; i < shots.Length; i++) { if (time < start + shots[i].length) return i + 1; start += shots[i].length; } return shots.Length; }
        public string LookAt(float time) { Evaluate(time); return (shot.vhs ? "VHS " : "") + (shot.tv > 0 ? "TV " : "") + (shot.black ? "BLACK " : ""); }
    }
}
