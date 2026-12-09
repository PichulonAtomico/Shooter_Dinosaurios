using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ShooterDinosaurios
{
    public enum EstadoEnemigo
    {
        Patrullar,
        Perseguir,
        Atacar,
        Muerto
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class DinosaurioBase : MonoBehaviour
    {
        [Header("Identidad y Estadisticas")]
        public string nombreDinosaurio = "Dinosaurio";
        public float vidaMaxima = 80f;
        public float velocidadPatrulla = 3.5f;
        public float velocidadPersecucion = 6f;
        public float rangoDeteccion = 26f;
        public float rangoAudicion = 8f;
        public float rangoAtaque = 3f;
        public float danioAtaque = 15f;
        public float tiempoEntreAtaques = 1.4f;
        public float alturaOjos = 1.3f;
        public int puntosAlMorir = 100;
        public bool esJefeFinal = false;

        [Header("Arreglos: Patrulla, Drops y Sonidos")]
        public Transform[] puntosPatrulla;
        public GameObject[] prefabsDrop;
        [Range(0f, 1f)]
        public float probabilidadDrop = 0.85f;
        public int cantidadDropsAlMorir = 1;
        public AudioClip[] sonidosAtaque;
        public AudioClip sonidoMuerte;

        [Header("Referencias Visuales y Audio")]
        public Animator animatorDinosaurio;
        public AudioSource audioDinosaurio;

        public EstadoEnemigo EstadoActual { get; protected set; } = EstadoEnemigo.Patrullar;

        protected float vidaActual;
        protected NavMeshAgent agente;
        protected Transform objetivoJugador;
        protected SaludJugador saludJugador;
        protected bool atacando;
        protected float tiempoProximoAtaque;

        private int indicePatrullaActual;
        private Renderer[] renderizadores;
        private MaterialPropertyBlock propBlock;
        private Coroutine corrutinaFlash;

        protected virtual void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            if (audioDinosaurio == null)
                audioDinosaurio = GetComponent<AudioSource>();

            if (animatorDinosaurio == null)
                animatorDinosaurio = GetComponentInChildren<Animator>();

            renderizadores = GetComponentsInChildren<Renderer>();
            propBlock = new MaterialPropertyBlock();
        }

        protected virtual void Start()
        {
            vidaActual = vidaMaxima;

            JugadorFPS jugador = FindFirstObjectByType<JugadorFPS>();
            if (jugador != null)
            {
                objetivoJugador = jugador.transform;
                saludJugador = jugador.GetComponent<SaludJugador>();
            }

            if (puntosPatrulla != null && puntosPatrulla.Length > 0)
            {
                indicePatrullaActual = Random.Range(0, puntosPatrulla.Length);
            }

            if (agente != null && agente.isOnNavMesh)
            {
                agente.speed = velocidadPatrulla;
            }
        }

        public void ConfigurarPatrulla(Transform[] nuevosPuntos)
        {
            puntosPatrulla = nuevosPuntos;
            if (puntosPatrulla != null && puntosPatrulla.Length > 0)
            {
                indicePatrullaActual = Random.Range(0, puntosPatrulla.Length);
            }
        }

        protected virtual void Update()
        {
            if (EstadoActual == EstadoEnemigo.Muerto)
                return;

            if (GameManager.Instancia != null && GameManager.Instancia.EstadoActual != EstadoJuego.Jugando)
                return;

            if (objetivoJugador == null)
                return;

            switch (EstadoActual)
            {
                case EstadoEnemigo.Patrullar:
                    ActualizarPatrulla();
                    break;

                case EstadoEnemigo.Perseguir:
                    ActualizarPersecucion();
                    break;

                case EstadoEnemigo.Atacar:
                    ActualizarAtaque();
                    break;
            }

            ActualizarAnimacionMovimiento();
        }

        protected virtual void ActualizarPatrulla()
        {
            if (TieneLineaDeVisionAlJugador())
            {
                CambiarEstado(EstadoEnemigo.Perseguir);
                return;
            }

            if (puntosPatrulla == null || puntosPatrulla.Length == 0)
                return;

            Transform destino = puntosPatrulla[indicePatrullaActual];
            if (destino == null)
                return;

            MoverHacia(destino.position, velocidadPatrulla);

            float distanciaAlPunto = Vector3.Distance(transform.position, destino.position);
            if (distanciaAlPunto <= 2.2f)
            {
                indicePatrullaActual = (indicePatrullaActual + 1) % puntosPatrulla.Length;
            }
        }

        protected virtual void ActualizarPersecucion()
        {
            float distanciaAlJugador = Vector3.Distance(transform.position, objetivoJugador.position);

            if (distanciaAlJugador <= rangoAtaque && PuedeIniciarAtaque())
            {
                CambiarEstado(EstadoEnemigo.Atacar);
                return;
            }

            if (!esJefeFinal && distanciaAlJugador > rangoDeteccion * 1.7f)
            {
                CambiarEstado(EstadoEnemigo.Patrullar);
                return;
            }

            MoverHacia(objetivoJugador.position, velocidadPersecucion);
        }

        protected virtual void ActualizarAtaque()
        {
            DetenerMovimiento();
            MirarHaciaJugador(7f);

            float distanciaAlJugador = Vector3.Distance(transform.position, objetivoJugador.position);

            if (!atacando && (distanciaAlJugador > rangoAtaque * 1.25f || !PuedeIniciarAtaque()))
            {
                CambiarEstado(EstadoEnemigo.Perseguir);
                return;
            }

            if (!atacando && Time.time >= tiempoProximoAtaque)
            {
                EjecutarAtaque();
            }
        }

        protected virtual bool PuedeIniciarAtaque()
        {
            return true;
        }

        protected void CambiarEstado(EstadoEnemigo nuevoEstado)
        {
            if (EstadoActual == EstadoEnemigo.Muerto)
                return;

            EstadoActual = nuevoEstado;
        }

        protected bool TieneLineaDeVisionAlJugador()
        {
            if (objetivoJugador == null)
                return false;

            float distancia = Vector3.Distance(transform.position, objetivoJugador.position);
            if (distancia > rangoDeteccion)
                return false;

            if (distancia <= rangoAudicion)
                return true;

            Vector3 origenOjos = transform.position + Vector3.up * alturaOjos;
            Vector3 destinoPecho = objetivoJugador.position + Vector3.up * 1.0f;
            Vector3 direccion = (destinoPecho - origenOjos).normalized;

            if (Physics.Raycast(origenOjos, direccion, out RaycastHit impacto, rangoDeteccion, ~0, QueryTriggerInteraction.Ignore))
            {
                return impacto.collider.GetComponentInParent<JugadorFPS>() != null;
            }

            return false;
        }

        protected void MoverHacia(Vector3 destino, float velocidad)
        {
            if (agente != null && agente.enabled && agente.isOnNavMesh)
            {
                agente.isStopped = false;
                agente.speed = velocidad;
                agente.SetDestination(destino);
            }
            else
            {
                Vector3 direccion = destino - transform.position;
                direccion.y = 0f;
                if (direccion.sqrMagnitude > 0.01f)
                {
                    Quaternion rot = Quaternion.LookRotation(direccion.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 6f);
                    transform.position += direccion.normalized * velocidad * Time.deltaTime;
                }
            }
        }

        protected void DetenerMovimiento()
        {
            if (agente != null && agente.enabled && agente.isOnNavMesh)
            {
                agente.isStopped = true;
            }
        }

        protected void MirarHaciaJugador(float velocidadGiro)
        {
            if (objetivoJugador == null)
                return;

            Vector3 direccion = objetivoJugador.position - transform.position;
            direccion.y = 0f;
            if (direccion.sqrMagnitude > 0.001f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccion.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * velocidadGiro);
            }
        }

        protected abstract void EjecutarAtaque();

        public virtual void RecibirDanio(float cantidad)
        {
            if (EstadoActual == EstadoEnemigo.Muerto)
                return;

            vidaActual = Mathf.Max(0f, vidaActual - cantidad);

            if (EstadoActual == EstadoEnemigo.Patrullar)
            {
                CambiarEstado(EstadoEnemigo.Perseguir);
            }

            if (corrutinaFlash != null)
                StopCoroutine(corrutinaFlash);
            corrutinaFlash = StartCoroutine(CorrutinaFeedbackDanio());

            AlRecibirDanio();

            if (vidaActual <= 0f)
            {
                Morir();
            }
        }

        protected virtual void AlRecibirDanio() { }

        protected virtual void Morir()
        {
            EstadoActual = EstadoEnemigo.Muerto;
            StopAllCoroutines();
            atacando = false;

            if (agente != null && agente.enabled)
            {
                if (agente.isOnNavMesh)
                    agente.isStopped = true;
                agente.enabled = false;
            }

            Collider[] colisionadores = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colisionadores.Length; i++)
            {
                colisionadores[i].enabled = false;
            }

            StartCoroutine(CorrutinaMuerte());
        }

        private IEnumerator CorrutinaMuerte()
        {
            if (animatorDinosaurio != null)
            {
                animatorDinosaurio.SetBool("Muerto", true);
            }

            if (audioDinosaurio != null && sonidoMuerte != null)
            {
                audioDinosaurio.PlayOneShot(sonidoMuerte);
            }

            SoltarObjetos();

            if (GestorSpawns.Instancia != null)
            {
                GestorSpawns.Instancia.RegistrarMuerteEnemigo(this);
            }

            if (GameManager.Instancia != null)
            {
                GameManager.Instancia.RegistrarKill(puntosAlMorir, esJefeFinal);
            }

            yield return new WaitForSeconds(1.5f);
            Destroy(gameObject);
        }

        protected virtual void SoltarObjetos()
        {
            if (prefabsDrop == null || prefabsDrop.Length == 0)
                return;

            for (int i = 0; i < cantidadDropsAlMorir; i++)
            {
                if (Random.value > probabilidadDrop)
                    continue;

                int indiceAleatorio = Random.Range(0, prefabsDrop.Length);
                GameObject prefabElegido = prefabsDrop[indiceAleatorio];
                if (prefabElegido == null)
                    continue;

                Vector3 desplazamiento = new Vector3(Random.Range(-1.2f, 1.2f), 0.7f, Random.Range(-1.2f, 1.2f));
                Instantiate(prefabElegido, transform.position + desplazamiento, Quaternion.identity);
            }
        }

        protected void ReproducirSonidoAtaque()
        {
            if (audioDinosaurio == null || sonidosAtaque == null || sonidosAtaque.Length == 0)
                return;

            int indice = Random.Range(0, sonidosAtaque.Length);
            if (sonidosAtaque[indice] != null)
            {
                audioDinosaurio.pitch = Random.Range(0.92f, 1.08f);
                audioDinosaurio.PlayOneShot(sonidosAtaque[indice]);
            }
        }

        private IEnumerator CorrutinaFeedbackDanio()
        {
            AplicarColorFlash(new Color(1f, 0.35f, 0.35f), true);
            yield return new WaitForSeconds(0.1f);
            AplicarColorFlash(Color.black, false);
            corrutinaFlash = null;
        }

        private void AplicarColorFlash(Color color, bool activar)
        {
            if (renderizadores == null)
                return;

            for (int i = 0; i < renderizadores.Length; i++)
            {
                if (renderizadores[i] == null) continue;
                renderizadores[i].GetPropertyBlock(propBlock);
                if (activar)
                {
                    propBlock.SetColor("_BaseColor", color);
                    propBlock.SetColor("_EmissionColor", color * 0.6f);
                }
                else
                {
                    propBlock.Clear();
                }
                renderizadores[i].SetPropertyBlock(propBlock);
            }
        }

        private void ActualizarAnimacionMovimiento()
        {
            if (animatorDinosaurio == null)
                return;

            float velocidadActual = (agente != null && agente.enabled && agente.isOnNavMesh)
                ? agente.velocity.magnitude
                : 0f;

            animatorDinosaurio.SetFloat("Velocidad", velocidadActual);
        }
    }
}
