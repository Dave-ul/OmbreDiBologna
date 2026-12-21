using System.Collections.Generic;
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
        /// <summary>Fronte dell'isolato su cui sta la casa (nella città di prova 0 nord, 1 est, 2 sud, 3 ovest).</summary>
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
        /// <summary>Zona di altezze-1506.tsv da cui vengono i piani (in Bologna 1506; nella città di prova resta Nessuna).</summary>
        public ZonaAltezza Zona;
        public int Tinta;
        /// <summary>Piano terra arretrato dietro gli archi; senza portico la facciata scende fino a terra.</summary>
        public bool Portico = true;
        /// <summary>Nome della via su cui guarda la facciata, per lo stile e il portico.</summary>
        public string Via = string.Empty;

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

        /// <summary>Impronta a terra sul piano della pianta (x, z), in senso antiorario, gronde escluse.</summary>
        public List<Vector2> ImprontaSullaPianta()
        {
            var mezzo = Destra * (Larghezza * 0.5f);
            var dietro = Avanti * Profondita;
            var punti = new[] { Origine - mezzo, Origine + mezzo, Origine + mezzo - dietro, Origine - mezzo - dietro };
            var impronta = new List<Vector2>(punti.Length);
            foreach (var p in punti) impronta.Add(new Vector2(p.x, p.z));
            if (Geometria2D.AreaConSegno(impronta) < 0f) impronta.Reverse();
            return impronta;
        }

        public override string ToString() =>
            $"Casa {Isolato}/{Fronte}/{Indice}: {Larghezza} m, {Piani} piani, tinta {Tinta}";
    }
}
