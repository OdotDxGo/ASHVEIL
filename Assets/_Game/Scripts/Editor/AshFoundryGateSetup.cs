using UnityEditor;
using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static AshFoundryGate BuildFoundryGate(Transform parent, Material paving, Material stone,
            Material bronze, Material iron, Material glow)
        {
            const float gateZ = 50.9f;
            const float sill = .72f;
            var gate = new GameObject("Foundry gate - animated", typeof(AshFoundryGate)).GetComponent<AshFoundryGate>();
            gate.transform.SetParent(parent, false);
            gate.transform.position = new Vector3(0, sill, gateZ);
            var doorIron = GetMaterial("Foundry weathered iron", new Color(.145f, .181f, .167f));
            doorIron.SetTexture("_BaseMap", stone.GetTexture("_BaseMap"));
            doorIron.SetFloat("_Metallic", .50f);
            doorIron.SetFloat("_Smoothness", .38f);
            EditorUtility.SetDirty(doorIron);

            Steps(parent, "Broad wet basalt approach", 0, 47.35f, 50.6f, 4.22f, 0, sill, 6, paving);
            Floor(parent, "Gate landing", -2.27f, 2.27f, 50.6f, 52.94f, sill, paving);
            Steps(parent, "Steps into foundry", 0, 52.94f, 59.2f, 4.52f, sill, -2.6f, 18, paving);
            Floor(parent, "Foundry vestibule floor", -4.15f, 4.15f, 59.2f, 65, -2.6f, paving);
            foreach (int side in new[] {-1,1})
                Block(parent,"Vestibule doorway pier",side*3.43f,-.3f,64.8f,1.55f,4.6f,.49f,stone);
            Arch(parent,0,65f,-2.6f,4.6f,5.8f,stone,bronze);
            foreach (int side in new[]{-1,1})
            {
                Block(parent,"Deep stair rock enclosure",side*4.1f,2.4f,56f,3.35f,10.4f,11.9f,stone);
                Block(parent,"Vestibule masonry side wall",side*4.27f,.1f,61.7f,1.18f,5.7f,6.55f,stone);
                for(int course=0;course<7;course++)
                {
                    float y=-2.34f+course*.68f;
                    for(int bay=0;bay<5;bay++)
                        Block(parent,"Vestibule dressed blocks",side*3.68f,y,59.20f+bay*1.14f,.23f,.64f,1.09f,stone);
                }
            }
            Block(parent, "Vestibule vault", 0,2.4f,59.95f,7.8f,.55f,10f,stone);

            var left = BuildFoundryLeaf(parent, -1, sill, gateZ, doorIron, bronze, iron);
            var right = BuildFoundryLeaf(parent, 1, sill, gateZ, doorIron, bronze, iron);
            FoundryRibs(parent, gateZ, sill, stone, bronze);
            FoundryRibs(parent, 54.85f, -.5f, stone, bronze);

            var rng = new System.Random(641);
            foreach (int side in new[] { -1, 1 })
            {
                Block(parent, "Solid cliff flank", side * 6.95f, 3.4f, 51.75f, 7.6f, 8.9f, 3.7f, stone);
                Block(parent, "Vault flank", side * 2.84f, -.16f, 56.04f, 1.1f, 5.1f, 7.3f, stone);
                for (int shard = 0; shard < 30; shard++)
                {
                    float x = side * (3.2f + shard % 9 * .72f + (float)rng.NextDouble() * .45f);
                    float y = .25f + shard / 9 * 2.7f + (float)rng.NextDouble() * 2.8f;
                    var rock = Block(parent, "Fractured basalt strata", x, y, 50.78f + (float)rng.NextDouble() * 1.95f,
                        .7f + (float)rng.NextDouble() * 1.4f, 2.3f + (float)rng.NextDouble() * 4.2f,
                        .75f + (float)rng.NextDouble() * 1.25f, stone);
                    rock.transform.rotation = Quaternion.Euler(8f + shard % 4 * 5f, shard * 41f, -side * (11f + shard % 6 * 4f));
                    DestroyImmediateSafe(rock.GetComponent<Collider>());
                }

                for (int i = 0; i < 6; i++)
                {
                    float y = sill + i * .58f;
                    Block(parent, "Gate jamb masonry", side * 2.6f, y + .27f, gateZ - .19f, .82f, .54f, 1.18f, stone);
                    Block(parent, "Bronze jamb molding", side * 2.62f, y + .28f, gateZ - .8f, .062f, .52f, .051f, bronze);
                }

                Block(parent, "Carved brazier pedestal", side * 3.05f, .49f, gateZ - 1.78f, .76f, .97f, .79f, stone);
                Block(parent, "Brazier pedestal cap", side * 3.05f, .99f, gateZ - 1.78f, .94f, .14f, .94f, bronze);
                AshBeacon(parent, new Vector3(side * 3.05f, 1.08f, gateZ - 1.78f), $"Gate brazier {side}", stone, bronze);
                PointLight(parent, $"Gate rim {side}", new Vector3(side * 2.9f, 1.8f, gateZ - 1.87f), new Color(.2f, 1f, .58f), 4.7f, 6.5f);
                AshBeacon(parent, new Vector3(side * 1.96f, -2.6f, 60.95f), $"Foundry lamp {side}", stone, bronze);
            }

            Block(parent, "Basalt cliff brow", 0, 8.25f, 52.05f, 9f, 3.55f, 4.25f, stone);
            Block(parent, "Deep ridge over gate", 0, 6.48f, 54.6f, 7f, 1.33f, 7.5f, stone);
            Block(parent, "Stone above the inner vault", 0, 4.48f, 58.2f, 7.1f, 4.04f, .86f, stone);
            foreach (int side in new[] { -1, 1 })
            {
                var vault = Block(parent, "Sloping stone tunnel vault", side * 1.47f, 4.69f, 54.6f,
                    3.45f, .46f, 7.7f, stone);
                vault.transform.rotation = Quaternion.Euler(0f, 0f, -side * 37f);
            }
            Block(parent, "Bronze keystone", 0, 6.42f, gateZ - .7f, .29f, .82f, .19f, bronze);
            var sigil = Block(parent, "Emerald keystone inlay", 0, 6.62f, gateZ - .82f, .15f, .15f, .05f, glow);
            sigil.transform.Rotate(0, 0, 45f);
            PointLight(parent, "Emerald light from the stairwell", new Vector3(0,2.35f,53.16f),new Color(.17f,1f,.53f),1.3f,11f);
            PointLight(parent, "Green mist below the stairs", new Vector3(0,-.30f,57.6f),new Color(.16f,.92f,.56f),4.8f,8.2f);
            var barrier = Block(parent, "Sealed threshold collider", 0, sill + 1.5f, gateZ, 4.54f, 3f, .28f, stone);
            DestroyImmediateSafe(barrier.GetComponent<Renderer>());
            var dials = BuildSeal(parent, left, new Vector3(0, sill + 2.22f, gateZ - .5f), stone, doorIron);
            gate.ConfigureLeaves(left, right, barrier.GetComponent<Collider>(),
                parent.Find("Emerald light from the stairwell").GetComponent<Light>(), dials);
            var pad = new GameObject("Runic lock reading position").transform;
            pad.SetParent(parent,false);
            pad.position = new Vector3(0,0,46.4f);
            var ink = GetMaterial("Seal phosphor",Color.green);
            for (int i = 0; i < 36; i++)
            {
                float angle = i * 10f * Mathf.Deg2Rad;
                var tile = Block(parent,"Reading circle inlay",.63f*Mathf.Sin(angle),.013f,
                    pad.position.z+.63f*Mathf.Cos(angle),.091f,.023f,.041f,ink);
                tile.transform.rotation = Quaternion.Euler(0,i*10f,0);
                DestroyImmediateSafe(tile.GetComponent<Collider>());
            }
            foreach (int side in new[]{-1,1})
            {
                var chevron = Block(parent,"Center mark",side*.075f,.016f,pad.position.z,.052f,.023f,.30f,ink);
                chevron.transform.rotation = Quaternion.Euler(0,-side*40f,0);
                DestroyImmediateSafe(chevron.GetComponent<Collider>());
            }
            gate.ConfigureReadingPad(pad);
            return gate;
        }

        private static void FoundryRibs(Transform parent, float z, float sill, Material stone, Material bronze)
        {
            for (int ring = 0; ring < 3; ring++)
            foreach (int side in new[] {-1, 1})
            for (int i = 0; i < 9; i++)
            {
                float t = (i + .5f) / 9f;
                float span = 2.32f + ring * .31f;
                float x = side * span * (1f - t * t);
                float y = sill + 3.14f + t * (2.45f + ring * .25f);
                float angle = Mathf.Atan2(-side * 2f * span * t, 2.45f + ring * .25f) * Mathf.Rad2Deg;
                var block = Block(parent, "Pointed arch voussoir", x, y, z - ring * .24f,
                    ring == 1 ? .2f : .42f, Mathf.Lerp(.33f,.62f,t), 1f - ring * .22f, ring == 1 ? bronze : stone);
                block.transform.rotation = Quaternion.Euler(0, 0, -angle);
                DestroyImmediateSafe(block.GetComponent<Collider>());
            }
        }

        private static Transform BuildFoundryLeaf(Transform parent, int side, float sill, float z,
            Material face, Material bronze, Material iron)
        {
            var hinge = new GameObject(side < 0 ? "Left wrought iron leaf" : "Right wrought iron leaf").transform;
            hinge.SetParent(parent, false);
            Vector3 pivot = new(side * 2.23f, sill, z);
            const float plankWidth = .319f;
            for (int i = 0; i < 7; i++)
            {
                float x = pivot.x - side * ((i + .5f) * plankWidth);
                float height = 3.15f + 2.30f * Mathf.Sqrt((i + .12f) / 7f);
                Block(hinge, "Hammered iron panel", x, sill + height / 2, z, plankWidth - .012f, height, .21f, face);
                Block(hinge, "Raised panel seam", x + side * .13f, sill + height / 2, z - .12f, .024f, height - .05f, .031f, bronze);
            }

            for (int row = 0; row < 3; row++)
            {
                float y = sill + .5f + row * 1.18f;
                Block(hinge, "Wrought iron cross brace", side * 1.12f, y, z - .15f, 2.2f, .18f, .105f, bronze);
                for (int i = 0; i < 10; i++)
                {
                    var rivet = Block(hinge, "Square forged rivet", side * (2.1f - i * .215f), y, z - .222f, .052f, .052f, .037f, iron);
                    rivet.transform.Rotate(0, 0, 45f);
                    DestroyImmediateSafe(rivet.GetComponent<Collider>());
                }
            }

            for (int i = 0; i < 10; i++)
            {
                float angle = i * 36f;
                Vector3 radial = Quaternion.Euler(0,0,angle) * Vector3.up * .16f;
                var handle = Block(hinge, "Bronze pull ring", side * .49f + radial.x, sill + 1.37f + radial.y, z - .27f,
                    .112f, .044f, .06f, bronze);
                handle.transform.Rotate(0,0,angle);
                DestroyImmediateSafe(handle.GetComponent<Collider>());
            }
            foreach (Transform part in hinge)
            {
                part.localPosition -= pivot;
                part.gameObject.isStatic = false;
            }
            foreach (var collider in hinge.GetComponentsInChildren<Collider>()) DestroyImmediateSafe(collider);
            hinge.position = pivot;
            return hinge;
        }
    }
}
