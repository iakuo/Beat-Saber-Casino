using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace BeatGamesCasino.Logic
{
    /// <summary>Squeezes speech to a quarter of its size (IMA ADPCM, 16 kHz). Every packet can be read on its own, so a lost one is only a tiny gap.</summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000, Frame = 640, Size = 4 + Frame / 2; // 40 ms
        static readonly int[] Move = { -1, -1, -1, -1, 2, 4, 6, 8 }, Steps = MakeSteps();
        static int[] MakeSteps() { var s = new int[89]; double v = 7; for (int i = 0; i < 89; i++) { s[i] = Math.Min(32767, (int)v); v = Math.Max(v * 1.1, v + 1); } return s; }
        static void Step(int code, ref int p, ref int i) { int st = Steps[i], d = st >> 3; if ((code & 4) != 0) d += st; if ((code & 2) != 0) d += st >> 1; if ((code & 1) != 0) d += st >> 2; p = Math.Max(-32768, Math.Min(32767, (code & 8) != 0 ? p - d : p + d)); i = Math.Max(0, Math.Min(88, i + Move[code & 7])); }
        public static byte[] Encode(float[] x, byte seq, ref int p, ref int i)
        {
            var b = new byte[Size]; b[0] = seq; b[1] = (byte)i; b[2] = (byte)p; b[3] = (byte)(p >> 8);
            for (int n = 0; n < Frame; n++) { int d = (int)(Math.Max(-1, Math.Min(1, x[n])) * 32767) - p, st = Steps[i], c = 0; if (d < 0) { c = 8; d = -d; } if (d >= st) { c |= 4; d -= st; } if (d >= st >> 1) { c |= 2; d -= st >> 1; } if (d >= st >> 2) c |= 1; Step(c, ref p, ref i); b[4 + n / 2] |= (byte)(n % 2 == 0 ? c : c << 4); }
            return b;
        }
        public static float[] Decode(byte[] b)
        {
            if (b == null || b.Length != Size || b[1] > 88) return null; int i = b[1], p = (short)(b[2] | b[3] << 8); var x = new float[Frame]; for (int n = 0; n < Frame; n++) { Step(b[4 + n / 2] >> (n % 2 * 4) & 15, ref p, ref i); x[n] = p / 32768f; } return x;
        }
    }

    /// <summary>Tells speech from background noise by following how loud the room is.</summary>
    public class VoiceGate
    {
        double floor = .004; int hold; public double Level { get; private set; }
        public bool Open(float[] x) { double s = 0; foreach (float v in x) s += v * v; Level = Math.Sqrt(s / x.Length); if (Level < floor) floor = Math.Max(.0008, floor * .8 + Level * .2); else floor = Math.Min(.03, floor * 1.004); if (Level > Math.Max(.004, floor * 2.8)) hold = 10; else if (hold > 0) hold--; return hold > 0; }
    }

    /// <summary>One person's voice: evens out network jitter and mixes it in at a left and right volume. Filled by the game, drained by the sound thread.</summary>
    public class VoiceLine
    {
        const int Cap = 16384; readonly float[] ring = new float[Cap]; long write; double read; bool playing, any; byte last; float l, r; public volatile float Left, Right;
        public void Push(byte seq, float[] x)
        {
            lock (ring) { sbyte d = (sbyte)(seq - last); if (any && d <= 0 && d > -25) return; any = true; last = seq; foreach (float v in x) ring[(int)(write++ % Cap)] = v; if (write - read > 8000) read = write - 2400; } // never more than half a second behind
        }
        public void Mix(float[] o, int channels, double step)
        {
            lock (ring)
            {
                if (!playing) { if (write - read < 1920) return; playing = true; } int n = o.Length / channels;
                for (int k = 0; k < n; k++) { long a = (long)read; if (a + 1 >= write) { playing = false; read = write; break; } float f = (float)(read - a), v = ring[(int)(a % Cap)] * (1 - f) + ring[(int)((a + 1) % Cap)] * f; l += (Left - l) * .002f; r += (Right - r) * .002f; if (channels == 1) o[k] += v * (l + r) * .5f; else { o[k * channels] += v * l; o[k * channels + 1] += v * r; } read += step; }
            }
        }
    }

    /// <summary>Plays sound on a Windows output device of your choice. Unity itself can only use the one the game is on.</summary>
    public sealed class WaveOut : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Caps { public ushort Mid, Pid; public uint Ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public uint Formats; public ushort Channels, Reserved; public uint Support; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Format { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }
        [StructLayout(LayoutKind.Sequential)] struct Header { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }
        [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern uint waveOutGetDevCapsW(UIntPtr id, out Caps c, uint size);
        [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr h, uint id, ref Format f, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr h, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr h, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr h, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr h);
        public const int Rate = 48000; const int Frames = 960, Buffers = 4; static readonly uint HS = (uint)Marshal.SizeOf(typeof(Header)); static readonly int FlagAt = (int)Marshal.OffsetOf(typeof(Header), "Flags");
        IntPtr h; readonly IntPtr[] hdr = new IntPtr[Buffers], data = new IntPtr[Buffers]; Thread thread; volatile bool stop; readonly Action<float[]> fill; public volatile bool Lost; public int Played;
        /// <summary>Windows cuts these names at 31 letters.</summary>
        public static List<string> Names() { var l = new List<string>(); uint n = waveOutGetNumDevs(); for (uint i = 0; i < n; i++) { Caps c; if (waveOutGetDevCapsW((UIntPtr)i, out c, (uint)Marshal.SizeOf(typeof(Caps))) == 0) l.Add(c.Name); else l.Add(""); } return l; }
        public WaveOut(string name, Action<float[]> fill)
        {
            this.fill = fill; int id = Names().IndexOf(name); if (id < 0) throw new InvalidOperationException("output device not found: " + name); var f = new Format { Tag = 1, Channels = 2, Rate = Rate, Bits = 16, Align = 4, Bytes = Rate * 4 }; uint e = waveOutOpen(out h, (uint)id, ref f, IntPtr.Zero, IntPtr.Zero, 0); if (e != 0) throw new InvalidOperationException("output device would not open, code " + e);
            for (int i = 0; i < Buffers; i++) { data[i] = Marshal.AllocHGlobal(Frames * 4); hdr[i] = Marshal.AllocHGlobal((int)HS); Marshal.StructureToPtr(new Header { Data = data[i], Length = Frames * 4 }, hdr[i], false); waveOutPrepareHeader(h, hdr[i], HS); } thread = new Thread(Run) { IsBackground = true, Name = "casino voice", Priority = ThreadPriority.AboveNormal }; thread.Start();
        }
        void Run()
        {
            var mix = new float[Frames * 2]; var pcm = new short[Frames * 2]; var queued = new bool[Buffers]; int n = 0;
            while (!stop) { if (queued[n] && (Marshal.ReadInt32(hdr[n], FlagAt) & 1) == 0) { Thread.Sleep(3); continue; } Array.Clear(mix, 0, mix.Length); try { fill(mix); } catch (Exception) { } for (int i = 0; i < mix.Length; i++) pcm[i] = (short)(Math.Max(-1, Math.Min(1, mix[i])) * 32767); Marshal.Copy(pcm, 0, data[n], pcm.Length); if (waveOutWrite(h, hdr[n], HS) != 0) { Lost = true; return; } queued[n] = true; Played++; n = (n + 1) % Buffers; }
        }
        public void Dispose()
        {
            if (h == IntPtr.Zero) return; stop = true; if (!thread.Join(1000)) return; waveOutReset(h); for (int i = 0; i < Buffers; i++) { waveOutUnprepareHeader(h, hdr[i], HS); Marshal.FreeHGlobal(hdr[i]); Marshal.FreeHGlobal(data[i]); } waveOutClose(h); h = IntPtr.Zero;
        }
    }
}
