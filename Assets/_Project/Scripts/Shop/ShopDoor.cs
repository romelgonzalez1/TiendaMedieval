using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>
    /// Puerta de la tienda con su cartel de abierto/cerrado.
    /// E sobre la puerta o el cartel: abre la tienda en la mañana; durante el día, el cartel la cierra antes.
    /// </summary>
    public class ShopDoor : MonoBehaviour
    {
        public Transform hinge;
        [Tooltip("Ángulo abierta. Positivo = abre hacia afuera.")]
        public float openAngle = 100f;
        public float speed = 180f;

        [Header("Cartel")]
        public Renderer sign;
        public Material signOpen;
        public Material signClosed;

        bool isOpen;
        float angle;

        public bool IsOpen => isOpen;

        void Start() => UpdateSign();

        public void SetOpen(bool open)
        {
            isOpen = open;
            UpdateSign();
        }

        void UpdateSign()
        {
            if (sign == null) return;
            var mat = isOpen ? signOpen : signClosed;
            if (mat != null) sign.sharedMaterial = mat;
        }

        void Update()
        {
            if (hinge == null) return;
            angle = Mathf.MoveTowards(angle, isOpen ? openAngle : 0f, speed * Time.deltaTime);
            hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
