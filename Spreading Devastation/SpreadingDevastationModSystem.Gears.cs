using System;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace SpreadingDevastation
{
    /// <summary>
    /// Scatters the game's own broken gears on fully devastated chunks. Each chunk gets one
    /// roll, ever. Gears are decoration only: nothing converts them, and healing leaves them.
    /// </summary>
    public partial class SpreadingDevastationModSystem
    {
        // Shapes of the vanilla clutter-devastation block. The big ones stand about 9 blocks
        // tall and the small ones about 5, but each one takes up a single block.
        private static readonly string[] BrokenGearTypes =
        {
            "brokengear/small01", "brokengear/small02", "brokengear/small03",
            "brokengear/big01", "brokengear/big02", "brokengear/big03"
        };

        private const int MAX_GEAR_ROLLS_PER_PASS = 8;
        private const int GEAR_PLAYER_CLEARANCE = 64; // Blocks from the chunk center. Keeps gears from appearing right beside a player.
        private const int GEAR_SURFACE_SEARCH_DEPTH = 8;

        private Block brokenGearBlock;

        /// <summary>
        /// Runs every 10 seconds. Cost: one field read per tracked chunk, and at most
        /// MAX_GEAR_ROLLS_PER_PASS rolls. A roll that passes reads one or a few short columns.
        /// </summary>
        private void ProcessBrokenGears(float dt)
        {
            if (!config.BrokenGearsEnabled || isPaused || devastatedChunks == null) return;

            ResetFastReader();
            var acc = sapi.World.BlockAccessor;
            var players = sapi.World.AllOnlinePlayers;
            int rolls = 0;

            foreach (var chunk in devastatedChunks.Values)
            {
                if (chunk.BrokenGearRolled || !chunk.IsFullyDevastated) continue;
                if (acc.GetChunk(chunk.ChunkX, 0, chunk.ChunkZ) == null) continue;
                if (IsPlayerNearChunk(players, chunk)) continue;

                chunk.BrokenGearRolled = true;
                if (sapi.World.Rand.NextDouble() < config.BrokenGearChancePerChunk)
                {
                    TryPlaceBrokenGear(chunk);
                }

                if (++rolls >= MAX_GEAR_ROLLS_PER_PASS) break;
            }
        }

        private bool IsPlayerNearChunk(IPlayer[] players, DevastatedChunk chunk)
        {
            double centerX = (chunk.ChunkX + 0.5) * CHUNK_SIZE;
            double centerZ = (chunk.ChunkZ + 0.5) * CHUNK_SIZE;

            for (int i = 0; i < players.Length; i++)
            {
                var pos = players[i].Entity?.Pos;
                if (pos == null) continue;

                double dx = pos.X - centerX;
                double dz = pos.Z - centerZ;
                if (dx * dx + dz * dz < GEAR_PLAYER_CLEARANCE * GEAR_PLAYER_CLEARANCE) return true;
            }

            return false;
        }

        private void TryPlaceBrokenGear(DevastatedChunk chunk)
        {
            brokenGearBlock ??= sapi.World.GetBlock(new AssetLocation("game", "clutter-devastation"));
            if (brokenGearBlock == null) return;

            var rand = sapi.World.Rand;
            var acc = sapi.World.BlockAccessor;

            // A few tries, since some columns hold water, trees or buildings.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int x = chunk.ChunkX * CHUNK_SIZE + rand.Next(CHUNK_SIZE);
                int z = chunk.ChunkZ * CHUNK_SIZE + rand.Next(CHUNK_SIZE);
                int groundY = FindDevastatedGroundY(x, z);
                if (groundY < 0 || IsBlockProtectedByRiftWard(x, groundY, z)) continue;

                BlockPos pos = new BlockPos(x, groundY + 1, z);
                acc.SetBlock(brokenGearBlock.Id, pos);

                BlockEntity be = acc.GetBlockEntity(pos);
                if (be == null) return;

                // The block entity holds which shape this block shows. meshAngle is its turn in radians.
                var tree = new TreeAttribute();
                be.ToTreeAttributes(tree);
                tree.SetString("type", BrokenGearTypes[rand.Next(BrokenGearTypes.Length)]);
                tree.SetFloat("meshAngle", (float)(rand.NextDouble() * Math.PI * 2));
                be.FromTreeAttributes(tree, sapi.World);
                be.MarkDirty(true);
                return;
            }
        }

        /// <summary>
        /// Walks down from the rain height to the first solid devastated block, passing through
        /// devastated growth. Returns -1 when the column holds water or anything not devastated.
        /// </summary>
        private int FindDevastatedGroundY(int x, int z)
        {
            int top = GetRainHeightFast(x, z);

            for (int y = top; y > 0 && y > top - GEAR_SURFACE_SEARCH_DEPTH; y--)
            {
                Block block = GetBlockFast(x, y, z);
                if (block.Id == 0) continue;

                var info = GetBlockInfo(block);
                if (info.IsLiquid || !info.IsDevastated) return -1;
                if (block.SideSolid[BlockFacing.indexUP]) return y;
            }

            return -1;
        }
    }
}
