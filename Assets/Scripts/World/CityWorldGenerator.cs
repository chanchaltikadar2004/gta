using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Builds the stylized 3D GTA City grid (roads at X/Z = -60, 0, +60, sidewalks, buildings,
    /// trees, streetlights, and landmarks) plus traffic & pedestrian spawn helpers.
    /// </summary>
    public static class CityWorldGenerator
    {
        public static readonly float[] RoadCoords = { -60f, 0f, 60f };

        public static GameObject BuildStaticCity(Transform parent = null)
        {
            var cityRoot = new GameObject("CityWorld");
            if (parent != null) cityRoot.transform.SetParent(parent, false);

            var asphaltMat = GameUtils.CreateLitMaterial(new Color(0.14f, 0.15f, 0.17f), 0.18f);
            var laneMat = GameUtils.CreateLitMaterial(new Color(0.90f, 0.86f, 0.65f), 0.1f);
            var sidewalkMat = GameUtils.CreateLitMaterial(new Color(0.46f, 0.47f, 0.50f), 0.15f);
            var grassMat = GameUtils.CreateLitMaterial(new Color(0.18f, 0.42f, 0.20f), 0.1f);
            var trunkMat = GameUtils.CreateLitMaterial(new Color(0.38f, 0.25f, 0.14f), 0.1f);
            var leafMat = GameUtils.CreateLitMaterial(new Color(0.16f, 0.52f, 0.22f), 0.2f);
            var poleMat = GameUtils.CreateLitMaterial(new Color(0.28f, 0.30f, 0.34f), 0.5f, 0.6f);
            var lampMat = GameUtils.CreateEmissiveMaterial(new Color(1f, 0.95f, 0.78f), new Color(1f, 0.92f, 0.7f), 1.8f);

            // Base asphalt road ground (240m x 240m)
            var ground = GameUtils.CreatePart("RoadGround", PrimitiveType.Cube, cityRoot.transform,
                new Vector3(0f, -0.5f, 0f), new Vector3(240f, 1f, 240f), asphaltMat, true);
            _ = ground;

            // Boundary invisible/low curb walls so cars don't fall off the map edge
            CreatePerimeterWalls(cityRoot.transform, sidewalkMat);

            // Road lane dashes along -60, 0, +60
            for (int r = 0; r < RoadCoords.Length; r++)
            {
                float coord = RoadCoords[r];
                for (float d = -110f; d <= 110f; d += 10f)
                {
                    // Skip intersections
                    if (IsNearRoadAxis(d)) continue;
                    GameUtils.CreatePart($"LaneH_{r}_{d}", PrimitiveType.Cube, cityRoot.transform,
                        new Vector3(d, 0.015f, coord), new Vector3(4.2f, 0.02f, 0.24f), laneMat);
                    GameUtils.CreatePart($"LaneV_{r}_{d}", PrimitiveType.Cube, cityRoot.transform,
                        new Vector3(coord, 0.015f, d), new Vector3(0.24f, 0.02f, 4.2f), laneMat);
                }
            }

            // 16 City Blocks between roads (-90, -30, +30, +90)
            float[] blockCenters = { -90f, -30f, 30f, 90f };
            Color[] buildingPalette =
            {
                new Color(0.76f, 0.72f, 0.66f),
                new Color(0.58f, 0.66f, 0.74f),
                new Color(0.80f, 0.55f, 0.44f),
                new Color(0.62f, 0.60f, 0.64f),
                new Color(0.84f, 0.76f, 0.58f),
                new Color(0.45f, 0.52f, 0.60f)
            };

            System.Random rng = new System.Random(42);
            for (int bx = 0; bx < blockCenters.Length; bx++)
            {
                for (int bz = 0; bz < blockCenters.Length; bz++)
                {
                    float cx = blockCenters[bx];
                    float cz = blockCenters[bz];

                    // Raised sidewalk slab (44x44 leaving 16m wide roads)
                    GameUtils.CreatePart($"Block_{bx}_{bz}_Sidewalk", PrimitiveType.Cube, cityRoot.transform,
                        new Vector3(cx, 0.1f, cz), new Vector3(44f, 0.2f, 44f), sidewalkMat, true);

                    // Park block at (1, 2) -> (-30, 30) left open for Street Brawl Alley & Park
                    if (bx == 1 && bz == 2)
                    {
                        GameUtils.CreatePart("ParkGrass", PrimitiveType.Cube, cityRoot.transform,
                            new Vector3(cx, 0.21f, cz), new Vector3(36f, 0.04f, 36f), grassMat, true);
                        SpawnTree(cityRoot.transform, new Vector3(cx - 12f, 0.2f, cz - 12f), trunkMat, leafMat);
                        SpawnTree(cityRoot.transform, new Vector3(cx + 12f, 0.2f, cz + 12f), trunkMat, leafMat);
                        continue;
                    }

                    // Corner streetlights
                    SpawnStreetLight(cityRoot.transform, new Vector3(cx - 20.5f, 0.2f, cz - 20.5f), poleMat, lampMat);
                    SpawnStreetLight(cityRoot.transform, new Vector3(cx + 20.5f, 0.2f, cz + 20.5f), poleMat, lampMat);

                    // 2x2 buildings inside the block
                    Vector2[] subOffsets =
                    {
                        new Vector2(-10f, -10f),
                        new Vector2( 10f, -10f),
                        new Vector2(-10f,  10f),
                        new Vector2( 10f,  10f)
                    };

                    for (int s = 0; s < subOffsets.Length; s++)
                    {
                        float width = 12f + (float)rng.NextDouble() * 4.5f;
                        float depth = 12f + (float)rng.NextDouble() * 4.5f;
                        float height = 10f + (float)rng.NextDouble() * 24f;

                        // Keep Hospital/Garage/Safehouse blocks slightly lower & distinct
                        Color col = buildingPalette[rng.Next(buildingPalette.Length)];
                        if (bx == 2 && bz == 1 && s == 0) // Near spawn landmark
                            col = new Color(0.88f, 0.88f, 0.92f);

                        var bMat = GameUtils.CreateLitMaterial(col, 0.35f);
                        Vector3 bPos = new Vector3(cx + subOffsets[s].x, 0.2f + height * 0.5f, cz + subOffsets[s].y);
                        GameUtils.CreatePart($"Building_{bx}_{bz}_{s}", PrimitiveType.Cube, cityRoot.transform,
                            bPos, new Vector3(width, height, depth), bMat, true);

                        // Roof trim
                        var roofMat = GameUtils.CreateLitMaterial(col * 0.72f, 0.25f);
                        GameUtils.CreatePart($"Roof_{bx}_{bz}_{s}", PrimitiveType.Cube, cityRoot.transform,
                            new Vector3(bPos.x, 0.2f + height + 0.3f, bPos.z),
                            new Vector3(width * 0.88f, 0.6f, depth * 0.88f), roofMat);
                    }
                }
            }

            return cityRoot;
        }

        private static bool IsNearRoadAxis(float val)
        {
            for (int i = 0; i < RoadCoords.Length; i++)
            {
                if (Mathf.Abs(val - RoadCoords[i]) < 8.5f)
                    return true;
            }
            return false;
        }

        private static void CreatePerimeterWalls(Transform parent, Material mat)
        {
            GameUtils.CreatePart("Wall_N", PrimitiveType.Cube, parent, new Vector3(0f, 2f, 120f), new Vector3(244f, 4f, 2f), mat, true);
            GameUtils.CreatePart("Wall_S", PrimitiveType.Cube, parent, new Vector3(0f, 2f, -120f), new Vector3(244f, 4f, 2f), mat, true);
            GameUtils.CreatePart("Wall_E", PrimitiveType.Cube, parent, new Vector3(120f, 2f, 0f), new Vector3(2f, 4f, 244f), mat, true);
            GameUtils.CreatePart("Wall_W", PrimitiveType.Cube, parent, new Vector3(-120f, 2f, 0f), new Vector3(2f, 4f, 244f), mat, true);
        }

        private static void SpawnTree(Transform parent, Vector3 pos, Material trunkMat, Material leafMat)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            GameUtils.CreatePart("Trunk", PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 1.5f, 0.45f), trunkMat, true);
            GameUtils.CreatePart("Canopy", PrimitiveType.Sphere, tree.transform, new Vector3(0f, 3.6f, 0f), new Vector3(2.8f, 2.5f, 2.8f), leafMat);
        }

        private static void SpawnStreetLight(Transform parent, Vector3 pos, Material poleMat, Material lampMat)
        {
            var pole = new GameObject("StreetLight");
            pole.transform.SetParent(parent, false);
            pole.transform.position = pos;
            GameUtils.CreatePart("Pole", PrimitiveType.Cylinder, pole.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), poleMat, true);
            GameUtils.CreatePart("Lamp", PrimitiveType.Cube, pole.transform, new Vector3(0f, 5.05f, 0f), new Vector3(0.55f, 0.18f, 0.55f), lampMat);
        }

        public static List<Vector3> GetOuterLoopRoute()
        {
            return new List<Vector3>
            {
                new Vector3(-60f, 0f, -60f),
                new Vector3( 60f, 0f, -60f),
                new Vector3( 60f, 0f,  60f),
                new Vector3(-60f, 0f,  60f)
            };
        }

        public static List<Vector3> GetInnerLoopRoute()
        {
            return new List<Vector3>
            {
                new Vector3(  0f, 0f, -60f),
                new Vector3( 60f, 0f,   0f),
                new Vector3(  0f, 0f,  60f),
                new Vector3(-60f, 0f,   0f)
            };
        }
    }
}
