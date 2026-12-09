using System.Collections;
using UnityEngine;

namespace ShooterDinosaurios
{
    public class Dilophosaurus : DinosaurioBase
    {
        [Header("Ataque a Distancia (Veneno)")]
        public GameObject prefabProyectilVeneno;
        public Transform puntoBoca;
        public float velocidadVeneno = 32f;

        private void Reset()
        {
            nombreDinosaurio = "Dilophosaurus";
            vidaMaxima = 95f;
            velocidadPatrulla = 3.2f;
            velocidadPersecucion = 4.8f;
            rangoDeteccion = 48f;
            rangoAudicion = 8f;
            rangoAtaque = 34f;
            danioAtaque = 16f;
            tiempoEntreAtaques = 2.0f;
            alturaOjos = 1.25f;
            puntosAlMorir = 150;
        }

        protected override bool PuedeIniciarAtaque()
        {
            return TieneLineaDeVisionAlJugador();
        }

        protected override void EjecutarAtaque()
        {
            StartCoroutine(CorrutinaEscupirVeneno());
        }

        private IEnumerator CorrutinaEscupirVeneno()
        {
            atacando = true;
            tiempoProximoAtaque = Time.time + tiempoEntreAtaques;

            if (animatorDinosaurio != null)
                animatorDinosaurio.SetTrigger("Atacar");

            ReproducirSonidoAtaque();

            float tiempoPrep = 0f;
            while (tiempoPrep < 0.3f && EstadoActual != EstadoEnemigo.Muerto)
            {
                MirarHaciaJugador(10f);
                tiempoPrep += Time.deltaTime;
                yield return null;
            }

            if (EstadoActual != EstadoEnemigo.Muerto && prefabProyectilVeneno != null && objetivoJugador != null)
            {
                Vector3 origen = puntoBoca != null
                    ? puntoBoca.position
                    : transform.position + Vector3.up * alturaOjos + transform.forward * 1.1f;

                Vector3 destino = objetivoJugador.position + Vector3.up * 0.85f;
                Vector3 direccion = (destino - origen).normalized;

                GameObject venenoObj = Instantiate(prefabProyectilVeneno, origen, Quaternion.LookRotation(direccion));
                Proyectil proyectil = venenoObj.GetComponent<Proyectil>();
                if (proyectil != null)
                {
                    proyectil.Inicializar(danioAtaque, velocidadVeneno, false);
                }
            }

            yield return new WaitForSeconds(0.35f);
            atacando = false;
        }
    }
}
