using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShooterDinosaurios
{
    public enum EstadoJuego
    {
        MenuInicio,
        Jugando,
        Victoria,
        Derrota
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instancia { get; private set; }

        private static bool iniciarDirectoAlRecargar = false;

        [Header("Objetivo del Nivel")]
        [Tooltip("Cantidad de ambares necesarios para despertar al Tyrannosaurus Jefe Final.")]
        public int ambarParaJefe = 5;

        [Header("Referencias")]
        public UIManager uiManager;
        public GestorSpawns gestorSpawns;
        public AudioSource audioGlobal;

        [Header("Sonidos de Estado")]
        public AudioClip sonidoVictoria;
        public AudioClip sonidoDerrota;
        public AudioClip sonidoAparicionJefe;

        public EstadoJuego EstadoActual { get; private set; } = EstadoJuego.MenuInicio;

        public int PuntajeActual { get; private set; }
        public int KillsPartida { get; private set; }
        public int AmbarRecolectado { get; private set; }
        public float TiempoPartida { get; private set; }
        public bool JefeInvocado { get; private set; }

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }

            Instancia = this;

            if (uiManager == null)
                uiManager = FindFirstObjectByType<UIManager>();

            if (gestorSpawns == null)
                gestorSpawns = FindFirstObjectByType<GestorSpawns>();

            if (audioGlobal == null)
                audioGlobal = GetComponent<AudioSource>();

            AsegurarPasoLibreAltarCentral();
        }

        private void AsegurarPasoLibreAltarCentral()
        {
            GameObject altar = GameObject.Find("AltarCentral");
            if (altar == null)
                return;

            altar.transform.localPosition = new Vector3(0f, 0.02f, 12f);
            altar.transform.localScale = new Vector3(11f, 0.02f, 11f);

            Collider[] colliders = altar.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
                Destroy(colliders[i]);
            }
        }

        private void Start()
        {
            PuntajeActual = 0;
            KillsPartida = 0;
            AmbarRecolectado = 0;
            TiempoPartida = 0f;
            JefeInvocado = false;

            if (iniciarDirectoAlRecargar)
            {
                iniciarDirectoAlRecargar = false;
                CambiarEstado(EstadoJuego.Jugando);
            }
            else
            {
                CambiarEstado(EstadoJuego.MenuInicio);
            }
        }

        private void Update()
        {
            if (EstadoActual != EstadoJuego.Jugando)
                return;

            TiempoPartida += Time.deltaTime;

            if (uiManager != null)
            {
                uiManager.ActualizarTiempo(TiempoPartida);
            }
        }

        public void CambiarEstado(EstadoJuego nuevoEstado)
        {
            EstadoActual = nuevoEstado;

            switch (EstadoActual)
            {
                case EstadoJuego.MenuInicio:
                    Time.timeScale = 0f;
                    ConfigurarCursor(false);
                    if (uiManager != null)
                    {
                        uiManager.MostrarMenuInicio();
                        uiManager.ActualizarRecordsMenu();
                    }
                    break;

                case EstadoJuego.Jugando:
                    Time.timeScale = 1f;
                    ConfigurarCursor(true);
                    if (uiManager != null)
                    {
                        uiManager.MostrarHUD();
                        uiManager.ActualizarPuntaje(PuntajeActual);
                        uiManager.ActualizarKills(KillsPartida);
                        uiManager.ActualizarAmbar(AmbarRecolectado, ambarParaJefe, JefeInvocado);
                        uiManager.ActualizarObjetivo($"Recolecta {ambarParaJefe} ambares para despertar al T-Rex");
                        uiManager.OcultarBarraJefe();
                    }
                    if (gestorSpawns != null)
                    {
                        gestorSpawns.IniciarNivel();
                    }
                    break;

                case EstadoJuego.Victoria:
                    Time.timeScale = 0f;
                    ConfigurarCursor(false);
                    bool recordVictoria = DatosGuardados.RegistrarPartida(PuntajeActual, KillsPartida, AmbarRecolectado);
                    ReproducirSonidoGlobal(sonidoVictoria);
                    if (uiManager != null)
                    {
                        uiManager.MostrarVictoria(PuntajeActual, KillsPartida, AmbarRecolectado, TiempoPartida, recordVictoria);
                    }
                    break;

                case EstadoJuego.Derrota:
                    Time.timeScale = 0f;
                    ConfigurarCursor(false);
                    bool recordDerrota = DatosGuardados.RegistrarPartida(PuntajeActual, KillsPartida, AmbarRecolectado);
                    ReproducirSonidoGlobal(sonidoDerrota);
                    if (uiManager != null)
                    {
                        uiManager.MostrarDerrota(PuntajeActual, KillsPartida, AmbarRecolectado, TiempoPartida, recordDerrota);
                    }
                    break;
            }
        }

        public void IniciarJuego()
        {
            if (EstadoActual == EstadoJuego.MenuInicio)
            {
                CambiarEstado(EstadoJuego.Jugando);
            }
        }

        public void ReiniciarJuego()
        {
            iniciarDirectoAlRecargar = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void VolverAlMenu()
        {
            iniciarDirectoAlRecargar = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void SumarPuntos(int puntos)
        {
            if (EstadoActual != EstadoJuego.Jugando)
                return;

            PuntajeActual += puntos;
            if (uiManager != null)
            {
                uiManager.ActualizarPuntaje(PuntajeActual);
            }
        }

        public void RegistrarKill(int puntos, bool esJefeFinal)
        {
            if (EstadoActual != EstadoJuego.Jugando)
                return;

            KillsPartida++;
            PuntajeActual += puntos;

            if (uiManager != null)
            {
                uiManager.ActualizarPuntaje(PuntajeActual);
                uiManager.ActualizarKills(KillsPartida);
            }

            if (esJefeFinal)
            {
                if (uiManager != null)
                {
                    uiManager.OcultarBarraJefe();
                }
                CambiarEstado(EstadoJuego.Victoria);
            }
        }

        public void RecolectarAmbar(int cantidad, int puntosExtra)
        {
            if (EstadoActual != EstadoJuego.Jugando)
                return;

            AmbarRecolectado += cantidad;
            PuntajeActual += puntosExtra;

            if (uiManager != null)
            {
                uiManager.ActualizarPuntaje(PuntajeActual);
                uiManager.ActualizarAmbar(AmbarRecolectado, ambarParaJefe, JefeInvocado);
            }

            if (!JefeInvocado && AmbarRecolectado >= ambarParaJefe)
            {
                JefeInvocado = true;
                ReproducirSonidoGlobal(sonidoAparicionJefe);

                if (uiManager != null)
                {
                    uiManager.ActualizarAmbar(AmbarRecolectado, ambarParaJefe, true);
                    uiManager.ActualizarObjetivo("JEFE FINAL: Elimina al Tyrannosaurus!");
                    uiManager.MostrarAlerta("EL TYRANNOSAURUS HA DESPERTADO!", 4f);
                }

                if (gestorSpawns != null)
                {
                    gestorSpawns.InvocarTyrannosaurus();
                }
            }
        }

        public void DeclararDerrota()
        {
            if (EstadoActual == EstadoJuego.Jugando)
            {
                CambiarEstado(EstadoJuego.Derrota);
            }
        }

        private void ConfigurarCursor(bool bloqueado)
        {
            Cursor.lockState = bloqueado ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !bloqueado;
        }

        private void ReproducirSonidoGlobal(AudioClip clip)
        {
            if (audioGlobal != null && clip != null)
            {
                audioGlobal.PlayOneShot(clip);
            }
        }
    }
}
