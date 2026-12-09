using UnityEngine;

namespace ShooterDinosaurios
{
    public static class DatosGuardados
    {
        private const string CLAVE_MEJOR_PUNTAJE = "DinoShooter_HighScore";
        private const string CLAVE_KILLS_TOTALES = "DinoShooter_TotalKills";
        private const string CLAVE_AMBAR_TOTAL = "DinoShooter_TotalAmber";
        private const string CLAVE_PARTIDAS_JUGADAS = "DinoShooter_GamesPlayed";

        public static int MejorPuntaje => PlayerPrefs.GetInt(CLAVE_MEJOR_PUNTAJE, 0);
        public static int KillsTotales => PlayerPrefs.GetInt(CLAVE_KILLS_TOTALES, 0);
        public static int AmbarTotal => PlayerPrefs.GetInt(CLAVE_AMBAR_TOTAL, 0);
        public static int PartidasJugadas => PlayerPrefs.GetInt(CLAVE_PARTIDAS_JUGADAS, 0);

        public static bool RegistrarPartida(int puntajePartida, int killsPartida, int ambarPartida)
        {
            bool esNuevoRecord = puntajePartida > MejorPuntaje;
            if (esNuevoRecord)
            {
                PlayerPrefs.SetInt(CLAVE_MEJOR_PUNTAJE, puntajePartida);
            }

            PlayerPrefs.SetInt(CLAVE_KILLS_TOTALES, KillsTotales + killsPartida);
            PlayerPrefs.SetInt(CLAVE_AMBAR_TOTAL, AmbarTotal + ambarPartida);
            PlayerPrefs.SetInt(CLAVE_PARTIDAS_JUGADAS, PartidasJugadas + 1);
            PlayerPrefs.Save();

            return esNuevoRecord;
        }

        public static void ReiniciarDatos()
        {
            PlayerPrefs.DeleteKey(CLAVE_MEJOR_PUNTAJE);
            PlayerPrefs.DeleteKey(CLAVE_KILLS_TOTALES);
            PlayerPrefs.DeleteKey(CLAVE_AMBAR_TOTAL);
            PlayerPrefs.DeleteKey(CLAVE_PARTIDAS_JUGADAS);
            PlayerPrefs.Save();
        }
    }
}
