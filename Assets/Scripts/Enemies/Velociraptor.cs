using System.Collections;
using UnityEngine;

namespace ShooterDinosaurios
{

    public class Velociraptor : DinosaurioBase
    {
        [Header("Embestida del Velociraptor")]
        public float velocidadEmbestida = 14f;
        public float duracionEmbestida = 0.22f;
        public float alcanceMordida = 3.4f;

        private void Reset()
        {
            nombreDinosaurio = "Velociraptor";
            vidaMaxima = 60f;
            velocidadPatrulla = 4.5f;
            velocidadPersecucion = 8.0f;
            rangoDeteccion = 26f;
            rangoAudicion = 9f;
            rangoAtaque = 3.5f;
            danioAtaque = 12f;
            tiempoEntreAtaques = 1.1f;
            alturaOjos = 1.0f;
            puntosAlMorir = 100;
        }

        protected override void EjecutarAtaque()
        {
            StartCoroutine(CorrutinaEmbestida());
        }

        private IEnumerator CorrutinaEmbestida()
        {
            atacando = true;
            tiempoProximoAtaque = Time.time + tiempoEntreAtaques;

            if (animatorDinosaurio != null)
                animatorDinosaurio.SetTrigger("Atacar");

            ReproducirSonidoAtaque();

            yield return new WaitForSeconds(0.16f);

            float tiempo = 0f;
            bool golpeAplicado = false;

            while (tiempo < duracionEmbestida && EstadoActual != EstadoEnemigo.Muerto)
            {
                tiempo += Time.deltaTime;
                Vector3 paso = transform.forward * velocidadEmbestida * Time.deltaTime;

                if (agente != null && agente.enabled && agente.isOnNavMesh)
                    agente.Move(paso);
                else
                    transform.position += paso;

                if (!golpeAplicado && objetivoJugador != null && saludJugador != null)
                {
                    float distancia = Vector3.Distance(transform.position, objetivoJugador.position);
                    if (distancia <= alcanceMordida)
                    {
                        saludJugador.RecibirDanio(danioAtaque);
                        golpeAplicado = true;
                    }
                }

                yield return null;
            }

            yield return new WaitForSeconds(0.25f);
            atacando = false;
        }
    }
}
