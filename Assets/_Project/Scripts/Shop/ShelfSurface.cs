using UnityEngine;

namespace TiendaMedieval
{
    /// <summary>Tabla de un estante donde se pueden colocar productos para la venta.</summary>
    [RequireComponent(typeof(Collider))]
    public class ShelfSurface : MonoBehaviour
    {
        [Tooltip("Dirección (en el mundo) hacia el pasillo, donde se paran los clientes.")]
        public Vector3 customerSide = Vector3.forward;

        Vector3 Side
        {
            get
            {
                var n = customerSide;
                n.y = 0f;
                return n.sqrMagnitude > 0f ? n.normalized : Vector3.forward;
            }
        }

        /// <summary>Rotación de un producto en este estante: su largo (eje X) a lo largo del estante.</summary>
        public Quaternion ProductRotation() => Quaternion.LookRotation(-Side, Vector3.up);

        /// <summary>Punto del suelo frente al estante donde se para un cliente para mirar un producto.</summary>
        public Vector3 CustomerStandPoint(Vector3 productPosition)
        {
            var n = Side;
            var bounds = GetComponent<Collider>().bounds;
            float extent = Mathf.Abs(n.x) * bounds.extents.x + Mathf.Abs(n.z) * bounds.extents.z;
            float frontEdge = Vector3.Dot(bounds.center, n) + extent;
            var point = productPosition + n * (frontEdge - Vector3.Dot(productPosition, n) + 0.6f);
            point.y = 0f;
            return point;
        }
    }
}
