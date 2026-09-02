using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace SDBench
{
    public class BenchConfig
    {
        public string Mode = "bench";          // "prepare" (generate + save + quit) or "bench"
        public string Label = "run";
        public double Speed = 20.0;            // SpeedMultiplier applied to the mod (20 = its cap, what a temporal storm reaches)
        public int DurationSeconds = 150;
        public int RadiusChunks = 5;           // force-loaded square: (2r+1)^2 chunk columns around spawn
        public int SeedWater = 4;
        public int SeedLand = 4;
        public int SeedMixed = 4;
        public int LoadTimeoutSeconds = 240;
    }

    /// <summary>
    /// Headless benchmark for Spreading Devastation. Everything the mod under test does is
    /// reached through reflection so the same driver works against any build of it.
    /// </summary>
    public class SDBenchModSystem : ModSystem
    {
        private ICoreServerAPI sapi;
        private BenchConfig cfg;
        private string phase = "waitload";
        private double phaseStartMs;
        private int cx0, cz0;
        private long listenerId;
        private StreamWriter csv;
        private Stopwatch runClock;
        private double lastSampleMs;
        private long lastAlloc;
        private TimeSpan lastCpu;
        private int lastTicks;
        private double lastTotalMs;
        private readonly Process proc = Process.GetCurrentProcess();

        // Reflection into the mod under test
        private ModSystem sd;
        private FieldInfo fChunks, fConfig, fTotalMs, fTotalTicks, fPeak;
        private MethodInfo mStats, mForm;
        private Type tChunk;

        public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

        public override void StartServerSide(ICoreServerAPI api)
        {
            sapi = api;
            try
            {
                string path = Path.Combine(api.DataBasePath, "sdbench.json");
                cfg = File.Exists(path) ? JsonConvert.DeserializeObject<BenchConfig>(File.ReadAllText(path)) : new BenchConfig();
            }
            catch (Exception e)
            {
                api.Logger.Error("[SDBench] config: " + e);
                cfg = new BenchConfig();
            }

            api.Event.SaveGameLoaded += OnLoaded;
        }

        private void OnLoaded()
        {
            try
            {
                sd = sapi.ModLoader.GetModSystem("SpreadingDevastation.SpreadingDevastationModSystem");
                if (sd == null) { Fail("Spreading Devastation mod system not found"); return; }
                var t = sd.GetType();
                const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
                fChunks = t.GetField("devastatedChunks", F);
                fConfig = t.GetField("config", F);
                fTotalMs = t.GetField("totalProcessingTimeMs", F);
                fTotalTicks = t.GetField("totalTicksProcessed", F);
                fPeak = t.GetField("peakProcessingTimeMs", F);
                mStats = t.GetMethod("GetPerformanceStats", F);
                mForm = t.GetMethod("TryGetDevastatedForm", F, null,
                    new[] { typeof(Block), typeof(BlockPos), typeof(string).MakeByRefType(), typeof(string).MakeByRefType() }, null);
                tChunk = t.Assembly.GetType("SpreadingDevastation.DevastatedChunk");
                if (fChunks == null || fConfig == null || mStats == null || mForm == null || tChunk == null)
                {
                    Fail("reflection targets missing: " + string.Join(",", new object[] { fChunks, fConfig, mStats, mForm, tChunk }.Select(o => o == null ? "null" : "ok")));
                    return;
                }

                // Center on spawn
                int[] sp;
                try
                {
                    var dsp = sapi.WorldManager.DefaultSpawnPosition;
                    sp = dsp != null ? new[] { dsp[0], dsp[2] } : new[] { (int)sapi.World.DefaultSpawnPosition.X, (int)sapi.World.DefaultSpawnPosition.Z };
                }
                catch
                {
                    // Fresh headless server: no spawn set yet, standard worldgen spawns near the map center
                    sp = new[] { sapi.World.BlockAccessor.MapSizeX / 2, sapi.World.BlockAccessor.MapSizeZ / 2 };
                }
                cx0 = (int)Math.Floor(sp[0] / 32.0);
                cz0 = (int)Math.Floor(sp[1] / 32.0);
                int r = cfg.RadiusChunks;
                sapi.Logger.Notification($"[SDBench] mode={cfg.Mode} label={cfg.Label} speed={cfg.Speed} center chunk=({cx0},{cz0}) radius={r}");
                sapi.WorldManager.LoadChunkColumnPriority(cx0 - r, cz0 - r, cx0 + r, cz0 + r, new ChunkLoadOptions { KeepLoaded = true });

                runClock = Stopwatch.StartNew();
                phaseStartMs = 0;
                listenerId = sapi.Event.RegisterGameTickListener(Tick, 1000);
            }
            catch (Exception e)
            {
                Fail("OnLoaded: " + e);
            }
        }

        private void Fail(string msg)
        {
            sapi.Logger.Error("[SDBench] FAIL: " + msg);
            File.WriteAllText(Path.Combine(sapi.DataBasePath, $"sdbench-{cfg.Label}-FAIL.txt"), msg);
            sapi.Server.ShutDown();
        }

        private void Tick(float dt)
        {
            try
            {
                switch (phase)
                {
                    case "waitload": TickWaitLoad(); break;
                    case "run": TickRun(); break;
                }
            }
            catch (Exception e)
            {
                Fail("Tick(" + phase + "): " + e);
            }
        }

        private int CountLoaded()
        {
            int r = cfg.RadiusChunks, n = 0;
            var ba = sapi.World.BlockAccessor;
            for (int cx = cx0 - r; cx <= cx0 + r; cx++)
                for (int cz = cz0 - r; cz <= cz0 + r; cz++)
                    if (ba.GetChunk(cx, 0, cz) != null && ba.GetMapChunk(cx, cz) != null) n++;
            return n;
        }

        private void TickWaitLoad()
        {
            int r = cfg.RadiusChunks;
            int want = (2 * r + 1) * (2 * r + 1);
            int have = CountLoaded();
            double elapsed = runClock.Elapsed.TotalSeconds;
            if ((int)elapsed % 10 == 0) sapi.Logger.Notification($"[SDBench] loaded {have}/{want} columns after {elapsed:F0}s");
            if (have < want && elapsed < cfg.LoadTimeoutSeconds) return;
            if (have < want) sapi.Logger.Warning($"[SDBench] load timeout, continuing with {have}/{want}");

            if (cfg.Mode == "prepare")
            {
                sapi.Logger.Notification("[SDBench] prepare done, shutting down (world is saved on shutdown)");
                sapi.Server.ShutDown();
                phase = "done";
                return;
            }

            Seed();
            phase = "run";
            runClock.Restart();
            lastSampleMs = 0;
            lastAlloc = GC.GetTotalAllocatedBytes(true);
            lastCpu = proc.TotalProcessorTime;
            lastTicks = (int)fTotalTicks.GetValue(sd);
            lastTotalMs = (double)fTotalMs.GetValue(sd);
            csv = new StreamWriter(Path.Combine(sapi.DataBasePath, $"sdbench-{cfg.Label}.csv"), false, Encoding.UTF8);
            csv.WriteLine("t_s,avg_tick_ms,peak_ms,avg_dt_ms,ticks_1s,mod_ms_1s,cpu_ms_1s,alloc_mb_1s,gc0,gc1,gc2,chunks,active,blocks");
            csv.Flush();
        }

        private class ColInfo { public int cx, cz; public double waterFrac; public BlockPos waterPos; public BlockPos landPos; }

        private void Seed()
        {
            var ba = sapi.World.BlockAccessor;
            int r = cfg.RadiusChunks;
            var cols = new List<ColInfo>();

            for (int cx = cx0 - r; cx <= cx0 + r; cx++)
            {
                for (int cz = cz0 - r; cz <= cz0 + r; cz++)
                {
                    if (ba.GetChunk(cx, 0, cz) == null) continue;
                    var ci = new ColInfo { cx = cx, cz = cz };
                    int water = 0, total = 0;
                    for (int dx = 0; dx < 32; dx += 2)
                    {
                        for (int dz = 0; dz < 32; dz += 2)
                        {
                            int x = cx * 32 + dx, z = cz * 32 + dz;
                            int ry = ba.GetRainMapHeightAt(x, z);
                            if (ry <= 0) continue;
                            total++;
                            var pos = new BlockPos(x, ry, z);
                            var b = ba.GetBlock(pos);
                            if (b.IsLiquid())
                            {
                                water++;
                                if (ci.waterPos == null && IsConvertible(b, pos)) ci.waterPos = pos;
                            }
                            else if (ci.landPos == null)
                            {
                                // surface block: rain height is the topmost rain-blocking block; try it and one below
                                var p2 = new BlockPos(x, ry, z);
                                var b2 = ba.GetBlock(p2);
                                if (b2.Id != 0 && IsConvertible(b2, p2)) ci.landPos = p2;
                                else
                                {
                                    var p3 = new BlockPos(x, ry - 1, z);
                                    var b3 = ba.GetBlock(p3);
                                    if (b3.Id != 0 && IsConvertible(b3, p3)) ci.landPos = p3;
                                }
                            }
                        }
                    }
                    ci.waterFrac = total == 0 ? 0 : (double)water / total;
                    cols.Add(ci);
                }
            }

            // Deterministic picks: most water first, then pure land, then mixed
            var used = new HashSet<long>();
            var picks = new List<(ColInfo c, BlockPos pos, string kind)>();
            foreach (var c in cols.Where(c => c.waterPos != null).OrderByDescending(c => c.waterFrac).ThenBy(c => c.cx).ThenBy(c => c.cz))
            {
                if (picks.Count(p => p.kind == "water") >= cfg.SeedWater) break;
                if (used.Add(Key(c))) picks.Add((c, c.waterPos, "water"));
            }
            foreach (var c in cols.Where(c => c.landPos != null && c.waterFrac == 0).OrderBy(c => c.cx).ThenBy(c => c.cz))
            {
                if (picks.Count(p => p.kind == "land") >= cfg.SeedLand) break;
                if (used.Add(Key(c))) picks.Add((c, c.landPos, "land"));
            }
            foreach (var c in cols.Where(c => c.landPos != null && c.waterPos != null && c.waterFrac > 0.05 && c.waterFrac < 0.8).OrderByDescending(c => Math.Abs(0.4 - c.waterFrac) * -1).ThenBy(c => c.cx).ThenBy(c => c.cz))
            {
                if (picks.Count(p => p.kind == "mixed") >= cfg.SeedMixed) break;
                if (used.Add(Key(c))) picks.Add((c, c.landPos, "mixed"));
            }

            // Apply config and seed chunks (mirrors the /dv chunk mark command)
            var config = fConfig.GetValue(sd);
            config.GetType().GetProperty("SpeedMultiplier").SetValue(config, cfg.Speed);
            var dict = (IDictionary)fChunks.GetValue(sd);
            var mkKey = tChunk.GetMethod("MakeChunkKey", BindingFlags.Public | BindingFlags.Static);
            double now = sapi.World.Calendar.TotalHours;

            var sb = new StringBuilder();
            foreach (var (c, pos, kind) in picks)
            {
                var chunk = Activator.CreateInstance(tChunk);
                Set(chunk, "ChunkX", c.cx); Set(chunk, "ChunkZ", c.cz);
                Set(chunk, "MarkedTime", now);
                Set(chunk, "FrontierInitialized", true);
                Set(chunk, "DevastationFrontier", new List<BlockPos> { pos.Copy() });

                var b = ba.GetBlock(pos);
                object[] args = { b, pos, null, null };
                if ((bool)mForm.Invoke(sd, args))
                {
                    var nb = sapi.World.GetBlock(AssetLocation.Create((string)args[2], "game"));
                    if (nb != null) { ba.SetBlock(nb.Id, pos); Set(chunk, "BlocksDevastated", 1); }
                }
                long key = (long)mkKey.Invoke(null, new object[] { c.cx, c.cz });
                dict[key] = chunk;
                sb.Append($"{kind}({c.cx},{c.cz},water={c.waterFrac:F2},start={pos}) ");
            }
            sapi.Logger.Notification($"[SDBench] seeded {picks.Count} chunks: {sb}");
            File.WriteAllText(Path.Combine(sapi.DataBasePath, $"sdbench-{cfg.Label}-seeds.txt"), sb.ToString());
        }

        private static long Key(ColInfo c) => ((long)c.cx << 32) ^ (uint)c.cz;

        private static void Set(object o, string field, object value) => o.GetType().GetField(field).SetValue(o, value);

        private bool IsConvertible(Block b, BlockPos pos)
        {
            object[] args = { b, pos, null, null };
            return (bool)mForm.Invoke(sd, args);
        }

        private void TickRun()
        {
            double t = runClock.Elapsed.TotalSeconds;
            var stats = (ITuple)mStats.Invoke(sd, null);
            double avg = (double)stats[0], peak = (double)stats[1], avgDt = (double)stats[4];
            int ticks = (int)fTotalTicks.GetValue(sd);
            double totalMs = (double)fTotalMs.GetValue(sd);
            long alloc = GC.GetTotalAllocatedBytes(true);
            var cpu = proc.TotalProcessorTime;

            var dict = (IDictionary)fChunks.GetValue(sd);
            int chunks = dict.Count, active = 0; long blocks = 0;
            var fFull = tChunk.GetField("IsFullyDevastated");
            var fBlocks = tChunk.GetField("BlocksDevastated");
            foreach (var v in dict.Values)
            {
                if (!(bool)fFull.GetValue(v)) active++;
                blocks += (int)fBlocks.GetValue(v);
            }

            csv.WriteLine(string.Join(",",
                t.ToString("F1"), avg.ToString("F3"), peak.ToString("F2"), avgDt.ToString("F1"),
                (ticks - lastTicks).ToString(), (totalMs - lastTotalMs).ToString("F2"),
                (cpu - lastCpu).TotalMilliseconds.ToString("F1"),
                ((alloc - lastAlloc) / 1048576.0).ToString("F2"),
                GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2),
                chunks, active, blocks));
            csv.Flush();

            lastTicks = ticks; lastTotalMs = totalMs; lastAlloc = alloc; lastCpu = cpu;

            if (t >= cfg.DurationSeconds)
            {
                csv.Close();
                sapi.Logger.Notification($"[SDBench] done: chunks={chunks} blocks={blocks} peak={peak:F1}ms");
                phase = "done";
                sapi.Event.UnregisterGameTickListener(listenerId);
                sapi.Server.ShutDown();
            }
        }
    }
}
