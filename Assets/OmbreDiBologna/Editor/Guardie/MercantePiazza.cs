using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il mercante di attrezzi nel vicolo sud della piazza di prova, a due passi dalla partenza di Lucio: banco di legno con il
    /// telo, mercante dietro che guarda nel vicolo. Il banco ha il collider, il mercante sta nel livello della folla.
    /// </summary>
    public static class MercantePiazza
    {
        const float ProfonditaBanco = 0.7f;
        const float LatoBanco = 1.8f;
        const float AltezzaBanco = 1f;
        const float SpessoreTelo = 0.04f;
        const float AltezzaMercante = 1.7f;
        const float RaggioMercante = 0.22f;
        const float Imbardata = 90f;
        static readonly Vector3 CentroBanco = new(-1.2f, 0f, -31f);
        static readonly Vector3 PiediMercante = new(-1.75f, 0f, -31f);

        /// <summary>Dove si mette Lucio per pagare il mercante.</summary>
        public static Vector3 DavantiAlMercante => new(-0.3f, 0f, -31f);

        public static Mercante Crea(Transform radice, ConfigAttrezzi config, Material legno, Material telo, int livelloFolla)
        {
            var gruppo = Gruppo("Mercante di attrezzi", radice);
            Blocco("Banco", gruppo, CentroBanco + Vector3.up * (AltezzaBanco * 0.5f),
                new Vector3(ProfonditaBanco, AltezzaBanco, LatoBanco), legno);
            Decoro("Telo del banco", gruppo, CentroBanco + Vector3.up * (AltezzaBanco + SpessoreTelo * 0.5f),
                new Vector3(ProfonditaBanco + 0.1f, SpessoreTelo, LatoBanco + 0.1f), telo);

            var mercante = new GameObject("Mercante");
            mercante.transform.SetParent(gruppo, false);
            mercante.transform.SetPositionAndRotation(PiediMercante, Quaternion.Euler(0f, Imbardata, 0f));
            var corpo = mercante.AddComponent<CapsuleCollider>();
            corpo.radius = RaggioMercante;
            corpo.height = AltezzaMercante;
            corpo.center = Vector3.up * (AltezzaMercante * 0.5f);
            CostruttorePopolano.CreaFigura(mercante.transform, new CostruttorePopolano.Aspetto(AltezzaMercante, false, 2, 1, 0f),
                new CostruttorePopolano.Materiali());
            var componente = mercante.AddComponent<Mercante>();
            componente.Imposta(config);
            LivelliFisici.ImpostaRicorsivo(mercante, livelloFolla);
            return componente;
        }
    }
}
