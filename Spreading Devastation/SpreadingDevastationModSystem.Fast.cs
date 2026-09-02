using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Common;

namespace SpreadingDevastation
{
    /// <summary>
    /// Performance layer for the spread loop. Everything in here is a faster way to get the
    /// exact same answer as the plain API calls it replaces:
    ///
    /// - Block classification (is it devastated, can it convert, what does it become, what
    ///   sound does it make) used to be 70+ string prefix comparisons per block probed. It is
    ///   now computed once per block id and cached. The three conversions that roll a random
    ///   variant (support beams, trapdoors, display cases) are flagged and still roll at
    ///   conversion time, so their results are unchanged.
    /// - Block reads go through a cursor that remembers the current chunk. A plain
    ///   BlockAccessor.GetBlock takes the loaded-chunks lock, a dictionary lookup and the chunk
    ///   unpack lock for every single block; scans that walk a chunk column now pay the chunk
    ///   lookup once per 32 blocks instead of once per block.
    /// - Terrain and rain heights are read straight from the map chunk arrays instead of
    ///   allocating a BlockPos per lookup.
    /// - Frontier membership checks use a hash index that mirrors the serialized list.
    /// - Chunk palettes give a fast, exact "no convertible block anywhere in this column"
    ///   answer, so fully devastated chunks skip the 13k-block verification scan entirely.
    ///
    /// Measured with tools/bench (headless server, identical world and seeds, 1.4.4 vs 1.5.0):
    /// conversion throughput unchanged; at the speed cap (20x, what a temporal storm reaches)
    /// mod time per second 108 ms to 45 ms, worst tick 773 ms to 82 ms, allocations 27 MB/s to
    /// 4.8 MB/s; at 1x, 5.1 ms to 2.9 ms per second.
    /// </summary>
    public partial class SpreadingDevastationModSystem
    {
        #region Block classification cache

        private sealed class BlockInfo
        {
            public bool IsDevastated;
            public bool IsLiquid;
            public bool IsWaterSurfaceCandidate; // vanilla still water/saltwater: convertible when nothing but air is above
            public byte ConvertKind;             // 0 = never converts, 1 = fixed target, 2 = target rolled at conversion time
            public string DevastatedForm;        // fixed target only
            public string RegeneratesTo;         // fixed target only
            public Block FixedTarget;
            public bool FixedTargetResolved;
            public string WaterForm;             // rust water code for water candidates
            public string WaterRegen;
            public Block WaterTarget;
            public bool WaterTargetResolved;
            public string SoundType;
        }

        private BlockInfo[] blockInfoById = new BlockInfo[8192];
        private static readonly BlockInfo NullBlockInfo = new BlockInfo { SoundType = "soil" };

        private BlockInfo GetBlockInfo(Block block)
        {
            if (block == null || block.Code == null) return NullBlockInfo;
            int id = block.Id;
            if (id < 0) return NullBlockInfo;
            if (id >= blockInfoById.Length)
            {
                Array.Resize(ref blockInfoById, Math.Max(id + 1, blockInfoById.Length * 2));
            }

            var info = blockInfoById[id];
            if (info != null) return info;

            info = new BlockInfo();
            string path = block.Code.Path;
            info.IsDevastated = ComputeIsAlreadyDevastated(path);
            info.IsLiquid = block.IsLiquid();
            info.IsWaterSurfaceCandidate = block.Code.Domain == "game" &&
                (path.StartsWith("water-still-") || path.StartsWith("saltwater-still-"));
            if (info.IsWaterSurfaceCandidate)
            {
                // water-still-7 -> spreadingdevastation:rustwater-still-7 (domain-qualified code)
                info.WaterForm = "spreadingdevastation:rust" + path;
                info.WaterRegen = path;
            }

            if (ComputeDevastatedForm(block, out string form, out string regen, out bool usedRandom))
            {
                info.ConvertKind = usedRandom ? (byte)2 : (byte)1;
                if (!usedRandom)
                {
                    info.DevastatedForm = form;
                    info.RegeneratesTo = regen;
                }
            }

            info.SoundType = ComputeBlockConversionSoundType(block);
            blockInfoById[id] = info;
            return info;
        }

        private static bool ComputeIsAlreadyDevastated(string path)
        {
            return path.StartsWith("devastatedsoil-") ||
                   path.StartsWith("drock") ||
                   path.StartsWith("devastationgrowth-") ||
                   path.StartsWith("devgrowth-") ||
                   path.StartsWith("rustwater-") ||
                   path.StartsWith("rustsaltwater-");
        }

