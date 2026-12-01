using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public class Arena
    {
        public const float Radius = 21f;
        public const float GateHalfAngle = 7f;
        static readonly float[] GateAngles = { 0f, 90f, 180f, 270f };

        public readonly List<Vector3> graveSpots = new List<Vector3>();
        public readonly Vector3[] gateSpawns = new Vector3[4];
        public readonly Vector3[] gateInside = new Vector3[4];
        Transform root;

        static readonly string[] Stones =
        {
            "gravestone-round", "gravestone-cross", "gravestone-bevel", "gravestone-broken", "gravestone-decorative",
            "gravestone-wide", "gravestone-roof", "gravestone-cross-large", "cross", "cross-wood"
        };

        static readonly string[] OuterTrees = { "pine", "pine", "pine-crooked", "pine-fall", "pine-fall-crooked" };

        public void Build()
        {
            root = new GameObject("Arena").transform;
            var rng = new System.Random(1337);

            BuildGround();
            BuildFence();
            BuildGates();
            BuildRoads();
            BuildGraves(rng);
            BuildInnerDecor(rng);
            BuildOuterDecor(rng);
        }

        public static Vector3 Dir(float angleDeg)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        public static bool NearGate(float angleDeg, float tolerance)
        {
            foreach (var g in GateAngles)
                if (Mathf.Abs(Mathf.DeltaAngle(angleDeg, g)) < tolerance) return true;
            return false;
        }

        public Vector3 NearestGateInside(Vector3 from)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float d = (gateSpawns[i] - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return gateInside[best];
        }

        void BuildGround()
        {
            var ground = new GameObject("Ground");
            ground.transform.SetParent(root, false);
            ground.AddComponent<MeshFilter>().sharedMesh = BuildDisc(70f, 64);
            var mr = ground.AddComponent<MeshRenderer>();
            var mat = ModelLibrary.CreateLit(GroundTexture(), Color.white, 0.05f);
            mat.SetTextureScale("_BaseMap", new Vector2(14f, 14f));
            mr.sharedMaterial = mat;

            // dark ring of dirt near the lantern
            var dirtDisc = new GameObject("LanternDirt");
            dirtDisc.transform.SetParent(root, false);
            dirtDisc.transform.position = Vector3.up * 0.01f;
            dirtDisc.AddComponent<MeshFilter>().sharedMesh = BuildDisc(3.2f, 40);
            var dm = ModelLibrary.CreateLit(null, new Color(0.22f, 0.19f, 0.16f), 0.05f);
            dirtDisc.AddComponent<MeshRenderer>().sharedMaterial = dm;
        }

        static Mesh BuildDisc(float radius, int segments)
        {
            var verts = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                uvs[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % segments + 1;
                tris[i * 3 + 2] = i + 1;
            }
            var m = new Mesh { name = "Disc", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Texture2D GroundTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Grass" };
            var rng = new System.Random(7);
            float[][] grids = new float[3][];
            int[] periods = { 4, 8, 32 };
            for (int g = 0; g < 3; g++)
            {
                int p = periods[g];
                grids[g] = new float[p * p];
                for (int i = 0; i < grids[g].Length; i++) grids[g][i] = (float)rng.NextDouble();
            }

            var dark = new Color(0.09f, 0.14f, 0.10f);
            var light = new Color(0.17f, 0.24f, 0.15f);
            var dirt = new Color(0.21f, 0.18f, 0.14f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float n0 = Sample(grids[0], periods[0], u, v);
                float n1 = Sample(grids[1], periods[1], u, v);
                float n2 = Sample(grids[2], periods[2], u, v);
                float grass = n1 * 0.6f + n2 * 0.4f;
                var c = Color.Lerp(dark, light, grass);
                float d = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.8f, n0));
                c = Color.Lerp(c, dirt, d * 0.8f);
                tex.SetPixel(x, y, c);
            }
            tex.Apply(true);
            return tex;
        }

        static float Sample(float[] grid, int p, float u, float v)
        {
            float fx = u * p, fy = v * p;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float Get(int x, int y) => grid[((y % p + p) % p) * p + ((x % p + p) % p)];
            float a = Mathf.Lerp(Get(x0, y0), Get(x0 + 1, y0), tx);
            float b = Mathf.Lerp(Get(x0, y0 + 1), Get(x0 + 1, y0 + 1), tx);
            return Mathf.Lerp(a, b, ty);
        }

        void BuildFence()
        {
            var fenceRoot = new GameObject("Fence").transform;
            fenceRoot.SetParent(root, false);

            // measure one segment to compute spacing
            var probe = ModelLibrary.Spawn("iron-fence", Vector3.zero, 0f, 1.5f, out var size, fenceRoot);
            Object.Destroy(probe);
            float segLen = Mathf.Max(size.x, size.z);
            if (segLen < 0.2f) segLen = 1.5f;

            float circumference = 2f * Mathf.PI * Radius;
            int count = Mathf.CeilToInt(circumference / segLen);
            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float ang = (i + 0.5f) * step;
                if (NearGate(ang, GateHalfAngle)) continue;
                var pos = Dir(ang) * Radius;
                string model = (i % 11 == 5) ? "iron-fence-damaged" : "iron-fence";
                bool alongX = size.x >= size.z;
                float yaw = ang + (alongX ? 90f : 0f);
                var seg = ModelLibrary.Spawn(model, pos, yaw, 1.5f, fenceRoot);
                var bc = seg.AddComponent<BoxCollider>();
                bc.size = alongX ? new Vector3(segLen * 1.05f, 2f, 0.5f) : new Vector3(0.5f, 2f, segLen * 1.05f);
                bc.center = new Vector3(0f, 1f, 0f);
            }
        }

        void BuildGates()
        {
            for (int i = 0; i < 4; i++)
            {
                float ang = GateAngles[i];
                var dir = Dir(ang);
                gateSpawns[i] = dir * (Radius + 4.5f);
                gateInside[i] = dir * (Radius - 2.5f);

                foreach (float side in new[] { -1f, 1f })
                {
                    var p = Dir(ang + side * (GateHalfAngle + 0.5f)) * Radius;
                    var pillar = ModelLibrary.Spawn("pillar-square", p, ang, 2.2f, out var ps, root);
                    ModelLibrary.AddBoxCollider(pillar, ps, 1f);

                    var postPos = Dir(ang + side * (GateHalfAngle + 3.5f)) * (Radius - 1.2f);
                    ModelLibrary.Spawn("lightpost-single", postPos, ang + 180f, 2.8f, root);
                    var lightGo = new GameObject("GateLight");
                    lightGo.transform.SetParent(root, false);
                    lightGo.transform.position = postPos + Vector3.up * 2.6f;
                    var l = lightGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(0.55f, 1f, 0.6f);
                    l.range = 6f;
                    l.intensity = 2.2f;
                    l.shadows = LightShadows.None;
                }

                var basket = ModelLibrary.Spawn("fire-basket", dir * (Radius + 2.5f) + Vector3.Cross(Vector3.up, dir) * 3f, 0f, 1.1f, root);
                FX.Flame(basket.transform, Vector3.up * 1.05f, 1.2f, new Color(1f, 0.6f, 0.25f));
            }
        }

        void BuildRoads()
        {
            const float width = 1.5f;
            foreach (var ang in GateAngles)
            {
                var dir = Dir(ang);
                for (float r = 3.6f; r < Radius + 6f; r += width * 1.05f)
                {
                    var tile = ModelLibrary.Spawn("road", dir * r, ang, width, root, Fit.Width);
                    var sc = tile.transform.localScale;
                    tile.transform.localScale = new Vector3(sc.x, 0.15f, sc.z);
                }
            }
        }

        void BuildGraves(System.Random rng)
        {
            var placed = new List<Vector3>();
            int attempts = 0;
            while (placed.Count < 26 && attempts++ < 600)
            {
                float ang = (float)rng.NextDouble() * 360f;
                if (NearGate(ang, 16f)) continue;
                float r = Mathf.Lerp(6f, Radius - 2.5f, Mathf.Sqrt((float)rng.NextDouble()));
                var pos = Dir(ang) * r;
                bool ok = true;
                foreach (var p in placed)
                    if ((p - pos).sqrMagnitude < 2.6f * 2.6f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(pos);

                float yaw = ang + 180f + (float)(rng.NextDouble() * 20 - 10);
                string model = Stones[rng.Next(Stones.Length)];
                var stone = ModelLibrary.Spawn(model, pos, yaw, Mathf.Lerp(0.9f, 1.4f, (float)rng.NextDouble()), out var size, root);
                ModelLibrary.AddBoxCollider(stone, size, 0.8f);

                // burial mound in front of the stone: zombies may crawl out of here
                var front = stone.transform.forward;
                var moundPos = pos + front * 1.1f;
                if (rng.NextDouble() < 0.6)
                    ModelLibrary.Spawn(rng.NextDouble() < 0.5 ? "grave" : "grave-border", moundPos, yaw, 1.1f, root, Fit.Width);
                graveSpots.Add(moundPos);
            }
        }

        void BuildInnerDecor(System.Random rng)
        {
            // pumpkins and candles scattered near graves
            for (int i = 0; i < 10; i++)
            {
                float ang = (float)rng.NextDouble() * 360f;
                if (NearGate(ang, 12f)) continue;
                var pos = Dir(ang) * Mathf.Lerp(5f, Radius - 1.5f, (float)rng.NextDouble());
                string model = i % 3 == 0 ? "pumpkin-carved" : (i % 3 == 1 ? "candle-multiple" : "urn-round");
                ModelLibrary.Spawn(model, pos, (float)rng.NextDouble() * 360f, model.StartsWith("pumpkin") ? 0.55f : 0.45f, root);
                if (model == "pumpkin-carved" && i < 7)
                {
                    var l = new GameObject("PumpkinLight").AddComponent<Light>();
                    l.transform.SetParent(root, false);
                    l.transform.position = pos + Vector3.up * 0.5f;
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.5f, 0.15f);
                    l.range = 3f;
                    l.intensity = 2f;
                }
            }

            // candles around the lantern
            for (int i = 0; i < 6; i++)
            {
                var pos = Dir(i * 60f + 30f) * 2.6f;
                ModelLibrary.Spawn("candle", pos, i * 50f, 0.35f, root);
            }
        }

        void BuildOuterDecor(System.Random rng)
        {
            float[] cryptAngles = { 45f, 135f, 225f, 315f };
            string[] crypts = { "crypt-large", "crypt", "crypt-small", "crypt-a" };
            for (int i = 0; i < 4; i++)
            {
                var pos = Dir(cryptAngles[i]) * (Radius + 6f);
                ModelLibrary.Spawn(crypts[i], pos, cryptAngles[i] + 180f, 4.5f, root);
            }

            for (int i = 0; i < 90; i++)
            {
                float ang = (float)rng.NextDouble() * 360f;
                if (NearGate(ang, 10f)) continue;
                float r = Mathf.Lerp(Radius + 3f, 55f, (float)rng.NextDouble());
                var pos = Dir(ang) * r;
                bool nearCrypt = false;
                foreach (var ca in cryptAngles)
                    if ((Dir(ca) * (Radius + 6f) - pos).sqrMagnitude < 25f) { nearCrypt = true; break; }
                if (nearCrypt) continue;
                string model = OuterTrees[rng.Next(OuterTrees.Length)];
                ModelLibrary.Spawn(model, pos, (float)rng.NextDouble() * 360f, Mathf.Lerp(3f, 5.5f, (float)rng.NextDouble()), root);
            }

            for (int i = 0; i < 25; i++)
            {
                float ang = (float)rng.NextDouble() * 360f;
                if (NearGate(ang, 10f)) continue;
                var pos = Dir(ang) * Mathf.Lerp(Radius + 1.5f, Radius + 10f, (float)rng.NextDouble());
                string model = rng.NextDouble() < 0.5 ? "rocks" : (rng.NextDouble() < 0.5 ? "gravestone-debris" : "debris");
                ModelLibrary.Spawn(model, pos, (float)rng.NextDouble() * 360f, 0.6f, root, Fit.Width);
            }
        }
    }
}
