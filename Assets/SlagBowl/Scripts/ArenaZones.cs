using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Busy zones for generated fight arenas. The board deals one module per square and leaves wide gaps between them; a zone fills the
    /// gap where four squares meet, so those four modules and the zone read as one crowded block with wide open ground between blocks: room to drive comes first, so nothing is put in the lanes.
    /// The number of zones is arenaZones in GameTuning. Every zone keeps lanes of at least 12 m, so cars and rivals can drive through.</summary>
    public partial class Arena
    {
        /// <summary>Middle of each zone, and spots inside zones where SpawnExtras puts fire vents.</summary>
        [System.NonSerialized] public readonly List<Vector3> zones = new List<Vector3>(), zoneVents = new List<Vector3>();
        const float ZoneR = 17;

        void Zones(float s, int M)
        {
            zones.Clear(); zoneVents.Clear(); int want = Mathf.RoundToInt(GameTuning.I.arenaZones * Mathf.Clamp(half * half / 40000, .25f, 1.2f)); if (want <= 0 || id > 2) return;
            var r = new System.Random(seed * 31 + 7); var at = new List<Vector2>(); for (int x = -M; x < M; x++) for (int z = -M; z < M; z++) at.Add(new Vector2((x + .5f) * s, (z + .5f) * s));
            for (int i = at.Count - 1; i > 0; i--) { int k = r.Next(i + 1); (at[i], at[k]) = (at[k], at[i]); }
            // the one nearest the start comes first, because that is where a fight begins
            for (int n = 0; n < 1 && n < at.Count; n++) { int best = -1; float bd = 1e9f; for (int i = n; i < at.Count; i++) { float d = (new Vector3(at[i].x, 0, at[i].y) - playerStart).magnitude; if (d >= 48 && d < bd && WallDist(at[i].x, at[i].y) > ZoneR + 14 && !OnTrack(at[i].x, at[i].y, ZoneR + 2)) { bd = d; best = i; } } if (best >= 0) (at[n], at[best]) = (at[best], at[n]); }
            int[][] kinds = { new[] { 0, 1, 2, 3, 5, 1 }, new[] { 0, 3, 4, 0, 2, 5 }, new[] { 4, 3, 5, 2, 4, 0 } }; int turn = r.Next(6);
            foreach (var c in at)
            {
                if (zones.Count >= want) break; var p = new Vector3(c.x, 0, c.y); if ((p - playerStart).magnitude < 48 || WallDist(c.x, c.y) < ZoneR + 14 || OnTrack(c.x, c.y, ZoneR + 2) || Hilly && OnTier(c.x, c.y, ZoneR + 3)) continue; bool clash = false; foreach (var q in zones) if ((q - p).magnitude < s * (track.Count > 0 ? 1.4f : 1.9f)) clash = true; if (clash) continue;
                float by = Pad(c.x, c.y, ZoneR, 7); zones.Add(p); Zone(kinds[id][turn++ % 6], c.x, c.y, by, r.Next(4) * 90, r);
            }
        }

        void Zone(int kind, float x, float z, float by, float yaw, System.Random r)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 W(float lx, float lz) { return new Vector3(x, 0, z) + q * new Vector3(lx, 0, lz); }
            void Box(float lx, float y, float lz, float w, float h, float l, Material m, float ry = 0) { var p = W(lx, lz); B(p.x, y + by, p.z, w, h, l, m, yaw + ry); }
            void Ramp(float lx, float lz, float w, float h, float l, float ry) { var p = W(lx, lz); R(p.x, by, p.z, w, h, l, yaw + ry, metal); }
            void Cn(float lx, float y, float lz, float ry) { var p = W(lx, lz); Can(p.x, y + by, p.z, yaw + ry); }
            void Br(float lx, float lz, int n, float y = 0) { var p = W(lx, lz); Barrels(p.x, p.z, n, y + by); }
            void Cr(float lx, float lz, float y = 0) { var p = W(lx, lz); Crate(p.x, p.z, by + y); }
            void Jk(float lx, float y, float lz, float ry, float tilt = 0) { var p = W(lx, lz); Junk(r.Next(6), p.x, y + by, p.z, new Vector3(tilt, yaw + ry, 0)); }
            void Item(PickupKind k, float lx, float lz) { var p = W(lx, lz); P(k, p.x, p.z, (WeaponId)r.Next(6)); }
            void Fire(float lx, float lz) { zoneVents.Add(W(lx, lz) + Vector3.up * by); }
            // a darker worn floor and a tall gate, so a zone reads from across the map
            int floor = District.Hex(Color.Lerp(asphalt.GetColor("_BaseColor"), Color.black, .38f)); for (int k = 0; k < 4; k++) art.Piece(new Vector3(x, by + .03f, z), new Vector3(21, .05f - k * .004f, 8.7f), q * Quaternion.Euler(0, k * 45, 0), floor, 1);
            void Gate(float lz, float w, float h) { Box(-w / 2, 0, lz, .7f, h, .7f, steel); Box(w / 2, 0, lz, .7f, h, .7f, steel); var p = W(0, lz); art.Piece(new Vector3(p.x, by + h - .9f, p.z), new Vector3(w + 1.6f, 1.8f, .5f), q, 0x232D3A); for (float t = -w / 2 + 1; t < w / 2; t += 2.4f) art.Piece(new Vector3(p.x, by + h - .9f, p.z) + q * new Vector3(t, 0, 0), new Vector3(1.1f, 1.5f, .62f), q * Quaternion.Euler(0, 0, 28), District.Amber, 1, rig.glow * .5f); }
            switch (kind)
            {
                case 0: // container alley: a drive-through lane between tall stacks, with a ramp out of one end
                    foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { Cn(sx * 9.6f, 0, sz * 6.3f, 0); if (sx * sz > 0 || r.Next(2) == 0) Cn(sx * 9.6f, 3.2f, sz * 6.3f, 0); }
                    Cn(9.6f, 6.4f, 6.3f, 0); Ramp(0, 9.2f, 5.6f, 2.4f, 8, 0); Br(11.5f, -1, 3); Fire(0, -2.4f); Gate(-14, 17, 9); Item(PickupKind.Weapon, 0, -8); break;
                case 1: // wreck ring: heaps of old cars around an open middle
                    for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward * 15; if (i % 2 == 0) { Jk(o.x, 0, o.z, 135 + i * 90); Jk(o.x, 1.45f, o.z, 20 + i * 90, 7); } else { Cn(o.x, 0, o.z, 135 + i * 90); Cn(o.x, 3.2f, o.z, 120 + i * 90); if (i == 1) Jk(o.x, 6.4f, o.z, 150, 6); } }
                    Fire(5, -1); Gate(-15, 17, 8); Item(PickupKind.Health, 0, 0); break;
                case 2: // stunt gap: jump two parked wrecks between a pair of ramps
                    Ramp(0, -9.6f, 7.5f, 3, 8.5f, 0); Ramp(0, 9.6f, 7.5f, 3, 8.5f, 180); Jk(-1.9f, 0, 0, 90); if (id == 0) Jk(2.4f, 0, 0, 86); else Br(2.6f, 0, 3); foreach (int sx in new[] { -1, 1 }) Box(sx * 12.4f, 0, 0, 1.1f, 1.25f, 9, hazard); Gate(0, 22, 11); Item(PickupKind.Turbo, 7.8f, 0); break;
                case 3: // fuel yard: broken walls around stacked barrels
                    Box(-13, 0, -3, 1.2f, 2.8f, 12, concrete); Box(4, 0, 14, 12, 2.8f, 1.2f, concrete); Box(13.5f, 0, -6, 1.2f, 2.8f, 9, concrete); Br(11, -4, 4); Br(-6, 13, 2); Cr(-11, -6); Cr(-11, -4); Cr(-11, -5, 1.7f); Fire(3, -7); Cn(-13, 2.8f, -3, 0); Cn(7, 0, 17, 90); Gate(-14, 18, 8); Item(PickupKind.Weapon, 6, 6); break;
                case 4: // slalom: staggered barriers to weave through
                    for (int i = -1; i <= 1; i++) { int sx = i == 0 ? 1 : -1; Box(sx * 7, 0, i * 14.5f, 7.5f, 1.25f, 1.1f, hazard); } Br(12.5f, 0, 3); Fire(-4, 0); Gate(-7, 24, 9); Item(PickupKind.Mines, 4.4f, 3); break;
                default: // lookout: a drive-up platform with cover on top
                    Box(0, 0, 0, 10, 3, 10, concrete); Ramp(0, -9, 7, 3, 8, 0); Ramp(9, 0, 7, 3, 8, -90); Cn(-3.2f, 3, 0, 0); Cn(-3.2f, 6.2f, 0, 0); Cn(-9.4f, 0, 3, 0); Cn(-9.4f, 3.2f, 3, 0); Cn(3, 0, 10.5f, 90); Br(-9.4f, -3, 2); Fire(8.5f, -8.5f); Item(PickupKind.Weapon, 2, 1.5f); break;
            }
        }
    }
}