        /// <summary>
        /// True if this block is the topmost layer of open water: vanilla still water with
        /// nothing but air or a replaceable plant above it.
        /// </summary>
        private bool IsWaterSurfaceAt(BlockInfo info, int x, int y, int z)
        {
            if (!info.IsWaterSurfaceCandidate) return false;
            Block above = GetBlockFast(x, y + 1, z);
            if (above == null || above.IsLiquid()) return false;
            return above.Id == 0 || above.Replaceable >= 6000;
        }

        /// <summary>
        /// Cheap yes/no: would TryGetDevastatedForm(block, pos, ...) return true here? Does not
        /// build any strings and does not roll random variants.
        /// </summary>
        private bool IsConvertibleAt(Block block, int x, int y, int z)
        {
            var info = GetBlockInfo(block);
            if (info.ConvertKind != 0) return true;
            return IsWaterSurfaceAt(info, x, y, z);
        }

        /// <summary>
        /// Resolves what a block converts into, as a Block ready to place. Fixed conversions
        /// and water are cached per block id; random ones are rolled fresh every time exactly
        /// as before. target is null when the game does not have the block (caller warns).
        /// </summary>
        private bool TryResolveDevastation(Block block, int x, int y, int z, out Block target, out string devastatedForm, out bool isWater)
        {
            var info = GetBlockInfo(block);
            isWater = false;

            if (info.ConvertKind == 1)
            {
                if (!info.FixedTargetResolved)
                {
                    info.FixedTarget = sapi.World.GetBlock(AssetLocation.Create(info.DevastatedForm, "game"));
                    info.FixedTargetResolved = true;
                }
                target = info.FixedTarget;
                devastatedForm = info.DevastatedForm;
                return true;
            }

            if (info.ConvertKind == 2)
            {
                ComputeDevastatedForm(block, out devastatedForm, out _, out _);
                target = sapi.World.GetBlock(AssetLocation.Create(devastatedForm, "game"));
                return true;
            }

            if (IsWaterSurfaceAt(info, x, y, z))
            {
                if (!info.WaterTargetResolved)
                {
                    info.WaterTarget = sapi.World.GetBlock(AssetLocation.Create(info.WaterForm, "game"));
                    info.WaterTargetResolved = true;
                }
                target = info.WaterTarget;
                devastatedForm = info.WaterForm;
                isWater = true;
                return true;
            }

            target = null;
            devastatedForm = null;
            return false;
        }

        /// <summary>
        /// Places a devastated (or healed) block. Fluid blocks go straight into the fluid
        /// layer: the plain SetBlock would first rewrite the solid layer as air (it already is
        /// air wherever we detected surface water), which costs an extra block packet and a
        /// lighting task per conversion for no change in the world.
        /// </summary>
        private void PlaceBlockFast(Block newBlock, BlockPos pos)
        {
            if (newBlock.ForFluidsLayer)
            {
                sapi.World.BlockAccessor.SetBlock(newBlock.Id, pos, BlockLayersAccess.Fluid);
            }
            else
            {
                sapi.World.BlockAccessor.SetBlock(newBlock.Id, pos);
            }
        }

        #endregion

        #region Fast block and height reads

        private IWorldChunk fastChunk;
        private int fastCx = int.MinValue, fastCy = int.MinValue, fastCz = int.MinValue;
        private IMapChunk fastMapChunk;
        private int fastMcx = int.MinValue, fastMcz = int.MinValue;
        private IList<Block> worldBlocks => sapi.World.Blocks;

        /// <summary>
        /// Forget the remembered chunk. Called at the start of every tick so a chunk that was
        /// unloaded and reloaded between ticks is never read through a stale reference.
        /// </summary>
        private void ResetFastReader()
        {
            fastChunk = null;
            fastCx = fastCy = fastCz = int.MinValue;
            fastMapChunk = null;
            fastMcx = fastMcz = int.MinValue;
        }

