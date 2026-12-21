using UnityEngine;
using static OmbreDiBologna.Editor.PezziCasa;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Comignoli e altane sulle falde. Il comignolo si prende dal bordo in cima, sul lato a valle; l'altana è una
    /// loggetta di legno a cavallo del colmo che si prende dai bordi del pavimento e del tetto.
    /// </summary>
    public sealed class SopraIlTetto
    {
        /// <summary>Quanto il comignolo affonda sotto la falda sul lato a valle.</summary>
        const float AffondamentoComignolo = 0.1f;
        const float ImbardataCortile = 180f;
        const float ImbardataDestra = 90f;
        const float ImbardataSinistra = -90f;
        const int Pali = 4;

        readonly ConfigCitta config;
        readonly MaterialiCitta materiali;

        public SopraIlTetto(ConfigCitta config, MaterialiCitta materiali)
        {
            this.config = config;
            this.materiali = materiali;
        }

        float QuotaFalda(Casa casa, float z) =>
            casa.AltezzaFacciata + Tetto.QuotaFalda(z, casa.Profondita, config.Gronda, config.PendenzaFalde);

        public void Comignolo(Casa casa, Transform radice, Material tinta)
        {
            var lato = config.LatoComignolo;
            var x = casa.Comignolo.x;
            var z = casa.Comignolo.y;
            var versoStrada = z > -casa.Profondita * 0.5f;
            var zValle = z + (versoStrada ? lato : -lato) * 0.5f;
            var fondo = QuotaFalda(casa, zValle) - AffondamentoComignolo;
            var cima = QuotaFalda(casa, zValle) + config.AltezzaComignolo;
            // Il fusto visibile è un pezzo dei dettagli: qui resta il collider del comignolo.
            var corpo = new GameObject("Comignolo") { isStatic = true };
            corpo.transform.SetParent(radice, false);
            corpo.transform.localPosition = new Vector3(x, (fondo + cima) * 0.5f, z);
            var scatola = corpo.AddComponent<BoxCollider>();
            scatola.size = new Vector3(lato, cima - fondo, lato);
            Appiglio("Cima del comignolo", radice, new Vector3(x, cima, zValle), versoStrada ? 0f : ImbardataCortile, lato, true, config);
        }

        public void Altana(Casa casa, Transform radice)
        {
            var lato = config.LatoAltana;
            var tavolato = config.SpessoreTavolato;
            var centro = -casa.Profondita * 0.5f;
            var colmo = casa.AltezzaFacciata + Tetto.AltezzaColmo(casa.Profondita, config.Gronda, config.PendenzaFalde);
            var pavimento = colmo + config.AltezzaPavimentoAltana;
            var tetto = pavimento + config.AltezzaAltana;
            var gruppo = new GameObject("Altana") { isStatic = true }.transform;
            gruppo.SetParent(radice, false);

            Blocco("Pavimento", gruppo, new Vector3(0f, pavimento - tavolato * 0.5f, centro), new Vector3(lato, tavolato, lato),
                materiali.Legno, true);
            var latoTetto = lato + config.SporgenzaCornice * 2f;
            Blocco("Tetto", gruppo, new Vector3(0f, tetto + tavolato * 0.5f, centro), new Vector3(latoTetto, tavolato, latoTetto),
                materiali.Coppi, true);
            CreaPali(casa, gruppo, centro, tetto);
            CreaBordi(gruppo, centro, lato * 0.5f, pavimento, lato - config.LatoPalo * 2f - config.SpazioTraCornici);
            CreaBordi(gruppo, centro, latoTetto * 0.5f, tetto + tavolato, latoTetto - config.SpazioTraCornici);
        }

        /// <summary>Quattro pali agli angoli, dalla falda al tetto dell'altana.</summary>
        void CreaPali(Casa casa, Transform gruppo, float centro, float tetto)
        {
            var palo = config.LatoPalo;
            var scarto = (config.LatoAltana - palo) * 0.5f;
            for (var i = 0; i < Pali; i++)
            {
                var x = i % 2 == 0 ? -scarto : scarto;
                var z = centro + (i < Pali / 2 ? -scarto : scarto);
                var piede = QuotaFalda(casa, z) - AffondamentoComignolo;
                Blocco($"Palo {i}", gruppo, new Vector3(x, (piede + tetto) * 0.5f, z), new Vector3(palo, tetto - piede, palo),
                    materiali.Legno, true);
            }
        }

        /// <summary>Appigli con sommità sui quattro lati di un piano quadrato centrato sul colmo.</summary>
        void CreaBordi(Transform gruppo, float centro, float mezzoLato, float quota, float larghezza)
        {
            Appiglio("Bordo sulla strada", gruppo, new Vector3(0f, quota, centro + mezzoLato), 0f, larghezza, true, config);
            Appiglio("Bordo sul cortile", gruppo, new Vector3(0f, quota, centro - mezzoLato), ImbardataCortile, larghezza, true, config);
            Appiglio("Bordo a destra", gruppo, new Vector3(mezzoLato, quota, centro), ImbardataDestra, larghezza, true, config);
            Appiglio("Bordo a sinistra", gruppo, new Vector3(-mezzoLato, quota, centro), ImbardataSinistra, larghezza, true, config);
        }
    }
}
