using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Volume d'acqua a scatola, ruotato solo attorno all'asse verticale: la faccia di sopra è la superficie.
    /// Nelle vasche dei tintori il colore copre Nerina anche a galla (<see cref="Nasconde"/>).
    /// </summary>
    public readonly struct SpecchioAcqua
    {
        readonly Vector3 centro;
        readonly Vector3 meta;
        readonly Quaternion inversa;

        public SpecchioAcqua(Vector3 centro, Vector3 dimensioni, float imbardata, bool nasconde)
        {
            this.centro = centro;
            meta = dimensioni * 0.5f;
            inversa = Quaternion.Euler(0f, -imbardata, 0f);
            Nasconde = nasconde;
        }

        public bool Nasconde { get; }
        public float Superficie => centro.y + meta.y;
        public float Fondo => centro.y - meta.y;
        public float Profondita => meta.y * 2f;

        /// <summary>Vero se il punto è dentro l'acqua, sotto la superficie.</summary>
        public bool Contiene(Vector3 punto)
        {
            if (punto.y >= Superficie || punto.y < Fondo) return false;
            var locale = inversa * (punto - centro);
            return Mathf.Abs(locale.x) <= meta.x && Mathf.Abs(locale.z) <= meta.z;
        }
    }

    /// <summary>Quando l'acqua salva da una caduta e quando Nerina nuota invece di camminare.</summary>
    public static class RegoleAcqua
    {
        public static bool Attutisce(in SpecchioAcqua specchio, ConfigAcqua config) =>
            specchio.Profondita >= config.ProfonditaSicura;

        /// <summary>Vero se a <paramref name="profondita"/> (piedi sotto la superficie) Nerina comincia a nuotare.</summary>
        public static bool Galleggia(float profondita, ConfigAcqua config) => profondita >= config.ProfonditaNuoto;

        /// <summary>A nuoto si resta in acqua finché i piedi non risalgono sopra la soglia d'uscita.</summary>
        public static bool RestaANuoto(float profondita, ConfigAcqua config) => profondita >= config.ProfonditaUscita;
    }
}
