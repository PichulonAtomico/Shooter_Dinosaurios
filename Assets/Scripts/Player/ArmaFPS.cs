using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShooterDinosaurios
{

    public class ArmaFPS : MonoBehaviour
    {
        [Header("Referencias")]
        public Camera camaraJugador;
        public Transform puntoDisparo;
        public GameObject prefabProyectil;
        public Light luzDestelloDisparo;
        public Animator animatorArma;
        public AudioSource audioArma;

        [Header("Estadisticas del Arma")]
        public float danioBase = 25f;
        public float velocidadProyectil = 55f;
        [Tooltip("Cooldown en segundos entre cada disparo.")]
        public float cadenciaDisparo = 3f;
        public int cargadorMaximo = 5;
        public float tiempoRecarga = 1.4f;
        public float alcanceMira = 120f;

        [Header("Sonidos")]
        public AudioClip sonidoDisparo;
        public AudioClip sonidoRecarga;

        private int municionActual;
        private float tiempoSiguienteDisparo;
        private bool estaRecargando;
        private bool estabaEnCooldown;
        private float multiplicadorDanio = 1f;
        private Coroutine corrutinaSobrecarga;
        private Vector3 puntoApuntadoActual;

        private void Start()
        {
            if (camaraJugador == null)
                camaraJugador = Camera.main;

            municionActual = cargadorMaximo;

            if (luzDestelloDisparo != null)
                luzDestelloDisparo.enabled = false;

            ActualizarUIMunicion();
        }

        private void Update()
        {
            if (GameManager.Instancia != null && GameManager.Instancia.EstadoActual != EstadoJuego.Jugando)
                return;

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            ActualizarMiraConRaycast();
            ActualizarCooldownUI();

            Mouse mouse = Mouse.current;
            Keyboard teclado = Keyboard.current;
            if (mouse == null || teclado == null)
                return;

            if (teclado.rKey.wasPressedThisFrame && !estaRecargando && municionActual < cargadorMaximo)
            {
                StartCoroutine(CorrutinaRecarga());
                return;
            }

            if (mouse.leftButton.isPressed && !estaRecargando && Time.time >= tiempoSiguienteDisparo)
            {
                if (municionActual > 0)
                {
                    Disparar();
                }
                else
                {
                    StartCoroutine(CorrutinaRecarga());
                }
            }
        }

        private void ActualizarMiraConRaycast()
        {
            if (camaraJugador == null)
                return;

            Vector3 origen = camaraJugador.transform.position + camaraJugador.transform.forward * 0.45f;
            Vector3 direccion = camaraJugador.transform.forward;
            bool apuntandoADinosaurio = false;

            if (Physics.Raycast(origen, direccion, out RaycastHit impacto, alcanceMira, ~0, QueryTriggerInteraction.Ignore))
            {
                puntoApuntadoActual = impacto.point;
                apuntandoADinosaurio = impacto.collider.GetComponentInParent<DinosaurioBase>() != null;
            }
            else
            {
                puntoApuntadoActual = origen + direccion * alcanceMira;
            }

            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.ActualizarColorMira(apuntandoADinosaurio);
            }
        }

        private void Disparar()
        {
            tiempoSiguienteDisparo = Time.time + cadenciaDisparo;
            municionActual--;
            ActualizarUIMunicion();

            if (prefabProyectil != null && puntoDisparo != null)
            {
                Vector3 direccionHaciaObjetivo = (puntoApuntadoActual - puntoDisparo.position).normalized;
                if (direccionHaciaObjetivo.sqrMagnitude < 0.001f)
                    direccionHaciaObjetivo = camaraJugador.transform.forward;

                GameObject instancia = Instantiate(
                    prefabProyectil,
                    puntoDisparo.position,
                    Quaternion.LookRotation(direccionHaciaObjetivo)
                );

                Proyectil proyectil = instancia.GetComponent<Proyectil>();
                if (proyectil != null)
                {
                    proyectil.Inicializar(danioBase * multiplicadorDanio, velocidadProyectil, true);
                }
            }

            if (animatorArma != null)
            {
                animatorArma.SetTrigger("Disparar");
            }

            if (audioArma != null && sonidoDisparo != null)
            {
                audioArma.pitch = Random.Range(0.95f, 1.08f);
                audioArma.PlayOneShot(sonidoDisparo);
            }

            if (luzDestelloDisparo != null)
            {
                StartCoroutine(CorrutinaDestelloDisparo());
            }

            if (municionActual <= 0)
            {
                StartCoroutine(CorrutinaRecarga());
            }
        }

        private IEnumerator CorrutinaRecarga()
        {
            estaRecargando = true;
            ActualizarUIMunicion();

            if (animatorArma != null)
            {
                animatorArma.SetTrigger("Recargar");
            }

            if (audioArma != null && sonidoRecarga != null)
            {
                audioArma.pitch = 1f;
                audioArma.PlayOneShot(sonidoRecarga);
            }

            yield return new WaitForSeconds(tiempoRecarga);

            municionActual = cargadorMaximo;
            estaRecargando = false;
            ActualizarUIMunicion(Mathf.Max(0f, tiempoSiguienteDisparo - Time.time));
        }

        private IEnumerator CorrutinaDestelloDisparo()
        {
            luzDestelloDisparo.enabled = true;
            yield return new WaitForSeconds(0.05f);
            luzDestelloDisparo.enabled = false;
        }

        public void ActivarSobrecarga(float multiplicador, float duracion)
        {
            municionActual = cargadorMaximo;
            estaRecargando = false;
            ActualizarUIMunicion(Mathf.Max(0f, tiempoSiguienteDisparo - Time.time));

            if (corrutinaSobrecarga != null)
                StopCoroutine(corrutinaSobrecarga);

            corrutinaSobrecarga = StartCoroutine(CorrutinaSobrecarga(multiplicador, duracion));
        }

        private IEnumerator CorrutinaSobrecarga(float multiplicador, float duracion)
        {
            multiplicadorDanio = multiplicador;
            float tiempoRestante = duracion;

            while (tiempoRestante > 0f)
            {
                if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
                {
                    GameManager.Instancia.uiManager.ActualizarBoost(true, tiempoRestante);
                }
                tiempoRestante -= Time.deltaTime;
                yield return null;
            }

            multiplicadorDanio = 1f;
            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.ActualizarBoost(false, 0f);
            }
            corrutinaSobrecarga = null;
        }

        private void ActualizarCooldownUI()
        {
            if (estaRecargando)
            {
                estabaEnCooldown = false;
                return;
            }

            float restante = tiempoSiguienteDisparo - Time.time;
            if (restante > 0f)
            {
                estabaEnCooldown = true;
                ActualizarUIMunicion(restante);
            }
            else if (estabaEnCooldown)
            {
                estabaEnCooldown = false;
                ActualizarUIMunicion(0f);
            }
        }

        private void ActualizarUIMunicion(float cooldownRestante = 0f)
        {
            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.ActualizarMunicion(municionActual, cargadorMaximo, estaRecargando, cooldownRestante);
            }
        }
    }
}
