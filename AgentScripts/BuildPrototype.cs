// Construye la escena del prototipo gris (fase 1): habitación de cubos, estantes, mostrador,
// cajas del almacén, puerta, jugador y gestor de la tienda.
// Uso (con el editor abierto):
//   unity command script run --file AgentScripts/BuildPrototype.cs --entry BuildPrototype.All
// Volver a correrlo reconstruye la escena desde cero (materiales y productos se reutilizan).
using TiendaMedieval;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildPrototype
{
    const string Root = "Assets/_Project";
    const string ScenePath = Root + "/Scenes/Tienda.unity";

    static Shader litShader;

    public static string All()
    {
        // Primero la escena nueva: NewScene descarga los assets en memoria que no usa ninguna escena.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsureFolder(Root, "Materials");
        EnsureFolder(Root, "Products");
        EnsureFolder(Root, "Scenes");
        litShader = Shader.Find("Universal Render Pipeline/Lit");

        // ---------- Materiales (colores de la paleta, en gris de prototipo) ----------
        var grass = Mat("Pasto", new Color(0.40f, 0.60f, 0.32f));
        var floor = Mat("Piso", new Color(0.62f, 0.45f, 0.30f));
        var stone = Mat("Piedra", new Color(0.58f, 0.62f, 0.70f));
        var wood = Mat("MaderaEstante", new Color(0.50f, 0.33f, 0.20f));
        var counterWood = Mat("MaderaMostrador", new Color(0.42f, 0.27f, 0.16f));
        var crateWood = Mat("MaderaCaja", new Color(0.66f, 0.50f, 0.30f));
        var doorWood = Mat("MaderaPuerta", new Color(0.38f, 0.23f, 0.13f));
        var customer = Mat("Cliente", Color.white);

        // ---------- Productos (costo / valor de mercado del documento de diseño) ----------
        var sword = Prod("EspadaCorta", "Espada corta", "Armas", 20, 45,
            new Vector3(0.75f, 0.06f, 0.14f), Mat("ProductoEspada", new Color(0.80f, 0.82f, 0.88f)));
        var shield = Prod("EscudoMadera", "Escudo de madera", "Armaduras", 12, 25,
            new Vector3(0.45f, 0.45f, 0.07f), Mat("ProductoEscudo", new Color(0.25f, 0.45f, 0.90f)));
        var arrows = Prod("HazFlechas", "Haz de 10 flechas", "Flechas", 4, 10,
            new Vector3(0.55f, 0.10f, 0.10f), Mat("ProductoFlechas", new Color(0.35f, 0.80f, 0.35f)));
        AssetDatabase.SaveAssets();

        // ---------- Iluminación ----------
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.65f, 0.75f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.47f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.22f);

        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.80f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        var lamp = new GameObject("Lampara").AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.80f, 0.55f);
        lamp.intensity = 3f;
        lamp.range = 9f;
        lamp.transform.position = new Vector3(0f, 2.7f, 0f);

        // Entorno: suelo, piso y paredes (3 m de alto). La habitación mide 10 x 8 m.
        var env = new GameObject("Entorno").transform;
        Box("Pasto", env, new Vector3(0f, -0.1f, -4f), new Vector3(30f, 0.2f, 30f), grass);
        Box("Piso", env, new Vector3(0f, -0.04f, 0f), new Vector3(10f, 0.1f, 8f), floor);
        Box("ParedNorte", env, new Vector3(0f, 1.5f, 4.1f), new Vector3(10.4f, 3f, 0.2f), stone);
        Box("ParedOeste", env, new Vector3(-5.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), stone);
        Box("ParedEste", env, new Vector3(5.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), stone);
        Box("ParedSurIzq", env, new Vector3(-2.95f, 1.5f, -4.1f), new Vector3(4.5f, 3f, 0.2f), stone);
        Box("ParedSurDer", env, new Vector3(2.95f, 1.5f, -4.1f), new Vector3(4.5f, 3f, 0.2f), stone);
        Box("Dintel", env, new Vector3(0f, 2.6f, -4.1f), new Vector3(1.4f, 0.8f, 0.2f), stone);

        // Puerta: bisagra a la izquierda, abre hacia afuera.
        var doorRoot = new GameObject("Puerta");
        doorRoot.transform.position = new Vector3(0f, 0f, -4.1f);
        var hinge = new GameObject("Bisagra").transform;
        hinge.SetParent(doorRoot.transform, false);
        hinge.localPosition = new Vector3(-0.7f, 0f, 0f);
        Box("Hoja", hinge, new Vector3(0.69f, 1.1f, 0f), new Vector3(1.36f, 2.18f, 0.08f), doorWood);
        var door = doorRoot.AddComponent<ShopDoor>();
        door.hinge = hinge;

        // Estantes: uno en cada pared lateral, con 2 tablas.
        var westShelf = Shelf("EstanteOeste", -4.7f, 1f, wood, out var westLow, out var westHigh);
        var eastShelf = Shelf("EstanteEste", 4.7f, -1f, wood, out var eastLow, out var eastHigh);

        // Mostrador.
        var counter = new GameObject("Mostrador").transform;
        Box("Base", counter, new Vector3(0f, 0.5f, 1.9f), new Vector3(3f, 1f, 0.8f), counterWood);
        Box("Cubierta", counter, new Vector3(0f, 1.025f, 1.9f), new Vector3(3.1f, 0.05f, 0.9f), counterWood);

        // Cajas del almacén detrás del mostrador.
        var storage = new GameObject("Almacen").transform;
        Crate(storage, sword, new Vector3(-1.2f, 0f, 3.55f), crateWood);
        Crate(storage, shield, new Vector3(0f, 0f, 3.55f), crateWood);
        Crate(storage, arrows, new Vector3(1.2f, 0f, 3.55f), crateWood);

        // Puntos de recorrido de los clientes.
        var points = new GameObject("PuntosClientes").transform;
        var spawn = Point("Aparicion", points, new Vector3(0f, 0f, -9f));
        var doorOutside = Point("PuertaAfuera", points, new Vector3(0f, 0f, -5.2f));
        var doorInside = Point("PuertaAdentro", points, new Vector3(0f, 0f, -3.2f));
        var counterFront = Point("FrenteMostrador", points, new Vector3(0f, 0f, 1.0f));

        // Inventario inicial en los estantes.
        Stock(sword, westLow, -4.6f, -0.9f, 0.1f);
        Stock(shield, westHigh, -4.6f, -0.7f, 0f);
        Stock(arrows, eastLow, 4.6f, -0.9f, -0.2f, 0.5f);

        // Jugador.
        var player = new GameObject("Jugador");
        // Detrás del mostrador, mirando hacia la puerta (fuera del camino de los clientes).
        player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 2.8f), Quaternion.Euler(0f, 180f, 0f));
        var cc = player.AddComponent<CharacterController>();
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.height = 1.8f;
        cc.radius = 0.35f;
        var camGo = new GameObject("Camara");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        camGo.AddComponent<AudioListener>();
        var hold = new GameObject("PuntoSostener").transform;
        hold.SetParent(camGo.transform, false);
        hold.localPosition = new Vector3(0.3f, -0.25f, 0.6f);
        var fps = player.AddComponent<FirstPersonController>();
        fps.cameraPivot = camGo.transform;
        var interactor = player.AddComponent<PlayerInteractor>();
        interactor.cam = cam;
        interactor.holdPoint = hold;

        // Gestor de la tienda + interfaz.
        var shopGo = new GameObject("Tienda");
        var shop = shopGo.AddComponent<ShopManager>();
        shop.catalog = new[] { sword, shield, arrows };
        shop.door = door;
        shop.spawnPoint = spawn;
        shop.doorOutside = doorOutside;
        shop.doorInside = doorInside;
        shop.counterFront = counterFront;
        shop.customerMaterial = customer;
        var hud = shopGo.AddComponent<ShopHUD>();
        hud.interactor = interactor;
        hud.cam = cam;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return $"Escena guardada en {ScenePath} con {scene.rootCount} objetos raíz";
    }

    // ---------- Ayudantes ----------

    static Transform Shelf(string name, float x, float side, Material mat,
        out ShelfSurface low, out ShelfSurface high)
    {
        var root = new GameObject(name).transform;
        root.position = new Vector3(x, 0f, 0f);
        Box("Zocalo", root, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 3f), mat);
        Box("PosteA", root, new Vector3(0f, 0.8f, -1.55f), new Vector3(0.6f, 1.6f, 0.1f), mat);
        Box("PosteB", root, new Vector3(0f, 0.8f, 1.55f), new Vector3(0.6f, 1.6f, 0.1f), mat);
        low = Board("TablaBaja", root, 0.45f, side, mat);
        high = Board("TablaAlta", root, 1.05f, side, mat);
        return root;
    }

    static ShelfSurface Board(string name, Transform parent, float y, float side, Material mat)
    {
        var board = Box(name, parent, new Vector3(0f, y, 0f), new Vector3(0.6f, 0.06f, 3f), mat);
        var surface = board.AddComponent<ShelfSurface>();
        surface.customerSide = new Vector3(side, 0f, 0f);
        return surface;
    }

    static void Crate(Transform parent, ProductData data, Vector3 position, Material mat)
    {
        var root = new GameObject("Caja_" + data.name).transform;
        root.SetParent(parent, false);
        root.localPosition = position;
        Box("Caja", root, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 0.6f), mat);
        var sample = Box("Muestra", root, new Vector3(0f, 0.61f + data.size.y * 0.5f, 0f), data.size, data.material);
        Object.DestroyImmediate(sample.GetComponent<Collider>());
        root.gameObject.AddComponent<ProductCrate>().data = data;
    }

    static void Stock(ProductData data, ShelfSurface shelf, float x, params float[] zs)
    {
        float top = shelf.transform.position.y + 0.03f;
        var rotation = shelf.ProductRotation();
        foreach (float z in zs)
        {
            var position = new Vector3(x, top + data.size.y * 0.5f + 0.002f, z);
            var product = Product.Create(data, position, rotation);
            product.GetComponent<Rigidbody>().isKinematic = true;
        }
    }

    static Transform Point(string name, Transform parent, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = position;
        return t;
    }

    static GameObject Box(string name, Transform parent, Vector3 localCenter, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localCenter;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(litShader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static ProductData Prod(string file, string displayName, string category, int cost, int value,
        Vector3 size, Material mat)
    {
        string path = $"{Root}/Products/{file}.asset";
        var data = AssetDatabase.LoadAssetAtPath<ProductData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ProductData>();
            AssetDatabase.CreateAsset(data, path);
        }
        data.displayName = displayName;
        data.category = category;
        data.cost = cost;
        data.marketValue = value;
        data.size = size;
        data.material = mat;
        EditorUtility.SetDirty(data);
        return data;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }
}
