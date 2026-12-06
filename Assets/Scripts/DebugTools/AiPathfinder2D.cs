using System.Collections.Generic;
using UnityEngine;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// Tim duong A* 2D thuc te tren luoi Physics2D (cellSize = 0.5m, 8 huong, khong cat goc tuong).
    /// Tu dong bo qua collider cua Wen, trigger va collider cua chinh vat the muc tieu.
    /// </summary>
    public static class AiPathfinder2D
    {
        private const float CellSize = 0.50f;
        private const float ProbeRadius = 0.34f;
        private const int MaxGridDim = 120;
        private const int MaxExpandedNodes = 6000;

        private struct Node
        {
            public int x;
            public int y;
            public float g;
            public float f;
            public int parentIdx;
        }

        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };
        private static readonly float[] StepCost = { 1f, 1f, 1f, 1f, 1.414f, 1.414f, 1.414f, 1.414f };

        public static List<Vector2> FindPath(Vector2 startWorld, Vector2 goalWorld, GameObject playerGo, GameObject ignoreTargetGo = null)
        {
            float distDirect = Vector2.Distance(startWorld, goalWorld);
            if (distDirect <= 0.65f)
            {
                return new List<Vector2> { goalWorld };
            }

            // Neu duong thang hoan toan thong thoang thi di thang luon (tiet kiem CPU)
            if (HasLineOfSight(startWorld, goalWorld, playerGo, ignoreTargetGo))
            {
                return new List<Vector2> { goalWorld };
            }

            float pad = 6.5f;
            float minX = Mathf.Min(startWorld.x, goalWorld.x) - pad;
            float maxX = Mathf.Max(startWorld.x, goalWorld.x) + pad;
            float minY = Mathf.Min(startWorld.y, goalWorld.y) - pad;
            float maxY = Mathf.Max(startWorld.y, goalWorld.y) + pad;

            int width = Mathf.Clamp(Mathf.CeilToInt((maxX - minX) / CellSize) + 1, 16, MaxGridDim);
            int height = Mathf.Clamp(Mathf.CeilToInt((maxY - minY) / CellSize) + 1, 16, MaxGridDim);

            // Can giua luoi neu khoang cach vuot MaxGridDim
            Vector2 mid = (startWorld + goalWorld) * 0.5f;
            float originX = mid.x - (width * 0.5f) * CellSize;
            float originY = mid.y - (height * 0.5f) * CellSize;

            int sx = Mathf.Clamp(Mathf.RoundToInt((startWorld.x - originX) / CellSize), 0, width - 1);
            int sy = Mathf.Clamp(Mathf.RoundToInt((startWorld.y - originY) / CellSize), 0, height - 1);
            int gx = Mathf.Clamp(Mathf.RoundToInt((goalWorld.x - originX) / CellSize), 0, width - 1);
            int gy = Mathf.Clamp(Mathf.RoundToInt((goalWorld.y - originY) / CellSize), 0, height - 1);

            // Cache trang thai di duoc: 0=chua check, 1=di duoc, 2=bi chan
            byte[] grid = new byte[width * height];

            // Dam bao o xuat phat luon di duoc
            grid[sy * width + sx] = 1;

            // Neu o dich nam ben trong vat can (vd NPC/da/ban go), tim o trong gan nhat quanh dich
            if (!IsCellWalkable(gx, gy, width, height, originX, originY, grid, playerGo, ignoreTargetGo))
            {
                bool foundNearby = false;
                for (int r = 1; r <= 6 && !foundNearby; r++)
                {
                    for (int oy = -r; oy <= r && !foundNearby; oy++)
                    {
                        for (int ox = -r; ox <= r && !foundNearby; ox++)
                        {
                            int nx = gx + ox;
                            int ny = gy + oy;
                            if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                            if (IsCellWalkable(nx, ny, width, height, originX, originY, grid, playerGo, ignoreTargetGo))
                            {
                                gx = nx;
                                gy = ny;
                                foundNearby = true;
                            }
                        }
                    }
                }
                if (!foundNearby) return null;
            }

            bool[] closed = new bool[width * height];
            float[] bestG = new float[width * height];
            for (int i = 0; i < bestG.Length; i++) bestG[i] = float.MaxValue;

            List<Node> allNodes = new List<Node>(256);
            List<int> openIndices = new List<int>(128);

            allNodes.Add(new Node
            {
                x = sx,
                y = sy,
                g = 0f,
                f = Heuristic(sx, sy, gx, gy),
                parentIdx = -1
            });
            bestG[sy * width + sx] = 0f;
            openIndices.Add(0);

            int foundGoalNodeIdx = -1;
            int expanded = 0;

            while (openIndices.Count > 0 && expanded < MaxExpandedNodes)
            {
                int bestOpenSlot = 0;
                float bestF = allNodes[openIndices[0]].f;
                for (int i = 1; i < openIndices.Count; i++)
                {
                    float f = allNodes[openIndices[i]].f;
                    if (f < bestF)
                    {
                        bestF = f;
                        bestOpenSlot = i;
                    }
                }

                int curIdx = openIndices[bestOpenSlot];
                openIndices.RemoveAt(bestOpenSlot);
                Node cur = allNodes[curIdx];
                int flat = cur.y * width + cur.x;

                if (closed[flat]) continue;
                closed[flat] = true;
                expanded++;

                if (cur.x == gx && cur.y == gy)
                {
                    foundGoalNodeIdx = curIdx;
                    break;
                }

                for (int d = 0; d < 8; d++)
                {
                    int nx = cur.x + Dx[d];
                    int ny = cur.y + Dy[d];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                    int nFlat = ny * width + nx;
                    if (closed[nFlat]) continue;

                    if (!IsCellWalkable(nx, ny, width, height, originX, originY, grid, playerGo, ignoreTargetGo))
                        continue;

                    // Chong cat goc tuong khi di cheo
                    if (d >= 4)
                    {
                        if (!IsCellWalkable(cur.x + Dx[d], cur.y, width, height, originX, originY, grid, playerGo, ignoreTargetGo) ||
                            !IsCellWalkable(cur.x, cur.y + Dy[d], width, height, originX, originY, grid, playerGo, ignoreTargetGo))
                            continue;
                    }

                    float ng = cur.g + StepCost[d];
                    if (ng < bestG[nFlat])
                    {
                        bestG[nFlat] = ng;
                        int nextNodeIdx = allNodes.Count;
                        allNodes.Add(new Node
                        {
                            x = nx,
                            y = ny,
                            g = ng,
                            f = ng + Heuristic(nx, ny, gx, gy),
                            parentIdx = curIdx
                        });
                        openIndices.Add(nextNodeIdx);
                    }
                }
            }

            if (foundGoalNodeIdx < 0) return null;

            List<Vector2> rawPath = new List<Vector2>(32);
            int trace = foundGoalNodeIdx;
            while (trace >= 0)
            {
                Node n = allNodes[trace];
                rawPath.Add(new Vector2(originX + n.x * CellSize, originY + n.y * CellSize));
                trace = n.parentIdx;
            }
            rawPath.Reverse();

            // Bo diem dau (vi tri hien tai) va lam muot duong di (string-pulling)
            if (rawPath.Count > 1) rawPath.RemoveAt(0);
            return SmoothPath(startWorld, rawPath, playerGo, ignoreTargetGo);
        }

        private static List<Vector2> SmoothPath(Vector2 start, List<Vector2> raw, GameObject playerGo, GameObject ignoreTargetGo)
        {
            if (raw == null || raw.Count <= 2) return raw;
            List<Vector2> smooth = new List<Vector2>(raw.Count);
            Vector2 anchor = start;
            int idx = 0;

            while (idx < raw.Count)
            {
                int furthest = idx;
                for (int probe = raw.Count - 1; probe > idx; probe--)
                {
                    if (HasLineOfSight(anchor, raw[probe], playerGo, ignoreTargetGo))
                    {
                        furthest = probe;
                        break;
                    }
                }
                smooth.Add(raw[furthest]);
                anchor = raw[furthest];
                idx = furthest + 1;
            }
            return smooth;
        }

        private static bool IsCellWalkable(int x, int y, int width, int height, float originX, float originY, byte[] grid, GameObject playerGo, GameObject ignoreTargetGo)
        {
            int idx = y * width + x;
            if (grid[idx] != 0) return grid[idx] == 1;

            Vector2 worldPos = new Vector2(originX + x * CellSize, originY + y * CellSize);
            Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, ProbeRadius);
            bool blocked = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c.isTrigger) continue;
                if (playerGo != null && (c.gameObject == playerGo || c.transform.IsChildOf(playerGo.transform))) continue;
                if (ignoreTargetGo != null && (c.gameObject == ignoreTargetGo || c.transform.IsChildOf(ignoreTargetGo.transform))) continue;
                blocked = true;
                break;
            }
            grid[idx] = blocked ? (byte)2 : (byte)1;
            return !blocked;
        }

        public static bool HasLineOfSight(Vector2 from, Vector2 to, GameObject playerGo, GameObject ignoreTargetGo)
        {
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.1f) return true;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(from, ProbeRadius, delta / dist, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (playerGo != null && (c.gameObject == playerGo || c.transform.IsChildOf(playerGo.transform))) continue;
                if (ignoreTargetGo != null && (c.gameObject == ignoreTargetGo || c.transform.IsChildOf(ignoreTargetGo.transform))) continue;
                return false;
            }
            return true;
        }

        private static float Heuristic(int x1, int y1, int x2, int y2)
        {
            int dx = Mathf.Abs(x1 - x2);
            int dy = Mathf.Abs(y1 - y2);
            return (dx + dy) + (1.414f - 2f) * Mathf.Min(dx, dy);
        }
    }
}
