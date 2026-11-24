using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una casa a schiera di un isolato. Lo spazio locale della casa ha l'origine a terra al centro della
    /// facciata sulla strada, l'asse Z verso la strada e l'asse X lungo la facciata; la casa va da Z = 0
    /// (la fila dei pilastri) a Z = -Profondita (il cortile).
    /// </summary>
    public sealed class Casa
    {
        public int Isolato;
        /// <summary>Lato dell'isolato: 0 nord, 1 est, 2 sud, 3 ovest.</summary>
        public int Fronte;
        /// <summary>Posizione lungo il fronte, a partire da 0.</summary>
        public int Indice;
        public bool PrimaDelFronte;
        public bool UltimaDelFronte;

        public Vector3 Origine;
        public Vector3 Avanti;
        public float Larghezza;
        public float Profondita;
        public int Piani;
        public float AltezzaFacciata;
        public int Tinta;

        public bool HaComignolo;
        /// <summary>Centro del comignolo nello spazio locale: x lungo la facciata, y verso la strada (Z locale).</summary>
        public Vector2 Comignolo;
        public bool HaAltana;

        public Vector3 Destra => Vector3.Cross(Vector3.up, Avanti);
        public Quaternion Rotazione => Quaternion.LookRotation(Avanti, Vector3.up);

        /// <summary>Impronta a terra della casa, gronde escluse.</summary>
        public Rettangolo Impronta
        {
            get
            {
                var mezzo = Destra * (Larghezza * 0.5f);
                var a = Origine - mezzo;
                var b = Origine + mezzo - Avanti * Profondita;
                return new Rettangolo(a.x, a.z, b.x, b.z);
            }
        }

        public override string ToString() =>
            $"Casa {Isolato}/{Fronte}/{Indice}: {Larghezza} m, {Piani} piani, tinta {Tinta}";
    }
}
