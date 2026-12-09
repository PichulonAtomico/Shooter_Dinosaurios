using UnityEngine;

namespace ShooterDinosaurios
{
    public enum TipoRecolectable
    {
        Ambar,
        Botiquin,
        Sobrecarga
    }

    [RequireComponent(typeof(Collider))]
    public class Recolectable : MonoBehaviour
    {
        [Header("Tipo y Efecto")]
        public TipoRecolectable tipo = TipoRecolectable.Ambar;
        public int puntosExtra = 50;
        public float valorCuracion = 25f;
        public float multiplicadorDanio = 2f;
        public float duracionSobrecarga = 10f;

        [Header("Animacion Procedural y Audio")]
        public float velocidadRotacion = 90f;
        public float amplitudFlotacion = 0.18f;
        public float frecuenciaFlotacion = 2.6f;
        public AudioClip sonidoRecoleccion;

        private Vector3 posicionBase;
        private bool yaRecolectado;

        private void Start()
        {
            posicionBase = transform.position;
            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, velocidadRotacion * Time.deltaTime, Space.World);
            float desplazamientoY = Mathf.Sin(Time.time * frecuenciaFlotacion) * amplitudFlotacion;
            transform.position = posicionBase + new Vector3(0f, desplazamientoY, 0f);
        }

        private void OnTriggerEnter(Collider otro)
        {
            if (yaRecolectado)
                return;

            JugadorFPS jugador = otro.GetComponentInParent<JugadorFPS>();
            if (jugador == null)
                return;

            yaRecolectado = true;

            switch (tipo)
            {
                case TipoRecolectable.Ambar:
                    if (GameManager.Instancia != null)
                    {
                        bool yaEstabaJefe = GameManager.Instancia.JefeInvocado;
                        GameManager.Instancia.RecolectarAmbar(1, puntosExtra);

                        if ((yaEstabaJefe || !GameManager.Instancia.JefeInvocado) && GameManager.Instancia.uiManager != null)
                        {
                            GameManager.Instancia.uiManager.MostrarAlerta($"+1 AMBAR (+{puntosExtra} pts)", 1.6f);
                        }
                    }
                    break;

                case TipoRecolectable.Botiquin:
                    SaludJugador salud = jugador.GetComponent<SaludJugador>();
                    if (salud != null)
                        salud.Curar(valorCuracion);

                    if (GameManager.Instancia != null)
                    {
                        GameManager.Instancia.SumarPuntos(puntosExtra);
                        if (GameManager.Instancia.uiManager != null)
                            GameManager.Instancia.uiManager.MostrarAlerta($"+{valorCuracion:0} VIDA (+{puntosExtra} pts)", 1.6f);
                    }
                    break;

                case TipoRecolectable.Sobrecarga:
                    ArmaFPS arma = jugador.GetComponentInChildren<ArmaFPS>();
                    if (arma != null)
                        arma.ActivarSobrecarga(multiplicadorDanio, duracionSobrecarga);

                    if (GameManager.Instancia != null)
                    {
                        GameManager.Instancia.SumarPuntos(puntosExtra);
                        if (GameManager.Instancia.uiManager != null)
                            GameManager.Instancia.uiManager.MostrarAlerta($"SOBRECARGA x{multiplicadorDanio:0} DANIO!", 2f);
                    }
                    break;
            }

            if (sonidoRecoleccion != null)
            {
                AudioSource.PlayClipAtPoint(sonidoRecoleccion, transform.position, 0.85f);
            }

            Destroy(gameObject);
        }
    }
}
