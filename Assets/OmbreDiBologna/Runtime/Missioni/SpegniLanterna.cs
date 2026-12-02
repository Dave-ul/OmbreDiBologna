using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>La voce E sulla lanterna di ronda: a mano, solo da vicino, la spegne.</summary>
    public sealed class SpegniLanterna : Interazione
    {
        [SerializeField] LanternaRonda lanterna;
        [SerializeField] ConfigLanterne config;

        public void Imposta(LanternaRonda lanterna, ConfigLanterne config)
        {
            this.lanterna = lanterna;
            this.config = config;
        }

        public override float Distanza(Vector3 piedi)
        {
            if (lanterna == null || config == null || !lanterna.Accesa) return -1f;
            var distanza = new Vector2(piedi.x - lanterna.Posizione.x, piedi.z - lanterna.Posizione.z).magnitude;
            return distanza <= config.DistanzaAMano ? distanza : -1f;
        }

        public override bool Esegui(GameObject lucio) =>
            lanterna != null && lucio != null &&
            lanterna.Spegni(TipoSpegnimento.AMano, lucio.transform.position) == EsitoSpegnimento.Spenta;
    }
}
