using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ShooterDinosaurios
{
    public class UIManager : MonoBehaviour
    {
        [Header("Paneles Principales")]
        public GameObject panelMenuInicio;
        public GameObject panelControlesYReglas;
        public GameObject panelHUD;
        public GameObject panelVictoria;
        public GameObject panelDerrota;

        [Header("Menu de Inicio")]
        public Text textoRecordsMenu;

        [Header("HUD - Jugador")]
        public Image barraVidaRelleno;
        public Text textoVida;
        public Text textoPuntaje;
        public Text textoKills;
        public Text textoAmbar;
        public Text textoMunicion;
        public Text textoTiempo;
        public Text textoObjetivo;
        public Text textoAlerta;
        public Text textoBoost;
        public Image miraCentral;
        public Image overlayDanio;

        [Header("HUD - Jefe Final (T-Rex)")]
        public GameObject panelVidaJefe;
        public Image barraVidaJefeRelleno;
        public Text textoVidaJefe;

        [Header("Pantallas de Fin")]
        public Text textoResumenVictoria;
        public Text textoResumenDerrota;

        private Coroutine corrutinaAlerta;
        private Coroutine corrutinaDanio;

        public void MostrarMenuInicio()
        {
            ActivarSoloPanel(panelMenuInicio);
            ActualizarRecordsMenu();
        }

        public void MostrarHUD()
        {
            ActivarSoloPanel(panelHUD);

            if (textoAlerta != null)
                textoAlerta.gameObject.SetActive(false);

            if (textoBoost != null)
                textoBoost.gameObject.SetActive(false);

            if (overlayDanio != null)
                overlayDanio.color = new Color(0.85f, 0.08f, 0.08f, 0f);
        }

        public void MostrarVictoria(int puntaje, int kills, int ambar, float tiempo, bool esNuevoRecord)
        {
            ActivarSoloPanel(panelVictoria);

            if (textoResumenVictoria != null)
            {
                string etiquetaRecord = esNuevoRecord ? "\nNUEVO RECORD DE PUNTAJE!" : "";
                textoResumenVictoria.text =
                    $"Derrotaste al Tyrannosaurus y escapaste de la isla.\n\n" +
                    $"Puntaje Final: {puntaje}{etiquetaRecord}\n" +
                    $"Dinosaurios Eliminados: {kills}\n" +
                    $"Ambar Recolectado: {ambar}\n" +
                    $"Tiempo: {FormatearTiempo(tiempo)}\n\n" +
                    $"Mejor Puntaje Historico: {DatosGuardados.MejorPuntaje}";
            }
        }

        public void MostrarDerrota(int puntaje, int kills, int ambar, float tiempo, bool esNuevoRecord)
        {
            ActivarSoloPanel(panelDerrota);

            if (textoResumenDerrota != null)
            {
                string etiquetaRecord = esNuevoRecord ? "\nNUEVO RECORD DE PUNTAJE!" : "";
                textoResumenDerrota.text =
                    $"Los dinosaurios te superaron.\n\n" +
                    $"Puntaje Obtenido: {puntaje}{etiquetaRecord}\n" +
                    $"Dinosaurios Eliminados: {kills}\n" +
                    $"Ambar Recolectado: {ambar}\n" +
                    $"Tiempo Sobrevivido: {FormatearTiempo(tiempo)}\n\n" +
                    $"Mejor Puntaje Historico: {DatosGuardados.MejorPuntaje}";
            }
        }

        public void ActualizarRecordsMenu()
        {
            if (textoRecordsMenu == null)
                return;

            textoRecordsMenu.text =
                $"RECORDS GUARDADOS\n" +
                $"Puntaje Mas Alto: {DatosGuardados.MejorPuntaje}   |   " +
                $"Kills Totales: {DatosGuardados.KillsTotales}   |   " +
                $"Ambar Total: {DatosGuardados.AmbarTotal}";
        }

        public void ActualizarVida(float vidaActual, float vidaMaxima)
        {
            float porcentaje = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

            if (barraVidaRelleno != null)
            {
                barraVidaRelleno.fillAmount = porcentaje;
                barraVidaRelleno.color = Color.Lerp(new Color(0.85f, 0.15f, 0.15f), new Color(0.18f, 0.8f, 0.32f), porcentaje);
            }

            if (textoVida != null)
                textoVida.text = $"VIDA: {Mathf.CeilToInt(vidaActual)} / {Mathf.CeilToInt(vidaMaxima)}";
        }

        public void ActualizarPuntaje(int puntaje)
        {
            if (textoPuntaje != null)
                textoPuntaje.text = $"PUNTOS: {puntaje}";
        }

        public void ActualizarKills(int kills)
        {
            if (textoKills != null)
                textoKills.text = $"KILLS: {kills}";
        }

        public void ActualizarAmbar(int actual, int requerido, bool jefeActivo)
        {
            if (textoAmbar == null)
                return;

            if (jefeActivo)
            {
                textoAmbar.text = $"AMBAR: {actual} (T-REX ACTIVO!)";
                textoAmbar.color = new Color(1f, 0.45f, 0.15f);
            }
            else
            {
                textoAmbar.text = $"AMBAR: {actual} / {requerido}";
                textoAmbar.color = new Color(1f, 0.82f, 0.25f);
            }
        }

        public void ActualizarMunicion(int actual, int maxima, bool recargando, float cooldownRestante = 0f)
        {
            if (textoMunicion == null)
                return;

            if (recargando)
            {
                textoMunicion.text = "ARMA: RECARGANDO...";
                textoMunicion.color = new Color(1f, 0.72f, 0.35f);
            }
            else if (cooldownRestante > 0.05f)
            {
                textoMunicion.text = $"MUNICION: {actual}/{maxima} ({cooldownRestante:0.0}s)";
                textoMunicion.color = new Color(1f, 0.58f, 0.3f);
            }
            else
            {
                textoMunicion.text = $"MUNICION: {actual} / {maxima}";
                textoMunicion.color = new Color(1f, 0.92f, 0.65f);
            }
        }

        public void ActualizarTiempo(float segundos)
        {
            if (textoTiempo != null)
                textoTiempo.text = $"TIEMPO: {FormatearTiempo(segundos)}";
        }

        public void ActualizarObjetivo(string objetivo)
        {
            if (textoObjetivo != null)
                textoObjetivo.text = objetivo;
        }

        public void ActualizarColorMira(bool apuntandoEnemigo)
        {
            if (miraCentral != null)
            {
                miraCentral.color = apuntandoEnemigo
                    ? new Color(1f, 0.2f, 0.2f, 0.95f)
                    : new Color(1f, 1f, 1f, 0.85f);
            }
        }

        public void ActualizarBoost(bool activo, float tiempoRestante)
        {
            if (textoBoost == null)
                return;

            textoBoost.gameObject.SetActive(activo);
            if (activo)
            {
                textoBoost.text = $"SOBRECARGA x2 DANIO ({tiempoRestante:0.0}s)";
            }
        }

        public void MostrarBarraJefe(string nombreJefe, float vidaActual, float vidaMaxima)
        {
            if (panelVidaJefe != null)
                panelVidaJefe.SetActive(true);

            ActualizarVidaJefe(nombreJefe, vidaActual, vidaMaxima);
        }

        public void ActualizarVidaJefe(string nombreJefe, float vidaActual, float vidaMaxima)
        {
            float porcentaje = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

            if (barraVidaJefeRelleno != null)
                barraVidaJefeRelleno.fillAmount = porcentaje;

            if (textoVidaJefe != null)
                textoVidaJefe.text = $"{nombreJefe}  -  {Mathf.CeilToInt(vidaActual)} / {Mathf.CeilToInt(vidaMaxima)}";
        }

        public void OcultarBarraJefe()
        {
            if (panelVidaJefe != null)
                panelVidaJefe.SetActive(false);
        }

        public void MostrarAlerta(string mensaje, float duracion = 2.5f)
        {
            if (textoAlerta == null)
                return;

            if (corrutinaAlerta != null)
                StopCoroutine(corrutinaAlerta);

            corrutinaAlerta = StartCoroutine(CorrutinaMostrarAlerta(mensaje, duracion));
        }

        private IEnumerator CorrutinaMostrarAlerta(string mensaje, float duracion)
        {
            textoAlerta.text = mensaje;
            textoAlerta.gameObject.SetActive(true);
            yield return new WaitForSeconds(duracion);
            textoAlerta.gameObject.SetActive(false);
            corrutinaAlerta = null;
        }

        public void MostrarDestelloDanio()
        {
            if (overlayDanio == null)
                return;

            if (corrutinaDanio != null)
                StopCoroutine(corrutinaDanio);

            corrutinaDanio = StartCoroutine(CorrutinaDestelloDanio());
        }

        private IEnumerator CorrutinaDestelloDanio()
        {
            float duracion = 0.35f;
            float tiempo = 0f;

            while (tiempo < duracion)
            {
                tiempo += Time.deltaTime;
                float alpha = Mathf.Lerp(0.45f, 0f, tiempo / duracion);
                overlayDanio.color = new Color(0.85f, 0.08f, 0.08f, alpha);
                yield return null;
            }

            overlayDanio.color = new Color(0.85f, 0.08f, 0.08f, 0f);
            corrutinaDanio = null;
        }

        public void OnClickJugar()
        {
            if (GameManager.Instancia != null)
                GameManager.Instancia.IniciarJuego();
        }

        public void OnClickReiniciar()
        {
            if (GameManager.Instancia != null)
                GameManager.Instancia.ReiniciarJuego();
        }

        public void OnClickVolverMenu()
        {
            if (GameManager.Instancia != null)
                GameManager.Instancia.VolverAlMenu();
        }

        public void OnClickBorrarRecords()
        {
            DatosGuardados.ReiniciarDatos();
            ActualizarRecordsMenu();
        }

        public void OnClickControlesYReglas()
        {
            ActivarSoloPanel(panelControlesYReglas);
        }

        public void OnClickCerrarControles()
        {
            MostrarMenuInicio();
        }

        private void ActivarSoloPanel(GameObject panelActivo)
        {
            if (panelMenuInicio != null) panelMenuInicio.SetActive(panelMenuInicio == panelActivo);
            if (panelControlesYReglas != null) panelControlesYReglas.SetActive(panelControlesYReglas == panelActivo);
            if (panelHUD != null) panelHUD.SetActive(panelHUD == panelActivo);
            if (panelVictoria != null) panelVictoria.SetActive(panelVictoria == panelActivo);
            if (panelDerrota != null) panelDerrota.SetActive(panelDerrota == panelActivo);
        }

        private string FormatearTiempo(float segundos)
        {
            int mins = Mathf.FloorToInt(segundos / 60f);
            int segs = Mathf.FloorToInt(segundos % 60f);
            return $"{mins:00}:{segs:00}";
        }
    }
}
