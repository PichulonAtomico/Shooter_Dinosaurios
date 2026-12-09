using System.Collections;
using UnityEngine;

namespace ShooterDinosaurios
{

    public class TyrannosaurusBoss : DinosaurioBase
    {
        [Header("Jefe Final - Fase Furia")]
        [Range(0.1f, 0.9f)]
        public float umbralFuria = 0.5f;
        public float multiplicadorVelocidadFuria = 1.4f;
        public float danioEmbestidaFuria = 34f;
        public float alcanceMordidaJefe = 5.4f;
        public AudioClip sonidoRugidoFuria;

        private bool enFuria;
        private int contadorAtaques;

        private void Reset()
        {
            nombreDinosaurio = "TYRANNOSAURUS REX";
            vidaMaxima = 500f;
            velocidadPatrulla = 4.2f;
            velocidadPersecucion = 5.6f;
            rangoDeteccion = 120f;
            rangoAudicion = 120f;
            rangoAtaque = 5.0f;
            danioAtaque = 25f;
            tiempoEntreAtaques = 1.65f;
            alturaOjos = 3.2f;
            puntosAlMorir = 1000;
            esJefeFinal = true;
            probabilidadDrop = 1f;
            cantidadDropsAlMorir = 3;
        }

        protected override void Start()
        {
            base.Start();

            CambiarEstado(EstadoEnemigo.Perseguir);

            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.MostrarBarraJefe(nombreDinosaurio, vidaActual, vidaMaxima);
            }
        }

        protected override void AlRecibirDanio()
        {
            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                string titulo = enFuria ? $"{nombreDinosaurio} (FURIA)" : nombreDinosaurio;
                GameManager.Instancia.uiManager.ActualizarVidaJefe(titulo, vidaActual, vidaMaxima);
            }

            if (!enFuria && vidaActual > 0f && vidaActual <= vidaMaxima * umbralFuria)
            {
                ActivarFaseFuria();
            }
        }

        private void ActivarFaseFuria()
        {
            enFuria = true;
            velocidadPersecucion *= multiplicadorVelocidadFuria;
            tiempoEntreAtaques *= 0.78f;

            if (audioDinosaurio != null && sonidoRugidoFuria != null)
            {
                audioDinosaurio.PlayOneShot(sonidoRugidoFuria, 1f);
            }

            if (GameManager.Instancia != null && GameManager.Instancia.uiManager != null)
            {
                GameManager.Instancia.uiManager.ActualizarVidaJefe($"{nombreDinosaurio} (FURIA)", vidaActual, vidaMaxima);
                GameManager.Instancia.uiManager.MostrarAlerta("EL TYRANNOSAURUS ENTRA EN FURIA!", 3f);
            }
        }

        protected override void EjecutarAtaque()
        {
            contadorAtaques++;

            if (enFuria && contadorAtaques % 2 == 0)
            {
                StartCoroutine(CorrutinaEmbestidaJefe());
            }
            else
            {
                StartCoroutine(CorrutinaMordidaPesada());
            }
        }

        private IEnumerator CorrutinaMordidaPesada()
        {
            atacando = true;
            tiempoProximoAtaque = Time.time + tiempoEntreAtaques;

            if (animatorDinosaurio != null)
                animatorDinosaurio.SetTrigger("Atacar");

            ReproducirSonidoAtaque();
            yield return new WaitForSeconds(0.35f);

            if (EstadoActual != EstadoEnemigo.Muerto && objetivoJugador != null && saludJugador != null)
            {
                float distancia = Vector3.Distance(transform.position, objetivoJugador.position);
                if (distancia <= alcanceMordidaJefe)
                {
                    saludJugador.RecibirDanio(danioAtaque);
                }
            }

            yield return new WaitForSeconds(0.45f);
            atacando = false;
        }

        private IEnumerator CorrutinaEmbestidaJefe()
        {
            atacando = true;
            tiempoProximoAtaque = Time.time + tiempoEntreAtaques;

            if (animatorDinosaurio != null)
                animatorDinosaurio.SetTrigger("Atacar");

            if (audioDinosaurio != null && sonidoRugidoFuria != null)
                audioDinosaurio.PlayOneShot(sonidoRugidoFuria, 0.9f);

            yield return new WaitForSeconds(0.28f);

            float tiempo = 0f;
            float duracion = 0.45f;
            bool impactoRealizado = false;

            while (tiempo < duracion && EstadoActual != EstadoEnemigo.Muerto)
            {
                tiempo += Time.deltaTime;
                Vector3 avance = transform.forward * (velocidadPersecucion * 2.1f) * Time.deltaTime;

                if (agente != null && agente.enabled && agente.isOnNavMesh)
                    agente.Move(avance);
                else
                    transform.position += avance;

                if (!impactoRealizado && objetivoJugador != null && saludJugador != null)
                {
                    if (Vector3.Distance(transform.position, objetivoJugador.position) <= alcanceMordidaJefe)
                    {
                        saludJugador.RecibirDanio(danioEmbestidaFuria);
                        impactoRealizado = true;
                    }
                }

                yield return null;
            }

            yield return new WaitForSeconds(0.4f);
            atacando = false;
        }
    }
}
