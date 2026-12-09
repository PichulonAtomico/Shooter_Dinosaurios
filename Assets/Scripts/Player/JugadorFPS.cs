using UnityEngine;
using UnityEngine.InputSystem;

namespace ShooterDinosaurios
{
    [RequireComponent(typeof(CharacterController))]
    public class JugadorFPS : MonoBehaviour
    {
        [Header("Movimiento")]
        public float velocidadCaminar = 6.5f;
        public float velocidadCorrer = 10.5f;
        public float alturaSalto = 1.6f;
        public float gravedad = -22f;

        [Header("Camara Primera Persona")]
        public Transform camaraJugador;
        public float sensibilidadMouse = 0.16f;
        public float limiteVertical = 80f;

        [Header("Raycast de Suelo")]
        public float distanciaChequeoSuelo = 0.35f;
        public LayerMask capasSuelo = ~0;

        [Header("Audio Pasos (Opcional)")]
        public AudioSource audioPasos;
        public AudioClip sonidoPaso;
        public float intervaloPasos = 0.45f;

        private CharacterController controlador;
        private Vector3 velocidadVertical;
        private float rotacionX;
        private bool estaEnSuelo;
        private float temporizadorPasos;
        private Vector3 posicionInicialCamara;
        private float tiempoHeadbob;

        private void Awake()
        {
            controlador = GetComponent<CharacterController>();

            if (camaraJugador == null && Camera.main != null)
                camaraJugador = Camera.main.transform;

            if (camaraJugador != null)
                posicionInicialCamara = camaraJugador.localPosition;
        }

        private void Update()
        {
            if (GameManager.Instancia != null && GameManager.Instancia.EstadoActual != EstadoJuego.Jugando)
                return;

            Keyboard teclado = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (teclado == null || mouse == null)
                return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            ProcesarRotacionCamara(mouse);
            DetectarSueloConRaycast();
            ProcesarMovimiento(teclado);
        }

        private void ProcesarRotacionCamara(Mouse mouse)
        {
            Vector2 deltaMouse = mouse.delta.ReadValue();
            float giroHorizontal = deltaMouse.x * sensibilidadMouse;
            float giroVertical = deltaMouse.y * sensibilidadMouse;

            transform.Rotate(Vector3.up * giroHorizontal);

            rotacionX -= giroVertical;
            rotacionX = Mathf.Clamp(rotacionX, -limiteVertical, limiteVertical);

            if (camaraJugador != null)
            {
                camaraJugador.localRotation = Quaternion.Euler(rotacionX, 0f, 0f);
            }
        }

        private void DetectarSueloConRaycast()
        {
            Vector3 origenPies = transform.position + Vector3.down * (controlador.height * 0.5f - controlador.radius * 0.5f);
            bool hitRaycast = Physics.Raycast(origenPies, Vector3.down, distanciaChequeoSuelo + controlador.radius * 0.5f, capasSuelo, QueryTriggerInteraction.Ignore);
            estaEnSuelo = hitRaycast || controlador.isGrounded;
        }

        private void ProcesarMovimiento(Keyboard teclado)
        {
            float ejeX = 0f;
            float ejeZ = 0f;

            if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) ejeX -= 1f;
            if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) ejeX += 1f;
            if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) ejeZ += 1f;
            if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) ejeZ -= 1f;

            Vector3 direccion = (transform.right * ejeX + transform.forward * ejeZ).normalized;
            bool estaCorriendo = teclado.leftShiftKey.isPressed && ejeZ > 0f;
            float velocidadActual = estaCorriendo ? velocidadCorrer : velocidadCaminar;

            controlador.Move(direccion * velocidadActual * Time.deltaTime);

            if (estaEnSuelo && velocidadVertical.y < 0f)
            {
                velocidadVertical.y = -2f;
            }

            if (estaEnSuelo && teclado.spaceKey.wasPressedThisFrame)
            {
                velocidadVertical.y = Mathf.Sqrt(alturaSalto * -2f * gravedad);
            }

            velocidadVertical.y += gravedad * Time.deltaTime;
            controlador.Move(velocidadVertical * Time.deltaTime);

            ActualizarBalanceoYPasos(direccion.magnitude > 0.1f && estaEnSuelo, estaCorriendo);
        }

        private void ActualizarBalanceoYPasos(bool seEstaMoviendo, bool corriendo)
        {
            if (camaraJugador != null)
            {
                if (seEstaMoviendo)
                {
                    float frecuencia = corriendo ? 13f : 9f;
                    float amplitud = corriendo ? 0.06f : 0.035f;
                    tiempoHeadbob += Time.deltaTime * frecuencia;
                    Vector3 destino = posicionInicialCamara + new Vector3(0f, Mathf.Sin(tiempoHeadbob) * amplitud, 0f);
                    camaraJugador.localPosition = Vector3.Lerp(camaraJugador.localPosition, destino, Time.deltaTime * 10f);
                }
                else
                {
                    camaraJugador.localPosition = Vector3.Lerp(camaraJugador.localPosition, posicionInicialCamara, Time.deltaTime * 8f);
                }
            }

            if (seEstaMoviendo && audioPasos != null && sonidoPaso != null)
            {
                temporizadorPasos -= Time.deltaTime;
                if (temporizadorPasos <= 0f)
                {
                    audioPasos.pitch = Random.Range(0.9f, 1.1f);
                    audioPasos.PlayOneShot(sonidoPaso, 0.35f);
                    temporizadorPasos = corriendo ? intervaloPasos * 0.68f : intervaloPasos;
                }
            }
            else
            {
                temporizadorPasos = 0.05f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            CharacterController cc = GetComponent<CharacterController>();
            if (cc == null) return;

            Vector3 origen = transform.position + Vector3.down * (cc.height * 0.5f - cc.radius * 0.5f);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origen, origen + Vector3.down * (distanciaChequeoSuelo + cc.radius * 0.5f));
        }
    }
}
