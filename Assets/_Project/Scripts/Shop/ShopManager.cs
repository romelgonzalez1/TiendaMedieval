using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TiendaMedieval
{
    public enum DayPhase { Morning, Open, Closing, Summary }

    /// <summary>Resultados de un día para el resumen de la noche.</summary>
    public class DayStats
    {
        public int sales, revenue, costOfSold, orderCost;
        public int happy, doubtful, angry, walkedAway, noStock;
        public bool soldOut;
        public readonly Dictionary<ProductData, int> soldByProduct = new Dictionary<ProductData, int>();
        /// <summary>No compraron por el precio (se fueron con "..." o "!!").</summary>
        public readonly Dictionary<ProductData, int> rejectedByProduct = new Dictionary<ProductData, int>();
        /// <summary>Buscaron algo y no había en los estantes.</summary>
        public readonly Dictionary<CustomerTypeData, int> noStockByType = new Dictionary<CustomerTypeData, int>();
        /// <summary>Lo que ganaste con lo vendido: ingresos menos lo que te costó esa mercancía.</summary>
        public int Profit => revenue - costOfSold;
    }

    /// <summary>Monedas, precios, inventario, pedidos, el ciclo del día y la llegada de clientes.</summary>
    [AutoStaticsCleanup]
    public partial class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        [Header("Economía")]
        public int startingCoins = 100;
        public ProductData[] catalog;
        public ProductCrate[] crates;

        [Header("Clientes")]
        public Customer customerPrefab;
        public CustomerTypeData[] customerTypes;
        [Tooltip("Segundos entre clientes (mínimo y máximo).")]
        public Vector2 customerInterval = new Vector2(5f, 10f);
        public int maxCustomers = 4;

        [Header("Día")]
        [Tooltip("Duración del día con la tienda abierta, en segundos.")]
        public float dayLengthSeconds = 300f;

        [Header("Referencias de la escena")]
        public ShopDoor door;
        public Transform spawnPoint;
        public Transform doorOutside;
        public Transform doorInside;
        [Tooltip("Donde se para el primer cliente de la fila. Su eje Z apunta al mostrador.")]
        public Transform counterFront;
        [Tooltip("Carpeta de la escena donde quedan los productos sueltos y colocados.")]
        public Transform productsRoot;
        [Tooltip("Carpeta de la escena donde aparecen los clientes.")]
        public Transform customersRoot;

        public int Coins { get; private set; }
        public int Day { get; private set; } = 1;
        public DayPhase Phase { get; private set; } = DayPhase.Morning;
        public float TimeLeft { get; private set; }
        public DayStats Stats { get; private set; } = new DayStats();
        public DayStats LastDay { get; private set; }
        public string Toast { get; private set; }
        public float ToastTime { get; private set; }

        readonly Dictionary<ProductData, int> prices = new Dictionary<ProductData, int>();
        readonly Dictionary<ProductData, int> order = new Dictionary<ProductData, int>();
        readonly List<Customer> customers = new List<Customer>();
        readonly List<Customer> queue = new List<Customer>();
        float nextSpawn;
        float nextStockCheck;
        readonly List<CustomerTypeData> wantingTypes = new List<CustomerTypeData>();

        public IReadOnlyList<Customer> Customers => customers;

        void Awake()
        {
            Instance = this;
            Coins = startingCoins;
            foreach (var product in catalog)
                if (product != null) prices[product] = product.marketValue;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (ToastTime > 0f) ToastTime -= Time.deltaTime;

            switch (Phase)
            {
                case DayPhase.Open:
                    TimeLeft -= Time.deltaTime;
                    // Con la tienda vacía de clientes, el siguiente llega el doble de rápido.
                    nextSpawn -= customers.Count == 0 ? Time.deltaTime * 2f : Time.deltaTime;
                    if (nextSpawn <= 0f && customers.Count < maxCustomers)
                    {
                        SpawnCustomer();
                        nextSpawn = Random.Range(customerInterval.x, customerInterval.y);
                    }

                    nextStockCheck -= Time.deltaTime;
                    if (nextStockCheck <= 0f)
                    {
                        nextStockCheck = 0.5f;
                        if (TotalMerchandise() == 0)
                        {
                            // El último producto puede ir en manos de un cliente que aún no paga.
                            bool onFloor = HasProductsOnFloor();
                            Stats.soldOut = !onFloor && (Stats.sales > 0 || queue.Count > 0);
                            StartClosing(Stats.soldOut
                                ? "¡Vendiste todo! Cerrando la tienda"
                                : onFloor
                                    ? "Solo queda mercancía en el suelo: mañana estará en sus cajas"
                                    : "No tienes nada que vender: haz un pedido esta noche");
                            break;
                        }
                    }

                    if (TimeLeft <= 0f) StartClosing("¡Hora de cerrar! Atiende a los últimos clientes");
                    break;

                case DayPhase.Closing:
                    if (customers.Count == 0)
                    {
                        Phase = DayPhase.Summary;
                        LastDay = Stats;
                        if (door != null) door.SetOpen(false);
                    }
                    break;
            }
        }

        // ---------- Día ----------

        public void OpenShop()
        {
            if (Phase != DayPhase.Morning) return;
            if (TotalMerchandise() == 0) ReturnLooseProducts(); // no abrir con todo en el suelo
            Phase = DayPhase.Open;
            TimeLeft = dayLengthSeconds;
            nextSpawn = 1f;
            nextStockCheck = 0f;
            if (door != null) door.SetOpen(true);
            Notify("¡Tienda abierta! El cartel junto a la puerta la cierra antes");
        }

        public void CloseEarly()
        {
            if (Phase == DayPhase.Open) StartClosing("Cerraste la tienda temprano");
        }

        void StartClosing(string message)
        {
            TimeLeft = Mathf.Max(TimeLeft, 0f);
            Phase = DayPhase.Closing;
            Notify(message);
        }

        /// <summary>Paga el pedido de esta noche, lo deja en las cajas y empieza el día siguiente.</summary>
        public void ConfirmOrderAndStartNextDay()
        {
            if (Phase != DayPhase.Summary) return;

            int total = OrderTotal();
            Coins -= total;
            foreach (var pair in order)
            {
                var crate = CrateFor(pair.Key);
                if (crate != null && pair.Value > 0) crate.Deliver(pair.Value);
            }
            order.Clear();
            ReturnLooseProducts();

            Day++;
            Stats = new DayStats { orderCost = total };
            Phase = DayPhase.Morning;
            if (total > 0) Notify($"Llegó tu pedido ({total} monedas)");
            GiveHelpIfBroke();
        }

        /// <summary>Nunca hay derrota: sin mercancía ni monedas, un vecino te ayuda a empezar.</summary>
        void GiveHelpIfBroke()
        {
            if (TotalMerchandise() > 0) return;
            ProductData cheapest = null;
            foreach (var product in catalog)
                if (product != null && (cheapest == null || product.cost < cheapest.cost)) cheapest = product;
            if (cheapest == null || Coins >= cheapest.cost * 3) return;

            var crate = CrateFor(cheapest);
            if (crate == null) return;
            crate.Deliver(3);
            Notify($"Un vecino te regaló 3 {cheapest.displayName}. ¡Ánimo!");
        }

        // ---------- Precios ----------

        public int GetPrice(ProductData product) =>
            prices.TryGetValue(product, out int price) ? price : product.marketValue;

        public void ChangePrice(ProductData product, int delta) =>
            prices[product] = Mathf.Clamp(GetPrice(product) + delta, 1, 999);

        // ---------- Pedido de la noche ----------

        public int GetOrder(ProductData product) => order.TryGetValue(product, out int amount) ? amount : 0;

        public int OrderTotal()
        {
            int total = 0;
            foreach (var pair in order) total += pair.Key.cost * pair.Value;
            return total;
        }

        public bool CanAddToOrder(ProductData product) => OrderTotal() + product.cost <= Coins;

        public void ChangeOrder(ProductData product, int delta)
        {
            if (Phase != DayPhase.Summary) return;
            int amount = GetOrder(product);
            if (delta > 0 && !CanAddToOrder(product)) return;
            order[product] = Mathf.Max(0, amount + delta);
        }

        // ---------- Inventario ----------

        public ProductCrate CrateFor(ProductData product)
        {
            foreach (var crate in crates)
                if (crate != null && crate.data == product) return crate;
            return null;
        }

        public int CountInCrates(ProductData product)
        {
            int count = 0;
            foreach (var crate in crates)
                if (crate != null && crate.data == product) count += crate.stock;
            return count;
        }

        public int CountOnShelves(ProductData product)
        {
            int count = 0;
            foreach (var p in Product.All)
                if (p.data == product && p.Shelf != null && !p.IsTaken) count++;
            return count;
        }

        /// <summary>Todo lo que aún puedes vender: cajas, estantes, tu mano y lo que está cayendo (el suelo no cuenta).</summary>
        public int TotalMerchandise()
        {
            int count = 0;
            foreach (var crate in crates)
                if (crate != null) count += crate.stock;
            foreach (var p in Product.All)
                if (!p.IsTaken && (!p.IsLoose || p.IsSettling)) count++;
            return count;
        }

        /// <summary>Cajas más todos los productos de ese tipo que nadie se llevó (estantes, mano y suelo).</summary>
        public int CountTotal(ProductData product)
        {
            int count = CountInCrates(product);
            foreach (var p in Product.All)
                if (p.data == product && !p.IsTaken) count++;
            return count;
        }

        bool HasProductsOnFloor()
        {
            foreach (var p in Product.All)
                if (p.IsLoose) return true;
            return false;
        }

        /// <summary>Recoge lo que quedó en el suelo y lo devuelve a sus cajas, para que nada se pierda.</summary>
        void ReturnLooseProducts()
        {
            // De atrás hacia adelante: devolver un producto lo saca de Product.All al momento.
            for (int i = Product.All.Count - 1; i >= 0; i--)
            {
                var p = Product.All[i];
                if (!p.IsLoose) continue;
                var crate = CrateFor(p.data);
                if (crate != null) crate.Return(p);
            }
        }

        // ---------- Ventas ----------

        public void RegisterSale(ProductData product, int price)
        {
            Coins += price;
            Stats.sales++;
            Stats.revenue += price;
            Stats.costOfSold += product.cost;
            Stats.soldByProduct.TryGetValue(product, out int sold);
            Stats.soldByProduct[product] = sold + 1;
        }

        /// <summary>Un cliente no compró por el precio.</summary>
        public void RegisterRejection(ProductData product)
        {
            Stats.rejectedByProduct.TryGetValue(product, out int count);
            Stats.rejectedByProduct[product] = count + 1;
        }

        /// <summary>Un cliente buscó algo y no había en los estantes.</summary>
        public void RegisterNoStock(CustomerTypeData type)
        {
            Stats.noStock++;
            Stats.noStockByType.TryGetValue(type, out int count);
            Stats.noStockByType[type] = count + 1;

            string cats = type.wantedCategories != null && type.wantedCategories.Length > 0
                ? string.Join(", ", type.wantedCategories)
                : "algo";

            bool inCrates = false;
            foreach (var crate in crates)
                if (crate != null && crate.stock > 0 && crate.data != null && type.Wants(crate.data))
                {
                    inCrates = true;
                    break;
                }

            Notify(inCrates
                ? $"Un {type.displayName} buscaba {cats} y el estante está vacío: ¡repón!"
                : $"Un {type.displayName} buscaba {cats}: pídelo esta noche");
        }

        public void RegisterMood(CustomerMood mood)
        {
            switch (mood)
            {
                case CustomerMood.Happy: Stats.happy++; break;
                case CustomerMood.Doubt: Stats.doubtful++; break;
                case CustomerMood.Angry: Stats.angry++; break;
                case CustomerMood.WalkedAway: Stats.walkedAway++; break;
                case CustomerMood.NoStock: Stats.noStock++; break;
            }
        }

        public void Notify(string message)
        {
            Toast = message;
            ToastTime = 2.5f;
        }

        // ---------- Clientes ----------

        void SpawnCustomer()
        {
            if (customerPrefab == null || customerTypes == null || customerTypes.Length == 0) return;
            // 75%: un tipo que quiere algo que está en venta; si no, cualquiera (habrá clientes "X").
            CustomerTypeData type = null;
            if (Random.value < 0.75f)
            {
                wantingTypes.Clear();
                foreach (var candidate in customerTypes)
                {
                    if (candidate == null) continue;
                    foreach (var p in Product.All)
                        if (p.IsForSale && candidate.Wants(p.data))
                        {
                            wantingTypes.Add(candidate);
                            break;
                        }
                }
                if (wantingTypes.Count > 0) type = wantingTypes[Random.Range(0, wantingTypes.Count)];
            }
            if (type == null) type = customerTypes[Random.Range(0, customerTypes.Length)];
            var position = spawnPoint.position + Vector3.up * Customer.HalfHeight;
            var customer = Instantiate(customerPrefab, position, Quaternion.identity, customersRoot);
            customer.Init(this, type);
            customers.Add(customer);
        }

        public void Unregister(Customer customer)
        {
            customers.Remove(customer);
            queue.Remove(customer);
        }

        public void JoinQueue(Customer customer)
        {
            if (!queue.Contains(customer)) queue.Add(customer);
        }

        public void LeaveQueue(Customer customer) => queue.Remove(customer);

        public int QueueIndex(Customer customer) => queue.IndexOf(customer);

        public Vector3 QueuePosition(int index) =>
            counterFront.position - counterFront.forward * (Mathf.Max(0, index) * 0.9f);
    }
}
