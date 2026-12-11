using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TiendaMedieval
{
    public enum DayPhase { Morning, Open, Closing, Summary }

    /// <summary>Resultados de un día para el resumen de la noche.</summary>
    public class DayStats
    {
        public int sales, revenue, spent;
        public int happy, doubtful, angry, walkedAway, noStock;
        public readonly Dictionary<ProductData, int> soldByProduct = new Dictionary<ProductData, int>();
        public int Profit => revenue - spent;
    }

    /// <summary>Monedas, precios, el ciclo del día y la llegada de clientes.</summary>
    [AutoStaticsCleanup]
    public partial class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        [Header("Economía")]
        public int startingCoins = 100;
        public ProductData[] catalog;

        [Header("Día")]
        [Tooltip("Duración del día con la tienda abierta, en segundos.")]
        public float dayLengthSeconds = 300f;
        [Tooltip("Segundos entre clientes (mínimo y máximo).")]
        public Vector2 customerInterval = new Vector2(10f, 20f);
        public int maxCustomers = 4;

        [Header("Referencias de la escena")]
        public ShopDoor door;
        public Transform spawnPoint;
        public Transform doorOutside;
        public Transform doorInside;
        [Tooltip("Donde se para el primer cliente de la fila. Su eje Z apunta al mostrador.")]
        public Transform counterFront;
        public Material customerMaterial;

        public int Coins { get; private set; }
        public int Day { get; private set; } = 1;
        public DayPhase Phase { get; private set; } = DayPhase.Morning;
        public float TimeLeft { get; private set; }
        public DayStats Stats { get; private set; } = new DayStats();
        public DayStats LastDay { get; private set; }
        public string Toast { get; private set; }
        public float ToastTime { get; private set; }

        readonly Dictionary<ProductData, int> prices = new Dictionary<ProductData, int>();
        readonly List<Customer> customers = new List<Customer>();
        readonly List<Customer> queue = new List<Customer>();
        float nextSpawn;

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
                    nextSpawn -= Time.deltaTime;
                    if (nextSpawn <= 0f && customers.Count < maxCustomers)
                    {
                        SpawnCustomer();
                        nextSpawn = Random.Range(customerInterval.x, customerInterval.y);
                    }
                    if (TimeLeft <= 0f)
                    {
                        TimeLeft = 0f;
                        Phase = DayPhase.Closing;
                        Notify("¡Hora de cerrar! Atiende a los últimos clientes");
                    }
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
            Phase = DayPhase.Open;
            TimeLeft = dayLengthSeconds;
            nextSpawn = 2f;
            if (door != null) door.SetOpen(true);
            Notify("¡Tienda abierta!");
        }

        public void StartNextDay()
        {
            if (Phase != DayPhase.Summary) return;
            Day++;
            Stats = new DayStats();
            Phase = DayPhase.Morning;
        }

        // ---------- Dinero y precios ----------

        public int GetPrice(ProductData product) =>
            prices.TryGetValue(product, out int price) ? price : product.marketValue;

        public void ChangePrice(ProductData product, int delta) =>
            prices[product] = Mathf.Clamp(GetPrice(product) + delta, 1, 999);

        public bool TrySpend(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            Stats.spent += amount;
            return true;
        }

        public void Refund(int amount)
        {
            Coins += amount;
            Stats.spent -= amount;
        }

        public void RegisterSale(ProductData product, int price)
        {
            Coins += price;
            Stats.sales++;
            Stats.revenue += price;
            Stats.soldByProduct.TryGetValue(product, out int sold);
            Stats.soldByProduct[product] = sold + 1;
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
            var type = Customer.Types[Random.Range(0, Customer.Types.Length)];
            customers.Add(Customer.Spawn(this, type));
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
