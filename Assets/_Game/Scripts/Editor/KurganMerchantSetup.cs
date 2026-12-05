using UnityEngine;
using UnityEngine.ProBuilder;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildMerchantYurt(AssassinSurvival player)
        {
            var camp = GameObject.Find("01 - Steppe and watch camp").transform;
            var yurt = new GameObject("Merchant Yurt", typeof(MerchantYurt)).transform;
            yurt.SetParent(camp, false);
            yurt.localPosition = new Vector3(-11.1f, 0, -15.6f);
            yurt.GetComponent<MerchantYurt>().Configure(player);
            var felt = GetMaterial("Yurt felt", new Color(.69f, .58f, .42f));
            var trim = GetMaterial("Yurt burgundy", new Color(.28f, .067f, .074f));
            var timber = GetMaterial("Training dummy wood", new Color(.35f, .24f, .16f));
            var iron = GetMaterial("Goblin iron", new Color(.57f, .58f, .61f));
            var bronze = GetMaterial("Kurgan bronze", new Color(.62f, .36f, .16f));

            for (int index = 1; index < 12; index++)
            {
                float angle = index * Mathf.PI / 6f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var wall = RouteBlock(yurt, "Felt wall", radial * 2.71f + Vector3.up * .99f,
                    new Vector3(1.48f, 1.98f, .12f), felt);
                wall.transform.localRotation = Quaternion.LookRotation(radial);
                var band = RouteBlock(yurt, "Woven trim", radial * 2.78f + Vector3.up * 1.55f,
                    new Vector3(1.47f, .14f, .04f), trim, solid: false);
                band.transform.localRotation = wall.transform.localRotation;
            }

            var roof = ShapeGenerator.GenerateCone(PivotLocation.Center, 2.96f, 1.07f, 12);
            roof.name = "Felt roof";
            roof.transform.SetParent(yurt, false);
            roof.GetComponent<MeshRenderer>().sharedMaterial = felt;

            foreach (int side in new[] {-1, 1})
                RouteBlock(yurt, "Entry post", new Vector3(2.67f, 1.0f, side * .68f), new Vector3(.15f, 2.0f, .15f), timber);
            RouteBlock(yurt, "Entry lintel", new Vector3(2.67f, 2.12f, 0), new Vector3(.19f, .15f, 1.50f), timber);
            RouteBlock(yurt, "Woven entry mat", new Vector3(2.38f, .012f, 0), new Vector3(1.35f, .024f, 1.16f), trim, solid: false);
            RouteBlock(yurt, "Smith counter", new Vector3(-1.2f, .43f, -.95f), new Vector3(1.45f, .86f, .53f), timber);
            RouteBlock(yurt, "Baqsy counter", new Vector3(-1.2f, .43f, .95f), new Vector3(1.45f, .86f, .53f), timber);
            RouteBlock(yurt, "Anvil", new Vector3(-1.10f, .96f, -.95f), new Vector3(.55f, .21f, .27f), iron);
            RouteBlock(yurt, "Bronze charm", new Vector3(-1.04f, .96f, .98f), new Vector3(.22f, .20f, .19f), bronze);
            RouteBlock(yurt, "Kumis vessel", new Vector3(-1.65f, 1.03f, .96f), new Vector3(.24f, .34f, .24f), trim);

            var light = new GameObject("Yurt lantern", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(yurt, false);
            light.transform.localPosition = new Vector3(-.2f, 1.86f, 0);
            light.type = LightType.Point;
            light.range = 5.2f;
            light.intensity = 2.75f;
            light.color = new Color(.97f, .72f, .49f);
        }
    }
}
