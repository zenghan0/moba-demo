using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 菜单“地图”的商店：基地里的铁匠铺，角落的帐篷和佣兵。三张地图共用
public static partial class MapSetup
{
    [MenuItem("地图/10 放基地商店和神秘商店")]
    public static void MysteryShops()
    {
        GameObject old = GameObject.Find("Shops");
        if (old != null) Object.DestroyImmediate(old);
        Transform root = new GameObject("Shops").transform;

        Material cloth = MakeMaterial("ShopCloth", Kit + "Buildings/hexagons_medieval.png", new Color(0.62f, 0.5f, 0.95f));
        Material wood = MakeMaterial("ShopWood", Kit + "Buildings/hexagons_medieval.png", new Color(0.95f, 0.85f, 0.75f));
        Color light = new Color(1f, 0.72f, 0.3f);
        Material glow = RuneMaterial("ShopGlow", light);

        Shape circle = new Shape();
        Circle(circle, Vector3.zero, 3.75f, 0.09f);
        Circle(circle, Vector3.zero, 3.45f, 0.04f);
        for (int i = 0; i < 12; i++)
        {
            Vector2 spot = Turned(i * 30f, 3.6f);
            Vector3 outward = new Vector3(spot.x, 0f, spot.y).normalized;
            Rune(circle, new Vector3(spot.x, 0f, spot.y), Vector3.Cross(Vector3.up, outward), outward, 0.3f);
        }
        Mesh runes = circle.Save("ShopRunes");

        foreach (Vector3 place in Ground.Shops)
        {
            // 帐篷靠着地图角落，门口朝着空地中间
            Transform shop = new GameObject("神秘商店", typeof(Shop)).transform;
            shop.SetParent(root, false);
            shop.position = place;
            shop.GetComponent<Shop>().mystery = true;
            shop.GetComponent<Shop>().radius = Ground.ShopRadius;
            Vector3 corner = new Vector3(Mathf.Sign(place.x), 0f, Mathf.Sign(place.z)).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, corner);
            float facing = Quaternion.LookRotation(-corner).eulerAngles.y;

            GameObject Thing(string name, Vector3 at, float size, float turn, Material material)
            {
                GameObject thing = ArtSetup.AddModel(Kit + name + ".fbx", shop, material);
                thing.transform.localPosition = at;
                thing.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                thing.transform.localScale = Vector3.one * size;
                return thing;
            }

            Thing("Props/tent", corner * 5.4f, 5.4f, facing, cloth);
            Thing("Props/crate_A_big", corner * 3.9f + side * 2.4f, 4f, facing + 20f, wood);
            Thing("Props/crate_B_small", corner * 3.2f + side * 3.1f, 4f, facing - 15f, wood);
            Thing("Props/barrel", corner * 4f - side * 2.2f, 4f, 0f, wood);
            Thing("Props/sack", corner * 3.3f - side * 2.8f, 4f, 60f, wood);

            MeshObject("Runes", shop, runes, glow).transform.localPosition = Vector3.up * 0.05f;
            PointLight(shop, corner * 2.6f + Vector3.up * 2.2f, light, 8f, 7f);

            // 头顶慢慢转的一枚大金币，远远就能看见
            GameObject coin = MeshObject("Coin", shop, CoinMesh(), glow);
            Float(coin, place + corner * 5.4f + Vector3.up * 4.7f, 1.3f, 70f);

            GameObject merchant = ArtSetup.Person("Mage", KitMaterial("Merchant", "mage", Color.white), "People", shop, 0.95f, "2H_Staff");
            merchant.transform.localPosition = corner * 3f;
            merchant.transform.localRotation = Quaternion.LookRotation(-corner);
            shop.GetComponent<Shop>().merchant = merchant.transform;

            Mercenary Guard(Trade trade, Vector3 at)
            {
                Mercenary one = NewMercenary(trade, shop);
                one.transform.localPosition = at;
                one.transform.localRotation = Quaternion.LookRotation(-corner);
                return one;
            }
            shop.GetComponent<Shop>().mercenaries = new[]
            {
                Guard(Trade.Heavy, corner * 0.6f + side * 4f),
                Guard(Trade.Archer, corner * 0.6f - side * 4f),
                Guard(Trade.Healer, corner * 2.5f - side * 2.3f),
            };
        }
        foreach (Hero hero in Object.FindObjectsByType<Hero>()) BaseShop(hero, root, wood, light);
        Done();
    }

    // 铁匠铺搭在复活点外侧的角上，复活后站在原地就能买
    static void BaseShop(Hero hero, Transform root, Material wood, Color light)
    {
        Transform shop = new GameObject(hero.isEnemy ? "红方基地商店" : "蓝方基地商店", typeof(Shop)).transform;
        shop.SetParent(root, false);
        Vector3 place = hero.transform.position;
        place.y = 0f;
        shop.position = place;

        Shop data = shop.GetComponent<Shop>();
        data.isEnemy = hero.isEnemy;
        data.radius = hero.baseHealRadius;
        data.mercenaries = new Mercenary[0];

        Vector3 corner = Ground.BaseCorner(hero.isEnemy);
        Vector3 side = Vector3.Cross(Vector3.up, corner);
        float facing = Quaternion.LookRotation(-corner).eulerAngles.y;
        string color = hero.isEnemy ? "red" : "blue";

        void Thing(string name, Vector3 at, float size, float turn, Material material)
        {
            GameObject thing = ArtSetup.AddModel(Kit + name + ".fbx", shop, material);
            thing.transform.localPosition = at;
            thing.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            thing.transform.localScale = Vector3.one * size;
        }

        Material plain = MakeMaterial("SmithHouse", Kit + "Buildings/hexagons_medieval.png", Color.white);
        Thing("Props/building_blacksmith_" + color, corner * 5.6f, 3.4f, facing, plain);
        Thing("Props/weaponrack", corner * 3.6f + side * 3.4f, 4f, facing + 25f, wood);
        Thing("Props/barrel", corner * 3.6f - side * 2.8f, 4f, 0f, wood);
        PointLight(shop, corner * 3f + Vector3.up * 2.2f, light, 7f, 5f);

        GameObject smith = ArtSetup.Person("Barbarian", KitMaterial("Smith", "barbarian", new Color(1f, 0.8f, 0.6f)), "People", shop, 0.95f, "Mug");
        smith.transform.localPosition = corner * 3.2f;
        smith.transform.localRotation = Quaternion.LookRotation(-corner);
        data.merchant = smith.transform;
    }

    static Material KitMaterial(string name, string person, Color tint)
    {
        return MakeMaterial(name, Kit + "Characters/" + person + "_texture.png", tint);
    }

    static Mercenary NewMercenary(Trade trade, Transform shop)
    {
        string[] names = { "重甲佣兵", "弓手佣兵", "治疗佣兵" };
        GameObject root = new GameObject(names[(int)trade], typeof(CapsuleCollider), typeof(Mercenary));
        root.transform.SetParent(shop, false);
        CapsuleCollider body = root.GetComponent<CapsuleCollider>();
        body.radius = 0.5f;
        body.height = 1.9f;
        body.center = Vector3.up * 0.95f;

        Mercenary one = root.GetComponent<Mercenary>();
        one.trade = trade;
        one.radius = 0.45f;
        one.barHeight = 2.5f;
        one.barWidth = 70f;
        one.shootHeight = 1f;
        one.expReward = 30;

        switch (trade)
        {
            case Trade.Heavy:
                ArtSetup.Person("Barbarian", KitMaterial("MercHeavy", "barbarian", Color.white), "People", root.transform, 0.86f, "1H_Axe", "Barbarian_Round_Shield");
                one.health = 320;
                one.place = new Vector3(1.6f, 0f, 1.2f);
                break;
            case Trade.Archer:
                ArtSetup.Person("Rogue", KitMaterial("MercArcher", "rogue", new Color(0.6f, 0.85f, 1f)), "Archer", root.transform, 0.8f, "2H_Crossbow");
                one.health = 170;
                one.attackDamage = 18;
                one.attackRange = 6f;
                one.place = new Vector3(-1.8f, 0f, -1.2f);
                break;
            default:
                ArtSetup.Person("Mage", KitMaterial("MercHealer", "mage", new Color(0.6f, 1f, 0.65f)), "People", root.transform, 0.8f, "2H_Staff");
                one.health = 190;
                one.attackDamage = 9;
                one.attackRange = 5f;
                one.attackInterval = 1.6f;
                one.place = new Vector3(0.4f, 0f, -2.2f);
                break;
        }
        return one;
    }

    // 竖着的圆片：前后两个面加一圈边
    static Mesh CoinMesh()
    {
        Shape shape = new Shape();
        const int sides = 20;
        Vector3 At(int i, float radius, float z)
        {
            float angle = i * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
        }
        for (int i = 0; i < sides; i++)
        {
            shape.Face(Vector3.back * 0.05f, At(i + 1, 0.42f, -0.05f), At(i, 0.42f, -0.05f));
            shape.Face(Vector3.forward * 0.05f, At(i, 0.42f, 0.05f), At(i + 1, 0.42f, 0.05f));
            shape.Face(At(i, 0.42f, 0.05f), At(i, 0.42f, -0.05f), At(i + 1, 0.42f, -0.05f));
            shape.Face(At(i, 0.42f, 0.05f), At(i + 1, 0.42f, -0.05f), At(i + 1, 0.42f, 0.05f));
        }
        return shape.Save("ShopCoin");
    }
}