        /// <summary>
        /// Same answer as BlockAccessor.GetBlockId(x, y, z) with the default layer (solid block,
        /// or the fluid if the solid is air): out-of-world and unloaded positions read as air.
        /// </summary>
        private int GetBlockIdFast(int x, int y, int z)
        {
            if ((x | y | z) < 0) return 0;
            int cx = x >> 5, cy = y >> 5, cz = z >> 5;
            IWorldChunk chunk;
            if (cx == fastCx && cy == fastCy && cz == fastCz && fastChunk != null && !fastChunk.Disposed)
            {
                chunk = fastChunk;
            }
            else
            {
                chunk = sapi.World.BlockAccessor.GetChunk(cx, cy, cz);
                fastChunk = chunk;
                fastCx = cx; fastCy = cy; fastCz = cz;
            }
            if (chunk == null) return 0;
            return chunk.UnpackAndReadBlock(((y & 31) * 32 + (z & 31)) * 32 + (x & 31), 0);
        }

        private Block GetBlockFast(int x, int y, int z)
        {
            return worldBlocks[GetBlockIdFast(x, y, z)];
        }

        private Block GetBlockFast(BlockPos pos)
        {
            return worldBlocks[GetBlockIdFast(pos.X, pos.Y, pos.Z)];
        }

        private IMapChunk GetMapChunkFast(int cx, int cz)
        {
            if (cx == fastMcx && cz == fastMcz) return fastMapChunk;
            fastMapChunk = sapi.World.BlockAccessor.GetMapChunk(cx, cz);
            fastMcx = cx; fastMcz = cz;
            return fastMapChunk;
        }

        /// <summary>Same answer as BlockAccessor.GetTerrainMapheightAt (0 when unavailable).</summary>
        private int GetTerrainHeightFast(int x, int z)
        {
            if ((x | z) < 0) return 0;
            var mc = GetMapChunkFast(x >> 5, z >> 5);
            if (mc == null) return 0;
            return mc.WorldGenTerrainHeightMap[((z & 31) << 5) | (x & 31)];
        }

        /// <summary>Same answer as BlockAccessor.GetRainMapHeightAt (0 when unavailable).</summary>
        private int GetRainHeightFast(int x, int z)
        {
            if ((x | z) < 0) return 0;
            var mc = GetMapChunkFast(x >> 5, z >> 5);
            if (mc == null) return 0;
            return mc.RainHeightMap[((z & 31) << 5) | (x & 31)];
        }

        /// <summary>
        /// Exact shortcut for the chunk scans: false only when no block anywhere in this chunk
        /// column can convert. Chunk palettes list every block id present (they can only
        /// over-report, never miss one), so when neither the solid nor the fluid palette holds a
        /// convertible id the full scan would find nothing either. Anything unexpected returns
        /// true, which just means "scan as before".
        /// </summary>
        private bool ColumnMayContainConvertible(int chunkX, int chunkZ)
        {
            try
            {
                int mapSizeY = sapi.World.BlockAccessor.MapSizeY;
                int chunkCountY = (mapSizeY + 31) / 32;
                bool sawAnyChunk = false;

                for (int cy = 0; cy < chunkCountY; cy++)
                {
                    var chunk = sapi.World.BlockAccessor.GetChunk(chunkX, cy, chunkZ);
                    if (chunk == null) continue;
                    sawAnyChunk = true;

                    chunk.Unpack_ReadOnly();
                    var data = chunk.Data as ChunkData;
                    if (data == null) return true;

                    if (PaletteHasConvertible(data.blocksLayer, false)) return true;
                    if (PaletteHasConvertible(data.fluidsLayer, true)) return true;
                }

                // Nothing loaded: reads would all be air, but stay conservative and let the
                // caller take its own unloaded-chunk path.
                return !sawAnyChunk;
            }
            catch
            {
                return true;
            }
        }

        private bool PaletteHasConvertible(ChunkDataLayer layer, bool fluidLayer)
        {
            if (layer == null) return false;
            int[] palette = layer.palette;
            if (palette == null) return false;
            int count = Math.Min(layer.paletteCount, palette.Length);
            for (int i = 0; i < count; i++)
            {
                int id = palette[i];
                if (id <= 0 || id >= worldBlocks.Count) continue;
                var info = GetBlockInfo(worldBlocks[id]);
                if (info.ConvertKind != 0) return true;
                if (fluidLayer && info.IsWaterSurfaceCandidate) return true;
            }
            return false;
        }

        #endregion

        #region Frontier index

        /// <summary>Packs a block position into one long (x: 22 bits signed, z and y: 21 bits).</summary>
        private static long PosKey(int x, int y, int z)
        {
            return ((long)x << 42) | ((long)(z & 0x1FFFFF) << 21) | (long)(y & 0x1FFFFF);
        }

