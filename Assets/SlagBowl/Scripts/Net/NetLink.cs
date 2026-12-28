using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>One message being written or read. Reading past the end throws, so a broken or hostile message is dropped instead of doing something odd.</summary>
    public class NetBuf
    {
        public byte[] a = new byte[1024]; public int n, at;
        public NetBuf Clear() { n = at = 0; return this; }
        void Need(int k) { if (n + k > a.Length) Array.Resize(ref a, Mathf.Max(a.Length * 2, n + k)); }
        void Left(int k) { if (k < 0 || at + k > n) throw new FormatException("message too short"); }
        public void Load(byte[] src, int from, int len) { n = at = 0; Need(len); Buffer.BlockCopy(src, from, a, 0, len); n = len; }

        public void Byte(int v) { Need(1); a[n++] = (byte)v; }
        public void SByte(int v) { Byte((byte)(sbyte)Mathf.Clamp(v, -128, 127)); }
        public void Bool(bool v) { Byte(v ? 1 : 0); }
        public void Short(int v) { Need(2); a[n++] = (byte)v; a[n++] = (byte)(v >> 8); }
        public void Int(int v) { Need(4); for (int i = 0; i < 4; i++) a[n++] = (byte)(v >> i * 8); }
        public void Float(float v) { Int(BitConverter.SingleToInt32Bits(v)); }
        public void Half(float v) { Short(Mathf.FloatToHalf(v)); }
        public void Double(double v) { long l = BitConverter.DoubleToInt64Bits(v); Int((int)l); Int((int)(l >> 32)); }
        public void V3(Vector3 v) { Float(v.x); Float(v.y); Float(v.z); }
        public void H3(Vector3 v) { Half(v.x); Half(v.y); Half(v.z); }
        public void Rot(Quaternion q) { Short((short)(q.x * 32767)); Short((short)(q.y * 32767)); Short((short)(q.z * 32767)); Short((short)(q.w * 32767)); }
        public void Str(string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); int k = Mathf.Min(b.Length, 200); Byte(k); Need(k); Buffer.BlockCopy(b, 0, a, n, k); n += k; }

        public int RByte() { Left(1); return a[at++]; }
        public int RSByte() { return (sbyte)RByte(); }
        public bool RBool() { return RByte() != 0; }
        public int RShort() { Left(2); int v = a[at] | a[at + 1] << 8; at += 2; return v; }
        public int RInt() { Left(4); int v = a[at] | a[at + 1] << 8 | a[at + 2] << 16 | a[at + 3] << 24; at += 4; return v; }
        static float Sane(float f) { if (float.IsNaN(f) || float.IsInfinity(f)) throw new FormatException("bad number"); return f; }
        public float RFloat() { return Sane(BitConverter.Int32BitsToSingle(RInt())); }
        public float RHalf() { return Sane(Mathf.HalfToFloat((ushort)RShort())); }
        public double RDouble() { uint lo = (uint)RInt(); long hi = RInt(); double d = BitConverter.Int64BitsToDouble(hi << 32 | lo); if (double.IsNaN(d) || double.IsInfinity(d)) throw new FormatException("bad number"); return d; }
        public Vector3 RV3() { float x = RFloat(), y = RFloat(); return new Vector3(x, y, RFloat()); }
        public Vector3 RH3() { float x = RHalf(), y = RHalf(); return new Vector3(x, y, RHalf()); }
        public Quaternion RRot() { float x = (short)RShort(), y = (short)RShort(), z = (short)RShort(), w = (short)RShort(); var q = new Quaternion(x, y, z, w); return q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < 1 ? Quaternion.identity : q.normalized; }
        public string RStr() { int k = RByte(); Left(k); var s = Encoding.UTF8.GetString(a, at, k); at += k; return s; }
    }

    /// <summary>The wire between the machines. The game only knows this, so direct connections today and Steam's relay later are the same to it.
    /// Peer numbers belong to the link: the host sees one per guest, a guest only ever talks to peer 0, the host.</summary>
    public interface INetLink
    {
        void Poll(); void Send(int peer, byte[] data, int len, bool reliable); void Flush(); void Drop(int peer); void Close();
        Action<int> Joined { get; set; } Action<int> Left { get; set; } Action<int, byte[], int> Got { get; set; }
        /// <summary>Set once the link can't work: the port is taken, or nobody answered.</summary>
        string Failed { get; }
    }

    /// <summary>Straight connection over the internet or a home network (Unity Transport, UDP). No account and no service behind it. From the internet the host's router has to let the port through.</summary>
    public class DirectLink : INetLink
    {
        NetworkDriver drv; NetworkPipeline sure, quick; readonly Dictionary<int, NetworkConnection> peers = new Dictionary<int, NetworkConnection>(); readonly Dictionary<int, Queue<byte[]>> waiting = new Dictionary<int, Queue<byte[]>>(); int nextPeer; bool host, up; byte[] buf = new byte[4096];
        public Action<int> Joined { get; set; } public Action<int> Left { get; set; } public Action<int, byte[], int> Got { get; set; } public string Failed { get; private set; }

        void Open()
        {
            var s = new NetworkSettings(); s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 8, disconnectTimeoutMS: 10000); s.WithFragmentationStageParameters(payloadCapacity: 32 * 1024); s.WithReliableStageParameters(windowSize: 64);
            drv = NetworkDriver.Create(s); sure = drv.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage)); quick = drv.CreatePipeline(typeof(UnreliableSequencedPipelineStage)); up = true;
        }
        /// <summary>onlyThisPc: listens to this computer alone, for tests (and no Windows firewall question).</summary>
        public static DirectLink Host(ushort port, bool onlyThisPc = false)
        {
            var l = new DirectLink { host = true }; l.Open(); var at = (onlyThisPc ? NetworkEndpoint.LoopbackIpv4 : NetworkEndpoint.AnyIpv4).WithPort(port);
            if (l.drv.Bind(at) != 0 || l.drv.Listen() != 0) l.Failed = "Port " + port + " is already in use on this PC."; return l;
        }
        public static DirectLink Join(string ip, ushort port)
        {
            var l = new DirectLink(); l.Open(); if (!NetworkEndpoint.TryParse(ip, port, out var at)) { l.Failed = "That is not an address."; return l; } l.peers[0] = l.drv.Connect(at); l.waiting[0] = new Queue<byte[]>(); return l;
        }

        readonly List<int> ids = new List<int>();
        public void Poll()
        {
            if (!up || Failed != null) return; drv.ScheduleUpdate().Complete();
            if (host) { NetworkConnection c; while ((c = drv.Accept()) != default) { int id = ++nextPeer; peers[id] = c; waiting[id] = new Queue<byte[]>(); Joined?.Invoke(id); if (!up) return; } }
            ids.Clear(); ids.AddRange(peers.Keys);
            foreach (int id in ids)
            {
                if (!peers.TryGetValue(id, out var c)) continue; NetworkEvent.Type e;
                while (up && peers.ContainsKey(id) && (e = drv.PopEventForConnection(c, out var r)) != NetworkEvent.Type.Empty)
                {
                    if (e == NetworkEvent.Type.Connect) Joined?.Invoke(id);
                    else if (e == NetworkEvent.Type.Disconnect) { peers.Remove(id); waiting.Remove(id); if (!host) Failed = "Could not reach the host, or the host left."; Left?.Invoke(id); }
                    else if (e == NetworkEvent.Type.Data) { int n = r.Length; if (n > buf.Length) buf = new byte[n]; r.ReadBytes(new Span<byte>(buf, 0, n)); Got?.Invoke(id, buf, n); }
                }
                if (!up) return;
            }
        }
        bool Push(int peer, byte[] d, int len, NetworkPipeline p)
        {
            if (!peers.TryGetValue(peer, out var c) || drv.GetConnectionState(c) != NetworkConnection.State.Connected) return true; if (drv.BeginSend(p, c, out var w) != 0) return false;
            if (!w.WriteBytes(new Span<byte>(d, 0, len))) { drv.AbortSend(w); return false; } return drv.EndSend(w) >= 0;
        }
        public void Send(int peer, byte[] d, int len, bool reliable)
        {
            if (!up || !peers.ContainsKey(peer)) return; if (!reliable) { Push(peer, d, len, quick); return; }
            var q = waiting[peer]; if (q.Count == 0 && Push(peer, d, len, sure)) return; var copy = new byte[len]; Buffer.BlockCopy(d, 0, copy, 0, len); q.Enqueue(copy); /* the send window is full: keep the order and try again next frame */
        }
        public void Flush() { if (!up || Failed != null) return; foreach (var kv in waiting) while (kv.Value.Count > 0 && Push(kv.Key, kv.Value.Peek(), kv.Value.Peek().Length, sure)) kv.Value.Dequeue(); drv.ScheduleFlushSend().Complete(); }
        public void Drop(int peer) { if (up && peers.TryGetValue(peer, out var c)) { c.Disconnect(drv); peers.Remove(peer); waiting.Remove(peer); } }
        public void Close() { if (!up) return; foreach (var c in peers.Values) c.Disconnect(drv); drv.ScheduleUpdate().Complete(); peers.Clear(); up = false; drv.Dispose(); }
    }

    /// <summary>A bad connection for testing: holds back everything sent and loses some of the quick messages. Each side delays what it sends, so the round trip is twice the delay.</summary>
    public class LagLink : INetLink
    {
        readonly INetLink to; readonly float delay, jitter, loss; readonly System.Random rnd = new System.Random(7); class Held { public double due; public int peer; public byte[] d; public bool sure; } readonly List<Held> held = new List<Held>(); double lastSure;
        public LagLink(INetLink to, float delay, float jitter, float loss) { this.to = to; this.delay = delay; this.jitter = jitter; this.loss = loss; }
        public Action<int> Joined { get { return to.Joined; } set { to.Joined = value; } } public Action<int> Left { get { return to.Left; } set { to.Left = value; } } public Action<int, byte[], int> Got { get { return to.Got; } set { to.Got = value; } } public string Failed { get { return to.Failed; } }
        public void Poll() { to.Poll(); }
        public void Send(int peer, byte[] d, int len, bool reliable)
        {
            if (!reliable && rnd.NextDouble() < loss) return; double due = Time.realtimeSinceStartupAsDouble + delay + rnd.NextDouble() * jitter; if (reliable) lastSure = due = Math.Max(due, lastSure);
            var c = new byte[len]; Buffer.BlockCopy(d, 0, c, 0, len); held.Add(new Held { due = due, peer = peer, d = c, sure = reliable });
        }
        public void Flush() { double now = Time.realtimeSinceStartupAsDouble; for (int i = 0; i < held.Count; i++) if (held[i].due <= now) { var h = held[i]; held.RemoveAt(i--); to.Send(h.peer, h.d, h.d.Length, h.sure); } to.Flush(); }
        public void Drop(int peer) { to.Drop(peer); } public void Close() { to.Close(); }
    }
}
