using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il passo di un personaggio che cammina verso una tappa in linea retta: avanza al massimo di passo × tempo, non supera la
    /// tappa e tiene la quota di partenza (le tappe danno la direzione in pianta).
    /// </summary>
    public static class CamminoPersonaggio
    {
        public static Vector3 Verso(Vector3 da, Vector3 tappa, float passo, float dt, out bool raggiunta)
        {
            var verso = new Vector3(tappa.x - da.x, 0f, tappa.z - da.z);
            var distanza = verso.magnitude;
            var passoOra = Mathf.Max(0f, passo) * Mathf.Max(0f, dt);
            raggiunta = distanza < Mathf.Epsilon || distanza <= passoOra;
            if (raggiunta) return new Vector3(tappa.x, da.y, tappa.z);
            return da + verso * (passoOra / distanza);
        }
    }
}
