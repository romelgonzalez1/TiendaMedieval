// Construye el prototipo gris (fase 1): carpetas, materiales, datos, prefabs y la escena Tienda.
// Uso (con el editor abierto):
//   unity command script run --file AgentScripts/BuildPrototype.cs --entry BuildPrototype.All
// Volver a correrlo rehace la escena y los prefabs desde cero (se pierden los cambios hechos a mano en ellos).
//
// Carpetas de Assets/_Project:
//   Art/Materials        materiales de color del prototipo
//   Data/Products        un ProductData por producto (costo, valor, tamaño, prefab)
//   Data/Customers       un CustomerTypeData por tipo de cliente
//   Prefabs/Products     Producto (base) + una variante por producto
//   Prefabs/Characters   Cliente
//   Prefabs/Shop         Estante, Caja
//   Scenes               Tienda
//   Scripts/...          código, por tema
using TiendaMedieval;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildPrototype
{
    const string Root = "Assets/_Project";
    const string MaterialsDir = Root + "/Art/Materials";
    const string ProductDataDir = Root + "/Data/Products";
    const string CustomerDataDir = Root + "/Data/Customers";
    const string ProductPrefabDir = Root + "/Prefabs/Products";
    const string CharacterPrefabDir = Root + "/Prefabs/Characters";
    const string ShopPrefabDir = Root + "/Prefabs/Shop";
    const string ScenePath = Root + "/Scenes/Tienda.unity";

    static Shader litShader;

    public static string All()
    {
        // Primero la escena nueva: NewScene descarga los assets en memoria que no usa ninguna escena.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Organize();
        litShader = Shader.Find("Universal Render Pipeline/Lit");

        // ---------- Materiales ----------
        var grass = Mat("Pasto", new Color(0.40f, 0.60f, 0.32f));
        var floor = Mat("Piso", new Color(0.62f, 0.45f, 0.30f));
        var stone = Mat("Piedra", new Color(0.58f, 0.62f, 0.70f));
        var wood = Mat("MaderaEstante", new Color(0.50f, 0.33f, 0.20f));
        var counterWood = Mat("MaderaMostrador", new Color(0.42f, 0.27f, 0.16f));
        var crateWood = Mat("MaderaCaja", new Color(0.66f, 0.50f, 0.30f));
        var doorWood = Mat("MaderaPuerta", new Color(0.38f, 0.23f, 0.13f));

        // ---------- Productos: datos + prefab base + una variante por producto ----------
        var productBase = BuildProductBase(stone);
        var sword = MakeProduct("EspadaCorta", "Espada corta", "Armas", 20, 45, new Vector3(0.75f, 0.06f, 0.14f),
            Mat("ProductoEspada", new Color(0.80f, 0.82f, 0.88f)), productBase);
        var shield = MakeProduct("EscudoMadera", "Escudo de madera", "Armaduras", 12, 25, new Vector3(0.45f, 0.45f, 0.07f),
            Mat("ProductoEscudo", new Color(0.25f, 0.45f, 0.90f)), productBase);
        var arrows = MakeProduct("HazFlechas", "Haz de 10 flechas", "Flechas", 4, 10, new Vector3(0.55f, 0.10f, 0.10f),
            Mat("ProductoFlechas", new Color(0.35f, 0.80f, 0.35f)), productBase);

        // ---------- Clientes: tipos + prefab ----------
        var customerTypes = new[]
        {
            CustomerType("Guerrero", Mat("ClienteGuerrero", new Color(0.80f, 0.25f, 0.20f)), "Armas", "Armaduras"),
            CustomerType("Arquero", Mat("ClienteArquero", new Color(0.25f, 0.65f, 0.30f)), "Flechas"),
            CustomerType("Campesino", Mat("ClienteCampesino", new Color(0.85f, 0.75f, 0.50f))),
        };
        var customerPrefab = BuildCustomerPrefab(customerTypes[2].material);

        // ---------- Muebles repetidos ----------
        var shelfPrefab = BuildShelfPrefab(wood);
        var cratePrefab = BuildCratePrefab(crateWood);
        AssetDatabase.SaveAssets();

        // ---------- Iluminación ----------
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.65f, 0.75f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.47f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.22f);

        var lighting = Group("Iluminacion", null);
        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.transform.SetParent(lighting, false);
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.80f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        var lamp = new GameObject("Lampara").AddComponent<Light>();
        lamp.transform.SetParent(lighting, false);
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.80f, 0.55f);
        lamp.intensity = 3f;
        lamp.range = 9f;
        lamp.transform.position = new Vector3(0f, 2.7f, 0f);

        // ---------- Entorno estático: suelo, piso y paredes (habitación de 10 x 8 m) ----------
        var env = Group("Entorno", null);
        Box("Pasto", env, new Vector3(0f, -0.1f, -4f), new Vector3(30f, 0.2f, 30f), grass);
        Box("Piso", env, new Vector3(0f, -0.04f, 0f), new Vector3(10f, 0.1f, 8f), floor);
        Box("ParedNorte", env, new Vector3(0f, 1.5f, 4.1f), new Vector3(10.4f, 3f, 0.2f), stone);
        Box("ParedOeste", env, new Vector3(-5.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), stone);
        Box("ParedEste", env, new Vector3(5.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 8f), stone);
        Box("ParedSurIzq", env, new Vector3(-2.95f, 1.5f, -4.1f), new Vector3(4.5f, 3f, 0.2f), stone);
        Box("ParedSurDer", env, new Vector3(2.95f, 1.5f, -4.1f), new Vector3(4.5f, 3f, 0.2f), stone);
        Box("Dintel", env, new Vector3(0f, 2.6f, -4.1f), new Vector3(1.4f, 0.8f, 0.2f), stone);
        MarkStatic(env.gameObject);

        // ---------- Tienda ----------
        var shopRoot = Group("Tienda", null);

        // Puerta: bisagra a la izquierda, abre hacia afuera.
        var doorRoot = Group("Puerta", shopRoot);
        doorRoot.position = new Vector3(0f, 0f, -4.1f);
        var hinge = Group("Bisagra", doorRoot);
        hinge.localPosition = new Vector3(-0.7f, 0f, 0f);
        Box("Hoja", hinge, new Vector3(0.69f, 1.1f, 0f), new Vector3(1.36f, 2.18f, 0.08f), doorWood);
        var door = doorRoot.gameObject.AddComponent<ShopDoor>();
        door.hinge = hinge;
        // Cartel en la pared, a la derecha de la puerta vista desde adentro: verde abierto, rojo cerrado.
        door.signOpen = Mat("CartelAbierto", new Color(0.30f, 0.80f, 0.35f));
        door.signClosed = Mat("CartelCerrado", new Color(0.85f, 0.25f, 0.20f));
        door.sign = Box("Cartel", doorRoot, new Vector3(-1.1f, 1.6f, 0.13f), new Vector3(0.45f, 0.32f, 0.04f),
            door.signClosed).GetComponent<Renderer>();

        // Muebles: dos estantes (prefab, el frente mira al pasillo) y el mostrador.
        var furniture = Group("Muebles", shopRoot);
        var westShelf = Place(shelfPrefab, furniture, "EstanteOeste", new Vector3(-4.7f, 0f, 0f), 90f);
        var eastShelf = Place(shelfPrefab, furniture, "EstanteEste", new Vector3(4.7f, 0f, 0f), -90f);
        var counter = Group("Mostrador", furniture);
        Box("Base", counter, new Vector3(0f, 0.5f, 1.9f), new Vector3(3f, 1f, 0.8f), counterWood);
        Box("Cubierta", counter, new Vector3(0f, 1.025f, 1.9f), new Vector3(3.1f, 0.05f, 0.9f), counterWood);
        MarkStatic(counter.gameObject);

        // Almacén: cajas (prefab) detrás del mostrador, con stock inicial.
        var storage = Group("Almacen", shopRoot);
        var crates = new[]
        {
            PlaceCrate(cratePrefab, storage, sword, 2, new Vector3(-1.2f, 0f, 3.55f)),
            PlaceCrate(cratePrefab, storage, shield, 2, new Vector3(0f, 0f, 3.55f)),
            PlaceCrate(cratePrefab, storage, arrows, 4, new Vector3(1.2f, 0f, 3.55f)),
        };

        // Recorrido de los clientes.
        var points = Group("PuntosClientes", shopRoot);
        var spawn = Point("Aparicion", points, new Vector3(0f, 0f, -9f));
        var doorOutside = Point("PuertaAfuera", points, new Vector3(0f, 0f, -5.2f));
        var doorInside = Point("PuertaAdentro", points, new Vector3(0f, 0f, -3.2f));
        var counterFront = Point("FrenteMostrador", points, new Vector3(0f, 0f, 1.0f));

        // Productos: inventario inicial en los estantes.
        var productsRoot = Group("Productos", shopRoot);
        var westBoards = westShelf.GetComponentsInChildren<ShelfSurface>();
        var eastBoards = eastShelf.GetComponentsInChildren<ShelfSurface>();
        Stock(sword, Lowest(westBoards), productsRoot, -4.6f, -0.9f, 0.1f);
        Stock(shield, Highest(westBoards), productsRoot, -4.6f, -0.7f, 0f);
        Stock(arrows, Lowest(eastBoards), productsRoot, 4.6f, -0.9f, -0.2f, 0.5f);

        // Los clientes aparecen aquí durante el juego.
        var customersRoot = Group("Clientes", null);

        // ---------- Jugador: detrás del mostrador, mirando a la puerta ----------
        var player = new GameObject("Jugador");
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
        var hold = Group("PuntoSostener", camGo.transform);
        hold.localPosition = new Vector3(0.3f, -0.25f, 0.6f);
        player.AddComponent<FirstPersonController>().cameraPivot = camGo.transform;
        var interactor = player.AddComponent<PlayerInteractor>();
        interactor.cam = cam;
        interactor.holdPoint = hold;

        // ---------- Sistemas: gestor de la tienda + interfaz ----------
        var systems = Group("Sistemas", null);
        var managerGo = new GameObject("GestorTienda");
        managerGo.transform.SetParent(systems, false);
        var shop = managerGo.AddComponent<ShopManager>();
        shop.catalog = new[] { sword, shield, arrows };
        shop.crates = crates;
        shop.customerPrefab = customerPrefab;
        shop.customerTypes = customerTypes;
        shop.door = door;
        shop.spawnPoint = spawn;
        shop.doorOutside = doorOutside;
        shop.doorInside = doorInside;
        shop.counterFront = counterFront;
        shop.productsRoot = productsRoot;
        shop.customersRoot = customersRoot;
        var hud = managerGo.AddComponent<ShopHUD>();
        hud.interactor = interactor;
        hud.cam = cam;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return $"Escena guardada en {ScenePath} con {scene.rootCount} objetos raíz";
    }

    // ---------- Carpetas ----------

    static void Organize()
    {
        foreach (var folder in new[] { "Art", "Data", "Prefabs", "Scenes" }) EnsureFolder(Root, folder);
        // Carpetas de la primera versión: se mueven (Unity conserva las referencias).
        Move(Root + "/Materials", MaterialsDir);
        Move(Root + "/Products", ProductDataDir);
        EnsureFolder(Root + "/Art", "Materials");
        EnsureFolder(Root + "/Data", "Products");
        EnsureFolder(Root + "/Data", "Customers");
        EnsureFolder(Root + "/Prefabs", "Products");
        EnsureFolder(Root + "/Prefabs", "Characters");
        EnsureFolder(Root + "/Prefabs", "Shop");
        // Material único de clientes de la primera versión (ahora cada tipo tiene el suyo).
        AssetDatabase.DeleteAsset(MaterialsDir + "/Cliente.mat");
    }

    static void Move(string from, string to)
    {
        if (!AssetDatabase.IsValidFolder(from) || AssetDatabase.IsValidFolder(to)) return;
        string error = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(error)) throw new System.Exception(error);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }

    // ---------- Prefabs ----------

    static Product BuildProductBase(Material mat)
    {
        var root = new GameObject("Producto");
        root.AddComponent<Rigidbody>().isKinematic = true;
        root.AddComponent<BoxCollider>();
        var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
        model.name = "Modelo";
        Object.DestroyImmediate(model.GetComponent<Collider>());
        model.transform.SetParent(root.transform, false);
        model.GetComponent<MeshRenderer>().sharedMaterial = mat;
        root.AddComponent<Product>().model = model.GetComponent<MeshRenderer>();
        return SavePrefab(root, ProductPrefabDir + "/Producto.prefab").GetComponent<Product>();
    }

    /// <summary>Crea o actualiza el ProductData y su variante del prefab base.</summary>
    static ProductData MakeProduct(string file, string displayName, string category, int cost, int value,
        Vector3 size, Material mat, Product basePrefab)
    {
        string dataPath = $"{ProductDataDir}/{file}.asset";
        var data = AssetDatabase.LoadAssetAtPath<ProductData>(dataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ProductData>();
            AssetDatabase.CreateAsset(data, dataPath);
        }
        data.displayName = displayName;
        data.category = category;
        data.cost = cost;
        data.marketValue = value;
        data.size = size;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab.gameObject);
        var product = instance.GetComponent<Product>();
        product.data = data;
        Record(product);
        var box = instance.GetComponent<BoxCollider>();
        box.size = size;
        Record(box);
        product.model.transform.localScale = size;
        Record(product.model.transform);
        product.model.sharedMaterial = mat;
        Record(product.model);
        data.prefab = SavePrefab(instance, $"{ProductPrefabDir}/{file}.prefab").GetComponent<Product>();

        EditorUtility.SetDirty(data);
        return data;
    }

    static Customer BuildCustomerPrefab(Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Cliente";
        go.transform.localScale = new Vector3(0.6f, Customer.HalfHeight, 0.6f);
        go.GetComponent<Collider>().isTrigger = true; // atraviesa al jugador sin empujarlo
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.AddComponent<Rigidbody>().isKinematic = true;
        var customer = go.AddComponent<Customer>();
        var so = new SerializedObject(customer);
        so.FindProperty("body").objectReferenceValue = go.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return SavePrefab(go, CharacterPrefabDir + "/Cliente.prefab").GetComponent<Customer>();
    }

    /// <summary>Estante de 3 m con 2 tablas. El frente (eje Z) mira al pasillo.</summary>
    static GameObject BuildShelfPrefab(Material mat)
    {
        var root = new GameObject("Estante").transform;
        Box("Zocalo", root, new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 0.6f), mat);
        Box("PosteA", root, new Vector3(-1.55f, 0.8f, 0f), new Vector3(0.1f, 1.6f, 0.6f), mat);
        Box("PosteB", root, new Vector3(1.55f, 0.8f, 0f), new Vector3(0.1f, 1.6f, 0.6f), mat);
        Box("TablaBaja", root, new Vector3(0f, 0.45f, 0f), new Vector3(3f, 0.06f, 0.6f), mat).AddComponent<ShelfSurface>();
        Box("TablaAlta", root, new Vector3(0f, 1.05f, 0f), new Vector3(3f, 0.06f, 0.6f), mat).AddComponent<ShelfSurface>();
        MarkStatic(root.gameObject);
        return SavePrefab(root.gameObject, ShopPrefabDir + "/Estante.prefab");
    }

    static GameObject BuildCratePrefab(Material mat)
    {
        var root = new GameObject("Caja");
        Box("Caja", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 0.6f), mat);
        var sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sample.name = "Muestra";
        Object.DestroyImmediate(sample.GetComponent<Collider>());
        sample.transform.SetParent(root.transform, false);
        sample.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        sample.transform.localScale = Vector3.one * 0.2f;
        root.AddComponent<ProductCrate>().sample = sample.transform;
        return SavePrefab(root, ShopPrefabDir + "/Caja.prefab");
    }

    static GameObject SavePrefab(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- Datos ----------

    static CustomerTypeData CustomerType(string displayName, Material mat, params string[] categories)
    {
        string path = $"{CustomerDataDir}/{displayName}.asset";
        var type = AssetDatabase.LoadAssetAtPath<CustomerTypeData>(path);
        if (type == null)
        {
            type = ScriptableObject.CreateInstance<CustomerTypeData>();
            AssetDatabase.CreateAsset(type, path);
        }
        type.displayName = displayName;
        type.material = mat;
        type.wantedCategories = categories;
        EditorUtility.SetDirty(type);
        return type;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"{MaterialsDir}/{name}.mat";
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

    // ---------- Escena ----------

    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 position, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Record(go.transform);
        return go;
    }

    static ProductCrate PlaceCrate(GameObject prefab, Transform parent, ProductData data, int stock, Vector3 position)
    {
        var go = Place(prefab, parent, "Caja_" + data.name, position, 0f);
        var crate = go.GetComponent<ProductCrate>();
        crate.data = data;
        crate.stock = stock;
        crate.RefreshSample();
        Record(crate);
        Record(crate.sample);
        Record(crate.sample.gameObject);
        Record(crate.sample.GetComponent<MeshFilter>());
        Record(crate.sample.GetComponent<MeshRenderer>());
        return crate;
    }

    static void Stock(ProductData data, ShelfSurface shelf, Transform parent, float x, params float[] zs)
    {
        float top = shelf.transform.position.y + 0.03f;
        var rotation = shelf.ProductRotation();
        foreach (float z in zs)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(data.prefab.gameObject, parent);
            go.name = data.displayName;
            go.transform.SetPositionAndRotation(new Vector3(x, top + data.size.y * 0.5f + 0.002f, z), rotation);
            Record(go.transform);
        }
    }

    static ShelfSurface Lowest(ShelfSurface[] boards) =>
        boards[0].transform.position.y < boards[1].transform.position.y ? boards[0] : boards[1];

    static ShelfSurface Highest(ShelfSurface[] boards) =>
        boards[0].transform.position.y < boards[1].transform.position.y ? boards[1] : boards[0];

    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Transform Point(string name, Transform parent, Vector3 position)
    {
        var t = Group(name, parent);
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

    /// <summary>Objetos que nunca se mueven: Unity los agrupa en menos llamadas de dibujo.</summary>
    static void MarkStatic(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    static void Record(Object target) => PrefabUtility.RecordPrefabInstancePropertyModifications(target);
}
