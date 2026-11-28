using UnityEngine;

namespace OmbreDiBologna
{
    public enum StatoPanni { Tesa, InCaduta, ATerra }

    /// <summary>Il mucchio dei panni caduti: un parallelepipedo con la X lungo la corda, appoggiato a terra.</summary>
    public struct MucchioPanni
    {
        public Vector3 Centro;
        public Vector3 Dimensioni;
        /// <summary>Gradi attorno all'asse verticale che portano la X locale lungo la corda.</summary>
        public float Imbardata;
    }

    /// <summary>
    /// La corda dei panni stesi tra due case: la si taglia da vicino al gancio dove è legata sul muro, poi i panni cadono accelerando
    /// per <see cref="ConfigDistrazioni.DurataCaduta"/> e restano a terra in un mucchio che chiude il vicolo da muro a muro.
    /// </summary>
    public sealed class CordaPanni
    {
        readonly ConfigDistrazioni config;
        float tempoCaduta;

        public CordaPanni(ConfigDistrazioni config) => this.config = config;

        public StatoPanni Stato { get; private set; }
        /// <summary>Quanto sono scesi i panni, da 0 (sulla corda) a 1 (a terra).</summary>
        public float Caduta { get; private set; }

        /// <param name="piedi">Dove sta Lucio.</param>
        /// <param name="gancio">Dove la corda è legata sul muro, ad altezza di mano.</param>
        public bool PuoTagliare(Vector3 piedi, Vector3 gancio)
        {
            if (Stato != StatoPanni.Tesa || Mathf.Abs(gancio.y - piedi.y) > config.DislivelloTaglio) return false;
            var piana = new Vector2(gancio.x - piedi.x, gancio.z - piedi.z);
            return piana.sqrMagnitude <= config.DistanzaTaglio * config.DistanzaTaglio;
        }

        public bool Taglia()
        {
            if (Stato != StatoPanni.Tesa) return false;
            Stato = StatoPanni.InCaduta;
            return true;
        }

        /// <returns>Vero nel fotogramma in cui i panni toccano terra.</returns>
        public bool Aggiorna(float dt)
        {
            if (Stato != StatoPanni.InCaduta) return false;
            tempoCaduta += dt;
            var frazione = Mathf.Clamp01(tempoCaduta / config.DurataCaduta);
            // Caduta libera: lo spazio cresce col quadrato del tempo.
            Caduta = frazione * frazione;
            if (frazione < 1f) return false;
            Stato = StatoPanni.ATerra;
            return true;
        }

        /// <param name="capoA">Un capo della corda, sul muro.</param>
        /// <param name="capoB">L'altro capo, sul muro di fronte.</param>
        /// <param name="terra">Quota del selciato sotto la corda.</param>
        public static MucchioPanni Mucchio(Vector3 capoA, Vector3 capoB, float terra, ConfigDistrazioni config)
        {
            var lungo = capoB - capoA;
            lungo.y = 0f;
            var mezzo = (capoA + capoB) * 0.5f;
            return new MucchioPanni
            {
                Centro = new Vector3(mezzo.x, terra + config.AltezzaMucchio * 0.5f, mezzo.z),
                Dimensioni = new Vector3(lungo.magnitude, config.AltezzaMucchio, config.ProfonditaMucchio),
                Imbardata = Mathf.Atan2(-lungo.z, lungo.x) * Mathf.Rad2Deg,
            };
        }
    }
}
