using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TiendaMedieval
{
    public enum CustomerMood { None, Happy, Doubt, Angry, WalkedAway, NoStock }

    public class CustomerType
    {
        public readonly string name;
        public readonly Color color;
        readonly string[] wantedCategories;

        public CustomerType(string name, Color color, params string[] wantedCategories)
        {
            this.name = name;
            this.color = color;
            this.wantedCategories = wantedCategories;
        }

        /// <summary>Sin categorías = le sirve cualquier producto.</summary>
        public bool Wants(ProductData product) =>
            wantedCategories.Length == 0 || System.Array.IndexOf(wantedCategories, product.category) >= 0;
    }

    /// <summary>Cliente simple (cápsula): entra, elige un producto, decide según el precio, paga y sale.</summary>
    [NoAutoStaticsCleanup] // Types son datos fijos: no cambian entre partidas.
    public class Customer : MonoBehaviour
    {
        public static readonly CustomerType[] Types =
        {
            new CustomerType("Guerrero", new Color(0.80f, 0.25f, 0.20f), "Armas", "Armaduras"),
            new CustomerType("Arquero", new Color(0.25f, 0.65f, 0.30f), "Flechas"),
            new CustomerType("Campesino", new Color(0.85f, 0.75f, 0.50f)),
        };

        // Reglas del documento de diseño (precio / valor de mercado).
        public const float FairLimit = 1.2f;   // hasta +20%: compra
        public const float DoubtLimit = 1.5f;  // hasta +50%: duda; más: se queja y se va

        const float HalfHeight = 0.85f;
        const float WalkSpeed = 1.6f;

        enum State { Entering, Browsing, Deciding, Doubting, Queueing, Paying, Leaving }

        public CustomerType Type { get; private set; }
        public string Bubble { get; private set; }
        public Color BubbleColor { get; private set; }
        public float BubbleTime { get; private set; }

        ShopManager shop;
        State state;
        readonly Queue<Vector3> path = new Queue<Vector3>();
        Product target;
        Product carried;
        int agreedPrice;
        float timer;
        Material material;

        public static Customer Spawn(ShopManager shop, CustomerType type)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"Cliente ({type.name})";
            go.transform.position = shop.spawnPoint.position + Vector3.up * HalfHeight;
            go.transform.localScale = new Vector3(0.6f, HalfHeight, 0.6f);
            // Trigger: el cliente atraviesa al jugador en vez de empujarlo.
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;

            var customer = go.AddComponent<Customer>();
            customer.material = new Material(shop.customerMaterial) { color = type.color };
            go.GetComponent<Renderer>().sharedMaterial = customer.material;
            customer.shop = shop;
            customer.Type = type;
            customer.state = State.Entering;
            customer.SetPath(shop.doorOutside.position, shop.doorInside.position);
            return customer;
        }

        void Update()
        {
            if (BubbleTime > 0f) BubbleTime -= Time.deltaTime;
            if (carried != null) carried.transform.position = transform.position + Vector3.up * 1.15f;

            switch (state)
            {
                case State.Entering:
                    if (FollowPath()) ChooseProduct();
                    break;

                case State.Browsing:
                    if (target == null) { Leave(); break; }
                    if (FollowPath()) { state = State.Deciding; timer = 1.2f; }
                    break;

                case State.Deciding:
                case State.Doubting:
                    if (target == null) { Leave(); break; }
                    Face(target.transform.position - transform.position);
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Decide(state == State.Doubting);
                    break;

                case State.Queueing:
                    int index = shop.QueueIndex(this);
                    if (MoveTo(shop.QueuePosition(index)))
                    {
                        Face(shop.counterFront.forward);
                        if (index == 0) { state = State.Paying; timer = 1.5f; }
                    }
                    break;

                case State.Paying:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Pay();
                    break;

                case State.Leaving:
                    if (FollowPath()) Destroy(gameObject);
                    break;
            }
        }

        void ChooseProduct()
        {
            var options = new List<Product>();
            foreach (var product in Product.All)
                if (product.IsForSale && Type.Wants(product.data)) options.Add(product);

            if (options.Count == 0)
            {
                Say("X", new Color(0.75f, 0.75f, 0.75f));
                shop.RegisterMood(CustomerMood.NoStock);
                Leave();
                return;
            }

            target = options[Random.Range(0, options.Count)];
            target.TryReserve(this);
            SetPath(target.Shelf.CustomerStandPoint(target.transform.position));
            state = State.Browsing;
        }

        void Decide(bool alreadyDoubted)
        {
            int price = shop.GetPrice(target.data);
            float ratio = price / (float)target.data.marketValue;

            if (ratio <= FairLimit)
            {
                Say("$", new Color(0.4f, 0.9f, 0.4f));
                shop.RegisterMood(alreadyDoubted ? CustomerMood.Doubt : CustomerMood.Happy);
                Buy(price);
            }
            else if (ratio <= DoubtLimit && !alreadyDoubted)
            {
                Say("?", new Color(1f, 0.85f, 0.3f), 1.6f);
                state = State.Doubting;
                timer = 1.6f;
            }
            else if (ratio <= DoubtLimit)
            {
                // Entre +20% y +50%: cuanto más caro, menos probable que compre.
                float chance = Mathf.Lerp(0.7f, 0.2f, (ratio - FairLimit) / (DoubtLimit - FairLimit));
                if (Random.value < chance)
                {
                    Say("$", new Color(1f, 0.85f, 0.3f));
                    shop.RegisterMood(CustomerMood.Doubt);
                    Buy(price);
                }
                else
                {
                    Say("...", new Color(1f, 0.6f, 0.3f));
                    shop.RegisterMood(CustomerMood.WalkedAway);
                    ReleaseTarget();
                    Leave();
                }
            }
            else
            {
                Say("!!", new Color(1f, 0.3f, 0.25f));
                shop.RegisterMood(CustomerMood.Angry);
                ReleaseTarget();
                Leave();
            }
        }

        void Buy(int price)
        {
            agreedPrice = price;
            carried = target;
            target = null;
            carried.TakeByCustomer();
            shop.JoinQueue(this);
            state = State.Queueing;
        }

        void Pay()
        {
            shop.RegisterSale(carried.data, agreedPrice);
            Say("+" + agreedPrice, new Color(1f, 0.85f, 0.2f));
            Destroy(carried.gameObject);
            carried = null;
            shop.LeaveQueue(this);
            Leave();
        }

        void Leave()
        {
            state = State.Leaving;
            SetPath(shop.doorInside.position, shop.doorOutside.position, shop.spawnPoint.position);
        }

        void ReleaseTarget()
        {
            if (target != null) target.Unreserve(this);
            target = null;
        }

        void Say(string text, Color color, float seconds = 2f)
        {
            Bubble = text;
            BubbleColor = color;
            BubbleTime = seconds;
        }

        // ---------- Movimiento ----------

        void SetPath(params Vector3[] points)
        {
            path.Clear();
            foreach (var p in points) path.Enqueue(new Vector3(p.x, HalfHeight, p.z));
        }

        bool FollowPath()
        {
            if (path.Count > 0 && MoveTo(path.Peek())) path.Dequeue();
            return path.Count == 0;
        }

        bool MoveTo(Vector3 point)
        {
            point.y = HalfHeight;
            var toPoint = point - transform.position;
            if (toPoint.sqrMagnitude < 0.0025f) return true;
            Face(toPoint);
            transform.position = Vector3.MoveTowards(transform.position, point, WalkSpeed * Time.deltaTime);
            return (point - transform.position).sqrMagnitude < 0.0025f;
        }

        void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 360f * Time.deltaTime);
        }

        void OnDestroy()
        {
            ReleaseTarget();
            if (carried != null) Destroy(carried.gameObject);
            if (shop != null) shop.Unregister(this);
            if (material != null) Destroy(material);
        }
    }
}
