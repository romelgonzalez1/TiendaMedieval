using System.Collections.Generic;
using UnityEngine;

namespace TiendaMedieval
{
    public enum CustomerMood { None, Happy, Doubt, Angry, WalkedAway, NoStock }

    /// <summary>
    /// Cliente simple (cápsula): entra, elige un producto, decide según el precio, paga y sale.
    /// Se crea desde el prefab Cliente; su collider es trigger para atravesar al jugador sin empujarlo.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        // Cada cliente tiene su propio límite justo (precio / valor de mercado) dentro de este rango.
        public const float MinFairLimit = 1.05f; // hasta aquí compran todos
        public const float MaxFairLimit = 1.35f; // por encima de esto nadie compra sin dudar
        public const float DoubtMargin = 0.30f;  // sobre su límite justo: duda; más allá: se queja

        public const float HalfHeight = 0.85f;
        const float WalkSpeed = 1.6f;

        enum State { Entering, Browsing, Deciding, Doubting, Queueing, Paying, Leaving }

        [SerializeField] Renderer body;

        public CustomerTypeData Type { get; private set; }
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
        float fairLimit;

        public void Init(ShopManager owner, CustomerTypeData type)
        {
            shop = owner;
            Type = type;
            fairLimit = Random.Range(MinFairLimit, MaxFairLimit);
            name = "Cliente (" + type.displayName + ")";
            if (body != null && type.material != null) body.sharedMaterial = type.material;
            state = State.Entering;
            SetPath(shop.doorOutside.position, shop.doorInside.position);
        }

        void Update()
        {
            if (shop == null) return; // Sin Init (por ejemplo, un prefab puesto a mano en la escena).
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
                shop.RegisterNoStock(Type);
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

            float doubtLimit = fairLimit + DoubtMargin;

            if (ratio <= fairLimit)
            {
                Say("$", new Color(0.4f, 0.9f, 0.4f));
                shop.RegisterMood(alreadyDoubted ? CustomerMood.Doubt : CustomerMood.Happy);
                Buy(price);
            }
            else if (ratio <= doubtLimit && !alreadyDoubted)
            {
                Say("?", new Color(1f, 0.85f, 0.3f), 1.6f);
                state = State.Doubting;
                timer = 1.6f;
            }
            else if (ratio <= doubtLimit)
            {
                // En la zona de duda: cuanto más caro, menos probable que compre.
                float chance = Mathf.Lerp(0.7f, 0.2f, (ratio - fairLimit) / DoubtMargin);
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
                    shop.RegisterRejection(target.data);
                    ReleaseTarget();
                    Leave();
                }
            }
            else
            {
                Say("!!", new Color(1f, 0.3f, 0.25f));
                shop.RegisterMood(CustomerMood.Angry);
                shop.RegisterRejection(target.data);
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
        }
    }
}