        /// <summary>
        /// Makes sure the chunk's hash index mirrors its serialized frontier list. The list is
        /// replaced or edited directly in a few places (load, commands, tests), so the index is
        /// rebuilt whenever the list reference or its length changed since it was last indexed.
        /// </summary>
        private static void EnsureFrontierIndex(DevastatedChunk chunk)
        {
            var list = chunk.DevastationFrontier;
            if (list == null)
            {
                list = new List<BlockPos>();
                chunk.DevastationFrontier = list;
            }

            if (chunk.FrontierIndex != null &&
                ReferenceEquals(chunk.FrontierIndexedList, list) &&
                chunk.FrontierIndexedCount == list.Count)
            {
                return;
            }

            var index = chunk.FrontierIndex ?? new HashSet<long>();
            index.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                index.Add(PosKey(p.X, p.Y, p.Z));
            }
            chunk.FrontierIndex = index;
            chunk.FrontierIndexedList = list;
            chunk.FrontierIndexedCount = list.Count;
        }

        private static bool FrontierContains(DevastatedChunk chunk, int x, int y, int z)
        {
            EnsureFrontierIndex(chunk);
            return chunk.FrontierIndex.Contains(PosKey(x, y, z));
        }

        /// <summary>Adds a position unless the frontier already holds it. The pos is stored as given.</summary>
        private static bool FrontierAdd(DevastatedChunk chunk, BlockPos pos)
        {
            EnsureFrontierIndex(chunk);
            if (!chunk.FrontierIndex.Add(PosKey(pos.X, pos.Y, pos.Z))) return false;
            chunk.DevastationFrontier.Add(pos);
            chunk.FrontierIndexedCount = chunk.DevastationFrontier.Count;
            return true;
        }

        /// <summary>
        /// Removes the first list entry for each key in removeKeys (one entry per key, matching
        /// the old "remove first match" loop), then re-indexes.
        /// </summary>
        private static void FrontierRemoveFirstMatches(DevastatedChunk chunk, HashSet<long> removeKeys)
        {
            if (removeKeys == null || removeKeys.Count == 0) return;
            var list = chunk.DevastationFrontier;
            if (list == null || list.Count == 0) return;

            int write = 0;
            for (int read = 0; read < list.Count; read++)
            {
                var p = list[read];
                if (removeKeys.Remove(PosKey(p.X, p.Y, p.Z))) continue;
                list[write++] = p;
            }
            if (write < list.Count) list.RemoveRange(write, list.Count - write);

            // Membership may have changed (duplicates), so rebuild rather than patch
            chunk.FrontierIndexedCount = -1;
            EnsureFrontierIndex(chunk);
        }

        #endregion

        #region Small caches

        private readonly Dictionary<string, AssetLocation> conversionSoundLocations = new Dictionary<string, AssetLocation>();

        private AssetLocation GetConversionSoundLocation(string soundType)
        {
            if (!conversionSoundLocations.TryGetValue(soundType, out var loc))
            {
                loc = new AssetLocation("spreadingdevastation", "sounds/block/convert-" + soundType);
                conversionSoundLocations[soundType] = loc;
            }
            return loc;
        }

        // Entity code -> verdict caches for the pattern matchers. Cleared whenever the
        // patterns themselves are re-parsed from config.
        private readonly Dictionary<string, bool> traderVerdictByCode = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> insanityVerdictByCode = new Dictionary<string, bool>();

        // Memoized GetEffectiveCleanMode: it lower-cases a config string on every call and is
        // asked once per devastated chunk per tick.
        private string cleanModeSourceRef;
        private bool cleanModeLegacyFlag;
        private string cleanModeCached;

        // Reused per tick instead of allocating a fresh copy of the chunk list
        private readonly List<DevastatedChunk> chunkSnapshotBuffer = new List<DevastatedChunk>();
        private readonly HashSet<long> frontierRemovalKeys = new HashSet<long>();
        private readonly List<BlockPos> newFrontierBuffer = new List<BlockPos>();
        private readonly List<bool> newFrontierIsLiquid = new List<bool>();
        private int[] bleedIndexBuffer = new int[64];
        private readonly BlockPos scratchPos = new BlockPos(0, 0, 0, 0);

        #endregion
    }
}
