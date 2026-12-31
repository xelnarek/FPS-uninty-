using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Static set dressing: one mesh per material, no colliders, lights or per-frame work.
    // The floor fragments stay low and inside the platform; hanging props remain outside
    // the combat disc. They add scale and a readable foreground/mid-ground/background stack.
    public static class ArenaDressing
    {
        sealed class Batch
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                float w = Vector3.Distance(a, b) * .42f;
                float h = Vector3.Distance(a, d) * .42f;
                uv.Add(Vector2.zero); uv.Add(new Vector2(w, 0));
                uv.Add(new Vector2(w, h)); uv.Add(new Vector2(0, h));
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }

            public void Box(Vector3 center, Vector3 size, Quaternion rotation)
            {
                Vector3 x = rotation * Vector3.right * size.x * .5f;
                Vector3 y = rotation * Vector3.up * size.y * .5f;
                Vector3 z = rotation * Vector3.forward * size.z * .5f;
                Vector3 a = center - x - y - z, b = center + x - y - z;
                Vector3 c = center + x - y + z, d = center - x - y + z;
                Vector3 e = center - x + y - z, f = center + x + y - z;
                Vector3 g = center + x + y + z, h = center - x + y + z;
                Quad(a, b, c, d); Quad(e, h, g, f);
                Quad(a, e, f, b); Quad(b, f, g, c);
                Quad(c, g, h, d); Quad(d, h, e, a);
            }

            public void Beam(Vector3 a, Vector3 b, float width, float depth, Vector3 outward)
            {
                Vector3 axis = b - a;
                if (axis.sqrMagnitude < .0001f) return;
                Box((a + b) * .5f, new Vector3(width, axis.magnitude, depth),
                    Quaternion.LookRotation(outward, axis.normalized));
            }

            public void Finish(Transform parent, RetroAssets assets, string name, Material material)
            {
                if (vertices.Count == 0) return;
                var mesh = assets.Own(new Mesh { name = name });
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = assets.MeshObject(parent, name, mesh, material, Vector3.zero);
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static Vector3 Direction(float angle)
            => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        static Texture2D WovenTexture(RetroAssets assets)
        {
            const int size = 64;
            var texture = assets.Own(new Texture2D(size, size, TextureFormat.RGBA32, true));
            texture.name = "Cathedral woven relic cloth";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color32[size * size];
            var random = new System.Random(81221);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float noise = (float)random.NextDouble();
                int warp = x % 8 == 0 ? -25 : 0;
                int weft = y % 8 == 0 ? -19 : 0;
                int fibre = ((x + y * 3) % 7 == 0) ? 8 : 0;
                byte value = (byte)Mathf.Clamp(174 + warp + weft + fibre + (noise - .5f) * 18, 92, 205);
                pixels[x + y * size] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        public static void Build(Transform parent, RetroAssets assets)
        {
            var root = new GameObject("Cathedral field dressing");
            root.transform.SetParent(parent, false);

            var banners = new Batch();
            var fadedBanners = new Batch();
            var chains = new Batch();
            var bronze = new Batch();
            var cores = new Batch();
            var rubble = new Batch();
            var fractures = new Batch();

            var weave = WovenTexture(assets);
            var oxblood = assets.Surface(new Color(.48f, .105f, .125f), new Color(.075f, .009f, .014f));
            oxblood.mainTexture = weave;
            ArenaMaterialPipeline.SetSmoothness(oxblood,.06f);
            var faded = assets.Surface(new Color(.34f, .30f, .29f), new Color(.018f, .009f, .008f));
            faded.mainTexture = weave;
            ArenaMaterialPipeline.SetSmoothness(faded,.05f);

            var agedBronze = assets.Surface(new Color(.58f, .34f, .18f), new Color(.09f, .026f, .006f));
            agedBronze.mainTexture = assets.Metal.mainTexture;
            agedBronze.SetFloat("_Metallic", .62f);
            ArenaMaterialPipeline.SetSmoothness(agedBronze,.43f);
            var iron = assets.Surface(new Color(.22f, .16f, .17f), new Color(.012f, .007f, .009f));
            iron.mainTexture = assets.Obsidian.mainTexture;
            iron.SetFloat("_Metallic", .43f);
            ArenaMaterialPipeline.SetSmoothness(iron,.34f);

            // 12 torn relic banners break the repeating stone arches and establish scale.
            for (int i = 0; i < ArenaDressingRules.BannerCount; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2f / ArenaDressingRules.BannerCount;
                Vector3 radial = Direction(angle);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial).normalized;
                Vector3 P(float across, float height, float depth)
                    => radial * (27.55f + depth) + tangent * across + Vector3.up * height;

                Vector3 leftTop = P(-1.06f, 11.15f, -.02f);
                Vector3 crown = P(0, 11.32f, -.08f);
                Vector3 rightTop = P(1.06f, 11.15f, -.02f);
                Vector3 leftTorn = P(-.83f, 6.55f, -.02f);
                Vector3 centreTorn = P(0, 5.78f, -.15f);
                Vector3 rightTorn = P(.83f, 6.55f, -.02f);

                Batch cloth = i % 3 == 0 ? fadedBanners : banners;
                cloth.Quad(leftTop, crown, centreTorn, leftTorn);
                cloth.Quad(crown, rightTop, rightTorn, centreTorn);

                Vector3 face = -radial;
                bronze.Beam(leftTop + face * .055f, leftTorn + face * .055f, .055f, .065f, face);
                bronze.Beam(rightTop + face * .055f, rightTorn + face * .055f, .055f, .065f, face);
                bronze.Beam(leftTop + face * .055f, rightTop + face * .055f, .070f, .070f, face);
                bronze.Beam(leftTorn + face * .055f, centreTorn + face * .055f, .035f, .045f, face);
                bronze.Beam(centreTorn + face * .055f, rightTorn + face * .055f, .035f, .045f, face);

                for (int stitch = 0; stitch < 3; stitch++)
                {
                    float y = 7.65f + stitch * 1.05f;
                    bronze.Beam(P(-.88f, y, -.12f), P(.88f, y, -.12f), .022f, .028f, face);
                }

                Quaternion sigil = Quaternion.LookRotation(face, Vector3.up) * Quaternion.Euler(0, 0, 45);
                bronze.Box(P(0, 9.05f, -.19f), new Vector3(.47f, .56f, .075f), sigil);
                cores.Box(P(0, 9.05f, -.25f), new Vector3(.14f, .18f, .045f), sigil);
            }

            // Eight suspended chain reliquaries hang in the negative space between arches.
            for (int i = 0; i < ArenaDressingRules.ChainCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ArenaDressingRules.ChainCount + .12f;
                Vector3 radial = Direction(angle);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial).normalized;
                Vector3 P(float across, float height, float depth)
                    => radial * (27.30f + depth) + tangent * across + Vector3.up * height;
                Vector3 face = -radial;

                for (int link = 0; link < 7; link++)
                {
                    float y = 12.15f - link * .56f;
                    float halfWidth = link % 2 == 0 ? .19f : .145f;
                    float depth = link % 2 == 0 ? -.07f : -.16f;
                    Vector3 top = P(0, y + .30f, depth);
                    Vector3 right = P(halfWidth, y, depth);
                    Vector3 bottom = P(0, y - .30f, depth);
                    Vector3 left = P(-halfWidth, y, depth);
                    chains.Beam(top, right, .070f, .065f, face);
                    chains.Beam(right, bottom, .070f, .065f, face);
                    chains.Beam(bottom, left, .070f, .065f, face);
                    chains.Beam(left, top, .070f, .065f, face);
                }

                chains.Beam(P(0, 8.30f, -.10f), P(0, 7.95f, -.10f), .10f, .10f, face);
                Quaternion bell = Quaternion.LookRotation(face, Vector3.up);
                chains.Box(P(0, 7.72f, -.10f), new Vector3(.43f, .29f, .34f), bell);
                bronze.Box(P(0, 7.84f, -.17f), new Vector3(.48f, .075f, .37f), bell);
                cores.Box(P(0, 7.47f, -.17f), new Vector3(.13f, .25f, .13f),
                    bell * Quaternion.Euler(0, 0, 45));
            }

            // Low broken ashlar and branching floor scars frame the arena without becoming obstacles.
            for (int i = 0; i < ArenaDressingRules.DebrisCount; i++)
            {
                float angle = ArenaDressingRules.DebrisAngle(i);
                float radius = ArenaDressingRules.DebrisRadius(i);
                float height = ArenaDressingRules.DebrisHeight(i);
                Vector3 radial = Direction(angle);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial).normalized;
                Vector3 center = radial * radius + Vector3.up * (.018f + height * .5f);
                float width = .48f + (i % 4) * .11f;
                float depth = .27f + (i % 3) * .085f;
                Quaternion turn = Quaternion.Euler(0, (i * 53) % 360, 0);
                rubble.Box(center, new Vector3(width, height, depth), turn);

                if (i % 3 == 0)
                {
                    Vector3 chip = center + tangent * (width * .34f) + Vector3.up * (height * .20f);
                    rubble.Box(chip, new Vector3(width * .36f, height * .48f, depth * .62f),
                        turn * Quaternion.Euler(0, 0, 11));
                }
            }

            for (int i = 0; i < 12; i++)
            {
                float angle = (i + .38f) * Mathf.PI * 2f / 12f;
                Vector3 radial = Direction(angle);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial).normalized;
                Vector3 a = radial * (18.35f + (i % 3) * .28f) + Vector3.up * .026f;
                Vector3 b = radial * 20.95f + tangent * ((i % 2 == 0) ? .22f : -.22f) + Vector3.up * .026f;
                Vector3 c = radial * 23.14f + tangent * ((i % 2 == 0) ? -.12f : .12f) + Vector3.up * .026f;
                fractures.Beam(a, b, .026f, .018f, Vector3.up);
                fractures.Beam(b, c, .026f, .018f, Vector3.up);
                if (i % 2 == 0)
                {
                    Vector3 branch = b + tangent * .42f + radial * .55f;
                    fractures.Beam(b, branch, .020f, .016f, Vector3.up);
                }
            }

            banners.Finish(root.transform, assets, "Oxblood relic banners", oxblood);
            fadedBanners.Finish(root.transform, assets, "Ash relic banners", faded);
            chains.Finish(root.transform, assets, "Suspended chain reliquaries", iron);
            bronze.Finish(root.transform, assets, "Chased bronze banner trim", agedBronze);
            cores.Finish(root.transform, assets, "Reliquary ember cores", assets.Amber);
            var ossified=Resources.Load<Material>("OssifiedStoneAnchor");rubble.Finish(root.transform, assets, "Broken ashlar floor fragments", ossified?ossified:assets.Stone);
            fractures.Finish(root.transform, assets, "Fine floor fractures", assets.Obsidian);
        }

        public static bool Verify(Transform parent)
        {
            if (!parent) return false;
            Transform root = parent.Find("Cathedral field dressing");
            if (!root) return false;
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (filters.Length != 7 || renderers.Length != 7) return false;
            int vertices = 0;
            foreach (var filter in filters)
            {
                if (!filter || !filter.sharedMesh || filter.sharedMesh.vertexCount < 24) return false;
                vertices += filter.sharedMesh.vertexCount;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.sharedMaterial ||
                    renderer.shadowCastingMode != ShadowCastingMode.Off || renderer.receiveShadows) return false;
            }
            return vertices >= 5000 &&
                root.GetComponentsInChildren<Collider>(true).Length == 0 &&
                root.GetComponentsInChildren<Light>(true).Length == 0;
        }
    }
}
