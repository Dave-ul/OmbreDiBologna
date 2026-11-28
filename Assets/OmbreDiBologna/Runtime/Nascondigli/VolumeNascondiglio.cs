using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Volume a scatola di un nascondiglio, ruotato solo attorno all'asse verticale.</summary>
    public readonly struct VolumeNascondiglio
    {
        readonly Vector3 centro;
        readonly Vector3 meta;
        readonly Quaternion inversa;

        public VolumeNascondiglio(Vector3 centro, Vector3 dimensioni, float imbardata, TipoNascondiglio tipo)
        {
            this.centro = centro;
            meta = dimensioni * 0.5f;
            inversa = Quaternion.Euler(0f, -imbardata, 0f);
            Tipo = tipo;
        }

        public TipoNascondiglio Tipo { get; }

        public bool Contiene(Vector3 punto)
        {
            var locale = inversa * (punto - centro);
            return Mathf.Abs(locale.x) <= meta.x && Mathf.Abs(locale.y) <= meta.y && Mathf.Abs(locale.z) <= meta.z;
        }
    }
}
