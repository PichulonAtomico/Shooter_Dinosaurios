using UnityEngine;

namespace ShooterDinosaurios
{
    public class SaludJugador : MonoBehaviour
    {
        [Header("Atributos de Vida")]
        public float vidaMaxima = 100f;
        public float tiempoInmunidadDanio = 0.25f;

        [Header("Audio")]
        public AudioSource audioJugador;
        public AudioClip sonidoRecibirDanio;

        public float VidaActual { get; private set; }
        public bool EstaMuerto => VidaActual <= 0f;

        private float tiempoUltimoDanio = -10f;

        private void Start()
        {
            VidaActual = vidaMaxima;
            NotificarUI();
        }

        public void RecibirDanio(float cantidad)
        {
            if (EstaMuerto)
                return;

            if (GameManager.Instancia != null && GameManager.Instancia.EstadoActual != EstadoJuego.Jugando)
                return;

            if (Time.time - tiempoUltimoDanio < tiempoInmunidadDanio)
                return;

            tiempoUltimoDanio = Time.time;
            VidaActual = Mathf.Clamp(VidaActual - cantidad, 0f, vidaMaxima);
            NotificarUI();

            if (audioJugador != null && sonidoRecibirDanio != null)
            {
                audioJugador.PlayOneShot(sonidoRecibirDanio);
            }

            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.MostrarDestelloDanio();
            }

            if (VidaActual <= 0f && GameManager.Instancia != null)
            {
                GameManager.Instancia.DeclararDerrota();
            }
        }

        public void Curar(float cantidad)
        {
            if (EstaMuerto)
                return;

            VidaActual = Mathf.Clamp(VidaActual + cantidad, 0f, vidaMaxima);
            NotificarUI();
        }

        private void NotificarUI()
        {
            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.ActualizarVida(VidaActual, vidaMaxima);
            }
        }
    }
}
