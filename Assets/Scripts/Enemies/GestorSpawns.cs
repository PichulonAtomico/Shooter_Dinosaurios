using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShooterDinosaurios
{
    public class GestorSpawns : MonoBehaviour
    {
        public static GestorSpawns Instancia { get; private set; }

        [Header("Arreglos del Mapa")]
        public Transform[] puntosSpawnEnemigos;
        public Transform[] puntosPatrullaMapa;
        public Transform[] puntosAmbarMapa;
        public GameObject[] prefabsEnemigosComunes;

        [Header("Prefabs Clave")]
        public GameObject prefabAmbar;
        public GameObject prefabTyrannosaurus;
        public Transform puntoSpawnJefe;

        [Header("Balanceo de Spawns")]
        public int enemigosIniciales = 4;
        public int maxEnemigosSimultaneos = 6;
        public float intervaloSpawn = 8f;

        private readonly List<DinosaurioBase> enemigosVivos = new List<DinosaurioBase>();
        private bool nivelIniciado;
        private bool jefeYaInvocado;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
        }

        public void IniciarNivel()
        {
            if (nivelIniciado)
                return;

            nivelIniciado = true;
            GenerarAmbaresEnMapa();
            GenerarEnemigosIniciales();
            StartCoroutine(CorrutinaSpawnPeriodico());
        }

        private void GenerarAmbaresEnMapa()
        {
            if (prefabAmbar == null || puntosAmbarMapa == null)
                return;

            for (int i = 0; i < puntosAmbarMapa.Length; i++)
            {
                if (puntosAmbarMapa[i] == null)
                    continue;

                Instantiate(prefabAmbar, puntosAmbarMapa[i].position, Quaternion.identity);
            }
        }

        private void GenerarEnemigosIniciales()
        {
            if (prefabsEnemigosComunes == null || prefabsEnemigosComunes.Length == 0)
                return;

            for (int i = 0; i < enemigosIniciales; i++)
            {
                int indiceTipo = i % prefabsEnemigosComunes.Length;
                SpawnearEnemigoComun(indiceTipo);
            }
        }

        private IEnumerator CorrutinaSpawnPeriodico()
        {
            while (true)
            {
                yield return new WaitForSeconds(intervaloSpawn);

                if (GameManager.Instancia != null && GameManager.Instancia.EstadoActual != EstadoJuego.Jugando)
                    continue;

                LimpiarListaEnemigos();

                if (enemigosVivos.Count < maxEnemigosSimultaneos && prefabsEnemigosComunes != null && prefabsEnemigosComunes.Length > 0)
                {
                    int indiceAleatorio = Random.Range(0, prefabsEnemigosComunes.Length);
                    SpawnearEnemigoComun(indiceAleatorio);
                }
            }
        }

        private void SpawnearEnemigoComun(int indicePrefab)
        {
            if (puntosSpawnEnemigos == null || puntosSpawnEnemigos.Length == 0)
                return;

            GameObject prefab = prefabsEnemigosComunes[indicePrefab];
            if (prefab == null)
                return;

            Transform punto = ElegirPuntoSpawnSeguro();
            if (punto == null)
                return;

            GameObject instancia = Instantiate(prefab, punto.position, punto.rotation);
            DinosaurioBase dino = instancia.GetComponent<DinosaurioBase>();
            if (dino != null)
            {
                dino.ConfigurarPatrulla(puntosPatrullaMapa);
                enemigosVivos.Add(dino);
            }
        }

        public void InvocarTyrannosaurus()
        {
            if (jefeYaInvocado || prefabTyrannosaurus == null)
                return;

            jefeYaInvocado = true;

            Vector3 posicionSpawn = puntoSpawnJefe != null ? puntoSpawnJefe.position : new Vector3(0f, 0.5f, 18f);
            Quaternion rotacionSpawn = puntoSpawnJefe != null ? puntoSpawnJefe.rotation : Quaternion.identity;

            GameObject jefeObj = Instantiate(prefabTyrannosaurus, posicionSpawn, rotacionSpawn);
            DinosaurioBase dinoJefe = jefeObj.GetComponent<DinosaurioBase>();
            if (dinoJefe != null)
            {
                dinoJefe.ConfigurarPatrulla(puntosPatrullaMapa);
            }
        }

        public void RegistrarMuerteEnemigo(DinosaurioBase dinosaurio)
        {
            enemigosVivos.Remove(dinosaurio);
        }

        private Transform ElegirPuntoSpawnSeguro()
        {
            JugadorFPS jugador = FindFirstObjectByType<JugadorFPS>();
            if (jugador == null)
                return puntosSpawnEnemigos[Random.Range(0, puntosSpawnEnemigos.Length)];

            for (int intento = 0; intento < 6; intento++)
            {
                Transform candidato = puntosSpawnEnemigos[Random.Range(0, puntosSpawnEnemigos.Length)];
                if (candidato != null && Vector3.Distance(candidato.position, jugador.transform.position) > 14f)
                    return candidato;
            }

            return puntosSpawnEnemigos[Random.Range(0, puntosSpawnEnemigos.Length)];
        }

        private void LimpiarListaEnemigos()
        {
            for (int i = enemigosVivos.Count - 1; i >= 0; i--)
            {
                if (enemigosVivos[i] == null)
                    enemigosVivos.RemoveAt(i);
            }
        }
    }
}
