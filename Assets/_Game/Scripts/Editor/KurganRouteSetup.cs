using UnityEngine;
using UnityEngine.ProBuilder;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildRouteDetails(AssassinSurvival assassin)
        {
            Transform hall = GameObject.Find("04 - Sarcophagus hall").transform;
            Transform arena = GameObject.Find("06 - Altyn Zhauynger arena").transform;
            var stone = GetMaterial("Kurgan basalt", new Color(.24f, .23f, .24f));
            var slate = GetMaterial("Kurgan slate", new Color(.34f, .34f, .36f));
            var gold = GetMaterial("Kurgan bronze", new Color(.62f, .36f, .16f));
            var wood = GetMaterial("Training dummy wood", new Color(.35f, .24f, .16f));

            Transform checkpoint = Fire(hall, "Inner campfire", new Vector3(-3.15f, -3f, 53.3f), stone, gold);
            assassin.ConfigureInnerCampfire(checkpoint);

            var wallRoute = new GameObject("Assassin wall jump route").transform;
            wallRoute.SetParent(hall, false);
            RouteBlock(wallRoute, "Wall jump surface", new Vector3(9.53f, .62f, 49.3f), new Vector3(.45f, 3.04f, 3.4f), stone);
            RouteBlock(wallRoute, "Wall jump marker", new Vector3(9.30f, .45f, 49.3f), new Vector3(.025f, .14f, 3.16f), gold, solid: false);
            RouteBlock(wallRoute, "Assassin landing", new Vector3(5.88f, .73f, 49.3f), new Vector3(2.82f, .44f, 2.8f), slate);
            BuildCache(wallRoute, "Assassin cache", new Vector3(5.57f, .95f, 49.55f), wood, gold, assassin, 30);

            var paladin = new GameObject("Paladin breakable wall reserve").transform;
            paladin.SetParent(hall, false);
            RouteBlock(paladin, "Alcove north wall", new Vector3(-9.62f, -1.52f, 49.65f), new Vector3(2.74f, 2.96f, .38f), stone);
            RouteBlock(paladin, "Alcove south wall", new Vector3(-9.62f, -1.52f, 46.65f), new Vector3(2.74f, 2.96f, .38f), stone);
            RouteBlock(paladin, "Alcove ceiling", new Vector3(-9.62f, -.14f, 48.15f), new Vector3(2.74f, .28f, 3.38f), stone);
            RouteBlock(paladin, "Brittle masonry", new Vector3(-8.3f, -1.53f, 48.15f), new Vector3(.38f, 2.95f, 2.62f), slate);
            RouteBlock(paladin, "Cracked seam", new Vector3(-8.105f, -1.68f, 48.05f), new Vector3(.018f, .12f, 1.15f), gold, solid: false);
            BuildCache(paladin, "Paladin cache", new Vector3(-9.65f, -3, 48.15f), wood, gold, assassin, 45);

            var threshold = new GameObject("Throne room threshold").transform;
            threshold.SetParent(arena, false);
            RouteBlock(threshold, "Central lintel", new Vector3(-.85f, .44f, 56.1f), new Vector3(8.15f, .45f, .72f), stone);
            RouteBlock(threshold, "Side lintel", new Vector3(8.08f, .44f, 56.1f), new Vector3(4.05f, .45f, .72f), stone);
            RouteBlock(threshold, "Central threshold", new Vector3(-.85f, -2.98f, 56.1f), new Vector3(8.15f, .04f, .83f), gold, solid: false);
            RouteBlock(threshold, "Side threshold", new Vector3(8.08f, -2.98f, 56.1f), new Vector3(4.05f, .04f, .83f), gold, solid: false);
        }

        private static void BuildCache(Transform parent, string label, Vector3 point, Material wood, Material gold,
            AssassinSurvival player, int reward)
        {
            var chest = new GameObject(label).transform;
            chest.SetParent(parent, false);
            chest.localPosition = point;
            RouteBlock(chest, "Chest base", new Vector3(0, .19f, 0), new Vector3(.87f, .38f, .54f), wood);
            var hinge = new GameObject("Chest hinge").transform;
            hinge.SetParent(chest, false);
            hinge.localPosition = new Vector3(0, .38f, -.27f);
            RouteBlock(hinge, "Lid", new Vector3(0, .076f, .27f), new Vector3(.90f, .15f, .57f), wood, solid: false);
            RouteBlock(hinge, "Lock", new Vector3(0, -.012f, .561f), new Vector3(.13f, .15f, .03f), gold, solid: false);
            chest.gameObject.AddComponent<KurganCache>().Configure(player, hinge, reward);
        }

        private static GameObject RouteBlock(Transform parent, string label, Vector3 point, Vector3 size, Material material, bool solid = true)
        {
            var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.name = label;
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = point;
            mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (solid)
                mesh.gameObject.AddComponent<BoxCollider>().size = size;
            return mesh.gameObject;
        }
    }
}
