using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Fuga e notorietà nella piazza di prova: il <see cref="GestoreCaccia"/>, sei bandi sui muri (due dietro le case sud, vicino a dove
    /// parte Lucio, due sulle facciate della piazza, uno dietro le case ovest e uno dietro quelle nord) con l'<see cref="AlboBandi"/>
    /// che li affigge, e il cantastorie sulla sua panca con il cartellone, fuori dalle case sud, dove le guardie non passano.
    /// </summary>
    public static class NotorietaPiazza
    {
        const float QuotaBandi = 1.7f;
        const float StaccoDalMuro = 0.02f;
        /// <summary>Centro del foglio sul muro e imbardata della sua faccia (asse Z fuori dal muro).</summary>
        static readonly (Vector3 Centro, float Imbardata)[] Bandi =
        {
            (new Vector3(-5f, QuotaBandi, -30f - StaccoDalMuro), 180f),
            (new Vector3(5f, QuotaBandi, -30f - StaccoDalMuro), 180f),
            (new Vector3(EdificiPiazza.MezzaPiazza - StaccoDalMuro, QuotaBandi, -6f), 270f),
            (new Vector3(8f, QuotaBandi, EdificiPiazza.MezzaPiazza - StaccoDalMuro), 180f),
            (new Vector3(-30f - StaccoDalMuro, QuotaBandi, 6f), 270f),
            (new Vector3(6f, QuotaBandi, 29f + StaccoDalMuro), 0f),
        };

        // Il foglio: carta, intestazione, ritratto e righe di testo d'inchiostro, in metri sul piano del muro.
        static readonly Vector2 Foglio = new(0.42f, 0.58f);
        const float SpessoreFoglio = 0.01f;
        static readonly Vector2 Intestazione = new(0.32f, 0.05f);
        const float QuotaIntestazione = 0.21f;
        static readonly Vector2 Ritratto = new(0.16f, 0.2f);
        const float QuotaRitratto = 0.03f;
        static readonly float[] Righe = { -0.13f, -0.17f, -0.21f };
        static readonly Vector2 Riga = new(0.3f, 0.015f);

        static readonly Vector3 PiediCantastorie = new(-8f, 0f, -36.2f);
        static readonly Vector3 DimensioniPanca = new(1.1f, 0.4f, 0.6f);
        const float AltezzaCantastorie = 1.72f;
        const float RaggioCantastorie = 0.25f;
        /// <summary>Il cartellone con le storie dipinte, su un'asta dietro la panca.</summary>
        const float DietroLaPanca = 0.55f;
        static readonly Vector3 DimensioniAsta = new(0.07f, 2.9f, 0.07f);
        static readonly Vector3 DimensioniCartellone = new(1.3f, 1f, 0.03f);
        const float QuotaCartellone = 2.3f;
        static readonly Vector3 DimensioniRiquadro = new(0.55f, 0.4f, 0.01f);

        /// <summary>Dove sta Lucio per pagare il cantastorie: davanti alla panca.</summary>
        public static Vector3 DavantiAlCantastorie => PiediCantastorie + new Vector3(0f, 0f, 1.4f);
        /// <summary>Davanti al primo e al secondo bando, dietro le case sud.</summary>
        public static Vector3 DavantiAlBando(int i) => new(Bandi[i].Centro.x, 0f, Bandi[i].Centro.z - 1f);

        public readonly struct Materiali
        {
            public readonly Material Carta, Inchiostro, Legno;
            public readonly Material[] Teli;

            public Materiali(Material carta, Material inchiostro, Material legno, Material[] teli)
            {
                Carta = carta;
                Inchiostro = inchiostro;
                Legno = legno;
                Teli = teli;
            }
        }

        /// <summary>I bandi e il cantastorie vanno nella piazza prima della NavMesh (la panca ne fa parte); il gestore della caccia a parte.</summary>
        public static int CreaBandiECantastorie(Transform radice, ConfigNotorieta config, NotorietaLucio lucio, in Materiali materiali, int livelloFolla)
        {
            var gruppo = Gruppo("Bandi", radice);
            var bandi = new Bando[Bandi.Length];
            for (var i = 0; i < Bandi.Length; i++) bandi[i] = CreaBando($"Bando {i}", gruppo, Bandi[i].Centro, Bandi[i].Imbardata, config, materiali);
            gruppo.gameObject.AddComponent<AlboBandi>().Imposta(lucio, bandi);
            CreaCantastorie(radice, config, materiali, livelloFolla);
            return bandi.Length;
        }

        public static GestoreCaccia CreaGestore(ConfigNotorieta config, NotorietaLucio lucio)
        {
            var gestore = new GameObject("Caccia").AddComponent<GestoreCaccia>();
            gestore.Imposta(config, lucio);
            return gestore;
        }

        static Bando CreaBando(string nome, Transform genitore, Vector3 centro, float imbardata, ConfigNotorieta config, in Materiali materiali)
        {
            var bando = new GameObject(nome).transform;
            bando.SetParent(genitore, false);
            bando.SetPositionAndRotation(centro, Quaternion.Euler(0f, imbardata, 0f));
            var foglio = Gruppo("Foglio", bando);
            Piano("Carta", foglio, Vector2.zero, Foglio, SpessoreFoglio * 0.5f, materiali.Carta);
            Piano("Intestazione", foglio, new Vector2(0f, QuotaIntestazione), Intestazione, SpessoreFoglio, materiali.Inchiostro);
            Piano("Ritratto", foglio, new Vector2(0f, QuotaRitratto), Ritratto, SpessoreFoglio, materiali.Inchiostro);
            foreach (var quota in Righe) Piano("Riga", foglio, new Vector2(0f, quota), Riga, SpessoreFoglio, materiali.Inchiostro);
            var componente = bando.gameObject.AddComponent<Bando>();
            componente.Imposta(config, foglio.gameObject);
            return componente;
        }

        /// <summary>Un rettangolo sottile sul piano del bando, staccato dal muro di <paramref name="fuori"/>.</summary>
        static void Piano(string nome, Transform foglio, Vector2 centro, Vector2 lati, float fuori, Material materiale)
        {
            var pezzo = Decoro(nome, foglio, foglio.TransformPoint(new Vector3(centro.x, centro.y, fuori)),
                new Vector3(lati.x, lati.y, SpessoreFoglio * 0.5f), materiale);
            pezzo.gameObject.isStatic = false;
        }

        static void CreaCantastorie(Transform radice, ConfigNotorieta config, in Materiali materiali, int livelloFolla)
        {
            var gruppo = Gruppo("Cantastorie", radice);
            Appoggiato("Panca", gruppo, PiediCantastorie, DimensioniPanca, materiali.Legno);
            var dietro = PiediCantastorie + Vector3.back * DietroLaPanca;
            Appoggiato("Asta del cartellone", gruppo, dietro, DimensioniAsta, materiali.Legno);
            var cartellone = dietro + new Vector3(0f, QuotaCartellone, DimensioniAsta.z);
            Decoro("Cartellone", gruppo, cartellone, DimensioniCartellone, materiali.Teli[0]);
            var mezzo = DimensioniRiquadro.x * 0.5f + 0.05f;
            Decoro("Storia di sinistra", gruppo, cartellone + new Vector3(-mezzo, 0f, DimensioniCartellone.z), DimensioniRiquadro, materiali.Teli[1]);
            Decoro("Storia di destra", gruppo, cartellone + new Vector3(mezzo, 0f, DimensioniCartellone.z), DimensioniRiquadro, materiali.Teli[2]);

            var cantastorie = new GameObject("Cantastorie");
            cantastorie.transform.SetParent(gruppo, false);
            cantastorie.transform.position = PiediCantastorie + Vector3.up * DimensioniPanca.y;
            var corpo = cantastorie.AddComponent<CapsuleCollider>();
            corpo.radius = RaggioCantastorie;
            corpo.height = AltezzaCantastorie;
            corpo.center = Vector3.up * (AltezzaCantastorie * 0.5f);
            var figura = CostruttorePopolano.CreaFigura(cantastorie.transform, RuoloFigura.Cantastorie, 0, AltezzaCantastorie);
            var componente = cantastorie.AddComponent<Cantastorie>();
            componente.Imposta(config);
            var animatore = FigureInScena.Animatore(figura);
            if (animatore != null)
                figura.gameObject.AddComponent<AnimaPersonaggio>().Imposta(animatore, null, "cantastorie", null, componente);
            LivelliFisici.ImpostaRicorsivo(cantastorie, livelloFolla);
        }
    }
}
