using UnityEngine;

namespace ShooterDinosaurios
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class Proyectil : MonoBehaviour
    {
        [Header("Configuracion")]
        public float danio = 25f;
        public float velocidad = 45f;
        public float tiempoDeVida = 4f;
        public bool esDelJugador = true;
        public AudioClip sonidoImpacto;

        private Rigidbody rb;
        private bool impactoProcesado;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Start()
        {
            rb.linearVelocity = transform.forward * velocidad;
            Destroy(gameObject, tiempoDeVida);
        }

        public void Inicializar(float nuevoDanio, float nuevaVelocidad, bool disparadoPorJugador)
        {
            danio = nuevoDanio;
            velocidad = nuevaVelocidad;
            esDelJugador = disparadoPorJugador;

            if (rb != null)
            {
                rb.linearVelocity = transform.forward * velocidad;
            }
        }

        private void OnTriggerEnter(Collider otro)
        {
            if (impactoProcesado)
                return;

            if (otro.isTrigger)
                return;

            if (esDelJugador)
            {
                if (otro.GetComponentInParent<JugadorFPS>() != null)
                    return;

                DinosaurioBase dinosaurio = otro.GetComponentInParent<DinosaurioBase>();
                if (dinosaurio != null)
                {
                    impactoProcesado = true;
                    dinosaurio.RecibirDanio(danio);
                    ReproducirImpacto();
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                if (otro.GetComponentInParent<DinosaurioBase>() != null)
                    return;

                SaludJugador saludJugador = otro.GetComponentInParent<SaludJugador>();
                if (saludJugador != null)
                {
                    impactoProcesado = true;
                    saludJugador.RecibirDanio(danio);
                    ReproducirImpacto();
                    Destroy(gameObject);
                    return;
                }
            }

            impactoProcesado = true;
            ReproducirImpacto();
            Destroy(gameObject);
        }

        private void ReproducirImpacto()
        {
            if (sonidoImpacto != null)
            {
                AudioSource.PlayClipAtPoint(sonidoImpacto, transform.position, 0.55f);
            }
        }
    }
}
